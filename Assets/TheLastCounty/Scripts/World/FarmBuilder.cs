using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public partial class WorldBuilder
    {
        void BuildFarm()
        {
            var parent = root.NewChild("Farm");
            var doors = new List<DoorInteractable>();

            // ---------------- farmhouse (front faces north, towards the dirt road)
            {
                var s = Spec("Casa da Fazenda Hale", WorldMap.Farmhouse + new Vector2(0, -5f), 180f, 12f, 10f, 3f, WM.SidingWhite, WM.Wallpaper, WM.Floor, WM.ShinglesRed, RoofType.Gable);
                s.roofPitch = 0.45f;
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3.5f)); s.front.Add(Opening.Window(3.5f));
                s.left.Add(Opening.Window(-2f)); s.right.Add(Opening.Window(2f)); s.right.Add(Opening.Window(-2.5f));
                s.back.Add(Opening.Door(3.5f)); s.back.Add(Opening.Window(-3f));
                s.porch = true; s.lightIntensity = 2f;
                var k = BuildingBuilder.Build(s, parent, doors);
                HouseInterior(k, s, 91, false);
                Props.Chair(k, new Vector3(-1.2f, 0, 0.7f), 200f);
                k.Finish();
                // diary on the dining table, key in the cookie tin on the kitchen counter
                Props.Document(parent, k.World(new Vector3(3f, 0.8f, -0.5f)), 25f, "diary_martha", true);
                float pz = s.d * 0.5f - 3.4f;
                Props.KeyItem(parent, k.World(new Vector3(s.w * 0.5f - 0.45f, 1.06f, pz - 3.3f)), "barn_key", "Chave do celeiro",
                    "Chave de ferro velha, estava escondida na lata de biscoitos da Martha Hale.", "got_barn_key", true);
                Props.Ammo(parent, k.World(new Vector3(-s.w * 0.5f + 0.4f, 0.12f, -s.d * 0.5f + 1.2f)), 8);
                // Hale's pump shotgun on two pegs above the sofa, a box of shells on the shelf below
                {
                    var rk = new Kit("GunRack", k.root, k.World(Vector3.zero), k.root.eulerAngles.y);
                    float wx = -s.w * 0.5f + 0.09f;
                    rk.Box(WM.Wood, new Vector3(wx, 1.55f, -1.0f), new Vector3(0.06f, 0.05f, 0.05f), false);
                    rk.Box(WM.Wood, new Vector3(wx, 1.55f, 0.2f), new Vector3(0.06f, 0.05f, 0.05f), false);
                    rk.Finish();
                    Props.WeaponPickup(parent, k.World(new Vector3(wx + 0.06f, 1.6f, -0.45f)), k.root.rotation * Quaternion.Euler(0, 0, 90f), "shotgun", 8);
                }
                Props.AmmoBox(parent, k.World(new Vector3(-s.w * 0.5f + 0.45f, 0.9f, 1.6f)), ItemKind.Shells, 8);
            }

            // ---------------- barn (front faces east, towards the yard)
            {
                var s = Spec("Celeiro", WorldMap.Barn, -90f, 12f, 18f, 5f, WM.BarnRed, WM.Plank, WM.Plank, WM.RustMetal, RoofType.Gambrel);
                s.front.Add(new Opening { center = 0f, width = 3.2f, top = 3.4f, door = true, doubleDoor = true, locked = true, keyId = "barn_key", lockedMsg = "O celeiro está trancado com um cadeado pesado. Martha deve ter escondido a chave em algum lugar." });
                s.left.Add(new Opening { center = 3f, width = 1.4f, bottom = 2.2f, top = 3.4f, boarded = true });
                s.right.Add(new Opening { center = -3f, width = 1.4f, bottom = 2.2f, top = 3.4f, boarded = true });
                s.floorSurface = Surface.Hay; s.lightColor = new Color(1f, 0.8f, 0.55f); s.lightIntensity = 2f;
                s.floorOffset = 0.15f;
                var k = BuildingBuilder.Build(s, parent, doors);
                if (doors.Count > 0) Refs.barnDoor = doors[doors.Count - 1];
                // the double door produces two panels: link them so the key unlocks both
                if (doors.Count > 1)
                {
                    var d1 = doors[doors.Count - 1]; var d2 = doors[doors.Count - 2];
                    d1.partner = d2; d2.partner = d1;
                }
                // hay bales and stalls
                k.surface = Surface.Hay;
                Props.HayBale(k, new Vector3(-4.5f, 0, 6f), 0f); Props.HayBale(k, new Vector3(-4.5f, 0.5f, 6.1f), 5f); Props.HayBale(k, new Vector3(-3.3f, 0, 6.2f), 90f);
                Props.HayBale(k, new Vector3(4.6f, 0, 7.5f), 0f, true);
                Props.HayBale(k, new Vector3(4.2f, 0, -6.5f), 90f); Props.HayBale(k, new Vector3(4.2f, 0.5f, -6.4f), 80f);
                k.surface = Surface.Wood;
                for (int i = 0; i < 3; i++)
                {
                    float z = -5f + i * 3.2f;
                    k.Box(WM.Plank, new Vector3(-4.2f, 0.7f, z), new Vector3(3.4f, 1.4f, 0.1f));
                }
                // hayloft (no access; just visuals and shadows)
                k.Box(WM.Plank, new Vector3(0, 3.6f, 6.5f), new Vector3(11.8f, 0.15f, 4.8f));
                // stolen cargo stacked in the middle of the barn (Lyle Dawes' gang used it as a depot)
                var ritual = new GameObject("StolenCargo").transform;
                ritual.SetParent(k.root, false);
                ritual.localPosition = new Vector3(0.5f, 0.02f, -1f);
                Props.Crate(k, new Vector3(-0.4f, 0, -1.6f), 8f, 0.9f);
                Props.Crate(k, new Vector3(0.6f, 0, -1.7f), -4f, 0.9f);
                Props.Crate(k, new Vector3(0.1f, 0.9f, -1.65f), 15f, 0.8f);
                Props.Crate(k, new Vector3(1.6f, 0, -0.4f), 40f, 0.8f);
                Props.Barrel(k, new Vector3(-0.9f, 0, 0.2f), WM.CarRed);
                Props.Barrel(k, new Vector3(-0.2f, 0, 0.5f), WM.CarRed);
                Props.Barrel(k, new Vector3(-1.4f, 0, 0.8f));
                Refs.barnRitual = ritual;
                PointLight(parent, ritual.position + Vector3.up * 2.2f, new Color(1f, 0.8f, 0.55f), 7f, 1.4f);
                k.Finish();

                Refs.barnInside = k.World(new Vector3(0, 0.1f, -3f));
                // Caleb hides behind the hay at the back
                Vector3 calebPos = k.World(new Vector3(-3f, 0f, 7.4f));
                Refs.caleb = NpcCharacter.Create(root, calebPos, k.root.eulerAngles.y + 180f, StoryContent.Caleb,
                    new Color(0.3f, 0.35f, 0.55f), new Color(0.2f, 0.22f, 0.3f), new Color(0.88f, 0.7f, 0.58f), false, false, 0.78f);
                Refs.caleb.SetCrouched(true);
                Props.Ammo(parent, k.World(new Vector3(-4.2f, 0.02f, -2.5f)), 10);
                Props.Medkit(parent, k.World(new Vector3(-4.6f, 1.02f, 6.1f)));
            }

            // ---------------- yard
            Refs.farmYard = WorldMap.Ground(WorldMap.Farm + new Vector2(0f, 0f), 0.1f);
            Props.Silo(parent, WorldMap.Barn + new Vector2(-4f, 18f));
            Props.Silo(parent, WorldMap.Barn + new Vector2(2f, 21f));
            Props.Tractor(parent, WorldMap.Farm + new Vector2(-6f, -22f), 70f);
            {
                var yk = Props.Standalone("FarmYard", parent, WorldMap.Farm + new Vector2(6f, 4f), 0f);
                Props.Well(yk, new Vector3(0, 0, 0));
                Props.HayBale(yk, new Vector3(-12f, 0, -8f), 20f, true);
                Props.HayBale(yk, new Vector3(-14f, 0, -5.5f), 80f, true);
                Props.HayBale(yk, new Vector3(-10f, 0, -12f), 10f);
                Props.Barrel(yk, new Vector3(4f, 0, -6f)); Props.Barrel(yk, new Vector3(4.6f, 0, -5.4f));
                Props.Crate(yk, new Vector3(3.5f, 0, -4.5f), 15f);
                Props.Mailbox(yk, new Vector3(18.5f, 0, 26f), 180f);
                yk.Finish();
            }
            Props.Outhouse(parent, WorldMap.Farmhouse + new Vector2(14f, -14f), 200f);
            Props.Car(parent, WorldMap.Ground(WorldMap.Farmhouse + new Vector2(-9f, 6f), 0f), 160f, WM.CarRed, false, false, true);
            {
                var gate = Props.Standalone("FarmGate", parent, new Vector2(-208.5f, -165f), 207f);
                gate.Box(WM.Log, new Vector3(-3.4f, 1.6f, 0f), new Vector3(0.22f, 3.2f, 0.22f));
                gate.Box(WM.Log, new Vector3(3.4f, 1.6f, 0f), new Vector3(0.22f, 3.2f, 0.22f));
                gate.Box(WM.Log, new Vector3(0f, 3.25f, 0f), new Vector3(7.4f, 0.2f, 0.2f), false);
                gate.Box(WM.Rope, new Vector3(-0.9f, 3f, 0f), new Vector3(0.02f, 0.4f, 0.02f), false);
                gate.Box(WM.Rope, new Vector3(0.9f, 3f, 0f), new Vector3(0.02f, 0.4f, 0.02f), false);
                gate.Finish();
                Props.SignText(parent, gate.World(new Vector3(0, 2.55f, 0f)), gate.root.rotation, "FAZENDA HALE", 2.6f, 0.6f, 36, new Color(0.9f, 0.85f, 0.7f), WM.Plank);
            }

            // fences around pastures and corn
            Props.Fence(parent, new Vector2(-207f, -268f), new Vector2(-157f, -268f), null, true);
            Props.Fence(parent, new Vector2(-157f, -268f), new Vector2(-157f, -222f), null, true);
            Props.Fence(parent, new Vector2(-157f, -222f), new Vector2(-190f, -222f), null, true);
            Props.Fence(parent, new Vector2(-275f, -170f), new Vector2(-275f, -250f), null, true);
            Props.Fence(parent, new Vector2(-275f, -250f), new Vector2(-215f, -250f), null, true);
            Props.Fence(parent, new Vector2(-275f, -170f), new Vector2(-232f, -170f), null, true);

            // scarecrow in the corn
            {
                var sc = Props.Standalone("Scarecrow", parent, new Vector2(-182f, -246f), 30f);
                sc.Box(WM.Log, new Vector3(0, 1.2f, 0), new Vector3(0.1f, 2.4f, 0.1f));
                sc.Box(WM.Log, new Vector3(0, 1.8f, 0), new Vector3(1.6f, 0.08f, 0.08f), false);
                sc.Box(WM.FabricRed, new Vector3(0, 1.6f, 0), new Vector3(0.6f, 0.7f, 0.25f), false);
                sc.mb.Sphere(WM.Hay, new Vector3(0, 2.2f, 0), Vector3.one * 0.2f, 8, 6, 0.1f, 3);
                sc.mb.Cylinder(WM.Leather, new Vector3(0, 2.33f, 0), 0.02f, 0.32f, 0.32f, 10, true);
                sc.mb.Cylinder(WM.Leather, new Vector3(0, 2.33f, 0), 0.14f, 0.16f, 0.12f, 10, true);
                sc.Finish();
            }
            Props.PowerLine(parent, new[] { new Vector2(-205, -170), new Vector2(-212, -176) });
        }
    }
}
