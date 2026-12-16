using System;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Builds the review scene and writes a measurement report. Menu: The Last County &gt; Cena de demonstração visual.
    /// Batch: -executeMethod TheLastCounty.EditorTools.VisualAssetDemoBuilder.BuildBatch
    /// </summary>
    public static class VisualAssetDemoBuilder
    {
        const string Art = "Assets/Game/Art/External";
        const string ReportPath = Art + "/IMPORT_REPORT.txt";

        [MenuItem("The Last County/Cena de demonstração visual", priority = 3)]
        public static void BuildMenu()
        {
            Build(false);
            EditorUtility.DisplayDialog("The Last County",
                "Cena pronta:\n" + VisualAssetDemo.ScenePath + "\n\nRelatório:\n" + ReportPath, "OK");
        }

        public static void BuildBatch()
        {
            bool ok = false;
            try { ok = Build(true); }
            catch (Exception e)
            {
                Debug.LogError("[Demo] falha: " + e);
                ok = false;
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool batch)
        {
            ProjectSetup.Run(false);
            AssetDatabase.Refresh();
            ReimportArt();
            UpgradeMaterials();
            ConfigureSamplerRigs();

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("VisualAssetDemo");
            root.AddComponent<VisualAssetDemo>();
            VisualAssetDemo.ApplyLighting();
            VisualAssetDemo.EnsureBlockout(root.transform);
            VisualAssetDemo.EnsureLegacyCast(root.transform);
            VisualAssetDemo.EnsureWalker(root.transform);

            var report = new StringBuilder();
            report.AppendLine("THE LAST COUNTY — relatório da cena de demonstração");
            report.AppendLine("Gerado em " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            report.AppendLine("Cena: " + VisualAssetDemo.ScenePath);
            report.AppendLine();

            var correct = GameObject.Find("Road_Correct");
            var old = GameObject.Find("Road_OldWinding");
            float nyNew = VisualAssetDemo.FirstNormalY(correct);
            float nyOld = VisualAssetDemo.FirstNormalY(old);
            report.AppendLine("Asfalto corrigido normal.y = " + nyNew.ToString("0.00") + (nyNew > 0.5f ? " (para cima)" : " (INESPERADO)"));
            report.AppendLine("Asfalto antigo   normal.y = " + nyOld.ToString("0.00") + (nyOld < -0.5f ? " (para baixo, como o bug)" : " (INESPERADO)"));
            report.AppendLine();

            var show = new GameObject("Imported").transform;
            show.SetParent(root.transform, false);
            Place(report, show, Art + "/Characters/Bubba/Prefabs/Handyman_ver_1.prefab", new Vector3(-2f, 0f, 4.6f), 200f, 1.8f, "Bubba");
            SampleClip(report, show.Find("Bubba"), Art + "/Characters/Bubba/Animations/Handyman_idle_1_animation.fbx", 0.4f);
            Place(report, show, Art + "/Characters/FreeScavenger/Prefab/Scavenger Variant.prefab", new Vector3(0.2f, 0f, 4.6f), 200f, 1.8f, "Scavenger");
            Place(report, show, Art + "/Characters/ModernFemale/Prefabs/civilian_girl.prefab", new Vector3(2.4f, 0f, 4.6f), 200f, 1.7f, "ModernFemale");
            Place(report, show, Art + "/Characters/RiggedSampler/outdoor_man.fbx", new Vector3(4.6f, 0f, 4.6f), 200f, 1.8f, "OutdoorMan");
            Place(report, show, Art + "/Characters/RiggedSampler/rugged_man.fbx", new Vector3(6.8f, 0f, 4.6f), 200f, 1.8f, "RuggedMan");
            Place(report, show, Art + "/Characters/RiggedSampler/police_officer.fbx", new Vector3(9f, 0f, 4.6f), 200f, 1.85f, "PoliceOfficer");

            Place(report, show, Art + "/Buildings/AbandonedHouse/casa_abandonada.glb", new Vector3(6f, 0f, -28f), 90f, 0f, "AbandonedHouse");
            Place(report, show, Art + "/Buildings/Farmhouse/farmhouse__low-poly.glb", new Vector3(-22f, 0f, -26f), 90f, 0f, "Farmhouse");
            Place(report, show, Art + "/Buildings/PoliceStation/police_station.glb", new Vector3(42f, 0f, -24f), 180f, 0f, "PoliceStation");
            Place(report, show, Art + "/Vegetation/PineSet/vegetation_set_pine.glb", new Vector3(-30f, 0f, 6f), 20f, 0f, "PineSet");
            Place(report, show, Art + "/Vegetation/PineSet/vegetation_set_pine.glb", new Vector3(24f, 0f, 14f), 140f, 0f, "PineSetB");
            Place(report, show, Art + "/Vegetation/Coniferous/coniferous_forest_assets_pack.glb", new Vector3(58f, 0f, 8f), 10f, 0f, "Coniferous");

            var arms = Place(report, show, Art + "/Weapons/WradArms/arms.fbx", Vector3.zero, 0f, 0f, "WradArms");
            MountArms(arms);
            int repaired = RepairUrp(show.gameObject);
            report.AppendLine();
            report.AppendLine("Materiais trocados para URP/Lit: " + repaired + " (GLBs tinham shader Built-in, magenta no URP).");

            int renderers = root.GetComponentsInChildren<Renderer>(true).Length;
            int tris = CountTris(root);
            report.AppendLine();
            report.AppendLine("Cena: " + renderers + " renderizadores, " + tris + " triângulos (contagem de malha, sem LOD gerado).");
            report.AppendLine("Occlusion Culling não foi assado: a cena é um pátio único e o mundo jogável não foi densificado.");
            report.AppendLine("Tempo de quadro não medido nesta etapa (exige Play no Mac).");
            report.AppendLine("Armas de fogo novas não entraram: os pacotes da pistola, do rifle e da escopeta não trazem licença.");
            report.AppendLine("A picape da cena é a procedural do jogo, para comparação. Nenhum carro baixado tinha licença no arquivo.");

            Directory.CreateDirectory(Art);
            File.WriteAllText(ReportPath, report.ToString());
            AssetDatabase.Refresh();

            Directory.CreateDirectory("Logs/visual-demo");
            Capture(root, "Logs/visual-demo/01_street.png", new Vector3(-12f, 2.2f, 8f), new Vector3(8f, 1.2f, -2f));
            Capture(root, "Logs/visual-demo/02_roads.png", new Vector3(2f, 18f, 8f), new Vector3(2f, 0f, 8f));
            Capture(root, "Logs/visual-demo/03_lineup.png", new Vector3(3f, 1.5f, 9.5f), new Vector3(3f, 1.2f, 4.6f));
            Capture(root, "Logs/visual-demo/04_house.png", new Vector3(6f, 3.2f, -10f), new Vector3(6f, 3f, -24f));

            EditorSceneManager.SaveScene(scene, VisualAssetDemo.ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log("[Demo] cena salva. normal nova=" + nyNew + " antiga=" + nyOld + " tris=" + tris);
            return nyNew > 0.5f && nyOld < -0.5f;
        }

        static void ReimportArt()
        {
            if (!AssetDatabase.IsValidFolder(Art)) return;
            AssetDatabase.ImportAsset(Art, ImportAssetOptions.ImportRecursive | ImportAssetOptions.ForceUpdate);
        }

        static void UpgradeMaterials()
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) { Debug.LogWarning("[Demo] URP/Lit ausente"); return; }
            foreach (var guid in AssetDatabase.FindAssets("t:Material", new[] { Art }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null || mat.shader == null) continue;
                string sn = mat.shader.name;
                if (sn.Contains("Universal Render Pipeline") && !sn.Contains("InternalError")) continue;
                var albedo = Tex(mat, "_BaseMap", "_MainTex", "_BaseColorMap");
                var normal = Tex(mat, "_BumpMap", "_NormalMap");
                var mask = Tex(mat, "_MetallicGlossMap", "_MaskMap");
                Color color = mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white;
                if (mat.HasProperty("_BaseColor")) color = mat.GetColor("_BaseColor");
                mat.shader = shader;
                if (albedo != null) mat.SetTexture("_BaseMap", albedo);
                if (normal != null) mat.SetTexture("_BumpMap", normal);
                if (mask != null) mat.SetTexture("_MetallicGlossMap", mask);
                if (mat.HasProperty("_BaseColor")) mat.SetColor("_BaseColor", color);
                string n = mat.name.ToLowerInvariant();
                if (n.Contains("hair") || n.Contains("lash") || n.Contains("eyebrow"))
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.EnableKeyword("_ALPHATEST_ON");
                }
                EditorUtility.SetDirty(mat);
            }
        }

        static Texture Tex(Material mat, params string[] names)
        {
            foreach (var n in names)
                if (mat.HasProperty(n))
                {
                    var t = mat.GetTexture(n);
                    if (t != null) return t;
                }
            return null;
        }

        static void ConfigureSamplerRigs()
        {
            foreach (var guid in AssetDatabase.FindAssets("t:Model", new[] { Art + "/Characters/RiggedSampler" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                if (!(AssetImporter.GetAtPath(path) is ModelImporter mi)) continue;
                // Generic keeps the authored bind pose. Forcing Humanoid collapsed these meshes into spheres.
                mi.animationType = ModelImporterAnimationType.Generic;
                mi.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                mi.SaveAndReimport();
            }
        }

        static Transform Place(StringBuilder report, Transform parent, string path, Vector3 pos, float yaw, float targetHeight, string label)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            report.AppendLine("--- " + label);
            report.AppendLine("arquivo: " + path);
            if (prefab == null)
            {
                report.AppendLine("FALHA: não importou como GameObject");
                return null;
            }
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            go.name = label;
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
            int tris = CountTris(go);
            var b = WorldBounds(go);
            if (targetHeight > 0.5f && b.size.y > 0.05f && (b.size.y > 2.4f || b.size.y < 1.2f))
            {
                float s = targetHeight / b.size.y;
                go.transform.localScale = Vector3.one * s;
                b = WorldBounds(go);
            }
            float span = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if ((label.StartsWith("Pine") || label == "Coniferous") && span > 16f)
            {
                go.transform.localScale *= 14f / span;
                b = WorldBounds(go);
                if (b.size.y > 0.01f) go.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
                b = WorldBounds(go);
            }
            if (b.size.y > 0.01f)
                go.transform.position += new Vector3(0f, pos.y - b.min.y, 0f);
            b = WorldBounds(go);
            var anim = go.GetComponentInChildren<Animator>();
            bool human = anim != null && anim.avatar != null && anim.avatar.isHuman && anim.avatar.isValid;
            int clips = AnimationUtility.GetAnimationClips(go).Length;
            bool lod = go.GetComponentInChildren<LODGroup>() != null;
            report.AppendLine("tris=" + tris + " altura=" + b.size.y.ToString("0.00") + "m pegada=" + b.size.x.ToString("0.0") + "x" + b.size.z.ToString("0.0")
                + " humanoide=" + human + " clipesNoPrefab=" + clips + " LOD=" + lod);
            if (label.Contains("House") || label.Contains("Police") || label == "Farmhouse")
            {
                if (tris > 0 && tris < 80000)
                    foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                        if (mf.sharedMesh != null)
                            mf.gameObject.AddComponent<MeshCollider>().sharedMesh = mf.sharedMesh;
            }
            else if (label.StartsWith("Pine") || label == "Coniferous")
            {
                var cap = go.AddComponent<CapsuleCollider>();
                cap.center = new Vector3(0f, Mathf.Max(1f, b.size.y) * 0.5f, 0f);
                cap.height = Mathf.Max(2f, b.size.y);
                cap.radius = 0.35f;
            }
            return go.transform;
        }

        static void SampleClip(StringBuilder report, Transform go, string clipPath, float time)
        {
            if (go == null) return;
            var clips = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>()
                .Where(c => c != null && !c.name.StartsWith("__preview")).ToArray();
            if (clips.Length == 0) { report.AppendLine("clipe não encontrado: " + clipPath); return; }
            clips[0].SampleAnimation(go.gameObject, time);
            report.AppendLine("amostra de animação: " + clips[0].name + " em " + time.ToString("0.00") + "s");
        }

        static void MountArms(Transform arms)
        {
            if (arms == null) return;
            var mount = GameObject.Find("ArmsMount");
            if (mount == null) return;
            arms.SetParent(mount.transform, false);
            var b = WorldBounds(arms.gameObject);
            // Bring a centimetre-scale or oversized rig into the viewmodel.
            float h = b.size.y;
            if (h > 2.2f || (h > 0.01f && h < 0.35f))
                arms.localScale = Vector3.one * (0.55f / h);
            arms.localPosition = new Vector3(0.05f, -0.28f, 0.35f);
            arms.localRotation = Quaternion.Euler(0f, 180f, 0f);
        }

        static int CountTris(GameObject go)
        {
            int n = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null) n += mf.sharedMesh.triangles.Length / 3;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                if (smr.sharedMesh != null) n += smr.sharedMesh.triangles.Length / 3;
            return n;
        }

        static Bounds WorldBounds(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            bool any = false;
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rends)
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static int RepairUrp(GameObject root)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || root == null) return 0;
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || src.shader == null) continue;
                    string sn = src.shader.name;
                    if (sn.Contains("Universal Render Pipeline") && !sn.Contains("Error")) continue;
                    var neu = new Material(shader) { name = src.name + "_URP" };
                    Texture albedo = null;
                    foreach (var prop in src.GetTexturePropertyNames())
                    {
                        var t = src.GetTexture(prop);
                        if (t == null) continue;
                        string p = prop.ToLowerInvariant();
                        if (p.Contains("normal") || p.Contains("bump")) neu.SetTexture("_BumpMap", t);
                        else if (p.Contains("metallic") || p.Contains("occlusion") || p.Contains("mask")) neu.SetTexture("_MetallicGlossMap", t);
                        else if (albedo == null) albedo = t;
                    }
                    if (albedo != null) neu.SetTexture("_BaseMap", albedo);
                    if (src.HasProperty("_BaseColor")) neu.SetColor("_BaseColor", src.GetColor("_BaseColor"));
                    else if (src.HasProperty("_Color")) neu.SetColor("_BaseColor", src.GetColor("_Color"));
                    string mn = src.name.ToLowerInvariant();
                    if (mn.Contains("leaf") || mn.Contains("veg") || mn.Contains("pine") || mn.Contains("plant") || mn.Contains("foliage") || mn.Contains("grass") || mn.Contains("needle") || mn.Contains("alpha"))
                    {
                        neu.SetFloat("_AlphaClip", 1f);
                        neu.SetFloat("_Cutoff", 0.35f);
                        neu.EnableKeyword("_ALPHATEST_ON");
                        neu.SetFloat("_Cull", 0f);
                    }
                    mats[i] = neu;
                    changed = true;
                    n++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return n;
        }

        static void Capture(GameObject root, string file, Vector3 from, Vector3 look)
        {
            var camGo = new GameObject("ShotCam");
            camGo.transform.position = from;
            camGo.transform.LookAt(look);
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 300f;
            cam.fieldOfView = 55f;
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.enabled = false;
            var rt = new RenderTexture(1280, 720, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            bool wrote = false;
            try
            {
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(1280, 720, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, 1280, 720), 0, 0);
                tex.Apply();
                File.WriteAllBytes(file, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
                wrote = true;
            }
            catch (Exception e) { Debug.LogWarning("[Demo] captura " + file + ": " + e.Message); }
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
            Debug.Log("[Demo] captura " + (wrote ? "ok " : "falhou ") + file);
        }
    }
}
