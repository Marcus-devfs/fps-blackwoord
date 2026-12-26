using UnityEditor;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>Import settings for the converted Poly Haven textures (Resources/PH/Tex).</summary>
    public class PHTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 10;

        static readonly string[] Leads = { "harper_d", "ruth_d", "hank_d", "reyes_d", "crane_d", "walter_d", "lyle_d", "earl_d", "june_d", "amos_d", "vernon_d", "otis_d", "wade_d", "bud_d", "voss_d", "okafor_d", "mercer_d", "rosa_d" };

        void OnPreprocessTexture()
        {
            string ap = assetPath.Replace('\\', '/');
            bool chars = ap.Contains("/Resources/Characters/Tex/");
            if (!ap.Contains("/Resources/PH/Tex/") && !chars) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.npotScale = TextureImporterNPOTScale.ToNearest;
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 4;
            ti.textureCompression = TextureImporterCompression.Compressed;
            // full-resolution skin only for the main cast (faces seen up close in dialogue); everyone else 1024 to save memory on M1
            bool lead = System.Array.IndexOf(Leads, n) >= 0 || n.StartsWith("rb_harper_") || n.StartsWith("rb_ruth_");   // Rocketbox cast: lead faces and hands 2048
            ti.maxTextureSize = chars && lead ? 2048 : 1024;
            if (chars) { ti.wrapMode = n.StartsWith("fab_") || n.StartsWith("hair") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; ti.anisoLevel = 2; }
            bool m45 = n.StartsWith("m45_");   // Harper's pistol fills a third of the screen when aimed
            if (m45) { ti.maxTextureSize = 2048; ti.anisoLevel = 8; ti.wrapMode = TextureWrapMode.Clamp; ti.textureCompression = TextureImporterCompression.CompressedHQ; }
            if (n.EndsWith("_n"))
            {
                ti.textureType = TextureImporterType.NormalMap;
            }
            else if (n.EndsWith("_m"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.maxTextureSize = m45 ? 1024 : 512;
            }
            else
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = true;
                ti.alphaIsTransparency = assetPath.EndsWith(".png") && !chars;
                if (chars) ti.alphaSource = TextureImporterAlphaSource.None;
                if (n.StartsWith("veg_"))
                {
                    // baked foliage cards (Tools/vegetation/make_cards.py): keep alpha coverage in the mips so far trees do not thin out
                    ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = true;
                    ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.42f;
                    ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 512;
                }
                if (chars && n.StartsWith("rb_") && (n.EndsWith("_opacity_d") || n.EndsWith("_glasses_d")))
                {
                    // Rocketbox hair / lash sheet: alpha-tested like the MakeHuman cards
                    ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = true;
                    ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.42f; ti.maxTextureSize = 1024;
                }
                if (chars && n.StartsWith("hp_"))
                {
                    // MakeHuman hair / eyebrow cards: alpha-tested, clamped, mip alpha kept so strands do not vanish at distance
                    ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.alphaIsTransparency = true;
                    ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f;
                    ti.wrapMode = TextureWrapMode.Clamp; ti.maxTextureSize = 1024;
                }
            }
        }

        /// <summary>
        /// The inside of the mouth of the Rocketbox heads: teeth and gums came as bright and as glossy as skin in the sun, so a talking face showed a pale
        /// slab or a white line between the lips and any light behind the head shone in it. The cavity is in shade: darker, matte and occluded.
        /// All 75 heads keep the mouth in the same corner of the sheet; Tools/characters/boca.png is its mask (lower left quarter of the UV square).
        /// </summary>
        void OnPostprocessTexture(Texture2D tex)
        {
            string ap = assetPath.Replace('\\', '/'), n = System.IO.Path.GetFileNameWithoutExtension(ap);
            if (!ap.Contains("/Resources/Characters/Tex/rb_") || !(n.EndsWith("_head_d") || n.EndsWith("_head_m"))) return;
            if (mouth == null)
            {
                var im = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                if (!System.IO.File.Exists("Tools/characters/boca.png") || !im.LoadImage(System.IO.File.ReadAllBytes("Tools/characters/boca.png"))) { Debug.LogWarning("[Import] sem a máscara da boca"); return; }
                mouth = im; mouth.wrapMode = TextureWrapMode.Clamp;
            }
            bool mask = n.EndsWith("_m");
            for (int mip = 0; mip < tex.mipmapCount; mip++)
            {
                int w = Mathf.Max(1, tex.width >> mip), h = Mathf.Max(1, tex.height >> mip); if (w < 8 || h < 8) break;
                var px = tex.GetPixels(mip);
                for (int y = 0; y < h / 2; y++)
                    for (int x = 0; x < w / 2; x++)
                    {
                        float k = mouth.GetPixelBilinear((x + 0.5f) / w * 2f, (y + 0.5f) / h * 2f).r; if (k < 0.01f) continue;
                        var c = px[y * w + x];
                        px[y * w + x] = Color.Lerp(c, mask ? new Color(0f, c.g * 0.4f, c.b, c.a * 0.3f) : new Color(c.r * 0.6f, c.g * 0.55f, c.b * 0.52f, c.a), k);
                    }
                tex.SetPixels(px, mip);
            }
            tex.Apply(false);
        }
        static Texture2D mouth;
    }
}
