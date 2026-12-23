using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>Furniture, outdoor props, vehicles, signs and pickup objects.</summary>
    public static partial class Props
    {
        public static readonly List<Light> NightLights = new List<Light>();
        public static readonly List<Renderer> NightEmissives = new List<Renderer>();
        static Font font;
        public static Font Font { get { if (font == null) font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf"); return font; } }

        static void B(Kit k, Material m, Vector3 o, float rot, Vector3 off, Vector3 size, bool col = true, float xRot = 0f, float zRot = 0f)
        {
            var q = Quaternion.Euler(0, rot, 0);
            k.Box(m, o + q * off, size, col, rot, xRot, zRot);
        }

        // ------------------------------------------------------------------ real models (Resources/PH, CC0)
        // Procedural props face -Z; the real models face +Z, hence the +180 on yaw where it matters.

        /// <summary>Pass as seed to Shelf() for empty shelving (bar back shelf).</summary>
        public const int NoGoods = 999;

        static bool R(Kit k, string name, Vector3 p, float rot, float scale = 1f, string part = null, bool collide = true, Surface s = Surface.Wood)
            => PH.Spawn(name, k.root, p, rot, scale, part, collide, s) != null;

        static bool RS(Kit k, string name, Vector3 p, float rot, Vector3 size, bool collide = true, Surface s = Surface.Wood)
            => PH.Stretch(name, k.root, p, rot, size, null, collide, s) != null;

        /// <summary>Places a real model (if available) — used by the world dressing code.</summary>
        public static bool Real(Transform parent, string name, Vector3 localPos, float rot, float scale = 1f, string part = null, bool collide = true, Surface s = Surface.Wood)
            => PH.Spawn(name, parent, localPos, rot, scale, part, collide, s) != null;

        /// <summary>Real model on the terrain at a world XZ position.</summary>
        public static bool RealGround(Transform parent, string name, Vector2 pos, float rot, float scale = 1f, string part = null, bool collide = true, Surface s = Surface.Wood, float sink = 0.02f)
        {
            var go = PH.Spawn(name, parent, Vector3.zero, 0f, scale, part, collide, s);
            if (go == null) return false;
            go.transform.position = WorldMap.Ground(pos, -sink);
            go.transform.rotation = Quaternion.Euler(0, rot, 0);
            return true;
        }

        // ------------------------------------------------------------------ furniture

        public static void Table(Kit k, Vector3 p, float rot, float w = 1.4f, float d = 0.8f, Material m = null)
        {
            AddTop(k, p, rot, w, d, m == null && PH.Has("diningtable") ? 0.8f : 0.785f, false);
            if (m == null && RS(k, "diningtable", p, rot, new Vector3(w, 0.8f, d))) return;
            m = m ?? WM.Wood;
            B(k, m, p, rot, new Vector3(0, 0.76f, 0), new Vector3(w, 0.05f, d));
            for (int i = 0; i < 4; i++)
                B(k, m, p, rot, new Vector3((i % 2 == 0 ? -1 : 1) * (w * 0.5f - 0.06f), 0.37f, (i < 2 ? -1 : 1) * (d * 0.5f - 0.06f)), new Vector3(0.06f, 0.74f, 0.06f), false);
        }

        public static void Chair(Kit k, Vector3 p, float rot, Material m = null)
        {
            if (m == null && R(k, "diningchair", p, rot + 180f)) return;
            m = m ?? WM.Wood;
            B(k, m, p, rot, new Vector3(0, 0.45f, 0), new Vector3(0.45f, 0.05f, 0.45f));
            B(k, m, p, rot, new Vector3(0, 0.75f, 0.2f), new Vector3(0.45f, 0.55f, 0.05f), false);
            for (int i = 0; i < 4; i++)
                B(k, m, p, rot, new Vector3((i % 2 == 0 ? -1 : 1) * 0.19f, 0.22f, (i < 2 ? -1 : 1) * 0.19f), new Vector3(0.04f, 0.45f, 0.04f), false);
        }

        public static void Bed(Kit k, Vector3 p, float rot, bool messy = false, bool sleep = false)
        {
            if (sleep)
            {
                var sgo = new GameObject("SleepSpot");
                sgo.transform.SetParent(k.root, false);
                sgo.transform.localPosition = p;
                sgo.transform.localRotation = Quaternion.Euler(0, rot, 0);
                sgo.AddComponent<BedInteractable>().EnsureTrigger(new Vector3(1.3f, 0.9f, 2.0f), new Vector3(0, 0.45f, 0));
            }
            if (PH.Has("bed"))
            {
                RS(k, "bed", p, rot + 180f, new Vector3(1.2f, 1.25f, 2.05f), true, Surface.Metal);
                B(k, WM.Mattress, p, rot, new Vector3(0, 0.62f, 0f), new Vector3(1.1f, 0.16f, 1.9f), false);
                B(k, WM.Fabric, p, rot, new Vector3(0, 0.72f, -0.25f), new Vector3(1.14f, 0.05f, 1.3f), false, messy ? 4f : 0f, messy ? 3f : 0f);
                B(k, WM.White, p, rot, new Vector3(0, 0.75f, 0.7f), new Vector3(0.75f, 0.11f, 0.33f), false);
                return;
            }
            B(k, WM.Wood, p, rot, new Vector3(0, 0.25f, 0), new Vector3(1.5f, 0.3f, 2.05f));
            B(k, WM.Mattress, p, rot, new Vector3(0, 0.48f, 0.02f), new Vector3(1.4f, 0.18f, 1.95f), false);
            B(k, WM.Fabric, p, rot, new Vector3(0, 0.6f, -0.25f), new Vector3(1.42f, 0.06f, 1.3f), false, messy ? 4f : 0f, messy ? 3f : 0f);
            B(k, WM.White, p, rot, new Vector3(0, 0.62f, 0.75f), new Vector3(0.9f, 0.12f, 0.35f), false);
            B(k, WM.Wood, p, rot, new Vector3(0, 0.6f, 1.02f), new Vector3(1.5f, 1.1f, 0.06f), false);
        }

        public static void Shelf(Kit k, Vector3 p, float rot, bool books = true, float w = 1.2f, int seed = 0)
        {
            if (books && w <= 1.6f && PH.Has("bookshelf"))
            {
                // the real bookshelf faces +Z; fill its shelves with procedural books
                float sc = Mathf.Clamp(w / 1.38f, 0.75f, 1.15f);
                R(k, "bookshelf", p + Quaternion.Euler(0, rot, 0) * new Vector3(0, 0, 0.12f), rot + 180f, sc);
                var brng = new Rng(seed + (int)(p.x * 13 + p.z * 7));
                float[] ys = { 0.10f, 0.36f, 0.66f, 0.95f, 1.28f, 1.65f };
                float half = 0.62f * sc;
                foreach (float y0 in ys)
                {
                    float x = -half;
                    while (x < half - 0.06f)
                    {
                        float bw = brng.Range(0.025f, 0.06f), bh = brng.Range(0.16f, 0.24f);
                        if (brng.Chance(0.2f)) { x += 0.14f; continue; }
                        var mat = brng.Pick(new[] { WM.Book, WM.BookRed, WM.BookGreen, WM.Paper });
                        B(k, mat, p, rot, new Vector3(x + bw * 0.5f, y0 * sc + bh * 0.5f + 0.012f, 0.1f), new Vector3(bw, bh, 0.2f), false, 0, brng.Chance(0.1f) ? 12f : 0f);
                        x += bw + 0.004f;
                    }
                }
                return;
            }
            if (!books && PH.Has("shelfsteel2"))
            {
                // metal store shelving units stocked with real small goods
                int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.62f));
                float step = w / n;
                var srng = new Rng(seed + 31 + (int)(p.x * 11 + p.z * 5));
                string[] goods = { "longlife", "box", "wine", "foodcan", "oiltin", "longlife", "cleaner1", "cleaner3", "foodcan" };
                float[] levels = { 0.13f, 0.64f, 1.15f, 1.65f };
                for (int i = 0; i < n; i++)
                {
                    float cx = -w * 0.5f + step * (i + 0.5f);
                    R(k, "shelfsteel2", p + Quaternion.Euler(0, rot, 0) * new Vector3(cx, 0, 0.05f), rot + 180f, 1f, null, true, Surface.Metal);
                    foreach (float ly in levels)
                    {
                        if (seed == NoGoods || srng.Chance(0.25f)) continue;
                        string g = srng.Pick(goods);
                        int count = g == "jerrycan" ? 1 : srng.Range(1, 3);
                        for (int c = 0; c < count; c++)
                        {
                            var lp = p + Quaternion.Euler(0, rot, 0) * new Vector3(cx - 0.16f + c * 0.16f + srng.Range(-0.03f, 0.03f), ly + 0.02f, 0.05f);
                            float gs = g == "box" ? 0.55f : g == "foodcan" ? 1.7f : 1f;
                            string part = g == "wine" || g == "longlife" || g == "foodcan" ? PH.PartName(g, srng.Range(0, 3)) : null;
                            R(k, g, lp, rot + srng.Range(-25f, 25f) + 180f, gs, part, false);
                        }
                    }
                }
                return;
            }
            B(k, WM.Wood, p, rot, new Vector3(0, 1.0f, 0.15f), new Vector3(w, 2f, 0.04f));
            B(k, WM.Wood, p, rot, new Vector3(-w * 0.5f, 1f, 0), new Vector3(0.04f, 2f, 0.32f), false);
            B(k, WM.Wood, p, rot, new Vector3(w * 0.5f, 1f, 0), new Vector3(0.04f, 2f, 0.32f), false);
            var rng = new Rng(seed + (int)(p.x * 13 + p.z * 7));
            for (int s = 0; s < 4; s++)
            {
                float y = 0.1f + s * 0.5f;
                B(k, WM.Wood, p, rot, new Vector3(0, y, 0), new Vector3(w, 0.03f, 0.32f), s == 0);
                if (!books) continue;
                float x = -w * 0.5f + 0.06f;
                while (x < w * 0.5f - 0.1f)
                {
                    float bw = rng.Range(0.03f, 0.07f), bh = rng.Range(0.2f, 0.34f);
                    if (rng.Chance(0.15f)) { x += 0.12f; continue; }
                    var mat = rng.Pick(new[] { WM.Book, WM.BookRed, WM.BookGreen, WM.Paper });
                    B(k, mat, p, rot, new Vector3(x + bw * 0.5f, y + bh * 0.5f + 0.015f, 0.02f), new Vector3(bw, bh, 0.22f), false, 0, rng.Chance(0.1f) ? 12f : 0f);
                    x += bw + 0.005f;
                }
            }
        }

        public static void Counter(Kit k, Vector3 p, float rot, float len, Material top = null, Material body = null)
        {
            AddTop(k, p, rot, len, 0.66f, 1.06f, true);
            B(k, body ?? WM.Wood, p, rot, new Vector3(0, 0.5f, 0), new Vector3(len, 1f, 0.6f));
            {
                // panelled front, plinth and moulding, on both faces (counters are seen from both sides)
                var bq = Quaternion.Euler(0, rot, 0); var bm = body ?? WM.Wood; int n = Mathf.Max(1, Mathf.RoundToInt(len / 0.7f));
                foreach (float f in new[] { -1f, 1f })
                {
                    k.detail.Box(WM.TrimDark, p + bq * new Vector3(0, 0.05f, f * 0.304f), new Vector3(len + 0.01f, 0.1f, 0.012f), bq);
                    k.detail.Box(top ?? WM.WoodLight, p + bq * new Vector3(0, 0.975f, f * 0.31f), new Vector3(len + 0.03f, 0.045f, 0.03f), bq);
                    for (int i = 0; i < n; i++)
                    {
                        float cx = (i + 0.5f - n * 0.5f) * len / n, pw = len / n - 0.1f;
                        foreach (float e in new[] { -1f, 1f })
                        {
                            k.detail.Box(bm, p + bq * new Vector3(cx + e * (pw * 0.5f), 0.53f, f * 0.306f), new Vector3(0.05f, 0.8f, 0.022f), bq);
                            k.detail.Box(bm, p + bq * new Vector3(cx, 0.53f + e * 0.375f, f * 0.306f), new Vector3(pw, 0.05f, 0.022f), bq);
                        }
                    }
                }
            }
            B(k, top ?? WM.WoodLight, p, rot, new Vector3(0, 1.03f, 0), new Vector3(len + 0.06f, 0.06f, 0.68f), false);
        }

        public static void Desk(Kit k, Vector3 p, float rot, bool papers = true)
        {
            if (PH.Has("officedesk"))
            {
                RS(k, "officedesk", p, rot + 180f, new Vector3(1.5f, 0.78f, 0.75f), true, Surface.Metal);
                if (papers)
                {
                    var q = Quaternion.Euler(0, rot, 0);
                    B(k, WM.Paper, p, rot, new Vector3(0.1f, 0.785f, 0.05f), new Vector3(0.3f, 0.006f, 0.22f), false);
                    if (!R(k, "clipboard", p + q * new Vector3(0.38f, 0.785f, -0.05f), rot + 15f, 1f, null, false)) B(k, WM.Paper, p, rot, new Vector3(0.35f, 0.795f, -0.1f), new Vector3(0.22f, 0.01f, 0.3f), false);
                    if (!R(k, "radio", p + q * new Vector3(-0.45f, 0.785f, 0.12f), rot + 180f, 0.8f, null, false)) B(k, WM.Black, p, rot, new Vector3(-0.45f, 0.86f, 0.15f), new Vector3(0.22f, 0.15f, 0.18f), false);
                    R(k, "binder", p + q * new Vector3(-0.05f, 0.785f, 0.2f), rot - 10f, 1f, null, false);
                }
                return;
            }
            B(k, WM.Wood, p, rot, new Vector3(0, 0.76f, 0), new Vector3(1.5f, 0.05f, 0.75f));
            B(k, WM.Wood, p, rot, new Vector3(-0.55f, 0.38f, 0), new Vector3(0.4f, 0.76f, 0.7f));
            B(k, WM.Wood, p, rot, new Vector3(0.72f, 0.38f, 0), new Vector3(0.05f, 0.76f, 0.7f), false);
            if (papers)
            {
                B(k, WM.Paper, p, rot, new Vector3(0.1f, 0.79f, 0.05f), new Vector3(0.3f, 0.01f, 0.22f), false, 0, 0);
                B(k, WM.Paper, p, rot, new Vector3(0.35f, 0.795f, -0.1f), new Vector3(0.22f, 0.01f, 0.3f), false);
                B(k, WM.Black, p, rot, new Vector3(-0.45f, 0.86f, 0.15f), new Vector3(0.22f, 0.15f, 0.18f), false); // phone/radio
            }
        }

        public static void Cabinet(Kit k, Vector3 p, float rot, float w = 0.9f, float h = 1.8f, Material m = null)
        {
            if (m == WM.Fridge) { DrinksFridge(k, p, rot, w, h); return; }
            if (RS(k, "cabinet", p, rot + 180f, new Vector3(w, Mathf.Min(h, 1.3f), 0.5f))) return;
            B(k, m ?? WM.Wood, p, rot, new Vector3(0, h * 0.5f, 0), new Vector3(w, h, 0.5f));
            B(k, WM.Brass, p, rot, new Vector3(0.05f, h * 0.55f, -0.26f), new Vector3(0.03f, 0.12f, 0.02f), false);
            B(k, WM.Brass, p, rot, new Vector3(-0.05f, h * 0.55f, -0.26f), new Vector3(0.03f, 0.12f, 0.02f), false);
        }

        public static void Stove(Kit k, Vector3 p, float rot)
        {
            if (RS(k, "stove", p, rot + 180f, new Vector3(0.74f, 0.92f, 0.66f), true, Surface.Metal))
            {
                var sq = Quaternion.Euler(0, rot, 0);
                if (Vary(k, p, 2) == 0) R(k, "enamelpot", p + sq * new Vector3(-0.16f, 0.92f, 0.1f), rot + 40f, 1f, null, false);
                else R(k, "kettle", p + sq * new Vector3(0.16f, 0.92f, 0.08f), rot + 200f, 0.9f, null, false);
                return;
            }
            B(k, WM.White, p, rot, new Vector3(0, 0.45f, 0), new Vector3(0.75f, 0.9f, 0.65f));
            B(k, WM.Black, p, rot, new Vector3(0, 0.91f, 0), new Vector3(0.7f, 0.02f, 0.6f), false);
            B(k, WM.Black, p, rot, new Vector3(0, 0.45f, -0.33f), new Vector3(0.55f, 0.4f, 0.02f), false);
        }

        public static void FridgeUnit(Kit k, Vector3 p, float rot)
        {
            // rounded two-door refrigerator
            var q = Quaternion.Euler(0, rot, 0);
            k.Collider(p + Vector3.up * 0.85f, new Vector3(0.75f, 1.7f, 0.7f), q, Surface.Metal);
            void X(Material m, Vector3 o, Vector3 s) => k.mb.Box(m, p + q * o, s, q);
            X(WM.Fridge, new Vector3(0, 0.88f, 0.03f), new Vector3(0.74f, 1.62f, 0.62f)); X(WM.Black, new Vector3(0, 0.05f, 0.02f), new Vector3(0.7f, 0.1f, 0.6f));
            foreach (var dd in new[] { (0.62f, 1.02f), (1.42f, 0.5f) })
            {
                X(WM.Fridge, new Vector3(0, dd.Item1, -0.31f), new Vector3(0.73f, dd.Item2, 0.05f)); X(WM.Fridge, new Vector3(0, dd.Item1, -0.34f), new Vector3(0.68f, dd.Item2 - 0.05f, 0.03f));
            }
            foreach (float y in new[] { 0.92f, 1.32f }) { X(WM.Chrome, new Vector3(0.28f, y, -0.385f), new Vector3(0.025f, 0.24f, 0.022f)); foreach (float e in new[] { -0.1f, 0.1f }) X(WM.Chrome, new Vector3(0.28f, y + e, -0.365f), new Vector3(0.02f, 0.02f, 0.035f)); }
            X(WM.Chrome, new Vector3(-0.22f, 1.58f, -0.357f), new Vector3(0.14f, 0.03f, 0.008f));
            if (Vary(k, p, 3) != 0) foreach (var n in new[] { (-0.1f, 0.95f, WM.Paper), (0.02f, 0.88f, WM.LineYellow), (-0.14f, 0.82f, WM.Paper) }) k.detail.Box(n.Item3, p + q * new Vector3(n.Item1, n.Item2, -0.357f), new Vector3(0.1f, 0.12f, 0.004f), q * Quaternion.Euler(0, 0, 6f));
        }

        public static void Sofa(Kit k, Vector3 p, float rot, Material m = null)
        {
            int sv = Vary(k, p, 3); var sq = Quaternion.Euler(0, rot, 0);
            bool sofa = sv == 0 && RS(k, "sofa3", p, rot + 180f, new Vector3(2.15f, 0.95f, 0.88f)) || R(k, "sofa", p, rot + 180f, 1.2f, null, true, Surface.Wood);
            if (sofa)
            {
                R(k, "pillow", p + sq * new Vector3(-0.62f, 0.5f, 0.06f), rot + 160f, 0.8f, "a", false); if (sv != 1) R(k, "pillow", p + sq * new Vector3(0.62f, 0.5f, 0.06f), rot + 200f, 0.8f, "b", false);
                return;
            }
            m = m ?? WM.FabricRed;
            B(k, m, p, rot, new Vector3(0, 0.25f, 0), new Vector3(2f, 0.5f, 0.85f));
            B(k, m, p, rot, new Vector3(0, 0.6f, 0.35f), new Vector3(2f, 0.7f, 0.2f), false);
            B(k, m, p, rot, new Vector3(-0.95f, 0.45f, 0), new Vector3(0.15f, 0.4f, 0.85f), false);
            B(k, m, p, rot, new Vector3(0.95f, 0.45f, 0), new Vector3(0.15f, 0.4f, 0.85f), false);
        }

        public static GameObject Fireplace(Kit k, Vector3 p, float rot, bool lit)
        {
            B(k, WM.Stone, p, rot, new Vector3(0, 0.6f, 0.1f), new Vector3(1.6f, 1.2f, 0.6f));
            B(k, WM.Black, p, rot, new Vector3(0, 0.45f, -0.18f), new Vector3(0.9f, 0.7f, 0.05f), false);
            B(k, WM.Stone, p, rot, new Vector3(0, 1.8f, 0.2f), new Vector3(0.8f, 1.3f, 0.4f), false);
            B(k, WM.Wood, p, rot, new Vector3(0, 1.25f, -0.1f), new Vector3(1.8f, 0.08f, 0.35f), false);
            if (!lit) return null;
            var q = Quaternion.Euler(0, rot, 0);
            return FX.Fire(k.root, k.World(p + q * new Vector3(0, 0.12f, -0.35f)), 0.45f);
        }

        public static void Rug(Kit k, Vector3 p, float rot, Vector2 size, Material m = null)
        {
            var rm = m == WM.FabricRed ? WM.RugRed : m == null || m == WM.Fabric ? (Vary(k, p, 2) == 0 ? WM.RugBlue : WM.RugGreen) : m;
            var q = Quaternion.Euler(0, rot, 0); Vector3 r = q * Vector3.right * size.x * 0.5f, f = q * Vector3.forward * size.y * 0.5f, c = p + Vector3.up * 0.012f;
            // the pattern runs along the longer side
            bool turn = size.x > size.y;
            Vector2 U(float x, float z) => turn ? new Vector2(z, x) : new Vector2(x, z);
            k.mb.Quad(rm, c - r - f, c - r + f, c + r + f, c + r - f, U(0, 0), U(0, 1), U(1, 1), U(1, 0));
            k.mb.Box(rm, p + Vector3.up * 0.0055f, new Vector3(size.x, 0.011f, size.y), q, true, true);
        }

        public static void Picture(Kit k, Vector3 p, float rot) => FramedPicture(k, p, rot, 1.1f);

        public static void BarStool(Kit k, Vector3 p)
        {
            if (R(k, "barstool", p, (p.x * 37f) % 360f)) return;
            k.Cyl(WM.Chrome, p, 0.72f, 0.04f, false, 6);
            k.Cyl(WM.Leather, p + Vector3.up * 0.72f, 0.08f, 0.2f, true, 10);
        }

        public static void PoolTable(Kit k, Vector3 p, float rot)
        {
            B(k, WM.Wood, p, rot, new Vector3(0, 0.6f, 0), new Vector3(2.4f, 0.25f, 1.3f));
            B(k, Mats.Named("felt") ?? Mats.Register("felt", Mats.Lit(new Color(0.08f, 0.3f, 0.15f), null, 1f, 0.05f)), p, rot, new Vector3(0, 0.73f, 0), new Vector3(2.2f, 0.02f, 1.1f), false);
            B(k, WM.Wood, p, rot, new Vector3(0, 0.3f, 0), new Vector3(1.8f, 0.6f, 0.8f), false);
        }

        public static void Bottles(Kit k, Vector3 p, float rot, int n, int seed)
        {
            var rng = new Rng(seed);
            var q = Quaternion.Euler(0, rot, 0);
            if (PH.Has("wine"))
            {
                for (int i = 0; i < n; i++)
                    R(k, "wine", p + q * new Vector3(-n * 0.05f + i * 0.1f, 0, rng.Range(-0.04f, 0.04f)), rot + rng.Range(0f, 360f), 1f, PH.PartName("wine", rng.Range(0, 4)), false);
                return;
            }
            for (int i = 0; i < n; i++)
            {
                Vector3 o = p + q * new Vector3(-n * 0.05f + i * 0.1f, 0, rng.Range(-0.05f, 0.05f));
                var m = rng.Chance(0.5f) ? (Mats.Named("bottle_green") ?? Mats.Register("bottle_green", Mats.Lit(new Color(0.1f, 0.3f, 0.12f), null, 1f, 0.9f))) :
                    (Mats.Named("bottle_brown") ?? Mats.Register("bottle_brown", Mats.Lit(new Color(0.3f, 0.15f, 0.05f), null, 1f, 0.9f)));
                k.mb.Cylinder(m, o, 0.22f, 0.035f, 0.035f, 7, true);
                k.mb.Cylinder(m, o + Vector3.up * 0.22f, 0.1f, 0.035f, 0.012f, 7, true);
            }
        }

        public static void JailBars(Kit k, Vector3 a, Vector3 b, float h)
        {
            float len = Vector3.Distance(a, b);
            int n = Mathf.Max(2, Mathf.RoundToInt(len / 0.15f));
            for (int i = 0; i <= n; i++) k.mb.Cylinder(WM.Metal, Vector3.Lerp(a, b, i / (float)n), h, 0.018f, 0.018f, 6, false);
            k.mb.Box(WM.Metal, (a + b) * 0.5f + Vector3.up * h, new Vector3(Mathf.Abs(b.x - a.x) + 0.05f, 0.06f, Mathf.Abs(b.z - a.z) + 0.05f));
            k.mb.Box(WM.Metal, (a + b) * 0.5f + Vector3.up * 1.1f, new Vector3(Mathf.Abs(b.x - a.x) + 0.05f, 0.05f, Mathf.Abs(b.z - a.z) + 0.05f));
            Vector3 c = (a + b) * 0.5f + Vector3.up * h * 0.5f;
            k.Collider(c, new Vector3(Mathf.Abs(b.x - a.x) + 0.08f, h, Mathf.Abs(b.z - a.z) + 0.08f), Quaternion.identity, Surface.Metal);
        }

        public static void Barrel(Kit k, Vector3 p, Material m = null)
        {
            string bn = m == WM.Wood ? "barrels" : (Mathf.Abs((int)(p.x * 7 + p.z * 3)) % 2 == 0 ? "barrel" : "barrel3");
            if (R(k, bn, p, p.x * 53f % 360f, 1f, bn == "barrels" ? "a" : null, true, bn == "barrels" ? Surface.Wood : Surface.Metal)) return;
            k.Cyl(m ?? WM.RustMetal, p, 0.9f, 0.3f, true, 12);
            k.mb.Cylinder(WM.Black, p + Vector3.up * 0.2f, 0.03f, 0.305f, 0.305f, 12, false);
            k.mb.Cylinder(WM.Black, p + Vector3.up * 0.7f, 0.03f, 0.305f, 0.305f, 12, false);
        }

        public static void Crate(Kit k, Vector3 p, float rot, float s = 0.8f)
        {
            if (RS(k, "crate2", p, rot, new Vector3(s, s, s * 1.6f))) return;
            B(k, WM.Plank, p, rot, new Vector3(0, s * 0.5f, 0), Vector3.one * s);
            B(k, WM.TrimDark, p, rot, new Vector3(0, s * 0.5f, -s * 0.5f - 0.01f), new Vector3(s * 1.1f, 0.08f, 0.02f), false, 0, 45f);
        }

        public static void HayBale(Kit k, Vector3 p, float rot, bool round = false)
        {
            if (round) k.mb.Cylinder(WM.Hay, p + Quaternion.Euler(0, rot, 0) * new Vector3(-0.6f, 0.75f, 0), 1.2f, 0.75f, 0.75f, 14, true, Quaternion.Euler(0, rot, 90));
            else B(k, WM.Hay, p, rot, new Vector3(0, 0.25f, 0), new Vector3(1.1f, 0.5f, 0.5f));
            if (round) k.Collider(p + Vector3.up * 0.75f, new Vector3(1.2f, 1.5f, 1.5f), Quaternion.Euler(0, rot, 0), Surface.Hay);
        }

        // ------------------------------------------------------------------ outdoor

        public static Kit Standalone(string name, Transform parent, Vector2 pos, float rot, float yOffset = 0f)
        {
            return new Kit(name, parent, WorldMap.Ground(pos, yOffset), rot);
        }

        public static void Fence(Transform parent, Vector2 a, Vector2 b, Material m = null, bool broken = false)
        {
            m = m ?? WM.Plank;
            float len = Vector2.Distance(a, b);
            int posts = Mathf.Max(1, Mathf.CeilToInt(len / 2.5f));
            var k = new Kit("Fence", parent, WorldMap.Ground(a), 0f);
            Vector3 origin = k.root.position;
            var rng = new Rng((int)(a.x * 31 + b.y * 17));
            for (int i = 0; i <= posts; i++)
            {
                Vector2 p = Vector2.Lerp(a, b, i / (float)posts);
                Vector3 wp = WorldMap.Ground(p);
                k.Box(m, wp - origin + Vector3.up * 0.6f, new Vector3(0.12f, 1.3f, 0.12f), true);
                if (i == posts) break;
                Vector2 q = Vector2.Lerp(a, b, (i + 1) / (float)posts);
                Vector3 wq = WorldMap.Ground(q);
                Vector3 mid = (wp + wq) * 0.5f - origin;
                Vector3 dir = wq - wp;
                float yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(dir.y, new Vector2(dir.x, dir.z).magnitude) * Mathf.Rad2Deg;
                for (int r = 0; r < 2; r++)
                {
                    if (broken && rng.Chance(0.25f)) continue;
                    k.mb.Box(m, mid + Vector3.up * (0.5f + r * 0.45f), new Vector3(0.05f, 0.12f, dir.magnitude + 0.1f), Quaternion.Euler(pitch, yaw, 0));
                }
                k.Collider(mid + Vector3.up * 0.7f, new Vector3(0.1f, 1f, dir.magnitude), Quaternion.Euler(pitch, yaw, 0), Surface.Wood);
            }
            k.Finish();
        }

        public static void PowerLine(Transform parent, Vector2[] pts)
        {
            Vector3[] tops = new Vector3[pts.Length];
            for (int i = 0; i < pts.Length; i++)
            {
                var k = Standalone("PowerPole", parent, pts[i], 0f);
                k.Cyl(WM.Log, Vector3.down * 0.5f, 8.5f, 0.14f, true, 8, 0.11f);
                Vector2 dir = i < pts.Length - 1 ? pts[i + 1] - pts[i] : pts[i] - pts[i - 1];
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                k.Box(WM.Log, new Vector3(0, 7.6f, 0), new Vector3(1.8f, 0.12f, 0.12f), false, yaw + 90f);
                k.Finish();
                tops[i] = k.root.position + Vector3.up * 7.7f;
            }
            var wireMat = Mats.Unlit(new Color(0.03f, 0.03f, 0.03f));
            for (int side = -1; side <= 1; side += 2)
            {
                var go = new GameObject("Wire");
                go.transform.SetParent(parent, false);
                var lr = go.AddComponent<LineRenderer>();
                lr.sharedMaterial = wireMat; lr.startWidth = lr.endWidth = 0.025f;
                lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                var list = new List<Vector3>();
                for (int i = 0; i < tops.Length - 1; i++)
                {
                    Vector3 a = tops[i], b = tops[i + 1];
                    Vector3 d = (b - a).Flat().normalized; Vector3 perp = new Vector3(-d.z, 0, d.x) * 0.8f * side;
                    for (int s = 0; s < 8; s++)
                    {
                        float t = s / 8f;
                        list.Add(Vector3.Lerp(a, b, t) + perp - Vector3.up * Mathf.Sin(t * Mathf.PI) * 0.9f);
                    }
                }
                list.Add(tops[tops.Length - 1]);
                lr.positionCount = list.Count; lr.SetPositions(list.ToArray());
            }
        }

        public static void StreetLamp(Transform parent, Vector2 pos, float rot, bool broken = false)
        {
            var k = Standalone("StreetLamp", parent, pos, rot);
            // Ashford's main street keeps its old iron lanterns; everywhere else, county-issue arm lamps
            bool heritage = pos.x > 830f && pos.x < 1003f && pos.y > 8f && pos.y < 32f;
            if (heritage && PH.Has("lamp1"))
            {
                const float ls = 1.25f;
                R(k, "lamp1", Vector3.zero, 0f, ls, null, true, Surface.Metal);
                var rb = Prim.Part(k.root, PrimitiveType.Cube, new Vector3(0, 3.45f * ls, 0), new Vector3(0.16f, 0.22f, 0.16f), WM.LampOn, null, "bulb", false);
                var rl = new GameObject("LampLight");
                rl.transform.SetParent(k.root, false);
                rl.transform.localPosition = new Vector3(0, 3.3f * ls, 0);
                var pl = rl.AddComponent<Light>();
                pl.type = LightType.Point; pl.range = 27f; pl.intensity = 82f; pl.color = new Color(1f, 0.78f, 0.52f);
                pl.shadows = LightShadows.None;
                if (broken) rl.AddComponent<LightFlicker>().strength = 0.9f;
                NightLights.Add(pl); NightEmissives.Add(rb.GetComponent<Renderer>());
                // flower basket on the post
                if (Vary(k, Vector3.zero, 2) == 0)
                {
                    k.detail.Box(WM.Black, new Vector3(0, 2.75f, 0.24f), new Vector3(0.03f, 0.03f, 0.5f));
                    k.detail.Cylinder(WM.Mulch, new Vector3(0, 2.3f, 0.42f), 0.22f, 0.1f, 0.2f, 12, true);
                    for (int i = 0; i < 5; i++) PH.Spawn("gazania", k.root, new Vector3(Mathf.Cos(i * 1.3f) * 0.1f, 2.5f, 0.42f + Mathf.Sin(i * 1.3f) * 0.1f), i * 70f, 0.9f, PH.PartName("gazania", i), false);
                    k.Finish(false);
                }
                return;
            }
            // tapered pole on a bolted base, curved arm, cobra-head luminaire
            var pm = WM.Metal; k.surface = Surface.Metal;
            k.Collider(new Vector3(0, 3f, 0), new Vector3(0.2f, 6f, 0.2f), Quaternion.identity);
            k.mb.Cylinder(WM.Curb, new Vector3(0, -0.3f, 0), 0.42f, 0.24f, 0.22f, 14, true);
            k.mb.Box(pm, new Vector3(0, 0.135f, 0), new Vector3(0.3f, 0.03f, 0.3f)); k.mb.Cylinder(pm, new Vector3(0, 0.12f, 0), 5.7f, 0.095f, 0.055f, 12, true);
            k.detail.Box(pm, new Vector3(0, 0.7f, -0.09f), new Vector3(0.09f, 0.22f, 0.02f));
            Vector3 a0 = new Vector3(0, 5.6f, 0);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f; Vector3 a1 = new Vector3(0, 5.6f + Mathf.Sin(t * Mathf.PI * 0.5f) * 0.55f, t * 1.35f), dv = a1 - a0;
                k.mb.Cylinder(pm, a0, dv.magnitude + 0.01f, 0.035f, 0.033f, 8, false, Quaternion.FromToRotation(Vector3.up, dv)); a0 = a1;
            }
            k.mb.Sphere(pm, new Vector3(0, 6.13f, 1.62f), new Vector3(0.15f, 0.085f, 0.34f), 12, 8);
            k.mb.Sphere(WM.Glass, new Vector3(0, 6.09f, 1.68f), new Vector3(0.12f, 0.09f, 0.22f), 12, 8);
            k.Finish();
            var bulb = Prim.Part(k.root, PrimitiveType.Sphere, new Vector3(0, 6.06f, 1.68f), new Vector3(0.18f, 0.08f, 0.34f), WM.LampOn, null, "bulb", false);
            var lgo = new GameObject("LampLight");
            lgo.transform.SetParent(k.root, false);
            lgo.transform.localPosition = new Vector3(0, 5.95f, 1.68f);
            lgo.transform.localRotation = Quaternion.Euler(90, 0, 0);
            var l = lgo.AddComponent<Light>();
            l.type = LightType.Spot; l.spotAngle = 140f; l.innerSpotAngle = 60f; l.range = 30f; l.intensity = 270f; l.color = new Color(1f, 0.77f, 0.5f);
            l.shadows = LightShadows.None;
            if (broken) lgo.AddComponent<LightFlicker>().strength = 0.9f;
            NightLights.Add(l); NightEmissives.Add(bulb.GetComponent<Renderer>());
        }

        /// <summary>Footprint of a parked (static) car: used to keep parked cars from overlapping each other and the traffic lanes.</summary>
        public struct CarSpot { public Vector2 c; public float yaw, halfLen, halfW; public string name; }
        public static readonly List<CarSpot> ParkedCars = new List<CarSpot>();

        /// <summary>True when two oriented rectangles (plus a clearance) overlap (separating axis test).</summary>
        public static bool Overlaps(CarSpot a, CarSpot b, float clearance = 0.3f)
        {
            Vector2 d = b.c - a.c;
            float ra = a.yaw * Mathf.Deg2Rad, rb = b.yaw * Mathf.Deg2Rad;
            Vector2 af = new Vector2(Mathf.Sin(ra), Mathf.Cos(ra)), ar = new Vector2(af.y, -af.x);
            Vector2 bf = new Vector2(Mathf.Sin(rb), Mathf.Cos(rb)), br = new Vector2(bf.y, -bf.x);
            foreach (var ax in new[] { af, ar, bf, br })
            {
                float pa = a.halfLen * Mathf.Abs(Vector2.Dot(af, ax)) + a.halfW * Mathf.Abs(Vector2.Dot(ar, ax));
                float pb = b.halfLen * Mathf.Abs(Vector2.Dot(bf, ax)) + b.halfW * Mathf.Abs(Vector2.Dot(br, ax));
                if (Mathf.Abs(Vector2.Dot(d, ax)) > pa + pb + clearance) return false;
            }
            return true;
        }

        /// <summary>Moves a parked car along its own axis (then sideways) until it clears the cars already parked.</summary>
        static Vector3 ClearParking(Vector3 pos, float yRot, CarBody.Spec spec, string name)
        {
            var me = new CarSpot { c = new Vector2(pos.x, pos.z), yaw = yRot, halfLen = spec.len * 0.5f, halfW = spec.halfW, name = name };
            Vector2 f = new Vector2(Mathf.Sin(yRot * Mathf.Deg2Rad), Mathf.Cos(yRot * Mathf.Deg2Rad)), r = new Vector2(f.y, -f.x);
            float[] along = { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f, 6f, -6f };
            float[] side = { 0f, 1.2f, -1.2f, 2.4f, -2.4f };
            foreach (float sd in side)
                foreach (float a in along)
                {
                    var t = me; t.c = me.c + f * a + r * sd;
                    bool hit = false;
                    foreach (var o in ParkedCars) if (Overlaps(t, o)) { hit = true; break; }
                    if (hit) continue;
                    ParkedCars.Add(t);
                    if (a != 0f || sd != 0f) { var g = WorldMap.Ground(t.c, 0f); pos = new Vector3(g.x, pos.y + (g.y - WorldMap.GroundHeight(pos.x, pos.z)), g.z); }
                    return pos;
                }
            ParkedCars.Add(me);
            Debug.LogWarning("[Props] carro estacionado sem vaga livre: " + name + " em " + pos);
            return pos;
        }

        public static GameObject Car(Transform parent, Vector3 pos, float yRot, Material paint, bool police = false, bool wrecked = false, bool pickup = false, bool parked = true)
        {
            var spec = pickup ? CarBody.Pickup() : CarBody.Sedan();
            if (parked) pos = ClearParking(pos, yRot, spec, (police ? "PoliceCar" : pickup ? "Pickup" : "Car") + "@" + parent?.name);
            var k = new Kit(police ? "PoliceCar" : (pickup ? "Pickup" : "Car"), parent, pos, yRot);
            k.surface = Surface.Metal;
            if (Vegetation.I != null) Vegetation.I.NoVegetation.Add(new Rect(pos.x - 3.4f, pos.z - 3.4f, 6.8f, 6.8f));
            SeatOnWheels(k.root, pos, yRot, spec, wrecked ? 0.2f : 0f);
            RoadVehicle.Tag(k.root.gameObject, spec.len, spec.halfW);

            CarBody.Build(k.mb, spec, CleanPaint(paint), police ? WM.White : null);
            // colliders: lower body, cabin, pickup bed
            float F = spec.FrontZ, Rz = -spec.len * 0.5f;
            k.Collider(new Vector3(0, (0.12f + spec.belt) * 0.5f, (spec.lowerZ0 + F) * 0.5f), new Vector3(2f * spec.halfW, spec.belt - 0.12f, F - spec.lowerZ0), Quaternion.identity);
            float c0 = spec.cabZ[0], c1 = spec.cabZ[spec.cabZ.Length - 1];
            k.Collider(new Vector3(0, (spec.belt + spec.RoofY) * 0.5f, (spec.roofZ0 + spec.roofZ1) * 0.5f), new Vector3(2f * spec.cabHalfW - 0.1f, spec.RoofY - spec.belt, (c1 - c0) * 0.75f), Quaternion.identity);
            if (pickup)
            {
                float bz1 = spec.lowerZ0;
                k.Collider(new Vector3(0, (0.12f + spec.bedFloor) * 0.5f, (Rz + bz1) * 0.5f), new Vector3(2f * spec.halfW, spec.bedFloor - 0.12f, bz1 - Rz), Quaternion.identity);
                foreach (float sx in new[] { -1f, 1f })
                    k.Collider(new Vector3(sx * (spec.halfW - 0.065f), (spec.bedFloor + spec.bedTop) * 0.5f, (Rz + bz1) * 0.5f), new Vector3(0.13f, spec.bedTop - spec.bedFloor, bz1 - Rz), Quaternion.identity);
                k.Collider(new Vector3(0, (spec.bedFloor + spec.bedTop) * 0.5f, Rz + 0.04f), new Vector3(2f * spec.halfW, spec.bedTop - spec.bedFloor, 0.08f), Quaternion.identity);
            }

            if (police)
            {
                // black-and-white: white doors, roof light bar
                foreach (float sx in new[] { -1f, 1f })
                    k.mb.Box(WM.White, new Vector3(sx * (spec.halfW + 0.003f), spec.belt - 0.26f, 0.3f), new Vector3(0.01f, 0.3f, 1.0f));
                float ry = spec.RoofY;
                k.mb.Box(WM.Black, new Vector3(0, ry + 0.03f, -0.25f), new Vector3(1.2f, 0.06f, 0.3f));
                var red = Prim.Part(k.root, PrimitiveType.Cube, new Vector3(0.35f, ry + 0.11f, -0.25f), new Vector3(0.45f, 0.12f, 0.22f), WM.LightBarRed, null, "barR", false);
                var blue = Prim.Part(k.root, PrimitiveType.Cube, new Vector3(-0.35f, ry + 0.11f, -0.25f), new Vector3(0.45f, 0.12f, 0.22f), WM.LightBarBlue, null, "barB", false);
                var lr = new GameObject("BarLightR").AddComponent<Light>(); lr.transform.SetParent(k.root, false); lr.transform.localPosition = new Vector3(0.5f, ry + 0.4f, -0.25f);
                lr.type = LightType.Point; lr.color = new Color(1f, 0.1f, 0.1f); lr.range = 14f; lr.shadows = LightShadows.None;
                var lb = new GameObject("BarLightB").AddComponent<Light>(); lb.transform.SetParent(k.root, false); lb.transform.localPosition = new Vector3(-0.5f, ry + 0.4f, -0.25f);
                lb.type = LightType.Point; lb.color = new Color(0.15f, 0.3f, 1f); lb.range = 14f; lb.shadows = LightShadows.None;
                var flasher = k.root.gameObject.AddComponent<PoliceFlasher>();
                flasher.red = lr; flasher.blue = lb; flasher.redR = red.GetComponent<Renderer>(); flasher.blueR = blue.GetComponent<Renderer>();
            }
            k.Finish();
            return k.root.gameObject;
        }

        static readonly Dictionary<Material, Material> cleanPaint = new Dictionary<Material, Material>();
        /// <summary>The WM car paints carry a concrete grain texture that streaks on the lofted body: plain glossy copy.</summary>
        static Material CleanPaint(Material m)
        {
            if (m == null) return null;
            if (!cleanPaint.TryGetValue(m, out var c))
            {
                c = new Material(m) { name = m.name + "_clean" };
                if (c.HasProperty("_BaseMap")) c.SetTexture("_BaseMap", null);
                if (c.HasProperty("_MainTex")) c.SetTexture("_MainTex", null);
                cleanPaint[m] = c;
            }
            return c;
        }

        /// <summary>
        /// Rests a parked car on its four tyres: samples the surface (road ribbon, sidewalk or terrain) under each
        /// wheel and sets height, pitch and roll from them, so cars neither sink into the raised asphalt nor float on
        /// slopes. The caller's offset from the terrain (pos.y - terrain) is kept (e.g. a wreck half sunk in mud);
        /// sinkFR lowers the front-right corner (a flat tyre).
        /// </summary>
        static readonly RaycastHit[] wheelHits = new RaycastHit[24];
        /// <summary>
        /// What a tyre stands on at a point: the terrain, the road, a kerb or a lot. Never the hood of another car, a person, a
        /// crate or a porch: a car that stopped where another one stood used to rest its wheels on it and float.
        /// </summary>
        public static float WheelGround(float x, float z, Transform self, float refY = float.NaN)
        {
            float g = WorldMap.GroundHeight(x, z);
            if (float.IsNaN(refY)) { float r = WorldMap.RoadSurface(x, z); refY = !float.IsNaN(r) && (Mathf.Abs(r - g) < 2f || WorldMap.NearestRoad(new Vector2(x, z), out var rd) < rd.width * 0.5f + 0.5f) ? Mathf.Max(g, r) : g; }
            float top = Mathf.Max(g, refY) + 0.35f, best = float.NegativeInfinity;
            int n = Physics.RaycastNonAlloc(new Vector3(x, top + 1.5f, z), Vector3.down, wheelHits, 6f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << 1)), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++)
            {
                var h = wheelHits[i]; var c = h.collider;
                if (h.point.y > top || h.point.y <= best || h.normal.y < 0.55f || (self != null && c.transform.IsChildOf(self))) continue;
                if (!(c is TerrainCollider))
                {
                    var b = c.bounds.size; if (b.x < 1.6f || b.z < 1.6f || c.attachedRigidbody != null) continue;
                    if (c.GetComponentInParent<RoadVehicle>() != null || c.GetComponentInParent<IDamageable>() != null) continue;
                }
                best = h.point.y;
            }
            return best == float.NegativeInfinity ? Mathf.Max(g, Mathf.Min(refY, g + 0.4f)) : best;
        }

        /// <summary>
        /// Where a car standing at <paramref name="at"/> rests: the real surface under each of its four wheels (terrain,
        /// road ribbon or sidewalk colliders, by raycast; the car's own colliders ignored) gives its height, pitch and roll.
        /// Used for cars moved after they were built (road events, living traffic stopping on a shoulder), which used to
        /// take only the height under their centre and stood with one side over the grass of a sloping shoulder.
        /// </summary>
        public static void CarPose(Vector3 at, float yaw, float halfLen, float halfTrack, Transform self, out float y, out Quaternion rot)
        {
            float g0 = WorldMap.GroundHeight(at.x, at.z);
            float r0 = WorldMap.RoadSurface(at.x, at.z);
            float refY = !float.IsNaN(r0) && Mathf.Abs(r0 - g0) < 2f ? Mathf.Max(g0, r0) : g0;
            var q = Quaternion.Euler(0f, yaw, 0f);
            float H(float x, float z) { var p = at + q * new Vector3(x, 0f, z); return WheelGround(p.x, p.z, self, refY); }
            float fl = H(-halfTrack, halfLen), fr = H(halfTrack, halfLen), rl = H(-halfTrack, -halfLen), rr = H(halfTrack, -halfLen);
            float pitch = Mathf.Clamp(-Mathf.Atan2((fl + fr - rl - rr) * 0.5f, 2f * halfLen) * Mathf.Rad2Deg, -14f, 14f);
            float roll = Mathf.Clamp(Mathf.Atan2((fr + rr - fl - rl) * 0.5f, 2f * halfTrack) * Mathf.Rad2Deg, -14f, 14f);
            y = (fl + fr + rl + rr) * 0.25f;
            rot = q * Quaternion.Euler(pitch, 0f, roll);
        }

        /// <summary>Axle half-distance and half-track of a procedural car by its object name (Car, Pickup, PoliceCar).</summary>
        public static void CarSize(string name, out float halfLen, out float halfTrack)
        {
            bool pickup = name == "Pickup";
            halfLen = pickup ? 1.61f : 1.48f; halfTrack = pickup ? 0.8f : 0.78f;
        }

        static void SeatOnWheels(Transform root, Vector3 pos, float yRot, CarBody.Spec s, float sinkFR)
        {
            Physics.SyncTransforms();
            float off = pos.y - WorldMap.GroundHeight(pos.x, pos.z);
            var q = Quaternion.Euler(0, yRot, 0);
            float H(float x, float z)
            {
                var p = pos + q * new Vector3(x, 0f, z);
                float g = WorldMap.GroundHeight(p.x, p.z);
                return Ext.StandHeight(new Vector3(p.x, g, p.z), g);
            }
            float fl = H(-s.track, s.axleF), fr = H(s.track, s.axleF) - sinkFR, rl = H(-s.track, s.axleR), rr = H(s.track, s.axleR);
            float pitch = Mathf.Clamp(-Mathf.Atan2((fl + fr - rl - rr) * 0.5f, s.axleF - s.axleR) * Mathf.Rad2Deg, -12f, 12f);
            float roll = Mathf.Clamp(Mathf.Atan2((fr + rr - fl - rl) * 0.5f, 2f * s.track) * Mathf.Rad2Deg, -12f, 12f);
            root.position = new Vector3(pos.x, (fl + fr + rl + rr) * 0.25f + off, pos.z);
            root.rotation = q * Quaternion.Euler(pitch, 0f, roll);
        }

        public static void GasPump(Kit k, Vector3 p, float rot)
        {
            B(k, WM.ConcreteDark, p, rot, new Vector3(0, 0.1f, 0), new Vector3(1.4f, 0.2f, 0.8f));
            B(k, WM.CarRed, p, rot, new Vector3(0, 0.95f, 0), new Vector3(0.7f, 1.5f, 0.5f));
            B(k, WM.White, p, rot, new Vector3(0, 1.45f, -0.26f), new Vector3(0.5f, 0.35f, 0.02f), false);
            B(k, WM.Black, p, rot, new Vector3(0.38f, 1.0f, 0), new Vector3(0.08f, 0.3f, 0.15f), false);
            B(k, WM.Black, p, rot, new Vector3(0.36f, 0.6f, -0.1f), new Vector3(0.04f, 0.8f, 0.04f), false, 0, 15f);
        }

        public static void Tombstone(Kit k, Vector3 p, float rot, int variant)
        {
            if (variant % 3 == 0)
            {
                B(k, WM.Stone, p, rot, new Vector3(0, 0.45f, 0), new Vector3(0.6f, 0.9f, 0.15f), true, variant % 2 == 0 ? 6f : -4f, variant * 3 % 7 - 3);
                k.mb.Cylinder(WM.Stone, p + Vector3.up * 0.9f, 0.15f, 0.3f, 0.3f, 10, true, Quaternion.Euler(90, rot, 0));
            }
            else if (variant % 3 == 1)
            {
                B(k, WM.Stone, p, rot, new Vector3(0, 0.6f, 0), new Vector3(0.12f, 1.2f, 0.12f));
                B(k, WM.Stone, p, rot, new Vector3(0, 0.85f, 0), new Vector3(0.6f, 0.12f, 0.12f), false);
            }
            else B(k, WM.Stone, p, rot, new Vector3(0, 0.35f, 0), new Vector3(0.7f, 0.7f, 0.2f), true, -8f);
            B(k, WM.Ground, p, rot, new Vector3(0, 0.02f, -0.9f), new Vector3(0.8f, 0.1f, 1.7f), false);
        }

        public static void Totem(Kit k, Vector3 p, float rot, float scale = 1f)
        {
            var q = Quaternion.Euler(0, rot, 0);
            k.mb.Cylinder(WM.Log, p, 2.4f * scale, 0.06f * scale, 0.04f * scale, 6, true, Quaternion.Euler(0, rot, 3));
            k.mb.Cylinder(WM.Log, p + q * new Vector3(-0.6f, 1.7f, 0) * scale, 1.2f * scale, 0.035f * scale, 0.03f * scale, 6, true, Quaternion.Euler(0, rot, -90));
            k.mb.Cylinder(WM.Log, p + q * new Vector3(-0.4f, 1.2f, 0) * scale, 0.8f * scale, 0.03f * scale, 0.02f * scale, 6, true, Quaternion.Euler(0, rot, -60));
            k.mb.Sphere(WM.Bone, p + Vector3.up * 2.45f * scale, new Vector3(0.14f, 0.16f, 0.2f) * scale, 10, 7, 0.08f, 3);
            k.mb.Cylinder(WM.Bone, p + Vector3.up * 2.5f * scale + q * Vector3.right * 0.1f * scale, 0.5f * scale, 0.02f * scale, 0.005f * scale, 5, false, Quaternion.Euler(0, rot, -40));
            k.mb.Cylinder(WM.Bone, p + Vector3.up * 2.5f * scale - q * Vector3.right * 0.1f * scale, 0.5f * scale, 0.02f * scale, 0.005f * scale, 5, false, Quaternion.Euler(0, rot, 40));
            k.mb.Box(WM.Rope, p + Vector3.up * 1.7f * scale, new Vector3(0.15f, 0.08f, 0.15f) * scale);
            k.Collider(p + Vector3.up * 1.2f * scale, new Vector3(0.2f, 2.4f, 0.2f) * scale, q, Surface.Wood);
        }

        public static void Bench(Kit k, Vector3 p, float rot)
        {
            if (R(k, "bench", p, rot + 180f, 1.25f)) return;
            B(k, WM.Plank, p, rot, new Vector3(0, 0.45f, 0), new Vector3(1.8f, 0.06f, 0.45f));
            B(k, WM.Plank, p, rot, new Vector3(0, 0.8f, 0.2f), new Vector3(1.8f, 0.3f, 0.05f), false, -10f);
            B(k, WM.Metal, p, rot, new Vector3(-0.8f, 0.22f, 0), new Vector3(0.06f, 0.45f, 0.4f), false);
            B(k, WM.Metal, p, rot, new Vector3(0.8f, 0.22f, 0), new Vector3(0.06f, 0.45f, 0.4f), false);
        }

        public static void Mailbox(Kit k, Vector3 p, float rot)
        {
            B(k, WM.Plank, p, rot, new Vector3(0, 0.55f, 0), new Vector3(0.08f, 1.1f, 0.08f));
            B(k, WM.Metal, p, rot, new Vector3(0, 1.15f, 0), new Vector3(0.22f, 0.22f, 0.5f), false);
            B(k, WM.CarRed, p, rot, new Vector3(0.13f, 1.25f, 0.1f), new Vector3(0.02f, 0.2f, 0.05f), false);
        }

        public static void TrashCan(Kit k, Vector3 p, bool tipped = false)
        {
            if (!tipped && R(k, "trashcan", p, p.x * 41f % 360f, 1f, null, true, Surface.Metal)) return;
            if (tipped) k.mb.Cylinder(WM.Metal, p + Vector3.up * 0.3f, 0.9f, 0.28f, 0.3f, 10, true, Quaternion.Euler(0, 0, 90));
            else k.Cyl(WM.Metal, p, 0.9f, 0.3f, true, 10, 0.28f);
        }

        public static void Well(Kit k, Vector3 p)
        {
            k.mb.Cylinder(WM.Stone, p, 0.8f, 0.9f, 0.9f, 14, false);
            k.mb.Cylinder(WM.Stone, p, 0.8f, 0.7f, 0.7f, 14, false);
            k.mb.Cylinder(WM.Black, p + Vector3.up * 0.4f, 0.01f, 0.7f, 0.7f, 14, true);
            k.Collider(p + Vector3.up * 0.4f, new Vector3(1.8f, 0.8f, 1.8f), Quaternion.identity, Surface.Concrete);
            k.Box(WM.Log, p + new Vector3(0.8f, 1.2f, 0), new Vector3(0.1f, 1.6f, 0.1f));
            k.Box(WM.Log, p + new Vector3(-0.8f, 1.2f, 0), new Vector3(0.1f, 1.6f, 0.1f));
            k.Box(WM.ShinglesRed, p + new Vector3(0, 2.1f, 0.4f), new Vector3(2f, 0.06f, 1f), false, 0, -30f);
            k.Box(WM.ShinglesRed, p + new Vector3(0, 2.1f, -0.4f), new Vector3(2f, 0.06f, 1f), false, 0, 30f);
        }

        public static void Tractor(Transform parent, Vector2 pos, float rot)
        {
            var k = Standalone("Tractor", parent, pos, rot);
            k.surface = Surface.Metal;
            var green = Mats.Named("tractor") ?? Mats.Register("tractor", Mats.Lit(new Color(0.18f, 0.35f, 0.15f), null, 1f, 0.4f, 0.2f));
            k.Box(green, new Vector3(0, 1.1f, 0.6f), new Vector3(1f, 0.9f, 2f));
            k.Box(green, new Vector3(0, 1.4f, -0.8f), new Vector3(1.1f, 0.5f, 0.9f));
            k.Box(WM.Black, new Vector3(0, 1.95f, -0.85f), new Vector3(0.5f, 0.1f, 0.5f), false);
            k.mb.Cylinder(WM.Black, new Vector3(0.2f, 1.5f, 1.3f), 1f, 0.06f, 0.06f, 8, true);
            foreach (float s in new[] { -1f, 1f })
            {
                k.mb.Cylinder(WM.Tire, new Vector3(0.75f * s, 0.85f, -0.9f), 0.45f, 0.85f, 0.85f, 14, true, Quaternion.Euler(0, 0, -90f * s));
                k.mb.Cylinder(WM.Tire, new Vector3(0.55f * s, 0.45f, 1.2f), 0.3f, 0.45f, 0.45f, 12, true, Quaternion.Euler(0, 0, -90f * s));
            }
            k.Collider(new Vector3(0, 0.9f, 0), new Vector3(2.2f, 1.8f, 3.6f), Quaternion.identity, Surface.Metal);
            k.Finish();
        }

        public static void Silo(Transform parent, Vector2 pos)
        {
            var k = Standalone("Silo", parent, pos, 0f, -0.3f);
            k.surface = Surface.Metal;
            k.Cyl(WM.MetalRoof, Vector3.zero, 13f, 2.6f, true, 20);
            k.mb.Cylinder(WM.RustMetal, Vector3.up * 13f, 2.2f, 2.7f, 0.2f, 20, true);
            for (int i = 0; i < 18; i++) k.mb.Box(WM.Metal, new Vector3(0, 0.5f + i * 0.7f, -2.65f), new Vector3(0.5f, 0.04f, 0.05f));
            k.Finish();
        }

        public static void WaterTower(Transform parent, Vector2 pos)
        {
            var k = Standalone("WaterTower", parent, pos, 0f);
            k.surface = Surface.Metal;
            for (int i = 0; i < 4; i++)
            {
                float a = i * 90f + 45f;
                Vector3 d = Quaternion.Euler(0, a, 0) * Vector3.forward * 2.6f;
                k.mb.Cylinder(WM.Metal, d, 12f, 0.15f, 0.12f, 8, false, Quaternion.Euler(-6f * (d.z > 0 ? -1 : 1) * 0, 0, 0));
                k.Collider(d + Vector3.up * 6f, new Vector3(0.3f, 12f, 0.3f), Quaternion.identity, Surface.Metal);
            }
            k.mb.Box(WM.Metal, new Vector3(0, 5f, 0), new Vector3(5.4f, 0.1f, 0.1f), Quaternion.Euler(0, 45, 30));
            k.mb.Box(WM.Metal, new Vector3(0, 5f, 0), new Vector3(5.4f, 0.1f, 0.1f), Quaternion.Euler(0, -45, -30));
            k.Cyl(WM.RustMetal, new Vector3(0, 12f, 0), 5f, 3.4f, false, 20);
            k.mb.Cylinder(WM.MetalRoof, new Vector3(0, 17f, 0), 1.6f, 3.6f, 0.2f, 20, true);
            k.Box(WM.Plank, new Vector3(0, 12f, 0), new Vector3(8f, 0.12f, 8f), true);
            for (int i = 0; i < 16; i++) k.mb.Box(WM.Metal, new Vector3(0.6f, 0.4f + i * 0.75f, -3.1f), new Vector3(0.5f, 0.04f, 0.05f));
            k.Finish();
            var sign = SignText(k.root, k.root.position + new Vector3(0, 14.5f, -3.45f), Quaternion.identity, "BLACKWOOD", 6f, 1.4f, 90, new Color(0.9f, 0.88f, 0.8f), null);
        }

        public static void Outhouse(Transform parent, Vector2 pos, float rot)
        {
            var k = Standalone("Outhouse", parent, pos, rot);
            k.surface = Surface.Wood;
            k.Box(WM.Plank, new Vector3(0, 1.1f, 0.6f), new Vector3(1.2f, 2.2f, 0.08f));
            k.Box(WM.Plank, new Vector3(-0.6f, 1.1f, 0), new Vector3(0.08f, 2.2f, 1.2f));
            k.Box(WM.Plank, new Vector3(0.6f, 1.1f, 0), new Vector3(0.08f, 2.2f, 1.2f));
            k.Box(WM.Door, new Vector3(0, 1.05f, -0.6f), new Vector3(1.1f, 2.1f, 0.06f));
            k.Box(WM.MetalRoof, new Vector3(0, 2.3f, 0), new Vector3(1.5f, 0.06f, 1.5f), false, 0, 8f);
            k.Finish();
        }

        // ------------------------------------------------------------------ signs

        public static GameObject SignText(Transform parent, Vector3 worldPos, Quaternion rot, string text, float w, float h, int fontSize, Color color, Material board, bool glow = false)
        {
            var root = new GameObject("Sign");
            root.transform.SetParent(parent, true);
            root.transform.position = worldPos;
            root.transform.rotation = rot;
            if (board != null)
            {
                var b = Prim.Part(root.transform, PrimitiveType.Cube, new Vector3(0, 0, 0.04f), new Vector3(w, h, 0.06f), board, null, "board");
            }
            var cgo = new GameObject("Canvas");
            cgo.transform.SetParent(root.transform, false);
            var canvas = cgo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            var rt = cgo.GetComponent<RectTransform>();
            rt.sizeDelta = new Vector2(w * 100f, h * 100f);
            cgo.transform.localScale = Vector3.one * 0.01f;
            cgo.transform.localPosition = new Vector3(0, 0, -0.005f);
            cgo.transform.localRotation = Quaternion.Euler(0, 180f, 0) * Quaternion.Euler(0, 180f, 0);
            var tgo = new GameObject("Text");
            tgo.transform.SetParent(cgo.transform, false);
            var t = tgo.AddComponent<Text>();
            t.font = Font; t.text = text; t.fontSize = fontSize; t.color = color; t.alignment = TextAnchor.MiddleCenter;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow;
            t.fontStyle = FontStyle.Bold;
            var trt = t.rectTransform; trt.anchorMin = Vector2.zero; trt.anchorMax = Vector2.one; trt.offsetMin = trt.offsetMax = Vector2.zero;
            if (glow)
            {
                var sh = tgo.AddComponent<Outline>(); sh.effectColor = new Color(color.r, color.g, color.b, 0.35f); sh.effectDistance = new Vector2(3, 3);
            }
            return root;
        }

        public static void RoadSign(Transform parent, Vector2 pos, float rot, string text)
        {
            var k = Standalone("RoadSign", parent, pos, rot);
            k.Box(WM.Plank, new Vector3(-1.1f, 1.2f, 0), new Vector3(0.14f, 2.4f, 0.14f));
            k.Box(WM.Plank, new Vector3(1.1f, 1.2f, 0), new Vector3(0.14f, 2.4f, 0.14f));
            k.Finish();
            var board = Mats.Named("sign_board") ?? Mats.Register("sign_board", Mats.Lit(new Color(0.25f, 0.32f, 0.22f), ProceduralTextures.Siding(new Color(0.3f, 0.4f, 0.28f), new Color(0.35f, 0.28f, 0.2f), 4, 0.3f, 9, out _), 0.5f, 0.1f));
            var sign = SignText(k.root, k.World(new Vector3(0, 2.05f, -0.1f)), k.root.rotation, text, 3f, 1.1f, 34, new Color(0.93f, 0.9f, 0.8f), board);
            // long signs ran over the plank, above and below it, and read backwards from behind: the letters shrink to fit
            var words = sign.GetComponentInChildren<Text>(); if (words != null) { words.verticalOverflow = VerticalWrapMode.Truncate; words.resizeTextForBestFit = true; words.resizeTextMinSize = 12; words.resizeTextMaxSize = 34; words.rectTransform.offsetMin = new Vector2(10f, 5f); words.rectTransform.offsetMax = new Vector2(-10f, -5f); }
        }

        // ------------------------------------------------------------------ pickups

        static GameObject PickupBase(string name, Vector3 pos, float yRot, Transform parent)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(0, yRot, 0);
            return go;
        }

        public static PickupItem Ammo(Transform parent, Vector3 pos, int amount, bool glint = true)
        {
            var go = PickupBase("Ammo", pos, Random.Range(0, 360f), parent);
            var box = Mats.Named("ammo_box") ?? Mats.Register("ammo_box", Mats.Lit(new Color(0.35f, 0.38f, 0.2f), null, 1f, 0.3f));
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.07f, 0), new Vector3(0.24f, 0.14f, 0.14f), box);
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.145f, 0), new Vector3(0.18f, 0.01f, 0.1f), WM.Paper);
            var p = go.AddComponent<PickupItem>();
            p.kind = ItemKind.Ammo; p.amount = amount; p.displayName = "munição (" + amount + ")"; p.itemId = "ammo";
            p.EnsureTrigger(new Vector3(0.5f, 0.4f, 0.5f), new Vector3(0, 0.15f, 0));
            if (glint) Glint.Attach(go.transform, new Vector3(0, 0.3f, 0));
            return p;
        }

        /// <summary>Box of 12-gauge shells or .30-06 cartridges.</summary>
        public static PickupItem AmmoBox(Transform parent, Vector3 pos, ItemKind kind, int amount, bool glint = true)
        {
            var go = PickupBase(kind == ItemKind.Shells ? "Shells" : "RifleAmmo", pos, Random.Range(0, 360f), parent);
            bool shells = kind == ItemKind.Shells;
            var box = shells ? (Mats.Named("shell_box") ?? Mats.Register("shell_box", Mats.Lit(new Color(0.62f, 0.12f, 0.08f), null, 1f, 0.3f)))
                             : (Mats.Named("rifle_box") ?? Mats.Register("rifle_box", Mats.Lit(new Color(0.75f, 0.6f, 0.25f), null, 1f, 0.3f)));
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.05f, 0), shells ? new Vector3(0.16f, 0.1f, 0.11f) : new Vector3(0.14f, 0.05f, 0.09f), box);
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, shells ? 0.101f : 0.076f, 0), shells ? new Vector3(0.12f, 0.004f, 0.07f) : new Vector3(0.1f, 0.004f, 0.06f), WM.Paper);
            var p = go.AddComponent<PickupItem>();
            p.kind = kind; p.amount = amount; p.itemId = shells ? "shells" : "rifle_ammo";
            p.displayName = (shells ? "cartuchos calibre 12 (" : "balas .30-06 (") + amount + ")";
            p.EnsureTrigger(new Vector3(0.45f, 0.35f, 0.45f), new Vector3(0, 0.12f, 0));
            if (glint) Glint.Attach(go.transform, new Vector3(0, 0.28f, 0));
            return p;
        }

        /// <summary>A firearm lying/leaning in the world; picking it up adds it to the weapon slots with some ammo.</summary>
        public static PickupItem WeaponPickup(Transform parent, Vector3 pos, Quaternion rot, string weaponId, int ammo)
        {
            var go = new GameObject("Weapon_" + weaponId);
            go.transform.SetParent(parent, true);
            go.transform.position = pos; go.transform.rotation = rot;
            if (weaponId == "shotgun") LongGun.ShotgunModel(go.transform, out _);
            else if (weaponId == "rifle")
            {
                var mrot = Quaternion.Euler(0, 90f, 0);
                var m = PH.GetMesh("rifle", "body", out var mats);
                if (m != null)
                {
                    var h = go.transform.NewChild("Model"); h.localRotation = mrot;
                    var b = PH.PartBounds("rifle", "body"); h.localPosition = -(mrot * b.center);
                    var mgo = new GameObject("Body"); mgo.transform.SetParent(h, false);
                    mgo.AddComponent<MeshFilter>().sharedMesh = m; mgo.AddComponent<MeshRenderer>().sharedMaterials = mats;
                    var bm = PH.GetMesh("rifle", "bolt", out var bmats);
                    if (bm != null) { var bgo = new GameObject("Bolt"); bgo.transform.SetParent(h, false); bgo.AddComponent<MeshFilter>().sharedMesh = bm; bgo.AddComponent<MeshRenderer>().sharedMaterials = bmats; }
                }
                else Prim.Part(go.transform, PrimitiveType.Cube, Vector3.zero, new Vector3(0.05f, 0.1f, 1.1f), WM.Wood);
            }
            var p = go.AddComponent<PickupItem>();
            int slot = WeaponCatalog.IndexOf(weaponId);
            p.kind = ItemKind.Weapon; p.itemId = weaponId; p.amount = ammo;
            p.displayName = slot >= 0 ? WeaponCatalog.Names[slot].ToLowerInvariant() : weaponId;
            p.EnsureTrigger(new Vector3(0.5f, 0.4f, 1.3f), Vector3.zero);
            Glint.Attach(go.transform, new Vector3(0, 0.15f, 0));
            return p;
        }

        public static PickupItem Medkit(Transform parent, Vector3 pos, bool glint = true)
        {
            var go = PickupBase("Medkit", pos, Random.Range(0, 360f), parent);
            var red = Mats.Named("medkit") ?? Mats.Register("medkit", Mats.Lit(new Color(0.75f, 0.1f, 0.08f), null, 1f, 0.4f));
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.08f, 0), new Vector3(0.32f, 0.16f, 0.22f), WM.White);
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.161f, 0), new Vector3(0.18f, 0.005f, 0.05f), red);
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.161f, 0), new Vector3(0.05f, 0.005f, 0.16f), red);
            var p = go.AddComponent<PickupItem>();
            p.kind = ItemKind.Medkit; p.amount = 1; p.displayName = "kit médico"; p.itemId = "medkit";
            p.EnsureTrigger(new Vector3(0.5f, 0.4f, 0.5f), new Vector3(0, 0.15f, 0));
            if (glint) Glint.Attach(go.transform, new Vector3(0, 0.35f, 0));
            return p;
        }

        public static PickupItem KeyItem(Transform parent, Vector3 pos, string id, string name, string desc, string flag, bool tin = false)
        {
            var go = PickupBase("Key_" + id, pos, Random.Range(0, 360f), parent);
            if (tin)
            {
                var tinMat = Mats.Named("tin") ?? Mats.Register("tin", Mats.Lit(new Color(0.2f, 0.3f, 0.5f), null, 1f, 0.6f, 0.5f));
                Prim.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0, 0.06f, 0), new Vector3(0.22f, 0.06f, 0.22f), tinMat);
            }
            Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, tin ? 0.13f : 0.01f, 0), new Vector3(0.09f, 0.01f, 0.025f), WM.Brass, Quaternion.Euler(0, 30, 0));
            Prim.Part(go.transform, PrimitiveType.Cylinder, new Vector3(-0.05f, tin ? 0.13f : 0.01f, -0.03f), new Vector3(0.05f, 0.005f, 0.05f), WM.Brass);
            var p = go.AddComponent<PickupItem>();
            p.kind = ItemKind.Key; p.itemId = id; p.displayName = name; p.description = desc; p.flagOnPickup = flag;
            p.EnsureTrigger(new Vector3(0.45f, 0.35f, 0.45f), new Vector3(0, 0.12f, 0));
            Glint.Attach(go.transform, new Vector3(0, 0.3f, 0));
            return p;
        }

        public static PickupItem QuestItem(Transform parent, Vector3 pos, string id, string name, string desc, string flag, Material m, Vector3 size)
        {
            var go = PickupBase("Item_" + id, pos, Random.Range(0, 360f), parent);
            Prim.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0, size.y * 0.5f, 0), new Vector3(size.x, size.y * 0.5f, size.z), m);
            Prim.Part(go.transform, PrimitiveType.Cylinder, new Vector3(0, size.y + 0.03f, 0), new Vector3(0.04f, 0.04f, 0.04f), WM.Black);
            var p = go.AddComponent<PickupItem>();
            p.kind = ItemKind.Quest; p.itemId = id; p.displayName = name; p.description = desc; p.flagOnPickup = flag;
            p.EnsureTrigger(new Vector3(0.5f, size.y + 0.2f, 0.5f), new Vector3(0, size.y * 0.5f, 0));
            Glint.Attach(go.transform, new Vector3(0, size.y + 0.25f, 0));
            return p;
        }

        public static DocumentItem Document(Transform parent, Vector3 pos, float yRot, string docId, bool book = false)
        {
            var go = PickupBase("Doc_" + docId, pos, yRot, parent);
            if (book)
            {
                Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.02f, 0), new Vector3(0.18f, 0.04f, 0.25f), WM.Book);
                Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0.005f, 0.02f, 0), new Vector3(0.17f, 0.035f, 0.24f), WM.Paper);
            }
            else
            {
                Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0, 0.003f, 0), new Vector3(0.21f, 0.004f, 0.29f), WM.Paper, Quaternion.Euler(0, Random.Range(-15f, 15f), 0));
                Prim.Part(go.transform, PrimitiveType.Cube, new Vector3(0.02f, 0.007f, 0.01f), new Vector3(0.21f, 0.004f, 0.29f), WM.Paper, Quaternion.Euler(0, Random.Range(-25f, 25f), 0));
            }
            var d = go.AddComponent<DocumentItem>();
            d.docId = docId;
            d.EnsureTrigger(new Vector3(0.45f, 0.3f, 0.45f), new Vector3(0, 0.1f, 0));
            Glint.Attach(go.transform, new Vector3(0, 0.22f, 0));
            return d;
        }

        public static void DropAmmo(Vector3 pos, int amount)
        {
            Vector3 p = pos;
            if (Physics.Raycast(pos + Vector3.up * 1.5f, Vector3.down, out var hit, 5f, Layers.ShootMask & ~(1 << EnemyBase.EnemyLayer), QueryTriggerInteraction.Ignore)) p = hit.point;
            Ammo(null, p, amount);
        }
    }

    public class PoliceFlasher : MonoBehaviour
    {
        public Light red, blue; public Renderer redR, blueR;
        void Update()
        {
            float t = Time.time * 3f;
            bool phase = Mathf.Repeat(t, 1f) < 0.5f;
            float flick = Mathf.Repeat(t * 4f, 1f) < 0.5f ? 1f : 0.2f;
            if (red != null) red.intensity = phase ? 20f * flick : 0f;
            if (blue != null) blue.intensity = phase ? 0f : 24f * flick;
            if (redR != null) redR.enabled = phase;
            if (blueR != null) blueR.enabled = !phase;
        }
    }
}
