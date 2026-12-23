using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    // Etapa 2: household and shop objects built from the second batch of real models, plus the table tops and counters
    // that the dresser may lay things on.
    public static partial class Props
    {
        /// <summary>A free horizontal top (table, counter) that the interior dresser may lay small objects on.</summary>
        public struct Top { public Kit kit; public Vector3 p; public float rot, w, d, y; public bool counter; }
        public static readonly List<Top> Tops = new List<Top>();
        static void AddTop(Kit k, Vector3 p, float rot, float w, float d, float y, bool counter) => Tops.Add(new Top { kit = k, p = p, rot = rot, w = w, d = d, y = p.y + y, counter = counter });

        static int Vary(Kit k, Vector3 p, int n)
        {
            var w = k.World(p);
            return Mathf.Abs((int)(w.x * 3.1f) * 7 + (int)(w.z * 2.7f) * 13) % n;
        }

        /// <summary>Framed photograph or painting; idx picks one of the eight pictures of the atlas (-1 = by position).</summary>
        public static void FramedPicture(Kit k, Vector3 c, float rot, float scale = 1f, int idx = -1)
        {
            var q = Quaternion.Euler(0, rot, 0);
            int i = idx >= 0 ? idx % 8 : Vary(k, c, 8);
            float w = 0.54f * scale, h = 0.40f * scale;
            if (!R(k, "frame1", c - Vector3.up * 0.23f * scale + q * new Vector3(0, 0, 0.012f), rot + 180f, scale, null, false))
                k.mb.Box(WM.TrimDark, c, new Vector3(0.6f, 0.46f, 0.03f) * scale, q);
            Vector3 f = c + q * new Vector3(0, 0, -0.014f), r = q * Vector3.right * w * 0.5f, u = Vector3.up * h * 0.5f;
            // atlas: 2 columns x 4 rows of 2:1 pictures, cropped to the frame
            float u0 = (i % 2) * 0.5f + 0.085f, u1 = u0 + 0.33f, v0 = (i / 2) * 0.25f + 0.004f, v1 = v0 + 0.242f;
            k.mb.Quad(WM.Pictures, f - r - u, f + r - u, f + r + u, f - r + u, new Vector2(u0, v0), new Vector2(u1, v0), new Vector2(u1, v1), new Vector2(u0, v1));
        }

        /// <summary>Two-door refrigerated display with lit shelves and drinks: shops and bars.</summary>
        static void DrinksFridge(Kit k, Vector3 p, float rot, float w, float h)
        {
            var q = Quaternion.Euler(0, rot, 0); const float d = 0.6f, t = 0.05f;
            k.Collider(p + Vector3.up * h * 0.5f, new Vector3(w, h, d), q, Surface.Metal);
            void X(Material m, Vector3 o, Vector3 s) => k.mb.Box(m, p + q * o, s, q);
            X(WM.Fridge, new Vector3(-w * 0.5f + t * 0.5f, h * 0.5f, 0), new Vector3(t, h, d)); X(WM.Fridge, new Vector3(w * 0.5f - t * 0.5f, h * 0.5f, 0), new Vector3(t, h, d));
            X(WM.White, new Vector3(0, h * 0.5f, d * 0.5f - 0.02f), new Vector3(w, h, 0.04f)); X(WM.Fridge, new Vector3(0, 0.1f, 0), new Vector3(w, 0.2f, d)); X(WM.CarRed, new Vector3(0, h - 0.12f, 0), new Vector3(w, 0.24f, d));
            X(WM.LampOn, new Vector3(0, h - 0.26f, -d * 0.5f + 0.08f), new Vector3(w - 0.12f, 0.025f, 0.04f));
            var rng = new Rng(Vary(k, p, 97) + 5);
            var drinks = new[] { WM.CarRed, WM.BookGreen, WM.White, WM.CarBlue, WM.LineYellow };
            int rows = 4; float y0 = 0.22f, step = (h - 0.55f) / rows;
            for (int s = 0; s < rows; s++)
            {
                float y = y0 + s * step;
                X(WM.Chrome, new Vector3(0, y, 0.02f), new Vector3(w - 0.1f, 0.012f, d - 0.12f));
                for (float x = -w * 0.5f + 0.12f; x < w * 0.5f - 0.1f;)
                {
                    var m = rng.Pick(drinks); int n = rng.Range(2, 5); bool bottle = s % 2 == 0;
                    for (int i = 0; i < n && x < w * 0.5f - 0.1f; i++, x += 0.082f)
                    {
                        Vector3 b = p + q * new Vector3(x, y + 0.006f, -0.12f);
                        if (bottle) { k.detail.Cylinder(m, b, 0.15f, 0.031f, 0.031f, 8, false); k.detail.Cylinder(m, b + Vector3.up * 0.15f, 0.08f, 0.03f, 0.012f, 8, true); }
                        else k.detail.Cylinder(m, b, 0.12f, 0.033f, 0.033f, 8, true);
                    }
                    x += 0.02f;
                }
            }
            for (int i = 0; i < 2; i++)
            {
                float cx = (i - 0.5f) * (w - t), pw = (w - t) * 0.5f;
                X(WM.Glass, new Vector3(cx, h * 0.5f - 0.02f, -d * 0.5f - 0.005f), new Vector3(pw - 0.05f, h - 0.5f, 0.012f));
                foreach (float e in new[] { -1f, 1f }) X(WM.Chrome, new Vector3(cx + e * (pw * 0.5f - 0.02f), h * 0.5f - 0.02f, -d * 0.5f - 0.005f), new Vector3(0.035f, h - 0.44f, 0.03f));
                X(WM.Chrome, new Vector3(cx + (i == 0 ? 1f : -1f) * (pw * 0.5f - 0.05f), h * 0.52f, -d * 0.5f - 0.045f), new Vector3(0.02f, 0.4f, 0.03f));
            }
        }

        /// <summary>Kitchen wall run over a counter: sink with tap, backsplash; hood over the stove.</summary>
        public static void KitchenSink(Kit k, Vector3 counter, float rot)
        {
            var q = Quaternion.Euler(0, rot, 0);
            void X(Material m, Vector3 o, Vector3 s) => k.detail.Box(m, counter + q * o, s, q);
            X(WM.Chrome, new Vector3(0, 1.063f, -0.02f), new Vector3(0.56f, 0.01f, 0.44f)); X(WM.Metal, new Vector3(0, 1.069f, -0.03f), new Vector3(0.44f, 0.004f, 0.32f));
            k.detail.Cylinder(WM.Chrome, counter + q * new Vector3(0, 1.065f, 0.2f), 0.2f, 0.016f, 0.013f, 8, true);
            k.detail.Cylinder(WM.Chrome, counter + q * new Vector3(0, 1.255f, 0.2f), 0.17f, 0.011f, 0.011f, 8, true, q * Quaternion.Euler(-82f, 0, 0));
            foreach (float e in new[] { -1f, 1f }) k.detail.Cylinder(WM.Chrome, counter + q * new Vector3(e * 0.08f, 1.065f, 0.21f), 0.06f, 0.02f, 0.014f, 8, true);
        }

        public static void RangeHood(Kit k, Vector3 stove, float rot)
        {
            var q = Quaternion.Euler(0, rot, 0);
            k.detail.Box(WM.Fridge, stove + q * new Vector3(0, 1.72f, 0.05f), new Vector3(0.74f, 0.14f, 0.5f), q);
            k.detail.Box(WM.Fridge, stove + q * new Vector3(0, 2.05f, 0.18f), new Vector3(0.42f, 0.55f, 0.26f), q);
            k.detail.Box(WM.Black, stove + q * new Vector3(0, 1.648f, 0.05f), new Vector3(0.6f, 0.006f, 0.36f), q);
        }

        public static void WallCupboard(Kit k, Vector3 p, float rot, float w, float y0, float y1)
        {
            var q = Quaternion.Euler(0, rot, 0); int n = Mathf.Max(1, Mathf.RoundToInt(w / 0.45f));
            k.mb.Box(WM.WoodLight, p + q * new Vector3(0, (y0 + y1) * 0.5f, 0.14f), new Vector3(w, y1 - y0, 0.32f), q);
            for (int i = 0; i < n; i++)
            {
                Vector3 c = p + q * new Vector3((i + 0.5f - n * 0.5f) * w / n, (y0 + y1) * 0.5f, -0.03f);
                k.detail.Box(WM.WoodLight, c, new Vector3(w / n - 0.02f, y1 - y0 - 0.03f, 0.02f), q);
                k.detail.Box(WM.Wood, c + q * new Vector3(0, 0, -0.012f), new Vector3(w / n - 0.14f, y1 - y0 - 0.15f, 0.01f), q);
                k.detail.Sphere(WM.Brass, c + q * new Vector3((i % 2 == 0 ? 1f : -1f) * (w / n * 0.5f - 0.05f), -(y1 - y0) * 0.32f, -0.03f), Vector3.one * 0.016f, 8, 6);
            }
        }

        public static void TableLamp(Kit k, Vector3 p, bool lit)
        {
            k.detail.Cylinder(WM.Brass, p, 0.03f, 0.07f, 0.055f, 12, true); k.detail.Cylinder(WM.Porcelain, p + Vector3.up * 0.03f, 0.2f, 0.05f, 0.025f, 12, false);
            k.detail.Cylinder(lit ? WM.LampShade : WM.Curtain, p + Vector3.up * 0.23f, 0.18f, 0.14f, 0.09f, 16, false);
        }
    }

    /// <summary>
    /// Furnishes every enterable building according to what it is (Etapa 2). Missions, saves and routines depend on the
    /// existing furniture, so nothing is moved: this pass only adds objects against free walls and on free table tops, after
    /// checking doors, windows, colliders, pickups and characters. It runs before the navmesh is baked, so people walk
    /// around what it adds. Everything indoors is hidden from the renderer beyond a distance (InteriorCuller).
    /// </summary>
    public static class InteriorDresser
    {
        enum Kind { House, Diner, Bar, Store, Office, Motel, Garage, Barn, Church, Cabin, Empty, None }

        struct Item
        {
            public string n; public float scale, w, d, h, y, yaw; public bool wall;
            /// <summary>Floor item: footprint w x d, height h.</summary>
            public static Item F(string n, float w, float d, float h, float scale = 1f, float yaw = 0f) => new Item { n = n, w = w, d = d, h = h, scale = scale, yaw = yaw };
            /// <summary>Hung item: centre height y.</summary>
            public static Item W(string n, float w, float h, float y, float scale = 1f, float d = 0.12f) => new Item { n = n, w = w, h = h, y = y, scale = scale, d = d, wall = true };
        }

        static readonly Item Pic = Item.W("#pic", 0.62f, 0.48f, 1.62f), PicL = Item.W("#picL", 1.0f, 0.76f, 1.65f), Clock = Item.W("clock", 0.35f, 0.35f, 2.05f),
            Plant = Item.F("plant1", 0.75f, 0.7f, 1.0f), Chair = Item.F("woodchair", 0.5f, 0.55f, 1f), Trash = Item.F("trashcan", 0.5f, 0.5f, 0.7f, 0.8f), Exting = Item.W("extinguisher", 0.35f, 0.7f, 1.05f, 0.85f, 0.32f),
            Broom = Item.F("broom", 0.5f, 0.2f, 1.45f), Box = Item.F("box", 0.6f, 0.5f, 0.5f);

        static readonly Dictionary<Kind, Item[]> Sets = new Dictionary<Kind, Item[]>
        {
            [Kind.House] = new[] { Pic, Item.F("#side", 0.6f, 0.5f, 0.95f), Pic, Plant, Item.W("mirror", 0.5f, 0.75f, 1.6f), Item.F("grandclock", 0.7f, 0.45f, 2.2f), Item.W("wallphone", 0.36f, 0.5f, 1.5f, 1f, 0.2f), PicL,
                Item.F("greenchair", 0.75f, 0.75f, 1.1f), Item.F("hutch", 1.75f, 0.6f, 2.1f, 0.85f), Pic, Item.F("sideboard", 1.8f, 0.45f, 0.9f, 0.72f), Item.F("boots", 0.35f, 0.32f, 0.4f), Item.F("woodshelf", 0.55f, 0.4f, 1.2f), Clock, Broom, Item.F("suitcase", 0.72f, 0.3f, 0.6f) },
            [Kind.Diner] = new[] { PicL, Clock, Plant, Pic, Exting, PicL, Trash, Pic, Item.F("stoolmetal", 0.4f, 0.4f, 0.9f), Item.F("wetfloor", 0.4f, 0.4f, 0.65f), Item.F("pcrate2", 0.55f, 0.45f, 0.3f), Plant },
            [Kind.Bar] = new[] { Item.W("dartboard", 0.7f, 0.7f, 1.75f, 1.15f), PicL, Item.W("#neon", 1.1f, 0.6f, 1.95f), Pic, Item.F("winebarrel", 0.8f, 0.8f, 0.9f), Exting, PicL, Item.W("#neon", 1.1f, 0.6f, 1.95f), Item.F("pcrate2", 0.55f, 0.45f, 0.6f), Trash, Item.F("boombox", 0.75f, 0.25f, 0.5f), Plant },
            [Kind.Store] = new[] { Item.F("#produce", 1.3f, 0.65f, 1.0f), Clock, Item.F("winebarrel", 0.8f, 0.8f, 0.9f), Exting, Item.F("display", 1.15f, 0.45f, 1.6f, 1f, 90f), Pic, Item.F("compost", 0.75f, 0.45f, 0.75f), Broom, Item.F("#produce", 1.3f, 0.65f, 1.0f), Trash, Plant, Item.F("spade", 0.25f, 0.15f, 1.15f), Item.F("display", 1.15f, 0.45f, 1.6f, 1f, 90f) },
            [Kind.Office] = new[] { Plant, Pic, Exting, Trash, PicL, Item.F("sideboard", 1.8f, 0.45f, 0.9f, 0.72f), Pic, Plant, Clock, Item.F("greenchair", 0.75f, 0.75f, 1.1f) },
            [Kind.Motel] = new[] { Pic, Item.F("suitcase", 0.72f, 0.3f, 0.6f), Pic, Item.W("mirror", 0.5f, 0.75f, 1.6f), Item.F("nightstand2", 0.52f, 0.5f, 0.65f), Item.F("greenchair", 0.75f, 0.75f, 1.1f) },
            [Kind.Garage] = new[] { Item.F("toolchest", 0.75f, 0.55f, 1.1f), Exting, Item.F("toolcart", 0.8f, 0.55f, 1f), Item.F("#bench", 1.7f, 0.65f, 1.35f), Item.W("hose", 0.55f, 0.6f, 1.3f, 1f, 0.3f), Item.F("#tyres", 0.8f, 0.8f, 0.9f), Item.F("propane", 0.45f, 0.45f, 0.7f), Broom, Item.F("jerrycan", 0.4f, 0.25f, 0.5f), Clock, Item.F("generator", 0.7f, 0.55f, 0.6f), Item.F("oiltin", 0.25f, 0.2f, 0.4f), Item.F("handtruck", 0.6f, 0.4f, 1.3f), Box, Item.F("cement", 0.5f, 0.72f, 0.3f), Item.F("ladder", 0.6f, 0.4f, 1.6f), Trash },
            [Kind.Barn] = new[] { Item.F("spade", 0.25f, 0.15f, 1.15f), Item.F("bucket", 0.4f, 0.4f, 0.45f), Item.F("compost", 0.75f, 0.45f, 0.75f), Broom, Item.F("ladder", 0.6f, 0.4f, 1.6f), Item.F("basket", 0.5f, 0.5f, 0.4f), Item.F("barrel", 0.65f, 0.65f, 0.95f), Item.F("wateringcan", 0.4f, 0.35f, 0.4f), Item.F("crate2", 0.7f, 0.6f, 0.6f), Item.F("boots", 0.35f, 0.32f, 0.4f), Item.W("lantern", 0.3f, 0.35f, 1.8f, 1f, 0.25f), Item.F("axe", 0.3f, 0.2f, 0.8f) },
            [Kind.Church] = new[] { Plant, Pic, Plant, Pic, Item.F("sidetable", 0.6f, 0.5f, 0.6f), Pic, Plant },
            [Kind.Cabin] = new[] { Item.F("barrelstove", 0.65f, 0.65f, 0.9f), Item.F("boots", 0.35f, 0.32f, 0.4f), Pic, Item.F("axe", 0.3f, 0.2f, 0.8f), Item.W("lantern", 0.3f, 0.35f, 1.7f, 1f, 0.25f), Item.F("bucket", 0.4f, 0.4f, 0.45f), Item.F("stool", 0.45f, 0.45f, 0.5f), Item.F("basket", 0.5f, 0.5f, 0.4f), Broom, Pic },
            [Kind.Empty] = new[] { Box, Item.F("trashbag", 0.6f, 0.55f, 0.6f), Item.F("barrel3", 0.65f, 0.65f, 0.95f), Box, Item.F("suitcase", 0.72f, 0.3f, 0.6f), Item.F("trashbag", 0.6f, 0.55f, 0.6f), Item.F("crate", 0.7f, 0.6f, 0.6f), Pic },
        };

        static Kind KindOf(BuildingSpec s)
        {
            string n = s.name ?? "";
            bool Is(params string[] a) { foreach (var x in a) if (n.IndexOf(x, System.StringComparison.OrdinalIgnoreCase) >= 0) return true; return false; }
            if (Is("banheiros", "Guarita", "Cinema")) return Kind.None;
            if (Is("Quartos")) return Kind.Motel;
            if (Is("Bar Cervo", "Copper Kettle")) return Kind.Bar;
            if (Is("Lanchonete")) return Kind.Diner;
            if (Is("Delegacia", "Escrit", "Fórum", "Recep", "Agro") && !Is("Armaz")) return Kind.Office;
            if (Is("Mercearia", "Mercado", "Mercadinho", "Loja", "Posto", "Farmácia", "Ferragens Tan", "Lavanderia")) return Kind.Store;
            if (Is("Capela", "Igreja")) return Kind.Church;
            if (Is("Oficina", "Borracharia", "Garagem", "Armaz", "Depósito", "Galpão")) return Kind.Garage;
            if (s.Abandoned || Is("Ferragens", "Venda", "Hollow", "Serraria", "Abandon")) return Kind.Empty;
            if (s.style == BuildingStyle.Barn) return Kind.Barn;
            if (s.style == BuildingStyle.Rustic) return Kind.Cabin;
            if (s.style == BuildingStyle.Industrial) return Kind.Garage;
            return Kind.House;
        }

        static int placed;
        static readonly Collider[] buf = new Collider[48];

        public static void Run(Transform world)
        {
            placed = 0;
            Physics.SyncTransforms();
            foreach (var b in BuildingBuilder.Built)
            {
                try { Dress(b.Key, b.Value); }
                catch (System.Exception e) { Debug.LogWarning("[Interiores] " + b.Key.name + ": " + e.Message); }
            }
            InteriorCuller.Build(world);
            Debug.Log("[Interiores] " + placed + " objetos em " + BuildingBuilder.Built.Count + " construções");
        }

        static bool Free(Transform root, Vector3 c, Vector3 half, Quaternion q)
        {
            int n = Physics.OverlapBoxNonAlloc(root.TransformPoint(c), half, buf, root.rotation * q, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (buf[i] is TerrainCollider || buf[i] is WheelCollider) continue;
                if (buf[i].isTrigger && buf[i].bounds.size.sqrMagnitude > 60f) continue;   // zone triggers (indoor areas, story volumes)
                return false;
            }
            return true;
        }

        static void Dress(BuildingSpec s, Kit src)
        {
            var kind = KindOf(s);
            if (kind == Kind.None || src.root == null) return;
            var rng = new Rng(s.Seed * 17 + 3);
            var k = new Kit("Decor", src.root, src.root.position, src.root.eulerAngles.y);
            var set = Sets[kind];
            float area = s.w * s.d;
            int want = kind == Kind.Church ? 6 : kind == Kind.Empty ? 5 : Mathf.Clamp(Mathf.RoundToInt(area / 5.5f), 6, 30);
            int start = rng.Range(0, 3), made = 0;
            for (int i = 0; i < set.Length * 3 && made < want; i++)
                if (TryItem(k, s, set[(i + start) % set.Length], rng, kind)) { made++; Physics.SyncTransforms(); }
            if (kind != Kind.Empty && kind != Kind.Barn) DressTops(k, s, src, rng, kind);
            k.Finish(false);
            Physics.SyncTransforms();
            made += Islands(s, src, rng, kind);
            placed += made;
        }

        /// <summary>
        /// Furniture in the middle of big rooms (a sitting group on its rug, more bar tables, shop gondolas): only where there is
        /// free floor with a walkable strip all around, clear of the doors. Built before the navigation mesh, so people walk round it.
        /// </summary>
        static int Islands(BuildingSpec s, Kit src, Rng rng, Kind kind)
        {
            Vector2 size; int max;
            switch (kind)
            {
                case Kind.House: size = new Vector2(2.7f, 2f); max = 2; break;
                case Kind.Office: size = new Vector2(2.7f, 2f); max = 2; break;
                case Kind.Bar: case Kind.Diner: size = new Vector2(1.1f, 2.4f); max = 5; break;
                case Kind.Store: size = new Vector2(2.4f, 0.8f); max = 3; break;
                case Kind.Motel: size = new Vector2(0.9f, 0.9f); max = 4; break;
                case Kind.Garage: size = new Vector2(1.4f, 1.2f); max = 2; break;
                default: return 0;
            }
            int made = 0;
            for (int t = 0; t < 90 && made < max; t++)
            {
                float rot = kind == Kind.Store || kind == Kind.Bar || kind == Kind.Diner || kind == Kind.Motel ? 0f : rng.Range(0, 4) * 90f;
                bool turn = Mathf.Abs(Mathf.Sin(rot * Mathf.Deg2Rad)) > 0.5f; float hx = (turn ? size.y : size.x) * 0.5f, hz = (turn ? size.x : size.y) * 0.5f, m = kind == Kind.Motel ? 0.55f : 0.95f;
                float lx = s.w * 0.5f - hx - m - 0.15f, lz = s.d * 0.5f - hz - m - 0.15f; if (lx <= 0f || lz <= 0f) return made;
                Vector3 c = new Vector3(rng.Range(-lx, lx), 0f, rng.Range(-lz, lz));
                bool door = false;
                void Doors(List<Opening> ops, Vector3 along, Vector3 wall) { foreach (var o in ops) if ((o.door || o.bottom < 0.05f) && Vector3.Distance(along * o.center + wall, c) < Mathf.Max(hx, hz) + 1.5f) door = true; }
                Doors(s.front, Vector3.right, Vector3.back * s.d * 0.5f); Doors(s.back, Vector3.left, Vector3.forward * s.d * 0.5f); Doors(s.left, Vector3.back, Vector3.left * s.w * 0.5f); Doors(s.right, Vector3.forward, Vector3.right * s.w * 0.5f);
                if (door || !Free(src.root, c + Vector3.up * 0.95f, new Vector3(hx + m, 0.8f, hz + m), Quaternion.identity)) continue;
                var k = new Kit("Ilha", src.root, src.root.TransformPoint(c), src.root.eulerAngles.y + rot);
                Island(k, kind, rng, s);
                if (kind == Kind.Bar || kind == Kind.Diner) DressTops(k, s, k, rng, kind);
                k.Finish(false);
                IslandGuard.Attach(k.root.gameObject, new Vector3(size.x * 0.5f, 0.7f, size.y * 0.5f));
                Physics.SyncTransforms(); made++;
            }
            return made;
        }

        static void Island(Kit k, Kind kind, Rng rng, BuildingSpec s)
        {
            switch (kind)
            {
                case Kind.House: case Kind.Office:
                {
                    Props.Rug(k, Vector3.zero, 0f, new Vector2(2.7f, 1.9f), rng.Chance(0.5f) ? WM.FabricRed : WM.Fabric);
                    string seat = kind == Kind.Office && PH.Has("armchairmod") ? "armchairmod" : "greenchair";
                    PH.Spawn(seat, k.root, new Vector3(-0.92f, 0.01f, rng.Range(-0.1f, 0.1f)), 90f + rng.Range(-12f, 12f), 1f, null, true);
                    PH.Spawn(seat, k.root, new Vector3(0.92f, 0.01f, rng.Range(-0.1f, 0.1f)), 270f + rng.Range(-12f, 12f), 1f, null, true);
                    if (PH.Has("sidetable"))
                    {
                        PH.Spawn("sidetable", k.root, new Vector3(0f, 0.01f, 0.15f), 0f, 1f, null, true);
                        if (rng.Chance(0.5f)) PH.Spawn("vase", k.root, new Vector3(0f, 0.56f, 0.15f), 0f, 0.8f, null, false); else PH.Spawn("plant2", k.root, new Vector3(0f, 0.56f, 0.15f), 0f, 1.1f, null, false);
                    }
                    return;
                }
                case Kind.Bar: case Kind.Diner:
                    Props.Table(k, Vector3.zero, 0f, 1f, 1f); Props.Chair(k, new Vector3(0f, 0f, -0.82f), 180f + rng.Range(-14f, 14f)); Props.Chair(k, new Vector3(0f, 0f, 0.82f), rng.Range(-14f, 14f)); return;
                case Kind.Store: Props.Shelf(k, Vector3.zero, 0f, false, 2.4f, rng.Range(60, 90)); return;
                case Kind.Motel:
                    Props.Rug(k, Vector3.zero, 0f, new Vector2(1.3f, 0.9f), rng.Chance(0.5f) ? WM.FabricRed : WM.Fabric); PH.Spawn("greenchair", k.root, new Vector3(0f, 0.01f, 0f), rng.Range(150f, 210f), 1f, null, true); return;
                case Kind.Garage:
                    if (rng.Chance(0.5f) && PH.Has("toolcart")) PH.Spawn("toolcart", k.root, Vector3.zero, rng.Range(-20f, 20f), 1f, null, true); else Props.Crate(k, Vector3.zero, rng.Range(-15f, 15f), 0.8f); return;
            }
        }

        static bool TryItem(Kit k, BuildingSpec s, Item it, Rng rng, Kind kind)
        {
            if (it.n[0] != '#' && !PH.Has(it.n)) return false;
            if (it.wall && it.y + it.h * 0.5f > s.h - 0.15f) return false;
            for (int t = 0; t < 14; t++)
            {
                int side = rng.Range(0, 4);
                float len = side < 2 ? s.w : s.d, half = side < 2 ? s.d * 0.5f : s.w * 0.5f, lim = len * 0.5f - BuildingBuilder.T * 0.5f - it.w * 0.5f - 0.08f;
                if (lim <= 0f) continue;
                float at = rng.Range(-lim, lim);
                var ops = side == 0 ? s.front : side == 1 ? s.back : side == 2 ? s.left : s.right;
                bool hit = false;
                foreach (var o in ops)
                {
                    float gap = Mathf.Abs(o.center - at) - o.width * 0.5f - it.w * 0.5f;
                    float lo = it.wall ? it.y - it.h * 0.5f : 0f, hi = it.wall ? it.y + it.h * 0.5f : it.h;
                    if (o.door || o.bottom < 0.05f) { if (gap < (it.wall ? 0.2f : 0.45f)) { hit = true; break; } }
                    else if (gap < 0.22f && hi > o.bottom - 0.12f && lo < o.top + 0.15f) { hit = true; break; }
                }
                if (hit) continue;
                // wall frame: along, inward
                Vector3 along = side == 0 ? Vector3.right : side == 1 ? Vector3.left : side == 2 ? Vector3.back : Vector3.forward;
                Vector3 outward = side == 0 ? Vector3.back : side == 1 ? Vector3.forward : side == 2 ? Vector3.left : Vector3.right;
                float face = half - BuildingBuilder.T * 0.5f;
                var q = Quaternion.LookRotation(-outward);     // +Z into the room: the way the real models face
                Vector3 c = along * at + outward * (face - it.d * 0.5f - (it.wall ? 0.02f : 0.05f));
                float cy = it.wall ? it.y : it.h * 0.5f + 0.06f;
                if (!Free(k.root, c + Vector3.up * cy, new Vector3(it.w * 0.5f, it.wall ? it.h * 0.5f : it.h * 0.5f - 0.03f, it.d * 0.5f), q)) continue;
                // floor items keep a walkable strip in front of them
                if (!it.wall && it.d > 0.3f && !Free(k.root, c - outward * (it.d * 0.5f + 0.35f) + Vector3.up * 0.9f, new Vector3(it.w * 0.3f, 0.6f, 0.3f), q)) continue;
                Place(k, s, it, along * at + outward * (face - 0.004f), c, q, rng, kind);
                return true;
            }
            return false;
        }

        static void Place(Kit k, BuildingSpec s, Item it, Vector3 wall, Vector3 c, Quaternion q, Rng rng, Kind kind)
        {
            float yaw = q.eulerAngles.y;
            switch (it.n)
            {
                case "#pic": Props.FramedPicture(k, wall + Vector3.up * it.y + q * new Vector3(0, 0, 0.012f), yaw + 180f, 1f, rng.Range(0, 8)); return;
                case "#picL": Props.FramedPicture(k, wall + Vector3.up * it.y + q * new Vector3(0, 0, 0.014f), yaw + 180f, 1.6f, rng.Range(0, 8)); return;
                case "#neon":
                {
                    // beer sign: tube oval and letters on a dark board
                    var m = rng.Chance(0.5f) ? WM.NeonRed : WM.Neon; Vector3 o = wall + Vector3.up * it.y + q * new Vector3(0, 0, 0.05f);
                    k.mb.Box(WM.Black, wall + Vector3.up * it.y + q * new Vector3(0, 0, 0.02f), new Vector3(1.05f, 0.56f, 0.03f), q);
                    const int n = 22;
                    for (int i = 0; i < n; i++)
                    {
                        float a = i * Mathf.PI * 2f / n, b = (i + 1) * Mathf.PI * 2f / n;
                        Vector3 p0 = o + q * new Vector3(Mathf.Cos(a) * 0.47f, Mathf.Sin(a) * 0.23f, 0), p1 = o + q * new Vector3(Mathf.Cos(b) * 0.47f, Mathf.Sin(b) * 0.23f, 0);
                        k.mb.Box(m, (p0 + p1) * 0.5f, new Vector3(0.016f, 0.016f, Vector3.Distance(p0, p1) + 0.008f), Quaternion.LookRotation(p1 - p0, q * Vector3.forward));
                    }
                    var t = Props.SignText(k.root, k.World(o), k.root.rotation * q * Quaternion.Euler(0, 180f, 0), rng.Pick(new[] { "HARLAN\nLAGER", "CERVEJA\nGELADA", "RIO ASH\nPILSEN" }), 0.96f, 0.5f, 17, m == WM.Neon ? new Color(1f, 0.6f, 0.3f) : new Color(1f, 0.3f, 0.3f), null, true);
                    return;
                }
                case "#side":
                {
                    PH.Spawn(PH.Has("sidetable") ? "sidetable" : "nightstand", k.root, c, yaw, 1f);
                    int v = rng.Range(0, 3);
                    if (v == 0) Props.TableLamp(k, c + Vector3.up * 0.55f, s.lights);
                    else if (v == 1) { PH.Spawn("vase", k.root, c + Vector3.up * 0.55f, 0f, 0.8f, null, false); PH.Spawn("photo", k.root, c + new Vector3(0.14f, 0.55f, 0.02f), yaw - 90f, 0.8f, null, false); }
                    else { PH.Spawn("plant2", k.root, c + Vector3.up * 0.55f, 0f, 1.1f, null, false); PH.Spawn("radio", k.root, c + q * new Vector3(0.12f, 0.55f, 0f), yaw, 0.6f, null, false); }
                    return;
                }
                case "#produce":
                {
                    // slanted produce stand: crates of fruit over a plank frame
                    k.surface = Surface.Wood;
                    k.Box(WM.Plank, c + Vector3.up * 0.3f, new Vector3(1.25f, 0.6f, 0.55f), true, yaw);
                    for (int i = 0; i < 2; i++)
                    {
                        Vector3 b = c + q * new Vector3((i - 0.5f) * 0.6f, 0.62f, 0f);
                        PH.Spawn("pcrate" + (i + 1), k.root, b, yaw + 90f * (1 - i), i == 0 ? 1.15f : 1f, null, false);
                        for (int f = 0; f < 9; f++)
                        {
                            Vector3 fp = b + q * new Vector3((f % 3 - 1) * 0.11f + rng.Range(-0.01f, 0.01f), 0.14f + (f % 2) * 0.02f, (f / 3 - 1) * 0.1f);
                            if (i == 0) { if (f % 2 == 0) PH.Spawn("bananas", k.root, fp, rng.Range(0f, 360f), 1f, null, false); }
                            else PH.Spawn("apple", k.root, fp, rng.Range(0f, 360f), 1f, null, false);
                        }
                    }
                    return;
                }
                case "#bench":
                {
                    Props.Counter(k, c, yaw + 180f, 1.6f, WM.Plank, WM.Metal);
                    PH.Spawn("vice", k.root, c + q * new Vector3(-0.55f, 1.06f, 0.12f), yaw, 1f, null, false);
                    PH.Spawn("drillpress", k.root, c + q * new Vector3(0.5f, 1.06f, -0.05f), yaw, 1f, null, false);
                    PH.Spawn("toolbox", k.root, c + q * new Vector3(0f, 1.06f, 0.05f), yaw + 10f, 1f, null, false);
                    return;
                }
                case "#tyres":
                    for (int i = 0; i < 4; i++) k.mb.Cylinder(WM.Tire, c + new Vector3(rng.Range(-0.03f, 0.03f), i * 0.22f, rng.Range(-0.03f, 0.03f)), 0.2f, 0.35f, 0.35f, 18, true);
                    k.Collider(c + Vector3.up * 0.44f, new Vector3(0.66f, 0.88f, 0.66f), Quaternion.identity);
                    return;
            }
            if (it.wall)
            {
                float hgt = PH.PartBounds(it.n).size.y * it.scale, dep = PH.PartBounds(it.n).size.z * it.scale;
                PH.Spawn(it.n, k.root, wall + Vector3.up * (it.y - hgt * 0.5f) + q * new Vector3(0, 0, dep * 0.5f + 0.004f), yaw, it.scale, null, false);
                return;
            }
            string part = it.n == "compost" ? "c" : it.n == "shrub3" ? "a" : null;
            PH.Spawn(it.n, k.root, c, yaw + it.yaw + (it.n == "box" || it.n == "trashbag" || it.n == "bucket" || it.n == "barrel" ? rng.Range(-25f, 25f) : 0f), it.scale, part, true);
            switch (it.n)
            {
                case "display":   // stock on the open shelves (4 rows, 3 bays)
                    for (int r = 0; r < 3; r++) for (int b = 0; b < 3; b++)
                    {
                        Vector3 sp = c + q * new Vector3((b - 1) * 0.35f, 0.42f + r * 0.39f, 0f);
                        string g = rng.Pick(new[] { "longlife", "longlife", "foodcan", "cleaner1", "jug", "oiltin", "cleaner2", "cleaner3" });
                        int cnt = g == "jug" || g == "oiltin" ? 1 : 2; string pt = g == "longlife" || g == "foodcan" ? PH.PartName(g, rng.Range(0, 3)) : null;
                        for (int i = 0; i < cnt; i++) PH.Spawn(g, k.root, sp + q * new Vector3((i - (cnt - 1) * 0.5f) * 0.13f, 0f, 0.02f), yaw + rng.Range(-20f, 20f), g == "foodcan" ? 1.6f : 0.95f, pt, false);
                    }
                    break;
                case "sideboard":
                    if (kind != Kind.House) { PH.Spawn("plant2", k.root, c + q * new Vector3(0.5f, 0.49f, 0f), yaw, 1f, null, false); break; }
                    PH.Spawn(s.Seed % 2 == 0 ? "tv2" : "boombox", k.root, c + q * new Vector3(0f, 0.49f, 0f), yaw, 1f, null, false);
                    PH.Spawn("mantelclock", k.root, c + q * new Vector3(0.6f, 0.49f, 0f), yaw, 1f, null, false); PH.Spawn("vase", k.root, c + q * new Vector3(-0.62f, 0.49f, 0f), yaw, 0.7f, null, false);
                    break;
                case "nightstand2": Props.TableLamp(k, c + Vector3.up * 0.62f, s.lights); break;
                case "woodshelf": PH.Spawn("books", k.root, c + q * new Vector3(0f, 0.48f, 0.02f), yaw, 0.62f, null, false); PH.Spawn("jug", k.root, c + q * new Vector3(0.05f, 0.76f, 0.02f), yaw + 20f, 0.8f, null, false); break;
                case "pcrate2": PH.Spawn("pcrate2", k.root, c + Vector3.up * 0.25f, yaw + 4f, 1f, null, false); break;
            }
        }

        /// <summary>Lays the table: small things near the edges of free tables and at the ends of counters.</summary>
        static void DressTops(Kit k, BuildingSpec s, Kit src, Rng rng, Kind kind)
        {
            var used = new List<Vector3>();
            foreach (Transform t in src.root) if (t.name.StartsWith("PH_")) used.Add(t.localPosition);
            foreach (var top in Props.Tops)
            {
                if (top.kit != src) continue;
                var q = Quaternion.Euler(0, top.rot, 0);
                bool Clear(Vector3 lp, float r)
                {
                    foreach (var u in used) if (Mathf.Abs(u.y - lp.y) < 0.3f && new Vector2(u.x - lp.x, u.z - lp.z).sqrMagnitude < r * r) return false;
                    return Free(src.root, lp + Vector3.up * 0.12f, new Vector3(r * 0.6f, 0.08f, r * 0.6f), q);
                }
                void Put(string n, float x, float z, float r, float yaw = 0f, float sc = 1f, string part = null)
                {
                    Vector3 lp = top.p + q * new Vector3(x, 0f, z); lp.y = top.y;
                    if (!PH.Has(n) || !Clear(lp, r)) return;
                    PH.Spawn(n, k.root, lp, top.rot + yaw, sc, part, false);
                    used.Add(lp); placed++;
                }
                float ex = top.w * 0.5f, ez = top.d * 0.5f;
                if (top.counter)
                {
                    if (kind == Kind.House) { Put("cuttingboard", -ex + 0.32f, 0.02f, 0.2f, 90f); Put("kettle", ex - 0.24f, 0.05f, 0.18f, rng.Range(0f, 360f)); continue; }
                    if (kind == Kind.Store) { Put("longlife", -ex + 0.18f, 0.12f, 0.12f, 10f, 1f, "a"); Put("longlife", -ex + 0.34f, 0.12f, 0.1f, 0f, 1f, "c"); Put("jug", ex - 0.22f, 0.08f, 0.16f, 30f); Put("wine", -ex + 0.5f, 0.12f, 0.1f, 0f, 1f, PH.PartName("wine", 1)); continue; }
                    if (kind == Kind.Diner || kind == Kind.Bar)
                    {
                        for (float x = -ex + 0.5f; x < ex - 0.4f; x += rng.Range(1f, 1.7f)) { Put("teapot", x, -0.12f, 0.12f, rng.Range(0f, 360f), 1f, "b"); if (rng.Chance(0.5f)) Put("teapot", x + 0.28f, -0.1f, 0.14f, 0f, 1.2f, "c"); }
                        Put("bowl", ex - 0.3f, 0.05f, 0.2f); Put("jug", -ex + 0.25f, 0.1f, 0.16f, 60f);
                    }
                    continue;
                }
                switch (kind)
                {
                    case Kind.House:
                        Put("teapot", -ex + 0.2f, -ez + 0.2f, 0.12f, rng.Range(0f, 360f), 1f, "b"); Put("teapot", ex - 0.2f, ez - 0.2f, 0.12f, rng.Range(0f, 360f), 1f, "b");
                        if (rng.Chance(0.6f)) { Put("bowl", -ex + 0.35f, ez - 0.2f, 0.18f); Put("apple", -ex + 0.35f, ez - 0.2f, 0f, 0f, 1f); }
                        else Put("vase", -ex + 0.35f, ez - 0.2f, 0.12f, 0f, 0.75f);
                        break;
                    case Kind.Diner:
                    case Kind.Bar:
                        Put("teapot", -ex + 0.28f, -ez + 0.2f, 0.12f, 0f, 1.25f, "c"); Put("teapot", ex - 0.28f, ez - 0.2f, 0.12f, 0f, 1.25f, "c");
                        Put("teapot", -ex + 0.5f, -ez + 0.18f, 0.08f, rng.Range(0f, 360f), 1f, "b");
                        k.detail.Cylinder(WM.CarRed, TopPoint(top, q, -0.06f, ez - 0.12f), 0.15f, 0.028f, 0.022f, 10, true); k.detail.Cylinder(WM.LineYellow, TopPoint(top, q, 0.02f, ez - 0.12f), 0.15f, 0.028f, 0.022f, 10, true);
                        k.detail.Box(WM.Chrome, TopPoint(top, q, 0.12f, ez - 0.12f) + Vector3.up * 0.05f, new Vector3(0.09f, 0.1f, 0.07f), q);
                        break;
                    case Kind.Cabin: Put("oillamp", ex - 0.2f, ez - 0.2f, 0.12f, 0f, 0.7f); Put("enamelpot", -ex + 0.25f, 0f, 0.18f); Put("wine", 0f, ez - 0.15f, 0.1f, 0f, 1f, PH.PartName("wine", 0)); break;
                    case Kind.Motel: Props.TableLamp(k, TopPoint(top, q, ex - 0.18f, 0f), s.lights); Put("teapot", -ex + 0.18f, 0f, 0.1f, 0f, 1f, "b"); break;
                    case Kind.Office: Put("plant2", ex - 0.18f, ez - 0.18f, 0.12f); break;
                }
            }
        }

        static Vector3 TopPoint(Props.Top t, Quaternion q, float x, float z) { var v = t.p + q * new Vector3(x, 0, z); v.y = t.y; return v; }
    }

    /// <summary>People, mission objects and finds always win over added furniture: a group that shares its place with one is put away.</summary>
    public class IslandGuard : MonoBehaviour
    {
        static readonly Collider[] hits = new Collider[24];
        Vector3 half; float next; int checks;

        public static void Attach(GameObject go, Vector3 half) { var g = go.AddComponent<IslandGuard>(); g.half = half; g.next = 1f + Mathf.Abs(go.transform.position.x % 1f); }

        void Update()
        {
            if (Time.time < next) return; next = Time.time + 1.2f;
            var p = PlayerController.I; if (p == null) return;
            if ((p.transform.position - transform.position).sqrMagnitude > 70f * 70f) { checks = 0; return; }
            if (checks > 8) return; checks++;      // people keep off it from then on: the navigation mesh goes round it
            int n = Physics.OverlapBoxNonAlloc(transform.position + Vector3.up * 0.75f, half, hits, transform.rotation, ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                var t = hits[i].transform; if (t.IsChildOf(transform) || t.IsChildOf(p.transform)) continue;
                if (t.GetComponentInParent<NpcCharacter>() == null && t.GetComponentInParent<Interactable>() == null) continue;
                Debug.Log("[Interiores] ilha recolhida em " + transform.position + " por " + hits[i].name); gameObject.SetActive(false); return;
            }
        }
    }

    /// <summary>Stops drawing what is inside a building when the camera is far from it (walls hide it anyway).</summary>
    public class InteriorCuller : MonoBehaviour
    {
        class Room { public Vector3 c; public float r; public Renderer[] rs; public bool on = true; }
        readonly List<Room> rooms = new List<Room>();
        int next;
        static readonly HashSet<Renderer> owned = new HashSet<Renderer>();
        public static bool Owns(Renderer r) => owned.Contains(r);

        public static void Build(Transform world)
        {
            owned.Clear();
            var go = new GameObject("InteriorCuller"); go.transform.SetParent(world, false);
            var ic = go.AddComponent<InteriorCuller>();
            foreach (var b in BuildingBuilder.Built)
            {
                var s = b.Key; var root = b.Value.root; if (root == null) continue;
                var list = new List<Renderer>();
                foreach (var r in root.GetComponentsInChildren<Renderer>(true))
                {
                    if (r.name.EndsWith("_sombra") || r.name.EndsWith("_mesh") && r.transform.parent == root || r.name.EndsWith("_detail") && r.transform.parent == root) continue;
                    if (r.GetComponentInParent<DoorInteractable>() != null || r is SkinnedMeshRenderer) continue;
                    var l = root.InverseTransformPoint(r.bounds.center);
                    if (Mathf.Abs(l.x) < s.w * 0.5f && Mathf.Abs(l.z) < s.d * 0.5f && l.y > -0.2f && l.y < s.h + 0.1f) list.Add(r);
                }
                foreach (var r in list) owned.Add(r);
                if (list.Count > 0) ic.rooms.Add(new Room { c = root.position + Vector3.up * 1.5f, r = Mathf.Max(s.w, s.d) * 0.6f, rs = list.ToArray() });
            }
        }

        void Update()
        {
            var cam = Camera.main; if (cam == null || rooms.Count == 0) return;
            Vector3 p = cam.transform.position;
            float far = GraphicsQuality.Level == GraphicsQuality.High ? 55f : GraphicsQuality.Level == GraphicsQuality.Performance ? 26f : 38f;
            for (int i = 0; i < 12; i++)
            {
                var rm = rooms[next]; next = (next + 1) % rooms.Count;
                bool on = (rm.c - p).sqrMagnitude < (far + rm.r) * (far + rm.r);
                if (on == rm.on) continue;
                rm.on = on;
                foreach (var r in rm.rs) if (r != null) r.forceRenderingOff = !on;
            }
        }
    }
}
