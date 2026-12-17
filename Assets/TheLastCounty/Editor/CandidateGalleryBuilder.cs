using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Comparison gallery for the CC0 candidates in Assets/Game/Art/Candidates (buildings, yard, vegetation):
    /// one row per group, Bubba at the head of each row for scale, the CC-BY pines already in the project as a
    /// reference row. Writes a report (triangles, size, materials, textures, alpha cut-outs) and captures.
    /// Nothing is placed in the county. The scene is not added to the build.
    /// Menu: The Last County &gt; Galeria de candidatos CC0.
    /// Batch: -executeMethod TheLastCounty.EditorTools.CandidateGalleryBuilder.BuildBatch
    /// </summary>
    public static class CandidateGalleryBuilder
    {
        const string Root = "Assets/Game/Art/Candidates";
        const string ScenePath = "Assets/TheLastCounty/Scenes/CandidateGallery.unity";
        const string OutDir = "Logs/candidate-gallery";
        const string Bubba = "Assets/Game/Art/External/Characters/Bubba/Prefabs/Handyman_ver_1.prefab";
        static readonly string[] Reference =
        {
            "Assets/Game/Art/External/Vegetation/PineSet/vegetation_set_pine.glb",
            "Assets/Game/Art/External/Vegetation/Coniferous/coniferous_forest_assets_pack.glb",
        };
        static readonly string[] Groups = { "Construcoes", "Quintal", "Vegetacao" };

        class Item { public string group, path, title; public GameObject go; public Bounds b; }

        [MenuItem("The Last County/Galeria de candidatos CC0", priority = 6)]
        public static void BuildMenu()
        {
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            int n = Build();
            EditorUtility.DisplayDialog("The Last County", "Galeria pronta com " + n + " modelos.\n\nCena: " + ScenePath + "\nRelatório e fotos: " + OutDir, "OK");
        }

        public static void BuildBatch()
        {
            int n = 0;
            try { n = Build(); }
            catch (Exception e) { Debug.LogError("[Candidatos] " + e); }
            if (Application.isBatchMode) EditorApplication.Exit(n > 0 ? 0 : 1);
        }

        static int Build()
        {
            AssetDatabase.Refresh();
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            LightStage();
            var floor = Floor();
            var root = new GameObject("Candidatos").transform;
            var items = new List<Item>();
            var report = new StringBuilder();
            report.AppendLine("THE LAST COUNTY — galeria de candidatos CC0");
            report.AppendLine("Gerado em " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            report.AppendLine("Nada desta cena está no condado. Créditos: " + Root + "/CREDITS.md");
            report.AppendLine();

            float z = 0f;
            var rows = new List<(string name, List<Item> list)>();
            foreach (var g in Groups)
            {
                var list = new List<Item>();
                foreach (var path in ModelPaths(Root + "/" + g)) { var it = Spawn(g, path, root); if (it != null) list.Add(it); else report.AppendLine("FALHA ao importar " + path); }
                rows.Add((g, list));
            }
            var refList = new List<Item>();
            foreach (var path in Reference) { var it = Spawn("Referencia (CC-BY, já no projeto)", path, root); if (it != null) refList.Add(it); }
            rows.Add(("Referencia (CC-BY, já no projeto)", refList));

            foreach (var (name, list) in rows)
            {
                if (list.Count == 0) continue;
                float depth = list.Max(i => i.b.size.z);
                float x = 0f;
                var bubba = SpawnPrefab(Bubba, root);
                if (bubba != null) { bubba.name = "Bubba (escala) — " + name; Place(bubba, new Vector3(x, 0f, z)); x += 2f; }
                Sign(root, name.ToUpperInvariant(), new Vector3(-2.5f, 0.02f, z), 0.22f);
                foreach (var it in list)
                {
                    Vector3 c = it.b.center;
                    it.go.transform.position += new Vector3(x - it.b.min.x, -it.b.min.y, z - c.z);
                    it.b = BoundsOf(it.go);
                    Sign(root, it.title + "\n" + CountTris(it.go).ToString("N0", CultureInfo.InvariantCulture) + " tris", new Vector3(it.b.center.x, 0.02f, it.b.min.z - 0.6f), Mathf.Clamp(it.b.size.x * 0.012f, 0.05f, 0.14f));
                    x = it.b.max.x + Mathf.Max(1.5f, it.b.size.x * 0.25f);
                    items.Add(it);
                }
                z -= depth + 8f;
            }
            var all = BoundsOf(root.gameObject);
            floor.transform.position = new Vector3(all.center.x, -0.02f, all.center.z);
            floor.transform.localScale = new Vector3(all.size.x / 10f + 6f, 1f, all.size.z / 10f + 6f);

            var cam = new GameObject("Camera").AddComponent<Camera>();
            cam.tag = "MainCamera";
            cam.transform.position = all.center + new Vector3(all.size.x * 0.1f, all.size.magnitude * 0.35f, all.size.z * 0.6f + 10f);
            cam.transform.LookAt(all.center);

            // report
            foreach (var (name, list) in rows)
            {
                report.AppendLine(name.ToUpperInvariant());
                foreach (var it in list) report.AppendLine("- " + Describe(it));
                report.AppendLine();
            }
            report.AppendLine("Critérios: tris = custo de malha (sem LOD em nenhum candidato); materiais ≈ draw calls por instância;");
            report.AppendLine("recorte alpha = folhagem em cards (custa overdraw, não tris); memória = texturas carregadas no Editor.");

            Directory.CreateDirectory(OutDir);
            Captures(cam, rows);
            File.WriteAllText(OutDir + "/RELATORIO.txt", report.ToString());
            EditorSceneManager.SaveScene(scene, ScenePath);
            Debug.Log("[Candidatos] " + items.Count + " modelos. Relatório: " + OutDir + "/RELATORIO.txt");
            return items.Count;
        }

        static IEnumerable<string> ModelPaths(string folder)
        {
            if (!AssetDatabase.IsValidFolder(folder)) yield break;
            var seen = new HashSet<string>();
            foreach (var guid in AssetDatabase.FindAssets("t:GameObject", new[] { folder }))
            {
                string p = AssetDatabase.GUIDToAssetPath(guid);
                string ext = Path.GetExtension(p).ToLowerInvariant();
                if ((ext == ".glb" || ext == ".gltf" || ext == ".fbx") && seen.Add(p)) yield return p;
            }
        }

        static Item Spawn(string group, string path, Transform parent)
        {
            var go = SpawnPrefab(path, parent);
            if (go == null) return null;
            string t = Path.GetFileNameWithoutExtension(path);
            if (path.EndsWith(".gltf")) t = Path.GetFileName(Path.GetDirectoryName(path));
            go.name = t;
            return new Item { group = group, path = path, title = t, go = go, b = BoundsOf(go) };
        }

        static GameObject SpawnPrefab(string path, Transform parent)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (go == null) return null;
            if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            foreach (var l in go.GetComponentsInChildren<Light>(true)) UnityEngine.Object.DestroyImmediate(l);
            foreach (var c in go.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.DestroyImmediate(c);
            go.transform.SetParent(parent, true);
            return go;
        }

        static void Place(GameObject go, Vector3 at)
        {
            var b = BoundsOf(go);
            go.transform.position += new Vector3(at.x - b.center.x, at.y - b.min.y, at.z - b.center.z);
        }

        static string Describe(Item it)
        {
            var rends = it.go.GetComponentsInChildren<Renderer>(true);
            var mats = new HashSet<Material>(); var texs = new HashSet<Texture>(); bool cutout = false;
            foreach (var r in rends)
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    mats.Add(m);
                    if (m.IsKeywordEnabled("_ALPHATEST_ON") || m.renderQueue == (int)RenderQueue.AlphaTest || m.GetTag("RenderType", false) == "TransparentCutout") cutout = true;
                    foreach (var n in m.GetTexturePropertyNames()) { var tx = m.GetTexture(n); if (tx != null) texs.Add(tx); }
                }
            long mem = texs.Sum(t => UnityEngine.Profiling.Profiler.GetRuntimeMemorySizeLong(t));
            int maxTex = texs.Count == 0 ? 0 : texs.Max(t => Mathf.Max(t.width, t.height));
            var b = it.b;
            return it.title + " | " + CountTris(it.go).ToString("N0", CultureInfo.InvariantCulture) + " tris | "
                + b.size.x.ToString("0.0", CultureInfo.InvariantCulture) + " x " + b.size.z.ToString("0.0", CultureInfo.InvariantCulture) + " m, altura " + b.size.y.ToString("0.00", CultureInfo.InvariantCulture) + " m | "
                + rends.Length + " renderers, " + mats.Count + " materiais | " + texs.Count + " texturas (máx " + maxTex + " px, " + (mem / 1048576f).ToString("0.0", CultureInfo.InvariantCulture) + " MB)"
                + (cutout ? " | recorte alpha" : "") + " | " + it.path;
        }

        static void Captures(Camera cam, List<(string name, List<Item> list)> rows)
        {
            int k = 0;
            foreach (var (name, list) in rows)
            {
                if (list.Count == 0) continue;
                var b = list[0].b; foreach (var it in list) b.Encapsulate(it.b);
                Shot(cam, b.center + new Vector3(-b.size.x * 0.05f, b.size.y * 0.6f + 4f, b.size.z * 0.5f + Mathf.Max(b.size.x * 0.45f, 8f)), b.center, OutDir + "/" + (k++).ToString("00") + "_linha_" + Safe(name) + ".png");
                foreach (var it in list)
                {
                    float r = Mathf.Max(it.b.extents.magnitude, 0.4f);
                    Shot(cam, it.b.center + new Vector3(r * 1.1f, r * 0.55f, r * 1.6f), it.b.center, OutDir + "/" + (k++).ToString("00") + "_" + Safe(it.title) + ".png");
                }
            }
        }

        static void Shot(Camera cam, Vector3 pos, Vector3 look, string path)
        {
            cam.transform.position = pos; cam.transform.LookAt(look);
            cam.fieldOfView = 40f; cam.nearClipPlane = 0.02f; cam.farClipPlane = 2000f;
            var rt = RenderTexture.GetTemporary(1600, 900, 24);
            cam.targetTexture = rt; cam.Render(); cam.targetTexture = null;
            var prev = RenderTexture.active; RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0); tex.Apply();
            RenderTexture.active = prev; RenderTexture.ReleaseTemporary(rt);
            File.WriteAllBytes(path, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
        }

        static string Safe(string s) => new string(s.Select(c => char.IsLetterOrDigit(c) ? c : '_').ToArray());

        static void LightStage()
        {
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.93f, 0.84f); sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft; sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.25f;
            sun.transform.rotation = Quaternion.Euler(44f, -36f, 0f);
            RenderSettings.sun = sun;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.47f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.23f, 0.21f, 0.18f);
            RenderSettings.fog = false;
        }

        static GameObject Floor()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Chao";
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(0.44f, 0.41f, 0.35f));
                mat.SetFloat("_Smoothness", 0.04f);
                go.GetComponent<Renderer>().sharedMaterial = mat;
            }
            return go;
        }

        static void Sign(Transform parent, string text, Vector3 at, float size)
        {
            var go = new GameObject("Etiqueta");
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            go.transform.rotation = Quaternion.Euler(70f, 0f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text; tm.fontSize = 64; tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter; tm.alignment = TextAlignment.Center; tm.color = Color.white;
            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font != null)
            {
                tm.font = font;
                var mr = go.GetComponent<MeshRenderer>();
                mr.sharedMaterial = font.material;
                mr.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        static Bounds BoundsOf(GameObject go)
        {
            bool any = false; var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (r is ParticleSystemRenderer || r.GetComponent<TextMesh>() != null) continue;
                if (!any) { b = r.bounds; any = true; } else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static int CountTris(GameObject go)
        {
            int n = 0;
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true)) if (mf.sharedMesh != null) n += (int)CountIdx(mf.sharedMesh) / 3;
            foreach (var s in go.GetComponentsInChildren<SkinnedMeshRenderer>(true)) if (s.sharedMesh != null) n += (int)CountIdx(s.sharedMesh) / 3;
            return n;
        }

        static long CountIdx(Mesh m)
        {
            long n = 0;
            for (int i = 0; i < m.subMeshCount; i++) n += m.GetIndexCount(i);
            return n;
        }
    }
}
