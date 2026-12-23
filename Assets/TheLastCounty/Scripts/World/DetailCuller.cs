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
        class Item { public MeshRenderer r; public Transform t; public Vector3 c; public float size; public bool shadows, off, noShadow, keep; }
        readonly List<Item> items = new List<Item>(); int next; Camera cam;
        /// <summary>Tests: switched off, everything is drawn as before.</summary>
        public static bool Disabled; public static DetailCuller I;
        public int Count => items.Count; public int Hidden { get { int n = 0; foreach (var x in items) if (x.off) n++; return n; } } public int Shadowless { get { int n = 0; foreach (var x in items) if (x.noShadow) n++; return n; } }

        const float DrawPerMetre = 105f, ShadowPerMetre = 30f, DrawMin = 24f, ShadowMin = 14f, DrawMax = 330f;

        public static void Create(Transform parent, Transform world)
        {
            var go = new GameObject("DetailCuller"); go.transform.SetParent(parent, false); I = go.AddComponent<DetailCuller>(); I.Collect(world);
        }

        void OnDestroy() { if (I == this) I = null; }

        void Collect(Transform world)
        {
            var glow = new HashSet<Renderer>(Props.NightEmissives);
            foreach (var r in world.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.shadowCastingMode == ShadowCastingMode.ShadowsOnly || InteriorCuller.Owns(r)) continue; var f = r.GetComponent<MeshFilter>(); if (f == null || f.sharedMesh == null) continue;
                if (r.GetComponentInParent<LODGroup>(true) != null || r.GetComponentInParent<Rigidbody>(true) != null || r.GetComponentInParent<Vehicle>(true) != null || r.GetComponentInParent<IDamageable>(true) != null) continue;
                var v = r.GetComponentInParent<RoadVehicle>(true); if (v != null && v.traffic) continue;
                float size = Vector3.Scale(f.sharedMesh.bounds.size, r.transform.lossyScale).magnitude; if (size * ShadowPerMetre > 170f || size < 0.001f) continue;
                items.Add(new Item { r = r, t = r.transform, c = f.sharedMesh.bounds.center, size = size, shadows = r.shadowCastingMode != ShadowCastingMode.Off, keep = glow.Contains(r) || r.GetComponent<TextMesh>() != null });
            }
            Debug.Log("[Desempenho] " + items.Count + " objetos pequenos com desenho e sombra por distância");
        }

        void LateUpdate()
        {
            if (items.Count == 0) return; if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main; if (cam == null) return;
            Vector3 p = cam.transform.position; int q = GraphicsQuality.Level; float zoom = Mathf.Clamp(0.7f / Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad), 1f, 8f);   // looking through a sight brings far things close
            float draw = DrawPerMetre * zoom * (q == GraphicsQuality.High ? 1.6f : q == GraphicsQuality.Performance ? 0.65f : 1f), shadow = ShadowPerMetre * (q == GraphicsQuality.High ? 1.8f : q == GraphicsQuality.Performance ? 0.6f : 1f);
            int n = Mathf.Min(items.Count, Mathf.Max(500, items.Count / 24));
            for (int i = 0; i < n; i++)
            {
                if (next >= items.Count) next = 0; var x = items[next]; if (x.r == null) { items[next] = items[items.Count - 1]; items.RemoveAt(items.Count - 1); if (items.Count == 0) return; continue; } next++;
                // from the middle of the mesh (some are built far from their pivot)
                float d = Vector3.Distance(x.t.TransformPoint(x.c), p), far = Mathf.Clamp(x.size * draw, DrawMin, DrawMax * zoom), sh = Mathf.Max(ShadowMin, x.size * shadow);
                bool off = !Disabled && !x.keep && d > (x.off ? far : far * 1.08f); if (off != x.off) { x.off = off; x.r.forceRenderingOff = off; }
                if (x.shadows) { bool no = !Disabled && d > (x.noShadow ? sh : sh * 1.1f); if (no != x.noShadow) { x.noShadow = no; x.r.shadowCastingMode = no ? ShadowCastingMode.Off : ShadowCastingMode.On; } }
            }
        }
    }
}
