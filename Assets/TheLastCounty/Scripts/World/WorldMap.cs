using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Static description of Blackwood County: height function, roads, flattened zones and
    /// named locations. Every builder reads from here so terrain, props and AI agree.
    /// </summary>
    public static class WorldMap
    {
        public const float Size = 1000f;
        public const float Half = 500f;
        public const float Boundary = 395f;
        public const float HeightScale = 160f;

        public class Road
        {
            public string name;
            public Vector2[] pts;
            public float width;
            public bool asphalt;
            public Road(string n, float w, bool asph, params Vector2[] p) { name = n; width = w; asphalt = asph; pts = p; }
        }

        public class Zone
        {
            public string name; public Vector2 center; public float radius, falloff; public float targetOffset;
            public Zone(string n, Vector2 c, float r, float f, float off = 0f) { name = n; center = c; radius = r; falloff = f; targetOffset = off; }
        }

        public class Location
        {
            public string id, display; public Vector2 pos; public float radius;
            public Location(string id, string display, Vector2 p, float r) { this.id = id; this.display = display; pos = p; radius = r; }
        }

        // ------------------------------------------------------------------ layout
        public static readonly Vector2 Town = new Vector2(0, 0);
        public static readonly Vector2 Sheriff = new Vector2(-42, 17);
        public static readonly Vector2 Bar = new Vector2(28, -17);
        public static readonly Vector2 Church = new Vector2(2, 92);
        public static readonly Vector2 GasStation = new Vector2(265, 42);
        public static readonly Vector2 Farm = new Vector2(-230, -200);
        public static readonly Vector2 Farmhouse = new Vector2(-212, -182);
        public static readonly Vector2 Barn = new Vector2(-252, -214);
        public static readonly Vector2 Cabin = new Vector2(-118, 330);
        public static readonly Vector2 Altar = new Vector2(-132, 352);
        public static readonly Vector2 Lake = new Vector2(172, 196);
        // chapter 2 places
        public static readonly Vector2 Motel = new Vector2(120, -34);
        public static readonly Vector2 HunterCabin = new Vector2(238, 286);
        public static readonly Vector2 Ravine = new Vector2(266, 322);
        public static readonly Vector2 Whitaker = new Vector2(214, -206);
        public static readonly Vector2 Warehouse = new Vector2(130, 74);
        public static readonly Vector2 ParrishCar = new Vector2(-352, -9.5f);   // on the north asphalt shoulder of Route 9 (centre z≈-13), east of the collapsed-bridge roadblock (-382)
        public static readonly Vector2 PlayerStart = new Vector2(-62, -4);

        public static readonly List<Road> Roads = new List<Road>
        {
            new Road("Rota 9", 9f, true,
                new Vector2(-460, -8), new Vector2(-330, -14), new Vector2(-210, -6), new Vector2(-120, 0), new Vector2(-90, 0),
                new Vector2(90, 0), new Vector2(150, 5), new Vector2(210, 15), new Vector2(265, 18), new Vector2(330, 22), new Vector2(460, 30)),
            new Road("Estrada da Fazenda", 5.5f, false,
                new Vector2(-104, 0), new Vector2(-128, -28), new Vector2(-156, -78), new Vector2(-188, -128), new Vector2(-206, -160), new Vector2(-214, -176)),
            new Road("Rua da Igreja", 6f, false, new Vector2(0, 0), new Vector2(0, 45), new Vector2(2, 78)),
            new Road("Trilha do Bosque", 4.4f, false,
                new Vector2(2, 80), new Vector2(-8, 128), new Vector2(-34, 178), new Vector2(-62, 228), new Vector2(-94, 280), new Vector2(-112, 316)),
            new Road("Rua dos Fundos", 5f, false, new Vector2(46, 0), new Vector2(48, -40), new Vector2(30, -62)),
            new Road("Trilha do Lago", 4.2f, false, new Vector2(150, 5), new Vector2(158, 70), new Vector2(166, 140), new Vector2(170, 168)),
            new Road("Acesso Posto", 7f, true, new Vector2(250, 17), new Vector2(262, 32)),
            new Road("Acesso Motel", 7f, true, new Vector2(118, 2), new Vector2(119, -14), new Vector2(120, -22)),
            new Road("Estrada Whitaker", 5f, false, new Vector2(198, 13), new Vector2(204, -50), new Vector2(210, -120), new Vector2(214, -176), new Vector2(214, -190)),
            new Road("Trilha do Caçador", 3.8f, false, new Vector2(170, 168), new Vector2(196, 214), new Vector2(222, 256), new Vector2(236, 276)),
            new Road("Acesso Armazém", 5f, false, new Vector2(156, 60), new Vector2(146, 68), new Vector2(136, 72)),
        };

        public static readonly List<Zone> Zones = new List<Zone>
        {
            new Zone("town", Town, 105f, 35f),
            new Zone("church", Church, 30f, 20f),
            new Zone("gas", GasStation, 42f, 25f),
            new Zone("farm", Farm, 70f, 35f),
            new Zone("cabin", Cabin, 16f, 14f),
            new Zone("altar", Altar, 22f, 14f),
            new Zone("motel", Motel, 26f, 16f),
            new Zone("huntercabin", HunterCabin, 12f, 12f),
            new Zone("whitaker", Whitaker, 34f, 22f),
            new Zone("warehouse", Warehouse, 20f, 14f),
        };

        public static readonly List<Location> Locations = new List<Location>
        {
            new Location("town", "Blackwood — Centro", Town, 90f),
            new Location("sheriff", "Delegacia do Condado", Sheriff, 14f),
            new Location("bar", "Bar Cervo Negro", Bar, 14f),
            new Location("church", "Capela de São Judas", Church, 30f),
            new Location("gas", "Posto Petro 9 (abandonado)", GasStation, 50f),
            new Location("farm", "Fazenda Hale", Farm, 75f),
            new Location("forest", "Bosque dos Corvos", new Vector2(-40, 220), 90f),
            new Location("cabin", "Cabana de Silas Crane", Cabin, 30f),
            new Location("lake", "Lago Silencioso", Lake, 50f),
            new Location("motel", "Motel Estrela da Rota 9", Motel, 30f),
            new Location("huntercabin", "Cabana de Amos Kerr", HunterCabin, 25f),
            new Location("ridge", "Grota do Corvo", Ravine, 30f),
            new Location("whitaker", "Fazenda Whitaker", Whitaker, 50f),
            new Location("warehouse", "Armazém Blake & Crédito", Warehouse, 25f),
        };

        // ------------------------------------------------------------------ height

        static float Mountains(float x, float z)
        {
            float edge = Mathf.Max(Mathf.Abs(x), Mathf.Abs(z));
            float m = Ext.SmoothStep01(330f, 480f, edge);
            float ridge = Noise.Ridged(x * 0.006f + 40f, z * 0.006f + 40f, 4);
            return m * (45f + ridge * 70f);
        }

        /// <summary>Low frequency height used for roads and flattened zones.</summary>
        public static float SmoothHeight(float x, float z)
        {
            float h = 22f + Noise.Fbm(x * 0.0025f + 10f, z * 0.0025f + 10f, 3) * 7f;
            // forest hills to the north
            h += Ext.SmoothStep01(140f, 320f, z) * 6f * (0.6f + 0.4f * Mathf.Sin(x * 0.01f));
            h += Mountains(x, z);
            return h;
        }

        public static float BaseHeight(float x, float z)
        {
            float h = SmoothHeight(x, z);
            h += Noise.Fbm(x * 0.012f + 3f, z * 0.012f + 7f, 4) * 2.2f;
            h += Noise.Fbm(x * 0.05f, z * 0.05f, 2) * 0.35f;
            // lake bowl
            float dl = Vector2.Distance(new Vector2(x, z), Lake);
            h -= (1f - Ext.SmoothStep01(10f, 48f, dl)) * 7f;
            return h;
        }

        public static float LakeWaterLevel => SmoothHeight(Lake.x, Lake.y) - 1.6f;

        public static float Height(float x, float z)
        {
            float h = BaseHeight(x, z);
            var p = new Vector2(x, z);
            // roads
            foreach (var r in Roads)
            {
                float d = DistanceToRoad(p, r, out Vector2 np);
                float hw = r.width * 0.5f + 1f;
                if (d < hw + 8f)
                {
                    float t = 1f - Ext.SmoothStep01(hw, hw + 8f, d);
                    h = Mathf.Lerp(h, SmoothHeight(np.x, np.y), t);
                }
            }
            foreach (var zn in Zones)
            {
                float d = Vector2.Distance(p, zn.center);
                if (d < zn.radius + zn.falloff)
                {
                    float t = 1f - Ext.SmoothStep01(zn.radius, zn.radius + zn.falloff, d);
                    h = Mathf.Lerp(h, SmoothHeight(zn.center.x, zn.center.y) + zn.targetOffset, t);
                }
            }
            return h;
        }

        // ------------------------------------------------------------------ queries

        public static float DistanceToRoad(Vector2 p, Road r, out Vector2 nearest)
        {
            float best = float.MaxValue; nearest = p;
            for (int i = 0; i < r.pts.Length - 1; i++)
            {
                Vector2 a = r.pts[i], b = r.pts[i + 1];
                Vector2 ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector2 q = a + ab * t;
                float d = (p - q).sqrMagnitude;
                if (d < best) { best = d; nearest = q; }
            }
            return Mathf.Sqrt(best);
        }

        public static float NearestRoad(Vector2 p, out Road road)
        {
            float best = float.MaxValue; road = null;
            foreach (var r in Roads)
            {
                float d = DistanceToRoad(p, r, out _);
                if (d - r.width * 0.5f < best) { best = d - r.width * 0.5f; road = r; }
            }
            return best;
        }

        public static float ZoneInfluence(Vector2 p, float extra = 0f)
        {
            float m = 0f;
            foreach (var zn in Zones)
            {
                float d = Vector2.Distance(p, zn.center);
                m = Mathf.Max(m, 1f - Ext.SmoothStep01(zn.radius + extra, zn.radius + extra + 10f, d));
            }
            return m;
        }

        /// <summary>0..1 how dense the forest is at a point.</summary>
        public static float ForestDensity(float x, float z)
        {
            var p = new Vector2(x, z);
            float n = Noise.Fbm(x * 0.008f + 100f, z * 0.008f + 50f, 3) * 0.5f + 0.5f;
            float north = Ext.SmoothStep01(110f, 200f, z);
            float edge = Ext.SmoothStep01(250f, 340f, Mathf.Max(Mathf.Abs(x), Mathf.Abs(z)));
            float d = Mathf.Max(north * 0.95f, edge * 0.9f, Ext.SmoothStep01(0.55f, 0.8f, n) * 0.75f);
            // keep clearings
            d *= 1f - ZoneInfluence(p, 12f);
            float dl = Vector2.Distance(p, Lake);
            d *= Ext.SmoothStep01(46f, 60f, dl);
            float road = NearestRoad(p, out _);
            d *= Ext.SmoothStep01(2f, 9f, road);
            // farm fields stay open
            if (x < -150f && x > -320f && z < -120f && z > -300f) d *= 0.15f;
            return Mathf.Clamp01(d);
        }

        public static bool InsideBounds(Vector3 p) => Mathf.Abs(p.x) < Boundary && Mathf.Abs(p.z) < Boundary;

        public static Vector3 Ground(Vector2 p, float yOffset = 0f) => new Vector3(p.x, GroundHeight(p.x, p.y) + yOffset, p.y);

        /// <summary>Height using the real terrain once it exists (falls back to the analytic function).</summary>
        public static float GroundHeight(float x, float z)
        {
            var t = Terrain.activeTerrain;
            if (t != null) return t.SampleHeight(new Vector3(x, 0f, z)) + t.transform.position.y;
            return Height(x, z);
        }

        public static Location LocationAt(Vector3 pos)
        {
            Location best = null; float bd = float.MaxValue;
            var p = new Vector2(pos.x, pos.z);
            foreach (var l in Locations)
            {
                float d = Vector2.Distance(p, l.pos);
                if (d < l.radius && d / l.radius < bd) { bd = d / l.radius; best = l; }
            }
            return best;
        }
    }
}
