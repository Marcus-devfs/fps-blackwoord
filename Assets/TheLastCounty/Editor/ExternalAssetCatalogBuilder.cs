using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Writes the player catalogs before a build. The tracked catalog (Resources/ExternalAssetCatalog) only
    /// references files that are in git. Files under the gitignored Assets/Game/Art/LocalOnly go to a second
    /// catalog inside that folder, so a clone without them never carries a broken reference.
    /// </summary>
    public static class ExternalAssetCatalogBuilder
    {
        public const string AssetPath = "Assets/TheLastCounty/Resources/ExternalAssetCatalog.asset";
        public const string LocalRoot = "Assets/Game/Art/LocalOnly";
        public const string LocalAssetPath = LocalRoot + "/Resources/" + ExternalAssets.LocalResourceName + ".asset";

        static readonly string[] Models =
        {
            "Assets/Game/Art/External/Vehicles/FordF150RaptorR/FINAL_MODEL_24.fbx",
            "Assets/Game/Art/External/Vehicles/GenericPassengerCars/generic_passenger_cars.fbx",
            "Assets/Game/Art/External/Vegetation/PineSet/vegetation_set_pine.glb",
            "Assets/Game/Art/External/Vegetation/Coniferous/coniferous_forest_assets_pack.glb",
            "Assets/Game/Art/External/Weapons/DoubleBarrelShotgun/DoubleBarrelShotgun_00.fbx",
            "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_1.prefab",
            "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_4.prefab",
            "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_5.prefab",
            "Assets/Game/Art/External/Characters/FreeScavenger/Prefab/Scavenger Variant.prefab",
        };

        public static void Fill()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TheLastCounty/Resources"))
                AssetDatabase.CreateFolder("Assets/TheLastCounty", "Resources");

            var models = new List<ExternalAssetCatalog.Model>();
            foreach (var path in Models) AddModel(models, path, true);
            foreach (var path in ExternalFirearm.PistolModels) AddModel(models, path, false);
            foreach (var path in ExternalFirearm.RifleModels) AddModel(models, path, false);
            foreach (var path in CountyScenery.ModelPaths()) AddModel(models, path, true);

            var textures = new List<ExternalAssetCatalog.Tex>();
            AddTextures(textures, LocalRoot);
            AddTextures(textures, "Assets/Game/Art/External/Vehicles/GenericPassengerCars/textures");
            AddTextures(textures, "Assets/Game/Art/External/Weapons/DoubleBarrelShotgun");
            AddTextures(textures, ExternalFirearm.PlayerFolder);

            var clips = new List<ExternalAssetCatalog.Clip>();
            foreach (var path in new[]
            {
                "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_idle_1_cntrlr.controller",
                "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_walk_cntrlr.controller",
                "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_run_cntrlr.controller",
                "Assets/Game/Art/External/Characters/FreeScavenger/Animation/Free_scavenger.controller",
            })
                AddClip(clips, path);

            bool Local(string p) => p.Replace('\\', '/').StartsWith(LocalRoot + "/");
            Write(AssetPath, models.FindAll(m => !Local(m.path)), textures.FindAll(t => !Local(t.path)), clips);
            var localModels = models.FindAll(m => Local(m.path));
            var localTex = textures.FindAll(t => Local(t.path));
            if (AssetDatabase.IsValidFolder(LocalRoot))
            {
                if (!AssetDatabase.IsValidFolder(LocalRoot + "/Resources")) AssetDatabase.CreateFolder(LocalRoot, "Resources");
                Write(LocalAssetPath, localModels, localTex, new List<ExternalAssetCatalog.Clip>());
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[External] catálogo: modelos=" + (models.Count - localModels.Count) + " texturas=" + (textures.Count - localTex.Count)
                + " controles=" + clips.Count + " | LocalOnly nesta máquina: modelos=" + localModels.Count + " texturas=" + localTex.Count);
        }

        static void Write(string path, List<ExternalAssetCatalog.Model> models, List<ExternalAssetCatalog.Tex> textures, List<ExternalAssetCatalog.Clip> clips)
        {
            var cat = AssetDatabase.LoadAssetAtPath<ExternalAssetCatalog>(path);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<ExternalAssetCatalog>();
                AssetDatabase.CreateAsset(cat, path);
            }
            cat.models = models.ToArray();
            cat.textures = textures.ToArray();
            cat.clips = clips.ToArray();
            EditorUtility.SetDirty(cat);
        }

        static void AddModel(List<ExternalAssetCatalog.Model> list, string path, bool expected)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                // Optional slots (licensed player guns, LocalOnly) are allowed to be empty.
                if (expected) Debug.LogWarning("[External] catálogo sem modelo: " + path);
                return;
            }
            list.Add(new ExternalAssetCatalog.Model { path = path, asset = asset });
        }

        static void AddClip(List<ExternalAssetCatalog.Clip> list, string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(path);
            if (asset == null)
            {
                Debug.LogWarning("[External] catálogo sem animação: " + path);
                return;
            }
            list.Add(new ExternalAssetCatalog.Clip { path = path, asset = asset });
        }

        static void AddTextures(List<ExternalAssetCatalog.Tex> list, string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) return;   // LocalOnly and the player-gun slot are optional
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { folder }))
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var asset = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (asset == null) continue;
                list.Add(new ExternalAssetCatalog.Tex { path = path, asset = asset });
            }
        }
    }
}
