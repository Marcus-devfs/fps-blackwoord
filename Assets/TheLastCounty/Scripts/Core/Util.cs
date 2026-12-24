using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public static class Noise
    {
        static readonly int[] perm = BuildPerm();
        static int[] BuildPerm()
        {
            var p = new int[512];
            var r = new System.Random(1337);
            var b = new int[256];
            for (int i = 0; i < 256; i++) b[i] = i;
            for (int i = 255; i > 0; i--) { int j = r.Next(0, i + 1); int t = b[i]; b[i] = b[j]; b[j] = t; }
            for (int i = 0; i < 512; i++) p[i] = b[i & 255];
            return p;
        }
        static float Fade(float t) => t * t * t * (t * (t * 6f - 15f) + 10f);
        static float Grad(int h, float x, float y)
        {
            switch (h & 7)
            {
                case 0: return x + y; case 1: return -x + y; case 2: return x - y; case 3: return -x - y;
                case 4: return x; case 5: return -x; case 6: return y; default: return -y;
            }
        }
        /// <summary>Thread-safe 2D Perlin noise in 0..1 (same range as Mathf.PerlinNoise).</summary>
        public static float Perlin(float x, float y)
        {
            int xi = (int)System.Math.Floor(x), yi = (int)System.Math.Floor(y);
            float xf = x - xi, yf = y - yi;
            xi &= 255; yi &= 255;
            float u = Fade(xf), v = Fade(yf);
            int aa = perm[perm[xi] + yi], ab = perm[perm[xi] + yi + 1], ba = perm[perm[xi + 1] + yi], bb = perm[perm[xi + 1] + yi + 1];
            float x1 = Lerp(Grad(aa, xf, yf), Grad(ba, xf - 1f, yf), u);
            float x2 = Lerp(Grad(ab, xf, yf - 1f), Grad(bb, xf - 1f, yf - 1f), u);
            float n = Lerp(x1, x2, v);
            return n * 0.5f + 0.5f;
        }
        static float Lerp(float a, float b, float t) => a + (b - a) * t;
        public static float Fbm(float x, float y, int octaves = 4, float lacunarity = 2f, float gain = 0.5f)
        {
            float sum = 0f, amp = 1f, freq = 1f, norm = 0f;
            for (int i = 0; i < octaves; i++)
            {
                sum += (Perlin(x * freq + 31.7f * i, y * freq + 17.3f * i) - 0.5f) * 2f * amp;
                norm += amp;
                amp *= gain;
                freq *= lacunarity;
            }
            return sum / norm; // -1..1
        }

        public static float Ridged(float x, float y, int octaves = 4)
        {
            float sum = 0f, amp = 0.5f, freq = 1f;
            for (int i = 0; i < octaves; i++)
            {
                float n = 1f - Mathf.Abs((Perlin(x * freq + 11.1f * i, y * freq + 5.3f * i) - 0.5f) * 2f);
                sum += n * n * amp;
                amp *= 0.5f;
                freq *= 2f;
            }
            return sum;
        }

        /// <summary>Tileable value noise on a unit square (for textures).</summary>
        public static float TileNoise(float x, float y, int period, int seed)
        {
            int x0 = Mathf.FloorToInt(x), y0 = Mathf.FloorToInt(y);
            float fx = x - x0, fy = y - y0;
            float a = Hash(x0, y0, period, seed), b = Hash(x0 + 1, y0, period, seed);
            float c = Hash(x0, y0 + 1, period, seed), d = Hash(x0 + 1, y0 + 1, period, seed);
            fx = fx * fx * (3f - 2f * fx); fy = fy * fy * (3f - 2f * fy);
            return Mathf.Lerp(Mathf.Lerp(a, b, fx), Mathf.Lerp(c, d, fx), fy);
        }

        public static float TileFbm(float u, float v, int basePeriod, int octaves, int seed)
        {
            float sum = 0f, amp = 1f, norm = 0f; int p = basePeriod;
            for (int i = 0; i < octaves; i++)
            {
                sum += TileNoise(u * p, v * p, p, seed + i * 101) * amp;
                norm += amp; amp *= 0.5f; p *= 2;
            }
            return sum / norm; // 0..1
        }

        public static float Hash(int x, int y, int period, int seed)
        {
            if (period > 0) { x = ((x % period) + period) % period; y = ((y % period) + period) % period; }
            unchecked
            {
                uint h = (uint)(x * 374761393 + y * 668265263 + seed * 982451653);
                h = (h ^ (h >> 13)) * 1274126177u;
                h ^= h >> 16;
                return (h & 0xFFFFFF) / 16777215f;
            }
        }

        public static float Hash01(int i, int seed = 0) => Hash(i, i * 7 + 3, 0, seed);
    }

    /// <summary>Deterministic random generator.</summary>
    public class Rng
    {
        System.Random r;
        public Rng(int seed) { r = new System.Random(seed); }
        public float Value => (float)r.NextDouble();
        public float Range(float a, float b) => a + (b - a) * (float)r.NextDouble();
        public int Range(int a, int b) => r.Next(a, b);
        public bool Chance(float p) => r.NextDouble() < p;
        public Vector2 InsideCircle(float radius)
        {
            float a = Range(0f, Mathf.PI * 2f), d = Mathf.Sqrt(Value) * radius;
            return new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d);
        }
        public T Pick<T>(IList<T> list) => list[r.Next(0, list.Count)];
        public Color Jitter(Color c, float amount)
        {
            float k = 1f + Range(-amount, amount);
            return new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);
        }
    }

    public static class Ext
    {
        /// <summary>Shared by the queries made every frame, which used to leave an array behind each time (main thread only, read at once).</summary>
        public static readonly RaycastHit[] Hits = new RaycastHit[96];
        const int StandMask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));

        /// <summary>
        /// Height a person (or a parked car's wheel) stands at near p: the highest walkable surface below refY + a
        /// small step. Large surfaces (terrain, roads, floors, porches) may be up to 0.75 m above refY; small colliders
        /// (chairs, counters, tables, crates) only 0.3 m, so nobody ends up standing on the furniture. Moving rigidbodies
        /// and the caller's own colliders are ignored. Returns refY when nothing is below.
        /// </summary>
        public static float StandHeight(Vector3 p, float refY, Transform self = null)
        {
            int n = Physics.RaycastNonAlloc(new Vector3(p.x, refY + 1.6f, p.z), Vector3.down, Hits, 5f, StandMask, QueryTriggerInteraction.Ignore);
            float best = float.NegativeInfinity;
            for (int i = 0; i < n; i++)
            {
                var h = Hits[i];
                var c = h.collider;
                if (self != null && c.transform.IsChildOf(self)) continue;
                if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) continue;
                if (h.normal.y < 0.55f) continue;
                var b = c.bounds.size;
                bool large = c is TerrainCollider || (b.x > 1.6f && b.z > 1.6f);
                if (h.point.y > refY + (large ? 0.75f : 0.3f)) continue;
                if (h.point.y > best) best = h.point.y;
            }
            return best == float.NegativeInfinity ? refY : best;
        }

        public static Vector3 Flat(this Vector3 v) => new Vector3(v.x, 0f, v.z);
        public static Vector3 XZ(this Vector2 v, float y = 0f) => new Vector3(v.x, y, v.y);
        public static float FlatDistance(Vector3 a, Vector3 b) { float dx = a.x - b.x, dz = a.z - b.z; return Mathf.Sqrt(dx * dx + dz * dz); }
        public static T GetOrAdd<T>(this GameObject go) where T : Component { var c = go.GetComponent<T>(); return c != null ? c : go.AddComponent<T>(); }
        public static Transform NewChild(this Transform parent, string name, Vector3 localPos = default)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            t.localPosition = localPos;
            return t;
        }
        public static void SetLayerRecursive(this GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform c in go.transform) c.gameObject.SetLayerRecursive(layer);
        }
        public static float SmoothStep01(float a, float b, float x)
        {
            float t = Mathf.Clamp01((x - a) / (b - a));
            return t * t * (3f - 2f * t);
        }
    }

    public static class Layers
    {
        public const int Default = 0;
        public const int IgnoreRaycast = 2;
        public const int Player = 2;           // CharacterController lives on Ignore Raycast
        public const int Viewmodel = 30;
        public static int ShootMask => ~((1 << Player) | (1 << Viewmodel));
    }

    /// <summary>Global event bus + story flags used by missions.</summary>
    public static class GameEvents
    {
        public static event Action<string> FlagSet;
        public static event Action<EnemyBase> EnemyKilled;
        public static event Action<string, int> ItemPicked;
        public static event Action<Vector3, float> NoiseMade;

        static readonly HashSet<string> flags = new HashSet<string>();
        static readonly Dictionary<string, int> counters = new Dictionary<string, int>();

        public static void Reset()
        {
            flags.Clear(); counters.Clear();
            FlagSet = null; EnemyKilled = null; ItemPicked = null; NoiseMade = null;
        }

        public static void SetFlag(string f)
        {
            if (string.IsNullOrEmpty(f)) return;
            if (flags.Add(f)) FlagSet?.Invoke(f);
        }
        public static bool Has(string f) => flags.Contains(f);

        public static void Export(List<string> outFlags, List<string> keys, List<int> values)
        {
            outFlags.AddRange(flags);
            foreach (var kv in counters) { keys.Add(kv.Key); values.Add(kv.Value); }
        }

        /// <summary>Loading a save: sets flags and counters without firing FlagSet (their effects are restored separately).</summary>
        public static void Restore(List<string> inFlags, List<string> keys, List<int> values)
        {
            flags.Clear(); counters.Clear();
            foreach (var f in inFlags) if (!string.IsNullOrEmpty(f)) flags.Add(f);
            for (int i = 0; i < keys.Count && i < values.Count; i++) counters[keys[i]] = values[i];
        }
        public static int Count(string key) => counters.TryGetValue(key, out var v) ? v : 0;
        public static void Add(string key, int amount = 1) { counters[key] = Count(key) + amount; }

        public static void RaiseEnemyKilled(EnemyBase e) => EnemyKilled?.Invoke(e);
        public static void RaiseItemPicked(string id, int amount) => ItemPicked?.Invoke(id, amount);
        public static void MakeNoise(Vector3 pos, float radius) => NoiseMade?.Invoke(pos, radius);
    }
}
