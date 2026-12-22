using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Places of the second chapter: the Route 9 motel, Amos Kerr's hunting cabin and the ravine, the Whitaker
    /// farm, Vernon Blake's warehouse, the Parrish station wagon on the western stretch of Route 9 and the lake's reeds.</summary>
    public partial class WorldBuilder
    {
        void BuildChapter2()
        {
            var parent = root.NewChild("Chapter2");
            var doors = new List<DoorInteractable>();

            // ---------------- Motel Estrela da Rota 9: office + a row of four rooms around a gravel lot (front faces the access road, north)
            {
                Vector2 m = WorldMap.Motel;
                var s = Spec("Recepção do Motel", m + new Vector2(-13f, 4f), 180f, 7f, 6f, 3f, WM.SidingYellow, WM.PaintCream, WM.Vinyl, WM.Shingles, RoofType.Gable);
                s.front.Add(Opening.Door(-1.5f)); s.front.Add(Opening.Window(1.6f, 1.8f));
                s.left.Add(Opening.Window(0f)); s.back.Add(Opening.Window(1f));
                s.fluorescent = true;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(0.5f, 0, -0.6f), 0f, 3.4f, WM.WoodLight, WM.Panel);
                Props.Shelf(k, new Vector3(2.6f, 0, 2.6f), 180f, false, 1.4f, 3);
                Props.Chair(k, new Vector3(0.6f, 0, 0.6f), 180f);
                Props.Desk(k, new Vector3(-2.2f, 0, 2.2f), 180f);
                k.Box(WM.Corkboard, new Vector3(0.5f, 1.7f, 2.9f), new Vector3(1.4f, 0.8f, 0.04f), false);   // key board
                k.Finish();
                Refs.motelOffice = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 3.6f, -3.2f)), k.root.rotation, "MOTEL ESTRELA", 4.5f, 0.6f, 40, new Color(0.95f, 0.55f, 0.35f), null);

                var r = Spec("Quartos do Motel", m + new Vector2(6f, 6f), 180f, 18f, 6.5f, 2.9f, WM.SidingYellow, WM.Wallpaper, WM.FloorDark, WM.Shingles, RoofType.Flat);
                for (int i = 0; i < 4; i++) { float x = -6.75f + i * 4.5f; r.front.Add(Opening.Door(x - 0.9f, 1.0f)); r.front.Add(Opening.Window(x + 0.9f, 1.1f)); }
                r.porch = true; r.porchDepth = 2f; r.lightIntensity = 1.6f; r.lightCount = 4;
                var rk = BuildingBuilder.Build(r, parent, doors);
                for (int i = 0; i < 4; i++)
                {
                    float x = -6.75f + i * 4.5f;
                    if (i < 3) rk.Box(WM.Wallpaper, new Vector3(x + 2.25f, 1.45f, 0f), new Vector3(0.12f, 2.9f, 6.3f));   // partitions
                    Props.Bed(rk, new Vector3(x + 0.6f, 0, 1.7f), 0f, i == 3);
                    Props.Table(rk, new Vector3(x - 1.4f, 0, 2.3f), 0f, 0.7f, 0.5f);
                    Props.SignText(parent, rk.World(new Vector3(x - 0.9f, 2.62f, -3.41f)), rk.root.rotation, (i + 1).ToString(), 0.4f, 0.3f, 40, new Color(0.9f, 0.85f, 0.7f), null);
                }
                rk.Finish();
                Refs.motelRooms = rk.root;
                Props.Car(parent, WorldMap.Ground(m + new Vector2(-2f, -4f), 0f), 175f, WM.CarBlue);
                Props.StreetLamp(parent, m + new Vector2(-6f, -10f), 0f);
                Props.RoadSign(parent, new Vector2(112f, 6f), 0f, "MOTEL ESTRELA  ·  VAGAS");
            }

            // ---------------- the Parrish station wagon, abandoned on the shoulder of Route 9 (west)
            {
                var pc = Props.Car(parent, WorldMap.Ground(WorldMap.ParrishCar, 0f), 92.6f, WM.CarWhite, false, false, false);
                Refs.parrishCar = pc.transform.position;   // seated on its tyres
                var look = pc.AddComponent<CarLook>(); look.model = "wagon"; look.paint = "WagonWhite.png";   // "a perua branca"
                var k = Props.Standalone("ParrishLuggage", parent, WorldMap.ParrishCar + new Vector2(-3.4f, 1.8f), 20f);
                Props.Crate(k, new Vector3(0, 0, 0), 12f, 0.5f);
                k.Finish();
            }

            // ---------------- Amos Kerr's hunting cabin (north-east of the lake) and the ravine where he fell
            {
                var s = Spec("Cabana de Amos Kerr", WorldMap.HunterCabin, 200f, 7f, 6f, 2.7f, WM.Log, WM.Plank, WM.Plank, WM.MetalRoof, RoofType.Gable);
                s.front.Add(Opening.Door(0.8f)); s.front.Add(Opening.Window(-1.8f));
                s.left.Add(Opening.Window(0.5f)); s.lightIntensity = 1.4f; s.floorSurface = Surface.Wood;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Bed(k, new Vector3(-2.3f, 0, 1.6f), 90f, true);
                Props.Table(k, new Vector3(1.4f, 0, 1.4f), 0f, 1.2f, 0.7f);
                Props.Chair(k, new Vector3(1.4f, 0, 0.6f), 0f);
                Props.Fireplace(k, new Vector3(3.2f, 0, 0f), -90f, false);
                Props.Shelf(k, new Vector3(-1f, 0, 2.75f), 180f, true, 1.2f, 7);
                k.Box(WM.Fur, new Vector3(0f, 0.02f, -0.4f), new Vector3(1.6f, 0.03f, 1.1f), false);
                k.Finish();
                Refs.hunterCabin = k.root;
                // drying rack and chopping block outside
                var o = Props.Standalone("AmosYard", parent, WorldMap.HunterCabin + new Vector2(5.5f, -3f), 30f);
                o.Box(WM.Log, new Vector3(-1f, 1f, 0), new Vector3(0.12f, 2f, 0.12f)); o.Box(WM.Log, new Vector3(1f, 1f, 0), new Vector3(0.12f, 2f, 0.12f));
                o.Box(WM.Log, new Vector3(0, 1.9f, 0), new Vector3(2.2f, 0.1f, 0.1f));
                o.Cyl(WM.Log, new Vector3(2.4f, 0, 0.8f), 0.5f, 0.3f);
                o.Finish();
                Refs.ravine = WorldMap.Ground(WorldMap.Ravine, 0f);
                // rocks around the ravine floor
                var rv = Props.Standalone("Ravine", parent, WorldMap.Ravine, 0f);
                var rng = new Rng(77);
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2f; float rr = rng.Range(4f, 8f);
                    var p = new Vector3(Mathf.Cos(a) * rr, 0, Mathf.Sin(a) * rr);
                    rv.mb.Sphere(WM.Stone, p + Vector3.up * 0.4f, new Vector3(rng.Range(1.2f, 2.6f), rng.Range(0.8f, 2f), rng.Range(1.2f, 2.4f)), 7, 5, 0.18f, i);
                }
                rv.Finish();
            }

            // ---------------- Fazenda Whitaker: farmhouse, the burned shed, the water trough
            {
                Vector2 f = WorldMap.Whitaker;
                var s = Spec("Casa dos Whitaker", f + new Vector2(0f, 8f), 0f, 11f, 9f, 3f, WM.SidingGrey, WM.Wallpaper, WM.Floor, WM.Shingles, RoofType.Gable);
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3f)); s.front.Add(Opening.Window(3f));
                s.right.Add(Opening.Window(0f)); s.back.Add(Opening.Door(-3f));
                s.porch = true;
                var k = BuildingBuilder.Build(s, parent, doors);
                HouseInterior(k, s, 133, false);
                k.Finish();
                Refs.whitakerHouse = k.root;
                // burned shed: charred walls without a roof
                var sh = Props.Standalone("ShedBurned", parent, f + new Vector2(-16f, -6f), 15f);
                sh.Box(WM.Black, new Vector3(0, 1.1f, 2.5f), new Vector3(6f, 2.2f, 0.15f));
                sh.Box(WM.Black, new Vector3(-3f, 0.8f, 0), new Vector3(0.15f, 1.6f, 5f));
                sh.Box(WM.Black, new Vector3(3f, 1.4f, 0.6f), new Vector3(0.15f, 2.8f, 3.8f));
                sh.Box(WM.Black, new Vector3(0.8f, 0.05f, -0.4f), new Vector3(5.6f, 0.1f, 4.6f), false);
                for (int i = 0; i < 5; i++) sh.Box(WM.Black, new Vector3(-2f + i, 0.2f, -1f + (i % 2) * 0.8f), new Vector3(1.8f, 0.12f, 0.14f), false);
                sh.Finish();
                Refs.whitakerShed = sh.root;
                var tr = Props.Standalone("Trough", parent, f + new Vector2(12f, -10f), -20f);
                tr.Box(WM.RustMetal, new Vector3(0, 0.35f, 0), new Vector3(2.6f, 0.7f, 0.8f));
                tr.Box(WM.Water, new Vector3(0, 0.62f, 0), new Vector3(2.4f, 0.04f, 0.6f), false);
                tr.Finish();
                Props.Fence(parent, f + new Vector2(4f, -20f), f + new Vector2(30f, -20f));
                Props.Fence(parent, f + new Vector2(30f, -20f), f + new Vector2(30f, 2f));
                Props.Silo(parent, f + new Vector2(-24f, 12f));
                Props.Tractor(parent, f + new Vector2(-8f, 14f), 70f);
                var mk = Props.Standalone("WhitakerMail", parent, new Vector2(211f, -181f), 90f);
                Props.Mailbox(mk, Vector3.zero, 0f); mk.Finish();
                Props.RoadSign(parent, new Vector2(201f, 6f), 180f, "FAZENDA WHITAKER  2 km");
            }

            // ---------------- Vernon Blake's warehouse and loan office
            {
                var s = Spec("Armazém Blake & Crédito", WorldMap.Warehouse, 90f, 14f, 10f, 4.2f, WM.MetalRoof, WM.Concrete, WM.ConcreteDark, WM.RustMetal, RoofType.Shed);
                s.front.Add(new Opening { center = -2.5f, width = 3.4f, top = 3.3f, door = true, doubleDoor = true, locked = true, keyId = "warehouse_key", lockedMsg = "Portão trancado. Preciso de um mandado — ou da chave." });
                s.front.Add(Opening.Door(4.2f)); s.back.Add(Opening.Window(2f, 1.6f, 1.6f, 2.6f));
                s.fluorescent = true; s.floorSurface = Surface.Concrete;
                int c0 = doors.Count;
                var k = BuildingBuilder.Build(s, parent, doors);
                if (doors.Count >= c0 + 2) { var d1 = doors[c0]; var d2 = doors[c0 + 1]; d1.partner = d2; d2.partner = d1; Refs.warehouseGate = d1; }
                for (int i = 0; i < 6; i++) Props.Crate(k, new Vector3(-5f + (i % 3) * 1.1f, (i / 3) * 0.8f, 3.4f), i * 7f);
                Props.Barrel(k, new Vector3(5.4f, 0, 3.6f)); Props.Barrel(k, new Vector3(4.7f, 0, 3.9f));
                Props.Desk(k, new Vector3(3.6f, 0, -1.2f), 90f);
                Props.Cabinet(k, new Vector3(5.8f, 0, -3.2f), -90f);
                Props.Chair(k, new Vector3(2.7f, 0, -1.2f), 90f);
                k.Finish();
                Refs.warehouse = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 4.5f, -5.2f)), k.root.rotation, "BLAKE & CRÉDITO — COMPRAMOS SUA DÍVIDA", 9f, 0.7f, 40, new Color(0.85f, 0.85f, 0.8f), null);
                Props.Car(parent, WorldMap.Ground(WorldMap.Warehouse + new Vector2(-10f, 7f), 0f), 10f, WM.CarWhite, false, false, true);   // the white pickup
            }

            // ---------------- reeds at the north shore of the lake (the optional "lights" legend)
            Refs.lakeLights = WorldMap.Ground(WorldMap.Lake + new Vector2(-18f, 42f), 0f);
        }
    }
}
