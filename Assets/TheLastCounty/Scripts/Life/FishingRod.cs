using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>A spinning rod built by code: cork handle, reel with a turning crank, and a blank of twelve jointed pieces that bends
    /// toward what pulls it. Handle at the origin, tip along +Z.</summary>
    public class FishingRod : MonoBehaviour
    {
        const int Seg = 12; const float SegLen = 0.15f, First = 0.24f;
        readonly Transform[] joint = new Transform[Seg]; Transform crank, spool; float bend, spin;
        public Transform Tip { get; private set; } public Transform CrankKnob { get; private set; }

        public static FishingRod Create(Transform parent, int layer, bool shadows)
        {
            var go = new GameObject("VaraDePesca"); go.transform.SetParent(parent, false); var r = go.AddComponent<FishingRod>(); r.Build();
            go.SetLayerRecursive(layer);
            foreach (var m in go.GetComponentsInChildren<Renderer>()) { m.shadowCastingMode = shadows ? ShadowCastingMode.On : ShadowCastingMode.Off; m.receiveShadows = shadows; }
            return r;
        }

        static Transform Piece(Transform parent, MeshBuilder mb, string n) { var g = new GameObject(n); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = mb.Build(n); g.AddComponent<MeshRenderer>().sharedMaterials = mb.Materials.ToArray(); return g.transform; }

        void Build()
        {
            var cork = Mats.Lit(new Color(0.62f, 0.44f, 0.27f), null, 1f, 0.18f); var blank = Mats.Lit(new Color(0.05f, 0.09f, 0.07f), null, 1f, 0.72f, 0.1f); var steel = Mats.Lit(new Color(0.6f, 0.6f, 0.62f), null, 1f, 0.75f, 0.9f);
            var dark = Mats.Lit(new Color(0.05f, 0.05f, 0.055f), null, 1f, 0.5f, 0.4f); var line = Mats.Lit(new Color(0.75f, 0.8f, 0.72f), null, 1f, 0.5f); var wrap = Mats.Lit(new Color(0.45f, 0.08f, 0.05f), null, 1f, 0.6f);
            var q = Quaternion.Euler(90f, 0f, 0f); var h = new MeshBuilder();
            h.Cylinder(dark, new Vector3(0, 0, -0.215f), 0.02f, 0.0165f, 0.0165f, 18, true, q); h.Cylinder(cork, new Vector3(0, 0, -0.195f), 0.15f, 0.0135f, 0.0125f, 18, true, q);
            h.Cylinder(dark, new Vector3(0, 0, -0.045f), 0.11f, 0.0105f, 0.0105f, 16, true, q); h.Cylinder(steel, new Vector3(0, 0, 0.055f), 0.012f, 0.0125f, 0.0125f, 16, true, q); h.Cylinder(cork, new Vector3(0, 0, 0.067f), 0.1f, 0.0125f, 0.0085f, 18, true, q);
            h.Cylinder(wrap, new Vector3(0, 0, 0.167f), 0.02f, 0.0068f, 0.0062f, 12, true, q); h.Cylinder(blank, new Vector3(0, 0, 0.18f), First - 0.18f, 0.0062f, 0.006f, 12, true, q);
            // reel: foot, stem and body under the seat
            h.Box(dark, new Vector3(0, -0.013f, 0.005f), new Vector3(0.011f, 0.005f, 0.075f)); h.Box(dark, new Vector3(0, -0.036f, 0f), new Vector3(0.009f, 0.046f, 0.014f)); h.Box(dark, new Vector3(0, -0.072f, -0.004f), new Vector3(0.026f, 0.036f, 0.042f));
            h.Cylinder(steel, new Vector3(0, -0.072f, 0.016f), 0.006f, 0.023f, 0.023f, 22, true, q); Piece(transform, h, "Cabo");
            var sp = new MeshBuilder(); sp.Cylinder(steel, new Vector3(0, 0, 0f), 0.005f, 0.021f, 0.021f, 22, true, q); sp.Cylinder(line, new Vector3(0, 0, 0.005f), 0.02f, 0.0165f, 0.0165f, 22, true, q); sp.Cylinder(steel, new Vector3(0, 0, 0.025f), 0.005f, 0.0195f, 0.021f, 22, true, q); sp.Box(steel, new Vector3(0.024f, 0f, 0.017f), new Vector3(0.0025f, 0.005f, 0.028f));
            spool = Piece(transform, sp, "Carretel"); spool.localPosition = new Vector3(0, -0.072f, 0.022f);
            var cr = new MeshBuilder(); cr.Cylinder(steel, Vector3.zero, 0.022f, 0.0035f, 0.0035f, 10, true, Quaternion.Euler(0, 0, 90f)); cr.Box(steel, new Vector3(-0.022f, -0.021f, 0f), new Vector3(0.0035f, 0.046f, 0.007f)); cr.Cylinder(dark, new Vector3(-0.024f, -0.043f, 0f), 0.022f, 0.0065f, 0.0075f, 12, true, Quaternion.Euler(0, 0, 90f));
            crank = Piece(transform, cr, "Manivela"); crank.localPosition = new Vector3(-0.013f, -0.072f, -0.004f); CrankKnob = crank.NewChild("Punho", new Vector3(-0.036f, -0.043f, 0f));
            Transform par = transform; float z = First;
            for (int i = 0; i < Seg; i++)
            {
                var j = par.NewChild("J" + i, new Vector3(0, 0, i == 0 ? First : SegLen)); joint[i] = j; float r0 = Mathf.Lerp(0.006f, 0.0014f, i / (float)Seg), r1 = Mathf.Lerp(0.006f, 0.0014f, (i + 1f) / Seg);
                var mb = new MeshBuilder(); mb.Cylinder(blank, Vector3.zero, SegLen, r0, r1, 10, true, q);
                if (i % 2 == 1 || i == Seg - 1)
                {
                    // line guide: wrapped foot and a ring under the blank
                    float gr = Mathf.Lerp(0.0125f, 0.0035f, i / (Seg - 1f)); mb.Cylinder(wrap, new Vector3(0, 0, SegLen * 0.5f - 0.012f), 0.024f, r0 * 1.25f, r0 * 1.2f, 10, true, q);
                    for (int k = 0; k < 12; k++) { float a = k / 12f * Mathf.PI * 2f; mb.Box(steel, new Vector3(Mathf.Sin(a) * gr, -r0 - gr - 0.002f + Mathf.Cos(a) * gr, SegLen * 0.5f), new Vector3(gr * 0.56f, 0.0014f, 0.002f), Quaternion.Euler(0, 0, -a * Mathf.Rad2Deg)); }
                }
                Piece(j, mb, "Vara" + i); par = j; z += SegLen;
            }
            Tip = par.NewChild("Ponta", new Vector3(0, 0, SegLen));
        }

        /// <summary>amount 0..1 bends the blank toward a world direction; crank turns per second.</summary>
        public void Pose(float amount, Vector3 pull, float turns, float dt)
        {
            bend = Mathf.Lerp(bend, amount, 1f - Mathf.Exp(-dt * 11f)); spin += turns * dt * 360f;
            crank.localRotation = Quaternion.Euler(spin, 0f, 0f); spool.localRotation = Quaternion.Euler(0f, 0f, spin * 4.2f);
            Vector3 l = transform.InverseTransformDirection(pull); l.z = 0f; if (l.sqrMagnitude < 1e-5f) l = Vector3.down; l.Normalize(); Vector3 axis = Vector3.Cross(Vector3.forward, l);
            for (int i = 0; i < Seg; i++) joint[i].localRotation = Quaternion.AngleAxis(bend * Mathf.Lerp(2.2f, 13.5f, Mathf.Pow(i / (Seg - 1f), 1.3f)), axis);
        }
    }

    /// <summary>Fish models (Resources/Fauna/Fish, made by Tools/fishing/make_fish.py): length 1, head to +Z.</summary>
    public static class FishModel
    {
        static Dictionary<string, Mesh> meshes; static Material eye; static readonly Dictionary<string, Material> skin = new Dictionary<string, Material>();
        public static GameObject Spawn(string id, Transform parent, float length)
        {
            if (meshes == null) meshes = PH.ReadContainer("Fauna/Fish/fish");
            if (meshes == null || !meshes.TryGetValue(id, out var m)) return null;
            if (!skin.TryGetValue(id, out var s) || s == null) skin[id] = s = Mats.Lit(Color.white, Resources.Load<Texture2D>("Fauna/Fish/" + id + "_d"), 1f, 0.72f, 0.05f);
            if (eye == null) eye = Mats.Lit(Color.white, Resources.Load<Texture2D>("Fauna/Fish/eye_d"), 1f, 0.9f);
            var go = new GameObject("Peixe_" + id); go.transform.SetParent(parent, false); go.transform.localScale = Vector3.one * length;
            go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterials = new[] { s, eye };
            return go;
        }
        public static bool Ready { get { if (meshes == null) meshes = PH.ReadContainer("Fauna/Fish/fish"); return meshes != null && meshes.Count >= 6; } }
    }

    /// <summary>Rings, spray and sounds of the water.</summary>
    public class WaterFx : MonoBehaviour
    {
        static Texture2D ringTex; static AudioClip[] plop, splash; static AudioClip cast, snap, click; const int Rate = 22050;
        float t, life, size; Material mat;

        static Texture2D RingTex()
        {
            if (ringTex != null) return ringTex; const int N = 128; ringTex = new Texture2D(N, N, TextureFormat.RGBA32, true, true) { wrapMode = TextureWrapMode.Clamp, name = "ring" };
            for (int y = 0; y < N; y++) for (int x = 0; x < N; x++)
                { float dx = (x + 0.5f) / N * 2f - 1f, dy = (y + 0.5f) / N * 2f - 1f, r = Mathf.Sqrt(dx * dx + dy * dy); float a = Mathf.Exp(-(r - 0.86f) * (r - 0.86f) / 0.0022f) + 0.55f * Mathf.Exp(-(r - 0.62f) * (r - 0.62f) / 0.002f) + 0.3f * Mathf.Exp(-(r - 0.4f) * (r - 0.4f) / 0.002f); ringTex.SetPixel(x, y, new Color(1, 1, 1, Mathf.Clamp01(a) * Mathf.Clamp01((1f - r) * 12f))); }
            ringTex.Apply(true, true); return ringTex;
        }

        public static void Ring(Vector3 at, float size, float life = 1.8f, float alpha = 0.5f)
        {
            var g = new GameObject("Onda"); g.transform.position = at + Vector3.up * 0.025f; g.transform.rotation = Quaternion.Euler(90f, 0f, 0f); g.AddComponent<MeshFilter>().sharedMesh = Prim.Get(PrimitiveType.Quad);
            var r = g.AddComponent<MeshRenderer>(); r.shadowCastingMode = ShadowCastingMode.Off; var f = g.AddComponent<WaterFx>(); f.life = life; f.size = size;
            float day = DayNight.I != null ? 1f - DayNight.I.Night01 * 0.8f : 1f; f.mat = Mats.ParticleAlpha(RingTex(), new Color(0.85f * day, 0.92f * day, 0.95f * day, alpha)); f.a0 = alpha; r.sharedMaterial = f.mat; f.Update();
        }
        float a0;
        void Update()
        {
            t += Time.deltaTime; float u = t / life; if (u >= 1f) { Destroy(mat); Destroy(gameObject); return; }
            transform.localScale = Vector3.one * size * Mathf.Lerp(0.15f, 1f, 1f - (1f - u) * (1f - u)); var c = mat.GetColor("_BaseColor"); c.a = a0 * (1f - u) * (1f - u); mat.SetColor("_BaseColor", c);
        }

        static float Lit => DayNight.I != null ? 1f - DayNight.I.Night01 * 0.88f : 1f;   // the spray has no light of its own
        public static void Splash(Vector3 at, float power)
        {
            Ring(at, 0.8f + 1.6f * power, 1.4f + power, 0.6f); Ring(at, 0.4f + 0.8f * power, 1f, 0.6f);
            FX.Smoke(at + Vector3.up * 0.06f, Vector3.up * (0.8f + 1.6f * power), 2 + Mathf.RoundToInt(power * 6f), new Color(0.86f * Lit, 0.92f * Lit, 0.95f * Lit, 0.35f), 0.14f + 0.22f * power);
            Init(); AudioManager.At(AudioManager.Pick(power > 0.35f ? splash : plop), at, Mathf.Lerp(0.35f, 0.9f, power), 0.1f, 2f, 45f);
        }

        static void Init()
        {
            if (cast != null) return;
            plop = new AudioClip[3]; splash = new AudioClip[3];
            for (int i = 0; i < 3; i++)
            {
                // plop: a bubble closing (rising sine) with a little spray
                var d = Synth.Buf(0.35f, Rate); var r = new System.Random(80 + i); float ph = 0f; for (int k = 0; k < d.Length; k++) { float t = k / (float)Rate, f = Mathf.Lerp(260f + i * 40f, 760f, Mathf.Clamp01(t / 0.09f)); ph += f / Rate; d[k] = Mathf.Sin(ph * 2f * Mathf.PI) * Mathf.Exp(-t * 26f) * Mathf.Clamp01(t * 300f) * 0.8f; } Synth.AddNoiseBurst(d, 0, Rate, 0.3f, 24f, 3600f, 900f, r, 0.004f); plop[i] = Synth.Clip("agua_plop" + i, d, Rate, 0.7f);
                var s = Synth.Buf(1.1f, Rate); r = new System.Random(90 + i); Synth.AddNoiseBurst(s, 0, Rate, 0.9f, 7f, 2600f, 220f, r, 0.012f); Synth.AddNoiseBurst(s, (int)(Rate * 0.12f), Rate, 0.5f, 5f, 5200f, 1400f, r, 0.05f);
                for (int b = 0; b < 14; b++) { int at = r.Next((int)(Rate * 0.1f), (int)(Rate * 0.8f)); float f = 500f + (float)r.NextDouble() * 1100f; Synth.AddDecaySines(s, at, Rate, 0.14f, 38f, f); } splash[i] = Synth.Clip("agua_espirro" + i, s, Rate, 0.85f);
            }
            var c = Synth.Buf(0.55f, Rate); var rr = new System.Random(7); float lp = 0f, hp = 0f, pv = 0f; for (int k = 0; k < c.Length; k++) { float t = k / (float)Rate, u = t / 0.55f, a = 1f - Mathf.Exp(-2f * Mathf.PI * Mathf.Lerp(900f, 3400f, Mathf.Sin(u * Mathf.PI)) / Rate); lp += (Synth.Noise(rr) - lp) * a; hp = 0.95f * (hp + lp - pv); pv = lp; c[k] = hp * Mathf.Pow(Mathf.Sin(Mathf.Clamp01(u * 1.15f) * Mathf.PI), 2f); } cast = Synth.Clip("vara_arremesso", c, Rate, 0.6f);
            var n = Synth.Buf(0.25f, Rate); Synth.AddNoiseBurst(n, 0, Rate, 0.9f, 120f, 6000f, 900f, new System.Random(3)); Synth.AddDecaySines(n, 0, Rate, 0.4f, 30f, 1450f, 2210f); snap = Synth.Clip("linha_arrebenta", n, Rate, 0.8f);
            var l = Synth.Buf(0.03f, Rate); Synth.AddDecaySines(l, 0, Rate, 0.4f, 260f, 2900f, 4300f); Synth.AddNoiseBurst(l, 0, Rate, 0.3f, 420f, 7000f, 1500f, new System.Random(4)); click = Synth.Clip("carretilha_clique", l, Rate, 0.45f);
        }
        public static void Cast(Vector3 at) { Init(); AudioManager.At(cast, at, 0.6f); }
        public static void Snap(Vector3 at) { Init(); AudioManager.At(snap, at, 0.8f); }
        public static void Click(Vector3 at, float pitch) { Init(); if (AudioManager.I != null) AudioManager.I.PlayAt(click, at, 0.22f, pitch, 1f, 14f); }
    }
}
