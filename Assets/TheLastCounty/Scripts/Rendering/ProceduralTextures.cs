using System;
using System.Threading.Tasks;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Generates every texture of the game at load time (tileable albedo + normal maps,
    /// alpha cards for vegetation, particle sprites and decals). No external assets needed.
    /// </summary>
    public static class ProceduralTextures
    {
        public struct Sample { public Color c; public float h; public Sample(Color c, float h) { this.c = c; this.h = h; } }

        public static Texture2D Make(int size, Func<float, float, Color> f, bool mips = true, TextureWrapMode wrap = TextureWrapMode.Repeat, string name = "tex")
        {
            var px = new Color32[size * size];
            Parallel.For(0, size, y =>
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    px[y * size + x] = f(u, v);
                }
            });
            var t = new Texture2D(size, size, TextureFormat.RGBA32, mips);
            t.name = name;
            t.SetPixels32(px);
            t.wrapMode = wrap;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.Apply(mips, true);
            return t;
        }

        public static Texture2D MakeWithNormal(int size, Func<float, float, Sample> f, float strength, out Texture2D normal, string name = "tex")
        {
            var px = new Color32[size * size];
            var hs = new float[size * size];
            Parallel.For(0, size, y =>
            {
                float v = (y + 0.5f) / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    var s = f(u, v);
                    px[y * size + x] = s.c;
                    hs[y * size + x] = s.h;
                }
            });
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true);
            t.name = name;
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.Apply(true, true);
            normal = HeightToNormal(hs, size, strength, name + "_n");
            return t;
        }

        public static Texture2D HeightToNormal(float[] h, int size, float strength, string name)
        {
            var px = new Color32[size * size];
            Parallel.For(0, size, y =>
            {
                for (int x = 0; x < size; x++)
                {
                    float l = h[y * size + (x - 1 + size) % size];
                    float r = h[y * size + (x + 1) % size];
                    float d = h[((y - 1 + size) % size) * size + x];
                    float u = h[((y + 1) % size) * size + x];
                    var n = new Vector3((l - r) * strength, (d - u) * strength, 1f).normalized;
                    px[y * size + x] = new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f);
                }
            });
            var t = new Texture2D(size, size, TextureFormat.RGBA32, true, true);
            t.name = name;
            t.SetPixels32(px);
            t.wrapMode = TextureWrapMode.Repeat;
            t.filterMode = FilterMode.Trilinear;
            t.anisoLevel = 4;
            t.Apply(true, true);
            return t;
        }

        static float F(float u, float v, int p, int oct, int seed) => Noise.TileFbm(u, v, p, oct, seed);
        static float SS(float a, float b, float x) => Ext.SmoothStep01(a, b, x);
        static Color Mul(Color c, float k) => new Color(c.r * k, c.g * k, c.b * k, c.a);

        // ------------------------------------------------------------------ building surfaces

        /// <summary>Horizontal wooden siding with peeling paint.</summary>
        public static Texture2D Siding(Color paint, Color wood, int boards, float peel, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float bv = v * boards;
                int board = Mathf.FloorToInt(bv);
                float fv = bv - board;
                float grain = F(u * 0.25f, v * 4f + board * 0.37f, 8, 3, seed + board);
                float gap = SS(0f, 0.06f, fv) * SS(1f, 0.85f, fv);
                float bevel = Mathf.Lerp(0.6f, 1f, SS(0f, 0.25f, fv));
                float peelN = F(u, v, 6, 4, seed + 77);
                // small, soft-edged peeled spots (large hard-edged blobs read as a repeating stamp once tiled)
                float th = 1f - peel * 0.45f;
                float bareT = SS(th, th + 0.05f, peelN);
                Color baseC = Color.Lerp(Mul(paint, 0.85f + grain * 0.2f), Mul(wood, 0.8f + grain * 0.4f), bareT);
                float dirt = F(u, v, 3, 3, seed + 5) * Mathf.Lerp(0.5f, 1f, 1f - v);
                baseC = Color.Lerp(baseC, new Color(0.2f, 0.18f, 0.14f), dirt * 0.22f);
                baseC = Mul(baseC, bevel * Mathf.Lerp(0.35f, 1f, gap));
                baseC.a = 1f;
                float h = gap * 0.7f + bevel * 0.3f + (-0.08f * bareT) + grain * 0.05f;
                return new Sample(baseC, h);
            }, 3f, out normal, "siding");
        }

        public static Texture2D FloorBoards(Color wood, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                int planks = 6;
                float bu = u * planks; int p = Mathf.FloorToInt(bu); float fu = bu - p;
                float offset = Noise.Hash(p, 3, planks, seed) ;
                float pv = (v + offset) % 1f;
                float end = Mathf.Min(SS(0f, 0.01f, pv), SS(1f, 0.99f, pv));
                float gap = SS(0f, 0.05f, fu) * SS(1f, 0.95f, fu) * end;
                float grain = F(u * 6f, v * 0.5f, 4, 4, seed + p);
                float tone = 0.75f + Noise.Hash(p, 9, planks, seed) * 0.4f;
                Color c = Mul(wood, tone * (0.8f + grain * 0.35f) * Mathf.Lerp(0.3f, 1f, gap));
                float wear = F(u, v, 4, 3, seed + 9);
                c = Color.Lerp(c, Mul(c, 1.25f), Mathf.Clamp01(wear - 0.55f) * 2f);
                c.a = 1f;
                return new Sample(c, gap * 0.8f + grain * 0.1f);
            }, 2.5f, out normal, "floor");
        }

        public static Texture2D Brick(Color brick, Color mortar, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                int rows = 8; float bv = v * rows; int row = Mathf.FloorToInt(bv); float fv = bv - row;
                float bu = u * 4f + (row % 2) * 0.5f; int col = Mathf.FloorToInt(bu); float fu = bu - col;
                float m = Mathf.Min(SS(0f, 0.08f, fv) * SS(1f, 0.92f, fv), SS(0f, 0.04f, fu) * SS(1f, 0.96f, fu));
                float var = Noise.Hash(col & 3, row, 0, seed) * 0.35f + 0.8f;
                float n = F(u, v, 16, 3, seed);
                Color bc = Mul(brick, var * (0.85f + n * 0.3f));
                Color mc = Mul(mortar, 0.8f + n * 0.3f);
                Color c = Color.Lerp(mc, bc, m);
                float soot = F(u, v, 2, 3, seed + 3);
                c = Color.Lerp(c, new Color(0.08f, 0.07f, 0.06f), Mathf.Clamp01(soot - 0.6f) * 1.2f);
                c.a = 1f;
                return new Sample(c, m * 0.8f + n * 0.2f);
            }, 3f, out normal, "brick");
        }

        public static Texture2D Concrete(Color tint, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float n = F(u, v, 8, 5, seed);
                float stain = F(u, v, 2, 3, seed + 1);
                float speck = Noise.Hash(Mathf.FloorToInt(u * 256), Mathf.FloorToInt(v * 256), 256, seed) > 0.97f ? 0.75f : 1f;
                // straight expansion joints (sidewalk slabs), no noise contour lines: those read as strange symbols
                float ju = Mathf.Repeat(u * 2f, 1f), jv = Mathf.Repeat(v * 2f, 1f);
                float joint = (ju < 0.006f || jv < 0.006f) ? 0.72f : 1f;
                Color c = Mul(tint, (0.84f + n * 0.26f) * speck * joint);
                c = Color.Lerp(c, new Color(0.42f, 0.4f, 0.36f), Mathf.Clamp01(stain - 0.6f) * 0.6f);
                c.a = 1f;
                return new Sample(c, n * 0.5f + (joint < 1f ? -0.35f : 0f));
            }, 2f, out normal, "concrete");
        }

        public static Texture2D Asphalt(int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float n = F(u, v, 16, 4, seed);
                float grit = Noise.Hash(Mathf.FloorToInt(u * 256), Mathf.FloorToInt(v * 256), 256, seed);
                float patch = F(u, v, 2, 3, seed + 2);
                float g = 0.17f + n * 0.08f + (grit - 0.5f) * 0.06f;
                if (patch > 0.62f) g *= 0.75f;
                var c = new Color(g, g * 0.98f, g * 0.95f); c.a = 1f;
                return new Sample(c, grit * 0.5f + n * 0.5f);
            }, 2.5f, out normal, "asphalt");
        }

        public static Texture2D Shingles(Color tint, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                int rows = 8; float bv = v * rows; int row = Mathf.FloorToInt(bv); float fv = bv - row;
                float bu = u * 6f + (row % 2) * 0.5f; int col = Mathf.FloorToInt(bu); float fu = bu - col;
                float edge = SS(0f, 0.08f, fu) * SS(1f, 0.92f, fu);
                float shade = Mathf.Lerp(0.55f, 1f, fv);
                float var = 0.75f + Noise.Hash(col % 6, row, 0, seed) * 0.4f;
                float n = F(u, v, 16, 3, seed);
                float moss = F(u, v, 3, 3, seed + 3);
                Color c = Mul(tint, var * shade * (0.8f + n * 0.3f) * Mathf.Lerp(0.5f, 1f, edge));
                c = Color.Lerp(c, new Color(0.22f, 0.26f, 0.12f), Mathf.Clamp01(moss - 0.6f) * 1.6f);
                c.a = 1f;
                return new Sample(c, fv * 0.6f + edge * 0.3f + n * 0.1f);
            }, 3f, out normal, "shingles");
        }

        public static Texture2D CorrugatedMetal(Color tint, float rust, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float wave = Mathf.Sin(u * Mathf.PI * 2f * 12f) * 0.5f + 0.5f;
                float n = F(u, v, 8, 4, seed);
                float r = F(u, v, 4, 4, seed + 5);
                float th = 1f - rust * 0.5f;                       // fewer, soft-edged rust patches (hard blobs tiled into a visible stamp)
                float rustT = SS(th, th + 0.06f, r);
                bool rusty = rustT > 0.5f;
                Color c = Color.Lerp(Mul(tint, 0.7f + wave * 0.3f + n * 0.15f), new Color(0.38f, 0.2f, 0.1f) * (0.7f + n * 0.5f), rustT);
                float streak = F(u * 4f, v * 0.3f, 4, 3, seed + 8);
                c = Color.Lerp(c, new Color(0.3f, 0.16f, 0.08f), Mathf.Clamp01(streak - 0.6f) * rust * 2f);
                c.a = rusty ? 0.1f : 0.6f;
                return new Sample(c, wave);
            }, 4f, out normal, "metal");
        }

        public static Texture2D Plaster(Color tint, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float n = F(u, v, 8, 5, seed);
                float stripes = Mathf.Sin(u * Mathf.PI * 2f * 16f) > 0.85f ? 0.92f : 1f;
                float stain = F(u, v, 2, 4, seed + 4) * (1f - v);
                Color c = Mul(tint, (0.88f + n * 0.18f) * stripes);
                c = Color.Lerp(c, new Color(0.45f, 0.4f, 0.3f), Mathf.Clamp01(stain - 0.62f) * 0.5f);
                c.a = 1f;
                return new Sample(c, n);
            }, 1.2f, out normal, "plaster");
        }

        /// <summary>Clean painted drywall: faint roller texture, no grime (lived-in interiors).</summary>
        public static Texture2D Paint(Color tint, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float n = F(u, v, 16, 4, seed);
                float roll = F(u * 0.5f, v * 3f, 8, 2, seed + 3);
                Color c = Mul(tint, 0.95f + n * 0.06f + (roll - 0.5f) * 0.03f);
                c.a = 1f;
                return new Sample(c, n * 0.5f);
            }, 0.6f, out normal, "paint");
        }

        /// <summary>Vinyl composition floor tiles (8x8 per texture), two alternating shades with mottled chips.</summary>
        public static Texture2D VinylTiles(Color a, Color b, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                const int N = 8;
                float bu = u * N, bv = v * N; int tx = Mathf.FloorToInt(bu), ty = Mathf.FloorToInt(bv);
                float fu = bu - tx, fv = bv - ty;
                float seam = Mathf.Min(Mathf.Min(SS(0f, 0.025f, fu), SS(1f, 0.975f, fu)), Mathf.Min(SS(0f, 0.025f, fv), SS(1f, 0.975f, fv)));
                bool alt = ((tx + ty) & 1) == 0 && Noise.Hash(tx, ty, N, seed) > 0.25f;
                Color baseC = alt ? a : b;
                float chips = F(u, v, 64, 2, seed + 1);
                float tone = 0.94f + Noise.Hash(tx, ty, N, seed + 5) * 0.1f;
                Color c = Mul(baseC, tone * (0.9f + chips * 0.18f));
                float scuff = F(u, v, 3, 3, seed + 8);
                c = Color.Lerp(c, Mul(c, 0.88f), Mathf.Clamp01(scuff - 0.6f) * 2f);
                c = Color.Lerp(Mul(c, 0.7f), c, seam);
                c.a = 1f;
                return new Sample(c, seam * 0.6f + chips * 0.05f);
            }, 1.2f, out normal, "vinyl");
        }

        /// <summary>Suspended acoustic ceiling: 4x4 panels in a white metal grid, fissured surface.</summary>
        public static Texture2D CeilingTiles(int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                const int N = 4;
                float bu = u * N, bv = v * N; int tx = Mathf.FloorToInt(bu), ty = Mathf.FloorToInt(bv);
                float fu = bu - tx, fv = bv - ty;
                float grid = Mathf.Min(Mathf.Min(SS(0f, 0.02f, fu), SS(1f, 0.98f, fu)), Mathf.Min(SS(0f, 0.02f, fv), SS(1f, 0.98f, fv)));
                float pits = Noise.Hash(Mathf.FloorToInt(u * 256), Mathf.FloorToInt(v * 256), 256, seed) > 0.93f ? 0.86f : 1f;
                float n = F(u, v, 32, 3, seed + 2);
                Color panel = Mul(new Color(0.9f, 0.89f, 0.85f), (0.95f + n * 0.06f) * pits);
                Color c = Color.Lerp(new Color(0.93f, 0.93f, 0.92f), panel, grid);
                c.a = 1f;
                return new Sample(c, grid * 0.7f + (pits < 1f ? -0.2f : 0f));
            }, 1.5f, out normal, "ceiling");
        }

        /// <summary>Grooved wood wall paneling (wainscot / 70s-90s office paneling).</summary>
        public static Texture2D WoodPanel(Color wood, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                const int N = 8;
                float bu = u * N; int p = Mathf.FloorToInt(bu); float fu = bu - p;
                float groove = SS(0f, 0.04f, fu) * SS(1f, 0.985f, fu);
                float grain = F(u * 0.6f + p * 0.37f, v * 5f, 4, 4, seed + p);
                float tone = 0.88f + Noise.Hash(p, 1, N, seed) * 0.2f;
                Color c = Mul(wood, tone * (0.82f + grain * 0.3f) * Mathf.Lerp(0.55f, 1f, groove));
                c.a = 1f;
                return new Sample(c, groove * 0.7f + grain * 0.1f);
            }, 1.6f, out normal, "panel");
        }

        public static Texture2D Bark(Color tint, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float ridges = F(u * 1f, v * 0.12f, 12, 4, seed);
                float n = F(u, v, 16, 3, seed + 3);
                float r = Mathf.Pow(Mathf.Abs(ridges - 0.5f) * 2f, 0.6f);
                Color c = Mul(tint, 0.45f + r * 0.6f + n * 0.15f);
                float lichen = F(u, v, 4, 3, seed + 6);
                c = Color.Lerp(c, new Color(0.45f, 0.5f, 0.38f), Mathf.Clamp01(lichen - 0.68f) * 2f);
                c.a = 1f;
                return new Sample(c, r);
            }, 4f, out normal, "bark");
        }

        public static Texture2D Rock(Color tint, int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float n = F(u, v, 4, 6, seed);
                float cr = F(u, v, 8, 4, seed + 2);
                float crack = Mathf.Abs(cr - 0.5f) < 0.02f ? 0.55f : 1f;
                float moss = F(u, v, 3, 4, seed + 9);
                Color c = Mul(tint, (0.6f + n * 0.6f) * crack);
                c = Color.Lerp(c, new Color(0.2f, 0.27f, 0.12f), Mathf.Clamp01(moss - 0.58f) * 1.8f);
                c.a = 1f;
                return new Sample(c, n + (crack < 1f ? -0.3f : 0f));
            }, 3f, out normal, "rock");
        }

        public static Texture2D Fabric(Color a, Color b, int seed)
        {
            return Make(128, (u, v) =>
            {
                float su = Mathf.Repeat(u * 6f, 1f), sv = Mathf.Repeat(v * 6f, 1f);
                float lineU = su < 0.3f ? 1f : (su > 0.55f && su < 0.62f ? 0.5f : 0f);
                float lineV = sv < 0.3f ? 1f : (sv > 0.55f && sv < 0.62f ? 0.5f : 0f);
                float k = Mathf.Clamp01((lineU + lineV) * 0.6f);
                float weave = ((Mathf.FloorToInt(u * 128) + Mathf.FloorToInt(v * 128)) % 2) * 0.06f;
                Color c = Color.Lerp(a, b, k) * (0.9f + weave + F(u, v, 8, 2, seed) * 0.15f);
                c.a = 1f; return c;
            }, true, TextureWrapMode.Repeat, "fabric");
        }

        public static Texture2D Wallpaper(Color a, Color b, int seed)
        {
            return Make(256, (u, v) =>
            {
                float stripe = Mathf.Sin(u * Mathf.PI * 2f * 10f) * 0.5f + 0.5f;
                float flower = Mathf.Sin(u * Mathf.PI * 40f) * Mathf.Sin(v * Mathf.PI * 40f) > 0.8f ? 1f : 0f;
                Color c = Color.Lerp(a, b, stripe * 0.6f + flower * 0.3f);
                float stain = F(u, v, 2, 4, seed);
                float peel = F(u, v, 6, 3, seed + 3) > 0.72f ? 0.75f : 1f;
                c = Color.Lerp(c, new Color(0.4f, 0.33f, 0.2f), Mathf.Clamp01(stain - 0.5f) * 1.4f) * peel;
                c.a = 1f; return c;
            }, true, TextureWrapMode.Repeat, "wallpaper");
        }

        public static Texture2D Hay(int seed)
        {
            return Make(256, (u, v) =>
            {
                float s = F(u * 0.3f, v * 3f, 16, 3, seed);
                float s2 = F(u * 3f, v * 0.3f, 16, 3, seed + 1);
                float k = Mathf.Max(s, s2);
                Color c = Color.Lerp(new Color(0.45f, 0.35f, 0.15f), new Color(0.85f, 0.7f, 0.38f), k);
                c.a = 1f; return c;
            }, true, TextureWrapMode.Repeat, "hay");
        }

        // ------------------------------------------------------------------ terrain

        public static Texture2D TerrainGrass(int seed)
        {
            return Make(512, (u, v) =>
            {
                float n = F(u, v, 8, 5, seed);
                float blades = F(u * 4f, v * 0.5f, 32, 2, seed + 4);
                float dry = F(u, v, 3, 3, seed + 2);
                Color green = new Color(0.22f, 0.3f, 0.1f);
                Color yellow = new Color(0.45f, 0.42f, 0.2f);
                Color c = Color.Lerp(green, yellow, Mathf.Clamp01(dry * 1.3f - 0.2f));
                c *= 0.7f + n * 0.45f + blades * 0.2f;
                c.a = 0.05f; return c;
            }, true, TextureWrapMode.Repeat, "t_grass");
        }

        public static Texture2D TerrainDirt(int seed)
        {
            return Make(512, (u, v) =>
            {
                float n = F(u, v, 8, 5, seed);
                float pebble = Noise.Hash(Mathf.FloorToInt(u * 128), Mathf.FloorToInt(v * 128), 128, seed) > 0.93f ? 1.25f : 1f;
                Color c = new Color(0.32f, 0.24f, 0.16f) * (0.7f + n * 0.5f) * pebble;
                c.a = 0.05f; return c;
            }, true, TextureWrapMode.Repeat, "t_dirt");
        }

        public static Texture2D TerrainGravel(int seed)
        {
            return Make(512, (u, v) =>
            {
                float cell = Noise.TileFbm(u, v, 64, 2, seed);
                float n = F(u, v, 16, 3, seed + 1);
                float g = 0.32f + cell * 0.25f + n * 0.12f;
                var c = new Color(g * 1.05f, g, g * 0.9f); c.a = 0.1f; return c;
            }, true, TextureWrapMode.Repeat, "t_gravel");
        }

        public static Texture2D TerrainForest(int seed)
        {
            return Make(512, (u, v) =>
            {
                float n = F(u, v, 8, 5, seed);
                float needles = F(u * 3f, v * 3f, 32, 2, seed + 6);
                float leaves = F(u, v, 12, 3, seed + 3);
                Color c = Color.Lerp(new Color(0.18f, 0.12f, 0.07f), new Color(0.36f, 0.22f, 0.1f), leaves);
                c = Color.Lerp(c, new Color(0.17f, 0.2f, 0.08f), Mathf.Clamp01(n - 0.55f) * 2f);
                c *= 0.75f + needles * 0.4f;
                c.a = 0.05f; return c;
            }, true, TextureWrapMode.Repeat, "t_forest");
        }

        public static Texture2D TerrainRock(int seed)
        {
            return Make(512, (u, v) =>
            {
                float n = F(u, v, 4, 6, seed);
                float strata = Mathf.Sin((v + n * 0.2f) * Mathf.PI * 2f * 8f) * 0.5f + 0.5f;
                float g = 0.3f + n * 0.3f + strata * 0.08f;
                var c = new Color(g, g * 0.97f, g * 0.92f); c.a = 0.2f; return c;
            }, true, TextureWrapMode.Repeat, "t_rock");
        }

        // ------------------------------------------------------------------ vegetation cards

        public static Texture2D GrassCard(int seed)
        {
            int size = 128;
            var px = new Color32[size * size];
            var rng = new Rng(seed);
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            for (int b = 0; b < 26; b++)
            {
                float x0 = rng.Range(0.08f, 0.92f) * size;
                float height = rng.Range(0.45f, 0.98f) * size;
                float lean = rng.Range(-0.35f, 0.35f);
                float w = rng.Range(1.6f, 3.2f);
                Color baseC = Color.Lerp(new Color(0.15f, 0.22f, 0.06f), new Color(0.38f, 0.42f, 0.15f), rng.Value);
                for (int y = 0; y < height; y++)
                {
                    float t = y / height;
                    float cx = x0 + lean * t * t * size * 0.5f;
                    float hw = w * (1f - t);
                    for (int x = Mathf.FloorToInt(cx - hw - 1); x <= Mathf.CeilToInt(cx + hw + 1); x++)
                    {
                        if (x < 0 || x >= size) continue;
                        if (Mathf.Abs(x - cx) > hw + 0.5f) continue;
                        Color c = Color.Lerp(baseC * 0.55f, baseC * 1.25f, t);
                        c.a = 1f;
                        px[y * size + x] = c;
                    }
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "grasscard", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
        }

        public static Texture2D LeafCard(Color tint, int seed)
        {
            int size = 256;
            var px = new Color32[size * size];
            var rng = new Rng(seed);
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            for (int l = 0; l < 140; l++)
            {
                Vector2 c = rng.InsideCircle(0.42f) + new Vector2(0.5f, 0.5f);
                float len = rng.Range(0.05f, 0.09f), wid = len * 0.45f;
                float ang = rng.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                Color col = rng.Jitter(tint, 0.3f);
                int minX = Mathf.FloorToInt((c.x - len) * size), maxX = Mathf.CeilToInt((c.x + len) * size);
                int minY = Mathf.FloorToInt((c.y - len) * size), maxY = Mathf.CeilToInt((c.y + len) * size);
                for (int y = minY; y <= maxY; y++)
                    for (int x = minX; x <= maxX; x++)
                    {
                        if (x < 0 || y < 0 || x >= size || y >= size) continue;
                        Vector2 p = new Vector2((float)x / size, (float)y / size) - c;
                        float a = Vector2.Dot(p, dir) / len, b = (p.x * -dir.y + p.y * dir.x) / wid;
                        if (a * a + b * b > 1f) continue;
                        float shade = 0.75f + 0.25f * (1f - Mathf.Abs(b)) + (Mathf.Abs(b) < 0.08f ? -0.15f : 0f);
                        Color o = col * shade; o.a = 1f;
                        px[y * size + x] = o;
                    }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "leafcard", wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Trilinear };
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
        }

        public static Texture2D PineFoliage(int seed, out Texture2D normal)
        {
            return MakeWithNormal(256, (u, v) =>
            {
                float n = F(u * 2f, v * 0.5f, 16, 3, seed);
                float clumps = F(u, v, 6, 4, seed + 1);
                Color c = Color.Lerp(new Color(0.05f, 0.11f, 0.06f), new Color(0.16f, 0.25f, 0.11f), clumps);
                c *= 0.65f + n * 0.6f;
                c.a = 1f;
                return new Sample(c, n * 0.5f + clumps * 0.5f);
            }, 5f, out normal, "pine");
        }

        // ------------------------------------------------------------------ fx sprites

        public static Texture2D SoftDot(int size = 64)
        {
            return Make(size, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                float a = Mathf.Clamp01(1f - d); a = a * a * (3f - 2f * a);
                return new Color(1f, 1f, 1f, a);
            }, true, TextureWrapMode.Clamp, "softdot");
        }

        public static Texture2D Smoke(int seed)
        {
            return Make(128, (u, v) =>
            {
                float d = Vector2.Distance(new Vector2(u, v), new Vector2(0.5f, 0.5f)) * 2f;
                float n = Noise.TileFbm(u, v, 4, 5, seed);
                float a = Mathf.Clamp01((1f - d) * 1.4f) * Mathf.Clamp01(n * 1.6f - 0.2f);
                return new Color(1f, 1f, 1f, a);
            }, true, TextureWrapMode.Clamp, "smoke");
        }

        public static Texture2D MuzzleFlash()
        {
            return Make(128, (u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
                float ang = Mathf.Atan2(p.y, p.x);
                float r = p.magnitude;
                float spikes = Mathf.Pow(Mathf.Abs(Mathf.Cos(ang * 3.5f)), 8f) * 0.7f + 0.3f;
                float a = Mathf.Clamp01(1f - r / spikes);
                a = Mathf.Pow(a, 1.5f);
                Color c = Color.Lerp(new Color(1f, 0.55f, 0.15f), new Color(1f, 0.95f, 0.8f), a);
                c.a = a; return c;
            }, true, TextureWrapMode.Clamp, "flash");
        }

        public static Texture2D BulletHole()
        {
            return Make(64, (u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
                float r = p.magnitude + (Noise.Hash(Mathf.FloorToInt(Mathf.Atan2(p.y, p.x) * 6f), 1, 0, 4) - 0.5f) * 0.15f;
                float core = r < 0.22f ? 1f : 0f;
                float ring = Mathf.Clamp01(1f - (r - 0.22f) / 0.6f);
                Color c = Color.Lerp(new Color(0.15f, 0.13f, 0.11f), Color.black, core);
                c.a = Mathf.Max(core, ring * 0.65f);
                return c;
            }, true, TextureWrapMode.Clamp, "hole");
        }

        public static Texture2D BloodSplat(int seed)
        {
            return Make(128, (u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
                float n = Noise.TileFbm(u, v, 4, 4, seed);
                float a = Mathf.Clamp01((1f - p.magnitude * (1.2f + n)) * 3f);
                var c = new Color(1f, 1f, 1f, a);
                return c;
            }, true, TextureWrapMode.Clamp, "splat");
        }

        public static Texture2D Stars(int seed)
        {
            int size = 1024;
            var px = new Color32[size * size];
            var rng = new Rng(seed);
            for (int i = 0; i < px.Length; i++) px[i] = new Color32(0, 0, 0, 0);
            for (int s = 0; s < 2600; s++)
            {
                int x = rng.Range(1, size - 1), y = rng.Range(1, size - 1);
                float b = Mathf.Pow(rng.Value, 3f);
                byte v = (byte)(80 + 175 * b);
                px[y * size + x] = new Color32(v, v, (byte)Mathf.Min(255, v + 20), 255);
                if (b > 0.6f)
                {
                    byte h = (byte)(v / 3);
                    px[y * size + x + 1] = new Color32(h, h, h, 255); px[y * size + x - 1] = new Color32(h, h, h, 255);
                    px[(y + 1) * size + x] = new Color32(h, h, h, 255); px[(y - 1) * size + x] = new Color32(h, h, h, 255);
                }
            }
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true) { name = "stars", wrapMode = TextureWrapMode.Repeat, filterMode = FilterMode.Bilinear };
            tex.SetPixels32(px); tex.Apply(true, true);
            return tex;
        }

        public static Texture2D Moon()
        {
            return Make(128, (u, v) =>
            {
                Vector2 p = new Vector2(u - 0.5f, v - 0.5f) * 2f;
                float r = p.magnitude;
                float disc = Mathf.Clamp01((1f - r) * 20f);
                float glow = Mathf.Clamp01(1f - r) * 0.0f;
                float n = Noise.TileFbm(u, v, 4, 4, 3);
                float maria = n > 0.55f ? 0.78f : 1f;
                var c = new Color(0.95f, 0.95f, 0.88f) * maria;
                c.a = Mathf.Max(disc, glow);
                return c;
            }, true, TextureWrapMode.Clamp, "moon");
        }

        public static Texture2D Gradient(Color top, Color bottom)
        {
            return Make(16, (u, v) => Color.Lerp(bottom, top, v), false, TextureWrapMode.Clamp, "grad");
        }

        public static Texture2D Solid(Color c)
        {
            var t = new Texture2D(4, 4, TextureFormat.RGBA32, false);
            var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = c;
            t.SetPixels32(px); t.Apply(); return t;
        }

        public static Texture2D Skin(Color tint, Color veins, int seed)
        {
            return Make(256, (u, v) =>
            {
                float n = F(u, v, 8, 4, seed);
                float vein = Mathf.Abs(F(u, v, 4, 4, seed + 4) - 0.5f) < 0.025f ? 1f : 0f;
                Color c = Mul(tint, 0.8f + n * 0.35f);
                c = Color.Lerp(c, veins, vein * 0.8f);
                c.a = 0.4f; return c;
            }, true, TextureWrapMode.Repeat, "skin");
        }
    }
}
