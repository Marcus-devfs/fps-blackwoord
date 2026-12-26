using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Burning powder at the muzzle: one card seen from the front and two crossed cards along the barrel, a different pair
    /// of frames on every shot (Tools/world/make_muzzle.py). It lives for two or three frames and shrinks as it burns out,
    /// so it reads as a blast and not as a lamp. Local +Z is the direction of the shot.
    /// </summary>
    public class MuzzleBlast : MonoBehaviour
    {
        const float Life = 0.05f;
        static Mesh[] fronts, sides; static Material mat;
        MeshFilter front, sideA, sideB; float t; Vector3 size;
        public bool Burning => t > 0f;

        /// <summary>Shared sheet; falls back to the drawn star if the file is missing.</summary>
        static void Load()
        {
            if (mat != null) return;
            var sheet = Resources.Load<Texture2D>("World/Tex/fx_muzzle");
            mat = Mats.ParticleAdditive(sheet != null ? sheet : ProceduralTextures.MuzzleFlash(), new Color(1f, 0.86f, 0.7f, 1f));
            fronts = new Mesh[8]; sides = new Mesh[8];
            for (int i = 0; i < 8; i++)
            {
                fronts[i] = Card(sheet != null ? i : -1, new Vector3(-0.5f, -0.5f, 0f), Vector3.right, Vector3.up);
                sides[i] = Card(sheet != null ? 8 + i : -1, new Vector3(0f, -0.5f, 0f), Vector3.forward, Vector3.up);
            }
        }

        /// <summary>Both faces, frame k of the 4 x 4 sheet (row 0 at the top).</summary>
        static Mesh Card(int k, Vector3 o, Vector3 u, Vector3 v)
        {
            float w = k < 0 ? 1f : 0.25f, x = k < 0 ? 0f : k % 4 * 0.25f, y = k < 0 ? 0f : 0.75f - k / 4 * 0.25f; const float e = 0.002f;
            var m = new Mesh { name = "muzzle" + k };
            m.vertices = new[] { o, o + u, o + u + v, o + v };
            m.uv = new[] { new Vector2(x + e, y + e), new Vector2(x + w - e, y + e), new Vector2(x + w - e, y + w - e), new Vector2(x + e, y + w - e) };
            m.colors = new[] { Color.white, Color.white, Color.white, Color.white };
            m.triangles = new[] { 0, 1, 2, 0, 2, 3, 2, 1, 0, 3, 2, 0 };
            m.RecalculateBounds();
            return m;
        }

        public static MuzzleBlast Create(Transform parent, Vector3 localPos)
        {
            Load();
            var go = new GameObject("MuzzleFlash");
            go.transform.SetParent(parent, false); go.transform.localPosition = localPos;
            var b = go.AddComponent<MuzzleBlast>();
            b.front = b.Part("Front", fronts[0], Quaternion.identity); b.sideA = b.Part("SideA", sides[0], Quaternion.identity); b.sideB = b.Part("SideB", sides[1], Quaternion.Euler(0, 0, 90f));
            b.Show(false);
            return b;
        }

        MeshFilter Part(string n, Mesh m, Quaternion rot)
        {
            var go = new GameObject(n); go.transform.SetParent(transform, false); go.transform.localRotation = rot;
            var f = go.AddComponent<MeshFilter>(); f.sharedMesh = m;
            var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = mat; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off;
            return f;
        }

        void Show(bool on) { front.gameObject.SetActive(on); sideA.gameObject.SetActive(on); sideB.gameObject.SetActive(on); }

        /// <summary>width of the ball at the muzzle, length of the tongue (metres).</summary>
        public void Fire(float width, float length)
        {
            float k = Random.Range(0.8f, 1.2f);
            size = new Vector3(width * k, width * k, length * Random.Range(0.75f, 1.2f)); t = Life;
            front.sharedMesh = fronts[Random.Range(0, 8)]; sideA.sharedMesh = sides[Random.Range(0, 8)]; sideB.sharedMesh = sides[Random.Range(0, 8)];
            transform.localRotation = Quaternion.Euler(0, 0, Random.Range(0f, 360f));
            front.transform.localPosition = new Vector3(0, 0, 0.12f);
            transform.localScale = size; Show(true);
        }

        public void Cancel() { t = 0f; Show(false); }

        void LateUpdate()
        {
            if (t <= 0f) return;
            t -= Time.deltaTime;
            if (t <= 0f) { Show(false); return; }
            transform.localScale = size * Mathf.Lerp(0.55f, 1f, t / Life);
        }
        void OnDisable() { t = 0f; if (front != null) Show(false); }

        // ------------------------------------------------------------------ in the world: other men and Harper in third person
        static readonly List<MuzzleBlast> pool = new List<MuzzleBlast>();
        public static void InWorld(Transform root, Vector3 pos, Vector3 dir, float width, float length)
        {
            MuzzleBlast b = null;
            for (int i = pool.Count - 1; i >= 0; i--) { if (pool[i] == null) pool.RemoveAt(i); else if (!pool[i].Burning) { b = pool[i]; break; } }
            if (b == null) { b = Create(root, Vector3.zero); pool.Add(b); }
            b.transform.position = pos;
            b.Fire(width, length);
            b.transform.rotation = Quaternion.LookRotation(dir.sqrMagnitude > 0.001f ? dir : Vector3.forward) * Quaternion.Euler(0, 0, Random.Range(0f, 360f));
        }
    }
}
