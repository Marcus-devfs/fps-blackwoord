using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Chapter 3 territory, east of Blackwood: Route 9 climbs through the Crow Pass, crosses the Ash river on a concrete
    /// bridge and becomes Ashford's Main Street. Ashford is a busier town than Blackwood: a row of shops, the diner,
    /// the police station and the courthouse; Elm Street's houses; the gas station and Gus's garage at the west
    /// entrance; the industrial district with Voss Transportes' depot; small farms on the Mill Road; the isolated
    /// Hollow Creek farm and the old sawmill on the logging road; and Malcolm Voss's walled house on the hill.
    /// </summary>
    public partial class WorldBuilder
    {
        Transform ashRoot;
        public Transform AshfordRoot => ashRoot;
        public Transform TownRoot => townRoot;
        Transform townRoot;

        // ------------------------------------------------------------------ river and bridge

        void BuildRiverAndBridge()
        {
            var parent = root.NewChild("RioAsh");
            // water ribbon along the river
            var mb = new MeshBuilder();
            var pts = WorldMap.River;
            var samples = new List<Vector2>();
            for (int i = 0; i < pts.Length - 1; i++)
            {
                float len = Vector2.Distance(pts[i], pts[i + 1]);
                int n = Mathf.Max(1, Mathf.CeilToInt(len / 6f));
                for (int s = 0; s < n; s++) samples.Add(Vector2.Lerp(pts[i], pts[i + 1], s / (float)n));
            }
            samples.Add(pts[pts.Length - 1]);
            for (int i = 0; i < samples.Count - 1; i++)
            {
                Vector2 a = samples[i], b = samples[i + 1];
                Vector2 dir = (b - a).normalized; Vector2 perp = new Vector2(-dir.y, dir.x) * 18f;
                float la = WorldMap.RiverLevel(a), lb = WorldMap.RiverLevel(b);
                Vector3 a0 = new Vector3(a.x - perp.x, la, a.y - perp.y), a1 = new Vector3(a.x + perp.x, la, a.y + perp.y);
                Vector3 b0 = new Vector3(b.x - perp.x, lb, b.y - perp.y), b1 = new Vector3(b.x + perp.x, lb, b.y + perp.y);
                // counter-clockwise seen from above (the sheet used to face the river bed: no water could be seen); planar UVs in metres, like the lake
                mb.Quad(WM.Water, a0, b0, b1, a1, new Vector2(a0.x, a0.z), new Vector2(b0.x, b0.z), new Vector2(b1.x, b1.z), new Vector2(a1.x, a1.z));
            }
            mb.BuildObject("RiverWater", parent, false);

            // the bridge: Route 9 crosses between x 668 and 712
            var road = WorldMap.Roads[0];
            float x0 = 667f, x1 = 713f;
            Vector2 P(float x)
            {
                // point of the road centre line at this x
                for (int i = 0; i < road.pts.Length - 1; i++)
                {
                    Vector2 a = road.pts[i], b = road.pts[i + 1];
                    if (x >= a.x && x <= b.x) return Vector2.Lerp(a, b, (x - a.x) / (b.x - a.x));
                }
                return new Vector2(x, 30f);
            }
            var bk = new Kit("PonteRioAsh", parent, Vector3.zero, 0f);
            bk.surface = Surface.Concrete;
            float hw = road.width * 0.5f + 0.45f;
            int segs = 12;
            for (int s = 0; s < segs; s++)
            {
                float xa = Mathf.Lerp(x0, x1, s / (float)segs), xb = Mathf.Lerp(x0, x1, (s + 1) / (float)segs);
                Vector2 pa = P(xa), pb = P(xb);
                Vector2 dir = (pb - pa).normalized; Vector2 perp = new Vector2(-dir.y, dir.x);
                float ya = WorldMap.RoadSurface(pa.x, pa.y) + 0.12f, yb = WorldMap.RoadSurface(pb.x, pb.y) + 0.12f;
                Vector2 mid = (pa + pb) * 0.5f; float ym = (ya + yb) * 0.5f; float len = Vector2.Distance(pa, pb) + 0.05f;
                float yaw = Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;
                float pitch = -Mathf.Atan2(yb - ya, len) * Mathf.Rad2Deg;
                foreach (float side in new[] { -1f, 1f })
                {
                    Vector2 o = mid + perp * hw * side;
                    // parapet
                    bk.Box(WM.Concrete, new Vector3(o.x, ym + 0.45f, o.y), new Vector3(0.35f, 0.9f, len), true, yaw, pitch);
                    bk.Box(WM.Metal, new Vector3(o.x, ym + 1.05f, o.y), new Vector3(0.12f, 0.12f, len), false, yaw, pitch);
                }
                // deck slab under the asphalt ribbon
                bk.Box(WM.ConcreteDark, new Vector3(mid.x, ym - 0.75f, mid.y), new Vector3(hw * 2f + 0.4f, 1.1f, len), false, yaw, pitch);
                // the drivable deck: the road ribbon's mesh collider does not hold wheels coming from above,
                // and on land the terrain under it does the job; over the carved river the bridge needs its own
                // solid deck, with its top at the road's ground height (the same height the wheels ride on land)
                var deck = new GameObject("PonteTabuleiro");
                deck.transform.SetParent(parent, false);
                deck.transform.SetPositionAndRotation(new Vector3(mid.x, ym - 0.12f - 0.5f, mid.y), Quaternion.Euler(pitch, yaw, 0f));
                deck.AddComponent<BoxCollider>().size = new Vector3(hw * 2f + 0.4f, 1f, len + 0.3f);
                deck.AddComponent<SurfaceTag>().surface = Surface.Asphalt;
            }
            // piers
            foreach (float px in new[] { 682f, 698f })
            {
                Vector2 p = P(px);
                float top = WorldMap.RoadSurface(p.x, p.y) - 1.2f, bottom = WorldMap.Height(p.x, p.y) - 1.5f;
                bk.Box(WM.ConcreteDark, new Vector3(p.x, (top + bottom) * 0.5f, p.y), new Vector3(1.6f, top - bottom, hw * 2f - 1f), true);
            }
            bk.Finish();
            Props.SignText(parent, new Vector3(P(664f).x, WorldMap.RoadSurface(664f, P(664f).y) + 2.6f, P(664f).y - 6f), Quaternion.Euler(0, -90f, 0), "PONTE DO RIO ASH", 3.6f, 0.6f, 36, new Color(0.9f, 0.9f, 0.85f), WM.Sign);
            Props.RoadSign(parent, new Vector2(640f, 25f), -90f, "ASHFORD  3 km\nCONDADO DE HARLAN");
            Props.RoadSign(parent, new Vector2(735f, 35f), 90f, "BLACKWOOD  9 km\nPASSO DO CORVO");
            Props.RoadSign(parent, new Vector2(470f, 27f), -90f, "PASSO DO CORVO\nALT. 412 m — CUIDADO: CURVAS");
            Props.RoadSign(parent, new Vector2(408f, 33f), 90f, "BLACKWOOD\nCONDADO DE BLACKWOOD");
            Vegetation.I?.NoVegetation.Add(new Rect(660f, 18f, 60f, 26f));
        }

        // ------------------------------------------------------------------ Ashford

        static float NorthZ(float d) => 28.8f + d * 0.5f;   // north row of Main Street (fronts face south)
        static float SouthZ(float d) => 11.2f - d * 0.5f;   // south row (fronts face north)

        void BuildAshford()
        {
            var parent = root.NewChild("Ashford");
            ashRoot = parent;
            var doors = new List<DoorInteractable>();
            int lightsBefore = Props.NightLights.Count;

            // ---------------- sidewalks along Main Street
            {
                var sk = new Kit("AshSidewalks", parent, new Vector3(900f, WorldMap.SmoothHeight(900f, 20f), 20f), 0f);
                foreach (float side in new[] { -1f, 1f })
                {
                    float z = 20f + side * 6.6f;
                    float[] xs = side > 0 ? new[] { 836f, 986f, 994f, 1002f } : new[] { 836f, 958f, 966f, 1002f };
                    for (int i = 0; i < xs.Length; i += 2)
                        for (float x = xs[i]; x < xs[i + 1]; x += 5f)
                        {
                            float xe = Mathf.Min(xs[i + 1], x + 5f), cx = (x + xe) * 0.5f;
                            float top = float.MinValue;
                            for (int sx = 0; sx <= 2; sx++) for (int sz = -1; sz <= 1; sz++)
                                top = Mathf.Max(top, WorldMap.Height(Mathf.Lerp(x, xe, sx * 0.5f), z + sz * 1.6f));
                            float y = top - sk.root.position.y + 0.14f;
                            sk.Box(WM.Sidewalk, new Vector3(cx - 900f, y - 0.25f, z - 20f), new Vector3(xe - x - 0.004f, 0.5f, 3.2f));
                            sk.mb.Box(WM.Curb, new Vector3(cx - 900f, y - 0.245f, z - 20f - side * 1.6f), new Vector3(xe - x - 0.004f, 0.51f, 0.2f));   // kerb stone
                        }
                }
                sk.Finish();
            }

            BuildAshMainStreet(parent, doors);
            BuildAshGasAndGarage(parent, doors);
            BuildAshResidential(parent, doors);
            BuildAshIndustrial(parent, doors);
            BuildVossEstate(parent, doors);
            BuildHollowCreek(parent, doors);
            BuildAshCountryside(parent, doors);
            try { BuildAshExpansion(parent, doors); } catch (System.Exception e) { Debug.LogError("[Ashford] expansão: " + e); }

            // ---------------- street furniture
            for (float x = 842f; x <= 986f; x += 18f)
            {
                Props.StreetLamp(parent, new Vector2(x, 28.4f), 180f);
                Props.StreetLamp(parent, new Vector2(x + 9f, 11.6f), 0f);
            }
            for (float z = 44f; z <= 136f; z += 24f) Props.StreetLamp(parent, new Vector2(997f, z), -90f);
            {
                var fk = new Kit("AshFurniture", parent, new Vector3(900f, WorldMap.SmoothHeight(900f, 20f), 20f), 0f);
                float y0 = fk.root.position.y;
                Vector3 L(float x, float z) => new Vector3(x - 900f, WorldMap.Height(x, z) - y0 + 0.15f, z - 20f);
                Props.Bench(fk, L(861f, 27.5f), 0f); Props.Bench(fk, L(902f, 27.5f), 0f); Props.Bench(fk, L(884f, 12.4f), 180f); Props.Bench(fk, L(944f, 12.4f), 180f);
                Props.TrashCan(fk, L(864f, 27.4f)); Props.TrashCan(fk, L(920f, 27.4f)); Props.TrashCan(fk, L(887f, 12.6f)); Props.TrashCan(fk, L(947f, 12.6f), true);
                // bus stop shelter
                fk.Box(WM.Metal, L(940f, 13.2f) + new Vector3(-1.3f, 1.2f, 0.6f), new Vector3(0.08f, 2.4f, 0.08f));
                fk.Box(WM.Metal, L(940f, 13.2f) + new Vector3(1.3f, 1.2f, 0.6f), new Vector3(0.08f, 2.4f, 0.08f));
                fk.Box(WM.Glass, L(940f, 13.2f) + new Vector3(0f, 1.3f, -0.6f), new Vector3(2.7f, 2.0f, 0.04f), false);
                fk.Box(WM.MetalRoof, L(940f, 13.2f) + new Vector3(0f, 2.45f, 0f), new Vector3(2.9f, 0.08f, 1.5f), false);
                fk.Finish();
            }
            // parked cars
            Props.Car(parent, WorldMap.Ground(new Vector2(865f, 24.0f), 0f), -88f, WM.CarRed);
            Props.Car(parent, WorldMap.Ground(new Vector2(918f, 24.0f), 0f), -91f, WM.CarBlue, false, false, true);
            Props.Car(parent, WorldMap.Ground(new Vector2(890f, 16.0f), 0f), 92f, WM.CarWhite);
            Props.Car(parent, WorldMap.Ground(new Vector2(952f, 16.0f), 0f), 89f, WM.CarBlue);
            Props.RoadSign(parent, new Vector2(822f, 29f), 90f, "BEM-VINDO A ASHFORD\nPop. 2.140 — Condado de Harlan");
            Props.RoadSign(parent, new Vector2(1008f, 11f), -90f, "ASHFORD\nVolte sempre");
            Props.RoadSign(parent, new Vector2(984f, 28f), 180f, "RUA ELM ↑\nRESIDENCIAL");
            Props.RoadSign(parent, new Vector2(956f, 11f), 0f, "DISTRITO INDUSTRIAL ↓\nRUA DA FERROVIA");
            Props.RoadSign(parent, new Vector2(1062f, 35f), 180f, "PROPRIEDADE VOSS ↑\nACESSO PARTICULAR");
            Props.RoadSign(parent, new Vector2(846f, 27f), 180f, "ESTRADA DO MOINHO ↑\nSÍTIOS");
            Props.PowerLine(parent, new[] { new Vector2(760, 34), new Vector2(800, 31), new Vector2(840, 31), new Vector2(880, 31), new Vector2(920, 31), new Vector2(960, 31), new Vector2(1000, 31), new Vector2(1040, 34) });
            Props.PowerLine(parent, new[] { new Vector2(968, 10), new Vector2(968, -30), new Vector2(980, -62), new Vector2(1004, -72) });
            Props.WaterTower(parent, new Vector2(1024f, -14f));
            {
                var wt = Props.Standalone("WaterTowerSign", parent, new Vector2(1024f, -14f), 0f);
                wt.Finish();
                Props.SignText(parent, WorldMap.Ground(new Vector2(1024f, -17.2f), 11.5f), Quaternion.Euler(0, 0, 0), "ASHFORD", 5f, 1.2f, 60, new Color(0.15f, 0.2f, 0.3f), null);
            }

            for (int i = lightsBefore; i < Props.NightLights.Count; i++) Refs.ashLights.Add(Props.NightLights[i]);
        }

        // ---------------- Main Street: police station, diner, shops, the front companies, inn, courthouse
        void BuildAshMainStreet(Transform parent, List<DoorInteractable> doors)
        {
            // Ashford Police Department
            {
                float d = 12f;
                var s = Spec("Delegacia de Ashford", new Vector2(850f, NorthZ(d)), 0f, 16f, d, 3.4f, WM.Brick, WM.PaintWhite, WM.Vinyl, WM.ConcreteDark, RoofType.Flat);
                s.ceiling = WM.CeilingTile;
                s.front.Add(new Opening { center = 0f, width = 1.8f, top = 2.4f, door = true, doubleDoor = true });
                s.front.Add(Opening.Window(-4.6f, 2.4f)); s.front.Add(Opening.Window(4.6f, 2.4f));
                s.left.Add(Opening.Window(-2f, 1.6f)); s.right.Add(Opening.Window(-2f, 1.6f)); s.back.Add(Opening.Door(5.5f));
                s.floorSurface = Surface.Tile; s.fluorescent = true; s.lightCount = 4; s.lightColor = new Color(0.95f, 0.97f, 1f); s.lightIntensity = 2.4f;
                var k = BuildingBuilder.Build(s, parent, doors);
                // entrance landing: flush with the floor, bridging the gap to the sidewalk (no step at the double door)
                k.surface = Surface.Concrete;
                k.Box(WM.Concrete, new Vector3(0f, -0.14f, -d * 0.5f - 0.55f), new Vector3(3.4f, 0.28f, 1.1f));
                Partition(k, WM.PaintWhite, new Vector3(-8, 0, 1.6f), new Vector3(8, 0, 1.6f), s.h, 0.3f, 1.2f);
                Partition(k, WM.PaintWhite, new Vector3(3.2f, 0, 1.6f), new Vector3(3.2f, 0, 6f), s.h, 0.5f, 1.1f);   // the sheriff's office
                Props.Counter(k, new Vector3(-3.4f, 0, -3.4f), 0f, 4f, WM.WoodLight, WM.Panel);
                Props.Computer(k, new Vector3(-2.4f, 1.06f, -3.25f), 180f); Props.Phone(k, new Vector3(-4.6f, 1.06f, -3.3f), 170f);
                Props.Real(k.root, "binder", new Vector3(-3.6f, 1.06f, -3.25f), 80f, 1f, null, false);
                Props.Real(k.root, "clipboard", new Vector3(-3.05f, 1.06f, -3.45f), 10f, 1f, null, false);
                Props.Bench(k, new Vector3(5.5f, 0, -5.4f), 180f);
                Props.Desk(k, new Vector3(-5.2f, 0, -0.6f), 180f); Props.Chair(k, new Vector3(-5.2f, 0, 0.2f), 0f);
                Props.Desk(k, new Vector3(-1.6f, 0, -0.6f), 180f); Props.Chair(k, new Vector3(-1.6f, 0, 0.2f), 0f);
                Props.Computer(k, new Vector3(-1.95f, 0.785f, -0.7f), 190f);
                Props.CorkBoard(k, new Vector3(2.6f, 1.6f, 1.52f), 180f, 1.8f, 1f, 11);
                Props.WallMap(k, new Vector3(-6f, 1.65f, 1.52f), 180f);
                Props.Real(k.root, "clock", new Vector3(-1.1f, 2.45f, 1.51f), 180f, 1f, null, false);
                for (int i = 0; i < 2; i++) Props.FilingCabinet(k, new Vector3(7.55f, 0, -2.6f + i * 0.5f), -90f);
                Props.CoffeeStation(k, new Vector3(7.6f, 0, -4.6f), 90f);
                Props.FlagStand(k, new Vector3(7f, 0, 0.9f), 30f);
                // Mercer's office (back right) and the holding cell (back left)
                Props.Desk(k, new Vector3(5.6f, 0, 4.4f), 0f); Props.Chair(k, new Vector3(5.6f, 0, 5.2f), 180f);
                Props.Real(k.root, "drawercab", new Vector3(7.55f, 0, 3f), -90f, 0.72f);
                Props.Shelf(k, new Vector3(3.6f, 0, 5.3f), 90f, true, 1.2f, 9);   // case binders, clear of the office door (z 3.25-4.35)
                Props.JailBars(k, new Vector3(-8f, 0, 3.8f), new Vector3(-2f, 0, 3.8f), 2.6f);
                Partition(k, WM.PaintWhite, new Vector3(-2f, 0, 3.8f), new Vector3(-2f, 0, 6f), s.h);
                Props.Bed(k, new Vector3(-5f, 0, 5.2f), 90f, false);
                k.Finish();
                Refs.ashStation = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 3.9f, -6.2f)), k.root.rotation, "POLÍCIA DE ASHFORD", 7f, 0.8f, 40, new Color(0.9f, 0.92f, 0.95f), null);
                Props.Car(parent, WorldMap.Ground(new Vector2(839f, 24.0f), 0f), -90f, WM.CarPolice, true);   // kerb-side, clear of the sidewalk
                Props.Ammo(parent, k.World(new Vector3(7.55f, 1.34f, -2.1f)), 12);
                Props.Medkit(parent, k.World(new Vector3(-7.5f, 0.92f, -4.8f)));
            }

            // Copper Kettle — bar & restaurant
            {
                float d = 12f;
                var s = Spec("Copper Kettle", new Vector2(872f, NorthZ(d)), 0f, 16f, d, 3.8f, WM.BrickRed, WM.WallpaperRed, WM.FloorDark, WM.MetalRoof, RoofType.Flat);
                s.upper = 3.4f; s.awning = WM.AwningRed;
                s.front.Add(Opening.Door(-4f)); s.front.Add(Opening.Window(0f, 3.2f, 0.8f, 2.6f)); s.front.Add(Opening.Window(4.6f, 3.2f, 0.8f, 2.6f));
                s.back.Add(Opening.Door(5.6f)); s.left.Add(Opening.Window(1f, 1.4f));
                s.lightColor = new Color(1f, 0.78f, 0.52f); s.lightIntensity = 2.6f; s.lightCount = 3;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(-2.5f, 0, 3.2f), 0f, 8f, WM.WoodLight, WM.Wood);
                for (int i = 0; i < 6; i++) Props.BarStool(k, new Vector3(-5.6f + i * 1.25f, 0, 2.4f));
                Props.Shelf(k, new Vector3(-2.5f, 0, 5.7f), 180f, false, 6f, Props.NoGoods);
                for (int sh = 0; sh < 3; sh++) Props.Bottles(k, new Vector3(-2.5f, (PH.Has("shelfsteel2") ? 0.665f + sh * 0.507f : 0.62f + sh * 0.5f), 5.72f), 0f, 14, 70 + sh);
                Props.Real(k.root, "register", new Vector3(1.0f, 1.06f, 3.25f), 180f, 0.75f, null, false);
                Props.Stove(k, new Vector3(5.6f, 0, 5.5f), 180f); Props.FridgeUnit(k, new Vector3(7.3f, 0, 5.5f), 180f);
                for (int i = 0; i < 3; i++)
                {
                    float x = -5.4f + i * 3.6f;
                    Props.Table(k, new Vector3(x, 0, -3.6f), 0f, 1.2f, 0.8f);
                    Props.Chair(k, new Vector3(x, 0, -4.4f), 0f); Props.Chair(k, new Vector3(x, 0, -2.8f), 180f);
                }
                Props.Table(k, new Vector3(6f, 0, -0.6f), 0f, 1f, 1f); Props.Chair(k, new Vector3(6f, 0, -1.4f), 0f); Props.Chair(k, new Vector3(6f, 0, 0.2f), 180f);
                k.Box(WM.Wood, new Vector3(7.3f, 0.8f, -5.3f), new Vector3(1f, 1.6f, 0.6f));   // jukebox
                Prim.Part(k.root, PrimitiveType.Cube, new Vector3(7.3f, 1.1f, -5f), new Vector3(0.8f, 0.6f, 0.02f), WM.Neon, null, "jukebox_glow", false);
                Props.Real(k.root, "clock", new Vector3(-7.85f, 2.4f, -1f), 90f, 1f, null, false);
                Props.Real(k.root, "fan", new Vector3(0f, s.h - 0.52f, -1.5f), 0f, 1f, null, false);
                k.Finish();
                Refs.ashDiner = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 4.4f, -6.25f)), k.root.rotation, "COPPER KETTLE", 6.5f, 1.1f, 64, new Color(1f, 0.6f, 0.25f), null, true);
                Props.SignText(parent, k.World(new Vector3(0, 3.35f, -6.25f)), k.root.rotation, "BAR · RESTAURANTE · CAFÉ 24h", 5f, 0.35f, 30, new Color(0.95f, 0.9f, 0.8f), null);
                PointLight(parent, k.World(new Vector3(0, 4.2f, -7.2f)), new Color(1f, 0.55f, 0.25f), 12f, 1.8f);
            }

            // Tan's hardware store
            {
                float d = 10f;
                var s = Spec("Ferragens Tan", new Vector2(891f, NorthZ(d)), 0f, 10f, d, 3.4f, WM.SidingGrey, WM.Plaster, WM.Floor, WM.Shingles, RoofType.Gable);
                s.front.Add(Opening.Door(-2.5f)); s.front.Add(Opening.Window(1.8f, 2.6f, 0.8f, 2.4f));
                s.back.Add(new Opening { center = 2.6f, width = 1.0f, bottom = 1.2f, top = 2.0f });   // the back window the thief came through
                s.lightIntensity = 2.0f;
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int i = 0; i < 2; i++) Props.Shelf(k, new Vector3(-2.6f + i * 4f, 0, 2.2f), 0f, false, 2.4f, 30 + i);
                Props.Counter(k, new Vector3(2.4f, 0, -2.2f), 0f, 2.6f);
                Props.Crate(k, new Vector3(-3.8f, 0, -3.4f), 10f, 0.7f); Props.Barrel(k, new Vector3(-4.1f, 0, -2.2f), WM.Metal);
                Props.Cabinet(k, new Vector3(4.4f, 0, 3.8f), -90f, 1.1f, 1.8f, WM.Metal);
                k.Finish();
                Refs.ashHardware = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 2.92f, -5.25f)), k.root.rotation, "FERRAGENS TAN", 6f, 0.7f, 40, new Color(0.95f, 0.9f, 0.6f), WM.Sign);
            }

            // Lane's market
            {
                float d = 12f;
                var s = Spec("Mercado Lane", new Vector2(909f, NorthZ(d)), 0f, 14f, d, 3.8f, WM.SidingCream, WM.Plaster, WM.TileBeige, WM.MetalRoof, RoofType.Flat);
                s.front.Add(new Opening { center = 0f, width = 1.8f, top = 2.4f, door = true, doubleDoor = true });
                s.front.Add(Opening.Window(-4.4f, 3.4f, 0.7f, 2.7f)); s.front.Add(Opening.Window(4.4f, 3.4f, 0.7f, 2.7f));
                s.back.Add(Opening.Door(-5f)); s.fluorescent = true; s.lightCount = 3; s.lightColor = new Color(1f, 0.98f, 0.92f); s.lightIntensity = 2.4f;
                s.floorSurface = Surface.Tile;
                s.parapet = 1.8f; s.awning = WM.AwningGreen;
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int i = 0; i < 3; i++) Props.Shelf(k, new Vector3(-4.2f + i * 4.2f, 0, 1.6f), 0f, false, 3f, 40 + i);
                Props.Shelf(k, new Vector3(-4.2f, 0, 4.6f), 180f, false, 3f, 44);
                Props.Counter(k, new Vector3(4.6f, 0, -3.4f), 0f, 3f);
                Props.Real(k.root, "register", new Vector3(4.2f, 1.06f, -3.3f), 180f, 0.75f, null, false);
                Props.Cabinet(k, new Vector3(6.4f, 0, 3.2f), -90f, 1.2f, 1.9f, WM.Fridge); Props.Cabinet(k, new Vector3(6.4f, 0, 1.8f), -90f, 1.2f, 1.9f, WM.Fridge);
                for (int i = 0; i < 4; i++) Props.Crate(k, new Vector3(-6f + (i % 2) * 0.9f, (i / 2) * 0.8f, -4.8f), i * 9f, 0.7f);
                k.Finish();
                Refs.ashMarket = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 4.9f, -6.2f)), k.root.rotation, "MERCADO LANE", 9f, 1.1f, 56, new Color(0.25f, 0.45f, 0.3f), null);
            }

            // Voss Transportes — head office (two storeys of brick, the only one in town)
            {
                float d = 11f;
                var s = Spec("Voss Transportes — Escritório", new Vector2(930f, NorthZ(d)), 0f, 14f, d, 3.6f, WM.Brick, WM.PaintCream, WM.VinylWarm, WM.ConcreteDark, RoofType.Flat);
                s.ceiling = WM.CeilingTile;
                s.front.Add(new Opening { center = 0f, width = 1.6f, top = 2.4f, door = true, doubleDoor = true });
                s.front.Add(Opening.Window(-4.2f, 1.8f)); s.front.Add(Opening.Window(4.2f, 1.8f));
                s.right.Add(Opening.Window(0f, 1.4f)); s.fluorescent = true; s.lightCount = 2;
                s.upper = 3.3f; s.style = BuildingStyle.Office;   // offices upstairs, closed to the public
                var k = BuildingBuilder.Build(s, parent, doors);
                Partition(k, WM.PaintCream, new Vector3(-7, 0, 1.2f), new Vector3(7, 0, 1.2f), s.h, 0.7f, 1.1f);
                Props.Counter(k, new Vector3(0f, 0, -2.6f), 0f, 3.6f, WM.WoodLight, WM.Panel);
                Props.Computer(k, new Vector3(0.6f, 1.06f, -2.45f), 180f); Props.Phone(k, new Vector3(-0.9f, 1.06f, -2.5f), 170f);
                Props.Real(k.root, "armchairmod", new Vector3(-5.6f, 0, -4.4f), 60f, 1f);
                Props.Real(k.root, "armchairmod", new Vector3(-5.6f, 0, -2.8f), 110f, 1f);
                Props.Picture(k, new Vector3(-6.85f, 1.7f, -3.6f), 90f);
                // records room behind
                for (int i = 0; i < 5; i++) Props.FilingCabinet(k, new Vector3(-5.6f + i * 0.55f, 0, 5.1f), 180f);
                Props.Desk(k, new Vector3(4f, 0, 3.2f), 0f); Props.Chair(k, new Vector3(4f, 0, 4f), 180f);
                Props.Shelf(k, new Vector3(6.55f, 0, 3.4f), -90f, true, 2f, 51);
                k.Finish();
                Refs.vossOffice = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 7.4f, -5.7f)), k.root.rotation, "VOSS TRANSPORTES & LOGÍSTICA", 10f, 0.9f, 44, new Color(0.85f, 0.8f, 0.65f), null);
            }

            // Ashford Agro — the grain cooperative's office (a front)
            {
                float d = 10f;
                var s = Spec("Ashford Agro", new Vector2(951f, NorthZ(d)), 0f, 12f, d, 3.4f, WM.SidingYellow, WM.Plaster, WM.Floor, WM.Shingles, RoofType.Gable);
                s.front.Add(Opening.Door(-3f)); s.front.Add(Opening.Window(1.2f, 2.2f)); s.front.Add(Opening.Window(4f, 1.4f));
                s.lightIntensity = 1.8f;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Desk(k, new Vector3(2f, 0, 1.8f), 180f); Props.Chair(k, new Vector3(2f, 0, 2.6f), 180f);
                Props.FilingCabinet(k, new Vector3(5.5f, 0, 3.6f), -90f); Props.FilingCabinet(k, new Vector3(5.5f, 0, 3.0f), -90f);
                for (int i = 0; i < 6; i++) Props.HayBale(k, new Vector3(-4.2f + (i % 3) * 1.1f, (i / 3) * 0.55f, 3.6f), 0f);
                k.Finish();
                Refs.ashAgro = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 3.6f, -5.25f)), k.root.rotation, "ASHFORD AGRO — COOPERATIVA DE GRÃOS", 8f, 0.6f, 32, new Color(0.3f, 0.25f, 0.1f), WM.Sign);
            }

            // ---- south row
            // Pensão Ashford (rooms for travellers; Harper can sleep here)
            {
                float d = 10f;
                var s = Spec("Pensão Ashford", new Vector2(852f, SouthZ(d)), 180f, 14f, d, 3f, WM.SidingBlue, WM.Wallpaper, WM.Floor, WM.ShinglesRed, RoofType.Gable);
                s.front.Add(Opening.Door(-4.5f)); s.front.Add(Opening.Window(-1f)); s.front.Add(Opening.Window(2.4f)); s.front.Add(Opening.Window(5.2f));
                s.porch = true; s.porchDepth = 2f;
                var k = BuildingBuilder.Build(s, parent, doors);
                Partition(k, WM.Wallpaper, new Vector3(-2.6f, 0, -5f), new Vector3(-2.6f, 0, 5f), s.h, 0.3f, 1f);
                Props.Counter(k, new Vector3(-4.8f, 0, 1.6f), 90f, 2f, WM.WoodLight, WM.Panel);
                Props.Bed(k, new Vector3(4.8f, 0, 3.4f), 0f, false, true);   // Harper's rented room
                Props.Table(k, new Vector3(1.2f, 0, 3.6f), 0f, 0.8f, 0.6f); Props.Chair(k, new Vector3(1.2f, 0, 2.8f), 0f);
                Props.Cabinet(k, new Vector3(6.4f, 0, -0.6f), -90f, 0.9f, 1.8f);
                Props.Rug(k, new Vector3(3f, 0, 0.8f), 0f, new Vector2(2.4f, 1.6f), WM.FabricRed);
                k.Finish();
                Refs.ashInn = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 3.4f, -5.4f)), k.root.rotation, "PENSÃO ASHFORD — QUARTOS", 6f, 0.6f, 36, new Color(0.95f, 0.92f, 0.85f), WM.Sign);
                Props.Medkit(parent, k.World(new Vector3(6.3f, 1.85f, -0.6f)));
            }

            // Estrela Azul laundromat (Voss launders money through it)
            {
                float d = 9f;
                var s = Spec("Lavanderia Estrela Azul", new Vector2(872f, SouthZ(d)), 180f, 10f, d, 3.2f, WM.SidingSlate, WM.PaintBlue, WM.TileCheck, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Door(-3f)); s.front.Add(Opening.Window(1.6f, 3.6f, 0.7f, 2.5f));
                s.fluorescent = true; s.lightColor = new Color(0.9f, 0.95f, 1f); s.floorSurface = Surface.Tile;
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int i = 0; i < 5; i++) { k.Box(WM.White, new Vector3(-3.6f + i * 1.6f, 0.5f, 3.6f), new Vector3(1.2f, 1f, 0.9f)); k.Box(WM.Metal, new Vector3(-3.6f + i * 1.6f, 0.6f, 3.14f), new Vector3(0.5f, 0.5f, 0.02f), false); }
                Props.Bench(k, new Vector3(0f, 0, -1.2f), 0f);
                Props.Counter(k, new Vector3(3.6f, 0, 0.6f), 90f, 1.6f);
                k.Finish();
                Refs.ashLaundry = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 3.5f, -4.75f)), k.root.rotation, "LAVANDERIA ESTRELA AZUL", 6f, 0.6f, 36, new Color(0.3f, 0.5f, 0.9f), null, true);
            }

            // Pharmacy
            {
                float d = 10f;
                var s = Spec("Farmácia Ashford", new Vector2(889f, SouthZ(d)), 180f, 10f, d, 3.2f, WM.BrickPainted, WM.PaintWhite, WM.TileCheck, WM.Shingles, RoofType.Flat);
                s.upper = 3.2f; s.awning = WM.AwningGreen;
                s.front.Add(Opening.Door(2.6f)); s.front.Add(Opening.Window(-1.8f, 3.4f, 0.8f, 2.5f));
                s.fluorescent = true; s.floorSurface = Surface.Tile;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Shelf(k, new Vector3(-2.5f, 0, 2.5f), 0f, false, 3f, 60); Props.Shelf(k, new Vector3(2.5f, 0, 2.5f), 0f, false, 3f, 61);
                Props.Counter(k, new Vector3(0f, 0, 4f), 0f, 3f);
                k.Finish();
                Props.SignText(parent, k.World(new Vector3(0, 3.5f, -5.25f)), k.root.rotation, "FARMÁCIA", 5f, 0.7f, 40, new Color(0.2f, 0.7f, 0.3f), null, true);
                Props.Medkit(parent, k.World(new Vector3(0.6f, 1.06f, 4f)));
            }

            // Cinema Rex (closed since the mill shut)
            {
                float d = 12f;
                var s = Spec("Cinema Rex", new Vector2(908f, SouthZ(d)), 180f, 14f, d, 5f, WM.BrickRed, WM.WallpaperRed, WM.FloorDark, WM.ConcreteDark, RoofType.Flat);
                s.front.Add(new Opening { center = 0f, width = 2f, top = 2.5f, door = true, doubleDoor = true, locked = true, lockedMsg = "Fechado com corrente. \"CINEMA REX — FECHADO PARA REFORMA\", diz um cartaz amarelado de 1987." });
                s.lights = false;
                var k = BuildingBuilder.Build(s, parent, doors);
                k.Finish();
                Refs.ashCinema = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 4.4f, -6.4f)), k.root.rotation, "REX", 4f, 1.2f, 64, new Color(0.9f, 0.2f, 0.15f), null);
                Props.SignText(parent, k.World(new Vector3(0, 3.2f, -6.4f)), k.root.rotation, "FECHADO PARA REFORMA", 6f, 0.5f, 30, new Color(0.1f, 0.1f, 0.1f), WM.Sign);
            }

            // Courthouse and town hall (Judge Harlan Pike's office: warrants)
            {
                float d = 12f;
                var s = Spec("Fórum e Prefeitura", new Vector2(930f, SouthZ(d)), 180f, 16f, d, 4.2f, WM.Stone, WM.PaintCream, WM.FloorDark, WM.Shingles, RoofType.Gable);
                s.front.Add(new Opening { center = 0f, width = 2f, top = 2.7f, door = true, doubleDoor = true });
                s.front.Add(Opening.Window(-4.8f, 1.4f, 1f, 3.2f)); s.front.Add(Opening.Window(4.8f, 1.4f, 1f, 3.2f));
                s.porch = true; s.porchDepth = 2.2f; s.lightIntensity = 2f;
                var k = BuildingBuilder.Build(s, parent, doors);
                Partition(k, WM.PaintCream, new Vector3(-8, 0, 1f), new Vector3(8, 0, 1f), s.h, 0.5f, 1.3f);
                Props.Desk(k, new Vector3(0f, 0, 3.8f), 180f); Props.Chair(k, new Vector3(0f, 0, 4.6f), 180f);
                Props.Shelf(k, new Vector3(-5f, 0, 5.6f), 180f, true, 3f, 70); Props.Shelf(k, new Vector3(5f, 0, 5.6f), 180f, true, 3f, 71);
                Props.FlagStand(k, new Vector3(6.8f, 0, 4.8f), 0f);
                for (int r = 0; r < 3; r++) Props.Bench(k, new Vector3(-3.5f, 0, -4f + r * 1.5f), 180f);
                Props.Counter(k, new Vector3(4.2f, 0, -2.4f), 0f, 3f, WM.WoodLight, WM.Panel);
                k.Finish();
                Refs.ashCourt = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 4.6f, -6.3f)), k.root.rotation, "FÓRUM DO CONDADO — ASHFORD", 8f, 0.7f, 36, new Color(0.15f, 0.12f, 0.1f), WM.Sign);
            }
        }

        // ---------------- Ashford Fuel and Gus's garage at the west entrance
        void BuildAshGasAndGarage(Transform parent, List<DoorInteractable> doors)
        {
            Vector2 c = new Vector2(806f, 4f);
            var slab = Props.Standalone("AshForecourt", parent, c, 0f);
            slab.Box(WM.ConcreteDark, new Vector3(0, -0.25f, 0), new Vector3(30f, 0.6f, 20f));
            slab.Finish();
            Vegetation.I?.NoVegetation.Add(new Rect(c.x - 18f, c.y - 20f, 50f, 34f));
            var can = new Kit("AshCanopy", parent, new Vector3(c.x, slab.root.position.y, c.y + 2f), 0f);
            can.surface = Surface.Metal;
            foreach (var px in new[] { -6f, 6f }) foreach (var pz in new[] { -2.6f, 2.6f })
                    can.Box(WM.White, new Vector3(px, 2.6f, pz), new Vector3(0.35f, 5.2f, 0.35f));
            can.Box(WM.White, new Vector3(0, 5.4f, 0), new Vector3(16f, 0.5f, 8f), false);
            can.Box(WM.CarBlue, new Vector3(0, 5.4f, -4.02f), new Vector3(16.05f, 0.55f, 0.05f), false);
            can.Box(WM.CarBlue, new Vector3(0, 5.4f, 4.02f), new Vector3(16.05f, 0.55f, 0.05f), false);
            Props.GasPump(can, new Vector3(-3.5f, 0, 0), 0f);
            Props.GasPump(can, new Vector3(3.5f, 0, 0), 0f);
            can.Finish();
            Refs.ashPumps = can.root;
            Refs.ashGas = can.root;
            PointLight(parent, can.World(new Vector3(-3f, 5f, 0)), new Color(1f, 0.97f, 0.9f), 14f, 2.4f);
            PointLight(parent, can.World(new Vector3(3f, 5f, 0)), new Color(1f, 0.97f, 0.9f), 14f, 2.4f);
            Props.SignText(parent, can.World(new Vector3(0, 5.4f, 4.08f)), can.root.rotation * Quaternion.Euler(0, 180, 0), "ASHFORD FUEL", 5f, 0.5f, 40, new Color(0.95f, 0.95f, 0.98f), null);
            var ps = Props.Standalone("AshFuelSign", parent, new Vector2(792f, 14f), 0f);
            ps.Cyl(WM.Metal, Vector3.zero, 6f, 0.18f, true, 10);
            ps.Box(WM.White, new Vector3(0, 6.8f, 0), new Vector3(3.2f, 2f, 0.4f), false);
            ps.Finish();
            Props.SignText(parent, ps.World(new Vector3(0, 7.1f, 0.22f)), Quaternion.Euler(0, 180, 0), "ASHFORD FUEL", 3f, 0.7f, 50, new Color(0.15f, 0.25f, 0.6f), null);
            Props.SignText(parent, ps.World(new Vector3(0, 6.4f, 0.22f)), Quaternion.Euler(0, 180, 0), "DIESEL 1,09", 3f, 0.6f, 44, new Color(0.1f, 0.1f, 0.1f), null);

            // shop
            {
                var s = Spec("Loja do Posto Ashford", c + new Vector2(-2f, -10f), 180f, 12f, 8f, 3.3f, WM.SidingWhite, WM.Plaster, WM.Concrete, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Door(-3.4f)); s.front.Add(Opening.Window(1.6f, 4f, 0.8f, 2.5f));
                s.fluorescent = true; s.floorSurface = Surface.Concrete; s.lightColor = new Color(1f, 0.97f, 0.92f);
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(2.2f, 0, 1.2f), 0f, 3.6f);
                Props.Real(k.root, "register", new Vector3(2.6f, 1.06f, 1.3f), 0f, 0.75f, null, false);
                Props.Shelf(k, new Vector3(-2.8f, 0, 0.6f), 0f, false, 2.4f, 80); Props.Shelf(k, new Vector3(-2.8f, 0, 2.4f), 180f, false, 2.4f, 81);
                Props.Cabinet(k, new Vector3(5.4f, 0, 2.6f), -90f, 1.2f, 1.9f, WM.Fridge);
                k.Finish();
                Props.SignText(parent, k.World(new Vector3(0, 3.5f, -4.25f)), k.root.rotation, "CONVENIÊNCIA", 4f, 0.5f, 36, new Color(0.15f, 0.25f, 0.6f), WM.Sign);
            }

            // Gus's garage
            {
                var s = Spec("Oficina do Gus", new Vector2(830f, -6f), 180f, 11f, 12f, 4.4f, WM.RustMetal, WM.ConcreteDark, WM.ConcreteDark, WM.MetalRoof, RoofType.Shed);
                s.front.Add(Opening.Hole(-1.5f, 4.4f, 3.6f)); s.front.Add(Opening.Door(3.6f));
                s.floorSurface = Surface.Concrete; s.fluorescent = true; s.lightColor = new Color(1f, 0.95f, 0.85f);
                var k = BuildingBuilder.Build(s, parent, doors);
                // hydraulic lift with a car on it, workbench, tyres, the service ledger
                k.Box(WM.Metal, new Vector3(-1.5f, 0.05f, 1.2f), new Vector3(3.2f, 0.1f, 5f));
                k.Box(WM.Metal, new Vector3(-3f, 0.9f, 1.2f), new Vector3(0.25f, 1.8f, 0.25f)); k.Box(WM.Metal, new Vector3(0f, 0.9f, 1.2f), new Vector3(0.25f, 1.8f, 0.25f));
                Props.Counter(k, new Vector3(4.6f, 0, 2.6f), -90f, 3f, WM.Metal, WM.RustMetal);
                Props.Shelf(k, new Vector3(4.9f, 0, -2.4f), -90f, false, 2f, 90);
                for (int i = 0; i < 4; i++) k.mb.Cylinder(WM.Tire, new Vector3(2.6f, i * 0.24f, 5.2f), 0.24f, 0.38f, 0.38f, 12, true);
                Props.Barrel(k, new Vector3(-4.8f, 0, 5f)); Props.Barrel(k, new Vector3(-4.1f, 0, 5.3f), WM.CarRed);
                Props.Desk(k, new Vector3(3.8f, 0, -4.4f), 0f); Props.Chair(k, new Vector3(3.8f, 0, -3.6f), 180f);
                k.Finish();
                Refs.ashGarage = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 4.3f, -6.2f)), k.root.rotation, "OFICINA DO GUS — MECÂNICA E GUINCHO", 8f, 0.7f, 36, new Color(0.95f, 0.85f, 0.3f), WM.Sign);
                // Thomas Reed's sedan, towed here (yard beside the garage)
                var rc = Props.Car(parent, WorldMap.Ground(new Vector2(841f, -9f), 0f), 8f, WM.CarBlue);
                Refs.reedCar = rc != null ? rc.transform.position : WorldMap.Ground(new Vector2(841f, -9f));
                Props.Ammo(parent, k.World(new Vector3(4.9f, 1.05f, -2.4f)), 10);
            }
        }

        // ---------------- Elm Street houses (Thomas and Ellen Reed live on the east side)
        void BuildAshResidential(Transform parent, List<DoorInteractable> doors)
        {
            var mats = new[] { WM.SidingWhite, WM.SidingCream, WM.SidingBlue, WM.SidingSlate, WM.SidingSage, WM.BrickRed, WM.SidingWhite, WM.SidingYellow };
            float[] zs = { 50f, 74f, 98f, 122f };
            int idx = 0;
            for (int side = 0; side < 2; side++)
                for (int i = 0; i < zs.Length; i++, idx++)
                {
                    bool east = side == 1;
                    float roadX = Mathf.Lerp(990f, 992f, Mathf.InverseLerp(60f, 100f, zs[i]));
                    Vector2 pos = new Vector2(east ? roadX + 14.5f : roadX - 14.5f, zs[i]);
                    bool reed = east && i == 2;
                    var s = Spec(reed ? "Casa dos Reed" : "Casa", pos, east ? 90f : -90f, 10f, 9f, 2.9f, mats[idx], idx % 2 == 0 ? WM.Wallpaper : WM.Plaster, WM.Floor,
                        idx % 3 == 0 ? WM.ShinglesRed : idx % 3 == 1 ? WM.Shingles : WM.ShinglesBrown, RoofType.Gable);
                    s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3f)); s.front.Add(Opening.Window(3f));
                    HouseSideWindows(s); s.back.Add(Opening.Door(2.5f)); s.back.Add(Opening.Window(-2.5f));
                    s.porch = true; s.lightIntensity = 2f;
                    var k = BuildingBuilder.Build(s, parent, doors);
                    HouseInterior(k, s, 300 + idx * 11, false);
                    if (reed)
                    {
                        // the study Thomas worked in: desk, files, a ransacked cabinet
                        Props.Desk(k, new Vector3(3.2f, 0, 2.4f), 90f);
                        Props.FilingCabinet(k, new Vector3(4.55f, 0, 1.2f), -90f);
                        for (int p = 0; p < 6; p++) k.Box(WM.Paper, new Vector3(1.4f + p * 0.35f, 0.01f, 1.0f + (p % 3) * 0.3f), new Vector3(0.21f, 0.004f, 0.29f), false, p * 23f);
                        Refs.reedHouse = k.root;
                    }
                    Props.Mailbox(k, new Vector3(3.5f, 0, -9f), 0f);
                    k.Finish();
                    if (i % 2 == 0) Props.Car(parent, WorldMap.Ground(pos + new Vector2(east ? -7.5f : 7.5f, 6.5f), 0f), east ? 180f : 0f, idx % 2 == 0 ? WM.CarRed : WM.CarWhite);
                    if (i == 1 && !east) Props.Ammo(parent, k.World(new Vector3(-2.3f, 0.8f, -0.5f)), 8);
                }
            Props.Fence(parent, new Vector2(1000f, 40f), new Vector2(1000f, 136f), WM.Wood);
            Props.Fence(parent, new Vector2(982f, 40f), new Vector2(982f, 136f), WM.Wood);
        }

        // ---------------- industrial district: Voss Transportes depot no. 3, Ashford Agro's warehouse, sheds, truck yard
        void BuildAshIndustrial(Transform parent, List<DoorInteractable> doors)
        {
            // Warehouse 1 — Ashford Agro (front faces the railway street, east)
            {
                var s = Spec("Armazém 1 — Ashford Agro", new Vector2(948f, -58f), -90f, 22f, 15f, 6.5f, WM.MetalRoof, WM.ConcreteDark, WM.ConcreteDark, WM.RustMetal, RoofType.Gable);
                s.front.Add(Opening.Hole(-4f, 4.4f, 4.2f)); s.front.Add(Opening.Door(5f));
                s.floorSurface = Surface.Concrete; s.fluorescent = true; s.lightIntensity = 1.6f;
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int i = 0; i < 12; i++) Props.HayBale(k, new Vector3(-8f + (i % 4) * 1.2f, (i / 4) * 0.55f, 5.5f), 0f);
                for (int i = 0; i < 8; i++) Props.Crate(k, new Vector3(3f + (i % 4) * 1.1f, (i / 4) * 0.8f, 5.6f), i * 6f);
                k.Finish();
                Refs.warehouse1 = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 6.2f, -7.7f)), k.root.rotation, "ASHFORD AGRO — GRÃOS", 8f, 0.8f, 40, new Color(0.9f, 0.85f, 0.7f), null);
            }
            // Depot 3 — Voss Transportes (front faces north, onto the yard)
            {
                var s = Spec("Depósito 3 — Voss Transportes", WorldMap.AshWarehouse3, 180f, 26f, 18f, 7f, WM.MetalRoof, WM.ConcreteDark, WM.ConcreteDark, WM.RustMetal, RoofType.Gable);
                s.front.Add(new Opening { center = -4f, width = 4.6f, top = 4.4f, door = true, doubleDoor = true, locked = true, keyId = "wh3_key", lockedMsg = "O portão de carga está trancado por dentro. A porta lateral talvez ceda." });
                s.front.Add(Opening.Door(7f));
                s.right.Add(Opening.Door(-4f)); s.back.Add(Opening.Window(4f, 2f, 2.6f, 3.8f)); s.back.Add(Opening.Window(-6f, 2f, 2.6f, 3.8f));
                s.floorSurface = Surface.Concrete; s.fluorescent = true; s.lightIntensity = 1.4f; s.lightCount = 3;
                int c0 = doors.Count;
                var k = BuildingBuilder.Build(s, parent, doors);
                if (doors.Count >= c0 + 2) { var d1 = doors[c0]; var d2 = doors[c0 + 1]; d1.partner = d2; d2.partner = d1; Refs.wh3Gate = d1; }
                // racks of crates (seed sacks on top, rifles below), a forklift, the office cubicle
                for (int r = 0; r < 3; r++)
                    for (int i = 0; i < 6; i++) Props.Crate(k, new Vector3(-10f + i * 1.15f, (i % 2) * 0.8f, 2f + r * 2.4f), i * 5f + r * 11f);
                for (int i = 0; i < 4; i++) Props.Barrel(k, new Vector3(9f + (i % 2) * 0.7f, 0, 6.5f + (i / 2) * 0.7f));
                k.Box(WM.CarRed, new Vector3(4f, 0.7f, 3f), new Vector3(1.2f, 1.4f, 2.2f));
                k.Box(WM.Metal, new Vector3(4f, 1.6f, 1.6f), new Vector3(1.0f, 3.2f, 0.12f));
                Partition(k, WM.Panel, new Vector3(7f, 0, -1f), new Vector3(13f, 0, -1f), 2.8f, 0.3f, 1f);
                Partition(k, WM.Panel, new Vector3(7f, 0, -1f), new Vector3(7f, 0, -9f), 2.8f, 0.6f, 1f);
                Props.Desk(k, new Vector3(10f, 0, -4f), 90f); Props.Chair(k, new Vector3(9.2f, 0, -4f), 90f);
                Props.FilingCabinet(k, new Vector3(12.5f, 0, -2f), -90f);
                // the stain the clean-up missed, and a hose
                k.Box(WM.Blood, new Vector3(-2.4f, 0.006f, -3.6f), new Vector3(1.3f, 0.01f, 0.9f), false, 20f);
                k.Box(WM.Blood, new Vector3(-1.5f, 0.006f, -4.6f), new Vector3(0.5f, 0.01f, 0.3f), false, 70f);
                k.Finish();
                Refs.warehouse3 = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 6.8f, -9.2f)), k.root.rotation, "VOSS TRANSPORTES — DEPÓSITO 3", 9f, 0.9f, 44, new Color(0.9f, 0.88f, 0.8f), null);
                PointLight(parent, k.World(new Vector3(0, 5.5f, -10.5f)), new Color(1f, 0.85f, 0.6f), 18f, 2.2f);
                // the box truck that moves the cargo at night (Q-17)
                var tr = Props.Standalone("CaminhaoQ17", parent, WorldMap.AshWarehouse3 + new Vector2(12f, 18f), 180f);
                tr.Box(WM.White, new Vector3(0, 2f, -1f), new Vector3(2.5f, 2.6f, 6f));
                tr.Box(WM.CarWhite, new Vector3(0, 1.3f, 2.9f), new Vector3(2.3f, 1.8f, 1.9f));
                tr.Box(WM.Glass, new Vector3(0, 1.85f, 3.86f), new Vector3(2f, 0.7f, 0.04f), false);
                foreach (float wx in new[] { -1.05f, 1.05f }) foreach (float wz in new[] { -2.6f, 0.2f, 2.9f })
                        tr.mb.Cylinder(WM.Tire, new Vector3(wx > 0 ? wx - 0.14f : wx - 0.14f, 0.48f, wz), 0.28f, 0.48f, 0.48f, 12, true, Quaternion.Euler(0, 0, 90));
                tr.Finish();
                Props.SignText(parent, tr.World(new Vector3(1.27f, 2.4f, -1f)), tr.root.rotation * Quaternion.Euler(0, -90, 0), "VOSS TRANSPORTES  Q-17", 4f, 0.5f, 32, new Color(0.2f, 0.25f, 0.35f), null);
                Refs.smuggleTruck = tr.root.position;
            }
            // sheds, office trailer, yard fence with the gate on the railway street
            {
                var s = Spec("Galpão", new Vector2(1024f, -66f), 200f, 8f, 6f, 3.6f, WM.RustMetal, WM.Plank, WM.ConcreteDark, WM.RustMetal, RoofType.Shed);
                s.front.Add(Opening.Hole(0f, 3f, 3f)); s.lights = false; s.floorSurface = Surface.Concrete;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Crate(k, new Vector3(-2f, 0, 1.5f), 10f); Props.Barrel(k, new Vector3(2.4f, 0, 1.8f));
                k.Finish();
            }
            {
                var s = Spec("Escritório do Pátio", new Vector2(1012f, -82f), 180f, 7f, 3.2f, 2.6f, WM.SidingGrey, WM.Panel, WM.Vinyl, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Door(-2f)); s.front.Add(Opening.Window(1.2f, 1.6f));
                s.fluorescent = true;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Desk(k, new Vector3(1.4f, 0, 0.6f), 0f); Props.Chair(k, new Vector3(1.4f, 0, -0.2f), 0f);
                Props.CorkBoard(k, new Vector3(-1f, 1.6f, 1.48f), 180f, 1.2f, 0.8f, 21);
                k.Finish();
                Refs.yardOffice = k.root;
            }
            Props.Fence(parent, new Vector2(972f, -86f), new Vector2(972f, -118f), WM.Metal);
            Props.Fence(parent, new Vector2(972f, -118f), new Vector2(1010f, -118f), WM.Metal);
            Props.Fence(parent, new Vector2(1004f, -80f), new Vector2(1018f, -86f), WM.Metal);
            for (int i = 0; i < 3; i++) Props.Car(parent, WorldMap.Ground(new Vector2(960f + i * 4.5f, -82f), 0f), 90f, i == 1 ? WM.CarWhite : WM.CarRed, false, false, true);
            for (float x = 960f; x < 1012f; x += 26f) Props.StreetLamp(parent, new Vector2(x, -74f), 0f);
            Vegetation.I?.NoVegetation.Add(new Rect(930f, -125f, 110f, 80f));
        }

        // ---------------- Malcolm Voss's house on the hill: wall, gate and gatehouse, mansion, garage, back gate to the woods
        void BuildVossEstate(Transform parent, List<DoorInteractable> doors)
        {
            Vector2 c = WorldMap.VossEstate;
            float half = 32f, wallH = 2.8f;
            var wk = Props.Standalone("MuroVoss", parent, c, 0f);
            float y0 = wk.root.position.y;
            void Wall(Vector2 a, Vector2 b)
            {
                float len = Vector2.Distance(a, b); int n = Mathf.CeilToInt(len / 4f);
                for (int i = 0; i < n; i++)
                {
                    Vector2 p0 = Vector2.Lerp(a, b, i / (float)n), p1 = Vector2.Lerp(a, b, (i + 1) / (float)n), m = (p0 + p1) * 0.5f;
                    float g = WorldMap.GroundHeight(c.x + m.x, c.y + m.y) - y0;
                    bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.y - a.y);
                    wk.Box(WM.Stone, new Vector3(m.x, g + wallH * 0.5f - 0.4f, m.y), alongX ? new Vector3(Vector2.Distance(p0, p1) + 0.05f, wallH + 0.8f, 0.5f) : new Vector3(0.5f, wallH + 0.8f, Vector2.Distance(p0, p1) + 0.05f));
                }
            }
            Wall(new Vector2(-half, -half), new Vector2(-4f, -half));       // south wall, west of the gate
            Wall(new Vector2(4f, -half), new Vector2(half, -half));         // east of the gate
            Wall(new Vector2(half, -half), new Vector2(half, half));
            Wall(new Vector2(-half, half), new Vector2(half, half));
            Wall(new Vector2(-half, -half), new Vector2(-half, 24f));       // west wall up to the back gate
            Wall(new Vector2(-half, 28f), new Vector2(-half, half));
            wk.Finish();
            // main gate (iron, closed until opened by the story)
            var gate = Props.Standalone("PortaoVoss", parent, c + new Vector2(0f, -half), 0f);
            for (int i = -9; i <= 9; i++) gate.Box(WM.Black, new Vector3(i * 0.42f, 1.4f, 0), new Vector3(0.06f, 2.8f, 0.06f), false);
            gate.Box(WM.Black, new Vector3(0, 2.7f, 0), new Vector3(8f, 0.12f, 0.1f), false);
            gate.Box(WM.Black, new Vector3(0, 0.3f, 0), new Vector3(8f, 0.12f, 0.1f), false);
            gate.Collider(new Vector3(0, 1.5f, 0), new Vector3(8f, 3f, 0.3f), Quaternion.identity, Surface.Metal);
            gate.Finish();
            Refs.vossGatehouse = null;
            Refs.vossGate = null;
            vossGateObj = gate.root.gameObject;
            // back gate: a rusted service door in the west wall (forced in mission 6)
            var bg = Props.Standalone("PortaoFundosVoss", parent, c + new Vector2(-half, 26f), 90f);
            bg.Box(WM.RustMetal, new Vector3(0, 1.2f, 0), new Vector3(4f, 2.4f, 0.12f));
            bg.Finish();
            vossBackGateObj = bg.root.gameObject;
            Refs.vossBackGate = WorldMap.Ground(c + new Vector2(-half - 2f, 26f));

            // gatehouse
            {
                var s = Spec("Guarita", c + new Vector2(-8f, -half + 5f), 0f, 4f, 4f, 2.6f, WM.Stone, WM.PaintCream, WM.Vinyl, WM.ShinglesRed, RoofType.Flat);
                s.front.Add(Opening.Door(0.8f)); s.left.Add(Opening.Window(0f, 1.6f)); s.right.Add(Opening.Window(0f, 1.6f));
                s.fluorescent = true;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Desk(k, new Vector3(-0.6f, 0, 1f), 0f); Props.Chair(k, new Vector3(-0.6f, 0, 0.2f), 0f);
                Props.Phone(k, new Vector3(-0.3f, 0.785f, 1.1f), 180f);
                k.Finish();
                Refs.vossGatehouse = k.root;
            }
            // mansion
            {
                var s = Spec("Casa de Malcolm Voss", c + new Vector2(0f, 10f), 0f, 22f, 14f, 3.6f, WM.SidingWhite, WM.Wallpaper, WM.FloorDark, WM.ShinglesRed, RoofType.Gable);
                s.roofPitch = 0.45f;
                s.front.Add(new Opening { center = 0f, width = 1.9f, top = 2.6f, door = true, doubleDoor = true });
                for (int i = 0; i < 4; i++) { float x = -9f + i * (i < 2 ? 4f : 4f) + (i >= 2 ? 6f : 0f); s.front.Add(Opening.Window(x, 1.4f, 0.9f, 2.6f)); }
                s.back.Add(Opening.Door(-6f)); s.back.Add(Opening.Window(2f, 1.4f)); s.back.Add(Opening.Window(7f, 1.4f));
                s.left.Add(Opening.Window(-2f, 1.4f)); s.right.Add(Opening.Window(2f, 1.4f));
                s.porch = true; s.porchDepth = 3f; s.lightIntensity = 2.4f; s.lightCount = 4; s.lightColor = new Color(1f, 0.86f, 0.66f);
                var k = BuildingBuilder.Build(s, parent, doors);
                float H = s.h;
                // hall in the middle, living room west, Voss's study east (with the safe), dining room at the back
                Partition(k, WM.Wallpaper, new Vector3(-3f, 0, -7f), new Vector3(-3f, 0, 2f), H, 0.45f, 1.4f);
                Partition(k, WM.WallpaperRed, new Vector3(3f, 0, -7f), new Vector3(3f, 0, 2f), H, 0.55f, 1.1f);
                Partition(k, WM.Wallpaper, new Vector3(-11f, 0, 2f), new Vector3(11f, 0, 2f), H, 0.5f, 1.6f);
                // living room
                Props.Sofa(k, new Vector3(-8f, 0, -3f), 90f, WM.Leather); Props.Sofa(k, new Vector3(-5.5f, 0, -0.8f), 180f, WM.Leather);
                Props.Rug(k, new Vector3(-7f, 0, -3f), 0f, new Vector2(3.4f, 2.4f), WM.FabricRed);
                Props.Fireplace(k, new Vector3(-10.6f, 0, -3f), 90f, true);
                Props.Shelf(k, new Vector3(-7f, 0, 1.7f), 180f, true, 3f, 91);
                // study
                Props.Desk(k, new Vector3(7f, 0, -1.5f), 180f); Props.Chair(k, new Vector3(7f, 0, -0.7f), 180f);
                Props.Real(k.root, "armchairmod", new Vector3(5f, 0, -4.5f), 40f, 1f);
                Props.Shelf(k, new Vector3(10.6f, 0, -3.5f), -90f, true, 3f, 92);
                k.Box(WM.Metal, new Vector3(9.8f, 0.55f, 1.4f), new Vector3(0.9f, 1.1f, 0.7f));      // the safe
                k.Box(WM.Chrome, new Vector3(9.8f, 0.7f, 1.04f), new Vector3(0.18f, 0.18f, 0.02f), false);
                Props.Picture(k, new Vector3(3.15f, 1.7f, -3f), 90f);
                Props.CorkBoard(k, new Vector3(5.5f, 1.6f, 1.88f), 180f, 1.4f, 0.8f, 33);
                // dining room
                Props.Table(k, new Vector3(0f, 0, 4.6f), 0f, 4f, 1.2f, WM.Wood);
                for (int i = 0; i < 3; i++) { Props.Chair(k, new Vector3(-1.4f + i * 1.4f, 0, 3.7f), 0f); Props.Chair(k, new Vector3(-1.4f + i * 1.4f, 0, 5.5f), 180f); }
                Props.Cabinet(k, new Vector3(-9.6f, 0, 6.4f), 180f, 1.4f, 1.9f, WM.Wood);
                k.Finish();
                Refs.vossMansion = k.root;
            }
            // garage and the black sedan
            {
                var s = Spec("Garagem Voss", c + new Vector2(20f, -14f), 0f, 9f, 7f, 3f, WM.SidingWhite, WM.Plaster, WM.Concrete, WM.ShinglesRed, RoofType.Flat);
                s.front.Add(Opening.Hole(0f, 3.4f, 2.6f)); s.lights = false; s.floorSurface = Surface.Concrete;
                var k = BuildingBuilder.Build(s, parent, doors);
                k.Finish();
                Props.Car(parent, WorldMap.Ground(c + new Vector2(20f, -13f), 0f), 180f, WM.Black);
            }
            for (int i = 0; i < 4; i++) Props.StreetLamp(parent, c + new Vector2(i % 2 == 0 ? -10f : 10f, i < 2 ? -20f : -4f), 0f);
            Props.Fence(parent, c + new Vector2(-24f, 18f), c + new Vector2(-14f, 18f), WM.Wood);
            Vegetation.I?.NoVegetation.Add(new Rect(c.x - half - 3f, c.y - half - 3f, half * 2f + 6f, half * 2f + 6f));
        }

        GameObject vossGateObj, vossBackGateObj;

        /// <summary>Opens Voss's main gate (warrant / siege) or the back gate (forced). Called by chapter 3.</summary>
        public void OpenVossGate(bool main) { var g = main ? vossGateObj : vossBackGateObj; if (g != null) g.SetActive(false); }

        // ---------------- Hollow Creek: a farm nobody works any more, where the trucks stop on the way south
        void BuildHollowCreek(Transform parent, List<DoorInteractable> doors)
        {
            Vector2 f = WorldMap.HollowCreek;
            {
                var s = Spec("Casa de Hollow Creek", f + new Vector2(-12f, 6f), 20f, 10f, 8f, 2.8f, WM.SidingGrey, WM.Plaster, WM.Floor, WM.Shingles, RoofType.Gable);
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3f)); s.back.Add(Opening.Window(2f));
                s.porch = true; s.lightIntensity = 1.2f; s.flicker = true;
                var k = BuildingBuilder.Build(s, parent, doors);
                HouseInterior(k, s, 517, true);
                k.Finish();
                Refs.hollowHouse = k.root;
            }
            {
                var s = Spec("Celeiro de Hollow Creek", f + new Vector2(12f, -8f), 20f, 14f, 18f, 6f, WM.BarnRed, WM.Plank, WM.Plank, WM.MetalRoof, RoofType.Gambrel);
                s.front.Add(new Opening { center = 0f, width = 4f, top = 4f, door = true, doubleDoor = true });
                s.left.Add(Opening.Door(-5f)); s.lightIntensity = 1.2f; s.floorSurface = Surface.Wood;
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int i = 0; i < 8; i++) Props.HayBale(k, new Vector3(-5.5f + (i % 4) * 1.2f, (i / 4) * 0.55f, 7.4f), 0f);
                for (int i = 0; i < 6; i++) Props.Crate(k, new Vector3(3f + (i % 3) * 1.1f, (i / 3) * 0.8f, 6.6f), i * 8f);
                Props.Chair(k, new Vector3(-3.5f, 0, 2f), 30f);   // where Thomas Reed is held
                k.Box(WM.Rope, new Vector3(-3.5f, 0.5f, 2.3f), new Vector3(0.5f, 0.05f, 0.05f), false);
                k.Finish();
                Refs.hollowBarn = k.root;
            }
            Props.Silo(parent, f + new Vector2(28f, 4f));
            Props.Fence(parent, f + new Vector2(-30f, -24f), f + new Vector2(20f, -26f), WM.Wood, true);
            Props.Car(parent, WorldMap.Ground(f + new Vector2(-2f, -12f), 0f), 110f, WM.CarRed, false, false, true);
            Props.Tractor(parent, f + new Vector2(-22f, -10f), 200f);
            var mk = Props.Standalone("HollowMail", parent, new Vector2(1098f, -238f), 30f);
            Props.Mailbox(mk, Vector3.zero, 0f); mk.Finish();
            Props.RoadSign(parent, new Vector2(1094f, -228f), 210f, "HOLLOW CREEK\nPROPRIEDADE PARTICULAR");
            // the old sawmill on the logging road
            {
                Vector2 m = WorldMap.Sawmill;
                var s = Spec("Serraria Abandonada", m, 35f, 16f, 10f, 5f, WM.Plank, WM.Plank, WM.Plank, WM.RustMetal, RoofType.Shed);
                s.front.Add(Opening.Hole(-3f, 5f, 4f)); s.back.Add(Opening.Hole(4f, 2f, 2.4f));
                s.lights = false; s.brokenGlass = true; s.floorSurface = Surface.Wood;
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int i = 0; i < 5; i++) k.mb.Cylinder(WM.Log, new Vector3(-5f, 0.3f + (i % 2) * 0.55f, -2f + i * 0.6f), 6f, 0.28f, 0.26f, 8, true, Quaternion.Euler(0, 0, 90));
                Props.Crate(k, new Vector3(4f, 0, 2.5f), 15f); Props.Crate(k, new Vector3(5.1f, 0, 2.6f), 35f); Props.Crate(k, new Vector3(4.5f, 0.8f, 2.5f), 5f, 0.6f);
                k.Finish();
                Refs.sawmill = k.root;
            }
            Refs.ashCheckpoint = WorldMap.Ground(new Vector2(1066f, -182f));
        }

        // ---------------- the Mill Road farms and the hiker's car on the river trail
        void BuildAshCountryside(Transform parent, List<DoorInteractable> doors)
        {
            var farms = new[] { (WorldMap.AshFarmA, 30f, WM.SidingWhite, "Sítio Kowalski", 611), (WorldMap.AshFarmB, -20f, WM.SidingYellow, "Sítio Brennan", 622) };
            foreach (var fm in farms)
            {
                var s = Spec(fm.Item4, fm.Item1, fm.Item2, 9f, 8f, 2.8f, fm.Item3, WM.Wallpaper, WM.Floor, WM.Shingles, RoofType.Gable);
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-2.6f)); s.front.Add(Opening.Window(2.6f)); s.back.Add(Opening.Door(2f));
                s.porch = true;
                var k = BuildingBuilder.Build(s, parent, doors);
                HouseInterior(k, s, fm.Item5, false);
                k.Finish();
                var b = Props.Standalone(fm.Item4 + "_Celeiro", parent, fm.Item1 + new Vector2(16f, 8f), fm.Item2);
                b.Box(WM.BarnRed, new Vector3(0, 2f, 0), new Vector3(8f, 4f, 10f));
                b.Box(WM.MetalRoof, new Vector3(0, 4.3f, 0), new Vector3(8.6f, 0.3f, 10.6f), false);
                b.Finish();
                Props.Fence(parent, fm.Item1 + new Vector2(-14f, -12f), fm.Item1 + new Vector2(24f, -14f), WM.Wood);
                Props.Fence(parent, fm.Item1 + new Vector2(24f, -14f), fm.Item1 + new Vector2(26f, 18f), WM.Wood);
            }
            Props.Tractor(parent, WorldMap.AshFarmA + new Vector2(-10f, 10f), 120f);
            // hiker's car, left at the end of the river trail
            var hc = Props.Car(parent, WorldMap.Ground(new Vector2(806f, 206f), 0f), 35f, WM.CarRed);
            Refs.hikerCar = hc != null ? hc.transform.position : WorldMap.Ground(new Vector2(806f, 206f));
        }
    }
}
