using UnityEditor;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>Import settings for the converted Poly Haven textures (Resources/PH/Tex).</summary>
    public class PHTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 8;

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
            if (n.EndsWith("_n"))
            {
                ti.textureType = TextureImporterType.NormalMap;
            }
            else if (n.EndsWith("_m"))
            {
                ti.textureType = TextureImporterType.Default;
                ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.maxTextureSize = 512;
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
    }
}
