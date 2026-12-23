using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Small, reversible dressing pass. Adds four parked cars on Blackwood's main street
    /// and a short stretch of scanned pines north of the chapel. The same pass also replaces
    /// the blocky parked cars in Blackwood, at the Petro 9 and in the Hale yard. The drivable
    /// truck is dressed separately. Remove the call in WorldBuilder.Build to take the dressing back out.
    /// </summary>
    /// <summary>Which car of the pack a procedural car should become (model name part, paint file), when it matters to the story.</summary>
    public class CarLook : MonoBehaviour { public string model; public string paint; }

    public static class ExternalWorldDressing
    {
        public const string RootName = "ExternalDressing";
        public static bool Enabled = true;

        /// <summary>Woods edge east of Trilha do Bosque, north of the chapel. x 24–54, z 148–178.</summary>
        public static readonly Rect Grove = new Rect(24f, 148f, 30f, 30f);

        public static int LastTris;
        public static int LastRenderers;
        public static double LastPlaceMs;
        public static string LastReport = "";

        const string CarPath = "Assets/Game/Art/External/Vehicles/GenericPassengerCars/generic_passenger_cars.fbx";
        const string CarTex = "Assets/Game/Art/External/Vehicles/GenericPassengerCars/textures";
        const string PinePath = "Assets/Game/Art/External/Vegetation/PineSet/vegetation_set_pine.glb";
        const string FirPath = "Assets/Game/Art/External/Vegetation/Coniferous/coniferous_forest_assets_pack.glb";

        struct Park
        {
            public string Key;
            public string File;
            public float X, Z, Yaw;
        }

        // South of the sidewalk (z ≈ -6.6) and north of it, clear of porches and of the two procedural cars.
        static readonly Park[] Parks =
        {
            new Park { Key = "sedan", File = "SedanYellow.png", X = -82f, Z = 11.0f, Yaw = 2f },
            new Park { Key = "pickup", File = "PickupGreen.png", X = 80f, Z = 11.2f, Yaw = -3f },
            new Park { Key = "suv", File = "SUVBlack.png", X = -6f, Z = -12.6f, Yaw = 1f },
            new Park { Key = "wagon", File = "WagonBlue.png", X = 50f, Z = -12.4f, Yaw = -2f },
        };

        public static bool Active()
        {
            if (!Enabled) return false;
            string flag = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "visual-world", "OFF.txt"));
            return !File.Exists(flag);
        }

        public static void Reserve(Vegetation veg)
        {
            if (!Active() || veg == null) return;
            if (!veg.NoVegetation.Contains(Grove)) veg.NoVegetation.Add(Grove);
        }

        public static void Place(Transform world)
        {
            LastTris = 0;
            LastRenderers = 0;
            LastReport = "";
            if (!Active() || world == null) return;
            var report = new StringBuilder();
            var rootGo = new GameObject(RootName);
            rootGo.transform.SetParent(world, false);
            var clock = Stopwatch.StartNew();
            try { PlaceCars(rootGo.transform, report); }
            catch (Exception e)
            {
                report.AppendLine("FALHA carros: " + e.Message);
                UnityEngine.Debug.LogError("[External] carros: " + e);
            }
            try { PlaceGrove(rootGo.transform, report); }
            catch (Exception e)
            {
                report.AppendLine("FALHA bosque: " + e.Message);
                UnityEngine.Debug.LogError("[External] bosque: " + e);
            }
            try { DressProcedural(world, report); }
            catch (Exception e)
            {
                report.AppendLine("FALHA carros da cidade: " + e.Message);
                UnityEngine.Debug.LogError("[External] carros da cidade: " + e);
            }
            try { CountyScenery.Place(world, report); }
            catch (Exception e)
            {
                report.AppendLine("FALHA cenário CC0: " + e.Message);
                UnityEngine.Debug.LogError("[External] cenário CC0: " + e);
            }
            clock.Stop();
            LastPlaceMs = clock.Elapsed.TotalMilliseconds;
            Count(rootGo, ref LastTris, ref LastRenderers);
            report.AppendLine("tris=" + LastTris + " renderers=" + LastRenderers + " ms=" + LastPlaceMs.ToString("0"));
            LastReport = report.ToString();
            UnityEngine.Debug.Log("[External]\n" + LastReport);
        }

        static void PlaceCars(Transform root, StringBuilder report)
        {
            var pack = Load(CarPath);
            if (pack == null)
            {
                report.AppendLine("Carros: FBX não encontrado.");
                return;
            }
            var bodies = Top(pack.transform, n => n.ToLowerInvariant().Contains("body"));
            var wheels = Top(pack.transform, n => n.ToLowerInvariant().Contains("wheel"));
            report.AppendLine("corpos=" + bodies.Count + " rodas=" + wheels.Count);
            if (bodies.Count == 0)
            {
                Gone(pack);
                return;
            }
            var groups = new Dictionary<Transform, GameObject>();
            foreach (var body in bodies)
            {
                var group = new GameObject(body.name);
                group.transform.SetParent(root, false);
                groups[body] = group;
            }
            foreach (var wheel in wheels)
            {
                var host = Nearest(wheel, bodies);
                if (host != null) wheel.SetParent(groups[host].transform, true);
            }
            foreach (var body in bodies)
                body.SetParent(groups[body].transform, true);
            foreach (var r in pack.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(pack.transform) && r.transform != pack.transform)
                {
                    var host = Nearest(r.transform, bodies);
                    if (host != null) r.transform.SetParent(groups[host].transform, true);
                }
            }
            Gone(pack);

            foreach (var park in Parks)
            {
                GameObject group = null;
                foreach (var pair in groups)
                {
                    if (pair.Key.name.ToLowerInvariant().Contains(park.Key)) { group = pair.Value; break; }
                }
                if (group == null)
                {
                    report.AppendLine("AUSENTE " + park.Key);
                    continue;
                }
                groups.Remove(BodyOf(groups, group));
                FaceForward(group, report);
                FitCar(group);
                FaceForward(group, null);
                // these spots were laid out for a car lying along X
                group.transform.Rotate(0f, 90f + park.Yaw, 0f, Space.World);
                Repair(group, false);
                Paint(group, park.File);
                float y = WorldMap.GroundHeight(park.X, park.Z);
                Seat(group, new Vector3(park.X, y, park.Z));
                var b = BoundsOf(group);
                Box(root, b, "Colisor " + park.Key, false);
                report.AppendLine(park.Key + " em (" + park.X.ToString("0.0") + ", " + park.Z.ToString("0.0")
                    + ") bounds " + b.size.x.ToString("0.00") + " x " + b.size.y.ToString("0.00") + " x " + b.size.z.ToString("0.00")
                    + " base z " + b.min.z.ToString("0.00") + ".." + b.max.z.ToString("0.00"));
            }
            foreach (var pair in groups)
                if (pair.Value != null) Gone(pair.Value);
        }

        /// <summary>
        /// Replaces every blocky parked car of the county with a car of the pack: Blackwood, the gas stations, the farms,
        /// Ashford, the valley, the roadside, the hideouts and the story cars (the Parrish station wagon becomes the pack's
        /// wagon, painted white as the story says, see <see cref="CarLook"/>). Only the look changes: colliders, clues and
        /// positions stay the procedural car's. The drivable truck is dressed separately.
        /// </summary>
        static void DressProcedural(Transform world, StringBuilder report)
        {
            var templates = CarTemplates(world, report, out var holder);
            if (templates == null) return;
            int swapped = 0, cars = 0;
            foreach (var t in world.GetComponentsInChildren<Transform>(true))
            {
                if (t.name != "Car" && t.name != "Pickup" && t.name != "PoliceCar") continue;
                if (Under(t, "ExternalCarTemplates")) continue;
                if (Shell(t, templates, ref cars, report)) swapped++;
            }
            Gone(holder);
            report.AppendLine("carros da cidade trocados=" + swapped);
        }

        /// <summary>
        /// Ashford's traffic (AshfordLife) is built after the world, so the pass above never saw it. This gives the
        /// moving cars the same realistic shells (sedans, SUVs, pickups): only the look changes, their colliders,
        /// routes and movement stay the procedural car's. Returns how many cars got a shell.
        /// </summary>
        public static int DressTraffic(Transform root)
        {
            if (!Active() || root == null) return 0;
            var report = new StringBuilder();
            int swapped = 0, cars = 1;
            try
            {
                var templates = CarTemplates(root, report, out var holder);
                if (templates == null) { UnityEngine.Debug.Log("[External] tráfego: " + report); return 0; }
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    if (t.name != "Car" && t.name != "Pickup" && t.name != "PoliceCar") continue;
                    if (Shell(t, templates, ref cars, report)) swapped++;
                }
                Gone(holder);
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError("[External] tráfego: " + e);
            }
            LastTrafficSwapped = swapped;
            UnityEngine.Debug.Log("[External] tráfego de Ashford trocados=" + swapped + "\n" + report);
            return swapped;
        }

        /// <summary>Tests: how many traffic cars got a realistic shell.</summary>
        public static int LastTrafficSwapped;

        static List<GameObject> CarTemplates(Transform parent, StringBuilder report, out GameObject holder)
        {
            holder = null;
            var pack = Load(CarPath);
            if (pack == null)
            {
                report.AppendLine("Carros da cidade: FBX não encontrado.");
                return null;
            }
            var bodies = Top(pack.transform, n => n.ToLowerInvariant().Contains("body"));
            var wheels = Top(pack.transform, n => n.ToLowerInvariant().Contains("wheel"));
            if (bodies.Count == 0)
            {
                Gone(pack);
                report.AppendLine("Carros da cidade: nenhum corpo.");
                return null;
            }
            holder = new GameObject("ExternalCarTemplates");
            holder.transform.SetParent(parent, false);
            holder.transform.position = new Vector3(0f, -400f, 0f);
            var groups = new Dictionary<Transform, GameObject>();
            foreach (var body in bodies)
            {
                var group = new GameObject(body.name);
                group.transform.SetParent(holder.transform, false);
                groups[body] = group;
            }
            foreach (var wheel in wheels)
            {
                var host = Nearest(wheel, bodies);
                if (host != null) wheel.SetParent(groups[host].transform, true);
            }
            foreach (var body in bodies)
                body.SetParent(groups[body].transform, true);
            foreach (var r in pack.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(pack.transform) && r.transform != pack.transform)
                {
                    var host = Nearest(r.transform, bodies);
                    if (host != null) r.transform.SetParent(groups[host].transform, true);
                }
            }
            Gone(pack);

            var templates = new List<GameObject>();
            foreach (var pair in groups)
            {
                var group = pair.Value;
                if (group == null) continue;
                if (group.name.Trim().Equals("Body", StringComparison.OrdinalIgnoreCase)) continue;
                FaceForward(group, report);
                FitCar(group);
                FaceForward(group, null);   // FitCar may turn it by 90 degrees; the front goes back to +Z
                Repair(group, false);
                templates.Add(group);
            }
            return templates;
        }

        static bool Shell(Transform t, List<GameObject> templates, ref int cars, StringBuilder report)
        {
            if (t.Find("ExternalShell") != null) return false;
            // a car kept switched off (a reserve rider, the pooled patrol car, a road-event car) has empty renderer
            // bounds, and its shell was dropped as "sem tamanho": switched on just while it is dressed
            bool wasOff = !t.gameObject.activeSelf;
            if (wasOff) t.gameObject.SetActive(true);
            // fitted with the car standing level: on a slope the box around the tilted shell reaches below its wheels, and the
            // shell was lifted by that much (cars parked on a hill, and every pooled one, hung in the air)
            var stood = t.rotation; t.rotation = Quaternion.identity;
            try { return ShellNow(t, templates, ref cars, report); }
            finally { t.rotation = stood; if (wasOff) t.gameObject.SetActive(false); }
        }

        static bool ShellNow(Transform t, List<GameObject> templates, ref int cars, StringBuilder report)
        {
            var look = t.GetComponent<CarLook>();
            string want = look != null && !string.IsNullOrEmpty(look.model) ? look.model : t.name == "Pickup" ? "pickup" : t.name == "PoliceCar" ? "suv" : null;
            GameObject src = null;
            if (want != null)
            {
                foreach (var g in templates)
                    if (g.name.ToLowerInvariant().Contains(want)) { src = g; break; }
            }
            if (src == null && templates.Count > 0)
            {
                for (int k = 0; k < templates.Count; k++)
                {
                    var g = templates[(cars + k) % templates.Count];
                    string n = g.name.ToLowerInvariant();
                    if (n.Contains("pickup")) continue;
                    src = g;
                    break;
                }
                if (src == null) src = templates[cars % templates.Count];
                cars++;
            }
            if (src == null) return false;
            var shell = UnityEngine.Object.Instantiate(src, t, false);
            shell.name = "ExternalShell";
            shell.SetActive(true);
            shell.transform.localRotation = src.transform.rotation;   // the template's world turn, now relative to the car
            shell.transform.localPosition = Vector3.zero;
            shell.transform.localScale = src.transform.localScale;   // the template's front is +Z, the car's front too
            Paint(shell, look != null && !string.IsNullOrEmpty(look.paint) ? look.paint : PaintFile(t.name == "PoliceCar" ? "suv" : src.name));
            var b = BoundsOf(shell);
            if (Mathf.Max(b.size.x, b.size.y, b.size.z) < 1f || b.size.y > 4.2f || Mathf.Max(b.size.x, b.size.z) > 9f)
            {
                Gone(shell);
                report.AppendLine("pulou " + t.name + " (modelo sem tamanho)");
                return false;
            }
            shell.transform.position += new Vector3(t.position.x - b.center.x, t.position.y - b.min.y, t.position.z - b.center.z);
            foreach (var c in shell.GetComponentsInChildren<Collider>(true)) c.enabled = false;
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(shell.transform)) continue;
                if (r.gameObject.name == "barR" || r.gameObject.name == "barB") continue;
                r.enabled = false;
            }
            CarWheels.Rig(t, shell.transform);
            report.AppendLine("trocou " + t.name + " por " + src.name + " em (" + t.position.x.ToString("0") + ", " + t.position.z.ToString("0") + ")");
            return true;
        }

        /// <summary>
        /// Turns a car of the pack so its front points to world +Z. The pack's bodies stand at odd angles (143, 35, -108
        /// degrees...), so the long axis comes from the body's own vertices (principal axis on the ground plane), and the
        /// front is the lower end: hood and grille against a taller trunk, hatch, tailgate or bed (checked on all ten
        /// bodies in Blender: it holds for each, the coupe included).
        /// </summary>
        static void FaceForward(GameObject group, StringBuilder report)
        {
            var pts = new List<Vector3>();
            for (int pass = 0; pass < 2 && pts.Count < 16; pass++)
                foreach (var mf in group.GetComponentsInChildren<MeshFilter>(true))
                {
                    if (mf.sharedMesh == null || !mf.sharedMesh.isReadable || HasWheel(mf.transform)) continue;
                    // the body mesh only: the pack's 21 m ground disc (Cylinder001) is handed to a nearby car until FitCar
                    // drops it. Second pass, if no mesh is named "body": any part smaller than a car.
                    var r = mf.GetComponent<Renderer>();
                    if (pass == 0 ? !mf.name.ToLowerInvariant().Contains("body") : (r == null || r.bounds.size.magnitude > 9f)) continue;
                    // every vertex: the pickup's and the sedan's ends differ by ~5 cm, sampling could miss the tallest point
                    foreach (var v in mf.sharedMesh.vertices) pts.Add(mf.transform.TransformPoint(v));
                }
            if (pts.Count < 16) { report?.AppendLine("frente de " + group.name + ": malha ilegível"); return; }
            Vector3 mean = Vector3.zero;
            foreach (var p in pts) mean += p;
            mean /= pts.Count;
            float sxx = 0f, sxz = 0f, szz = 0f;
            foreach (var p in pts) { float dx = p.x - mean.x, dz = p.z - mean.z; sxx += dx * dx; sxz += dx * dz; szz += dz * dz; }
            float a = 0.5f * Mathf.Atan2(2f * sxz, sxx - szz);
            // The body's PCA leans 4-8 deg toward the dense interior of some bodies (coupe, sedan, wagon, compact), and a
            // rounded body has no sharp narrowest direction either. The four wheel centres are an exact rectangle: its
            // long side is the car's real axis.
            var wc = new List<Vector3>();
            foreach (var mf in group.GetComponentsInChildren<MeshFilter>(true))
                if (mf.sharedMesh != null && HasWheel(mf.transform)) wc.Add(mf.transform.TransformPoint(mf.sharedMesh.bounds.center));
            bool byWheels = false;
            if (wc.Count == 4)
            {
                Vector3 wm = (wc[0] + wc[1] + wc[2] + wc[3]) * 0.25f;
                float wxx = 0f, wxz = 0f, wzz = 0f;
                foreach (var p in wc) { float dx = p.x - wm.x, dz = p.z - wm.z; wxx += dx * dx; wxz += dx * dz; wzz += dz * dz; }
                if (Mathf.Abs(wxx - wzz) + Mathf.Abs(wxz) > 0.05f) { a = 0.5f * Mathf.Atan2(2f * wxz, wxx - wzz); byWheels = true; }
            }
            var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
            float lo = float.MaxValue, hi = float.MinValue;
            foreach (var p in pts) { float k = Vector3.Dot(p - mean, d); lo = Mathf.Min(lo, k); hi = Mathf.Max(hi, k); }
            float slab = (hi - lo) * 0.12f, topHi = float.MinValue, topLo = float.MinValue;
            foreach (var p in pts)
            {
                float k = Vector3.Dot(p - mean, d);
                if (k > hi - slab) topHi = Mathf.Max(topHi, p.y);
                if (k < lo + slab) topLo = Mathf.Max(topLo, p.y);
            }
            Vector3 front = topHi < topLo ? d : -d;
            float yaw = Mathf.Atan2(front.x, front.z) * Mathf.Rad2Deg;
            group.transform.RotateAround(new Vector3(mean.x, 0f, mean.z), Vector3.up, -yaw);
            report?.AppendLine("frente de " + group.name + ": girou " + (-yaw).ToString("0") + " graus, eixo " + (byWheels ? "das rodas" : "da carroceria") + " (topo das pontas "
                + Mathf.Min(topHi, topLo).ToString("0.00") + " / " + Mathf.Max(topHi, topLo).ToString("0.00") + ")");
        }

        static void AimAlong(GameObject shell, Transform parent)
        {
            for (int n = 0; n < 4; n++)
            {
                var b = BoundsOf(shell);
                var c = b.center;
                var e = b.extents;
                float minF = float.MaxValue, maxF = float.MinValue, minS = float.MaxValue, maxS = float.MinValue;
                for (int i = 0; i < 8; i++)
                {
                    var p = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                    float f = Vector3.Dot(p, parent.forward);
                    float s = Vector3.Dot(p, parent.right);
                    if (f < minF) minF = f;
                    if (f > maxF) maxF = f;
                    if (s < minS) minS = s;
                    if (s > maxS) maxS = s;
                }
                if (maxF - minF + 0.2f >= maxS - minS) break;
                shell.transform.Rotate(0f, 90f, 0f, Space.Self);
            }
        }

        static bool Under(Transform t, string ancestor)
        {
            while (t != null)
            {
                if (t.name == ancestor) return true;
                t = t.parent;
            }
            return false;
        }

        static string PaintFile(string bodyName)
        {
            string n = bodyName.ToLowerInvariant();
            if (n.Contains("pickup")) return "PickupGreen.png";
            if (n.Contains("suv")) return "SUVWhite.png";
            if (n.Contains("wagon")) return "WagonGrey.png";
            if (n.Contains("offroad")) return "OffroadBlue.png";
            if (n.Contains("coupe")) return "CoupeGreen.png";
            if (n.Contains("hatch")) return "HatchbackBlue.png";
            if (n.Contains("sport")) return "SportRed.png";
            if (n.Contains("minivan") || n.Contains("van")) return "MinivanRed.png";
            if (n.Contains("compact")) return "CompactBlue.png";
            return "SedanBlue.png";
        }

        static Transform BodyOf(Dictionary<Transform, GameObject> groups, GameObject group)
        {
            foreach (var pair in groups)
                if (pair.Value == group) return pair.Key;
            return null;
        }

        static void PlaceGrove(Transform root, StringBuilder report)
        {
            var pines = Load(PinePath);
            var firs = Load(FirPath);
            var made = new List<GameObject>();
            if (pines != null)
            {
                var split = FindDeep(pines.transform, "Root") ?? pines.transform;
                Take(split, made, "tree_pine_A");
                Take(split, made, "tree_pine_B");
                Take(split, made, "tree_pine_C");
                Gone(pines);
            }
            else report.AppendLine("Pinheiros: GLB não encontrado.");
            if (firs != null)
            {
                var split = FindDeep(firs.transform, "GLTF_SceneRootNode") ?? firs.transform;
                TakeMatch(split, made, n =>
                {
                    string l = n.ToLowerInvariant();
                    return l.Contains("fir") && !l.Contains("dead") && !l.Contains("sapling");
                });
                TakeMatch(split, made, n => n.ToLowerInvariant().Contains("shrub"));
                Gone(firs);
            }
            if (made.Count == 0)
            {
                report.AppendLine("Bosque: nenhum modelo extraído.");
                return;
            }

            Vector3[] spots =
            {
                new Vector3(30f, 0f, 156f),
                new Vector3(44f, 0f, 166f),
                new Vector3(36f, 0f, 172f),
                new Vector3(50f, 0f, 154f),
                new Vector3(42f, 0f, 160f),
            };
            float[] yaws = { 18f, 140f, 255f, 70f, 200f };
            for (int i = 0; i < made.Count; i++)
            {
                var go = made[i];
                go.transform.SetParent(root, true);
                Repair(go, true);
                var b0 = BoundsOf(go);
                string n = go.name.ToLowerInvariant();
                if (n.Contains("shrub") && (b0.size.y > 4f || b0.size.y < 0.25f))
                    go.transform.localScale *= 1.4f / Mathf.Max(b0.size.y, 0.01f);
                else if (!n.Contains("shrub") && b0.size.y > 24f)
                    go.transform.localScale *= 16f / b0.size.y;
                var spot = spots[Mathf.Min(i, spots.Length - 1)];
                go.transform.Rotate(0f, yaws[Mathf.Min(i, yaws.Length - 1)], 0f, Space.World);
                float gy = WorldMap.GroundHeight(spot.x, spot.z);
                Seat(go, new Vector3(spot.x, gy, spot.z));
                var b = BoundsOf(go);
                Box(root, b, "Tronco " + go.name, true);
                report.AppendLine(go.name + " em (" + spot.x.ToString("0") + ", " + spot.z.ToString("0")
                    + ") altura " + b.size.y.ToString("0.00") + " m");
            }
        }

        static void Take(Transform split, List<GameObject> into, string exact)
        {
            TakeMatch(split, into, n => string.Equals(n, exact, StringComparison.OrdinalIgnoreCase));
        }

        static void TakeMatch(Transform split, List<GameObject> into, Func<string, bool> match)
        {
            if (split == null) return;
            for (int i = 0; i < split.childCount; i++)
            {
                var c = split.GetChild(i);
                if (!match(c.name)) continue;
                var go = new GameObject(c.name);
                c.SetParent(go.transform, true);
                into.Add(go);
                return;
            }
        }

        static void FitCar(GameObject go)
        {
            RebuildMeshBounds(go);
            DropOversized(go);
            AlignCar(go);
            var b = BoundsOf(go);
            float length = Mathf.Max(b.size.x, b.size.z);
            float h = b.size.y;
            if (length < 0.05f || h < 0.05f) return;
            if (h >= 1.05f && h <= 2.35f && length >= 3.1f && length <= 6.8f) return;
            float s = h >= 0.8f && h <= 2.6f ? 4.7f / length : 1.55f / h;
            if (h * s < 0.95f || h * s > 2.5f) s = 1.55f / Mathf.Max(h, 0.01f);
            go.transform.localScale *= s;
        }

        static void RebuildMeshBounds(GameObject go)
        {
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                var mesh = mf.sharedMesh;
                if (mesh == null || !mesh.isReadable) continue;
                var copy = UnityEngine.Object.Instantiate(mesh);
                copy.name = mesh.name;
                copy.RecalculateBounds();
                mf.sharedMesh = copy;
            }
        }

        static void DropOversized(GameObject go)
        {
            var rends = go.GetComponentsInChildren<Renderer>(true);
            bool hasCar = false;
            foreach (var r in rends)
            {
                float m = Mathf.Max(r.bounds.size.x, r.bounds.size.y, r.bounds.size.z);
                if (m > 1.4f && m < 9f) { hasCar = true; break; }
            }
            foreach (var r in rends)
            {
                var s = r.bounds.size;
                float horiz = Mathf.Max(s.x, s.z);
                float m = Mathf.Max(horiz, s.y);
                if (horiz > 9f && s.y < 0.45f) r.gameObject.SetActive(false);
                else if (hasCar && m > 10f) r.gameObject.SetActive(false);
            }
        }

        static void AlignCar(GameObject go)
        {
            var pts = new List<Vector3>();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!mf.gameObject.activeInHierarchy || mf.sharedMesh == null || !mf.sharedMesh.isReadable) continue;
                if (HasWheel(mf.transform)) continue;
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
            Vector3 upAxis;
            EigenUp(xx, xy, xz, yy, yz, zz, out upAxis);
            if (Vector3.Dot(upAxis, Vector3.up) < 0f) upAxis = -upAxis;
            if (Vector3.Dot(upAxis, Vector3.up) < 0.995f)
                go.transform.rotation = Quaternion.FromToRotation(upAxis, Vector3.up) * go.transform.rotation;
            var flat = BoundsOf(go);
            if (flat.size.x > flat.size.z)
                go.transform.Rotate(0f, 90f, 0f, Space.World);
        }

        static void EigenUp(float xx, float xy, float xz, float yy, float yz, float zz, out Vector3 up)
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
            int small = 0;
            if (m[1, 1] < m[small, small]) small = 1;
            if (m[2, 2] < m[small, small]) small = 2;
            up = new Vector3(v[0, small], v[1, small], v[2, small]);
        }

        static void Seat(GameObject go, Vector3 spot)
        {
            var b = BoundsOf(go);
            if (b.size.sqrMagnitude < 0.0001f)
            {
                go.transform.position = spot;
                return;
            }
            go.transform.position += new Vector3(spot.x - b.center.x, spot.y - b.min.y, spot.z - b.center.z);
        }

        static void Box(Transform root, Bounds b, string name, bool trunk)
        {
            if (b.size.sqrMagnitude < 0.01f) return;
            var go = new GameObject(name);
            go.transform.SetParent(root, false);
            go.transform.rotation = Quaternion.identity;
            go.transform.position = b.center;
            if (trunk)
            {
                var cap = go.AddComponent<CapsuleCollider>();
                cap.direction = 1;
                cap.height = Mathf.Max(b.size.y, 1.2f);
                cap.radius = 0.38f;
                cap.center = Vector3.zero;
            }
            else
            {
                var box = go.AddComponent<BoxCollider>();
                box.size = new Vector3(b.size.x * 0.92f, Mathf.Max(0.4f, b.size.y * 0.9f), b.size.z * 0.92f);
            }
        }

        static void Repair(GameObject root, bool foliageSet)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null || root == null) return;
            foreach (var r in root.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var mats = r.sharedMaterials;
                bool changed = false;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null || src.shader == null) continue;
                    bool foliage = foliageSet || IsFoliage(src.name);
                    Texture albedo = FirstTexture(src);
                    Texture normal = FirstNormal(src);
                    bool urpOk = src.shader.name.Contains("Universal Render Pipeline") && !src.shader.name.Contains("Error");
                    if (urpOk && !foliage && albedo == null) continue;
                    Material neu = foliage || !urpOk ? new Material(shader) : new Material(src);
                    neu.name = src.name + "_URP";
                    if (albedo != null && neu.HasProperty("_BaseMap")) neu.SetTexture("_BaseMap", albedo);
                    if (normal != null && neu.HasProperty("_BumpMap"))
                    {
                        neu.SetTexture("_BumpMap", normal);
                        neu.EnableKeyword("_NORMALMAP");
                    }
                    if (foliage)
                    {
                        if (neu.HasProperty("_BaseColor")) neu.SetColor("_BaseColor", Color.white);
                        neu.SetFloat("_Smoothness", 0.08f);
                        neu.SetFloat("_Cull", 0f);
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
                    }
                    mats[i] = neu;
                    changed = true;
                }
                if (changed) r.sharedMaterials = mats;
            }
        }

        static void Paint(GameObject go, string bodyFile)
        {
            var body = ExternalAssets.LoadTexture(CarTex + "/" + bodyFile);
            var wheel = ExternalAssets.LoadTexture(CarTex + "/wheel_F_Diffuse.png");
            if (body == null) return;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                var mats = r.materials;
                bool isWheel = HasWheel(r.transform);
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null || !m.HasProperty("_BaseMap")) continue;
                    var use = isWheel && wheel != null ? wheel : body;
                    if (isWheel && wheel == null) continue;
                    m.SetTexture("_BaseMap", use);
                    if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", isWheel ? 0.18f : 0.42f);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", 0.04f);
                }
            }
        }

        static bool IsFoliage(string name)
        {
            string n = (name ?? "").ToLowerInvariant();
            return n.Contains("veg") || n.Contains("branch") || n.Contains("leaf") || n.Contains("needle") || n.Contains("foliage");
        }

        static Texture FirstTexture(Material mat)
        {
            Texture exact = SerializedTex(mat, "diffuseTexture")
                ?? SerializedTex(mat, "baseColorTexture")
                ?? SerializedTex(mat, "_BaseMap")
                ?? SerializedTex(mat, "_MainTex");
            if (exact != null) return exact;
            return SerializedLoose(mat, false);
        }

        static Texture FirstNormal(Material mat) => SerializedLoose(mat, true);

        static Texture SerializedTex(Material mat, string exact)
        {
#if UNITY_EDITOR
            var so = new UnityEditor.SerializedObject(mat);
            var envs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (envs == null || !envs.isArray) return Live(mat, exact);
            for (int i = 0; i < envs.arraySize; i++)
            {
                var el = envs.GetArrayElementAtIndex(i);
                if (!string.Equals(TexKey(el), exact, StringComparison.OrdinalIgnoreCase)) continue;
                var tex = el.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                if (tex != null) return tex;
            }
#else
            _ = exact;
#endif
            return Live(mat, exact);
        }

        static Texture SerializedLoose(Material mat, bool normals)
        {
#if UNITY_EDITOR
            var so = new UnityEditor.SerializedObject(mat);
            var envs = so.FindProperty("m_SavedProperties.m_TexEnvs");
            if (envs != null && envs.isArray)
            {
                for (int i = 0; i < envs.arraySize; i++)
                {
                    var el = envs.GetArrayElementAtIndex(i);
                    string key = TexKey(el);
                    if (string.IsNullOrEmpty(key)) continue;
                    string l = key.ToLowerInvariant();
                    bool normal = l.Contains("normal") || l.Contains("bump");
                    if (normals != normal) continue;
                    if (!normals && (l.Contains("specular") || l.Contains("gloss") || l.Contains("metal") || l.Contains("occlu") || l.Contains("rough")))
                        continue;
                    var tex = el.FindPropertyRelative("second.m_Texture").objectReferenceValue as Texture;
                    if (tex != null) return tex;
                }
            }
#else
            if (mat == null) return null;
            var names = mat.GetTexturePropertyNames();
            for (int i = 0; i < names.Length; i++)
            {
                string l = names[i].ToLowerInvariant();
                bool normal = l.Contains("normal") || l.Contains("bump");
                if (normals != normal) continue;
                if (!normals && (l.Contains("specular") || l.Contains("gloss") || l.Contains("metal") || l.Contains("occlu") || l.Contains("rough")))
                    continue;
                var tex = mat.GetTexture(names[i]);
                if (tex != null) return tex;
            }
#endif
            return null;
        }

        static Texture Live(Material mat, string name)
        {
            if (mat != null && mat.HasProperty(name)) return mat.GetTexture(name);
            return null;
        }

#if UNITY_EDITOR
        static string TexKey(UnityEditor.SerializedProperty el)
        {
            var first = el.FindPropertyRelative("first");
            if (first == null) return null;
            if (first.propertyType == UnityEditor.SerializedPropertyType.String) return first.stringValue;
            var named = first.FindPropertyRelative("name");
            return named != null ? named.stringValue : null;
        }
#endif

        static GameObject Load(string path)
        {
            var prefab = ExternalAssets.LoadModel(path);
            if (prefab == null)
            {
                UnityEngine.Debug.LogWarning("[External] " + path + " não entrou nesta build.");
                return null;
            }
            return UnityEngine.Object.Instantiate(prefab);
        }

        static List<Transform> Top(Transform root, Func<string, bool> match)
        {
            var all = new List<Transform>();
            foreach (var t in root.GetComponentsInChildren<Transform>(true))
                if (t != root && match(t.name)) all.Add(t);
            var top = new List<Transform>();
            foreach (var t in all)
            {
                bool nested = false;
                foreach (var p in all)
                    if (p != t && t.IsChildOf(p)) { nested = true; break; }
                if (!nested) top.Add(t);
            }
            return top;
        }

        static Transform Nearest(Transform t, List<Transform> hosts)
        {
            Transform best = null;
            float bestD = float.MaxValue;
            Vector3 p = t.position;
            foreach (var h in hosts)
            {
                var b = BoundsOf(h.gameObject);
                float dx = Mathf.Max(b.min.x - p.x, 0f, p.x - b.max.x);
                float dz = Mathf.Max(b.min.z - p.z, 0f, p.z - b.max.z);
                float d = dx * dx + dz * dz;
                if (d < bestD) { bestD = d; best = h; }
            }
            return best;
        }

        static bool HasWheel(Transform t)
        {
            while (t != null)
            {
                if (t.name.ToLowerInvariant().Contains("wheel")) return true;
                t = t.parent;
            }
            return false;
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (t == null) return null;
            if (string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        static Bounds BoundsOf(GameObject go)
        {
            bool any = false;
            Bounds b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled || !r.gameObject.activeInHierarchy) continue;
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }

        static void Count(GameObject go, ref int tris, ref int renderers)
        {
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.gameObject.activeInHierarchy) continue;
                renderers++;
                Mesh mesh = null;
                if (r is SkinnedMeshRenderer skin) mesh = skin.sharedMesh;
                else if (r.TryGetComponent<MeshFilter>(out var mf)) mesh = mf.sharedMesh;
                if (mesh == null) continue;
                for (int s = 0; s < mesh.subMeshCount; s++)
                    tris += (int)(mesh.GetIndexCount(s) / 3);
            }
        }

        static void Gone(UnityEngine.Object o)
        {
            if (o == null) return;
#if UNITY_EDITOR
            UnityEngine.Object.DestroyImmediate(o);
#else
            UnityEngine.Object.Destroy(o);
#endif
        }
    }
}
