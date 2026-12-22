using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public partial class WorldBuilder
    {
        static BuildingSpec Spec(string name, Vector2 pos, float yRot, float w, float d, float h, Material outer, Material inner, Material floor, Material roof, RoofType rt)
        {
            return new BuildingSpec
            {
                name = name, pos = pos, yRot = yRot, w = w, d = d, h = h, outer = outer, inner = inner, floor = floor, roof = roof, roofType = rt,
                trim = WM.Trim, ceiling = WM.Plaster, foundation = WM.ConcreteDark
            };
        }

        /// <summary>Axis-aligned interior wall with an optional doorway (local coords).</summary>
        static void Partition(Kit k, Material m, Vector3 a, Vector3 b, float h, float doorT = -1f, float doorW = 1.3f)
        {
            bool alongX = Mathf.Abs(b.x - a.x) > Mathf.Abs(b.z - a.z);
            float len = alongX ? Mathf.Abs(b.x - a.x) : Mathf.Abs(b.z - a.z);
            Vector3 dir = (b - a).normalized;
            void Seg(float s0, float s1, float y0, float y1)
            {
                if (s1 - s0 < 0.02f) return;
                Vector3 c = a + dir * ((s0 + s1) * 0.5f) + Vector3.up * ((y0 + y1) * 0.5f);
                Vector3 size = alongX ? new Vector3(s1 - s0, y1 - y0, 0.12f) : new Vector3(0.12f, y1 - y0, s1 - s0);
                k.Box(m, c, size);
            }
            if (doorT < 0f) { Seg(0, len, 0, h); return; }
            float dc = doorT * len;
            Seg(0, dc - doorW * 0.5f, 0, h);
            Seg(dc + doorW * 0.5f, len, 0, h);
            Seg(dc - doorW * 0.5f, dc + doorW * 0.5f, 2.3f, h);
            // casing around the doorway and lining through it
            Vector3 dm = a + dir * dc, n = Vector3.Cross(dir, Vector3.up); var q = Quaternion.LookRotation(n, Vector3.up);
            foreach (float e in new[] { -1f, 1f })
            {
                k.detail.Box(WM.Trim, dm + dir * (e * (doorW * 0.5f - 0.012f)) + Vector3.up * 1.15f, new Vector3(0.024f, 2.3f, 0.14f), q);
                foreach (float f in new[] { -1f, 1f }) k.detail.Box(WM.Trim, dm + dir * (e * (doorW * 0.5f + 0.035f)) + n * (f * 0.068f) + Vector3.up * 1.17f, new Vector3(0.085f, 2.34f, 0.022f), q);
            }
            k.detail.Box(WM.Trim, dm + Vector3.up * 2.29f, new Vector3(doorW, 0.024f, 0.14f), q);
            foreach (float f in new[] { -1f, 1f }) k.detail.Box(WM.Trim, dm + n * (f * 0.069f) + Vector3.up * 2.35f, new Vector3(doorW + 0.2f, 0.1f, 0.026f), q);
        }

        /// <summary>Side windows of a family house: one over the kitchen sink, one in the living room, two in the bedroom.</summary>
        static void HouseSideWindows(BuildingSpec s)
        {
            float pz = s.d * 0.5f - 3.4f, bed = pz + 1.75f;
            s.right.Add(Opening.Window(pz - 3f, 1.2f, 1.2f, 2.15f)); s.right.Add(Opening.Window(bed, 1.0f));
            s.left.Add(Opening.Window(2.05f, 1.2f)); s.left.Add(Opening.Window(-bed, 1.0f, 1.25f, 2.15f));
        }

        void HouseInterior(Kit k, BuildingSpec s, int seed, bool abandoned)
        {
            float w = s.w, d = s.d;
            var rng = new Rng(seed);
            // bedroom partition at the back
            float pz = d * 0.5f - 3.4f;
            Partition(k, s.inner, new Vector3(-w * 0.5f, 0, pz), new Vector3(w * 0.5f, 0, pz), s.h, 0.75f);
            Props.Bed(k, new Vector3(-w * 0.5f + 1.1f, 0, d * 0.5f - 1.3f), 0f, abandoned);
            // the dresser stands clear of a back door (Ashford's houses have one there)
            bool backDoor = s.back.Exists(o => o.door && Mathf.Abs(-o.center - (-w * 0.5f + 2.6f)) < 1.2f);
            Props.Cabinet(k, new Vector3(backDoor ? 0.4f : -w * 0.5f + 2.6f, 0, d * 0.5f - 0.4f), 180f, 0.9f, 1.4f);
            float px = backDoor ? 1.7f : -1f;
            if (!s.back.Exists(o => Mathf.Abs(-o.center - px) < o.width * 0.5f + 0.5f)) Props.Picture(k, new Vector3(px, 1.7f, d * 0.5f - 0.13f), 180f);
            Props.Rug(k, new Vector3(-w * 0.5f + 2.4f, 0, pz + 1.3f), 0f, new Vector2(1.7f, 1.1f), rng.Chance(0.5f) ? WM.FabricRed : WM.Fabric);
            Props.Real(k.root, "nightstand", new Vector3(-w * 0.5f + 0.38f + 1.42f, 0, d * 0.5f - 0.36f), 180f, 0.8f);
            // living room (left front)
            Props.Sofa(k, new Vector3(-w * 0.5f + 0.6f, 0, -0.4f), 90f, rng.Chance(0.5f) ? WM.FabricRed : WM.Fabric);
            Props.Rug(k, new Vector3(-w * 0.25f, 0, -0.5f), 0f, new Vector2(2.2f, 1.6f), rng.Chance(0.5f) ? WM.FabricRed : WM.Fabric);
            Props.Table(k, new Vector3(-w * 0.25f + 0.2f, 0, -0.5f), 0f, 0.9f, 0.6f);
            Props.Shelf(k, new Vector3(-w * 0.5f + 0.3f, 0, -d * 0.5f + 1.2f), 90f, true, 1.1f, seed);
            // kitchen (right)
            Props.Stove(k, new Vector3(w * 0.5f - 0.5f, 0, pz - 0.6f), -90f);
            Props.FridgeUnit(k, new Vector3(w * 0.5f - 0.5f, 0, pz - 1.6f), -90f);
            Props.Counter(k, new Vector3(w * 0.5f - 0.45f, 0, pz - 3f), -90f, 1.6f, WM.TileWhite, WM.WoodLight);
            Props.KitchenSink(k, new Vector3(w * 0.5f - 0.45f, 0, pz - 3f), -90f);
            Props.RangeHood(k, new Vector3(w * 0.5f - 0.42f, 0, pz - 0.6f), -90f);
            Props.WallCupboard(k, new Vector3(w * 0.5f - 0.42f, 0, pz - 1.6f), -90f, 0.9f, 1.82f, Mathf.Min(2.5f, s.h - 0.25f));
            Props.Table(k, new Vector3(w * 0.25f, 0, -0.6f), 0f, 1.2f, 0.8f);
            Props.Real(k.root, "fan", new Vector3(-w * 0.25f, s.h - 0.52f, -0.5f), rng.Range(0f, 90f), 1f, null, false);
            if (!abandoned)
            {
                Props.Real(k.root, "oillamp", new Vector3(w * 0.25f + 0.3f, 0.8f, -0.5f), rng.Range(0f, 360f), 0.6f, null, false);
                Props.Real(k.root, "tv", new Vector3(-w * 0.25f, 0, -d * 0.5f + 0.55f), 0f, 1f);
            }
            else Props.Real(k.root, "box", new Vector3(-w * 0.25f + 0.8f, 0, -d * 0.5f + 0.7f), rng.Range(0f, 360f), 1f);
            Props.Chair(k, new Vector3(w * 0.25f - 0.5f, 0, -1.2f), 180f);
            Props.Chair(k, new Vector3(w * 0.25f + 0.5f, 0, 0.1f), abandoned ? 320f : 0f);
            if (abandoned)
            {
                Props.Crate(k, new Vector3(1.5f, 0, -d * 0.5f + 1f), 20f, 0.6f);
                Props.Chair(k, new Vector3(0.8f, 0, 0.8f), 70f);
            }
        }

        NpcCharacter Npc(string name, Vector3 pos, float yaw, Color shirt, Color pants, Color skin, bool hat, bool female)
        {
            return NpcCharacter.Create(root, pos, yaw, name, shirt, pants, skin, hat, female);
        }

        void BuildTown()
        {
            var parent = root.NewChild("Town");
            townRoot = parent;
            var doors = new List<DoorInteractable>();

            // ---------------- sidewalks
            var sk = new Kit("Sidewalks", parent, new Vector3(0, WorldMap.SmoothHeight(0, 0), 0), 0f);
            foreach (float side in new[] { -1f, 1f })
            {
                float z = side * 6.6f;
                float[] xs = side > 0 ? new[] { -95f, -4f, 4f, 95f } : new[] { -95f, 42f, 50f, 95f };
                for (int i = 0; i < xs.Length; i += 2)
                {
                    float x0 = xs[i], x1 = xs[i + 1];
                    for (float x = x0; x < x1; x += 5f)
                    {
                        float xe = Mathf.Min(x1, x + 5f);
                        float cx = (x + xe) * 0.5f;
                        // highest ground under the slab, so the terrain never pokes through the top
                        float top = float.MinValue;
                        for (int sx = 0; sx <= 2; sx++) for (int sz = -1; sz <= 1; sz++)
                            top = Mathf.Max(top, WorldMap.Height(Mathf.Lerp(x, xe, sx * 0.5f), z + sz * 1.6f));
                        float y = top - sk.root.position.y + 0.14f;
                        sk.Box(WM.Sidewalk, new Vector3(cx, y - 0.25f, z), new Vector3(xe - x - 0.004f, 0.5f, 3.2f));
                        sk.mb.Box(WM.Curb, new Vector3(cx, y - 0.245f, z - side * 1.6f), new Vector3(xe - x - 0.004f, 0.51f, 0.2f));   // kerb stone
                    }
                }
            }
            sk.Finish();

            // ---------------- sheriff station (small-town county office, early 90s: bright, tidy, working)
            {
                var s = Spec("Delegacia", WorldMap.Sheriff, 0f, 16f, 12f, 3.2f, WM.Brick, WM.PaintCream, WM.VinylWarm, WM.ConcreteDark, RoofType.Flat);
                s.ceiling = WM.CeilingTile;
                s.front.Add(new Opening { center = 0f, width = 1.8f, bottom = 0f, top = 2.4f, door = true, doubleDoor = true });
                s.front.Add(Opening.Window(-4.5f, 2.2f)); s.front.Add(Opening.Window(4.5f, 2.2f));
                s.left.Add(Opening.Window(-2f, 1.6f)); s.right.Add(Opening.Window(-2f, 1.6f));
                s.left.Add(Opening.Window(3.6f, 0.9f, 1.5f, 2.3f)); s.right.Add(Opening.Window(3.6f, 0.9f, 1.5f, 2.3f));
                s.back.Add(Opening.Window(3f, 0.8f, 1.6f, 2.3f)); s.back.Add(Opening.Window(-3f, 0.8f, 1.6f, 2.3f));
                s.floorSurface = Surface.Tile; s.fluorescent = true; s.lightCount = 4;
                s.lightColor = new Color(1f, 0.96f, 0.88f); s.lightIntensity = 2.4f;
                var k = BuildingBuilder.Build(s, parent, doors);
                float H = s.h;
                // wainscot along the office walls (skipping the double door), and on the cell-block partition
                Props.Wainscot(k, new Vector3(-7.9f, 0, -5.9f), new Vector3(-1f, 0, -5.9f), Vector3.forward);
                Props.Wainscot(k, new Vector3(1f, 0, -5.9f), new Vector3(7.9f, 0, -5.9f), Vector3.forward);
                Props.Wainscot(k, new Vector3(-7.9f, 0, -5.9f), new Vector3(-7.9f, 0, 1.1f), Vector3.right);
                Props.Wainscot(k, new Vector3(7.9f, 0, -5.9f), new Vector3(7.9f, 0, 1.1f), Vector3.left);
                Partition(k, WM.PaintCream, new Vector3(-8, 0, 1.2f), new Vector3(8, 0, 1.2f), H, 0.5f, 1.2f);
                Props.Wainscot(k, new Vector3(-7.9f, 0, 1.12f), new Vector3(-0.62f, 0, 1.12f), Vector3.back);
                Props.Wainscot(k, new Vector3(0.62f, 0, 1.12f), new Vector3(7.9f, 0, 1.12f), Vector3.back);
                Props.Doormat(k, new Vector3(0, 0, -5.3f), 0f);

                // lobby: waiting bench, plant-free and clean; reception counter on the right, railing on the left
                Props.Bench(k, new Vector3(-6f, 0, -5.45f), 180f);
                Props.Real(k.root, "armchairmod", new Vector3(-7.3f, 0, -4.2f), 70f, 1f);
                Props.WaterCooler(k, new Vector3(7.5f, 0, -5.5f), 90f);
                Props.CorkBoard(k, new Vector3(-4.6f, 1.55f, -5.86f), 180f, 1.4f, 0.8f, 3);
                Props.Railing(k, new Vector3(-7.9f, 0, -3.2f), new Vector3(-0.95f, 0, -3.2f));
                Props.Counter(k, new Vector3(2.9f, 0, -3.3f), 0f, 3.8f, WM.WoodLight, WM.Panel);
                Props.Computer(k, new Vector3(3.9f, 1.06f, -3.15f), 180f);
                Props.Phone(k, new Vector3(2.6f, 1.06f, -3.2f), 160f);
                Props.Real(k.root, "binder", new Vector3(1.6f, 1.06f, -3.25f), 80f, 1f, null, false);
                Props.Real(k.root, "clipboard", new Vector3(2.1f, 1.06f, -3.45f), 10f, 1f, null, false);
                Props.Chair(k, new Vector3(3.6f, 0, -2.5f), 0f);

                // bullpen: sheriff's desk (left) and the deputy's desk (right); sitters face the front door
                Props.Desk(k, new Vector3(-4.6f, 0, -1.1f), 180f, false);
                Props.Computer(k, new Vector3(-5.05f, 0.785f, -1.15f), 200f);
                Props.Phone(k, new Vector3(-4.0f, 0.785f, -0.85f), 170f);
                Props.DeskLamp(k, new Vector3(-3.95f, 0.785f, -1.3f), 150f);
                Props.Real(k.root, "notepads", new Vector3(-4.45f, 0.785f, -1.3f), 5f, 0.8f, null, false);
                Props.Chair(k, new Vector3(-4.6f, 0, -0.25f), 0f);
                Props.Chair(k, new Vector3(-4.3f, 0, -2.15f), 160f);                     // visitor chair, across the desk
                Props.Desk(k, new Vector3(4.4f, 0, -0.9f), 180f, false);
                Props.Computer(k, new Vector3(4.85f, 0.785f, -0.75f), 165f);
                Props.Phone(k, new Vector3(3.85f, 0.785f, -0.7f), 190f);
                Props.Real(k.root, "radio", new Vector3(4.2f, 0.785f, -1.15f), 0f, 0.8f, null, false);
                Props.Real(k.root, "clipboard", new Vector3(3.95f, 0.785f, -1.2f), -20f, 1f, null, false);
                Props.Chair(k, new Vector3(4.4f, 0, -0.05f), -10f);
                // filing wall, maps and notices
                for (int i = 0; i < 3; i++) Props.FilingCabinet(k, new Vector3(-7.55f, 0, -0.4f + i * 0.5f), -90f);
                Props.Real(k.root, "drawercab", new Vector3(7.55f, 0, 0.45f), -90f, 0.72f);
                Props.CoffeeStation(k, new Vector3(7.6f, 0, -0.55f), 90f);
                Props.CorkBoard(k, new Vector3(-3.2f, 1.6f, 1.12f), 0f, 1.8f, 1f, 7);
                Props.WallMap(k, new Vector3(3.4f, 1.65f, 1.12f), 0f);
                Props.Real(k.root, "clock", new Vector3(1.6f, 2.45f, 1.11f), 180f, 1f, null, false);
                Props.FlagStand(k, new Vector3(-6.6f, 0, 0.7f), 30f);
                Props.Real(k.root, "fan", new Vector3(0f, H - 0.52f, -1.6f), 0f, 1f, null, false);
                Props.Shelf(k, new Vector3(7.55f, 0, -4.1f), -90f, true, 1.2f, 4);

                // cell block
                Props.JailBars(k, new Vector3(-7.9f, 0, 3.4f), new Vector3(-1.5f, 0, 3.4f), 2.6f);
                Props.JailBars(k, new Vector3(1.5f, 0, 3.4f), new Vector3(7.9f, 0, 3.4f), 2.6f);
                Partition(k, WM.PaintWhite, new Vector3(-1.5f, 0, 3.4f), new Vector3(-1.5f, 0, 6f), H);
                Partition(k, WM.PaintWhite, new Vector3(1.5f, 0, 3.4f), new Vector3(1.5f, 0, 6f), H);
                Props.Bed(k, new Vector3(-6f, 0, 4.8f), 90f, false, true); Props.Bed(k, new Vector3(6f, 0, 4.8f), -90f, false, true);
                Props.Real(k.root, "bucket", new Vector3(-2.2f, 0, 5.5f), 0f, 0.8f);
                Props.Bench(k, new Vector3(0f, 0, 5.5f), 0f);
                k.Finish();
                Refs.sheriffStation = k.root;
                Props.Document(parent, k.World(new Vector3(-4.25f, 0.8f, -1.0f)), 20f, "sheriff_report");
                Props.Ammo(parent, k.World(new Vector3(-7.55f, 1.34f, 0.1f)), 10);
                Props.Medkit(parent, k.World(new Vector3(7.55f, 0.92f, -0.25f)));
                // the sheriff stands at the front corner of her desk, clear of the chair, facing whoever walks in
                Refs.sheriff = Npc(StoryContent.Sheriff, k.World(new Vector3(-3.1f, 0, -2.45f)), 195f, new Color(0.55f, 0.48f, 0.32f), new Color(0.25f, 0.24f, 0.2f), new Color(0.85f, 0.68f, 0.55f), true, true);
                Refs.calebSafeSpot = k.World(new Vector3(-4.6f, 0, -4.7f)); Refs.calebSafeYaw = 180f;
                Props.SignText(parent, k.World(new Vector3(0, 3.75f, -6.2f)), k.root.rotation, "DELEGACIA DO CONDADO", 7f, 0.8f, 40, new Color(0.9f, 0.88f, 0.8f), null);
                var flag = Props.Standalone("Flagpole", parent, WorldMap.Sheriff + new Vector2(-9.5f, -7.5f), 0f);
                flag.Cyl(WM.Metal, Vector3.zero, 7f, 0.06f, true, 8, 0.04f);
                flag.Finish();
                Props.Car(parent, WorldMap.Ground(WorldMap.Sheriff + new Vector2(6f, -9.5f), 0f), 90f, WM.CarPolice, false);
            }

            // ---------------- general store (false front)
            {
                var s = Spec("Mercearia", new Vector2(-14f, 18f), 0f, 12f, 14f, 4f, WM.SidingBlue, WM.Wallpaper, WM.Floor, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3.6f, 2.4f, 0.8f, 2.8f)); s.front.Add(Opening.Window(3.6f, 2.4f, 0.8f, 2.8f));
                s.porch = true; s.porchDepth = 2.2f;
                s.parapet = 2.1f;   // false front, behind the sign
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int i = 0; i < 3; i++) Props.Shelf(k, new Vector3(-4f + i * 4f, 0, 2.5f), 0f, true, 2.5f, 10 + i);
                Props.Counter(k, new Vector3(3.5f, 0, -3f), 0f, 3f);
                Props.Crate(k, new Vector3(-5f, 0, -5.5f), 15f); Props.Crate(k, new Vector3(-5.2f, 0.8f, -5.4f), 40f, 0.6f);
                Props.Barrel(k, new Vector3(-4.8f, 0, -3.8f), WM.Wood);
                k.Finish();
                Refs.store = k.root;
                Props.SignText(parent, k.World(new Vector3(0, 5.3f, -7.2f)), k.root.rotation, "MERCEARIA HOLLIS", 9f, 1.2f, 60, new Color(0.95f, 0.92f, 0.82f), null);
                Props.Ammo(parent, k.World(new Vector3(3.2f, 1.06f, -3f)), 12);
            }

            // ---------------- boarded hardware store
            {
                var s = Spec("Ferragens", new Vector2(17f, 17f), 0f, 10f, 10f, 3.4f, WM.SidingGrey, WM.Plaster, WM.Floor, WM.Shingles, RoofType.Gable);
                s.front.Add(new Opening { center = 0f, width = 1.3f, top = 2.25f, door = true, locked = true, lockedMsg = "Pregada com tábuas por dentro. Ninguém entra aqui há meses." });
                s.front.Add(new Opening { center = -3f, width = 1.6f, bottom = 0.9f, top = 2.2f, boarded = true });
                s.front.Add(new Opening { center = 3f, width = 1.6f, bottom = 0.9f, top = 2.2f, boarded = true });
                s.lights = false;
                var k = BuildingBuilder.Build(s, parent, doors);
                k.Finish();
                Props.SignText(parent, k.World(new Vector3(0, 2.8f, -5.25f)), k.root.rotation, "FERRAGENS — FECHADO", 6f, 0.7f, 36, new Color(0.15f, 0.12f, 0.1f), WM.Sign);
            }

            // ---------------- houses
            var houses = new[]
            {
                (new Vector2(45f, 21f), 0f, WM.SidingWhite, WM.Wallpaper, 1, false, "Casa dos Miller"),
                (new Vector2(70f, 21f), 0f, WM.SidingCream, WM.Plaster, 2, false, "Casa"),
                (new Vector2(-18f, -20f), 180f, WM.SidingBlue, WM.WallpaperRed, 3, false, "Casa"),
                (new Vector2(-45f, -21f), 180f, WM.SidingGrey, WM.Wallpaper, 4, true, "Casa à Venda"),
                (new Vector2(66f, -22f), 180f, WM.SidingSage, WM.Plaster, 5, false, "Casa"),
                (new Vector2(-70f, 22f), 0f, WM.SidingWhite, WM.PaintBlue, 6, false, "Casa"),
            };
            foreach (var h in houses)
            {
                var s = Spec(h.Item7, h.Item1, h.Item2, 10f, 9f, 2.9f, h.Item3, h.Item4, WM.Floor, h.Item6 ? WM.Shingles : h.Item5 % 3 == 0 ? WM.ShinglesBrown : h.Item5 % 2 == 0 ? WM.ShinglesRed : WM.Shingles, RoofType.Gable);
                s.front.Add(Opening.Door(0f)); s.front.Add(Opening.Window(-3f)); s.front.Add(Opening.Window(3f));
                HouseSideWindows(s); s.back.Add(Opening.Window(-2.6f)); s.back.Add(Opening.Window(0.35f, 1f));
                s.porch = true;
                s.lights = !h.Item6; s.lightIntensity = 2f;
                var k = BuildingBuilder.Build(s, parent, doors);
                HouseInterior(k, s, h.Item5 * 7, h.Item6);
                Props.Mailbox(k, new Vector3(3.5f, 0, -9f), 0f);
                k.Finish();
                if (h.Item6)
                {
                    Props.Document(parent, k.World(new Vector3(2.5f, 0.8f, -0.6f)), 30f, "house_letter");
                    Props.Ammo(parent, k.World(new Vector3(-4.6f, 0.62f, 3.3f)), 8);
                }
                if (h.Item5 == 1) Props.Ammo(parent, k.World(new Vector3(2.5f, 0.8f, -0.4f)), 8);
                if (h.Item5 == 2) Props.Medkit(parent, k.World(new Vector3(-2.3f, 1.42f, 4.1f)));
                if (h.Item5 == 3) Props.Ammo(parent, k.World(new Vector3(-2.5f, 0.8f, -0.5f)), 8);
                if (h.Item5 == 6) Props.Medkit(parent, k.World(new Vector3(2.5f, 0.8f, -0.5f)));
            }

            // ---------------- bar
            {
                var s = Spec("Bar Cervo Negro", WorldMap.Bar, 180f, 16f, 12f, 3.8f, WM.SidingRed, WM.WallpaperRed, WM.FloorDark, WM.MetalRoof, RoofType.Flat);
                s.front.Add(Opening.Door(-3f)); s.front.Add(Opening.Window(2f, 2.2f)); s.front.Add(Opening.Window(5.6f, 2.2f));
                s.right.Add(Opening.Window(0f, 1.4f)); s.back.Add(Opening.Door(5f));
                s.lightColor = new Color(1f, 0.72f, 0.45f); s.lightIntensity = 2.6f;
                var k = BuildingBuilder.Build(s, parent, doors);
                Props.Counter(k, new Vector3(-3f, 0, 3f), 0f, 7f, WM.WoodLight, WM.Wood);
                for (int i = 0; i < 6; i++) Props.BarStool(k, new Vector3(-6f + i * 1.15f, 0, 2.2f));
                Props.Shelf(k, new Vector3(-3f, 0, 5.7f), 180f, false, 6f, Props.NoGoods);
                for (int sh = 0; sh < 3; sh++) Props.Bottles(k, new Vector3(-3f, (PH.Has("shelfsteel2") ? 0.665f + sh * 0.507f : 0.62f + sh * 0.5f), 5.72f), 0f, 14, 50 + sh);
                Props.Real(k.root, "register", new Vector3(-5.6f, 1.06f, 3.05f), 180f, 0.75f, null, false);
                Props.Real(k.root, "cagelight", new Vector3(4f, 3.8f - 0.74f, 1.5f), 0f, 1f, null, false);
                Props.Real(k.root, "clock", new Vector3(7.85f, 2.4f, -3.5f), -90f, 1f, null, false);
                Props.Real(k.root, "barrels", new Vector3(6.9f, 0, 3.2f), 30f, 1f, "a");
                Props.PoolTable(k, new Vector3(4f, 0, 1.5f), 0f);
                for (int i = 0; i < 2; i++)
                {
                    Props.Table(k, new Vector3(-5f + i * 3.5f, 0, -3.5f), 0f, 1f, 1f);
                    Props.Chair(k, new Vector3(-5f + i * 3.5f, 0, -4.3f), 180f); Props.Chair(k, new Vector3(-5f + i * 3.5f, 0, -2.7f), 0f);
                }
                k.Box(WM.Wood, new Vector3(7.2f, 0.8f, 4.8f), new Vector3(1f, 1.6f, 0.6f)); // jukebox
                Prim.Part(k.root, PrimitiveType.Cube, new Vector3(7.2f, 1.1f, 4.49f), new Vector3(0.8f, 0.6f, 0.02f), WM.Neon, null, "jukebox_glow", false);
                k.Finish();
                Refs.bar = k.root;
                Refs.bartender = Npc(StoryContent.Bartender, k.World(new Vector3(-3f, 0, 4.2f)), 180f, new Color(0.85f, 0.83f, 0.78f), new Color(0.15f, 0.13f, 0.12f), new Color(0.78f, 0.6f, 0.48f), false, false);
                Props.Document(parent, k.World(new Vector3(-1f, 1.07f, 3f)), 10f, "bar_ledger");
                var poster = Props.Document(parent, k.World(new Vector3(-7.85f, 1.5f, -1f)), 0f, "missing_poster");
                poster.transform.rotation = k.root.rotation * Quaternion.Euler(0, 90, 90);
                // neon sign + hum
                var neon = Props.SignText(parent, k.World(new Vector3(0, 4.4f, -6.25f)), k.root.rotation, "CERVO NEGRO", 6f, 1.1f, 64, new Color(1f, 0.45f, 0.2f), null, true);
                var nl = new GameObject("NeonLight").AddComponent<Light>();
                nl.transform.position = k.World(new Vector3(0, 4.2f, -7.2f));
                nl.type = LightType.Point; nl.color = new Color(1f, 0.4f, 0.15f); nl.range = 12f; nl.intensity = 11f; nl.shadows = LightShadows.None;
                nl.transform.SetParent(parent, true);
                var hum = nl.gameObject.AddComponent<AudioSource>();
                hum.clip = SoundBank.I?.NeonHum; hum.loop = true; hum.spatialBlend = 1f; hum.minDistance = 1.5f; hum.maxDistance = 14f; hum.volume = 0.4f;
                if (hum.clip != null) hum.Play();
                Props.Car(parent, WorldMap.Ground(WorldMap.Bar + new Vector2(-10f, 9.5f), 0f), 95f, WM.CarBlue);
            }

            // ---------------- church + graveyard
            {
                var s = Spec("Capela", WorldMap.Church, 0f, 9f, 16f, 5.5f, WM.SidingWhite, WM.Plaster, WM.FloorDark, WM.Shingles, RoofType.Gable);
                s.roofPitch = 0.65f;
                s.front.Add(new Opening { center = 0f, width = 2f, top = 2.8f, door = true, doubleDoor = true });
                for (int i = 0; i < 3; i++) { s.left.Add(Opening.Window(-4f + i * 4f, 1f, 1.5f, 4.2f)); s.right.Add(Opening.Window(-4f + i * 4f, 1f, 1.5f, 4.2f)); }
                s.lightColor = new Color(1f, 0.8f, 0.55f); s.lightIntensity = 1.6f;
                var k = BuildingBuilder.Build(s, parent, doors);
                for (int r = 0; r < 6; r++)
                {
                    Props.Bench(k, new Vector3(-2.2f, 0, -5f + r * 1.6f), 180f);
                    Props.Bench(k, new Vector3(2.2f, 0, -5f + r * 1.6f), 180f);
                }
                k.Box(WM.Wood, new Vector3(0, 0.5f, 6.5f), new Vector3(2.2f, 1f, 0.9f));
                k.Box(WM.Wood, new Vector3(0, 0.15f, 6.8f), new Vector3(5f, 0.3f, 2.2f));
                k.Box(WM.Wood, new Vector3(0, 3.2f, 7.8f), new Vector3(0.18f, 2.6f, 0.1f), false);
                k.Box(WM.Wood, new Vector3(0, 3.8f, 7.8f), new Vector3(1.3f, 0.18f, 0.1f), false);
                for (int c = 0; c < 6; c++) k.mb.Cylinder(WM.Candle, new Vector3(-0.8f + c * 0.32f, 1f, 6.5f), 0.18f, 0.025f, 0.025f, 6, true);
                // steeple
                k.mb.Box(WM.SidingWhite, new Vector3(0, 8.4f, -6.9f), new Vector3(2.6f, 5f, 2.6f));
                foreach (float ex in new[] { -1f, 1f }) foreach (float ez in new[] { -1f, 1f }) k.mb.Box(WM.Trim, new Vector3(ex * 1.27f, 8.4f, -6.9f + ez * 1.27f), new Vector3(0.18f, 5f, 0.18f));
                k.mb.Box(WM.Trim, new Vector3(0, 10.95f, -6.9f), new Vector3(3.1f, 0.18f, 3.1f)); k.mb.Box(WM.Trim, new Vector3(0, 10.78f, -6.9f), new Vector3(2.85f, 0.2f, 2.85f));
                for (int f = 0; f < 4; f++)
                {
                    // louvred belfry openings under a pointed hood
                    var fq = Quaternion.Euler(0, f * 90f, 0); Vector3 fn = fq * Vector3.back, fr = fq * Vector3.right, fc = new Vector3(0, 9.5f, -6.9f) + fn * 1.31f;
                    k.mb.Box(WM.WindowDark, fc, new Vector3(1.0f, 1.6f, 0.03f), fq);
                    foreach (float e in new[] { -1f, 1f }) k.mb.Box(WM.Trim, fc + fr * (e * 0.55f), new Vector3(0.12f, 1.7f, 0.1f), fq);
                    k.mb.Box(WM.Trim, fc - Vector3.up * 0.84f, new Vector3(1.35f, 0.1f, 0.16f), fq);
                    foreach (float e in new[] { -1f, 1f }) k.mb.Box(WM.Trim, fc + Vector3.up * 0.98f + fr * (e * 0.32f), new Vector3(0.78f, 0.11f, 0.13f), fq * Quaternion.Euler(0, 0, -32f * e));
                    for (int l = 0; l < 9; l++) k.detail.Box(WM.Trim, fc + fn * 0.03f + Vector3.up * (-0.7f + l * 0.17f), new Vector3(0.98f, 0.13f, 0.02f), fq * Quaternion.Euler(30f, 0, 0));
                }
                k.mb.Cylinder(WM.Shingles, new Vector3(0, 11.0f, -6.9f), 3.4f, 1.95f, 0.04f, 4, true, Quaternion.Euler(0, 45, 0));
                k.Box(WM.Metal, new Vector3(0, 14.8f, -6.9f), new Vector3(0.08f, 1.2f, 0.08f), false);
                k.Box(WM.Metal, new Vector3(0, 15.05f, -6.9f), new Vector3(0.6f, 0.08f, 0.08f), false);
                k.Finish();
                Props.Document(parent, k.World(new Vector3(0.4f, 1.02f, 6.4f)), 0f, "church_note");
                Refs.church = k.root;
                var candleLight = new GameObject("CandleLight").AddComponent<Light>();
                candleLight.transform.position = k.World(new Vector3(0, 1.6f, 6.3f)); candleLight.transform.SetParent(parent, true);
                candleLight.type = LightType.Point; candleLight.range = 7f; candleLight.intensity = 3.5f; candleLight.color = new Color(1f, 0.65f, 0.3f); candleLight.shadows = LightShadows.None;
                candleLight.gameObject.AddComponent<LightFlicker>().strength = 0.3f;

                var gk = new Kit("Graveyard", parent, WorldMap.Ground(WorldMap.Church), 0f);
                var rng = new Rng(77);
                for (int i = 0; i < 26; i++)
                {
                    float x = (i % 2 == 0 ? -1 : 1) * rng.Range(7f, 16f);
                    float z = rng.Range(-12f, 14f);
                    Vector3 lp = new Vector3(x, WorldMap.GroundHeight(WorldMap.Church.x + x, WorldMap.Church.y + z) - gk.root.position.y, z);
                    Props.Tombstone(gk, lp, rng.Range(-8f, 8f), i);
                }
                // mausoleum (secret stash)
                gk.Box(WM.Stone, new Vector3(15f, 1.4f, 15f), new Vector3(3.6f, 0.2f, 4f));
                gk.Box(WM.Stone, new Vector3(13.4f, 0.7f, 15f), new Vector3(0.3f, 1.4f, 3.6f));
                gk.Box(WM.Stone, new Vector3(16.6f, 0.7f, 15f), new Vector3(0.3f, 1.4f, 3.6f));
                gk.Box(WM.Stone, new Vector3(15f, 0.7f, 16.8f), new Vector3(3.4f, 1.4f, 0.3f));
                gk.Box(WM.Stone, new Vector3(15f, 1.8f, 15f), new Vector3(2.8f, 0.6f, 3.2f), false);
                gk.Finish();
                Props.Ammo(parent, gk.World(new Vector3(15f, 0.05f, 15.8f)), 16);
                Props.Medkit(parent, gk.World(new Vector3(14.4f, 0.05f, 15.6f)));
                Props.Fence(parent, WorldMap.Church + new Vector2(-18f, -16f), WorldMap.Church + new Vector2(-6f, -16f), WM.Metal);
                Props.Fence(parent, WorldMap.Church + new Vector2(6f, -16f), WorldMap.Church + new Vector2(18f, -16f), WM.Metal);
                Props.Fence(parent, WorldMap.Church + new Vector2(-18f, -16f), WorldMap.Church + new Vector2(-18f, 19f), WM.Metal, true);
                Props.Fence(parent, WorldMap.Church + new Vector2(18f, -16f), WorldMap.Church + new Vector2(18f, 19f), WM.Metal, true);
            }

            // ---------------- water tower (secret)
            Props.WaterTower(parent, new Vector2(-74f, -36f));
            Props.Document(parent, WorldMap.Ground(new Vector2(-73.5f, -34.5f), 0.05f), 0f, "tower_note");
            Props.Ammo(parent, WorldMap.Ground(new Vector2(-75f, -35f), 0.05f), 24);
            {
                var ck = Props.Standalone("TowerCrates", parent, new Vector2(-74.5f, -35.5f), 15f);
                Props.Crate(ck, new Vector3(1.6f, 0, 0.8f), 10f); Props.Crate(ck, new Vector3(1.7f, 0.8f, 0.9f), 35f, 0.6f);
                ck.Finish();
            }

            try { BuildBlackwoodExpansion(parent, doors); } catch (System.Exception e) { Debug.LogError("[Blackwood] expansão: " + e); }

            // ---------------- street furniture
            for (float x = -80f; x <= 80f; x += 22f)
            {
                Props.StreetLamp(parent, new Vector2(x, 8.4f), 180f);
                Props.StreetLamp(parent, new Vector2(x + 11f, -8.4f), 0f);
            }
            {
                var fk = new Kit("Furniture", parent, new Vector3(0, WorldMap.SmoothHeight(0, 0), 0), 0f);
                float y0 = fk.root.position.y;
                Vector3 L(float x, float z) => new Vector3(x, WorldMap.Height(x, z) - y0 + 0.15f, z);
                Props.Bench(fk, L(-28f, 7.5f), 0f); Props.Bench(fk, L(12f, -7.6f), 180f); Props.Bench(fk, L(52f, 7.5f), 0f);
                Props.TrashCan(fk, L(-31f, 7.4f)); Props.TrashCan(fk, L(15f, -7.4f), true); Props.TrashCan(fk, L(36f, -7.4f));
                Props.Barrel(fk, L(22f, -12f)); Props.Barrel(fk, L(23f, -12.6f));
                Props.Crate(fk, L(37f, -13f), 30f);
                fk.Finish();
            }
            Props.Car(parent, WorldMap.Ground(new Vector2(-25f, -4.6f), 0f), 92f, WM.CarRed);
            Props.Car(parent, WorldMap.Ground(new Vector2(58f, 4.6f), 0f), -88f, WM.CarWhite, false, true);
            // player's truck at the start
            Vehicle.Create(parent, WorldMap.Ground(new Vector2(-68f, -2.9f), 0f), 90f);   // drivable, parked in the street clear of the curb

            Props.RoadSign(parent, new Vector2(-104f, 9f), 90f, "BEM-VINDO A BLACKWOOD\nPop. 312");
            Props.RoadSign(parent, new Vector2(100f, -9f), -90f, "BLACKWOOD\nVolte sempre");
            Props.RoadSign(parent, new Vector2(118f, 9f), 90f, "ROTA 9 LESTE\nPosto Petro 9 — 150 m");
            Props.RoadSign(parent, new Vector2(-112f, -9f), 180f, "FAZENDA HALE\nEstrada de terra ↙");
            Props.RoadSign(parent, new Vector2(5f, 72f), 180f, "CAPELA\nTrilha do Bosque ↑");
            Props.RoadSign(parent, new Vector2(156f, 14f), 180f, "LAGO SILENCIOSO\n↑ Trilha");

            Props.PowerLine(parent, new[] { new Vector2(-150, 12), new Vector2(-110, 12), new Vector2(-70, 12), new Vector2(-30, 12), new Vector2(10, 12), new Vector2(50, 12), new Vector2(90, 12), new Vector2(130, 16), new Vector2(170, 22), new Vector2(210, 27), new Vector2(250, 29) });
            Props.PowerLine(parent, new[] { new Vector2(-110, -10), new Vector2(-135, -45), new Vector2(-160, -88), new Vector2(-185, -132), new Vector2(-205, -170) });

            Refs.townLights.AddRange(Props.NightLights);
        }
    }
}
