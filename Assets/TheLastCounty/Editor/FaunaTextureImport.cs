using UnityEditor;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Import settings for the animals' fur textures (Resources/Fauna). Their .meta files carried no importer settings,
    /// and the build took them as cubemaps (6 × 512² faces), so Resources.Load&lt;Texture2D&gt; found nothing and the
    /// deer and wolves rendered white. This pins them to plain sRGB 2D textures.
    /// </summary>
    public class FaunaTextureImport : AssetPostprocessor
    {
        public override uint GetVersion() => 2;

        void OnPreprocessTexture()
        {
            string ap = assetPath.Replace('\\', '/');
            if (!ap.Contains("/Resources/Fauna/")) return;
            var ti = (TextureImporter)assetImporter;
            bool normal = System.IO.Path.GetFileNameWithoutExtension(ap).EndsWith("_n"), horse = ap.Contains("/horse2_");
            ti.textureType = normal ? TextureImporterType.NormalMap : TextureImporterType.Default;
            ti.textureShape = TextureImporterShape.Texture2D;
            ti.sRGBTexture = !normal;
            ti.alphaSource = TextureImporterAlphaSource.None;
            ti.alphaIsTransparency = false;
            ti.npotScale = TextureImporterNPOTScale.ToNearest;
            ti.mipmapEnabled = true;
            ti.isReadable = false;
            ti.wrapMode = horse && !ap.Contains("coat") ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
            ti.anisoLevel = 2;
            ti.maxTextureSize = horse ? 2048 : 1024;
            ti.textureCompression = TextureImporterCompression.Compressed;
        }
    }
}
