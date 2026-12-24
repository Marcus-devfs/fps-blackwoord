using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public partial class WorldBuilder
    {
        void BuildForestAndCabin()
        {
            var parent = root.NewChild("Forest");
            var doors = new List<DoorInteractable>();

            // ---------------- Silas Crane's log cabin
            {
                var s = Spec("Cabana de Silas Crane", WorldMap.Cabin, 10f, 9f, 8f, 2.8f, WM.Log, WM.Plank, WM.FloorDark, WM.Shingles, RoofType.Gable);
                s.roofPitch = 0.5f;
                s.front.Add(Opening.Door(-1.5f)); s.front.Add(Opening.Window(2.2f, 1f));
                s.left.Add(Opening.Window(0f, 1f)); s.right.Add(Opening.Window(1f, 1f));
                s.porch = true; s.porchDepth = 2f;
                s.lightColor = new Color(1f, 0.75f, 0.5f); s.lightIntensity = 1.7f;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Fireplace(k, new Vector3(0f, 0, 3.5f), 0f, true);
                Props.Bed(k, new Vector3(-3.4f, 0, 2.6f), 0f, true);
                Props.Desk(k, new Vector3(3.3f, 0, 3.45f), 0f);
                Props.Chair(k, new Vector3(3.3f, 0, 2.6f), 180f);
                Props.Table(k, new Vector3(1.4f, 0, -1.2f), 15f, 1.2f, 0.8f);
                Props.Shelf(k, new Vector3(4.2f, 0, -1.2f), -90f, true, 1.4f, 77);
                Props.Rug(k, new Vector3(0, 0, 1.4f), 0f, new Vector2(2.4f, 1.6f), WM.RugRed);
                // preserves on two boards beside the door, on brackets; oil lamp on the mantel
                for (int b = 0; b < 2; b++)
                {
                    float y = 1.3f + b * 0.42f; k.Box(WM.Wood, new Vector3(0.45f, y, -3.86f), new Vector3(1.1f, 0.03f, 0.2f), false);
                    foreach (float x in new[] { 0.05f, 0.85f }) k.mb.Box(WM.Wood, new Vector3(x, y - 0.07f, -3.9f), new Vector3(0.03f, 0.12f, 0.1f));
                    for (int i = 0; i < 4 - b; i++) { var at = new Vector3(0.08f + i * 0.24f + b * 0.07f, y + 0.015f, -3.86f + (i % 2) * 0.02f); k.mb.Cylinder(i % 2 == 0 ? WM.BookRed : WM.BookGreen, at + Vector3.up * 0.005f, 0.11f, 0.045f, 0.045f, 10, true); k.mb.Cylinder(WM.Glass, at, 0.15f, 0.052f, 0.05f, 10, true); k.mb.Cylinder(WM.Metal, at + Vector3.up * 0.15f, 0.02f, 0.048f, 0.048f, 10, true); }
                }
                Props.Real(k.root, "oillamp", new Vector3(0.5f, 1.29f, 3.45f), 20f, 0.5f, null, false);
                k.Finish();
                Refs.cabinPos = k.World(new Vector3(0, 0, -2f));
                Refs.cabin = k.root;
                Props.Document(parent, k.World(new Vector3(3.1f, 0.8f, 3.3f)), 160f, "crane_journal", true);
                Props.Document(parent, k.World(new Vector3(1.2f, 0.8f, -1.3f)), 40f, "ritual_pages");
                Props.Document(parent, k.World(new Vector3(-3.4f, 0.68f, 1.9f)), 10f, "letter_ada");
                Props.Ammo(parent, k.World(new Vector3(-4f, 0.03f, -3.3f)), 12);
                Props.Medkit(parent, k.World(new Vector3(4.2f, 0.63f, -1.4f)));
                // Silas Crane's scoped hunting rifle on pegs over the bed, cartridges on the desk
                {
                    var rk = new Kit("RiflePegs", k.root, k.World(Vector3.zero), k.root.eulerAngles.y);
                    rk.Box(WM.Wood, new Vector3(-3.9f, 1.62f, 3.9f), new Vector3(0.05f, 0.05f, 0.08f), false);
                    rk.Box(WM.Wood, new Vector3(-2.9f, 1.62f, 3.9f), new Vector3(0.05f, 0.05f, 0.08f), false);
                    rk.Finish();
                    Props.WeaponPickup(parent, k.World(new Vector3(-3.4f, 1.7f, 3.84f)), k.root.rotation * Quaternion.Euler(0, 90f, 0), "rifle", 5);
                }
                Props.AmmoBox(parent, k.World(new Vector3(3.6f, 0.8f, 3.35f)), ItemKind.RifleAmmo, 10);

                // woodpile and chopping block outside
                var wp = Props.Standalone("Woodpile", parent, WorldMap.Cabin + new Vector2(6.5f, 1f), 10f);
                for (int r = 0; r < 3; r++) for (int i = 0; i < 6 - r; i++)
                        wp.mb.Cylinder(WM.Log, new Vector3(-1f + i * 0.34f + r * 0.17f, 0.15f + r * 0.28f, 0), 1.2f, 0.15f, 0.15f, 8, true, Quaternion.Euler(90, 0, 0));
                wp.Collider(new Vector3(0, 0.45f, 0.6f), new Vector3(2.2f, 0.9f, 1.2f), Quaternion.identity, Surface.Wood);
                wp.Cyl(WM.Log, new Vector3(2f, 0, -1.4f), 0.5f, 0.3f, true, 10);
                wp.Finish();
            }

            // ---------------- tool shed with the lamp oil
            {
                var s = Spec("Galpão", WorldMap.Cabin + new Vector2(-9f, -7f), 40f, 3.4f, 3f, 2.3f, WM.Plank, WM.Plank, WM.Plank, WM.RustMetal, RoofType.Shed);
                s.front.Add(Opening.Door(0f, 1.1f, 2f));
                s.lights = false; s.floorOffset = 0.15f;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Shelf(k, new Vector3(0, 0, 1.2f), 0f, false, 2.6f);
                Props.Barrel(k, new Vector3(-1.2f, 0, -0.6f));
                k.Finish();
                var oilMat = Mats.Named("oilcan") ?? Mats.Register("oilcan", Mats.Lit(new Color(0.55f, 0.12f, 0.08f), null, 1f, 0.5f, 0.4f));
                Props.QuestItem(parent, k.World(new Vector3(0.3f, 0.62f, 1.2f)), "lamp_oil", "Galão de querosene",
                    "Querosene para lampião. Dá para abastecer umas boas lanternas.", "got_lamp_oil", oilMat, new Vector3(0.22f, 0.32f, 0.16f));
            }

            // ---------------- the "Oco": a smugglers' lookout camp in the clearing (red lanterns in a pair, bottles on a wire)
            {
                Vegetation.I?.NoVegetation.Add(new Rect(WorldMap.Clearing.x - 16f, WorldMap.Clearing.y - 16f, 32f, 32f));
                Vector3 cp = WorldMap.Ground(WorldMap.ClearingCamp, 0f);
                Refs.clearingPos = cp;
                var k = new Kit("Acampamento da clareira", parent, cp, 160f);   // the lanterns face the trail
                k.surface = Surface.Wood;
                var green = Mats.Named("bottle_green") ?? Mats.Register("bottle_green", Mats.Lit(new Color(0.1f, 0.3f, 0.12f), null, 1f, 0.9f));
                var brown = Mats.Named("bottle_brown") ?? Mats.Register("bottle_brown", Mats.Lit(new Color(0.3f, 0.15f, 0.05f), null, 1f, 0.9f));
                // two posts, a cross pole with the lanterns side by side, a wire with empty bottles
                foreach (var x in new[] { -1.5f, 1.5f }) k.Cyl(WM.Log, new Vector3(x, -0.2f, 2.4f), 2.6f, 0.08f, true, 8, 0.07f);
                k.mb.Cylinder(WM.Log, new Vector3(-1.7f, 2.15f, 2.4f), 3.4f, 0.05f, 0.045f, 8, true, Quaternion.Euler(0, 0, -90f));
                k.mb.Box(WM.Metal, new Vector3(0, 1.72f, 2.4f), new Vector3(2.9f, 0.008f, 0.008f), Quaternion.identity);
                for (int i = 0; i < 6; i++)
                {
                    float x = i < 3 ? -1.25f + i * 0.17f : 0.9f + (i - 3) * 0.17f;
                    k.mb.Box(WM.Rope, new Vector3(x, 1.66f, 2.4f), new Vector3(0.008f, 0.12f, 0.008f), Quaternion.identity);
                    k.mb.Cylinder(i % 2 == 0 ? green : brown, new Vector3(x, 1.38f, 2.4f), 0.16f, 0.036f, 0.034f, 10, true);
                    k.mb.Cylinder(i % 2 == 0 ? green : brown, new Vector3(x, 1.54f, 2.4f), 0.08f, 0.03f, 0.013f, 10, true);
                }
                // tarp lean-to with bedding, cold fire, logs to sit on, a couple of crates
                k.Box(WM.Fabric, new Vector3(-0.2f, 1.02f, -2.7f), new Vector3(3.2f, 0.03f, 2.5f), false, 0f, 42f);
                foreach (var x in new[] { -1.7f, 1.3f }) k.Cyl(WM.Log, new Vector3(x, -0.1f, -1.85f), 1.95f, 0.05f, true, 7);
                k.Box(WM.Fabric, new Vector3(-0.6f, 0.05f, -2.5f), new Vector3(1.9f, 0.1f, 0.75f), false, 4f);
                foreach (float a in new[] { 60f, 180f, 285f })
                {
                    Vector3 lp = Quaternion.Euler(0, a, 0) * Vector3.forward * 1.75f;
                    k.mb.Cylinder(WM.Log, lp + Quaternion.Euler(0, a, 0) * Vector3.left * 0.6f + Vector3.up * 0.17f, 1.2f, 0.17f, 0.16f, 10, true, Quaternion.Euler(0, a, 0) * Quaternion.Euler(0, 0, -90f));
                    k.Collider(lp + Vector3.up * 0.17f, new Vector3(1.2f, 0.34f, 0.34f), Quaternion.Euler(0, a, 0));
                }
                Props.Crate(k, new Vector3(1.9f, 0, -2.4f), 14f, 0.6f);
                Props.Real(k.root, "firepit", Vector3.zero, 0f, 1f, null, true, Surface.Dirt);
                var red = Mats.Named("glass_red") ?? Mats.Register("glass_red", Mats.Lit(new Color(0.35f, 0.02f, 0.02f), null, 1f, 0.85f));
                foreach (var x in new[] { -0.16f, 0.16f })
                {
                    if (!Props.Real(k.root, "lantern", new Vector3(x, 1.8f, 2.4f), 0f, 0.8f, null, false)) k.mb.Cylinder(WM.Metal, new Vector3(x, 1.8f, 2.4f), 0.24f, 0.05f, 0.05f, 10, true);
                    k.mb.Cylinder(red, new Vector3(x, 1.87f, 2.4f), 0.09f, 0.045f, 0.045f, 12, true);
                }
                k.Finish();

                var lit = new GameObject("LanternasAcesas");
                lit.transform.SetParent(k.root, false);
                var ember = Mats.Emissive(new Color(0.6f, 0.05f, 0.02f), new Color(3.2f, 0.35f, 0.08f));
                foreach (var x in new[] { -0.16f, 0.16f })
                    Prim.Part(lit.transform, PrimitiveType.Sphere, new Vector3(x, 1.915f, 2.4f), Vector3.one * 0.1f, ember, null, "chama", false);
                PointLight(lit.transform, k.World(new Vector3(0, 1.95f, 2.65f)), new Color(1f, 0.25f, 0.1f), 7f, 0.9f, true);
                lit.SetActive(false);
                Refs.redLanternsLit = lit;

                var ago = new GameObject("LanternasInteract");
                ago.transform.SetParent(k.root, false);
                ago.transform.localPosition = new Vector3(0, 1.7f, 2.4f);
                var ai = ago.AddComponent<ActionInteractable>();
                ai.prompt = "Examinar as lanternas";
                ai.EnsureTrigger(new Vector3(1.4f, 1.2f, 0.8f));
                Refs.redLanterns = ai;
            }

            // ---------------- hunting stand (stairs instead of a ladder)
            {
                Vector2 hp = new Vector2(-58f, 196f);
                var k = Props.Standalone("HuntingStand", parent, hp, 35f);
                Vegetation.I?.NoVegetation.Add(new Rect(hp.x - 5f, hp.y - 5f, 10f, 10f));
                k.surface = Surface.Wood;
                foreach (var x in new[] { -1.1f, 1.1f }) foreach (var z in new[] { -1.1f, 1.1f })
                        k.Box(WM.Log, new Vector3(x, 1.8f, z), new Vector3(0.16f, 3.6f, 0.16f));
                k.Box(WM.Plank, new Vector3(0, 3.1f, 0), new Vector3(2.6f, 0.12f, 2.6f));
                k.Box(WM.Plank, new Vector3(0, 3.6f, 1.25f), new Vector3(2.6f, 0.9f, 0.06f));
                k.Box(WM.Plank, new Vector3(-1.25f, 3.6f, 0), new Vector3(0.06f, 0.9f, 2.6f));
                k.Box(WM.Plank, new Vector3(1.25f, 3.6f, 0), new Vector3(0.06f, 0.9f, 2.6f));
                k.Box(WM.MetalRoof, new Vector3(0, 4.6f, 0), new Vector3(3f, 0.08f, 3f), false, 0, 6f);
                for (int i = 0; i < 12; i++)
                    k.Box(WM.Plank, new Vector3(0, 0.13f + i * 0.25f, -1.6f - (11 - i) * 0.28f), new Vector3(1f, 0.06f, 0.3f));
                k.Collider(new Vector3(0, 1.55f, -3.05f), new Vector3(1f, 0.1f, 4.7f), Quaternion.Euler(-41.5f, 0, 0), Surface.Wood);
                Props.Crate(k, new Vector3(0.3f, 0, 0.2f), 15f, 0.7f);
                k.Finish();
                Props.Document(parent, k.World(new Vector3(0.3f, 0.72f, 0.2f)), 20f, "hunter_note");
                Props.Ammo(parent, k.World(new Vector3(-0.5f, 0.02f, 0.5f)), 16);
                Props.Ammo(parent, k.World(new Vector3(0.6f, 3.18f, 0.6f)), 8);
            }

            // ---------------- Daniel Pruitt's crashed red truck (west Rota 9)
            {
                Vector2 tp = new Vector2(-318f, 2f);
                Vegetation.I?.NoVegetation.Add(new Rect(tp.x - 6f, tp.y - 6f, 12f, 12f));
                var truck = Props.Car(parent, WorldMap.Ground(tp, -0.15f), 35f, WM.CarRed, false, true, true);
                truck.transform.rotation = Quaternion.Euler(4f, 35f, 9f);
                Props.Ammo(parent, WorldMap.Ground(tp + new Vector2(-2.2f, -1f), 0.02f), 10);
                Props.Medkit(parent, WorldMap.Ground(tp + new Vector2(-2.4f, 0.3f), 0.02f));
                Clue(parent, WorldMap.Ground(tp + new Vector2(-1.6f, 2f), 0.4f),
                    "O caminhão vermelho do Daniel Pruitt, depenado: rodas, bateria e carga sumiram. Marcas de pé de cabra na porta e muitas pegadas de bota, recentes.", null, 0, "found_truck");
                // Lyle Dawes' camp: tarp shelter, campfire, stolen crates and fuel drums
                Vegetation.I?.NoVegetation.Add(new Rect(tp.x - 16f, tp.y - 4f, 26f, 24f));
                Refs.gangCamp = WorldMap.Ground(tp + new Vector2(-5f, 8f), 0f);
                var ck = Props.Standalone("GangCamp", parent, tp + new Vector2(-5f, 8f), 35f);
                ck.Box(WM.Log, new Vector3(-2f, 1f, 2f), new Vector3(0.12f, 2f, 0.12f));
                ck.Box(WM.Log, new Vector3(2f, 1f, 2f), new Vector3(0.12f, 2f, 0.12f));
                ck.Box(WM.MetalRoof, new Vector3(0, 1.55f, 1.2f), new Vector3(4.4f, 0.05f, 2.2f), false, 0f, 0f, 0f);
                ck.Box(WM.Plank, new Vector3(0, 0.75f, 1.3f), new Vector3(1.8f, 0.06f, 0.8f));
                ck.Box(WM.Log, new Vector3(-0.8f, 0.36f, 1.3f), new Vector3(0.08f, 0.72f, 0.08f));
                ck.Box(WM.Log, new Vector3(0.8f, 0.36f, 1.3f), new Vector3(0.08f, 0.72f, 0.08f));
                Props.Crate(ck, new Vector3(3.2f, 0, 1.6f), 20f);
                Props.Crate(ck, new Vector3(3.6f, 0, 0.6f), -10f);
                Props.Crate(ck, new Vector3(3.3f, 0.8f, 1.2f), 5f, 0.7f);
                Props.Barrel(ck, new Vector3(-3.4f, 0, 1.2f), WM.CarRed);
                Props.Barrel(ck, new Vector3(-3.6f, 0, 0.3f), WM.CarRed);
                for (int i2 = 0; i2 < 7; i2++)
                {
                    float an = i2 / 7f * Mathf.PI * 2f;
                    ck.Box(WM.Stone, new Vector3(Mathf.Cos(an) * 0.55f, 0.08f, -2.2f + Mathf.Sin(an) * 0.55f), new Vector3(0.22f, 0.16f, 0.2f), false, 0f, an * 50f);
                }
                ck.Finish();
                FX.Fire(parent, ck.World(new Vector3(0, 0.15f, -2.2f)), 0.35f, false);
                PointLight(parent, ck.World(new Vector3(0, 0.9f, -2.2f)), new Color(1f, 0.6f, 0.3f), 9f, 1.4f, true);
            }

            // ---------------- old campfire on the trail
            {
                Vector2 cp = new Vector2(-30f, 166f);
                Vegetation.I?.NoVegetation.Add(new Rect(cp.x - 5f, cp.y - 5f, 10f, 10f));
                var k = Props.Standalone("Campsite", parent, cp, 0f);
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    k.mb.Sphere(WM.Stone, new Vector3(Mathf.Cos(a), 0.08f, Mathf.Sin(a)) * 0.7f, new Vector3(0.18f, 0.12f, 0.16f), 7, 5, 0.2f, i);
                }
                k.mb.Cylinder(WM.Black, new Vector3(0, 0.02f, 0), 0.03f, 0.55f, 0.55f, 10, true);
                k.mb.Cylinder(WM.Log, new Vector3(-2.2f, 0.22f, -0.8f), 1.8f, 0.2f, 0.2f, 8, true, Quaternion.Euler(90, 10, 0));
                k.Collider(new Vector3(-2.05f, 0.22f, 0.1f), new Vector3(0.4f, 0.44f, 1.8f), Quaternion.Euler(0, 10, 0), Surface.Wood);
                // tent
                k.Box(Mats.Named("tent") ?? Mats.Register("tent", Mats.Lit(new Color(0.3f, 0.36f, 0.26f), ProceduralTextures.Fabric(new Color(0.3f, 0.36f, 0.26f), new Color(0.25f, 0.3f, 0.2f), 88), 3f, 0.05f)),
                    new Vector3(2.4f, 0.75f, 0.9f), new Vector3(1.6f, 0.06f, 2.2f), false, 0, 0, 50f);
                k.Box(Mats.Named("tent"), new Vector3(3.4f, 0.75f, 0.9f), new Vector3(1.6f, 0.06f, 2.2f), false, 0, 0, -50f);
                k.Collider(new Vector3(2.9f, 0.6f, 0.9f), new Vector3(2f, 1.2f, 2.2f), Quaternion.identity, Surface.Wood);
                k.Finish();
                Props.Ammo(parent, k.World(new Vector3(0.6f, 0.02f, -1.4f)), 8);
                Props.AmmoBox(parent, k.World(new Vector3(-0.6f, 0.02f, -1.6f)), ItemKind.RifleAmmo, 6);
                Props.AmmoBox(parent, k.World(new Vector3(1.4f, 0.02f, -1.8f)), ItemKind.Shells, 6);
            }

            // trail markers along the forest trail
            var trail = WorldMap.Roads.Find(r => r.name == "Trilha do Bosque");
            if (trail != null)
            {
                for (int i = 1; i < trail.pts.Length - 1; i++)
                {
                    Vector2 a = trail.pts[i], b = trail.pts[i + 1];
                    Vector2 d = (b - a).normalized; Vector2 side = new Vector2(-d.y, d.x) * 2.6f;
                    var mk = Props.Standalone("TrailMarker", parent, a + side, Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg);
                    mk.Box(WM.Log, new Vector3(0, 0.6f, 0), new Vector3(0.14f, 1.2f, 0.14f));
                    mk.Box(WM.CarRed, new Vector3(0, 1.05f, 0), new Vector3(0.16f, 0.12f, 0.16f), false);
                    mk.Finish();
                }
            }
            Props.RoadSign(parent, new Vector2(-106f, 312f), 200f, "CABANA CRANE\nPROPRIEDADE PARTICULAR");
        }
    }
}
