using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Real-scale gallery of models that actually render. Batch:
    /// -executeMethod TheLastCounty.EditorTools.VisualAssetGalleryBuilder.BuildBatch
    /// </summary>
    public static class VisualAssetGalleryBuilder
    {
        const string Art = "Assets/Game/Art/External";
        const string ScenePath = VisualAssetGallery.ScenePath;
        const string OutDir = "Logs/visual-gallery";
        const string FlagPath = OutDir + "/BUILD_REQUEST.txt";

        const string PinePath = Art + "/Vegetation/PineSet/vegetation_set_pine.glb";
        const string ConiferPath = Art + "/Vegetation/Coniferous/coniferous_forest_assets_pack.glb";
        const string CarPath = Art + "/Vehicles/GenericPassengerCars/generic_passenger_cars.fbx";

        struct Item
        {
            public string Id;
            public string Title;
            public string Category;
            public GameObject Go;
            public string Note;
        }

        [InitializeOnLoadMethod]
        static void Boot()
        {
            EditorApplication.delayCall += RunIfRequested;
        }

        static void RunIfRequested()
        {
            if (!File.Exists(FlagPath)) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating)
            {
                EditorApplication.delayCall += RunIfRequested;
                return;
            }
            File.Delete(FlagPath);
            BuildInteractive();
        }

        [MenuItem("The Last County/Galeria de assets", priority = 4)]
        public static void BuildInteractive()
        {
            try { Build(false); }
            catch (Exception e)
            {
                Debug.LogException(e);
                EditorUtility.ClearProgressBar();
            }
        }

        public static void BuildBatch()
        {
            bool ok = false;
            try { ok = Build(true); }
            catch (Exception e)
            {
                Debug.LogException(e);
                ok = false;
            }
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        static bool Build(bool batch)
        {
            EditorUtility.DisplayProgressBar("Galeria", "Preparando URP", 0.02f);
            ProjectSetup.Run(false);
            if (!batch) EditorSceneManager.SaveOpenScenes();

            AssetDatabase.Refresh();
            EditorUtility.DisplayProgressBar("Galeria", "Importando pinheiros e veículos", 0.08f);
            AssetDatabase.ImportAsset(PinePath, ImportAssetOptions.ForceUpdate);
            AssetDatabase.ImportAsset(ConiferPath, ImportAssetOptions.ForceUpdate);
            if (File.Exists(CarPath))
                AssetDatabase.ImportAsset(CarPath, ImportAssetOptions.ForceUpdate);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var root = new GameObject("VisualAssetGallery");
            var view = root.AddComponent<VisualAssetGallery>();
            LightStage();
            var floor = Floor();
            var items = new List<Item>();
            var report = new StringBuilder();
            report.AppendLine("THE LAST COUNTY — galeria de assets");
            report.AppendLine("Gerado em " + DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            report.AppendLine("Cena: " + ScenePath);
            report.AppendLine("A picape procedural do jogo não foi colocada aqui.");
            report.AppendLine();

            EditorUtility.DisplayProgressBar("Galeria", "Personagens", 0.2f);
            AddCharacters(items, report);
            EditorUtility.DisplayProgressBar("Galeria", "Veículos", 0.32f);
            AddCars(items, report);
            EditorUtility.DisplayProgressBar("Galeria", "Construções", 0.42f);
            AddBuildings(items, report);
            EditorUtility.DisplayProgressBar("Galeria", "Vegetação", 0.52f);
            AddVegetation(items, report);
            EditorUtility.DisplayProgressBar("Galeria", "Objetos", 0.62f);
            AddProps(items, report);
            Rejected(report);

            var shown = items.Where(i => i.Go != null).ToList();
            EditorUtility.DisplayProgressBar("Galeria", "Materiais", 0.7f);
            int repaired = 0;
            foreach (var item in shown)
                repaired += Repair(item.Go, item.Category);
            PaintCars(shown);
            report.AppendLine();
            report.AppendLine("Materiais reescritos para URP/Lit nesta cena: " + repaired);

            EditorUtility.DisplayProgressBar("Galeria", "Organizando", 0.78f);
            var signs = new GameObject("Titulos");
            signs.transform.SetParent(root.transform, false);
            var pending = new GameObject("Pendencias");
            pending.transform.SetParent(root.transform, false);
            Layout(shown, signs.transform, pending.transform, report);

            var all = new GameObject("Modelos");
            all.transform.SetParent(root.transform, false);
            foreach (var item in shown)
                item.Go.transform.SetParent(all.transform, true);

            FitFloor(floor, all);
            PlaceCamera(view, BoundsOf(all));

            report.AppendLine();
            report.AppendLine("NA GALERIA");
            foreach (var item in shown.OrderBy(i => i.Category).ThenBy(i => i.Title))
            {
                var b = BoundsOf(item.Go);
                report.AppendLine("- [" + item.Category + "] " + item.Title
                    + " | " + b.size.y.ToString("0.00", CultureInfo.InvariantCulture) + " m de altura"
                    + " | pegada " + b.size.x.ToString("0.0", CultureInfo.InvariantCulture) + " x " + b.size.z.ToString("0.0", CultureInfo.InvariantCulture)
                    + " | " + CountTris(item.Go) + " tris"
                    + (string.IsNullOrEmpty(item.Note) ? "" : " | " + item.Note));
            }

            Directory.CreateDirectory(OutDir);
            EditorUtility.DisplayProgressBar("Galeria", "Capturas", 0.86f);
            var urp = GraphicsSettings.currentRenderPipeline as UniversalRenderPipelineAsset;
            float oldShadow = urp != null ? urp.shadowDistance : QualitySettings.shadowDistance;
            if (urp != null) urp.shadowDistance = 300f;
            QualitySettings.shadowDistance = 300f;
            try
            {
                CaptureGallery(shown, all, signs, pending, floor);
            }
            finally
            {
                if (urp != null) urp.shadowDistance = oldShadow;
                QualitySettings.shadowDistance = oldShadow;
            }

            File.WriteAllText(OutDir + "/RELATORIO.txt", report.ToString());
            EditorSceneManager.SaveScene(scene, ScenePath);
            EditorUtility.ClearProgressBar();
            Debug.Log("[Galeria] cena salva com " + shown.Count + " modelos. Relatório: " + OutDir + "/RELATORIO.txt");
            return shown.Count > 0;
        }

        static void AddCharacters(List<Item> items, StringBuilder report)
        {
            report.AppendLine("PERSONAGENS");
            string idle = Art + "/Characters/Bubba/Animations/Handyman_idle_1_animation.fbx";
            AddCharacter(items, report, "bubba_ver_1", "Bubba ver. 1", Art + "/Characters/Bubba/Prefabs/Handyman_ver_1.prefab", idle);
            AddCharacter(items, report, "bubba_ver_2", "Bubba ver. 2", Art + "/Characters/Bubba/Prefabs/Handyman_ver_2.prefab", idle);
            AddCharacter(items, report, "bubba_ver_3", "Bubba ver. 3", Art + "/Characters/Bubba/Prefabs/Handyman_ver_3.prefab", idle);
            AddCharacter(items, report, "bubba_ver_4", "Bubba ver. 4", Art + "/Characters/Bubba/Prefabs/Handyman_ver_4.prefab", idle);
            AddCharacter(items, report, "bubba_ver_5", "Bubba ver. 5", Art + "/Characters/Bubba/Prefabs/Handyman_ver_5.prefab", idle);
            AddCharacter(items, report, "bubba_full", "Bubba Full", Art + "/Characters/Bubba/Prefabs/Handyman_Full.prefab", idle);
            AddCharacter(items, report, "scavenger", "Free Scavenger", Art + "/Characters/FreeScavenger/Prefab/Scavenger Variant.prefab", Art + "/Characters/FreeScavenger/FBX/Scavenger.fbx");
            AddCharacter(items, report, "modern_female", "Modern Female", Art + "/Characters/ModernFemale/Prefabs/civilian_girl.prefab", null);
            report.AppendLine("Fora: outdoor man, rugged man e police officer. O FBX importa como esfera cinza e não entra na galeria.");
            report.AppendLine();
        }

        static void AddCharacter(List<Item> items, StringBuilder report, string id, string title, string path, string clipPath)
        {
            var go = Spawn(path);
            if (go == null)
            {
                report.AppendLine("FALHA " + title + " — não importou: " + path);
                return;
            }
            go.name = title;
            Pose(go, clipPath);
            var b = BoundsOf(go);
            string note = "";
            if (b.size.y > 0.2f && (b.size.y < 1.45f || b.size.y > 2.25f))
            {
                float before = b.size.y;
                ScaleToHeight(go, 1.8f);
                note = "altura original " + before.ToString("0.00", CultureInfo.InvariantCulture) + " m, ajustada para 1,80 m";
            }
            float h = BoundsOf(go).size.y;
            if (h < 1.2f || h > 2.5f || CountTris(go) < 500)
            {
                report.AppendLine("FORA " + title + " — não parece um personagem (altura " + h.ToString("0.00") + " m, tris " + CountTris(go) + ").");
                UnityEngine.Object.DestroyImmediate(go);
                return;
            }
            go.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
            items.Add(new Item { Id = id, Title = title, Category = "Personagens", Go = go, Note = note });
            report.AppendLine("OK " + title + " altura=" + BoundsOf(go).size.y.ToString("0.00") + " m tris=" + CountTris(go) + " " + note);
        }

        static void AddCars(List<Item> items, StringBuilder report)
        {
            report.AppendLine("VEICULOS");
            report.AppendLine("Generic passenger car pack, Comrade1280, CC-BY 4.0. Não é a picape procedural.");
            var pack = Spawn(CarPath);
            if (pack == null)
            {
                report.AppendLine("FALHA: o FBX dos carros não importou.");
                report.AppendLine();
                return;
            }
            var bodies = TopNamed(pack.transform, n => n.ToLowerInvariant().Contains("body"));
            var wheels = TopNamed(pack.transform, n => n.ToLowerInvariant().Contains("wheel"));
            report.AppendLine("corpos=" + bodies.Count + " rodas=" + wheels.Count);
            if (bodies.Count == 0)
            {
                pack.name = "Generic passenger cars";
                items.Add(new Item { Id = "carros", Title = pack.name, Category = "Veículos", Go = pack, Note = "um único objeto" });
                report.AppendLine("O FBX não separou os corpos. O pacote entrou inteiro.");
                report.AppendLine();
                return;
            }

            var groups = new List<GameObject>();
            var bodyOf = new Dictionary<Transform, GameObject>();
            foreach (var body in bodies)
            {
                string title = PrettyCar(body.name);
                var group = new GameObject(title);
                bodyOf[body] = group;
                groups.Add(group);
            }
            foreach (var wheel in wheels)
            {
                var host = Nearest(wheel, bodies);
                if (host != null) wheel.SetParent(bodyOf[host].transform, true);
            }
            foreach (var body in bodies)
                body.SetParent(bodyOf[body].transform, true);
            foreach (var r in pack.GetComponentsInChildren<Renderer>(true))
            {
                var host = Nearest(r.transform, bodies);
                if (host != null && r.transform.root == pack.transform)
                    r.transform.SetParent(bodyOf[host].transform, true);
            }
            UnityEngine.Object.DestroyImmediate(pack);

            foreach (var group in groups)
            {
                FitCar(group, report);
                if (CountTris(group) < 100)
                {
                    report.AppendLine("FORA " + group.name + " — sem malha utilizável.");
                    UnityEngine.Object.DestroyImmediate(group);
                    continue;
                }
                string id = Slug(group.name);
                items.Add(new Item { Id = id, Title = group.name, Category = "Veículos", Go = group, Note = "CC-BY Comrade1280" });
                var b = BoundsOf(group);
                report.AppendLine("OK " + group.name + " " + b.size.x.ToString("0.00") + " x " + b.size.y.ToString("0.00") + " x " + b.size.z.ToString("0.00") + " m tris=" + CountTris(group));
            }
            report.AppendLine("Ford F-150 Raptor R ficou de fora: o zip não tem licença.");
            report.AppendLine();
        }

        static void AddBuildings(List<Item> items, StringBuilder report)
        {
            report.AppendLine("CONSTRUCOES");
            AddBuilding(items, report, "casa_abandonada", "Casa abandonada", Art + "/Buildings/AbandonedHouse/casa_abandonada.glb", 0f);
            AddBuilding(items, report, "farmhouse", "Farmhouse", Art + "/Buildings/Farmhouse/farmhouse__low-poly.glb", 7.5f);
            AddBuilding(items, report, "police_station", "Police Station", Art + "/Buildings/PoliceStation/police_station.glb", 6.5f);
            report.AppendLine();
        }

        static void AddBuilding(List<Item> items, StringBuilder report, string id, string title, string path, float maxHeight)
        {
            var go = Spawn(path);
            if (go == null)
            {
                report.AppendLine("FALHA " + title);
                return;
            }
            go.name = title;
            StripHelpers(go);
            float before = BoundsOf(go).size.y;
            string note = "escala original " + before.ToString("0.00", CultureInfo.InvariantCulture) + " m";
            if (maxHeight > 0f && before > maxHeight + 1.4f)
            {
                ScaleToHeight(go, maxHeight);
                note += ", ajustada para " + maxHeight.ToString("0.0", CultureInfo.InvariantCulture) + " m para ficar na escala de uma construção rural";
            }
            else note += ", mantida";
            items.Add(new Item { Id = id, Title = title, Category = "Construções", Go = go, Note = note });
            var b = BoundsOf(go);
            report.AppendLine("OK " + title + " altura=" + b.size.y.ToString("0.00") + " pegada=" + b.size.x.ToString("0.0") + "x" + b.size.z.ToString("0.0") + " " + note);
        }

        static void AddVegetation(List<Item> items, StringBuilder report)
        {
            report.AppendLine("VEGETACAO");
            AddSplit(items, report, PinePath, "Root", "Vegetação", n => n.StartsWith("tree_pine", StringComparison.OrdinalIgnoreCase), "Pinheiro ");
            AddSplit(items, report, ConiferPath, "GLTF_SceneRootNode", "Vegetação", n =>
            {
                string l = n.ToLowerInvariant();
                return l.Contains("tree") || l.Contains("shrub") || l.Contains("sapling") || l.Contains("log");
            }, null);
            report.AppendLine();
        }

        static void AddProps(List<Item> items, StringBuilder report)
        {
            report.AppendLine("OBJETOS");
            AddSplit(items, report, ConiferPath, "GLTF_SceneRootNode", "Objetos", n => n.ToLowerInvariant().Contains("boulder"), null);
            var arms = Spawn(Art + "/Weapons/WradArms/arms.fbx");
            if (arms == null)
            {
                report.AppendLine("FALHA WRAD Arms");
            }
            else
            {
                arms.name = "WRAD Arms";
                float h = BoundsOf(arms).size.y;
                if (h > 2.2f || (h > 0.01f && h < 0.4f))
                    ScaleToHeight(arms, 0.75f);
                items.Add(new Item
                {
                    Id = "wrad_arms",
                    Title = "WRAD Arms",
                    Category = "Objetos",
                    Go = arms,
                    Note = "braços de primeira pessoa, CC0. Não é uma arma de fogo"
                });
                report.AppendLine("OK WRAD Arms altura=" + BoundsOf(arms).size.y.ToString("0.00") + " m. Não é arma.");
            }
            report.AppendLine("Móveis avulsos: nenhum modelo importado.");
            report.AppendLine("Armas de fogo: nenhum modelo com licença.");
            report.AppendLine();
        }

        static void AddSplit(List<Item> items, StringBuilder report, string path, string parentName, string category, Func<string, bool> include, string titlePrefix)
        {
            var source = Spawn(path);
            if (source == null)
            {
                report.AppendLine("FALHA " + path);
                return;
            }
            var parent = FindExact(source.transform, parentName);
            if (parent == null)
            {
                report.AppendLine("FALHA hierarquia " + parentName + " em " + path);
                UnityEngine.Object.DestroyImmediate(source);
                return;
            }
            var kids = new List<Transform>();
            foreach (Transform c in parent) kids.Add(c);
            int kept = 0;
            foreach (var child in kids)
            {
                if (!include(child.name)) continue;
                if (child.GetComponentsInChildren<Renderer>(true).Length == 0) continue;
                var go = new GameObject(child.name);
                child.SetParent(go.transform, true);
                string raw = child.name;
                FitPlant(go, raw);
                string title = string.IsNullOrEmpty(titlePrefix) ? CleanToken(raw) : titlePrefix + raw.Replace("tree_pine_", "").ToUpperInvariant();
                go.name = title;
                if (BoundsOf(go).size.magnitude < 0.05f)
                {
                    UnityEngine.Object.DestroyImmediate(go);
                    continue;
                }
                items.Add(new Item { Id = Slug(category + "_" + title), Title = title, Category = category, Go = go, Note = Path.GetFileName(path) });
                var b = BoundsOf(go);
                report.AppendLine("OK " + title + " [" + category + "] altura=" + b.size.y.ToString("0.00") + " m tris=" + CountTris(go));
                kept++;
            }
            UnityEngine.Object.DestroyImmediate(source);
            if (kept == 0) report.AppendLine("Nenhuma peça utilizável em " + path + " (" + parentName + ").");
        }

        static void Rejected(StringBuilder report)
        {
            report.AppendLine("NAO ENTRARAM");
            report.AppendLine("- Ford F-150 Raptor R: o zip não contém licença. Marca registrada. Não importada.");
            report.AppendLine("- FPS Guns 4K Pistol 2 e Rifle 1: sem licença no download.");
            report.AppendLine("- Double Barrel Shotgun: sem licença no download.");
            report.AppendLine("- Outdoor man, Rugged man, Police officer: a malha abre como esfera cinza.");
            report.AppendLine("- Aria Blake, butcher, carpenter, plague doctor, priest: sem licença.");
            report.AppendLine("- Posto de gasolina, kit modular e saloon: sem licença.");
            report.AppendLine("- Oak-pine teaser, Tree.fbx, chapéu, lanterna: sem licença.");
            report.AppendLine("- Burned Pine Stump (92 mil tris) e Pine forest hill (374 mil tris): pesados demais, mesmo com CC-BY.");
            report.AppendLine("- Quaternius fantasy: CC0, estilo fora do condado. Não importado.");
            report.AppendLine("- Móveis separados: não há modelo funcional além do entulho que já vem na casa abandonada.");
            report.AppendLine("- Picape procedural do jogo: não é um veículo importado e não está na galeria.");
        }

        static void Layout(List<Item> items, Transform signs, Transform pending, StringBuilder report)
        {
            float z = 0f;
            foreach (var cat in new[] { "Personagens", "Veículos", "Construções", "Vegetação", "Objetos" })
            {
                var row = items.Where(i => i.Category == cat).ToList();
                if (row.Count == 0)
                {
                    MakeSign(signs, cat + ": nenhum modelo funcional", new Vector3(0f, 0.02f, z), 0.16f);
                    z -= 4f;
                    continue;
                }
                MakeSign(signs, cat, new Vector3(-2.2f, 0.02f, z + 0.2f), 0.14f);
                float x = 0f;
                float back = z;
                float gap = cat == "Construções" ? 8f : cat == "Veículos" ? 3.2f : cat == "Vegetação" ? 3.5f : cat == "Personagens" ? 2.2f : 1.8f;
                foreach (var item in row)
                {
                    var go = item.Go;
                    var b = BoundsOf(go);
                    go.transform.position += new Vector3(x - b.min.x, -b.min.y, z - b.max.z);
                    b = BoundsOf(go);
                    if (cat == "Construções") ScalePost(go.transform, b);
                    Label(go.transform, item.Title, b);
                    x = b.max.x + gap;
                    if (b.min.z < back) back = b.min.z;
                }
                z = back - 7f;
            }

            float y = 2.6f;
            string[] lines =
            {
                "AVISOS — texto, não é um modelo",
                "Armas de fogo: nenhum modelo com licença.",
                "Móveis avulsos: nenhum. A casa traz o próprio entulho.",
                "Ford F-150: sem licença. Não importada.",
                "Outdoor, Rugged e Police: esfera cinza. Fora da galeria.",
                "A picape procedural do jogo não está nesta cena."
            };
            foreach (var line in lines)
            {
                var sign = MakeSign(pending, line, new Vector3(0f, y, z - 2f), 0.045f);
                sign.transform.rotation = Quaternion.Euler(0f, 180f, 0f);
                y -= 0.22f;
            }
            report.AppendLine("Fileira final em z=" + z.ToString("0.0"));
        }

        static void CaptureGallery(List<Item> items, GameObject models, GameObject signs, GameObject pending, GameObject floor)
        {
            foreach (var item in items) item.Go.SetActive(true);
            signs.SetActive(true);
            pending.SetActive(true);
            floor.SetActive(true);
            var everything = BoundsOf(models);
            everything.Encapsulate(BoundsOf(pending));
            Shot(Path.Combine(OutDir, "00_overview.png"), Overview(everything), everything.center, 1920, 1080, 50f);

            foreach (var cat in new[] { "Personagens", "Veículos", "Construções", "Vegetação", "Objetos" })
            {
                var row = items.Where(i => i.Category == cat).ToList();
                if (row.Count == 0) continue;
                foreach (var item in items) item.Go.SetActive(item.Category == cat);
                signs.SetActive(false);
                var b = Union(row);
                Shot(Path.Combine(OutDir, Slug(cat) + ".png"), Overview(b), b.center, 1920, 1080, 40f);
            }

            signs.SetActive(false);
            pending.SetActive(true);
            foreach (var item in items) item.Go.SetActive(false);
            Vector3 board = pending.transform.childCount > 0
                ? pending.transform.GetChild(pending.transform.childCount / 2).position
                : pending.transform.position;
            Shot(Path.Combine(OutDir, "90_avisos.png"), board + new Vector3(0f, 0.02f, -8.5f), board, 1600, 900, 26f);

            foreach (var item in items)
            {
                foreach (var other in items) other.Go.SetActive(other.Id == item.Id);
                signs.SetActive(false);
                pending.SetActive(false);
                SetLabels(item.Go, false);
                var b = BoundsOf(item.Go);
                string stem = Path.Combine(OutDir, item.Id);
                Vector3 look, from;
                float fov;
                Frame(item, b, "frente", out from, out look, out fov);
                Shot(stem + "_frente.png", from, look, 1280, 720, fov);
                Frame(item, b, "lado", out from, out look, out fov);
                Shot(stem + "_lado.png", from, look, 1280, 720, fov);
                Frame(item, b, "detalhe", out from, out look, out fov);
                Shot(stem + "_detalhe.png", from, look, 1280, 720, fov);
            }

            foreach (var item in items)
            {
                item.Go.SetActive(true);
                SetLabels(item.Go, true);
            }
            signs.SetActive(true);
            pending.SetActive(true);
            floor.SetActive(true);
        }

        static void Frame(Item item, Bounds b, string kind, out Vector3 from, out Vector3 look, out float fov)
        {
            Vector3 c = b.center;
            float r = Mathf.Max(b.size.x, b.size.y, b.size.z, 0.4f);
            fov = 38f;
            if (kind == "detalhe" && item.Category == "Construções")
            {
                look = new Vector3(c.x, b.min.y + 1.8f, b.max.z - Mathf.Min(1f, b.size.z * 0.05f));
                from = new Vector3(c.x + 2.2f, b.min.y + 2.1f, b.max.z + 7f);
                return;
            }
            if (kind == "detalhe" && (item.Category == "Vegetação" || item.Category == "Personagens" || item.Category == "Veículos"))
            {
                float eye = item.Category == "Personagens" ? b.min.y + b.size.y * 0.72f : b.min.y + Mathf.Clamp(b.size.y * 0.45f, 0.4f, 3f);
                look = new Vector3(c.x, eye, c.z);
                from = look + new Vector3(r * 0.28f, r * 0.12f, r * 0.42f);
                fov = 32f;
                return;
            }
            look = c + Vector3.up * (b.extents.y * 0.12f);
            if (kind == "lado")
                from = c + new Vector3(r * 0.9f, r * 0.62f + 0.6f, r * 1.15f);
            else
                from = c + new Vector3(0f, r * 0.2f, b.extents.z + r * 1.45f);
        }

        static Vector3 Overview(Bounds b)
        {
            float span = Mathf.Max(b.size.x, b.size.z, 4f);
            return b.center + new Vector3(-span * 0.08f, span * 0.62f + 6f, span * 0.95f + 8f);
        }

        static void Shot(string file, Vector3 from, Vector3 look, int w, int h, float fov)
        {
            var camGo = new GameObject("ShotCam");
            camGo.transform.position = from;
            Vector3 forward = (look - from).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 1e-6f) right = Vector3.forward;
            right.Normalize();
            Vector3 up = Vector3.Cross(forward, right).normalized;
            var basis = Matrix4x4.identity;
            basis.SetColumn(0, new Vector4(right.x, right.y, right.z, 0f));
            basis.SetColumn(1, new Vector4(up.x, up.y, up.z, 0f));
            basis.SetColumn(2, new Vector4(forward.x, forward.y, forward.z, 0f));
            camGo.transform.rotation = basis.rotation;
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = 0.05f;
            cam.farClipPlane = 2000f;
            cam.fieldOfView = fov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.64f, 0.74f, 0.82f);
            cam.enabled = false;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            try
            {
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(file, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            catch (Exception e)
            {
                Debug.LogWarning("[Galeria] captura " + file + ": " + e.Message);
            }
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        static Light LightStage()
        {
            var sunGo = new GameObject("Gallery Sun");
            var sun = sunGo.AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.94f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.72f;
            sun.shadowBias = 0.04f;
            sun.shadowNormalBias = 0.25f;
            sunGo.transform.rotation = Quaternion.Euler(46f, -38f, 0f);

            var fillGo = new GameObject("Gallery Fill");
            var fill = fillGo.AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.72f, 0.8f, 0.92f);
            fill.intensity = 0.38f;
            fill.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(18f, 148f, 0f);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.58f, 0.66f, 0.74f);
            RenderSettings.ambientEquatorColor = new Color(0.5f, 0.48f, 0.44f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.22f, 0.19f);
            RenderSettings.fog = false;
            RenderSettings.skybox = null;
            return sun;
        }

        static GameObject Floor()
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Plane);
            go.name = "Chao da galeria";
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var mat = new Material(shader);
            mat.SetColor("_BaseColor", new Color(0.46f, 0.43f, 0.37f));
            mat.SetFloat("_Smoothness", 0.04f);
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.transform.localScale = new Vector3(40f, 1f, 40f);
            go.transform.position = new Vector3(0f, -0.03f, 0f);
            return go;
        }

        static void FitFloor(GameObject floor, GameObject models)
        {
            var b = BoundsOf(models);
            floor.transform.position = new Vector3(b.center.x, -0.03f, b.center.z);
            floor.transform.localScale = new Vector3(b.size.x / 10f + 8f, 1f, b.size.z / 10f + 8f);
        }

        static void PlaceCamera(VisualAssetGallery view, Bounds b)
        {
            view.transform.position = Overview(b);
            view.transform.LookAt(b.center);
        }

        static void FitCar(GameObject go, StringBuilder report)
        {
            RebuildMeshBounds(go);
            DropOversizedRenderers(go);
            AlignCar(go);
            if (go.name.IndexOf("Wagon", System.StringComparison.OrdinalIgnoreCase) >= 0)
            {
                foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                {
                    if (IsLabel(r.gameObject)) continue;
                    report.AppendLine("  peça " + r.name + " ativo=" + r.gameObject.activeInHierarchy + " " + r.bounds.size);
                }
            }
            var b = BoundsOf(go);
            float length = Mathf.Max(b.size.x, b.size.z);
            float h = b.size.y;
            if (length < 0.05f || h < 0.05f) return;
            bool plausible = h >= 1.05f && h <= 2.35f && length >= 3.1f && length <= 6.8f;
            if (plausible) return;
            float s = h >= 0.8f && h <= 2.6f ? 4.7f / length : 1.55f / h;
            if (h * s < 0.95f || h * s > 2.5f) s = 1.55f / h;
            go.transform.localScale *= s;
            report.AppendLine(go.name + " escala " + s.ToString("0.000", CultureInfo.InvariantCulture)
                + " (original " + length.ToString("0.00", CultureInfo.InvariantCulture) + " x " + h.ToString("0.00", CultureInfo.InvariantCulture) + " m)");
        }

        static void RebuildMeshBounds(GameObject go)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (mf.sharedMesh == null || IsLabel(mf.gameObject)) continue;
                var mesh = UnityEngine.Object.Instantiate(mf.sharedMesh);
                mesh.name = mf.sharedMesh.name;
                mesh.RecalculateBounds();
                mf.sharedMesh = mesh;
            }
        }

        static void DropOversizedRenderers(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true).Where(r => !IsLabel(r.gameObject)).ToList();
            bool hasCar = rends.Any(r =>
            {
                float m = Mathf.Max(r.bounds.size.x, r.bounds.size.y, r.bounds.size.z);
                return m > 1.4f && m < 9f;
            });
            foreach (var r in rends)
            {
                var s = r.bounds.size;
                float horiz = Mathf.Max(s.x, s.z);
                float m = Mathf.Max(horiz, s.y);
                if (horiz > 9f && s.y < 0.45f)
                    r.gameObject.SetActive(false);
                else if (hasCar && m > 10f)
                    r.gameObject.SetActive(false);
            }
        }

        static void AlignCar(GameObject go)
        {
            var pts = new List<Vector3>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.gameObject.activeInHierarchy || mf.sharedMesh == null || IsLabel(mf.gameObject)) continue;
                if (HasAncestor(mf.transform, "wheel")) continue;
                var v = mf.sharedMesh.vertices;
                int step = Mathf.Max(1, v.Length / 220);
                for (int i = 0; i < v.Length; i += step)
                    pts.Add(mf.transform.TransformPoint(v[i]));
            }
            if (pts.Count < 16) return;
            Vector3 mean = Vector3.zero;
            foreach (var p in pts) mean += p;
            mean /= pts.Count;
            float xx = 0f, xy = 0f, xz = 0f, yy = 0f, yz = 0f, zz = 0f;
            foreach (var p in pts)
            {
                Vector3 d = p - mean;
                xx += d.x * d.x; xy += d.x * d.y; xz += d.x * d.z;
                yy += d.y * d.y; yz += d.y * d.z; zz += d.z * d.z;
            }
            Vector3 longAxis, midAxis, upAxis;
            Eigen3(xx, xy, xz, yy, yz, zz, out longAxis, out midAxis, out upAxis);
            if (Vector3.Dot(upAxis, Vector3.up) < 0f) upAxis = -upAxis;
            if (Vector3.Dot(upAxis, Vector3.up) < 0.995f)
                go.transform.rotation = Quaternion.FromToRotation(upAxis, Vector3.up) * go.transform.rotation;
            var flat = BoundsOf(go);
            if (flat.size.x > flat.size.z)
                go.transform.Rotate(0f, 90f, 0f, Space.World);
        }

        static void Eigen3(float xx, float xy, float xz, float yy, float yz, float zz, out Vector3 a, out Vector3 b, out Vector3 c)
        {
            float[,] m = { { xx, xy, xz }, { xy, yy, yz }, { xz, yz, zz } };
            float[,] v = { { 1f, 0f, 0f }, { 0f, 1f, 0f }, { 0f, 0f, 1f } };
            for (int iter = 0; iter < 16; iter++)
            {
                int p = 0, q = 1;
                float best = Mathf.Abs(m[0, 1]);
                if (Mathf.Abs(m[0, 2]) > best) { best = Mathf.Abs(m[0, 2]); p = 0; q = 2; }
                if (Mathf.Abs(m[1, 2]) > best) { p = 1; q = 2; }
                if (best < 1e-7f) break;
                float app = m[p, p], aqq = m[q, q], apq = m[p, q];
                float tau = (aqq - app) / (2f * apq);
                float tt = Mathf.Sign(tau) / (Mathf.Abs(tau) + Mathf.Sqrt(1f + tau * tau));
                float cos = 1f / Mathf.Sqrt(1f + tt * tt);
                float sin = tt * cos;
                for (int k = 0; k < 3; k++)
                {
                    if (k == p || k == q) continue;
                    float mkp = m[k, p], mkq = m[k, q];
                    m[k, p] = m[p, k] = cos * mkp - sin * mkq;
                    m[k, q] = m[q, k] = sin * mkp + cos * mkq;
                }
                m[p, p] = cos * cos * app - 2f * sin * cos * apq + sin * sin * aqq;
                m[q, q] = sin * sin * app + 2f * sin * cos * apq + cos * cos * aqq;
                m[p, q] = m[q, p] = 0f;
                for (int k = 0; k < 3; k++)
                {
                    float vkp = v[k, p], vkq = v[k, q];
                    v[k, p] = cos * vkp - sin * vkq;
                    v[k, q] = sin * vkp + cos * vkq;
                }
            }
            int[] idx = { 0, 1, 2 };
            System.Array.Sort(idx, (i, j) => m[j, j].CompareTo(m[i, i]));
            Vector3 Axis(int i) { return new Vector3(v[0, i], v[1, i], v[2, i]); }
            a = Axis(idx[0]);
            b = Axis(idx[1]);
            c = Axis(idx[2]);
        }

        static void FitPlant(GameObject go, string raw)
        {
            var b = BoundsOf(go);
            float h = b.size.y;
            float span = Mathf.Max(b.size.x, b.size.y, b.size.z);
            if (span < 0.02f) return;
            string n = raw.ToLowerInvariant();
            float target = 0f;
            if (n.Contains("shrub") || n.Contains("bush"))
            {
                if (h > 4f || h < 0.25f) target = 1.4f;
            }
            else if (n.Contains("sapling"))
            {
                if (h > 4f || h < 0.25f) target = 1.8f;
            }
            else if (n.Contains("log"))
            {
                if (span > 14f || span < 0.4f) target = 4.5f;
            }
            else if (n.Contains("boulder") || n.Contains("rock"))
            {
                if (span > 6f || span < 0.25f) target = 1.6f;
            }
            else if (h > 28f || h < 1.5f)
            {
                target = 12f;
            }
            if (target > 0f)
            {
                float basis = n.Contains("log") || n.Contains("boulder") ? span : Mathf.Max(h, 0.01f);
                go.transform.localScale *= target / basis;
            }
        }

        static void ScaleToHeight(GameObject go, float height)
        {
            float h = BoundsOf(go).size.y;
            if (h < 0.001f) return;
            go.transform.localScale *= height / h;
        }

        static void ScalePost(Transform parent, Bounds b)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            go.name = "Referencia 1,8 m";
            UnityEngine.Object.DestroyImmediate(go.GetComponent<Collider>());
            var mat = new Material(Shader.Find("Universal Render Pipeline/Unlit"));
            mat.SetColor("_BaseColor", new Color(0.75f, 0.16f, 0.12f));
            go.GetComponent<Renderer>().sharedMaterial = mat;
            go.GetComponent<Renderer>().shadowCastingMode = ShadowCastingMode.Off;
            go.transform.SetParent(parent, true);
            go.transform.position = new Vector3(b.min.x - 0.7f, 0.9f, b.max.z - 0.4f);
            SetLossyScale(go.transform, new Vector3(0.07f, 0.9f, 0.07f));
            MakeSign(parent, "1,8 m", go.transform.position + new Vector3(0f, 1.15f, 0.45f), 0.14f);
        }

        static void Label(Transform parent, string title, Bounds b)
        {
            float span = Mathf.Max(b.size.x, b.size.z);
            float size = Mathf.Clamp(span * 0.02f, 0.045f, 0.16f);
            var sign = MakeSign(parent, title, new Vector3(b.center.x, 0.02f, b.max.z + 0.35f), size);
            sign.transform.rotation = Quaternion.Euler(72f, 0f, 0f);
        }

        static GameObject MakeSign(Transform parent, string text, Vector3 worldPos, float size)
        {
            var root = new GameObject("Etiqueta");
            root.transform.SetParent(parent, false);
            root.transform.position = worldPos;
            root.transform.rotation = Quaternion.Euler(68f, 0f, 0f);

            var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null) font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            var tm = root.AddComponent<TextMesh>();
            tm.text = text;
            tm.font = font;
            tm.fontSize = 64;
            tm.characterSize = size;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.alignment = TextAlignment.Center;
            tm.color = Color.white;
            var mr = root.GetComponent<MeshRenderer>();
            mr.shadowCastingMode = ShadowCastingMode.Off;
            mr.receiveShadows = false;
            if (font != null)
            {
                var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default");
                if (shader == null) shader = Shader.Find("Sprites/Default");
                if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
                var mat = new Material(shader);
                Texture tex = font.material != null ? font.material.mainTexture : null;
                if (mat.HasProperty("_MainTex") && tex != null) mat.SetTexture("_MainTex", tex);
                if (mat.HasProperty("_BaseMap") && tex != null) mat.SetTexture("_BaseMap", tex);
                mat.SetColor(mat.HasProperty("_BaseColor") ? "_BaseColor" : "_Color", Color.white);
                mr.sharedMaterial = mat;
            }

            Vector3 lossy = root.transform.lossyScale;
            if (lossy.x > 0.001f && lossy.y > 0.001f && lossy.z > 0.001f)
                root.transform.localScale = new Vector3(
                    root.transform.localScale.x / lossy.x,
                    root.transform.localScale.y / lossy.y,
                    root.transform.localScale.z / lossy.z);
            return root;
        }

        static int Repair(GameObject root, string category)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || root == null) return 0;
            int n = 0;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (r.gameObject.name == "Fundo" || r.gameObject.name == "Etiqueta" || r.gameObject.name.StartsWith("Referencia")) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || src.shader == null) continue;
                    bool foliage = IsFoliage(src.name);
                    Texture albedo = FirstTexture(src, "diffuseTexture", "baseColorTexture", "_BaseMap", "_MainTex");
                    if (albedo == null) albedo = FirstTextureLoose(src);
                    Texture normal = FirstTextureLoose(src, true);
                    bool urpOk = src.shader.name.Contains("Universal Render Pipeline") && !src.shader.name.Contains("Error");
                    if (urpOk && !foliage && albedo == null) continue;
                    var neu = urpOk ? new Material(src) : new Material(shader);
                    neu.name = src.name + "_URP";
                    if (!urpOk) neu.shader = shader;
                    if (albedo != null && neu.HasProperty("_BaseMap")) neu.SetTexture("_BaseMap", albedo);
                    if (normal != null && neu.HasProperty("_BumpMap"))
                    {
                        neu.SetTexture("_BumpMap", normal);
                        neu.EnableKeyword("_NORMALMAP");
                    }
                    if (foliage)
                    {
                        neu = new Material(shader) { name = src.name + "_URP" };
                        if (albedo != null) neu.SetTexture("_BaseMap", albedo);
                        if (normal != null)
                        {
                            neu.SetTexture("_BumpMap", normal);
                            neu.EnableKeyword("_NORMALMAP");
                        }
                    }
                    if (foliage || category == "Vegetação" || (category == "Objetos" && src.name.ToLowerInvariant().Contains("boulder")))
                    {
                        if (neu.HasProperty("_BaseColor")) neu.SetColor("_BaseColor", Color.white);
                        neu.SetFloat("_Smoothness", 0.08f);
                        neu.SetFloat("_Cull", 0f);
                    }
                    if (foliage)
                    {
                        neu.SetFloat("_Surface", 0f);
                        neu.SetFloat("_AlphaClip", 1f);
                        neu.SetFloat("_Cutoff", 0.4f);
                        neu.EnableKeyword("_ALPHATEST_ON");
                        neu.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
                        neu.SetFloat("_ZWrite", 1f);
                        neu.SetFloat("_SrcBlend", (float)BlendMode.One);
                        neu.SetFloat("_DstBlend", (float)BlendMode.Zero);
                        neu.SetOverrideTag("RenderType", "TransparentCutout");
                        neu.renderQueue = (int)RenderQueue.AlphaTest;
                        neu.SetFloat("_Cull", 0f);
                    }
                    if (foliage && n < 6)
                        Debug.Log("[Galeria] folhagem " + src.name + " shader=" + src.shader.name + " albedo=" + (albedo != null ? albedo.name : "null"));
                    mats[i] = neu;
                    changed = true;
                    n++;
                }
                if (changed) r.sharedMaterials = mats;
            }
            return n;
        }

        static void PaintCars(List<Item> items)
        {
            var tex = new Dictionary<string, Texture2D>(StringComparer.OrdinalIgnoreCase);
            foreach (var guid in AssetDatabase.FindAssets("t:Texture2D", new[] { Art + "/Vehicles/GenericPassengerCars" }))
            {
                var path = AssetDatabase.GUIDToAssetPath(guid);
                var t = AssetDatabase.LoadAssetAtPath<Texture2D>(path);
                if (t != null) tex[Path.GetFileName(path)] = t;
            }
            if (tex.Count == 0) return;
            foreach (var item in items)
            {
                if (item.Category != "Veículos") continue;
                Texture2D body = null;
                foreach (var pair in new[]
                {
                    new[] { "sedan", "SedanYellow.png" },
                    new[] { "suv", "SUVBlack.png" },
                    new[] { "hatch", "HatchbackYellow.png" },
                    new[] { "wagon", "WagonBlue.png" },
                    new[] { "sport", "SportRed.png" },
                    new[] { "minivan", "MinivanRed.png" },
                    new[] { "offroad", "OffroadGreen.png" },
                    new[] { "pickup", "PickupGreen.png" },
                    new[] { "compact", "CompactBlue.png" },
                    new[] { "coupe", "CoupeBlue.png" }
                })
                {
                    if (item.Title.ToLowerInvariant().Contains(pair[0]) && tex.TryGetValue(pair[1], out var found))
                        body = found;
                }
                tex.TryGetValue("lights.jpg", out var lights);
                foreach (var r in item.Go.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.gameObject.name.StartsWith("Etiqueta") || r.gameObject.name == "Fundo") continue;
                    var mats = r.materials;
                    bool wheel = HasAncestor(r.transform, "wheel");
                    for (int i = 0; i < mats.Length; i++)
                    {
                        var m = mats[i];
                        if (m == null) continue;
                        Texture2D use = body;
                        if (wheel)
                        {
                            string key = WheelFile(r.transform);
                            if (key != null && tex.TryGetValue(key, out var wt)) use = wt;
                        }
                        else if (lights != null && (r.name + m.name).ToLowerInvariant().Contains("light"))
                            use = lights;
                        if (use == null || !m.HasProperty("_BaseMap")) continue;
                        m.SetTexture("_BaseMap", use);
                        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                        if (!wheel && m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.42f);
                        if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.04f);
                    }
                }
            }
        }

        static string WheelFile(Transform t)
        {
            while (t != null)
            {
                var match = Regex.Match(t.name, @"wheel[_\s-]*([a-hA-H])", RegexOptions.IgnoreCase);
                if (match.Success) return "wheel_" + match.Groups[1].Value + "_Diffuse.png";
                t = t.parent;
            }
            return null;
        }

        static bool HasAncestor(Transform t, string token)
        {
            while (t != null)
            {
                if (t.name.ToLowerInvariant().Contains(token)) return true;
                t = t.parent;
            }
            return false;
        }

        static bool IsFoliage(string name)
        {
            string n = name.ToLowerInvariant();
            return n.Contains("veg") || n.Contains("branch") || n.Contains("leaf") || n.Contains("needle") || n.Contains("foliage");
        }

        static Texture FirstTexture(Material mat, params string[] exact)
        {
            foreach (var name in exact)
            {
                var t = SerializedTexture(mat, name, false);
                if (t != null) return t;
                if (mat.HasProperty(name))
                {
                    var live = mat.GetTexture(name);
                    if (live != null) return live;
                }
            }
            return null;
        }

        static Texture FirstTextureLoose(Material mat, bool normals = false)
        {
            var so = new SerializedObject(mat);
            var envs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (envs == null || !envs.isArray) return null;
            for (int i = 0; i < envs.arraySize; i++)
            {
                string key = TexKey(envs.GetArrayElementAtIndex(i));
                if (string.IsNullOrEmpty(key)) continue;
                string l = key.ToLowerInvariant();
                bool normal = l.Contains("normal") || l.Contains("bump");
                if (normals != normal) continue;
                if (!normals && (l.Contains("specular") || l.Contains("gloss") || l.Contains("metal") || l.Contains("occlu") || l.Contains("rough")))
                    continue;
                var tex = envs.GetArrayElementAtIndex(i).FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                if (tex != null) return tex;
            }
            return null;
        }

        static Texture SerializedTexture(Material mat, string exact, bool unused)
        {
            var so = new SerializedObject(mat);
            var envs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (envs == null || !envs.isArray) return null;
            for (int i = 0; i < envs.arraySize; i++)
            {
                var el = envs.GetArrayElementAtIndex(i);
                if (!string.Equals(TexKey(el), exact, StringComparison.OrdinalIgnoreCase)) continue;
                return el.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
            }
            return null;
        }

        static string TexKey(SerializedProperty el)
        {
            var first = el.FindPropertyRelative("first");
            if (first == null) return null;
            if (first.propertyType == SerializedPropertyType.String) return first.stringValue;
            var name = first.FindPropertyRelative("name");
            return name != null ? name.stringValue : null;
        }

        static void Pose(GameObject go, string clipPath)
        {
            if (go == null || string.IsNullOrEmpty(clipPath)) return;
            var clip = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>()
                .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview") && c.name.ToLowerInvariant().Contains("idle"));
            if (clip == null)
                clip = AssetDatabase.LoadAllAssetsAtPath(clipPath).OfType<AnimationClip>()
                    .FirstOrDefault(c => c != null && !c.name.StartsWith("__preview"));
            if (clip == null) return;
            clip.SampleAnimation(go, 0.35f);
            foreach (var anim in go.GetComponentsInChildren<Animator>(true))
                anim.enabled = false;
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                smr.updateWhenOffscreen = true;
        }

        static GameObject Spawn(string path)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (prefab == null) return null;
            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            if (go != null && PrefabUtility.IsPartOfPrefabInstance(go))
                PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            if (go != null) StripHelpers(go);
            return go;
        }

        static void StripHelpers(GameObject go)
        {
            foreach (var light in go.GetComponentsInChildren<Light>(true))
                UnityEngine.Object.DestroyImmediate(light);
            foreach (var cam in go.GetComponentsInChildren<Camera>(true))
                UnityEngine.Object.DestroyImmediate(cam);
        }

        static List<Transform> TopNamed(Transform root, Func<string, bool> match)
        {
            var all = root.GetComponentsInChildren<Transform>(true).Where(t => t != root && match(t.name)).ToList();
            return all.Where(t => !all.Any(p => p != t && t.IsChildOf(p))).ToList();
        }

        static Transform Nearest(Transform t, List<Transform> hosts)
        {
            Transform best = null;
            float bestD = float.MaxValue;
            Vector3 p = t.position;
            foreach (var h in hosts)
            {
                float d = Horizontal(p, BoundsOf(h.gameObject));
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        static float Horizontal(Vector3 p, Bounds b)
        {
            float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
            float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
            return dx * dx + dz * dz;
        }

        static Transform FindExact(Transform root, string name)
        {
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t.name == name) return t;
            return null;
        }

        static string PrettyCar(string bodyName)
        {
            string n = bodyName.Replace("Body", "").Replace("body", "").Trim();
            if (n.Length == 0) n = bodyName;
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(n.ToLowerInvariant());
        }

        static string CleanToken(string raw)
        {
            string n = Regex.Replace(raw, @"[_ ]?\d+$", "");
            n = Regex.Replace(n, "([a-z])([A-Z])", "$1 $2");
            n = n.Replace('_', ' ').Trim();
            return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(n.ToLowerInvariant());
        }

        static void SetLossyScale(Transform t, Vector3 lossyTarget)
        {
            Vector3 lossy = t.lossyScale;
            t.localScale = new Vector3(
                lossy.x > 0.0001f ? t.localScale.x * lossyTarget.x / lossy.x : lossyTarget.x,
                lossy.y > 0.0001f ? t.localScale.y * lossyTarget.y / lossy.y : lossyTarget.y,
                lossy.z > 0.0001f ? t.localScale.z * lossyTarget.z / lossy.z : lossyTarget.z);
        }

        static void SetLabels(GameObject go, bool on)
        {
            foreach (var t in go.GetComponentsInChildren<Transform>(true))
                if (t.name == "Etiqueta") t.gameObject.SetActive(on);
        }

        static bool IsLabel(GameObject go)
        {
            for (var t = go.transform; t != null; t = t.parent)
                if (t.name == "Etiqueta" || t.name == "Fundo") return true;
            return false;
        }

        static string Slug(string s)
        {
            var sb = new StringBuilder();
            foreach (char c in s.ToLowerInvariant())
            {
                if ((c >= 'a' && c <= 'z') || (c >= '0' && c <= '9')) sb.Append(c);
                else if (sb.Length == 0 || sb[sb.Length - 1] != '_') sb.Append('_');
            }
            return sb.ToString().Trim('_');
        }

        static Bounds Union(List<Item> items)
        {
            bool any = false;
            Bounds b = new Bounds();
            foreach (var item in items)
            {
                if (item.Go == null) continue;
                var ib = BoundsOf(item.Go);
                if (!any) { b = ib; any = true; }
                else b.Encapsulate(ib);
            }
            return b;
        }

        static Bounds BoundsOf(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            bool any = false;
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in rends)
            {
                if (!r.gameObject.activeInHierarchy || IsLabel(r.gameObject) || r is ParticleSystemRenderer) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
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
    }
}
