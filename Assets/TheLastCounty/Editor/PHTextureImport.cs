using UnityEditor;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>Import settings for the converted Poly Haven textures (Resources/PH/Tex).</summary>
    public class PHTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 4;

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
            ti.maxTextureSize = chars && n.EndsWith("_d") && !n.StartsWith("fab_") ? 2048 : 1024;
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
            }
        }
    }
}
