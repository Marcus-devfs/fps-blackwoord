using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Builds the Vale do Cedro (see <see cref="WorldMap"/>, WorldMapValley.cs): the slope works that close Route 9's
    /// descent, the creeks, pond and bridges, the signs and reflector posts of the valley road, and the roadside places:
    /// a lookout, two farms, isolated houses, a crossroads hamlet (fuel, convenience store, diner, mechanic), a truck stop,
    /// a cabin in the woods and a picnic spot on the Ash. Places keep the spots future people will use (counter, pumps,
    /// tables, parking) in <see cref="WorldRefs.valleySpots"/>. Rural stretches stay dark: only the places are lit.
    /// </summary>
    public partial class WorldBuilder
    {
        static Vector3 VG(Vector2 p, float y = 0f) => WorldMap.Ground(p, y);
        static float Heading(Vector2 d) => Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;

        void BuildValleyRegion()
        {
            var parent = root.NewChild("ValeDoCedro");
            Refs.valleyRoot = parent;
            int lightsBefore = Props.NightLights.Count;
            var doors = new List<DoorInteractable>();
            SlopeWorks(parent);
            ValleyWater(parent);
            ValleyBridges(parent);
            ValleySigns(parent);
            foreach (var poi in WorldMap.Pois)
            {
                var pr = parent.NewChild("Vale_" + poi.id);
                Refs.valleyPoiRoots.Add(pr);
                try { BuildPoi(poi, pr, doors); }
                catch (System.Exception e) { Debug.LogError("[Vale] " + poi.id + ": " + e); }
            }
            for (int i = lightsBefore; i < Props.NightLights.Count; i++) Refs.valleyLights.Add(Props.NightLights[i]);
            Debug.Log("[Vale] estrada " + WorldMap.ValleyLength.ToString("0") + " m em " + WorldMap.ValleyRoads.Count + " trechos, " + WorldMap.CreekBridges.Count
                + " pontes, " + WorldMap.Pois.Count + " locais, " + Refs.valleyBuildings.Count + " construções, " + Refs.valleyLights.Count + " luzes");
        }

        // ------------------------------------------------------------------ Route 9: slope works between the junctions

        void SlopeWorks(Transform parent)
        {
            var r9 = WorldMap.Roads[0];
            Vector2 c = WorldMap.SlopeWorks;
            WorldMap.DistanceToRoad(c, r9, out Vector2 np, out int seg, out _);
            Vector2 dir = (r9.pts[seg + 1] - r9.pts[seg]).normalized;
            float yaw = Heading(dir);
            var k = Props.Standalone("ObrasDeContencao", parent, c, yaw);
            Refs.slopeWorks = k.root;
            var dirt = Mats.Named("slide_dirt") ?? Mats.Register("slide_dirt", Mats.Lit(new Color(0.42f, 0.33f, 0.24f), ProceduralTextures.TerrainDirt(31), 0.85f, 0.05f));
            var rock = Mats.Named("slide_rock") ?? Mats.Register("slide_rock", Mats.Lit(new Color(0.5f, 0.49f, 0.46f), ProceduralTextures.TerrainRock(32), 0.6f, 0.1f));
            var stripe = Mats.Named("stripe") ?? Mats.Register("stripe", Mats.Lit(new Color(0.85f, 0.55f, 0.1f), null, 1f, 0.3f));
            var yellow = Mats.Named("machine_yellow") ?? Mats.Register("machine_yellow", Mats.Lit(new Color(0.85f, 0.62f, 0.08f), null, 0.5f, 0.3f));
            var rng = new Rng(611);
            // the slide: a dirt mound across the road and up both slopes, boulders on it
            for (int i = -8; i <= 8; i++)
            {
                float x = i * 5.5f, h = 4.6f - Mathf.Abs(i) * 0.12f;
                Vector3 g = k.root.InverseTransformPoint(VG(c + new Vector2(dir.y, -dir.x) * x));
                k.Box(dirt, new Vector3(x, g.y + h * 0.35f, rng.Range(-1.5f, 1.5f)), new Vector3(6.5f, h, 9f + rng.Range(0f, 3f)), false, rng.Range(-8f, 8f), rng.Range(-6f, 6f), rng.Range(-6f, 6f));
                for (int b = 0; b < 2; b++)
                {
                    float s = rng.Range(1.4f, 3.2f);
                    k.Box(rock, new Vector3(x + rng.Range(-2f, 2f), g.y + h * 0.7f + s * 0.3f, rng.Range(-3f, 3f)), new Vector3(s, s * 0.8f, s * 1.1f), false, rng.Range(0f, 90f), rng.Range(-20f, 20f), rng.Range(-20f, 20f));
                }
            }
            // one solid wall under the mound: no vehicle climbs it, from either side, on or off the road
            k.Collider(new Vector3(0f, 1.5f, 0f), new Vector3(96f, 9f, 8f), Quaternion.identity, Surface.Dirt);
            // concrete barriers, lights and signs on both approaches
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * 9.5f;
                for (int i = -2; i <= 2; i++)
                {
                    Vector3 g = k.root.InverseTransformPoint(VG(c + dir * z + new Vector2(dir.y, -dir.x) * (i * 2.1f)));
                    k.Box(WM.Concrete, new Vector3(i * 2.1f, g.y + 0.42f, z), new Vector3(2f, 0.84f, 0.55f));
                    k.Box(stripe, new Vector3(i * 2.1f, g.y + 0.6f, z - side * 0.29f), new Vector3(1.6f, 0.18f, 0.02f), false);
                }
                Vector3 gs = k.root.InverseTransformPoint(VG(c + dir * (z + side * 1.2f)));
                var signRot = k.root.rotation * Quaternion.Euler(0f, side < 0f ? 0f : 180f, 0f);
                Props.SignText(k.root, k.World(new Vector3(0f, gs.y + 2.2f, z + side * 1.2f)), signRot,
                    "ROTA 9 INTERDITADA\nOBRAS DE CONTENÇÃO DA ENCOSTA\nDESVIO PELA ESTRADA DO VALE", 4.6f, 1.5f, 30, new Color(0.1f, 0.08f, 0.05f), stripe);
                k.Box(WM.Metal, new Vector3(-1.9f, gs.y + 1.2f, z + side * 1.25f), new Vector3(0.1f, 2.4f, 0.1f));
                k.Box(WM.Metal, new Vector3(1.9f, gs.y + 1.2f, z + side * 1.25f), new Vector3(0.1f, 2.4f, 0.1f));
                // amber beacons (blink at night)
                foreach (float bx in new[] { -4.4f, 4.4f })
                {
                    var lamp = Prim.Part(k.root, PrimitiveType.Cube, new Vector3(bx, gs.y + 1.15f, z), new Vector3(0.22f, 0.22f, 0.22f), WM.Neon, null, "beacon", false);
                    var lgo = new GameObject("BeaconLight"); lgo.transform.SetParent(lamp.transform.parent, false);
                    lgo.transform.localPosition = new Vector3(bx, gs.y + 1.5f, z - side * 0.4f);
                    var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.62f, 0.15f); l.range = 9f; l.intensity = 14f; l.shadows = LightShadows.None;
                    var bl = lgo.AddComponent<WorksBeacon>(); bl.glow = lamp.GetComponent<Renderer>(); bl.phase = bx > 0 ? 0.5f : 0f;
                    Props.NightLights.Add(l);
                }
                // cones
                for (int i = 0; i < 6; i++)
                {
                    float x = -5f + i * 2f;
                    Vector3 g = k.root.InverseTransformPoint(VG(c + dir * (z + side * 4f) + new Vector2(dir.y, -dir.x) * x));
                    k.mb.Cylinder(stripe, new Vector3(x, g.y, z + side * 4f), 0.7f, 0.2f, 0.03f, 8, true);
                }
            }
            // a parked excavator on the east side, a containment net on the north slope
            {
                Vector3 g = k.root.InverseTransformPoint(VG(c + dir * 14f + new Vector2(dir.y, -dir.x) * 7f));
                k.Box(yellow, new Vector3(7f, g.y + 1.6f, 14f), new Vector3(2.6f, 1.4f, 3.2f));
                k.Box(WM.Black, new Vector3(7f, g.y + 0.45f, 14f), new Vector3(3.0f, 0.9f, 4.2f));
                k.Box(WM.Glass, new Vector3(6.2f, g.y + 2.7f, 14.8f), new Vector3(1f, 1f, 1.2f), false);
                k.Box(yellow, new Vector3(7.6f, g.y + 3.2f, 11.6f), new Vector3(0.45f, 0.45f, 4.2f), false, 0f, -35f);
                k.Box(yellow, new Vector3(7.6f, g.y + 2.6f, 9.4f), new Vector3(0.4f, 0.4f, 2.8f), false, 0f, 50f);
                k.Box(WM.Metal, new Vector3(7.6f, g.y + 1.1f, 8.6f), new Vector3(1.2f, 0.8f, 0.9f), false);
            }
            k.Finish();
            Vegetation.I?.NoVegetation.Add(new Rect(c.x - 20f, c.y - 50f, 40f, 100f));
        }

        // ------------------------------------------------------------------ water

        void ValleyWater(Transform parent)
        {
            var mb = new MeshBuilder();
            foreach (var cr in WorldMap.Creeks)
            {
                var samples = new List<Vector2>();
                for (int i = 0; i < cr.pts.Length - 1; i++)
                {
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(cr.pts[i], cr.pts[i + 1]) / 5f));
                    for (int s = 0; s < n; s++) samples.Add(Vector2.Lerp(cr.pts[i], cr.pts[i + 1], s / (float)n));
                }
                samples.Add(cr.pts[cr.pts.Length - 1]);
                for (int i = 0; i < samples.Count - 1; i++)
                {
                    Vector2 a = samples[i], b = samples[i + 1];
                    Vector2 perp = new Vector2(-(b - a).normalized.y, (b - a).normalized.x) * 4.2f;
                    float la = WorldMap.CreekLevel(a), lb = WorldMap.CreekLevel(b);
                    mb.Quad(WM.Water, new Vector3(a.x - perp.x, la, a.y - perp.y), new Vector3(a.x + perp.x, la, a.y + perp.y),
                        new Vector3(b.x + perp.x, lb, b.y + perp.y), new Vector3(b.x - perp.x, lb, b.y - perp.y),
                        new Vector2(0, i), new Vector2(1, i), new Vector2(1, i + 1), new Vector2(0, i + 1));
                }
            }
            foreach (var pd in WorldMap.Ponds)
            {
                float level = WorldMap.PondLevel(pd);
                Vector3 c = new Vector3(pd.c.x, level, pd.c.y);
                const int seg = 40;
                for (int i = 0; i < seg; i++)
                {
                    float a0 = i / (float)seg * Mathf.PI * 2f, a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                    mb.Triangle(WM.Water, c, c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * (pd.r + 2f), c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * (pd.r + 2f), false);
                }
            }
            if (!mb.IsEmpty) mb.BuildObject("AguaDoVale", parent, false);
        }

        void ValleyBridges(Transform parent)
        {
            foreach (var x in WorldMap.CreekBridges)
            {
                var bk = new Kit("Ponte_" + x.creek, parent, Vector3.zero, 0f);
                bk.surface = Surface.Concrete;
                float hw = WorldMap.ValleyRoadWidth * 0.5f + 0.45f;
                const int segs = 8; const float half = 12f;
                for (int s = 0; s < segs; s++)
                {
                    Vector2 pa = WorldMap.ValleyPoint(x.s - half + 2f * half * s / segs, out _);
                    Vector2 pb = WorldMap.ValleyPoint(x.s - half + 2f * half * (s + 1) / segs, out _);
                    Vector2 dir = (pb - pa).normalized, perp = new Vector2(-dir.y, dir.x);
                    float ya = WorldMap.RoadSurface(pa.x, pa.y) + 0.12f, yb = WorldMap.RoadSurface(pb.x, pb.y) + 0.12f;
                    Vector2 mid = (pa + pb) * 0.5f; float ym = (ya + yb) * 0.5f, len = Vector2.Distance(pa, pb) + 0.05f;
                    float yaw = Heading(dir), pitch = -Mathf.Atan2(yb - ya, len) * Mathf.Rad2Deg;
                    foreach (float side in new[] { -1f, 1f })
                    {
                        Vector2 o = mid + perp * hw * side;
                        bk.Box(WM.Concrete, new Vector3(o.x, ym + 0.4f, o.y), new Vector3(0.35f, 0.8f, len), true, yaw, pitch);
                        bk.Box(WM.Metal, new Vector3(o.x, ym + 0.95f, o.y), new Vector3(0.1f, 0.1f, len), false, yaw, pitch);
                    }
                    bk.Box(WM.ConcreteDark, new Vector3(mid.x, ym - 0.75f, mid.y), new Vector3(hw * 2f + 0.4f, 1.1f, len), false, yaw, pitch);
                    // the drivable deck over the carved creek (the ribbon's mesh collider does not hold wheels from above)
                    var deck = new GameObject("PonteTabuleiro");
                    deck.transform.SetParent(bk.root, false);
                    deck.transform.SetPositionAndRotation(new Vector3(mid.x, ym - 0.12f - 0.5f, mid.y), Quaternion.Euler(pitch, yaw, 0f));
                    deck.AddComponent<BoxCollider>().size = new Vector3(hw * 2f + 0.4f, 1f, len + 0.3f);
                    deck.AddComponent<SurfaceTag>().surface = Surface.Asphalt;
                }
                foreach (float e in new[] { -half + 1.5f, half - 1.5f })
                {
                    Vector2 p = WorldMap.ValleyPoint(x.s + e, out Vector2 d);
                    float top = WorldMap.RoadSurface(p.x, p.y) - 1.2f, bottom = WorldMap.Height(p.x, p.y) - 1.2f;
                    if (top - bottom > 0.3f) bk.Box(WM.ConcreteDark, new Vector3(p.x, (top + bottom) * 0.5f, p.y), new Vector3(hw * 2f, top - bottom, 1.4f), true, Heading(d));
                }
                bk.Finish();
                Vector2 sp = WorldMap.ValleyPoint(x.s - half - 14f, out Vector2 sd);
                Props.RoadSign(parent, sp + new Vector2(sd.y, -sd.x) * (WorldMap.ValleyRoadWidth * 0.5f + 2.2f), Heading(sd), x.creek.ToUpperInvariant());
                Vector2 sp2 = WorldMap.ValleyPoint(x.s + half + 14f, out Vector2 sd2);
                Props.RoadSign(parent, sp2 - new Vector2(sd2.y, -sd2.x) * (WorldMap.ValleyRoadWidth * 0.5f + 2.2f), Heading(-sd2), x.creek.ToUpperInvariant());
            }
        }

        // ------------------------------------------------------------------ signs, posts, lamps of the road

        /// <summary>Sign on the right-hand shoulder for drivers going in the route direction (dirSign +1: J1 -> J2).</summary>
        void ValleySign(Transform parent, float s, int dirSign, string text)
        {
            Vector2 p = WorldMap.ValleyPoint(s, out Vector2 d);
            Vector2 travel = d * dirSign;
            Vector2 right = new Vector2(travel.y, -travel.x);
            Props.RoadSign(parent, p + right * (WorldMap.ValleyRoadWidth * 0.5f + 2.4f), Heading(travel), text);
        }

        void ValleySigns(Transform parent)
        {
            float L = WorldMap.ValleyLength;
            string km(float m) => (m / 1000f).ToString("0.0").Replace('.', ',') + " km";
            float toAsh = L + Vector2.Distance(WorldMap.ValleyJ2, WorldMap.AshTown);
            float toBw = L + Vector2.Distance(WorldMap.ValleyJ1, WorldMap.Town) + 20f;
            // Route 9: the detour at both junctions
            Props.RoadSign(parent, WorldMap.ValleyJ1 + new Vector2(-22f, -7.5f), 90f, "DESVIO →\nESTRADA DO VALE\nASHFORD " + km(toAsh));
            Props.RoadSign(parent, WorldMap.ValleyJ2 + new Vector2(22f, 7.5f), -90f, "← DESVIO\nESTRADA DO VALE\nBLACKWOOD " + km(toBw));
            Props.StreetLamp(parent, WorldMap.ValleyJ2 + new Vector2(10f, -8f), 0f);
            // valley road: names, places ahead, speed limits, curves
            ValleySign(parent, 45f, 1, "ESTRADA DO VALE\nVALE DO CEDRO " + km(780f));
            ValleySign(parent, L - 45f, -1, "ESTRADA DO VALE\nVALE DO CEDRO " + km(700f));
            ValleySign(parent, 90f, 1, "VELOCIDADE MÁXIMA\n50 km/h — SERRA");
            ValleySign(parent, L - 90f, -1, "VELOCIDADE MÁXIMA\n50 km/h — SERRA");
            float sMir = WorldMap.PoiById("mirante").s, sAsh = WorldMap.PoiById("caminhoes").s;
            ValleySign(parent, sMir + 90f, 1, "VELOCIDADE MÁXIMA\n80 km/h");
            ValleySign(parent, sAsh + 140f, -1, "VELOCIDADE MÁXIMA\n80 km/h");
            ValleySign(parent, sMir + 160f, 1, "FAZENDA MILLER 300 m\nPOSTO CEDRO " + km(WorldMap.PoiById("posto").s - sMir - 160f));
            ValleySign(parent, WorldMap.PoiById("posto").s - 260f, 1, "ENCRUZILHADA DO CEDRO\nPOSTO · MERCADINHO · LANCHONETE · OFICINA");
            ValleySign(parent, WorldMap.PoiById("oficina").s + 220f, -1, "ENCRUZILHADA DO CEDRO\nOFICINA · LANCHONETE · MERCADINHO · POSTO");
            ValleySign(parent, sAsh + 260f, -1, "PARADA DE CAMINHÕES 250 m\nASHFORD " + km(L - sAsh + 260f));
            ValleySign(parent, sAsh - 300f, 1, "PARADA DE CAMINHÕES 300 m\nASHFORD " + km(L - sAsh + 300f + 255f));
            // curve warnings 70 m before the sharp bends, both ways
            var R = WorldMap.ValleyRoute; var S = WorldMap.ValleyS;
            float lastCurve = -999f;
            for (int i = 2; i < R.Length - 2; i++)
            {
                Vector2 a = (R[i] - R[i - 2]).normalized, b = (R[i + 2] - R[i]).normalized;
                float turn = Vector2.Angle(a, b), arc = S[i + 2] - S[i - 2];
                float radius = arc / Mathf.Max(0.001f, turn * Mathf.Deg2Rad);
                if (radius > 85f || S[i] - lastCurve < 160f || S[i] < 140f || S[i] > WorldMap.ValleyLength - 140f) continue;
                lastCurve = S[i];
                float cross = a.x * b.y - a.y * b.x;   // > 0: turns left in the route direction
                ValleySign(parent, S[i] - 75f, 1, cross > 0f ? "CURVA ACENTUADA\n← À ESQUERDA" : "CURVA ACENTUADA\nÀ DIREITA →");
                ValleySign(parent, S[i] + 75f, -1, cross > 0f ? "CURVA ACENTUADA\nÀ DIREITA →" : "CURVA ACENTUADA\n← À ESQUERDA");
            }
            // reflector posts on both shoulders (closer on bends and in the canyons), guard rail along the Ash
            var posts = new Kit("Balizadores", parent, Vector3.zero, 0f);
            // the reflectors glow faintly (cat's eyes): at night they draw the road's edge ahead of the headlights
            var reflector = Mats.Named("reflector_glow") ?? Mats.Register("reflector_glow", Mats.Emissive(new Color(0.95f, 0.6f, 0.15f), new Color(0.55f, 0.3f, 0.05f)));
            for (float s = 30f; s < L - 30f; s += 25f)
            {
                Vector2 p = WorldMap.ValleyPoint(s, out Vector2 d);
                bool canyon = p.y > -735f;
                if (!canyon && Mathf.Repeat(s, 50f) >= 25f) continue;
                Vector2 right = new Vector2(d.y, -d.x);
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 q = p + right * side * (WorldMap.ValleyRoadWidth * 0.5f + 1.3f);
                    float y = WorldMap.GroundHeight(q.x, q.y);
                    posts.mb.Box(WM.White, new Vector3(q.x, y + 0.5f, q.y), new Vector3(0.12f, 1f, 0.12f), Quaternion.Euler(0f, Heading(d), 0f));
                    posts.mb.Box(reflector, new Vector3(q.x, y + 0.88f, q.y), new Vector3(0.13f, 0.12f, 0.13f), Quaternion.Euler(0f, Heading(d), 0f));
                }
            }
            // the dark stretches of Route 9 between the towns get the same posts (not in the towns, on the bridge, in the
            // closed stretch or across a junction or a driveway)
            {
                var r9 = WorldMap.Roads[0];
                float acc = 0f;
                for (int i = 0; i + 1 < r9.pts.Length; i++)
                {
                    Vector2 a = r9.pts[i], b = r9.pts[i + 1];
                    float len = Vector2.Distance(a, b); if (len < 0.01f) continue;
                    Vector2 d = (b - a) / len, right = new Vector2(d.y, -d.x);
                    for (float u = Mathf.Repeat(-acc, 50f); u < len; u += 50f)
                    {
                        Vector2 p = a + d * u;
                        if (p.x < 150f || p.x > 1000f) continue;
                        if (Vector2.Distance(p, WorldMap.Town) < 170f || Vector2.Distance(p, WorldMap.AshTown) < 190f) continue;
                        if (p.x > 655f && p.x < 725f) continue;                                         // the Ash bridge
                        if (p.x > WorldMap.ValleyJ1.x - 15f && p.x < WorldMap.ValleyJ2.x + 15f) continue;   // the works and junctions
                        foreach (float side in new[] { -1f, 1f })
                        {
                            Vector2 q = p + right * side * (r9.width * 0.5f + 1.3f);
                            bool clear = true;
                            for (int ri = 1; ri < WorldMap.Roads.Count && clear; ri++)
                            {
                                var o = WorldMap.Roads[ri];
                                if (WorldMap.DistanceToRoad(q, o, out _) < o.width * 0.5f + 4f) clear = false;
                            }
                            foreach (var z in WorldMap.Zones) if (Vector2.Distance(z.center, q) < z.radius) { clear = false; break; }
                            if (!clear) continue;
                            float y = WorldMap.GroundHeight(q.x, q.y);
                            posts.mb.Box(WM.White, new Vector3(q.x, y + 0.5f, q.y), new Vector3(0.12f, 1f, 0.12f), Quaternion.Euler(0f, Heading(d), 0f));
                            posts.mb.Box(reflector, new Vector3(q.x, y + 0.88f, q.y), new Vector3(0.13f, 0.12f, 0.13f), Quaternion.Euler(0f, Heading(d), 0f));
                        }
                    }
                    acc += len;
                }
            }
            posts.Finish(false);
            // guard rail on the river side of the climb back to Route 9 (the bank drops to the Ash), gap at the picnic spot
            var rail = new Kit("GuardRail", parent, Vector3.zero, 0f);
            rail.surface = Surface.Metal;
            float sPr = WorldMap.PoiById("prainha").s;
            WorldMap.ValleyNearest(new Vector2(660f, -330f), out float s0);
            WorldMap.ValleyNearest(new Vector2(650f, -25f), out float s1);
            for (float s = s0; s < s1; s += 8f)
            {
                if (Mathf.Abs(s - sPr) < 22f) continue;
                Vector2 pa = WorldMap.ValleyPoint(s, out Vector2 d), pb = WorldMap.ValleyPoint(s + 8f, out _);
                Vector2 right = new Vector2(d.y, -d.x);
                // the river is east: right of the route direction here
                Vector2 qa = pa + right * (WorldMap.ValleyRoadWidth * 0.5f + 0.9f), qb = pb + right * (WorldMap.ValleyRoadWidth * 0.5f + 0.9f);
                float ya = WorldMap.RoadSurface(qa.x, qa.y), yb = WorldMap.RoadSurface(qb.x, qb.y);
                Vector2 m = (qa + qb) * 0.5f; float len = Vector2.Distance(qa, qb);
                rail.Box(WM.Metal, new Vector3(m.x, (ya + yb) * 0.5f + 0.62f, m.y), new Vector3(0.08f, 0.32f, len + 0.05f), true, Heading(qb - qa), -Mathf.Atan2(yb - ya, len) * Mathf.Rad2Deg);
                rail.Box(WM.Metal, new Vector3(qa.x, ya + 0.35f, qa.y), new Vector3(0.12f, 0.7f, 0.12f), false);
            }
            rail.Finish();
        }

        // ------------------------------------------------------------------ the places

        void Spot(string poi, string kind, Vector3 pos, float yaw) => Refs.valleySpots.Add(new WorldRefs.ValleySpot { poi = poi, kind = kind, pos = pos, yaw = yaw });

        void TrackValley(Kit k, BuildingSpec s) { Refs.valleyBuildings.Add(k.root); Refs.valleyBuildingSize.Add(new Vector2(s.w, s.d)); }

        Kit PoiBuilding(WorldMap.Poi p, Transform parent, List<DoorInteractable> doors, string name, float x, float z, float turn, float w, float d, float h,
            Material outer, Material inner, Material floor, Material roof, RoofType rt, System.Action<BuildingSpec> setup)
        {
            var s = Spec(name, p.Local(x, z), p.yaw + turn, w, d, h, outer, inner, floor, roof, rt);
            setup?.Invoke(s);
            var k = BuildingBuilder.Build(s, parent, doors);
            TrackValley(k, s);
            return k;
        }

        /// <summary>A flat paved or gravel lot (local x,z of the place), its top 5 cm above the levelled ground.</summary>
        Kit Lot(WorldMap.Poi p, Transform parent, float x, float z, float w, float d, Material m, bool lines)
        {
            var k = Props.Standalone("Patio", parent, p.Local(x, z), p.yaw);
            k.surface = Surface.Concrete;
            k.Box(m, new Vector3(0f, -0.25f, 0f), new Vector3(w, 0.6f, d));
            if (lines)
                for (float lx = -w * 0.5f + 3f; lx < w * 0.5f - 1f; lx += 3f)
                    k.Box(WM.LineWhite, new Vector3(lx, 0.056f, d * 0.25f), new Vector3(0.12f, 0.01f, d * 0.45f), false);
            k.Finish();
            var c = p.Local(x, z); float r = Mathf.Max(w, d) * 0.5f + 1f;
            Vegetation.I?.NoVegetation.Add(new Rect(c.x - r, c.y - r, 2f * r, 2f * r));
            return k;
        }

        Vector3 PG(WorldMap.Poi p, float x, float z, float y = 0f) => VG(p.Local(x, z), y);

        void Picnic(WorldMap.Poi p, Transform parent, float x, float z, float turn)
        {
            var k = Props.Standalone("Piquenique", parent, p.Local(x, z), p.yaw + turn);
            Props.Table(k, Vector3.zero, 0f, 1.8f, 0.8f, WM.Wood);
            Props.Bench(k, new Vector3(0f, 0f, -0.85f), 0f); Props.Bench(k, new Vector3(0f, 0f, 0.85f), 180f);
            k.Finish();
            Spot(p.id, "mesa", k.root.position, p.yaw + turn);
        }

        void House(WorldMap.Poi p, Transform parent, List<DoorInteractable> doors, float x, float z, Material outer, Material roof, int seed)
        {
            var k = PoiBuilding(p, parent, doors, p.name, x, z, 0f, 10f, 9f, 2.9f, outer, seed % 2 == 0 ? WM.Wallpaper : WM.Plaster, WM.Floor, roof, RoofType.Gable, s =>
            {
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3f)); s.front.Add(Opening.Window(3f));
                s.left.Add(Opening.Window(-1.5f)); s.right.Add(Opening.Window(1.5f)); s.back.Add(Opening.Door(2.5f)); s.back.Add(Opening.Window(-2.5f));
                s.porch = true; s.lightIntensity = 1.8f;
            });
            HouseInterior(k, BuildingSpecOf(p, x, z, 10f, 9f, 2.9f), seed, false);
            k.Finish();
            Spot(p.id, "morador", PG(p, x + 2f, z - 7.4f), p.yaw + 180f);
        }

        BuildingSpec BuildingSpecOf(WorldMap.Poi p, float x, float z, float w, float d, float h)
            => new BuildingSpec { name = p.name, pos = p.Local(x, z), yRot = p.yaw, w = w, d = d, h = h, inner = WM.Plaster };

        void Mailbox(WorldMap.Poi p, Transform parent, string name)
        {
            // at the road end of the drive, on the right of the drive for someone leaving
            Vector2 toPlace = (p.pos - p.roadPt).normalized;
            Vector2 at = p.roadPt + toPlace * (WorldMap.ValleyRoadWidth * 0.5f + 3f) + new Vector2(toPlace.y, -toPlace.x) * 3.2f;
            var k = Props.Standalone("Caixa de correio", parent, at, Heading(-toPlace));
            Props.Mailbox(k, Vector3.zero, 0f);
            k.Box(WM.Plank, new Vector3(-0.9f, 0.7f, 0.6f), new Vector3(0.2f, 1.4f, 0.2f));
            k.Finish();
            Props.SignText(parent, k.World(new Vector3(0f, 1.55f, 0f)), k.root.rotation, name.ToUpperInvariant(), 1.6f, 0.32f, 22, new Color(0.92f, 0.9f, 0.82f), WM.Wood);
        }

        void BuildPoi(WorldMap.Poi p, Transform parent, List<DoorInteractable> doors)
        {
            switch (p.id)
            {
                case "mirante":
                {
                    Lot(p, parent, 0f, 0f, 24f, 12f, WM.ConcreteDark, true);
                    Picnic(p, parent, -7f, 8.5f, 0f); Picnic(p, parent, 7f, 8.5f, 0f);
                    for (float x = -12f; x < 12f; x += 6f) Props.Fence(parent, p.Local(x, 13.5f), p.Local(x + 6f, 13.5f), WM.Log);
                    var k = Props.Standalone("Painel do Mirante", parent, p.Local(0f, 11f), p.yaw + 180f);
                    k.Box(WM.Wood, new Vector3(-1.3f, 0.9f, 0f), new Vector3(0.15f, 1.8f, 0.15f)); k.Box(WM.Wood, new Vector3(1.3f, 0.9f, 0f), new Vector3(0.15f, 1.8f, 0.15f));
                    k.Box(WM.Metal, new Vector3(3.6f, 0.45f, 0.5f), new Vector3(0.6f, 0.9f, 0.6f));
                    k.Finish();
                    Props.SignText(parent, k.World(new Vector3(0f, 1.6f, 0.1f)), k.root.rotation * Quaternion.Euler(0f, 180f, 0f),
                        "MIRANTE DO VALE DO CEDRO\nFazendas, o riacho Fundo e a serra do Corvo.\nNão alimente os animais. Leve seu lixo.", 2.8f, 1.1f, 22, new Color(0.92f, 0.9f, 0.82f), WM.Wood);
                    Props.StreetLamp(parent, p.Local(-11f, -5f), p.yaw);
                    Spot(p.id, "estacionamento", PG(p, -6f, -2f), p.yaw);
                    Spot(p.id, "estacionamento", PG(p, 6f, -2f), p.yaw);
                    break;
                }
                case "miller":
                case "dawson":
                {
                    bool miller = p.id == "miller";
                    House(p, parent, doors, -12f, -4f, miller ? WM.SidingWhite : WM.SidingYellow, miller ? WM.ShinglesRed : WM.Shingles, miller ? 911 : 913);
                    var b = PoiBuilding(p, parent, doors, miller ? "Celeiro dos Miller" : "Celeiro dos Dawson", 13f, 8f, 90f, 12f, 16f, 5f,
                        WM.BarnRed, WM.Plank, WM.Plank, miller ? WM.RustMetal : WM.MetalRoof, RoofType.Gambrel, s =>
                        {
                            s.left.Add(Opening.Hole(0f, 4f, 3.8f)); s.right.Add(Opening.Hole(0f, 4f, 3.8f)); s.front.Add(Opening.Door(3f));
                            s.lights = false; s.floorSurface = Surface.Dirt;
                        });
                    for (int i = 0; i < 6; i++) Props.HayBale(b, new Vector3(-4f + (i % 3) * 1.3f, (i / 3) * 1f, 5.5f), i * 7f);
                    Props.Crate(b, new Vector3(4f, 0f, -5f), 10f);
                    b.Finish();
                    Props.Silo(parent, p.Local(27f, 16f));
                    if (miller) Props.Silo(parent, p.Local(27f, 23f));
                    Props.Tractor(parent, p.Local(3f, 12f), p.yaw + 60f);
                    // pasture fences behind the yard and along the drive
                    Vector2 a = p.Local(-26f, 20f), bq = p.Local(30f, 20f), c2 = p.Local(30f, 44f), d2 = p.Local(-26f, 44f);
                    Props.Fence(parent, a, bq); Props.Fence(parent, bq, c2); Props.Fence(parent, c2, d2); Props.Fence(parent, d2, a);
                    var y = Props.Standalone("Quintal", parent, p.Local(-2f, 10f), p.yaw);
                    for (int i = 0; i < 4; i++) Props.HayBale(y, new Vector3(i * 1.6f, 0f, 0f), i * 13f, true);
                    Props.Barrel(y, new Vector3(-4f, 0f, -2f)); Props.Well(y, new Vector3(-9f, 0f, 3f));
                    y.Finish();
                    Props.Car(parent, PG(p, -2f, -12f), p.yaw + 15f, miller ? WM.CarRed : WM.CarBlue, false, false, true);
                    Mailbox(p, parent, miller ? "Miller" : "Dawson");
                    Spot(p.id, "trabalho", PG(p, 8f, 12f), p.yaw);
                    Spot(p.id, "trabalho", PG(p, 0f, 26f), p.yaw);
                    break;
                }
                case "casa_oeste":
                case "casa_sul":
                {
                    bool w = p.id == "casa_oeste";
                    House(p, parent, doors, 0f, 0f, w ? WM.SidingGrey : WM.SidingGreen, w ? WM.Shingles : WM.ShinglesRed, w ? 917 : 919);
                    var y = Props.Standalone("Quintal", parent, p.Local(7f, 3f), p.yaw);
                    for (int i = 0; i < 5; i++) y.Box(WM.Log, new Vector3(0f, 0.2f + (i % 2) * 0.35f, i * 0.4f), new Vector3(1.6f, 0.32f, 0.32f), true, 90f);
                    Props.Barrel(y, new Vector3(1.5f, 0f, -2f));
                    y.Finish();
                    Props.Car(parent, PG(p, -7f, -6f), p.yaw + 10f, w ? WM.CarWhite : WM.CarBlue, false, w, true);
                    Mailbox(p, parent, w ? "Nº 41" : "Haskell");   // display names only (Fase 3): no tie to the story's Pruitt or Whitlock families
                    break;
                }
                case "posto":
                {
                    var lot = Lot(p, parent, 0f, -2f, 26f, 18f, WM.ConcreteDark, false);
                    float y0 = lot.root.position.y;
                    var can = new Kit("Canopy", parent, VG(p.Local(0f, -5f)), p.yaw);
                    can.surface = Surface.Metal;
                    foreach (var px in new[] { -5f, 5f }) foreach (var pz in new[] { -2.5f, 2.5f }) can.Box(WM.White, new Vector3(px, 2.6f, pz), new Vector3(0.3f, 5.2f, 0.3f));
                    can.Box(WM.White, new Vector3(0, 5.4f, 0), new Vector3(14f, 0.45f, 8f), false);
                    can.Box(WM.CarBlue, new Vector3(0, 5.4f, -4.02f), new Vector3(14.05f, 0.5f, 0.05f), false);
                    Props.GasPump(can, new Vector3(-3f, 0, 0), 0f); Props.GasPump(can, new Vector3(3f, 0, 0), 0f);
                    can.Finish();
                    Refs.ruralPumps = can.root;
                    Props.SignText(parent, can.World(new Vector3(0, 5.4f, -4.1f)), can.root.rotation, "POSTO CEDRO", 5f, 0.45f, 40, new Color(0.95f, 0.95f, 0.92f), null);
                    foreach (float lx in new[] { -3f, 3f })
                    {
                        var lgo = new GameObject("CanopyLight"); lgo.transform.SetParent(can.root, false); lgo.transform.localPosition = new Vector3(lx, 5.0f, 0f);
                        var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.color = new Color(1f, 0.96f, 0.9f); l.range = 16f; l.intensity = 30f; l.shadows = LightShadows.None;
                        Props.NightLights.Add(l);
                    }
                    var k = PoiBuilding(p, parent, doors, "Posto Cedro — caixa", 0f, 9f, 0f, 8f, 6f, 3.2f, WM.SidingWhite, WM.Plaster, WM.Vinyl, WM.MetalRoof, RoofType.Flat, s =>
                    {
                        s.front.Add(Opening.Door(-2f)); s.front.Add(Opening.Window(1.5f, 2.6f, 0.8f, 2.4f)); s.fluorescent = true; s.floorSurface = Surface.Concrete;
                    });
                    Props.Counter(k, new Vector3(1f, 0, 0.6f), 0f, 3f); Props.Shelf(k, new Vector3(-2f, 0, 2.2f), 180f, false, 2.4f, 3);
                    Props.Cabinet(k, new Vector3(3.3f, 0, 2.2f), -90f, 1.2f, 1.9f, WM.Fridge);
                    k.Finish();
                    var ps = Props.Standalone("PlacaPosto", parent, p.Local(-12f, -13f), p.yaw);
                    ps.Cyl(WM.Metal, Vector3.zero, 6.5f, 0.16f, true, 10);
                    ps.Box(WM.White, new Vector3(0, 7.2f, 0), new Vector3(3f, 1.8f, 0.4f), false);
                    ps.Finish();
                    Props.SignText(parent, ps.World(new Vector3(0, 7.5f, -0.22f)), ps.root.rotation, "POSTO CEDRO", 2.8f, 0.7f, 50, new Color(0.1f, 0.25f, 0.55f), null, true);
                    Props.SignText(parent, ps.World(new Vector3(0, 6.8f, -0.22f)), ps.root.rotation, "GASOLINA · DIESEL", 2.8f, 0.5f, 36, new Color(0.15f, 0.15f, 0.15f), null);
                    Spot(p.id, "bomba", can.World(new Vector3(-3f, 0f, -1.6f)), p.yaw + 90f);
                    Spot(p.id, "bomba", can.World(new Vector3(3f, 0f, 1.6f)), p.yaw - 90f);
                    Spot(p.id, "caixa", k.World(new Vector3(1f, 0f, 1.4f)), p.yaw + 180f);
                    Spot(p.id, "estacionamento", PG(p, 10f, 5f), p.yaw + 180f);
                    break;
                }
                case "loja":
                {
                    Lot(p, parent, 0f, -6f, 16f, 8f, WM.ConcreteDark, true);
                    var k = PoiBuilding(p, parent, doors, "Mercadinho Cedro", 0f, 4f, 0f, 14f, 10f, 3.4f, WM.Brick, WM.Plaster, WM.Vinyl, WM.MetalRoof, RoofType.Flat, s =>
                    {
                        s.front.Add(Opening.Door(-3.5f)); s.front.Add(Opening.Window(1.5f, 4.5f, 0.8f, 2.5f)); s.back.Add(Opening.Door(4f));
                        s.left.Add(Opening.Window(0f)); s.fluorescent = true; s.floorSurface = Surface.Concrete; s.lightCount = 2;
                    });
                    Props.Counter(k, new Vector3(-4.5f, 0, 0.5f), 90f, 3.2f);
                    for (int i = 0; i < 3; i++) Props.Shelf(k, new Vector3(0.5f + i * 2f, 0, 1.5f), 90f, false, 3f, 7 + i);
                    Props.Cabinet(k, new Vector3(6.3f, 0, 2.5f), -90f, 1.2f, 1.9f, WM.Fridge); Props.Cabinet(k, new Vector3(6.3f, 0, 0.9f), -90f, 1.2f, 1.9f, WM.Fridge);
                    Props.FridgeUnit(k, new Vector3(-1f, 0, 4.3f), 180f);
                    k.Box(WM.White, new Vector3(5.6f, 0.45f, -5.7f), new Vector3(1.4f, 0.9f, 0.8f));   // ice chest outside
                    k.Finish();
                    Props.SignText(parent, k.World(new Vector3(0, 3.9f, -5.2f)), k.root.rotation, "MERCADINHO CEDRO · CONVENIÊNCIA", 9f, 0.8f, 44, new Color(0.95f, 0.85f, 0.3f), null, true);
                    Props.StreetLamp(parent, p.Local(-9f, -9f), p.yaw);
                    Spot(p.id, "caixa", k.World(new Vector3(-3.6f, 0f, 0.5f)), p.yaw - 90f);
                    Spot(p.id, "cliente", k.World(new Vector3(1.5f, 0f, -1.5f)), p.yaw);
                    Spot(p.id, "estacionamento", PG(p, -4.5f, -6f), p.yaw);
                    Spot(p.id, "estacionamento", PG(p, 4.5f, -6f), p.yaw);
                    break;
                }
                case "diner":
                {
                    Lot(p, parent, 0f, -5.5f, 22f, 9f, WM.ConcreteDark, true);
                    var k = PoiBuilding(p, parent, doors, "Lanchonete Encruzilhada", 0f, 5f, 0f, 15f, 10f, 3.6f, WM.SidingRed, WM.WallpaperRed, WM.Vinyl, WM.MetalRoof, RoofType.Flat, s =>
                    {
                        s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-4.5f, 3.2f, 0.8f, 2.5f)); s.front.Add(Opening.Window(4.5f, 3.2f, 0.8f, 2.5f));
                        s.back.Add(Opening.Door(5f)); s.lightColor = new Color(1f, 0.92f, 0.78f); s.lightIntensity = 2.4f; s.lightCount = 3;
                    });
                    Props.Counter(k, new Vector3(-1.5f, 0, 2.4f), 0f, 8f, WM.Chrome, WM.WallpaperRed);
                    for (int i = 0; i < 6; i++) Props.BarStool(k, new Vector3(-4.6f + i * 1.25f, 0, 1.6f));
                    Props.Stove(k, new Vector3(-4.5f, 0, 4.4f), 180f); Props.FridgeUnit(k, new Vector3(-2.6f, 0, 4.4f), 180f);
                    for (int i = 0; i < 3; i++)
                    {
                        float x = -5f + i * 3.8f;
                        Props.Table(k, new Vector3(x, 0, -3.2f), 0f, 1.2f, 0.8f, WM.WoodLight);
                        Props.Chair(k, new Vector3(x, 0, -4.0f), 0f); Props.Chair(k, new Vector3(x, 0, -2.4f), 180f);
                        Spot(p.id, "cliente", k.World(new Vector3(x, 0f, -4.0f)), p.yaw);
                    }
                    k.Finish();
                    Props.SignText(parent, k.World(new Vector3(0, 4.2f, -5.25f)), k.root.rotation, "LANCHONETE ENCRUZILHADA", 8f, 0.9f, 54, new Color(0.95f, 0.4f, 0.3f), null, true);
                    Props.SignText(parent, k.World(new Vector3(0, 3.35f, -5.25f)), k.root.rotation, "CAFÉ DA MANHÃ O DIA TODO · TORTA DE NOZES", 7f, 0.35f, 30, new Color(0.95f, 0.9f, 0.8f), null);
                    Props.StreetLamp(parent, p.Local(-11.5f, -10f), p.yaw); Props.StreetLamp(parent, p.Local(11.5f, -10f), p.yaw);
                    Props.Car(parent, PG(p, -7.5f, -6f), p.yaw, WM.CarWhite);
                    Spot(p.id, "balcao", k.World(new Vector3(-1.5f, 0f, 3.4f)), p.yaw + 180f);
                    Spot(p.id, "estacionamento", PG(p, 1.5f, -6f), p.yaw);
                    Spot(p.id, "estacionamento", PG(p, 7.5f, -6f), p.yaw);
                    break;
                }
                case "oficina":
                {
                    Lot(p, parent, 0f, -5f, 16f, 10f, WM.ConcreteDark, false);
                    var k = PoiBuilding(p, parent, doors, "Oficina Rural do Dutch", 0f, 4.5f, 0f, 12f, 11f, 4.4f, WM.RustMetal, WM.ConcreteDark, WM.ConcreteDark, WM.MetalRoof, RoofType.Shed, s =>
                    {
                        s.front.Add(Opening.Hole(-2f, 4.4f, 3.6f)); s.front.Add(Opening.Door(3.8f)); s.fluorescent = true; s.floorSurface = Surface.Concrete;
                    });
                    Props.Counter(k, new Vector3(4.2f, 0, 2.6f), -90f, 2.6f, WM.Metal, WM.RustMetal);
                    for (int i = 0; i < 6; i++) k.mb.Cylinder(WM.Tire, new Vector3(-5f, i * 0.24f, 4.2f), 0.24f, 0.38f, 0.38f, 12, true);
                    for (int i = 0; i < 3; i++) Props.Barrel(k, new Vector3(5f, 0f, -3.5f + i * 0.7f), WM.RustMetal);
                    Props.Cabinet(k, new Vector3(-5.4f, 0, 0f), 90f, 1.6f, 1.8f, WM.Metal);
                    k.Finish();
                    Refs.ruralGarage = k.root;
                    Props.SignText(parent, k.World(new Vector3(0, 4.7f, -5.75f)), k.root.rotation, "OFICINA RURAL DO DUTCH · MECÂNICA · GUINCHO", 10f, 0.7f, 40, new Color(0.95f, 0.92f, 0.85f), null);
                    Props.StreetLamp(parent, p.Local(8.5f, -9f), p.yaw);
                    Props.Car(parent, PG(p, 6.5f, -4.5f), p.yaw + 80f, WM.CarRed, false, true);   // a car waiting for parts
                    Spot(p.id, "mecanico", k.World(new Vector3(-2f, 0f, 1f)), p.yaw + 180f);
                    Spot(p.id, "estacionamento", PG(p, -5f, -5f), p.yaw);
                    break;
                }
                case "cabana":
                {
                    var k = PoiBuilding(p, parent, doors, p.name, 0f, 0f, 0f, 7f, 6f, 2.6f, WM.Plank, WM.Plank, WM.FloorDark, WM.RustMetal, RoofType.Gable, s =>
                    {
                        s.front.Add(Opening.Door(0.8f)); s.front.Add(Opening.Window(-1.8f)); s.right.Add(Opening.Window(0f)); s.porch = true; s.porchDepth = 1.8f;
                        s.lightIntensity = 1.2f; s.flicker = true;
                    });
                    Props.Bed(k, new Vector3(-2f, 0, 1.6f), 90f, true); Props.Table(k, new Vector3(1.6f, 0, 1.2f), 0f, 1.2f, 0.8f, WM.Wood); Props.Chair(k, new Vector3(1.6f, 0, 0.4f), 0f);
                    Props.Fireplace(k, new Vector3(2.9f, 0, 2.4f), -90f, false);
                    k.Finish();
                    Props.Outhouse(parent, p.Local(-8f, 6f), p.yaw);
                    var y = Props.Standalone("Lenha", parent, p.Local(5f, 1f), p.yaw);
                    for (int i = 0; i < 6; i++) y.Box(WM.Log, new Vector3(0f, 0.2f + (i % 3) * 0.33f, (i / 3) * 0.5f), new Vector3(1.4f, 0.3f, 0.3f), true, 90f);
                    y.Finish();
                    Props.Car(parent, PG(p, -5f, -7f), p.yaw + 30f, WM.CarBlue, false, true, true);
                    Spot(p.id, "suspeito", PG(p, 14f, 12f), p.yaw);
                    break;
                }
                case "caminhoes":
                {
                    Lot(p, parent, 0f, 0f, 48f, 26f, WM.ConcreteDark, false);
                    RuralVehicles.Build(parent, PG(p, -10f, 3f), p.yaw + 90f, RuralVehicles.Kind.Semi, WM.CarRed, false);
                    RuralVehicles.Build(parent, PG(p, 4f, 6.5f), p.yaw + 90f, RuralVehicles.Kind.Semi, WM.CarBlue, false);
                    var k = PoiBuilding(p, parent, doors, "Parada de Caminhões — banheiros", 18f, 8f, -90f, 6f, 5f, 2.8f, WM.SidingGrey, WM.Plaster, WM.Vinyl, WM.MetalRoof, RoofType.Flat, s =>
                    {
                        s.front.Add(Opening.Door(-1.2f)); s.front.Add(Opening.Door(1.2f)); s.fluorescent = true; s.floorSurface = Surface.Concrete;
                    });
                    k.Finish();
                    var v = Props.Standalone("Máquina de lanches", parent, p.Local(14f, -2f), p.yaw);
                    v.Box(WM.CarRed, new Vector3(0, 0.9f, 0), new Vector3(1f, 1.8f, 0.8f)); v.Box(WM.Glass, new Vector3(0, 1.1f, -0.41f), new Vector3(0.7f, 1f, 0.02f), false);
                    v.Finish();
                    Picnic(p, parent, 18f, -6f, 0f);
                    foreach (float x in new[] { -20f, 0f, 20f }) Props.StreetLamp(parent, p.Local(x, -12f), p.yaw);
                    var ps = Props.Standalone("PlacaParada", parent, p.Local(-22f, -15f), p.yaw);
                    ps.Cyl(WM.Metal, Vector3.zero, 5.5f, 0.14f, true, 10); ps.Box(WM.White, new Vector3(0, 6.1f, 0), new Vector3(3.4f, 1.4f, 0.3f), false);
                    ps.Finish();
                    Props.SignText(parent, ps.World(new Vector3(0, 6.1f, -0.17f)), ps.root.rotation, "PARADA DE\nCAMINHÕES", 3.2f, 1.2f, 40, new Color(0.15f, 0.2f, 0.35f), null);
                    Spot(p.id, "caminhao", PG(p, -10f, -7f), p.yaw + 90f);
                    Spot(p.id, "caminhao", PG(p, 10f, -6f), p.yaw - 90f);
                    Spot(p.id, "estacionamento", PG(p, 12f, 3f), p.yaw);
                    break;
                }
                case "prainha":
                {
                    // a gravel pull-out on the river side of the road and two tables on the bank
                    Picnic(p, parent, -3f, 4f, 15f); Picnic(p, parent, 4f, 5f, -10f);
                    var k = Props.Standalone("Lixeira", parent, p.Local(0f, -2f), p.yaw);
                    Props.TrashCan(k, Vector3.zero); k.Finish();
                    Props.RoadSign(parent, p.Local(7f, 1f), p.yaw + 180f, "PRAINHA DO RIO ASH\nPROIBIDO NADAR — CORRENTEZA");
                    Spot(p.id, "estacionamento", VG(p.roadPt + (p.pos - p.roadPt).normalized * (WorldMap.ValleyRoadWidth * 0.5f + 2f)), Heading(p.roadDir));
                    break;
                }
                case "lagoa":
                {
                    // dock on the south shore, a bench and a rowboat pulled up on the bank
                    var pd = WorldMap.Ponds[0];
                    float level = WorldMap.PondLevel(pd);
                    Vector2 shore = pd.c + new Vector2(0f, -(pd.r - 3f));
                    var k = new Kit("Píer da Lagoa", parent, new Vector3(shore.x, level + 0.45f, shore.y), 0f);
                    k.surface = Surface.Wood;
                    k.Box(WM.Plank, new Vector3(0, 0, 4f), new Vector3(2f, 0.15f, 10f));
                    for (int i = 0; i < 4; i++) { k.Box(WM.Log, new Vector3(-0.95f, -1f, i * 3f), new Vector3(0.18f, 2.2f, 0.18f), false); k.Box(WM.Log, new Vector3(0.95f, -1f, i * 3f), new Vector3(0.18f, 2.2f, 0.18f), false); }
                    k.Finish();
                    Props.Bench(new Kit("Banco da Lagoa", parent, VG(shore + new Vector2(5f, -5f)), 200f), Vector3.zero, 0f);
                    Spot(p.id, "pesca", k.World(new Vector3(0f, 0.1f, 8.5f)), 0f);
                    break;
                }
            }
        }
    }
}
