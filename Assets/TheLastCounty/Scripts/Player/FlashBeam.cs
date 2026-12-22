using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// The visible beam of the flashlight: light caught in the night air from the lens of the torch (or the lamp under the gun)
    /// to the point the crosshair rests on, with a halo at the lens. Drawn in the world, so trees and walls cut it; the
    /// first-person torch is drawn by another camera, so its lens is carried over through the screen position.
    /// </summary>
    [DefaultExecutionOrder(200)]
    public class FlashBeam : MonoBehaviour
    {
        const int Seg = 14;
        PlayerController p; Mesh mesh; MeshRenderer mr; Material mat; Transform halo; MeshRenderer haloR; Material haloMat;
        readonly Vector3[] v = new Vector3[(Seg + 1) * 4]; readonly Color[] col = new Color[(Seg + 1) * 4];
        float amount;
        /// <summary>Lab: length of the beam drawn in the last frame (0 = none).</summary>
        public static float Length { get; private set; }

        public static void Attach(PlayerController pc)
        {
            var go = new GameObject("FlashBeam"); go.transform.SetParent(pc.transform.parent, false);
            var b = go.AddComponent<FlashBeam>(); b.p = pc; b.Build();
        }

        void Build()
        {
            // across: a bright thread in the middle and a soft skirt, nothing at the edges
            const int N = 128; var t = new Texture2D(N, 2, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, name = "beam" };
            for (int x = 0; x < N; x++)
            {
                float u = Mathf.Abs((x + 0.5f) / N * 2f - 1f), a = (0.45f * Mathf.Exp(-u * u / 0.03f) + 0.55f * Mathf.Exp(-u * u / 0.17f)) * (1f - Mathf.SmoothStep(0.7f, 1f, u));
                var c = new Color(1f, 1f, 1f, a); t.SetPixel(x, 0, c); t.SetPixel(x, 1, c);
            }
            t.Apply(false, true);
            mat = Mats.Glow(t, Color.white); mat.SetFloat("_Haze", 0.35f); mat.renderQueue = 3010;
            mesh = new Mesh { name = "beam" }; mesh.MarkDynamic();
            var uv = new Vector2[v.Length]; var tri = new int[Seg * 12]; int k = 0;
            for (int i = 0; i <= Seg; i++) for (int s = 0; s < 2; s++) { int b = i * 4 + s * 2; uv[b] = new Vector2(0f, 0.5f); uv[b + 1] = new Vector2(1f, 0.5f); }
            for (int i = 0; i < Seg; i++) for (int s = 0; s < 2; s++) { int a = i * 4 + s * 2, b = a + 4; tri[k++] = a; tri[k++] = a + 1; tri[k++] = b; tri[k++] = b; tri[k++] = a + 1; tri[k++] = b + 1; }
            mesh.vertices = v; mesh.uv = uv; mesh.colors = col; mesh.triangles = tri;
            gameObject.AddComponent<MeshFilter>().sharedMesh = mesh;
            mr = gameObject.AddComponent<MeshRenderer>(); mr.sharedMaterial = mat; mr.shadowCastingMode = ShadowCastingMode.Off; mr.receiveShadows = false; mr.enabled = false;

            const int H = 64; var ht = new Texture2D(H, H, TextureFormat.RGBA32, false, true) { wrapMode = TextureWrapMode.Clamp, name = "halo" };
            for (int y = 0; y < H; y++) for (int x = 0; x < H; x++)
                {
                    float dx = (x + 0.5f) / H * 2f - 1f, dy = (y + 0.5f) / H * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy);
                    ht.SetPixel(x, y, new Color(1f, 1f, 1f, (0.7f * Mathf.Exp(-r * r / 0.03f) + 0.3f * Mathf.Exp(-r * r / 0.18f)) * Mathf.Clamp01((1f - r) * 4f)));
                }
            ht.Apply(false, true);
            haloMat = Mats.Glow(ht, Color.white); haloMat.renderQueue = 3011;
            var hg = new GameObject("Halo"); hg.transform.SetParent(transform, false); hg.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
            haloR = hg.AddComponent<MeshRenderer>(); haloR.sharedMaterial = haloMat; haloR.shadowCastingMode = ShadowCastingMode.Off; haloR.receiveShadows = false; haloR.enabled = false; halo = hg.transform;
        }

        void OnDestroy() { if (mesh != null) Destroy(mesh); }

        /// <summary>Where the light leaves the lamp, in world space.</summary>
        bool Lens(out Vector3 at)
        {
            at = Vector3.zero; var cam = p.cam;
            if (PlayerView.Third)
            {
                if (PlayerView.TorchLens(out at)) return true;
                if (PlayerView.ThirdMuzzle(out var m, out _)) { at = m; return true; }
                return false;
            }
            var l = p.Weapons != null ? p.Weapons.LightLens : null;
            if (l == null || p.viewCam == null || !p.viewCam.enabled) return false;
            Vector3 s = p.viewCam.WorldToViewportPoint(l.position); if (s.z <= 0f) return false;
            at = cam.ViewportPointToRay(new Vector3(s.x, s.y, 0f)).GetPoint(0.62f); return true;
        }

        void LateUpdate()
        {
            bool on = p != null && p.FlashlightOn && p.cam != null && p.cam.enabled && !p.InVehicle;
            Vector3 a = Vector3.zero; on = on && Lens(out a);
            // dust and damp air show the beam at night and indoors; in daylight it is lost
            float n = DayNight.I != null ? DayNight.I.Night01 : 1f, want = on ? Mathf.Max(n, p.IsIndoors ? 0.45f : 0.05f) * Mathf.Clamp01(p.FlashPower) : 0f;
            amount = Mathf.MoveTowards(amount, want, Time.deltaTime * 6f);
            if (!on || amount < 0.01f) { amount = on ? amount : 0f; Length = 0f; mr.enabled = haloR.enabled = false; return; }
            mr.enabled = haloR.enabled = true;
            Vector3 b = p.FlashAim, d = b - a; float L = d.magnitude; if (L < 0.2f) { mr.enabled = false; L = 0.2f; }
            if (L > 55f) { b = a + d * (55f / L); L = 55f; }
            Length = L; d = (b - a) / L; Vector3 eye = p.cam.transform.position;
            for (int i = 0; i <= Seg; i++)
            {
                float u = i / (float)Seg, s = L * u * u * (0.35f + 0.65f * u) , end = L > 54f ? 1f - Mathf.SmoothStep(0.55f, 1f, u) : 1f - 0.7f * Mathf.SmoothStep(0.85f, 1f, u);
                Vector3 c = a + d * s, side = Vector3.Cross(d, c - eye); side = side.sqrMagnitude > 1e-9f ? side.normalized : p.cam.transform.right;
                float fall = 1f / (1f + s * 0.11f);
                for (int k = 0; k < 2; k++)
                {
                    float r = k == 0 ? 0.034f + s * 0.034f : 0.05f + s * 0.095f;
                    int j = i * 4 + k * 2; v[j] = c - side * r; v[j + 1] = c + side * r;
                    var cc = new Color(1f, 0.94f, 0.82f, (k == 0 ? 0.34f : 0.12f) * amount * fall * end); col[j] = cc; col[j + 1] = cc;
                }
            }
            mesh.vertices = v; mesh.colors = col; mesh.RecalculateBounds();
            halo.position = a; halo.rotation = Quaternion.LookRotation(a - eye); halo.localScale = Vector3.one * (PlayerView.Third ? 0.34f : 0.26f);
            haloMat.SetColor("_BaseColor", new Color(1.6f, 1.45f, 1.2f, 0.75f * amount));
        }
    }
}
