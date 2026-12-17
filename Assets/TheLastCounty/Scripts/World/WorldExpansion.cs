using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Phase 2 of the county: new neighbourhoods built only on free land, so every mission site, interactable and saved
    /// position keeps its place. Ashford grows south (Maple Street, behind the shops) and north (Oak Street, the back
    /// lane of Main Street), and gets a diner and a motel at its east exit on Route 9. Blackwood grows a little: a
    /// back street with two houses, one more house on the main road and a mechanic's shop. Route 9 gets a tyre shop
    /// past the Petro 9, lit junctions at the town entrances and speed and direction signs. Rural stretches stay dark.
    /// </summary>
    public partial class WorldBuilder
    {
        /// <summary>A family house in the style of Elm Street: porch, furnished rooms, mailbox at the front yard.</summary>
        Kit ExpansionHouse(Transform parent, List<DoorInteractable> doors, string name, Vector2 pos, float rot, Material outer, Material inner, Material roof, int seed)
        {
            var s = Spec(name, pos, rot, 10f, 9f, 2.9f, outer, inner, WM.Floor, roof, RoofType.Gable);
            s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3f)); s.front.Add(Opening.Window(3f));
            s.left.Add(Opening.Window(-1.5f)); s.right.Add(Opening.Window(1.5f)); s.back.Add(Opening.Door(2.5f)); s.back.Add(Opening.Window(-2.5f));
            s.porch = true; s.lightIntensity = 2f;
            var k = BuildingBuilder.Build(s, parent, doors);
            HouseInterior(k, s, seed, false);
            Props.Mailbox(k, new Vector3(3.5f, 0, -9f), 0f);
            k.Finish();
            Track(k, s);
            return k;
        }

        void Track(Kit k, BuildingSpec s) { Refs.expansion.Add(k.root); Refs.expansionSize.Add(new Vector2(s.w, s.d)); }

        // ------------------------------------------------------------------ Ashford

        void BuildAshExpansion(Transform parent, List<DoorInteractable> doors)
        {
            var sidings = new[] { WM.SidingYellow, WM.SidingWhite, WM.SidingGreen, WM.SidingBlue, WM.SidingGrey, WM.SidingWhite, WM.SidingYellow, WM.SidingBlue };
            int n = 0;

            // ---------------- Maple Street: south of Main Street, from the railway street to a turning circle by the garage
            foreach (float x in new[] { 872f, 897f, 922f, 947f })
            {
                ExpansionHouse(parent, doors, "Casa — Rua Maple", new Vector2(x, -20f), 0f, sidings[n % sidings.Length], n % 2 == 0 ? WM.Wallpaper : WM.Plaster,
                    n % 3 == 0 ? WM.ShinglesRed : WM.Shingles, 700 + n * 13);
                n++;
            }
            foreach (float x in new[] { 872f, 897f, 922f })
            {
                ExpansionHouse(parent, doors, "Casa — Rua Maple", new Vector2(x, -48f), 180f, sidings[n % sidings.Length], n % 2 == 0 ? WM.Wallpaper : WM.Plaster,
                    n % 3 == 0 ? WM.ShinglesRed : WM.Shingles, 700 + n * 13);
                n++;
            }
            foreach (float x in new[] { 884.5f, 909.5f, 934.5f }) Props.StreetLamp(parent, new Vector2(x, -29f), 180f);
            foreach (float x in new[] { 884.5f, 909.5f }) Props.StreetLamp(parent, new Vector2(x, -39.5f), 0f);
            Props.Car(parent, WorldMap.Ground(new Vector2(879.5f, -24.5f), 0f), 180f, WM.CarBlue);
            Props.Car(parent, WorldMap.Ground(new Vector2(904.5f, -43f), 0f), 0f, WM.CarWhite, false, false, true);
            Props.RoadSign(parent, new Vector2(957f, -27f), 90f, "RUA MAPLE ←\nRESIDENCIAL");

            // ---------------- Oak Street: the lane behind Main Street's north row, from the Mill Road to the edge of Elm Street
            foreach (float x in new[] { 858f, 882f, 906f, 930f, 954f })
            {
                ExpansionHouse(parent, doors, "Casa — Rua Oak", new Vector2(x, 77f), 0f, sidings[n % sidings.Length], n % 2 == 0 ? WM.Plaster : WM.Wallpaper,
                    n % 3 == 0 ? WM.Shingles : WM.ShinglesRed, 700 + n * 13);
                n++;
            }
            foreach (float x in new[] { 846f, 870f, 894f, 918f, 942f }) Props.StreetLamp(parent, new Vector2(x, 56f), 0f);
            Props.Car(parent, WorldMap.Ground(new Vector2(865.5f, 72f), 0f), 180f, WM.CarRed);
            Props.Car(parent, WorldMap.Ground(new Vector2(937.5f, 72f), 0f), 180f, WM.CarWhite);
            Props.RoadSign(parent, new Vector2(843f, 68.5f), 90f, "RUA OAK →\nRESIDENCIAL");
            {
                // a small square on the south side of Oak Street: benches, picnic table, a flag pole
                var pk = Props.Standalone("Praça Harlan", parent, new Vector2(906f, 51f), 0f);
                float y0 = pk.root.position.y;
                Vector3 L(float x, float z) => new Vector3(x - 906f, WorldMap.Height(x, z) - y0 + 0.15f, z - 51f);
                Props.Bench(pk, L(900f, 54f), 180f); Props.Bench(pk, L(912f, 54f), 180f); Props.Bench(pk, L(906f, 47.5f), 0f);
                Props.TrashCan(pk, L(916f, 54f));
                Props.Table(pk, L(896f, 49f), 0f, 1.8f, 0.8f, WM.Wood);
                pk.mb.Cylinder(WM.Metal, L(906f, 51f), 7f, 0.06f, 0.06f, 8, true);
                pk.Box(WM.FabricRed, L(906f, 51f) + new Vector3(0.55f, 6.4f, 0f), new Vector3(1f, 0.6f, 0.02f), false);
                pk.Finish();
            }

            // ---------------- Route 9 east exit: Lanchonete Rota 9 (north) and Motel Pinheiral (south)
            const float roadYaw = -5.7f;   // the highway turns slightly north-east past the water tower
            {
                var s = Spec("Lanchonete Rota 9", new Vector2(1030f, 41f), roadYaw, 14f, 10f, 3.6f, WM.SidingWhite, WM.WallpaperRed, WM.Vinyl, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-4.2f, 3f, 0.8f, 2.5f)); s.front.Add(Opening.Window(4.2f, 3f, 0.8f, 2.5f));
                s.back.Add(Opening.Door(5f)); s.left.Add(Opening.Window(0f, 1.6f)); s.right.Add(Opening.Window(0f, 1.6f));
                s.lightColor = new Color(1f, 0.92f, 0.78f); s.lightIntensity = 2.4f; s.lightCount = 3;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(-1.5f, 0, 2.4f), 0f, 8f, WM.Chrome, WM.WallpaperRed);
                for (int i = 0; i < 6; i++) Props.BarStool(k, new Vector3(-4.6f + i * 1.25f, 0, 1.6f));
                Props.Real(k.root, "register", new Vector3(1.8f, 1.06f, 2.45f), 180f, 0.75f, null, false);
                Props.Stove(k, new Vector3(-4.5f, 0, 4.4f), 180f); Props.FridgeUnit(k, new Vector3(-2.6f, 0, 4.4f), 180f);
                Props.Shelf(k, new Vector3(1.5f, 0, 4.6f), 180f, false, 3f, Props.NoGoods);
                for (int i = 0; i < 3; i++)
                {
                    float x = -4.8f + i * 3.6f;
                    Props.Table(k, new Vector3(x, 0, -3.2f), 0f, 1.2f, 0.8f, WM.WoodLight);
                    Props.Chair(k, new Vector3(x, 0, -4.0f), 0f); Props.Chair(k, new Vector3(x, 0, -2.4f), 180f);
                }
                Props.Real(k.root, "clock", new Vector3(-6.85f, 2.4f, 0f), 90f, 1f, null, false);
                k.Box(WM.Wood, new Vector3(6.3f, 0.8f, -4.3f), new Vector3(1f, 1.6f, 0.6f));   // jukebox
                Prim.Part(k.root, PrimitiveType.Cube, new Vector3(6.3f, 1.1f, -4.0f), new Vector3(0.8f, 0.6f, 0.02f), WM.Neon, null, "jukebox_glow", false);
                k.Finish();
                Track(k, s);
                Props.SignText(parent, k.World(new Vector3(0, 4.2f, -5.25f)), k.root.rotation, "LANCHONETE ROTA 9", 7f, 1f, 60, new Color(0.95f, 0.35f, 0.3f), null, true);
                Props.SignText(parent, k.World(new Vector3(0, 3.3f, -5.25f)), k.root.rotation, "CAFÉ · TORTAS · ABERTO ATÉ MEIA-NOITE", 6f, 0.35f, 30, new Color(0.95f, 0.9f, 0.8f), null);
                PointLight(parent, k.World(new Vector3(0, 4.1f, -6.4f)), new Color(1f, 0.5f, 0.4f), 12f, 1.6f);
                Props.Car(parent, WorldMap.Ground(new Vector2(1024f, 32f), 0f), roadYaw, WM.CarRed);
            }
            {
                float rot = 180f + roadYaw;
                var o = Spec("Recepção — Motel Pinheiral", new Vector2(1063f, 7f), rot, 7f, 6f, 3f, WM.SidingGreen, WM.PaintCream, WM.Vinyl, WM.Shingles, RoofType.Gable);
                o.front.Add(Opening.Door(-1.5f)); o.front.Add(Opening.Window(1.6f, 1.8f)); o.left.Add(Opening.Window(0f)); o.back.Add(Opening.Window(1f));
                o.fluorescent = true;
                var ok = BuildingBuilder.Build(o, parent, doors);
                Props.Counter(ok, new Vector3(0.5f, 0, -0.6f), 0f, 3.4f, WM.WoodLight, WM.Panel);
                Props.Chair(ok, new Vector3(0.6f, 0, 0.6f), 180f);
                Props.Shelf(ok, new Vector3(2.6f, 0, 2.6f), 180f, false, 1.4f, 5);
                ok.Box(WM.Corkboard, new Vector3(0.5f, 1.7f, 2.9f), new Vector3(1.4f, 0.8f, 0.04f), false);   // key board
                ok.Finish();
                Track(ok, o);
                Props.SignText(parent, ok.World(new Vector3(0, 3.6f, -3.2f)), ok.root.rotation, "MOTEL PINHEIRAL", 4.5f, 0.6f, 40, new Color(0.55f, 0.9f, 0.55f), null, true);

                var r = Spec("Quartos — Motel Pinheiral", new Vector2(1040f, 6f), rot, 23f, 7f, 2.9f, WM.SidingGreen, WM.Wallpaper, WM.FloorDark, WM.Shingles, RoofType.Flat);
                for (int i = 0; i < 5; i++) { float x = -9.2f + i * 4.6f; r.front.Add(Opening.Door(x - 0.9f, 1.0f)); r.front.Add(Opening.Window(x + 0.9f, 1.1f)); }
                r.porch = true; r.porchDepth = 2f; r.lightIntensity = 1.6f; r.lightCount = 5;
                var rk = BuildingBuilder.Build(r, parent, doors);
                for (int i = 0; i < 5; i++)
                {
                    float x = -9.2f + i * 4.6f;
                    if (i < 4) Partition(rk, WM.Wallpaper, new Vector3(x + 2.3f, 0f, -3.35f), new Vector3(x + 2.3f, 0f, 3.35f), 2.9f);
                    Props.Bed(rk, new Vector3(x + 0.7f, 0, 1.9f), 0f, i == 2);
                    Props.Table(rk, new Vector3(x - 1.4f, 0, 2.6f), 0f, 0.7f, 0.5f);
                    Props.SignText(parent, rk.World(new Vector3(x - 0.9f, 2.45f, -3.62f)), rk.root.rotation, (i + 1).ToString(), 0.4f, 0.3f, 40, new Color(0.9f, 0.85f, 0.7f), null);
                }
                rk.Finish();
                Track(rk, r);
                Props.Car(parent, WorldMap.Ground(new Vector2(1036f, 15.2f), 0f), rot, WM.CarBlue);
                Props.Car(parent, WorldMap.Ground(new Vector2(1049.5f, 16.5f), 0f), rot, WM.CarWhite, false, false, true);
                Props.RoadSign(parent, new Vector2(1058f, 18f), 90f, "MOTEL PINHEIRAL\nTV · AR CONDICIONADO · VAGAS");
            }
            Props.StreetLamp(parent, new Vector2(1020f, 30f), 180f);
            Props.StreetLamp(parent, new Vector2(1044f, 32.5f), 180f);
            Props.StreetLamp(parent, new Vector2(1030f, 15f), 0f);
            Props.StreetLamp(parent, new Vector2(1055f, 17.5f), 0f);

            // ---------------- entrances and junctions: lit, signed, with the town speed limit
            Props.StreetLamp(parent, new Vector2(786f, 30f), 180f);           // west entrance (Ashford Fuel junction)
            Props.StreetLamp(parent, new Vector2(1078f, 20.5f), 0f);          // east entrance (Voss road junction)
            Props.StreetLamp(parent, new Vector2(830f, 52f), 90f);           // Mill Road / Oak Street
            Props.RoadSign(parent, new Vector2(790f, 14.5f), 90f, "VELOCIDADE MÁXIMA\n40 km/h");
            Props.RoadSign(parent, new Vector2(1052f, 32f), -90f, "VELOCIDADE MÁXIMA\n40 km/h");
            Props.RoadSign(parent, new Vector2(1086f, 20f), 90f, "ROTA 9 LESTE\nCONDADO DE HARLAN");
        }

        // ------------------------------------------------------------------ Blackwood

        void BuildBlackwoodExpansion(Transform parent, List<DoorInteractable> doors)
        {
            // Pine Street: a gravel lane off the back street, with two houses on its south side (kept west of the slope
            // down to the Motel Estrela's lot)
            ExpansionHouse(parent, doors, "Casa — Rua dos Pinheiros", new Vector2(58f, -49f), 180f, WM.SidingWhite, WM.Plaster, WM.ShinglesRed, 811);
            ExpansionHouse(parent, doors, "Casa — Rua dos Pinheiros", new Vector2(75f, -49f), 180f, WM.SidingBlue, WM.Wallpaper, WM.Shingles, 822);
            // one more house at the east end of the main road, north side (the south side there slopes into the motel's lot)
            ExpansionHouse(parent, doors, "Casa", new Vector2(92f, 21f), 0f, WM.SidingYellow, WM.Wallpaper, WM.Shingles, 833);
            // Hank's workshop on the back street (front faces the street, east)
            {
                var s = Spec("Oficina do Hank", new Vector2(30f, -40f), -90f, 12f, 10f, 4f, WM.SidingGrey, WM.ConcreteDark, WM.ConcreteDark, WM.MetalRoof, RoofType.Shed);
                s.front.Add(Opening.Hole(-2f, 4f, 3.4f)); s.front.Add(Opening.Door(3.8f)); s.back.Add(Opening.Window(0f, 1.6f));
                s.floorSurface = Surface.Concrete; s.fluorescent = true; s.lightColor = new Color(1f, 0.95f, 0.85f);
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(4.6f, 0, 2.2f), -90f, 3f, WM.Metal, WM.RustMetal);
                Props.Shelf(k, new Vector3(5.6f, 0, -2.6f), -90f, false, 2f, 91);
                for (int i = 0; i < 3; i++) k.mb.Cylinder(WM.Tire, new Vector3(-5f, i * 0.24f, 4.2f), 0.24f, 0.38f, 0.38f, 12, true);
                Props.Barrel(k, new Vector3(-5.2f, 0, -3.8f)); Props.Barrel(k, new Vector3(-4.5f, 0, -4.2f), WM.CarRed);
                Props.Crate(k, new Vector3(2.5f, 0, 4.1f), 10f);
                k.Finish();
                Track(k, s);
                Props.SignText(parent, k.World(new Vector3(0, 4.1f, -5.2f)), k.root.rotation, "OFICINA DO HANK — MECÂNICA EM GERAL", 7.5f, 0.6f, 34, new Color(0.9f, 0.85f, 0.75f), WM.Sign);
                Props.Car(parent, WorldMap.Ground(new Vector2(36.5f, -47.5f), 0f), 10f, WM.CarBlue, false, false, true);
            }
            Props.StreetLamp(parent, new Vector2(43f, -30f), 90f);
            Props.StreetLamp(parent, new Vector2(66.5f, -40.5f), 0f);
            Props.RoadSign(parent, new Vector2(53f, -29.5f), 180f, "RUA DOS PINHEIROS →");
            // entrances: lit junction at the farm road, speed limit both ways
            Props.StreetLamp(parent, new Vector2(-114f, 7.5f), 180f);
            Props.RoadSign(parent, new Vector2(-98f, -8.5f), 90f, "VELOCIDADE MÁXIMA\n40 km/h");
            Props.RoadSign(parent, new Vector2(106f, 10f), -90f, "VELOCIDADE MÁXIMA\n40 km/h");
        }

        // ------------------------------------------------------------------ Route 9 between the towns

        void BuildRoadside()
        {
            var parent = root.NewChild("BeiraDeEstrada");
            int lightsBefore = Props.NightLights.Count;
            var doors = new List<DoorInteractable>();
            // Mullins tyre shop, 70 m past the Petro 9 (south side, front to the highway)
            {
                var s = Spec("Borracharia Mullins", new Vector2(334f, 6f), 180f, 10f, 9f, 4f, WM.RustMetal, WM.ConcreteDark, WM.ConcreteDark, WM.MetalRoof, RoofType.Shed);
                s.front.Add(Opening.Hole(-1.5f, 4f, 3.4f)); s.front.Add(Opening.Door(3.3f));
                s.floorSurface = Surface.Concrete; s.fluorescent = true;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(3.6f, 0, 2.4f), -90f, 2.6f, WM.Metal, WM.RustMetal);
                for (int i = 0; i < 5; i++) k.mb.Cylinder(WM.Tire, new Vector3(-3.8f, i * 0.24f, 3.4f), 0.24f, 0.38f, 0.38f, 12, true);
                for (int i = 0; i < 4; i++) k.mb.Cylinder(WM.Tire, new Vector3(-2.9f, i * 0.24f, 3.6f), 0.24f, 0.38f, 0.38f, 12, true);
                Props.Barrel(k, new Vector3(4.2f, 0, -3.6f));
                k.Finish();
                Track(k, s);
                Props.SignText(parent, k.World(new Vector3(0, 4.1f, -4.7f)), k.root.rotation, "BORRACHARIA MULLINS — 24h", 6f, 0.6f, 36, new Color(0.95f, 0.8f, 0.3f), WM.Sign);
                var tk = Props.Standalone("PneusBeiraEstrada", parent, new Vector2(340f, 13f), 0f);
                for (int i = 0; i < 3; i++) tk.mb.Cylinder(WM.Tire, new Vector3(0f, i * 0.24f, 0f), 0.24f, 0.38f, 0.38f, 12, true);
                tk.Finish();
            }
            Props.StreetLamp(parent, new Vector2(326f, 14f), 0f);
            // junction lamps where the side roads leave the highway (the stretches between them stay dark)
            Props.StreetLamp(parent, new Vector2(192f, 6f), 0f);     // Whitaker road
            Props.StreetLamp(parent, new Vector2(144f, 11f), 180f);  // lake trail
            Props.RoadSign(parent, new Vector2(300f, 27.5f), -90f, "ROTA 9\nVELOCIDADE MÁXIMA 90 km/h");
            Props.RoadSign(parent, new Vector2(744f, 19f), 90f, "ROTA 9\nVELOCIDADE MÁXIMA 70 km/h");
            Props.RoadSign(parent, new Vector2(186f, 19f), 90f, "PASSO DO CORVO  ·  ASHFORD  12 km →");
            // these lamps are rural: they belong to neither town's light list, the day/night cycle still drives them
            for (int i = lightsBefore; i < Props.NightLights.Count; i++) Refs.roadsideLights.Add(Props.NightLights[i]);
        }
    }
}
