using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Swaps the drivable pickup's mesh for the Ford F-150. Wheel colliders, fuel, condition,
    /// entry and the save pose stay on the same Vehicle. The old body stays in the hierarchy, hidden,
    /// so a player build that cannot see the FBX still has the original truck.
    /// </summary>
    public static class ExternalPlayerTruck
    {
        const string FordPath = "Assets/Game/Art/External/Vehicles/FordF150RaptorR/FINAL_MODEL_24.fbx";

        public static void Apply(Vehicle truck)
        {
            if (truck == null || truck.transform.Find("Ford F-150") != null) return;
            var src = Load();
            if (src == null)
            {
                UnityEngine.Debug.LogWarning("[External] Ford ausente. A caminhonete fica com a carroceria antiga.");
                return;
            }
            try
            {
                var go = UnityEngine.Object.Instantiate(src, truck.transform, false);
                go.name = "Ford F-150";
                go.transform.localPosition = Vector3.zero;
                go.transform.localRotation = Quaternion.identity;
                go.transform.localScale = Vector3.one;
                foreach (var a in go.GetComponentsInChildren<Animator>(true)) a.enabled = false;
                foreach (var c in go.GetComponentsInChildren<Collider>(true)) c.enabled = false;
                foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
                foreach (var cam in go.GetComponentsInChildren<Camera>(true)) cam.enabled = false;

                Orient(go, truck.transform);
                HideOld(truck.transform, go.transform);
                FinishMaterials(go);
                Lamps(go, truck);
                var cols = truck.GetComponentsInChildren<WheelCollider>();
                var hubs = ExtractWheels(go, cols);
                if (hubs != null && cols.Length >= 4)
                {
                    var spin = go.AddComponent<FordWheelSpin>();
                    spin.hubs = hubs;
                    spin.wheels = new[] { cols[0], cols[1], cols[2], cols[3] };
                }
                UnityEngine.Debug.Log("[External] caminhonete Ford. rodas separadas=" + (hubs != null));
            }
            catch (Exception e)
            {
                UnityEngine.Debug.LogError("[External] Ford: " + e);
            }
        }

        /// <summary>
        /// The model's lamp meshes (material "Light"), front or rear by where they sit along the truck. The side mirrors'
        /// turn signals and the roof's clearance lamps (near the middle) are left alone.
        /// </summary>
        static void Lamps(GameObject go, Vehicle truck)
        {
            var front = new List<Renderer>(); var rear = new List<Renderer>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                bool lamp = false;
                foreach (var m in r.sharedMaterials)
                {
                    if (m == null) continue;
                    string n = m.name; int c = n.LastIndexOf(':'); if (c >= 0) n = n.Substring(c + 1);
                    if (n.StartsWith("Light") && !n.ToLowerInvariant().Contains("glass")) lamp = true;
                }
                if (!lamp) continue;
                float z = truck.transform.InverseTransformPoint(r.bounds.center).z;
                if (z > 1.2f) front.Add(r); else if (z < -1.2f) rear.Add(r);
            }
            truck.SetExternalLamps(front, rear);
            UnityEngine.Debug.Log("[External] Ford lanternas: frente=" + truck.ExternalFrontLamps + " traseira=" + truck.ExternalRearLamps);
        }

        static GameObject Load()
        {
            return ExternalAssets.LoadModel(FordPath);
        }

        static void Orient(GameObject go, Transform truck)
        {
            var b = LocalBounds(go, truck);
            if (b.size.y > b.size.x && b.size.y > b.size.z)
                go.transform.localRotation = Quaternion.Euler(-90f, 0f, 0f);
            b = LocalBounds(go, truck);
            if (b.size.x > b.size.z)
                go.transform.localRotation *= Quaternion.Euler(0f, 90f, 0f);
            b = LocalBounds(go, truck);
            float length = Mathf.Max(b.size.z, 0.01f);
            float s = 5.35f / length;
            if (b.size.y * s < 1.1f || b.size.y * s > 2.6f) s = 1.85f / Mathf.Max(b.size.y, 0.01f);
            go.transform.localScale = Vector3.one * s;
            Seat(go, truck);
        }

        static void Seat(GameObject go, Transform truck)
        {
            var b = LocalBounds(go, truck);
            if (b.size.sqrMagnitude < 0.0001f) return;
            go.transform.localPosition += new Vector3(-b.center.x, -b.min.y, -b.center.z);
        }

        /// <summary>The old procedural body's renderers, switched off on purpose because the Ford is drawn instead.</summary>
        public static readonly System.Collections.Generic.HashSet<Renderer> Replaced = new System.Collections.Generic.HashSet<Renderer>();

        static void HideOld(Transform truck, Transform ford)
        {
            foreach (var r in truck.GetComponentsInChildren<Renderer>(true))
            {
                if (r.transform.IsChildOf(ford)) continue;
                string n = r.gameObject.name.ToLowerInvariant();
                if (n == "body" || n.Contains("headlamp") || n.Contains("taillamp") || n == "tyre" || n.Contains("wheelvis"))
                {
                    r.enabled = false;
                    Replaced.Add(r);
                }
            }
        }

        static void FinishMaterials(GameObject go)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.materials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var m = mats[i];
                    if (m == null) continue;
                    Texture albedo = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
                    if (albedo == null && m.HasProperty("_MainTex")) albedo = m.GetTexture("_MainTex");
                    bool urp = m.shader != null && m.shader.name.Contains("Universal Render Pipeline");
                    if (!urp && shader != null)
                    {
                        var neu = new Material(shader) { name = m.name };
                        if (albedo != null && neu.HasProperty("_BaseMap")) neu.SetTexture("_BaseMap", albedo);
                        Color tint = Color.white;
                        if (m.HasProperty("_BaseColor")) tint = m.GetColor("_BaseColor");
                        else if (m.HasProperty("_Color")) tint = m.GetColor("_Color");
                        if (neu.HasProperty("_BaseColor")) neu.SetColor("_BaseColor", tint);
                        mats[i] = neu;
                        m = neu;
                    }
                    if (m.HasProperty("_BumpMap") && !IsNormalMap(m.GetTexture("_BumpMap")))
                    {
                        m.SetTexture("_BumpMap", null);
                        m.DisableKeyword("_NORMALMAP");
                    }
                    string label = m.name.ToLowerInvariant();
                    if (albedo != null) label += " " + albedo.name.ToLowerInvariant();
                    float smooth = 0.55f, metal = 0.12f;
                    if (label.Contains("tyre") || label.Contains("tire")) { smooth = 0.08f; metal = 0f; }
                    else if (label.Contains("rim") || label.Contains("chrome") || label.Contains("caliper")) { smooth = 0.72f; metal = 0.82f; }
                    else if (label.Contains("glass") || label.Contains("light") || label.Contains("lamp")) { smooth = 0.92f; metal = 0f; }
                    else if (label.Contains("paint") || label.Contains("body")) { smooth = 0.64f; metal = 0.18f; }
                    if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", smooth);
                    if (m.HasProperty("_Metallic")) m.SetFloat("_Metallic", metal);
                    if (albedo != null) albedo.anisoLevel = 8;
                }
                r.materials = mats;
            }
        }

        static bool IsNormalMap(Texture tex)
        {
#if UNITY_EDITOR
            if (tex == null) return false;
            var path = UnityEditor.AssetDatabase.GetAssetPath(tex);
            var importer = UnityEditor.AssetImporter.GetAtPath(path) as UnityEditor.TextureImporter;
            return importer != null && importer.textureType == UnityEditor.TextureImporterType.NormalMap;
#else
            if (tex == null) return false;
            string n = tex.name.ToLowerInvariant();
            return n.Contains("_n") || n.Contains("norm") || n.Contains("normal");
#endif
        }

        /// <summary>
        /// The Ford file has the tyres and rims welded into the body. This lifts those triangles
        /// onto four hubs so they can roll without taking the fenders with them.
        /// </summary>
        static Transform[] ExtractWheels(GameObject ford, WheelCollider[] cols)
        {
            var sources = new List<Renderer>();
            foreach (var r in ford.GetComponentsInChildren<Renderer>(true))
                if (r is MeshRenderer || r is SkinnedMeshRenderer) sources.Add(r);
            var all = new List<Vector3>();
            foreach (var r in sources)
            {
                var mesh = MeshOf(r);
                if (mesh == null || !mesh.isReadable) continue;
                var mats = r.sharedMaterials;
                var verts = mesh.vertices;
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!IsWheelMat(mats[s])) continue;
                    var tris = mesh.GetTriangles(s);
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        all.Add((ToFord(ford, r.transform, verts[tris[t]])
                            + ToFord(ford, r.transform, verts[tris[t + 1]])
                            + ToFord(ford, r.transform, verts[tris[t + 2]])) / 3f);
                    }
                }
            }
            if (all.Count < 40)
            {
                UnityEngine.Debug.LogWarning("[External] Ford: pneus não separados (malha sem leitura ou sem material de roda). tris=" + all.Count);
                return null;
            }
            Vector3 split = Vector3.zero;
            foreach (var p in all) split += p;
            split /= all.Count;
            var buckets = new List<Vector3>[4];
            for (int i = 0; i < 4; i++) buckets[i] = new List<Vector3>();
            foreach (var p in all) buckets[Quadrant(p, split)].Add(p);
            for (int i = 0; i < 4; i++)
                if (buckets[i].Count < 8) return null;
            var hub = new Transform[4];
            var center = new Vector3[4];
            for (int i = 0; i < 4; i++)
            {
                Vector3 sum = Vector3.zero;
                foreach (var p in buckets[i]) sum += p;
                center[i] = sum / buckets[i].Count;
                var go = new GameObject(i == 0 ? "HubFL" : i == 1 ? "HubFR" : i == 2 ? "HubBL" : "HubBR");
                go.transform.SetParent(ford.transform, false);
                go.transform.localPosition = center[i];
                go.transform.localRotation = Quaternion.identity;
                hub[i] = go.transform;
            }
            foreach (var r in sources)
            {
                var mesh = MeshOf(r);
                if (mesh == null || !mesh.isReadable) continue;
                var mats = r.sharedMaterials;
                var keep = UnityEngine.Object.Instantiate(mesh);
                bool stripped = false;
                var verts = mesh.vertices;
                var normals = mesh.normals;
                var uv = mesh.uv;
                for (int s = 0; s < mesh.subMeshCount && s < mats.Length; s++)
                {
                    if (!IsWheelMat(mats[s])) continue;
                    var tris = mesh.GetTriangles(s);
                    var per = new List<int>[4];
                    for (int i = 0; i < 4; i++) per[i] = new List<int>();
                    for (int t = 0; t < tris.Length; t += 3)
                    {
                        Vector3 c = (ToFord(ford, r.transform, verts[tris[t]])
                            + ToFord(ford, r.transform, verts[tris[t + 1]])
                            + ToFord(ford, r.transform, verts[tris[t + 2]])) / 3f;
                        int q = Quadrant(c, split);
                        per[q].Add(tris[t]);
                        per[q].Add(tris[t + 1]);
                        per[q].Add(tris[t + 2]);
                    }
                    for (int q = 0; q < 4; q++)
                    {
                        if (per[q].Count < 3) continue;
                        var part = new Mesh { name = "wheel part" };
                        part.SetVertices(Shift(verts, r.transform, ford, hub[q], per[q]));
                        if (normals != null && normals.Length == verts.Length)
                            part.SetNormals(ShiftDir(normals, r.transform, ford, hub[q], per[q]));
                        if (uv != null && uv.Length == verts.Length)
                            part.SetUVs(0, ShiftUv(uv, per[q]));
                        int[] local = new int[per[q].Count];
                        for (int i = 0; i < local.Length; i++) local[i] = i;
                        part.SetTriangles(local, 0);
                        part.RecalculateBounds();
                        var child = new GameObject(mats[s] != null ? mats[s].name : "roda");
                        child.transform.SetParent(hub[q], false);
                        child.AddComponent<MeshFilter>().sharedMesh = part;
                        var mr = child.AddComponent<MeshRenderer>();
                        mr.sharedMaterial = mats[s];
                        mr.shadowCastingMode = r.shadowCastingMode;
                    }
                    keep.SetTriangles(System.Array.Empty<int>(), s, false);
                    stripped = true;
                }
                if (!stripped) { UnityEngine.Object.Destroy(keep); continue; }
                if (r is SkinnedMeshRenderer smr) smr.sharedMesh = keep;
                else r.GetComponent<MeshFilter>().sharedMesh = keep;
            }
            if (cols == null || cols.Length < 4) return hub;
            var ordered = new Transform[4];
            var used = new bool[4];
            for (int c = 0; c < 4; c++)
            {
                int pick = 0;
                float best = float.MaxValue;
                for (int h = 0; h < 4; h++)
                {
                    if (used[h]) continue;
                    float d = (hub[h].position - cols[c].transform.position).sqrMagnitude;
                    if (d < best) { best = d; pick = h; }
                }
                used[pick] = true;
                ordered[c] = hub[pick];
            }
            return ordered;
        }

        static Mesh MeshOf(Renderer r)
        {
            if (r is SkinnedMeshRenderer smr) return smr.sharedMesh;
            var mf = r.GetComponent<MeshFilter>();
            return mf != null ? mf.sharedMesh : null;
        }

        static bool IsWheelMat(Material m)
        {
            if (m == null) return false;
            string n = m.name.ToLowerInvariant();
            Texture tex = m.HasProperty("_BaseMap") ? m.GetTexture("_BaseMap") : null;
            if (tex == null && m.HasProperty("_MainTex")) tex = m.GetTexture("_MainTex");
            if (tex != null) n += " " + tex.name.ToLowerInvariant();
            if (n.Contains("caliper")) return false;
            return n.Contains("tyre") || n.Contains("tire") || n.Contains("rim");
        }

        static int Quadrant(Vector3 fordLocal, Vector3 split)
        {
            bool front = fordLocal.z >= split.z;
            bool right = fordLocal.x >= split.x;
            if (front && !right) return 0;
            if (front && right) return 1;
            if (!front && !right) return 2;
            return 3;
        }

        static Vector3 ToFord(GameObject ford, Transform from, Vector3 v)
        {
            return ford.transform.InverseTransformPoint(from.TransformPoint(v));
        }

        static List<Vector3> Shift(Vector3[] src, Transform from, GameObject ford, Transform hub, List<int> idx)
        {
            var list = new List<Vector3>(idx.Count);
            for (int i = 0; i < idx.Count; i++)
                list.Add(hub.InverseTransformPoint(from.TransformPoint(src[idx[i]])));
            return list;
        }

        static List<Vector3> ShiftDir(Vector3[] src, Transform from, GameObject ford, Transform hub, List<int> idx)
        {
            var list = new List<Vector3>(idx.Count);
            for (int i = 0; i < idx.Count; i++)
                list.Add(hub.InverseTransformDirection(from.TransformDirection(src[idx[i]])));
            return list;
        }

        static List<Vector2> ShiftUv(Vector2[] src, List<int> idx)
        {
            var list = new List<Vector2>(idx.Count);
            for (int i = 0; i < idx.Count; i++) list.Add(src[idx[i]]);
            return list;
        }

        static Bounds LocalBounds(GameObject go, Transform space)
        {
            bool any = false;
            Bounds b = new Bounds();
            foreach (var mf in go.GetComponentsInChildren<MeshFilter>(true))
                any = Encapsulate(mf.sharedMesh, mf.transform, space, ref b, any);
            foreach (var smr in go.GetComponentsInChildren<SkinnedMeshRenderer>(true))
                any = Encapsulate(smr.sharedMesh, smr.transform, space, ref b, any);
            return b;
        }

        static bool Encapsulate(Mesh mesh, Transform from, Transform space, ref Bounds b, bool any)
        {
            if (mesh == null) return any;
            var c = mesh.bounds.center;
            var e = mesh.bounds.extents;
            for (int i = 0; i < 8; i++)
            {
                var corner = c + new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                var p = space.InverseTransformPoint(from.TransformPoint(corner));
                if (!any) { b = new Bounds(p, Vector3.zero); any = true; }
                else b.Encapsulate(p);
            }
            return any;
        }
    }

    /// <summary>Rolls the separated Ford tyres. Steer uses the front colliders. The body stays put.</summary>
    public class FordWheelSpin : MonoBehaviour
    {
        public Transform[] hubs;
        public WheelCollider[] wheels;
        readonly float[] spin = new float[4];

        void LateUpdate()
        {
            if (hubs == null || wheels == null) return;
            for (int i = 0; i < 4; i++)
            {
                if (hubs[i] == null || wheels[i] == null) continue;
                spin[i] += wheels[i].rpm * 6f * Time.deltaTime;
                float steer = i < 2 ? wheels[i].steerAngle : 0f;
                hubs[i].localRotation = Quaternion.AngleAxis(steer, Vector3.up) * Quaternion.AngleAxis(spin[i], Vector3.right);
            }
        }
    }
}
