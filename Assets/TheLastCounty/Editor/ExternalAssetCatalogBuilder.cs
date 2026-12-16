using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Writes the player catalog before a local build. Does not copy LocalOnly into git.
    /// </summary>
    public static class ExternalAssetCatalogBuilder
    {
        public const string AssetPath = "Assets/TheLastCounty/Resources/ExternalAssetCatalog.asset";

        public static void Fill()
        {
            if (!AssetDatabase.IsValidFolder("Assets/TheLastCounty/Resources"))
                AssetDatabase.CreateFolder("Assets/TheLastCounty", "Resources");

            var cat = AssetDatabase.LoadAssetAtPath<ExternalAssetCatalog>(AssetPath);
            if (cat == null)
            {
                cat = ScriptableObject.CreateInstance<ExternalAssetCatalog>();
                AssetDatabase.CreateAsset(cat, AssetPath);
            }

            var models = new List<ExternalAssetCatalog.Model>();
            foreach (var path in new[]
            {
                "Assets/Game/Art/External/Vehicles/FordF150RaptorR/FINAL_MODEL_24.fbx",
                "Assets/Game/Art/External/Vehicles/GenericPassengerCars/generic_passenger_cars.fbx",
                "Assets/Game/Art/External/Vegetation/PineSet/vegetation_set_pine.glb",
                "Assets/Game/Art/External/Vegetation/Coniferous/coniferous_forest_assets_pack.glb",
                "Assets/Game/Art/External/Weapons/DoubleBarrelShotgun/DoubleBarrelShotgun_00.fbx",
                "Assets/Game/Art/LocalOnly/Pistol2/Models/Pistol 2.fbx",
                "Assets/Game/Art/LocalOnly/Rifle1/Models/Rifle 1.fbx",
                "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_1.prefab",
                "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_4.prefab",
                "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_5.prefab",
                "Assets/Game/Art/External/Characters/FreeScavenger/Prefab/Scavenger Variant.prefab",
            })
                AddModel(models, path);

            var textures = new List<ExternalAssetCatalog.Tex>();
            AddTextures(textures, "Assets/Game/Art/LocalOnly");
            AddTextures(textures, "Assets/Game/Art/External/Vehicles/GenericPassengerCars/textures");
            AddTextures(textures, "Assets/Game/Art/External/Weapons/DoubleBarrelShotgun");

            var clips = new List<ExternalAssetCatalog.Clip>();
            foreach (var path in new[]
            {
                "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_idle_1_cntrlr.controller",
                "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_walk_cntrlr.controller",
                "Assets/Game/Art/External/Characters/Bubba/Animations/handyman_run_cntrlr.controller",
                "Assets/Game/Art/External/Characters/FreeScavenger/Animation/Free_scavenger.controller",
            })
                AddClip(clips, path);

            cat.models = models.ToArray();
            cat.textures = textures.ToArray();
            cat.clips = clips.ToArray();
            EditorUtility.SetDirty(cat);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log("[External] catálogo local: modelos=" + cat.models.Length + " texturas=" + cat.textures.Length + " controles=" + cat.clips.Length);
        }

        static void AddModel(List<ExternalAssetCatalog.Model> list, string path)
        {
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null)
            {
                Debug.LogWarning("[External] catálogo sem modelo: " + path);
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
            if (!AssetDatabase.IsValidFolder(folder))
            {
                Debug.LogWarning("[External] pasta ausente: " + folder);
                return;
            }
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
