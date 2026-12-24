using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Static description of Blackwood County: height function, roads, flattened zones and
    /// named locations. Every builder reads from here so terrain, props and AI agree.
    /// </summary>
    public static partial class WorldMap
    {
        public const float Size = 1000f;          // Blackwood's original square (kept for reference: x,z in -500..500)
        public const float Half = 500f;
        public const float Boundary = 395f;       // Blackwood's playable half-size; the world now extends east to Ashford
        public const float HeightScale = 160f;
        // whole world (Blackwood + the pass + Ashford): terrain rectangle and playable rectangle
        // the rural valley (Vale do Cedro) extends the world south of both towns: z -710..-1130 is the valley floor
        public const float MinX = -500f, MaxX = 1300f, MinZ = -1300f, MaxZ = 500f;
        public const float SizeX = MaxX - MinX, SizeZ = MaxZ - MinZ;
        public const float PlayMinX = -395f, PlayMaxX = 1195f, PlayMinZ = -1195f, PlayMaxZ = 395f;
        /// <summary>South edge of the old county (Blackwood + Ashford): navmesh, woods scatter and town life stay north of it.</summary>
        public const float CoreMinZ = -395f;
        /// <summary>Where Blackwood ends and the road climbs to the Crow Pass (Ashford lies beyond the river).</summary>
        public const float AshfordWest = 640f;

        public class Road
        {
            public string name;
            public Vector2[] pts;
            public float width;
            public bool asphalt;
            /// <summary>Designed height of the road at each point (null: the road follows the smooth ground).</summary>
            public float[] prof;
            /// <summary>Cuts its own canyon through the mountains (the valley road's descents).</summary>
            public bool canyon;
            /// <summary>Lifts the ribbon a little so it covers the road it branches from at a junction.</summary>
            public float lift;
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
        public static readonly Vector2 Clearing = new Vector2(-132, 352);
        /// <summary>The smugglers' lookout camp, on the level part of the clearing.</summary>
        public static readonly Vector2 ClearingCamp = new Vector2(-138, 360);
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
                new Vector2(90, 0), new Vector2(150, 5), new Vector2(210, 15), new Vector2(265, 18), new Vector2(330, 22), new Vector2(400, 26),
                new Vector2(470, 33), new Vector2(540, 37), new Vector2(610, 34), new Vector2(660, 31), new Vector2(720, 28), new Vector2(780, 23),
                new Vector2(830, 20), new Vector2(1000, 20), new Vector2(1070, 27), new Vector2(1140, 36), new Vector2(1260, 44)),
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
            new Road("Trilha do Caçador", 3.8f, false, new Vector2(166, 140), new Vector2(196, 146), new Vector2(222, 170), new Vector2(231, 204), new Vector2(228, 240), new Vector2(236, 276)),
            new Road("Acesso Armazém", 5f, false, new Vector2(156, 60), new Vector2(146, 68), new Vector2(136, 72)),
            // ---- Ashford (chapter 3)
            new Road("Rua Elm", 7f, true, new Vector2(990, 20), new Vector2(990, 60), new Vector2(992, 100), new Vector2(992, 140)),
            new Road("Rua da Ferrovia", 7f, true, new Vector2(962, 20), new Vector2(964, -30), new Vector2(975, -62), new Vector2(1000, -76)),
            new Road("Acesso Posto Ashford", 7f, true, new Vector2(796, 21), new Vector2(800, 8)),
            new Road("Estrada do Moinho", 5f, false, new Vector2(840, 20), new Vector2(836, 60), new Vector2(806, 104), new Vector2(786, 150), new Vector2(770, 196)),
            new Road("Estrada Voss", 6f, true, new Vector2(1070, 27), new Vector2(1082, 70), new Vector2(1096, 112), new Vector2(1104, 140)),
            new Road("Estrada da Serraria", 5f, false, new Vector2(1000, -76), new Vector2(1036, -128), new Vector2(1066, -182), new Vector2(1092, -232), new Vector2(1104, -248)),
            new Road("Trilha Velha", 4f, false, new Vector2(1104, -248), new Vector2(1130, -300), new Vector2(1150, -360), new Vector2(1160, -400)),
            new Road("Trilha do Rio", 3.6f, false, new Vector2(736, 28), new Vector2(742, 90), new Vector2(768, 150), new Vector2(812, 214), new Vector2(862, 250), new Vector2(910, 262)),
            new Road("Trilha da Mansão", 3.4f, false, new Vector2(910, 262), new Vector2(980, 250), new Vector2(1040, 222), new Vector2(1078, 206)),
            // ---- Ashford expansion (Fase 2): new streets in open ground, no mission place moved
            new Road("Rua Maple", 6.5f, true, new Vector2(965, -34), new Vector2(920, -34), new Vector2(878, -34), new Vector2(862, -34)),
            new Road("Rua dos Pinheiros", 5.5f, false, new Vector2(48, -34), new Vector2(66, -35), new Vector2(86, -35)),
            new Road("Rua Oak", 6.5f, true, new Vector2(836, 61), new Vector2(880, 63), new Vector2(930, 63), new Vector2(966, 63)),
        };

        // ---- Ashford places
        public static readonly Vector2 AshTown = new Vector2(905, 22);
        public static readonly Vector2 AshStation = new Vector2(850, 37);
        public static readonly Vector2 AshDiner = new Vector2(873, 37);
        public static readonly Vector2 AshHardware = new Vector2(894, 36);
        public static readonly Vector2 AshMarket = new Vector2(913, 37);
        public static readonly Vector2 VossOffice = new Vector2(935, 37);
        public static readonly Vector2 AshAgro = new Vector2(956, 36);
        public static readonly Vector2 AshInn = new Vector2(856, 4);
        public static readonly Vector2 AshLaundry = new Vector2(878, 5);
        public static readonly Vector2 AshPharmacy = new Vector2(897, 5);
        public static readonly Vector2 AshGas = new Vector2(806, 0);
        public static readonly Vector2 AshGarage = new Vector2(828, -2);
        public static readonly Vector2 AshIndustrial = new Vector2(980, -88);
        public static readonly Vector2 AshWarehouse3 = new Vector2(990, -104);
        public static readonly Vector2 ReedHouse = new Vector2(1006, 100);
        public static readonly Vector2 VossEstate = new Vector2(1106, 172);
        public static readonly Vector2 HollowCreek = new Vector2(1112, -258);
        public static readonly Vector2 AshFarmA = new Vector2(782, 104);
        public static readonly Vector2 AshFarmB = new Vector2(764, 198);
        public static readonly Vector2 Bridge = new Vector2(690, 30);
        public static readonly Vector2 CrowPass = new Vector2(540, 37);
        public static readonly Vector2 Sawmill = new Vector2(1052, -158);

        /// <summary>Rio Ash, flowing north-south between the pass and Ashford (Route 9 crosses it on a bridge).</summary>
        public static readonly Vector2[] River =
        {
            new Vector2(700, -440), new Vector2(690, -250), new Vector2(682, -120), new Vector2(687, -20), new Vector2(690, 30),
            new Vector2(692, 90), new Vector2(680, 200), new Vector2(672, 300), new Vector2(684, 440),
        };

        public static readonly List<Zone> Zones = new List<Zone>
        {
            new Zone("town", Town, 105f, 35f),
            new Zone("church", Church, 30f, 20f),
            new Zone("gas", GasStation, 42f, 25f),
            new Zone("farm", Farm, 70f, 35f),
            // the cabin comes after the clearing: zones are applied in order and the clearing, 5 m higher, used to climb over half of the cabin's floor
            new Zone("clearing", Clearing, 22f, 14f, -2f),
            new Zone("cabin", Cabin, 16f, 14f),
            new Zone("motel", Motel, 26f, 16f),
            new Zone("huntercabin", HunterCabin, 12f, 12f),
            new Zone("whitaker", Whitaker, 34f, 22f),
            new Zone("warehouse", Warehouse, 20f, 14f),
            new Zone("ashtown", AshTown, 92f, 30f),
            new Zone("ashgas", AshGas + new Vector2(8f, 0f), 30f, 18f),
            new Zone("ashres", new Vector2(998, 98), 52f, 24f),
            new Zone("ashind", AshIndustrial + new Vector2(8f, -6f), 46f, 24f),
            new Zone("vossestate", VossEstate, 42f, 22f),
            new Zone("hollowcreek", HollowCreek, 34f, 22f),
            new Zone("ashfarma", AshFarmA, 22f, 16f),
            new Zone("ashfarmb", AshFarmB, 22f, 16f),
            new Zone("sawmill", Sawmill, 18f, 14f),
            // phase 2: level lots for the diner and motel at Ashford's east exit, and the tyre shop past the Petro 9
            new Zone("ashleste", new Vector2(1044, 20), 34f, 8f),
            new Zone("borracharia", new Vector2(334, 6), 14f, 10f),
            new Zone("cabanaguarda", new Vector2(420, 290), 7f, 9f),   // the ranger's cabin sat on a slope that came up through its floor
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
            new Location("pass", "Passo do Corvo (Rota 9)", CrowPass, 70f),
            new Location("bridge", "Ponte do Rio Ash", Bridge, 40f),
            new Location("ashford", "Ashford — Centro", AshTown, 95f),
            new Location("ashstation", "Delegacia de Ashford", AshStation, 12f),
            new Location("ashdiner", "Copper Kettle — Bar & Restaurante", AshDiner, 12f),
            new Location("ashgas", "Posto Ashford", AshGas, 26f),
            new Location("ashgarage", "Oficina do Gus", AshGarage, 14f),
            new Location("vossoffice", "Voss Transportes — Escritório", VossOffice, 12f),
            new Location("ashres", "Ashford — Rua Elm", new Vector2(998, 98), 55f),
            new Location("ashind", "Distrito Industrial de Ashford", AshIndustrial, 55f),
            new Location("vossestate", "Propriedade Voss", VossEstate, 55f),
            new Location("hollowcreek", "Fazenda Hollow Creek", HollowCreek, 45f),
            new Location("ashfarms", "Sítios da Estrada do Moinho", Vector2.Lerp(AshFarmA, AshFarmB, 0.5f), 70f),
            new Location("sawmill", "Serraria Abandonada", Sawmill, 30f),
            new Location("ashwoods", "Mata do Rio Ash", new Vector2(860, 240), 80f),
        };

        // ------------------------------------------------------------------ height

        /// <summary>Distance metric to the edge of the world (Blackwood keeps its old square edge on the west, north and south).</summary>
        /// <summary>
        /// South of z -520 the old south wall becomes a band (full mountains at z -480..-560) that falls away to the valley
        /// floor of Vale do Cedro (z -710..-1130), closed again by the new south edge.
        /// </summary>
        public static float EdgeMetric(float x, float z)
        {
            float s = z >= -520f ? Mathf.Abs(z) : Mathf.Max(1040f + z, -z - 800f);
            return Mathf.Max(s, Mathf.Max(-x, x - 800f));
        }

                /// <summary>0 on the Route 9 pass, 1 away from it (only the eastern stretch of the road).</summary>
        static float PassOpen(float x, float z)
        {
            if (x < 300f || x > 760f) return 1f;
            float d = DistanceToRoad(new Vector2(x, z), Roads[0], out _, 9, 16);
            return Ext.SmoothStep01(16f, 95f, d);
        }

        static float Mountains(float x, float z)
        {
            float m = Ext.SmoothStep01(330f, 480f, EdgeMetric(x, z));
            // the ridge between Blackwood and Ashford, with the pass the highway climbs through
            if (x > 300f && x < 700f)
            {
                float r = Ext.SmoothStep01(330f, 480f, x) * (1f - Ext.SmoothStep01(560f, 660f, x));
                // the ridge ends in the south wall: the valley floor beyond it is open
                if (z < -520f) r *= 1f - Ext.SmoothStep01(520f, 680f, -z);
                m = Mathf.Max(m, r * Mathf.Lerp(0.22f, 1f, PassOpen(x, z)));
            }
            if (m <= 0f) return 0f;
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
            // the hill Malcolm Voss built his house on
            float dv = (new Vector2(x, z) - VossEstate).magnitude;
            if (dv < 160f) h += (1f - Ext.SmoothStep01(30f, 150f, dv)) * 13f;
            h += SouthHills(x, z);
            return h;
        }

        /// <summary>Smooth height without mountains (the river keeps its level through the gorges).</summary>
        static float ValleyHeight(float x, float z) => 22f + Noise.Fbm(x * 0.0025f + 10f, z * 0.0025f + 10f, 3) * 7f;

        public static float BaseHeight(float x, float z)
        {
            float h = SmoothHeight(x, z);
            h += Noise.Fbm(x * 0.012f + 3f, z * 0.012f + 7f, 4) * 2.2f;
            h += Noise.Fbm(x * 0.05f, z * 0.05f, 2) * 0.35f;
            // lake bowl
            float dl = Vector2.Distance(new Vector2(x, z), Lake);
            h -= (1f - Ext.SmoothStep01(10f, 48f, dl)) * 7f;
            return PondBowls(x, z, h);
        }

        public static float LakeWaterLevel => SmoothHeight(Lake.x, Lake.y) - 1.6f;

        /// <summary>Terrain height (river bed carved).</summary>
        public static float Height(float x, float z)
        {
            float h = RoadSurface(x, z);
            float rd = DistanceToRiver(new Vector2(x, z), out Vector2 rp);
            if (rd < 24f)
            {
                float bed = ValleyHeight(rp.x, rp.y) - 5f;
                float t = Ext.SmoothStep01(6f, 22f, rd);
                h = Mathf.Min(h, Mathf.Lerp(bed, h, t * t * (3f - 2f * t) * 0.35f + t * 0.65f));
            }
            return CarveCreeks(x, z, h);
        }

        /// <summary>Water surface of the river at its nearest point.</summary>
        public static float RiverLevel(Vector2 p) { DistanceToRiver(p, out Vector2 rp); return ValleyHeight(rp.x, rp.y) - 2.6f; }

        public static float DistanceToRiver(Vector2 p, out Vector2 nearest)
        {
            nearest = p;
            if (p.x < 620f || p.x > 760f) return 999f;
            float best = float.MaxValue;
            for (int i = 0; i < River.Length - 1; i++)
            {
                Vector2 a = River[i], b = River[i + 1], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector2 q = a + ab * t;
                float d = (p - q).sqrMagnitude;
                if (d < best) { best = d; nearest = q; }
            }
            return Mathf.Sqrt(best);
        }

        static Rect[] roadBounds;
        static Rect RoadBounds(int i)
        {
            if (roadBounds == null || roadBounds.Length != Roads.Count)
            {
                var rb = new Rect[Roads.Count];
                for (int k = 0; k < Roads.Count; k++)
                {
                    var pts = Roads[k].pts; Vector2 mn = pts[0], mx = pts[0];
                    foreach (var q in pts) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
                    float pad = Roads[k].canyon ? 175f : Roads[k].width * 0.5f + 12f;
                    rb[k] = Rect.MinMaxRect(mn.x - pad, mn.y - pad, mx.x + pad, mx.y + pad);
                }
                roadBounds = rb;
            }
            return roadBounds[i];
        }
        /// <summary>Box around a road (with the margin its terrain shaping reaches).</summary>
        public static Rect RoadBoundsOf(int i) => RoadBounds(i);

        /// <summary>Height of the ground the road ribbons follow (the terrain before the river is carved: bridges span it).</summary>
        public static float RoadSurface(float x, float z)
        {
            float h = BaseHeight(x, z);
            var p = new Vector2(x, z);
            // roads (none is banked up inside the lake: the trail used to cross it and bury the pier)
            float dry = Ext.SmoothStep01(33f, 44f, Vector2.Distance(p, Lake));
            for (int ri = 0; ri < Roads.Count; ri++)
            {
                var r = Roads[ri];
                if (r.prof != null || !RoadBounds(ri).Contains(p)) continue;
                float d = DistanceToRoad(p, r, out Vector2 np);
                float hw = r.width * 0.5f + 1f;
                if (d < hw + 8f)
                {
                    float t = (1f - Ext.SmoothStep01(hw, hw + 8f, d)) * dry;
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
            // building pads: footprints that sit where two flattened zones meet are levelled to the town's ground
            foreach (var pd in Pads)
            {
                Vector2 q = p - pd.center;
                float ex = Mathf.Max(0f, Mathf.Abs(q.x) - pd.hx), ez = Mathf.Max(0f, Mathf.Abs(q.y) - pd.hz);
                float out_ = Mathf.Sqrt(ex * ex + ez * ez);
                if (out_ < pd.blend)
                {
                    float t = 1f - Ext.SmoothStep01(0f, pd.blend, out_);
                    h = Mathf.Lerp(h, SmoothHeight(AshTown.x, AshTown.y), t);
                }
            }
            // the valley road keeps its designed height through lots and junctions (applied last)
            foreach (var r in ValleyRoads)
            {
                int ri = Roads.IndexOf(r);
                if (RoadBounds(ri).Contains(p)) h = ProfileRoad(h, p, r);
            }
            return h;
        }

        /// <summary>Axis-aligned levelled pad (half extents include a 2 m apron) blended into the ground over <c>blend</c> metres.</summary>
        public struct Pad { public Vector2 center; public float hx, hz, blend; public Pad(Vector2 c, float x, float z, float b) { center = c; hx = x; hz = z; blend = b; } }
        /// <summary>Ashford's police station and inn sit on the edge of the gas station's flattened ground.</summary>
        public static readonly Pad[] Pads =
        {
            new Pad(new Vector2(850f, 34.8f), 10f, 8f, 7f),
            new Pad(new Vector2(852f, 5.2f), 9f, 8f, 6f),
            // Fase 2: the two east houses of Oak Street sit where the town's ground meets Elm Street's
            new Pad(new Vector2(930f, 76f), 7f, 7.5f, 6f),
            new Pad(new Vector2(954f, 76f), 7f, 7.5f, 6f),
        };

        // ------------------------------------------------------------------ queries

        public static float DistanceToRoad(Vector2 p, Road r, out Vector2 nearest) => DistanceToRoad(p, r, out nearest, 0, int.MaxValue);

        public static float DistanceToRoad(Vector2 p, Road r, out Vector2 nearest, int first, int last)
        {
            float best = float.MaxValue; nearest = p;
            for (int i = Mathf.Max(0, first); i < Mathf.Min(r.pts.Length - 1, last); i++)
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
            for (int ri = 0; ri < Roads.Count; ri++)
            {
                var r = Roads[ri];
                var b = RoadBounds(ri);
                if (p.x < b.xMin - 40f || p.x > b.xMax + 40f || p.y < b.yMin - 40f || p.y > b.yMax + 40f) { float far = Mathf.Max(b.xMin - p.x, p.x - b.xMax, b.yMin - p.y, p.y - b.yMax); if (far > best) continue; }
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
            float edge = Ext.SmoothStep01(250f, 340f, EdgeMetric(x, z));
            if (x > 200f && x < 760f) edge = Mathf.Max(edge, Ext.SmoothStep01(250f, 340f, x) * (1f - Ext.SmoothStep01(600f, 690f, x)));
            // Ashford's streets, yards and fields stay open; the woods begin past the houses
            if (x > 760f) north *= Ext.SmoothStep01(150f, 215f, z) * 0.9f + 0.1f * Ext.SmoothStep01(0.6f, 0.85f, n);
            float d = Mathf.Max(north * 0.95f, edge * 0.9f, Ext.SmoothStep01(0.55f, 0.8f, n) * 0.75f);
            if (z < -560f) d = Mathf.Max(d, ValleyWoods(x, z, n));
            // keep clearings
            d *= 1f - ZoneInfluence(p, 12f);
            float dl = Vector2.Distance(p, Lake);
            d *= Ext.SmoothStep01(46f, 60f, dl);
            float road = NearestRoad(p, out _);
            d *= Ext.SmoothStep01(2f, 9f, road);
            // farm fields stay open
            if (x < -150f && x > -320f && z < -120f && z > -300f) d *= 0.15f;
            // river banks
            float rv = DistanceToRiver(p, out _);
            if (rv < 30f) d *= Ext.SmoothStep01(14f, 30f, rv);
            if (z < -560f)
            {
                float ck = DistanceToCreek(p, out _);
                if (ck < 12f) d *= Ext.SmoothStep01(5f, 12f, ck);
                foreach (var pd in Ponds) d *= Ext.SmoothStep01(pd.r + 2f, pd.r + 12f, Vector2.Distance(p, pd.c));
            }
            return Mathf.Clamp01(d);
        }

        public static bool InsideBounds(Vector3 p) => p.x > PlayMinX && p.x < PlayMaxX && p.z > PlayMinZ && p.z < PlayMaxZ;
        public static Vector3 ClampInside(Vector3 p, float margin = 0.5f)
            => new Vector3(Mathf.Clamp(p.x, PlayMinX + margin, PlayMaxX - margin), p.y, Mathf.Clamp(p.z, PlayMinZ + margin, PlayMaxZ - margin));
        /// <summary>True east of the pass, in Ashford's valley.</summary>
        public static bool InAshford(Vector3 p) => p.x > AshfordWest;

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
