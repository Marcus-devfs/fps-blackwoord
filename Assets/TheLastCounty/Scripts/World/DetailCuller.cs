using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Stops drawing what is too small to be seen from where the camera is, and stops the shadows of small things sooner (a
    /// bucket 70 m away covers 5 pixels and cost as many draw calls as a house: one for itself and one per shadow cascade).
    /// Every object goes by its own size, so big things are never touched. What moves, breathes or is looked after by another
    /// culler (interiors, LOD groups, vegetation, people, cars driven around) is left alone.
    /// </summary>
    public class DetailCuller : MonoBehaviour
    {
        class Item { public MeshRenderer r; public Transform t; public Vector3 c; public float size; public bool shadows, off, noShadow, keep, ghost; }
        readonly List<Item> items = new List<Item>(); int next; Camera cam;
        /// <summary>Tests: switched off, everything is drawn as before.</summary>
        public static bool Disabled; public static DetailCuller I;
        public int Count => items.Count; public int Hidden { get { int n = 0; foreach (var x in items) if (x.off) n++; return n; } } public int Shadowless { get { int n = 0; foreach (var x in items) if (x.noShadow) n++; return n; } }

        const float DrawPerMetre = 105f, ShadowPerMetre = 30f, DrawMin = 24f, ShadowMin = 14f, DrawMax = 330f;

        // built things of many materials (a house has about thirty): from afar only the materials that cover some pixels are drawn
        class Built { public MeshRenderer r; public Material[][] sets; public float[] areas; public Bounds b; public Transform t; public Vector3 at; public int n; }
        readonly List<Built> built = new List<Built>(); int nextBuilt; const float PartPerMetre = 95f;
        public int PartsDropped { get { int n = 0; foreach (var x in built) if (x.r != null) n += x.areas.Length - x.n; return n; } }

        public static void Create(Transform parent)
        {
            var go = new GameObject("DetailCuller"); go.transform.SetParent(parent, false); I = go.AddComponent<DetailCuller>(); I.Collect();
        }

        void OnDestroy() { if (I == this) I = null; }

        void Collect()
        {
            var glow = new HashSet<Renderer>(Props.NightEmissives);
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                if (InteriorCuller.Owns(r) || r.gameObject.layer == Layers.Viewmodel || r.gameObject.layer == Layers.Player) continue; var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue;
                if (r.GetComponentInParent<LODGroup>(true) != null || r.GetComponentInParent<Rigidbody>(true) != null || r.GetComponentInParent<Vehicle>(true) != null || r.GetComponentInParent<IDamageable>(true) != null) continue;
                float size = Vector3.Scale(f.sharedMesh.bounds.size, r.transform.lossyScale).magnitude; if (size * ShadowPerMetre > 170f || size < 0.001f) continue;
                items.Add(new Item { r = r, t = r.transform, c = f.sharedMesh.bounds.center, size = size, ghost = r.shadowCastingMode == ShadowCastingMode.ShadowsOnly, shadows = r.shadowCastingMode != ShadowCastingMode.Off, keep = glow.Contains(r) || r.GetComponent<TextMesh>() != null });
            }
            foreach (var p in MeshBuilder.Parts)
            {
                if (p.r == null || p.r.sharedMaterials.Length != p.areas.Length || p.r.gameObject.layer == Layers.Viewmodel || p.r.gameObject.layer == Layers.Player || p.r.GetComponentInParent<Vehicle>(true) != null || glow.Contains(p.r)) continue;
                var m = p.r.sharedMaterials; var x = new Built { r = p.r, areas = p.areas, sets = new Material[p.areas.Length + 1][], t = p.r.transform, n = p.areas.Length }; x.sets[x.n] = m; x.b = p.r.bounds; x.at = x.t.position; built.Add(x);
            }
            MeshBuilder.Parts.Clear();
            Debug.Log("[Desempenho] " + items.Count + " objetos pequenos com desenho e sombra por distância, " + built.Count + " construídos por partes");
        }

        void LateUpdate()
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; if (cam == null) return;
            Vector3 p = cam.transform.position; int q = GraphicsQuality.Level; float zoom = Mathf.Clamp(0.7f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), 1f, 8f);   // looking through a sight brings far things close
            float draw = DrawPerMetre * zoom * (q == GraphicsQuality.High ? 1.6f : q == GraphicsQuality.Performance ? 0.65f : 1f), shadow = ShadowPerMetre * (q == GraphicsQuality.High ? 1.8f : q == GraphicsQuality.Performance ? 0.6f : 1f);
            int n = Mathf.Min(items.Count, Mathf.Max(500, items.Count / 24));
            for (int i = 0; i < n; i++)
            {
                if (next >= items.Count) next = 0; var x = items[next]; if (x.r == null) { items[next] = items[items.Count - 1]; items.RemoveAt(items.Count - 1); if (items.Count == 0) return; continue; } next++;
                // from the middle of the mesh (some are built far from their pivot)
                float d = Vector3.Distance(x.t.TransformPoint(x.c), p), far = Mathf.Clamp(x.size * draw, DrawMin, DrawMax * zoom), sh = Mathf.Max(ShadowMin, x.size * shadow);
                if (x.ghost) { bool none = !Disabled && d > (x.off ? sh : sh * 1.1f); if (none != x.off) { x.off = none; x.r.forceRenderingOff = none; } continue; }   // only a shadow
                bool off = !Disabled && !x.keep && d > (x.off ? far : far * 1.08f); if (off != x.off) { x.off = off; x.r.forceRenderingOff = off; }
                if (x.shadows) { bool no = !Disabled && d > (x.noShadow ? sh : sh * 1.1f); if (no != x.noShadow) { x.noShadow = no; x.r.shadowCastingMode = no ? ShadowCastingMode.Off : ShadowCastingMode.On; } }
            }
            float part = PartPerMetre * zoom * (q == GraphicsQuality.High ? 1.7f : q == GraphicsQuality.Performance ? 0.7f : 1f); int parts = Mathf.Min(built.Count, 60);
            for (int i = 0; i < parts; i++)
            {
                if (nextBuilt >= built.Count) nextBuilt = 0; var x = built[nextBuilt]; if (x.r == null) { built[nextBuilt] = built[built.Count - 1]; built.RemoveAt(built.Count - 1); if (built.Count == 0) return; continue; } nextBuilt++;
                if ((x.t.position - x.at).sqrMagnitude > 0.25f) { x.at = x.t.position; x.b = x.r.bounds; }   // a car
                float d = Mathf.Sqrt(x.b.SqrDistance(p)), least = Disabled || d < 20f ? 0f : (d / part) * (d / part); int k = x.areas.Length; while (k > 1 && x.areas[k - 1] < (k > x.n ? least * 1.15f : least)) k--;
                if (k == x.n) continue; var set = x.sets[k]; if (set == null) { set = new Material[k]; System.Array.Copy(x.sets[x.areas.Length], set, k); x.sets[k] = set; } x.n = k; x.r.sharedMaterials = set;
            }
        }
    }
}
