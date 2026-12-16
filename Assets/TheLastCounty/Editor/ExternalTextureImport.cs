using UnityEditor;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Caps external review art at 2048 and marks obvious normal maps.
    /// The source files in Downloads are left untouched.
    /// </summary>
    public class ExternalTextureImport : AssetPostprocessor
    {
        void OnPreprocessTexture()
        {
            if (!assetPath.StartsWith("Assets/Game/Art/External/") && !assetPath.StartsWith("Assets/Game/Art/LocalOnly/")) return;
            var importer = (TextureImporter)assetImporter;
            importer.maxTextureSize = 2048;
            importer.textureCompression = TextureImporterCompression.Compressed;
            string n = assetPath.ToLowerInvariant();
            if (n.Contains("normal") || n.Contains("_n.") || n.Contains("_n_") || n.EndsWith("_n.png") || n.Contains("norm."))
                importer.textureType = TextureImporterType.NormalMap;
            if (n.Contains("_rme") || n.Contains("roughness") || n.Contains("metallic") || n.Contains("occlusion") || n.Contains("_ao"))
                importer.sRGBTexture = false;
            if (n.Contains("transparency") || n.Contains("hair") || n.Contains("eyelash") || n.Contains("opacity"))
                importer.alphaIsTransparency = true;
        }
    }
}
