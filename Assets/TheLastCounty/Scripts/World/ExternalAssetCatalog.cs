using System;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// References the imported models so a local player build can instantiate them.
    /// The Editor still loads by path. This asset is generated at build time and is not a gameplay change.
    /// </summary>
    public class ExternalAssetCatalog : ScriptableObject
    {
        [Serializable]
        public struct Model
        {
            public string path;
            public GameObject asset;
        }

        [Serializable]
        public struct Tex
        {
            public string path;
            public Texture2D asset;
        }

        [Serializable]
        public struct Clip
        {
            public string path;
            public RuntimeAnimatorController asset;
        }

        public Model[] models = new Model[0];
        public Tex[] textures = new Tex[0];
        public Clip[] clips = new Clip[0];

        public GameObject ModelAt(string path)
        {
            for (int i = 0; i < models.Length; i++)
                if (Same(models[i].path, path)) return models[i].asset;
            return null;
        }

        public Texture2D TextureAt(string path)
        {
            for (int i = 0; i < textures.Length; i++)
                if (Same(textures[i].path, path)) return textures[i].asset;
            return null;
        }

        public RuntimeAnimatorController ClipAt(string path)
        {
            for (int i = 0; i < clips.Length; i++)
                if (Same(clips[i].path, path)) return clips[i].asset;
            return null;
        }

        static bool Same(string stored, string asked)
        {
            if (string.IsNullOrEmpty(stored) || string.IsNullOrEmpty(asked)) return false;
            return string.Equals(stored.Replace('\\', '/'), asked.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase);
        }
    }

    /// <summary>Editor loads the asset database. A player build uses the catalog baked for this machine.</summary>
    public static class ExternalAssets
    {
        public const string ResourceName = "ExternalAssetCatalog";
        static ExternalAssetCatalog cat;
        static bool looked;

        public static ExternalAssetCatalog Catalog
        {
            get
            {
                if (!looked)
                {
                    looked = true;
                    cat = Resources.Load<ExternalAssetCatalog>(ResourceName);
                }
                return cat;
            }
        }

        public static GameObject LoadModel(string path)
        {
#if UNITY_EDITOR
            var src = UnityEditor.AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (src != null) return src;
#endif
            return Catalog != null ? Catalog.ModelAt(path) : null;
        }

        public static Texture2D LoadTexture(string path)
        {
#if UNITY_EDITOR
            var src = UnityEditor.AssetDatabase.LoadAssetAtPath<Texture2D>(path);
            if (src != null) return src;
#endif
            return Catalog != null ? Catalog.TextureAt(path) : null;
        }

        public static RuntimeAnimatorController LoadClip(string path)
        {
            if (string.IsNullOrEmpty(path)) return null;
#if UNITY_EDITOR
            var src = UnityEditor.AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
            if (src != null) return src;
#endif
            return Catalog != null ? Catalog.ClipAt(path) : null;
        }
    }
}
