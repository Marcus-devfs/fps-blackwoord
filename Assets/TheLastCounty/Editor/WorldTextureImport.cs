using UnityEditor;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>Import settings for the world texture set of Etapa 2 (Resources/World/Tex; Tools/world/make_world_textures.py).</summary>
    public class WorldTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 1;

        void OnPreprocessTexture()
        {
            string ap = assetPath.Replace('\\', '/');
            if (!ap.Contains("/Resources/World/Tex/")) return;
            var ti = (TextureImporter)assetImporter;
            string n = System.IO.Path.GetFileNameWithoutExtension(assetPath);
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.npotScale = TextureImporterNPOTScale.ToNearest;
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.wrapMode = TextureWrapMode.Repeat;
            ti.anisoLevel = 6;                                     // floors, roads and facades are seen at grazing angles
            ti.textureCompression = TextureImporterCompression.Compressed;
            ti.maxTextureSize = 1024;
            if (n == "fx_flame" || n == "fx_muzzle")   // sheet of 4 x 4 frames, soft edges
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true; ti.alphaSource = TextureImporterAlphaSource.FromInput;
                ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 1;
            }
            else if (n.EndsWith("_n")) ti.textureType = TextureImporterType.NormalMap;
            else if (n.EndsWith("_m"))
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = false;
                ti.alphaSource = TextureImporterAlphaSource.FromInput; ti.maxTextureSize = 512; ti.anisoLevel = 2;
            }
            else
            {
                ti.textureType = TextureImporterType.Default; ti.sRGBTexture = true;
                bool cut = n.StartsWith("leaf_") || n.StartsWith("card_");
                ti.alphaSource = cut ? TextureImporterAlphaSource.FromInput : TextureImporterAlphaSource.None;
                if (cut)
                {
                    // foliage: keep the alpha coverage in the mips, so far crowns do not thin out
                    ti.alphaIsTransparency = true; ti.mipMapsPreserveCoverage = true; ti.alphaTestReferenceValue = 0.4f;
                    ti.wrapMode = TextureWrapMode.Clamp; ti.anisoLevel = 2; ti.maxTextureSize = 512;
                }
            }
        }
    }
}
