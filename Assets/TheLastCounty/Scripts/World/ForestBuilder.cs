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
                Props.Rug(k, new Vector3(0, 0, 1.5f), 0f, new Vector2(2.4f, 1.6f), WM.Fur);
                // preserves on the shelf, oil lamp on the mantel
                for (int i = 0; i < 7; i++) k.mb.Cylinder(WM.Glass, new Vector3(3.7f + (i % 3) * 0.2f - 0.2f, 1.06f + (i / 3) * 0.5f, -1.6f + (i % 2) * 0.15f), 0.18f, 0.06f, 0.06f, 8, true);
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
                    "Querosene para lampião. Inflamável o bastante para queimar um altar inteiro.", "got_lamp_oil", oilMat, new Vector3(0.22f, 0.32f, 0.16f));
            }

            // ---------------- the altar in the clearing
            {
                Vector3 ap = WorldMap.Ground(WorldMap.Altar, 0f);
                Refs.altarPos = ap;
                Vegetation.I?.NoVegetation.Add(new Rect(WorldMap.Altar.x - 16f, WorldMap.Altar.y - 16f, 32f, 32f));
                var k = new Kit("Altar", parent, ap, 0f);
                k.surface = Surface.Concrete;
                var rng = new Rng(31);
                // ring of standing stones
                for (int i = 0; i < 9; i++)
                {
                    float a = i / 9f * Mathf.PI * 2f;
                    Vector3 sp = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 8.5f;
                    sp.y = WorldMap.GroundHeight(ap.x + sp.x, ap.z + sp.z) - ap.y - 0.3f;
                    float h = rng.Range(1.6f, 2.8f);
                    k.Box(WM.Stone, sp + Vector3.up * h * 0.5f, new Vector3(rng.Range(0.7f, 1.1f), h, rng.Range(0.5f, 0.8f)), true, -a * Mathf.Rad2Deg + 90f, rng.Range(-6f, 6f), rng.Range(-5f, 5f));
                }
                // altar table of bones and stone
                k.Box(WM.Stone, new Vector3(0, 0.45f, 0), new Vector3(2.4f, 0.9f, 1.3f));
                k.Box(WM.Stone, new Vector3(0, 0.95f, 0), new Vector3(2.7f, 0.12f, 1.5f), false);
                for (int i = 0; i < 14; i++)
                    k.mb.Cylinder(WM.Bone, new Vector3(rng.Range(-1.1f, 1.1f), 1.02f, rng.Range(-0.6f, 0.6f)), rng.Range(0.3f, 0.6f), 0.03f, 0.02f, 5, true, Quaternion.Euler(rng.Range(60f, 90f), rng.Range(0, 360f), 0));
                k.mb.Sphere(WM.Bone, new Vector3(0.2f, 1.15f, 0), new Vector3(0.16f, 0.14f, 0.2f), 10, 7, 0.06f, 5);
                // antlers
                k.mb.Cylinder(WM.Bone, new Vector3(0.1f, 1.2f, 0), 0.7f, 0.03f, 0.01f, 5, false, Quaternion.Euler(0, 0, 35));
                k.mb.Cylinder(WM.Bone, new Vector3(0.3f, 1.2f, 0), 0.7f, 0.03f, 0.01f, 5, false, Quaternion.Euler(0, 0, -35));
                for (int i = 0; i < 6; i++)
                {
                    float a = i / 6f * Mathf.PI * 2f + 0.3f;
                    Props.Totem(k, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 5.2f + Vector3.down * 0.1f, -a * Mathf.Rad2Deg, rng.Range(0.9f, 1.3f));
                }
                // glowing sigil on the ground
                var smb = k.mb;
                for (int i = 0; i < 32; i++)
                {
                    float a0 = i / 32f * Mathf.PI * 2f, a1 = (i + 1) / 32f * Mathf.PI * 2f;
                    Vector3 p0 = new Vector3(Mathf.Cos(a0), 0.04f, Mathf.Sin(a0)), p1 = new Vector3(Mathf.Cos(a1), 0.04f, Mathf.Sin(a1));
                    smb.QuadM(WM.Ritual, p0 * 3.3f, p1 * 3.3f, p1 * 3.55f, p0 * 3.55f, true);
                }
                for (int i = 0; i < 8; i++)
                {
                    float a = i / 8f * Mathf.PI * 2f;
                    k.mb.Cylinder(WM.Candle, new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.2f, 0.3f, 0.05f, 0.05f, 6, true);
                }
                k.Finish();
                Refs.altarRoot = k.root;
                PointLight(parent, ap + Vector3.up * 1.6f, new Color(1f, 0.25f, 0.1f), 12f, 2.2f, true);

                var ago = new GameObject("AltarInteract");
                ago.transform.SetParent(k.root, false);
                ago.transform.localPosition = new Vector3(0, 1f, 0);
                var ai = ago.AddComponent<ActionInteractable>();
                ai.prompt = "Derramar querosene e queimar o altar";
                ai.failMessage = "Preciso descobrir como destruir isto. Talvez a resposta esteja na cabana.";
                ai.EnsureTrigger(new Vector3(3f, 2f, 2f));
                Refs.altar = ai;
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
