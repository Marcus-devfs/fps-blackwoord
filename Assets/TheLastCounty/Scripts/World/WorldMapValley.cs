using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Vale do Cedro: the rural region between Blackwood and Ashford. Route 9's descent from the Crow Pass to the Ash
    /// bridge is closed by slope works (between <see cref="ValleyJ1"/> and <see cref="ValleyJ2"/>), so the traffic between
    /// the towns runs down a canyon into a valley south of both towns, along farms, a crossroads hamlet, creeks and
    /// forest, and climbs back to the bridge. Every mission place keeps its position: the pass, the bridge and the
    /// towns are where they were, and the old south wall of the county now hides the valley behind it.
    /// Blackwood (0,0) to Ashford (905,22) is about 4.5 km of road: 4 to 5 minutes of normal driving.
    /// </summary>
    public static partial class WorldMap
    {
        /// <summary>Route 9 point where the valley road leaves (east of the Crow Pass) and where it comes back (west of the bridge).</summary>
        public static readonly Vector2 ValleyJ1 = new Vector2(578f, 35.37f), ValleyJ2 = new Vector2(650f, 31.6f);
        /// <summary>Slope containment works that close Route 9 between the two junctions.</summary>
        public static readonly Vector2 SlopeWorks = new Vector2(614f, 34.5f);
        public const float ValleyRoadWidth = 8.5f;

        // control points of the valley road (J1 -> canyon -> valley loop -> canyon -> J2); smoothed by Catmull-Rom
        static readonly Vector2[] ValleyCtrl =
        {
            new Vector2(578, 31.2f), new Vector2(572, -10), new Vector2(556, -70), new Vector2(528, -140), new Vector2(490, -215),
            new Vector2(462, -300), new Vector2(446, -390), new Vector2(430, -480), new Vector2(404, -570), new Vector2(370, -650),
            new Vector2(330, -720), new Vector2(230, -770), new Vector2(120, -830), new Vector2(10, -905), new Vector2(-30, -985),
            new Vector2(20, -1045), new Vector2(150, -1085), new Vector2(280, -1060), new Vector2(400, -1030), new Vector2(520, -1062),
            new Vector2(640, -1088), new Vector2(760, -1060), new Vector2(860, -1030), new Vector2(960, -985), new Vector2(1030, -920),
            new Vector2(1050, -840), new Vector2(1000, -772), new Vector2(900, -742), new Vector2(800, -760), new Vector2(720, -745),
            new Vector2(675, -700), new Vector2(665, -610), new Vector2(661, -500), new Vector2(660, -400), new Vector2(654, -290),
            new Vector2(650, -180), new Vector2(648, -90), new Vector2(650, -10), new Vector2(650, 27.4f),
        };

        /// <summary>Centre line of the whole valley road, J1 to J2, every ~10 m, with its arc length and designed height.</summary>
        public static Vector2[] ValleyRoute;
        public static float[] ValleyS, ValleyProf;
        public static float ValleyLength;
        /// <summary>The road sections (in <see cref="Roads"/>) that make up the valley road, in order.</summary>
        public static readonly List<Road> ValleyRoads = new List<Road>();

        public class Creek { public string name; public Vector2[] pts; public Rect bounds; }
        public static readonly List<Creek> Creeks = new List<Creek>();
        /// <summary>Where a creek passes under the valley road: a bridge is built there.</summary>
        public struct Crossing { public Vector2 p, dir; public float s; public string creek; }
        public static readonly List<Crossing> CreekBridges = new List<Crossing>();

        public struct Pond { public Vector2 c; public float r; public string name; public Pond(string n, Vector2 c, float r) { name = n; this.c = c; this.r = r; } }
        public static readonly Pond[] Ponds = { new Pond("Lagoa do Cedro", new Vector2(236f, -905f), 24f) };
        public static float PondLevel(Pond p) => SmoothHeight(p.c.x, p.c.y) - 1.6f;

        /// <summary>A place along the valley road: centre, the road point it faces and the yaw that turns a building's front (-Z) to the road.</summary>
        public class Poi
        {
            public string id, name; public Vector2 pos, roadPt, roadDir; public float s, yaw, radius; public int side;
            public Vector2 Local(float x, float z)
            {
                float r = yaw * Mathf.Deg2Rad;
                // local +X / +Z of a building with this yaw, in world x,z
                Vector2 ax = new Vector2(Mathf.Cos(r), -Mathf.Sin(r)), az = new Vector2(Mathf.Sin(r), Mathf.Cos(r));
                return pos + ax * x + az * z;
            }
        }
        public static readonly List<Poi> Pois = new List<Poi>();
        public static Poi PoiById(string id) { foreach (var p in Pois) if (p.id == id) return p; return null; }
        /// <summary>Open fields (no forest) of the valley farms.</summary>
        static readonly List<Rect> ValleyFields = new List<Rect>();

        static WorldMap() { BuildValley(); }

        // ------------------------------------------------------------------ terrain shape

        /// <summary>Rolling hills of the valley floor (0 north of z -560, so the old county is untouched).</summary>
        static float SouthHills(float x, float z)
        {
            if (z > -560f) return 0f;
            float k = Ext.SmoothStep01(560f, 720f, -z);
            return k * (Noise.Fbm(x * 0.003f + 71f, z * 0.003f + 33f, 2) * 7f + 2.5f);
        }

        /// <summary>Smooth ground without the mountains: what the valley road's canyons are cut down to.</summary>
        public static float FloorHeight(float x, float z)
        {
            float h = 22f + Noise.Fbm(x * 0.0025f + 10f, z * 0.0025f + 10f, 3) * 7f;
            h += Ext.SmoothStep01(140f, 320f, z) * 6f * (0.6f + 0.4f * Mathf.Sin(x * 0.01f));
            h += SouthHills(x, z);
            return h;
        }

        /// <summary>Extra forest of the valley: dense woods to the east and west, wooded knolls between the fields.</summary>
        static float ValleyWoods(float x, float z, float n)
        {
            if (z > -560f) return 0f;
            float k = Ext.SmoothStep01(560f, 700f, -z);
            float east = Ext.SmoothStep01(920f, 1010f, x) * 0.95f;
            float west = (1f - Ext.SmoothStep01(-60f, 30f, x)) * 0.85f;
            float knolls = Ext.SmoothStep01(0.48f, 0.68f, n) * 0.85f;
            float d = Mathf.Max(east, west, knolls) * k;
            foreach (var f in ValleyFields) if (f.Contains(new Vector2(x, z))) { d *= 0.1f; break; }
            return d;
        }

        // ------------------------------------------------------------------ creeks and ponds

        public static float DistanceToCreek(Vector2 p, out Vector2 nearest)
        {
            nearest = p; float best = float.MaxValue;
            foreach (var c in Creeks)
            {
                if (!c.bounds.Contains(p)) continue;
                for (int i = 0; i < c.pts.Length - 1; i++)
                {
                    Vector2 a = c.pts[i], ab = c.pts[i + 1] - a;
                    float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                    Vector2 q = a + ab * t;
                    float d = (p - q).sqrMagnitude;
                    if (d < best) { best = d; nearest = q; }
                }
            }
            return best == float.MaxValue ? 999f : Mathf.Sqrt(best);
        }

        /// <summary>Creek bed under a creek point (the water runs 0.6 m above it).</summary>
        public static float CreekBed(Vector2 q) => FloorHeight(q.x, q.y) - 2.6f;
        public static float CreekLevel(Vector2 q) => CreekBed(q) + 0.6f;

        static float CarveCreeks(float x, float z, float h)
        {
            if (z > -560f || Creeks.Count == 0) return h;
            float d = DistanceToCreek(new Vector2(x, z), out Vector2 q);
            if (d >= 9f) return h;
            float bed = CreekBed(q);
            float t = Ext.SmoothStep01(1.5f, 8.5f, d);
            return Mathf.Min(h, Mathf.Lerp(bed, h, t));
        }

        static float PondBowls(float x, float z, float h)
        {
            if (z > -560f) return h;
            foreach (var pd in Ponds)
            {
                float d = Vector2.Distance(new Vector2(x, z), pd.c);
                if (d < pd.r + 6f) h -= (1f - Ext.SmoothStep01(pd.r * 0.2f, pd.r + 6f, d)) * 5f;
            }
            return h;
        }

        // ------------------------------------------------------------------ the profile roads

        public static float DistanceToRoad(Vector2 p, Road r, out Vector2 nearest, out int seg, out float tt)
        {
            float best = float.MaxValue; nearest = p; seg = 0; tt = 0f;
            for (int i = 0; i < r.pts.Length - 1; i++)
            {
                Vector2 a = r.pts[i], ab = r.pts[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                Vector2 q = a + ab * t;
                float d = (p - q).sqrMagnitude;
                if (d < best) { best = d; nearest = q; seg = i; tt = t; }
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>Road with a designed height: fills and cuts to it, and (canyon sections) cuts the mountains back.</summary>
        static float ProfileRoad(float h, Vector2 p, Road r)
        {
            float d = DistanceToRoad(p, r, out _, out int seg, out float tt);
            float hw = r.width * 0.5f + 1f;
            float target = Mathf.Lerp(r.prof[seg], r.prof[seg + 1], tt);
            if (d < hw + 8f)
            {
                float t = 1f - Ext.SmoothStep01(hw, hw + 8f, d);
                h = Mathf.Lerp(h, target, t);
            }
            if (r.canyon) h = Mathf.Min(h, target + Mathf.Max(0f, d - hw - 4f) * 0.85f);
            return h;
        }

        /// <summary>Height of the valley road's centre line at arc length s (J1 = 0).</summary>
        public static float ValleyHeightAt(float s)
        {
            int i = ValleyIndex(s);
            float u = Mathf.InverseLerp(ValleyS[i], ValleyS[i + 1], s);
            return Mathf.Lerp(ValleyProf[i], ValleyProf[i + 1], u);
        }

        static int ValleyIndex(float s)
        {
            int lo = 0, hi = ValleyS.Length - 2;
            s = Mathf.Clamp(s, 0f, ValleyLength);
            while (lo < hi) { int mid = (lo + hi + 1) / 2; if (ValleyS[mid] <= s) lo = mid; else hi = mid - 1; }
            return lo;
        }

        /// <summary>Point and direction of the valley road at arc length s.</summary>
        public static Vector2 ValleyPoint(float s, out Vector2 dir)
        {
            int i = ValleyIndex(s);
            float u = Mathf.InverseLerp(ValleyS[i], ValleyS[i + 1], s);
            dir = (ValleyRoute[i + 1] - ValleyRoute[i]).normalized;
            return Vector2.Lerp(ValleyRoute[i], ValleyRoute[i + 1], u);
        }

        /// <summary>Arc length of the valley road point nearest to p, and the distance to it.</summary>
        public static float ValleyNearest(Vector2 p, out float s)
        {
            float best = float.MaxValue; s = 0f;
            for (int i = 0; i < ValleyRoute.Length - 1; i++)
            {
                Vector2 a = ValleyRoute[i], ab = ValleyRoute[i + 1] - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / ab.sqrMagnitude);
                float d = (p - (a + ab * t)).sqrMagnitude;
                if (d < best) { best = d; s = Mathf.Lerp(ValleyS[i], ValleyS[i + 1], t); }
            }
            return Mathf.Sqrt(best);
        }

        /// <summary>True in the valley and its canyons (the rural region), false in the old county.</summary>
        public static bool InValley(Vector3 p) => p.z < CoreMinZ - 10f || (p.x > 300f && p.x < 680f && ValleyNearest(new Vector2(p.x, p.z), out _) < 160f && p.z < 20f);

        // ------------------------------------------------------------------ construction

        static List<Vector2> CatmullRom(Vector2[] c, float step)
        {
            var o = new List<Vector2>();
            for (int i = 0; i < c.Length - 1; i++)
            {
                Vector2 p0 = i > 0 ? c[i - 1] : 2f * c[0] - c[1];
                Vector2 p3 = i + 2 < c.Length ? c[i + 2] : 2f * c[c.Length - 1] - c[c.Length - 2];
                Vector2 p1 = c[i], p2 = c[i + 1];
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(p1, p2) / step));
                for (int k = 0; k < n; k++)
                {
                    float t = k / (float)n, t2 = t * t, t3 = t2 * t;
                    o.Add(0.5f * (2f * p1 + (-p0 + p2) * t + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2 + (-p0 + 3f * p1 - 3f * p2 + p3) * t3));
                }
            }
            o.Add(c[c.Length - 1]);
            return o;
        }

        static void BuildValley()
        {
            // ---- the route and its designed height
            var pts = CatmullRom(ValleyCtrl, 10f);
            int n = pts.Count;
            ValleyRoute = pts.ToArray();
            ValleyS = new float[n];
            for (int i = 1; i < n; i++) ValleyS[i] = ValleyS[i - 1] + Vector2.Distance(pts[i - 1], pts[i]);
            ValleyLength = ValleyS[n - 1];
            DistanceToRoad(pts[0], Roads[0], out Vector2 ja);
            DistanceToRoad(pts[n - 1], Roads[0], out Vector2 jb);
            float hA = SmoothHeight(ja.x, ja.y), hB = SmoothHeight(jb.x, jb.y);
            float fA = FloorHeight(pts[0].x, pts[0].y), fB = FloorHeight(pts[n - 1].x, pts[n - 1].y);
            float lA = Mathf.Max(120f, Mathf.Abs(hA - fA) * 1.5f / 0.075f), lB = Mathf.Max(120f, Mathf.Abs(hB - fB) * 1.5f / 0.075f);
            var prof = new float[n];
            for (int i = 0; i < n; i++)
            {
                float s = ValleyS[i];
                prof[i] = FloorHeight(pts[i].x, pts[i].y)
                    + (hA - fA) * (1f - Ext.SmoothStep01(0f, lA, s))
                    + (hB - fB) * (1f - Ext.SmoothStep01(0f, lB, ValleyLength - s));
            }
            // smooth (about 60 m window), keep grades under 8%, pin the junctions to Route 9
            for (int pass = 0; pass < 3; pass++)
            {
                var sm = (float[])prof.Clone();
                for (int i = 1; i < n - 1; i++)
                {
                    float sum = 0f; int c = 0;
                    for (int k = -3; k <= 3; k++) { int j = Mathf.Clamp(i + k, 0, n - 1); sum += prof[j]; c++; }
                    sm[i] = sum / c;
                }
                sm[0] = hA; sm[n - 1] = hB;
                prof = sm;
            }
            for (int i = 1; i < n; i++) { float g = 0.08f * (ValleyS[i] - ValleyS[i - 1]); prof[i] = Mathf.Clamp(prof[i], prof[i - 1] - g, prof[i - 1] + g); }
            for (int i = n - 2; i >= 0; i--) { float g = 0.08f * (ValleyS[i + 1] - ValleyS[i]); prof[i] = Mathf.Clamp(prof[i], prof[i + 1] - g, prof[i + 1] + g); }
            prof[0] = hA; prof[n - 1] = hB;
            ValleyProf = prof;

            // ---- road sections (separate bounds keep the terrain queries cheap)
            const int perSection = 40;
            int idx = 0, part = 1;
            while (idx < n - 1)
            {
                int end = Mathf.Min(n - 1, idx + perSection);
                if (n - 1 - end < 8) end = n - 1;
                int cnt = end - idx + 1;
                var sp = new Vector2[cnt]; var sh = new float[cnt];
                bool canyon = false;
                for (int k = 0; k < cnt; k++)
                {
                    sp[k] = pts[idx + k]; sh[k] = prof[idx + k];
                    // the descents through the old south wall and the Crow ridge
                    if (sp[k].y > -735f) canyon = true;
                }
                var road = new Road("Estrada do Vale", ValleyRoadWidth, true, sp) { prof = sh, canyon = canyon, lift = 0.03f };
                Roads.Add(road);
                ValleyRoads.Add(road);
                idx = end; part++;
            }

            // ---- creeks: from the south mountains to the pond; from the east forest up into the north wall
            AddCreek("Riacho Fundo", new Vector2(-70, -1195), new Vector2(-10, -1140), new Vector2(40, -1100), new Vector2(84, -1062),
                new Vector2(130, -1010), new Vector2(170, -962), new Vector2(214, -925), new Vector2(232, -908));
            AddCreek("Córrego do Cedro", new Vector2(1195, -985), new Vector2(1140, -930), new Vector2(1090, -892), new Vector2(1040, -880),
                new Vector2(990, -862), new Vector2(940, -826), new Vector2(880, -786), new Vector2(856, -748), new Vector2(850, -705),
                new Vector2(842, -650), new Vector2(838, -600));
            foreach (var c in Creeks)
                for (int i = 0; i < c.pts.Length - 1; i++)
                    for (int k = 0; k < n - 1; k++)
                        if (SegCross(c.pts[i], c.pts[i + 1], pts[k], pts[k + 1], out float u))
                            CreekBridges.Add(new Crossing { p = Vector2.Lerp(pts[k], pts[k + 1], u), dir = (pts[k + 1] - pts[k]).normalized, s = Mathf.Lerp(ValleyS[k], ValleyS[k + 1], u), creek = c.name });

            // ---- places along the road (side +1: left of the J1 -> J2 direction)
            AddPoi("mirante", "Mirante do Vale do Cedro", new Vector2(300, -735), 1, 26f, 17f);
            AddPoi("miller", "Fazenda Miller", new Vector2(120, -830), -1, 62f, 30f);
            AddPoi("casa_oeste", "Casa Oeste do Vale", new Vector2(-30, -985), -1, 34f, 12f);
            AddPoi("posto", "Posto Cedro", new Vector2(390, -1033), 1, 26f, 20f);
            AddPoi("loja", "Mercadinho Cedro (conveniência)", new Vector2(432, -1041), -1, 25f, 15f);
            AddPoi("diner", "Lanchonete Encruzilhada", new Vector2(540, -1067), 1, 26f, 18f);
            AddPoi("oficina", "Oficina Rural do Dutch", new Vector2(655, -1087), -1, 26f, 17f);
            AddPoi("casa_sul", "Casa Haskell", new Vector2(478, -1050), -1, 70f, 12f);
            AddPoi("dawson", "Fazenda Dawson", new Vector2(860, -1030), 1, 64f, 30f);
            AddPoi("cabana", "Cabana do Hollis Velho", new Vector2(1030, -920), -1, 92f, 11f);
            AddPoi("caminhoes", "Parada de Caminhões do Vale", new Vector2(790, -760), 1, 34f, 28f);
            AddPoi("prainha", "Prainha do Rio Ash", new Vector2(650, -180), -1, 15f, 8f);
            AddPoi("lagoa", "Lagoa do Cedro", Ponds[0].c, 0, 0f, 26f);

            // side roads: farm drives, the trail into the east woods, the drive down to the Haskell house
            var miller = PoiById("miller"); var dawson = PoiById("dawson"); var cab = PoiById("cabana"); var cs = PoiById("casa_sul"); var cw = PoiById("casa_oeste");
            Roads.Add(new Road("Entrada da Fazenda Miller", 5f, false, miller.roadPt, Vector2.Lerp(miller.roadPt, miller.pos, 0.55f), miller.Local(0f, -16f)));
            Roads.Add(new Road("Entrada da Fazenda Dawson", 5f, false, dawson.roadPt, Vector2.Lerp(dawson.roadPt, dawson.pos, 0.55f), dawson.Local(0f, -16f)));
            Roads.Add(new Road("Trilha da Mata do Cedro", 4.2f, false, cab.roadPt, Vector2.Lerp(cab.roadPt, cab.pos, 0.4f) + new Vector2(0f, -10f), Vector2.Lerp(cab.roadPt, cab.pos, 0.75f), cab.Local(0f, -9f)));
            Roads.Add(new Road("Entrada da Casa Haskell", 4.2f, false, cs.roadPt, Vector2.Lerp(cs.roadPt, cs.pos, 0.5f) + new Vector2(6f, 0f), cs.Local(0f, -8f)));
            Roads.Add(new Road("Entrada da Casa Oeste", 4.2f, false, cw.roadPt, cw.Local(0f, -8f)));

            // flattened lots
            foreach (var p in Pois)
                if (p.id != "lagoa" && p.id != "prainha") Zones.Add(new Zone("vale_" + p.id, p.pos, p.radius, p.id == "miller" || p.id == "dawson" ? 22f : 14f));
            ValleyFields.Add(Rect.MinMaxRect(miller.pos.x - 70f, miller.pos.y - 40f, miller.pos.x + 60f, miller.pos.y + 25f));
            ValleyFields.Add(Rect.MinMaxRect(dawson.pos.x - 70f, dawson.pos.y - 30f, dawson.pos.x + 70f, dawson.pos.y + 45f));

            // names on the HUD
            Locations.Add(new Location("vale", "Vale do Cedro", new Vector2(480f, -930f), 420f));
            Locations.Add(new Location("vale_canyon_w", "Garganta do Corvo (Estrada do Vale)", new Vector2(480f, -330f), 190f));
            Locations.Add(new Location("vale_canyon_e", "Subida do Rio Ash (Estrada do Vale)", new Vector2(660f, -480f), 150f));
            Locations.Add(new Location("slopeworks", "Rota 9 — obras de contenção", SlopeWorks, 30f));
            foreach (var p in Pois) Locations.Add(new Location("vale_" + p.id, p.name, p.pos, Mathf.Max(18f, p.radius + 8f)));
            // Living County 2.0: the dirt roads to the organisation's hideouts
            LivingMap.Extend();
        }

        static void AddCreek(string name, params Vector2[] pts)
        {
            Vector2 mn = pts[0], mx = pts[0];
            foreach (var q in pts) { mn = Vector2.Min(mn, q); mx = Vector2.Max(mx, q); }
            Creeks.Add(new Creek { name = name, pts = pts, bounds = Rect.MinMaxRect(mn.x - 12f, mn.y - 12f, mx.x + 12f, mx.y + 12f) });
        }

        static void AddPoi(string id, string name, Vector2 anchor, int side, float setback, float radius)
        {
            ValleyNearest(anchor, out float s);
            Vector2 rp = ValleyPoint(s, out Vector2 dir);
            Vector2 left = new Vector2(-dir.y, dir.x);
            var p = new Poi { id = id, name = name, s = s, side = side, roadPt = rp, roadDir = dir, radius = radius };
            if (side == 0) { p.pos = anchor; p.yaw = 0f; }
            else
            {
                p.pos = rp + left * side * setback;
                Vector2 f = (rp - p.pos).normalized;   // from the place to the road
                p.yaw = Mathf.Atan2(-f.x, -f.y) * Mathf.Rad2Deg;
            }
            Pois.Add(p);
        }

        static bool SegCross(Vector2 a, Vector2 b, Vector2 c, Vector2 d, out float u)
        {
            u = 0f;
            Vector2 r = b - a, s = d - c;
            float den = r.x * s.y - r.y * s.x;
            if (Mathf.Abs(den) < 1e-6f) return false;
            Vector2 ca = c - a;
            float t = (ca.x * s.y - ca.y * s.x) / den;
            u = (ca.x * r.y - ca.y * r.x) / den;
            return t >= 0f && t <= 1f && u >= 0f && u < 1f;
        }
    }
}
