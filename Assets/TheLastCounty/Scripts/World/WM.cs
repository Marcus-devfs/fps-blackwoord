using UnityEngine;

namespace TheLastCounty
{
    /// <summary>World material library (all procedural).</summary>
    public static class WM
    {
        public static Material SidingWhite, SidingBlue, SidingYellow, SidingRed, SidingGrey, SidingGreen, BarnRed, Brick, Concrete, ConcreteDark, Asphalt,
            Shingles, ShinglesRed, MetalRoof, RustMetal, Floor, FloorDark, Plaster, PlasterGreen, Wallpaper, WallpaperRed, Trim, TrimDark, Door, Plank, Log,
            Stone, Metal, Chrome, Brass, Fabric, FabricRed, Leather, Mattress, Hay, Paper, Glass, LampOn, Neon, NeonRed, Tail, Headlight, LightBarRed, LightBarBlue,
            CarRed, CarBlue, CarWhite, CarPolice, Tire, Black, White, Bone, Blood, Ritual, Water, Sign, Ground, LineYellow, LineWhite, Rope, Fur, Book, BookRed, BookGreen,
            Porcelain, Fridge, Wood, WoodLight, Grass, Candle,
            Vinyl, VinylWarm, CeilingTile, PaintCream, PaintWhite, PaintBlue, Panel, Beige, Corkboard,
            // Etapa 2
            SidingCream, SidingSage, SidingSlate, BrickRed, BrickPainted, BoardWhite, Sidewalk, Curb, ShinglesBrown, ShinglesGreen, MetalRoofGreen, MetalRoofRed, TileWhite, TileCheck, TileBeige,
            FloorLight, FloorWorn, WallpaperGreen, RugRed, RugBlue, RugGreen, Pictures, Curtain, CurtainRed, CurtainBlue, DoorRed, DoorGreen, DoorBlue, DoorWhite, Gutter, WindowDark,
            AwningRed, AwningGreen, AwningBlue, Bark, Hedge, Mulch, WoodDark, LampShade;

        public static void Init()
        {
            Texture2D n;
            SidingWhite = Mats.Register("siding_white", Mats.Lit(Color.white, ProceduralTextures.Siding(new Color(0.82f, 0.8f, 0.74f), new Color(0.42f, 0.33f, 0.24f), 10, 0.25f, 1, out n), 0.33f, 0.12f, 0f, n));
            SidingBlue = Mats.Register("siding_blue", Mats.Lit(Color.white, ProceduralTextures.Siding(new Color(0.45f, 0.55f, 0.62f), new Color(0.42f, 0.33f, 0.24f), 10, 0.2f, 2, out n), 0.33f, 0.12f, 0f, n));
            SidingYellow = Mats.Register("siding_yellow", Mats.Lit(Color.white, ProceduralTextures.Siding(new Color(0.78f, 0.68f, 0.42f), new Color(0.42f, 0.33f, 0.24f), 10, 0.18f, 3, out n), 0.33f, 0.12f, 0f, n));
            SidingGrey = Mats.Register("siding_grey", Mats.Lit(Color.white, ProceduralTextures.Siding(new Color(0.52f, 0.5f, 0.47f), new Color(0.35f, 0.3f, 0.25f), 10, 0.45f, 4, out n), 0.33f, 0.1f, 0f, n));
            SidingGreen = Mats.Register("siding_green", Mats.Lit(Color.white, ProceduralTextures.Siding(new Color(0.36f, 0.45f, 0.36f), new Color(0.42f, 0.33f, 0.24f), 10, 0.2f, 5, out n), 0.33f, 0.12f, 0f, n));
            SidingRed = Mats.Register("siding_red", Mats.Lit(Color.white, ProceduralTextures.Siding(new Color(0.42f, 0.14f, 0.1f), new Color(0.3f, 0.22f, 0.15f), 10, 0.2f, 6, out n), 0.33f, 0.12f, 0f, n));
            BarnRed = Mats.Register("barn_red", Mats.Lit(Color.white, ProceduralTextures.Siding(new Color(0.5f, 0.12f, 0.08f), new Color(0.35f, 0.25f, 0.17f), 3, 0.35f, 7, out n), 0.25f, 0.1f, 0f, n));
            Brick = Mats.Register("brick", Mats.Lit(Color.white, ProceduralTextures.Brick(new Color(0.55f, 0.25f, 0.18f), new Color(0.65f, 0.62f, 0.56f), 8, out n), 0.45f, 0.15f, 0f, n));
            Concrete = Mats.Register("concrete", Mats.Lit(Color.white, ProceduralTextures.Concrete(new Color(0.62f, 0.6f, 0.56f), 9, out n), 0.25f, 0.15f, 0f, n));
            ConcreteDark = Mats.Register("concrete_dark", Mats.Lit(new Color(0.65f, 0.65f, 0.65f), ProceduralTextures.Concrete(new Color(0.5f, 0.48f, 0.45f), 10, out n), 0.25f, 0.2f, 0f, n));
            Asphalt = Mats.Register("asphalt", Mats.Lit(Color.white, ProceduralTextures.Asphalt(11, out n), 0.18f, 0.25f, 0f, n));
            Shingles = Mats.Register("shingles", Mats.Lit(Color.white, ProceduralTextures.Shingles(new Color(0.3f, 0.29f, 0.28f), 12, out n), 0.4f, 0.12f, 0f, n));
            ShinglesRed = Mats.Register("shingles_red", Mats.Lit(Color.white, ProceduralTextures.Shingles(new Color(0.4f, 0.2f, 0.16f), 13, out n), 0.4f, 0.12f, 0f, n));
            MetalRoof = Mats.Register("metal_roof", Mats.Lit(Color.white, ProceduralTextures.CorrugatedMetal(new Color(0.55f, 0.56f, 0.57f), 0.4f, 14, out n), 0.3f, 0.35f, 0.4f, n));
            RustMetal = Mats.Register("rust_metal", Mats.Lit(Color.white, ProceduralTextures.CorrugatedMetal(new Color(0.45f, 0.35f, 0.3f), 0.75f, 15, out n), 0.3f, 0.25f, 0.3f, n));
            Floor = Mats.Register("floor", Mats.Lit(Color.white, ProceduralTextures.FloorBoards(new Color(0.5f, 0.35f, 0.22f), 16, out n), 0.35f, 0.3f, 0f, n));
            FloorDark = Mats.Register("floor_dark", Mats.Lit(Color.white, ProceduralTextures.FloorBoards(new Color(0.32f, 0.22f, 0.15f), 17, out n), 0.35f, 0.25f, 0f, n));
            Plaster = Mats.Register("plaster", Mats.Lit(Color.white, ProceduralTextures.Plaster(new Color(0.78f, 0.74f, 0.66f), 18, out n), 0.4f, 0.08f, 0f, n));
            PlasterGreen = Mats.Register("plaster_green", Mats.Lit(Color.white, ProceduralTextures.Plaster(new Color(0.52f, 0.6f, 0.52f), 19, out n), 0.4f, 0.08f, 0f, n));
            Vinyl = Mats.Register("vinyl", Mats.Lit(Color.white, ProceduralTextures.VinylTiles(new Color(0.82f, 0.8f, 0.74f), new Color(0.62f, 0.6f, 0.55f), 41, out n), 0.42f, 0.45f, 0f, n));
            VinylWarm = Mats.Register("vinyl_warm", Mats.Lit(Color.white, ProceduralTextures.VinylTiles(new Color(0.85f, 0.8f, 0.68f), new Color(0.56f, 0.42f, 0.3f), 42, out n), 0.42f, 0.45f, 0f, n));
            CeilingTile = Mats.Register("ceiling_tile", Mats.Lit(Color.white, ProceduralTextures.CeilingTiles(43, out n), 0.42f, 0.05f, 0f, n));
            PaintCream = Mats.Register("paint_cream", Mats.Lit(Color.white, ProceduralTextures.Paint(new Color(0.88f, 0.83f, 0.72f), 44, out n), 0.5f, 0.12f, 0f, n));
            PaintWhite = Mats.Register("paint_white", Mats.Lit(Color.white, ProceduralTextures.Paint(new Color(0.9f, 0.89f, 0.85f), 45, out n), 0.5f, 0.12f, 0f, n));
            PaintBlue = Mats.Register("paint_blue", Mats.Lit(Color.white, ProceduralTextures.Paint(new Color(0.62f, 0.7f, 0.78f), 46, out n), 0.5f, 0.12f, 0f, n));
            Panel = Mats.Register("wood_panel", Mats.Lit(Color.white, ProceduralTextures.WoodPanel(new Color(0.55f, 0.38f, 0.24f), 47, out n), 0.35f, 0.3f, 0f, n));
            Beige = Mats.Register("beige_plastic", Mats.Lit(new Color(0.82f, 0.79f, 0.7f), null, 1f, 0.35f));
            Corkboard = Mats.Register("cork", Mats.Lit(Color.white, ProceduralTextures.Concrete(new Color(0.62f, 0.45f, 0.28f), 48, out n), 0.8f, 0.05f, 0f, n));
            Wallpaper = Mats.Register("wallpaper", Mats.Lit(Color.white, ProceduralTextures.Wallpaper(new Color(0.65f, 0.58f, 0.42f), new Color(0.5f, 0.4f, 0.3f), 20), 0.5f, 0.05f));
            WallpaperRed = Mats.Register("wallpaper_red", Mats.Lit(Color.white, ProceduralTextures.Wallpaper(new Color(0.45f, 0.15f, 0.12f), new Color(0.3f, 0.1f, 0.08f), 21), 0.5f, 0.05f));
            Wood = Mats.Register("wood", Mats.Lit(new Color(0.55f, 0.4f, 0.28f), ProceduralTextures.FloorBoards(new Color(0.5f, 0.36f, 0.24f), 22, out n), 0.5f, 0.3f, 0f, n));
            WoodLight = Mats.Register("wood_light", Mats.Lit(new Color(0.75f, 0.62f, 0.45f), ProceduralTextures.FloorBoards(new Color(0.65f, 0.52f, 0.36f), 23, out n), 0.5f, 0.3f, 0f, n));
            Trim = Mats.Register("trim", Mats.Lit(new Color(0.85f, 0.83f, 0.78f), ProceduralTextures.Plaster(new Color(0.9f, 0.88f, 0.84f), 24, out _), 1f, 0.25f));
            TrimDark = Mats.Register("trim_dark", Mats.Lit(new Color(0.22f, 0.17f, 0.13f), null, 1f, 0.25f));
            Door = Mats.Register("door", Mats.Lit(new Color(0.42f, 0.27f, 0.17f), ProceduralTextures.FloorBoards(new Color(0.42f, 0.27f, 0.17f), 25, out n), 0.6f, 0.3f, 0f, n));
            Plank = Mats.Register("plank", Mats.Lit(new Color(0.55f, 0.45f, 0.35f), ProceduralTextures.FloorBoards(new Color(0.5f, 0.42f, 0.32f), 26, out n), 0.6f, 0.1f, 0f, n));
            Log = Mats.Register("log", Mats.Lit(new Color(0.6f, 0.48f, 0.38f), ProceduralTextures.Bark(new Color(0.45f, 0.34f, 0.24f), 27, out n), 0.5f, 0.08f, 0f, n));
            Stone = Mats.Register("stone", Mats.Lit(Color.white, ProceduralTextures.Rock(new Color(0.55f, 0.53f, 0.5f), 28, out n), 0.5f, 0.15f, 0f, n));
            Metal = Mats.Register("metal", Mats.Lit(new Color(0.45f, 0.46f, 0.48f), ProceduralTextures.Concrete(new Color(0.6f, 0.6f, 0.62f), 29, out _), 1f, 0.45f, 0.6f));
            Chrome = Mats.Register("chrome", Mats.Lit(new Color(0.8f, 0.8f, 0.82f), null, 1f, 0.85f, 0.9f));
            Brass = Mats.Register("brass", Mats.Lit(new Color(0.75f, 0.58f, 0.28f), null, 1f, 0.7f, 0.85f));
            Fabric = Mats.Register("fabric", Mats.Lit(Color.white, ProceduralTextures.Fabric(new Color(0.35f, 0.32f, 0.28f), new Color(0.25f, 0.22f, 0.2f), 30), 2f, 0.05f));
            FabricRed = Mats.Register("fabric_red", Mats.Lit(Color.white, ProceduralTextures.Fabric(new Color(0.5f, 0.12f, 0.1f), new Color(0.2f, 0.08f, 0.06f), 31), 2f, 0.05f));
            Leather = Mats.Register("leather", Mats.Lit(new Color(0.3f, 0.17f, 0.1f), null, 1f, 0.45f));
            Mattress = Mats.Register("mattress", Mats.Lit(Color.white, ProceduralTextures.Fabric(new Color(0.75f, 0.72f, 0.62f), new Color(0.6f, 0.62f, 0.66f), 32), 2f, 0.05f));
            Hay = Mats.Register("hay", Mats.Lit(Color.white, ProceduralTextures.Hay(33), 0.8f, 0.05f));
            Paper = Mats.Register("paper", Mats.Lit(new Color(0.9f, 0.87f, 0.76f), null, 1f, 0.1f));
            Glass = Mats.Register("glass", Mats.Transparent(new Color(0.55f, 0.62f, 0.62f, 0.25f), 0.95f));
            LampOn = Mats.Register("lamp_on", Mats.Emissive(new Color(1f, 0.9f, 0.7f), new Color(4f, 3f, 1.8f)));
            Neon = Mats.Register("neon", Mats.Emissive(new Color(1f, 0.4f, 0.2f), new Color(6f, 1.8f, 0.6f)));
            NeonRed = Mats.Register("neon_red", Mats.Emissive(new Color(1f, 0.1f, 0.1f), new Color(5f, 0.3f, 0.3f)));
            Tail = Mats.Register("tail", Mats.Emissive(new Color(0.5f, 0.05f, 0.05f), new Color(0.6f, 0.02f, 0.02f)));
            Headlight = Mats.Register("headlight", Mats.Emissive(new Color(0.9f, 0.9f, 0.8f), new Color(0.3f, 0.3f, 0.25f)));
            LightBarRed = Mats.Register("lightbar_red", Mats.Emissive(new Color(1f, 0.1f, 0.1f), new Color(4f, 0.2f, 0.2f)));
            LightBarBlue = Mats.Register("lightbar_blue", Mats.Emissive(new Color(0.1f, 0.2f, 1f), new Color(0.2f, 0.5f, 5f)));
            CarRed = Mats.Register("car_red", Mats.Lit(new Color(0.42f, 0.08f, 0.06f), ProceduralTextures.Concrete(new Color(0.9f, 0.88f, 0.85f), 34, out _), 0.5f, 0.6f, 0.3f));
            CarBlue = Mats.Register("car_blue", Mats.Lit(new Color(0.15f, 0.22f, 0.32f), ProceduralTextures.Concrete(new Color(0.9f, 0.88f, 0.85f), 35, out _), 0.5f, 0.6f, 0.3f));
            CarWhite = Mats.Register("car_white", Mats.Lit(new Color(0.78f, 0.77f, 0.72f), ProceduralTextures.Concrete(new Color(0.9f, 0.88f, 0.85f), 36, out _), 0.5f, 0.55f, 0.2f));
            CarPolice = Mats.Register("car_police", Mats.Lit(new Color(0.08f, 0.08f, 0.09f), null, 1f, 0.6f, 0.3f));
            Tire = Mats.Register("tire", Mats.Lit(new Color(0.06f, 0.06f, 0.06f), null, 1f, 0.15f));
            Black = Mats.Register("black", Mats.Lit(new Color(0.04f, 0.04f, 0.04f), null, 1f, 0.3f));
            White = Mats.Register("white", Mats.Lit(new Color(0.85f, 0.85f, 0.82f), null, 1f, 0.3f));
            Porcelain = Mats.Register("porcelain", Mats.Lit(new Color(0.9f, 0.9f, 0.88f), null, 1f, 0.8f));
            Fridge = Mats.Register("fridge", Mats.Lit(new Color(0.75f, 0.78f, 0.72f), null, 1f, 0.55f, 0.1f));
            Bone = Mats.Register("bone", Mats.Lit(new Color(0.82f, 0.78f, 0.66f), null, 1f, 0.35f));
            Blood = Mats.Register("blood", Mats.Lit(new Color(0.25f, 0.01f, 0.01f), null, 1f, 0.75f));
            Ritual = Mats.Register("ritual", Mats.Emissive(new Color(0.3f, 0.05f, 0.02f), new Color(1.5f, 0.2f, 0.05f)));
            Water = Mats.Register("water", Mats.Transparent(new Color(0.04f, 0.1f, 0.12f, 0.92f), 0.62f));   // less mirror-like: at grazing angles a 0.97 surface turned white like ice
            Sign = Mats.Register("sign", Mats.Lit(new Color(0.85f, 0.82f, 0.72f), null, 1f, 0.2f));
            LineYellow = Mats.Register("line_yellow", Mats.Lit(new Color(0.75f, 0.6f, 0.15f), null, 1f, 0.25f));
            LineWhite = Mats.Register("line_white", Mats.Lit(new Color(0.75f, 0.75f, 0.72f), null, 1f, 0.25f));
            Rope = Mats.Register("rope", Mats.Lit(new Color(0.08f, 0.08f, 0.08f), null, 1f, 0.2f));
            Fur = Mats.Register("fur", Mats.Lit(new Color(0.35f, 0.26f, 0.18f), ProceduralTextures.Hay(37), 2f, 0.05f));
            Book = Mats.Register("book", Mats.Lit(new Color(0.25f, 0.18f, 0.12f), null, 1f, 0.2f));
            BookRed = Mats.Register("book_red", Mats.Lit(new Color(0.4f, 0.08f, 0.06f), null, 1f, 0.2f));
            BookGreen = Mats.Register("book_green", Mats.Lit(new Color(0.12f, 0.25f, 0.14f), null, 1f, 0.2f));
            Candle = Mats.Register("candle", Mats.Emissive(new Color(0.95f, 0.9f, 0.75f), new Color(0.6f, 0.45f, 0.2f)));
            Ground = Mats.Register("ground", Mats.Lit(Color.white, ProceduralTextures.TerrainDirt(38), 0.2f, 0.05f));
            Upgrade();
            BuildingBuilder.Glass = Glass;
        }

        static Color C(float r, float g, float b) => new Color(r, g, b);

        /// <summary>Real PBR texture set (Etapa 2). Every entry keeps its procedural predecessor when a texture is missing.</summary>
        static void Upgrade()
        {
            void P(ref Material slot, string name, string tex, Color tint, float tile, float smooth = 1f, float bump = 1f, Material fallback = null)
            {
                var m = Mats.Pbr(tex, tint, tile, smooth, bump);
                if (m != null) slot = Mats.Register(name, m);
                else if (slot == null) slot = fallback ?? Trim;
            }
            const float sd = 0.4167f;   // 16 boards of 15 cm per repeat
            P(ref SidingWhite, "siding_white", "siding", C(1f, 0.985f, 0.94f), sd);
            P(ref SidingBlue, "siding_blue", "siding", C(0.56f, 0.69f, 0.78f), sd);
            P(ref SidingYellow, "siding_yellow", "siding", C(0.97f, 0.85f, 0.56f), sd);
            P(ref SidingGrey, "siding_grey", "siding", C(0.66f, 0.65f, 0.62f), sd);
            P(ref SidingGreen, "siding_green", "siding", C(0.5f, 0.62f, 0.5f), sd);
            P(ref SidingRed, "siding_red", "siding", C(0.62f, 0.2f, 0.16f), sd);
            P(ref SidingCream, "siding_cream", "siding", C(0.98f, 0.92f, 0.78f), sd, 1f, 1f, SidingWhite);
            P(ref SidingSage, "siding_sage", "siding", C(0.7f, 0.76f, 0.64f), sd, 1f, 1f, SidingGreen);
            P(ref SidingSlate, "siding_slate", "siding", C(0.42f, 0.48f, 0.55f), sd, 1f, 1f, SidingBlue);
            P(ref BarnRed, "barn_red", "boards", C(0.62f, 0.17f, 0.12f), 0.42f, 0.7f, 1.4f);
            P(ref BoardWhite, "board_white", "boards", C(1f, 0.98f, 0.93f), 0.42f, 0.8f, 1.2f, SidingWhite);
            P(ref Brick, "brick", "brick_orange", C(1f, 0.9f, 0.86f), 0.5f, 0.8f, 1.1f);
            P(ref BrickRed, "brick_red", "brick", C(1f, 1f, 1f), 0.95f, 0.8f, 1.1f, Brick);
            P(ref BrickPainted, "brick_painted", "brick_painted", C(0.96f, 0.93f, 0.86f), 0.55f, 0.9f, 1.1f, Brick);
            P(ref Concrete, "concrete", "concrete", C(1f, 0.98f, 0.94f), 0.4f, 0.8f);
            P(ref ConcreteDark, "concrete_dark", "concrete_old", C(0.95f, 0.94f, 0.92f), 0.4f, 0.8f);
            P(ref Asphalt, "asphalt", "asphalt", C(1f, 1f, 1f), 0.22f, 0.7f);
            P(ref Sidewalk, "sidewalk", "sidewalk", C(0.68f, 0.665f, 0.64f), 0.45f, 0.7f, 1f, Concrete);
            P(ref Curb, "curb", "concrete", C(0.74f, 0.725f, 0.7f), 0.5f, 0.7f, 1f, Concrete);
            P(ref Shingles, "shingles", "shingles", C(0.62f, 0.61f, 0.6f), 0.5f);
            P(ref ShinglesRed, "shingles_red", "shingles", C(0.72f, 0.42f, 0.34f), 0.5f);
            P(ref ShinglesBrown, "shingles_brown", "shingles", C(0.7f, 0.56f, 0.45f), 0.5f, 1f, 1f, Shingles);
            P(ref ShinglesGreen, "shingles_green", "shingles", C(0.45f, 0.55f, 0.47f), 0.5f, 1f, 1f, Shingles);
            P(ref MetalRoof, "metal_roof", "metal_roof", C(0.95f, 0.97f, 1f), 0.6f, 0.85f);
            P(ref MetalRoofGreen, "metal_roof_green", "metal_roof", C(0.38f, 0.52f, 0.43f), 0.6f, 0.8f, 1f, MetalRoof);
            P(ref MetalRoofRed, "metal_roof_red", "metal_roof", C(0.6f, 0.26f, 0.2f), 0.6f, 0.8f, 1f, MetalRoof);
            P(ref RustMetal, "rust_metal", "metal_worn", C(1f, 0.86f, 0.76f), 0.6f, 0.8f);
            P(ref Floor, "floor", "floor", C(1f, 0.96f, 0.9f), 0.62f, 1f);
            P(ref FloorDark, "floor_dark", "floor_dark", C(1.9f, 1.72f, 1.5f), 0.55f, 1f);
            P(ref FloorLight, "floor_light", "floor_light", C(1f, 0.97f, 0.92f), 0.5f, 1f, 1f, Floor);
            P(ref FloorWorn, "floor_worn", "floor_worn", C(1f, 0.95f, 0.88f), 0.6f, 1f, 1f, Floor);
            P(ref Plaster, "plaster", "plaster", C(0.98f, 0.94f, 0.85f), 0.45f, 0.7f, 0.6f);
            P(ref PlasterGreen, "plaster_green", "plaster", C(0.7f, 0.8f, 0.7f), 0.45f, 0.7f, 0.6f);
            P(ref PaintCream, "paint_cream", "plaster", C(1f, 0.95f, 0.82f), 0.45f, 0.8f, 0.4f);
            P(ref PaintWhite, "paint_white", "plaster", C(1.05f, 1.04f, 1f), 0.45f, 0.8f, 0.4f);
            P(ref PaintBlue, "paint_blue", "plaster", C(0.74f, 0.85f, 0.95f), 0.45f, 0.8f, 0.4f);
            P(ref Wallpaper, "wallpaper", "wall_floral", C(1f, 0.98f, 0.93f), 1f, 0.7f);
            P(ref WallpaperRed, "wallpaper_red", "wall_red", C(1.08f, 1.12f, 1.1f), 1f, 0.7f);
            P(ref WallpaperGreen, "wallpaper_green", "wall_green", C(1f, 1f, 1f), 1f, 0.7f, 1f, Wallpaper);
            P(ref Vinyl, "vinyl", "tile_check", C(1.05f, 1.03f, 0.98f), 0.83f, 1f, 0.6f);
            P(ref VinylWarm, "vinyl_warm", "tile_beige", C(1.05f, 0.98f, 0.88f), 0.8f, 1f, 0.8f);
            P(ref TileWhite, "tile_white", "tile_white", C(1f, 1f, 0.98f), 0.8f, 1f, 1f, PaintWhite);
            P(ref TileCheck, "tile_check", "tile_check", C(1f, 1f, 1f), 0.83f, 1f, 1f, Vinyl);
            P(ref TileBeige, "tile_beige", "tile_beige", C(1f, 1f, 1f), 0.8f, 1f, 1f, VinylWarm);
            P(ref Wood, "wood", "wood_light", C(0.66f, 0.47f, 0.32f), 0.9f, 1f);
            P(ref WoodLight, "wood_light", "wood_light", C(1f, 0.88f, 0.7f), 0.9f, 1f);
            P(ref WoodDark, "wood_dark", "wood_dark", C(1f, 1f, 1f), 0.8f, 1f, 1f, Wood);
            P(ref Panel, "wood_panel", "floor", C(0.95f, 0.8f, 0.66f), 0.7f, 1f);
            P(ref Plank, "plank", "plank", C(1.1f, 1.04f, 0.96f), 0.62f, 0.8f, 1.2f);
            P(ref Log, "log", "bark", C(0.95f, 0.86f, 0.76f), 0.7f, 0.6f, 1.4f);
            P(ref Bark, "bark", "bark", C(1f, 0.95f, 0.88f), 0.5f, 0.6f, 1.4f, Log);
            P(ref Stone, "stone", "stone", C(0.92f, 0.94f, 0.96f), 0.5f, 0.8f, 1.3f);
            P(ref Leather, "leather", "leather", C(0.72f, 0.42f, 0.3f), 1.2f, 1f, 0.8f);
            P(ref Ground, "ground", "t_dirt", C(1f, 1f, 1f), 0.4f, 0.5f);
            P(ref Mulch, "mulch", "t_forest", C(0.72f, 0.56f, 0.44f), 0.9f, 0.5f, 1.4f, Ground);
            P(ref RugRed, "rug_red", "rug_red", Color.white, 1f, 0.3f, 1f, FabricRed);
            P(ref RugBlue, "rug_blue", "rug_blue", Color.white, 1f, 0.3f, 1f, Fabric);
            P(ref RugGreen, "rug_green", "rug_green", Color.white, 1f, 0.3f, 1f, Fabric);
            P(ref Pictures, "pictures", "pictures", Color.white, 1f, 1f, 1f, Paper);
            Material Flat(string name, Color c, float sm, float metal = 0f) => Mats.Register(name, Mats.Lit(c, null, 1f, sm, metal));
            LampShade = Mats.Register("lamp_shade", Mats.Emissive(C(0.95f, 0.86f, 0.68f), new Color(1.1f, 0.78f, 0.42f)));
            Hedge = Mats.Pbr("t_grass", C(0.5f, 0.62f, 0.42f), 1.2f, 0.3f, 1.6f) ?? Mats.Lit(C(0.12f, 0.2f, 0.08f), null, 1f, 0.05f);
            Curtain = Flat("curtain", C(0.88f, 0.85f, 0.77f), 0.05f); CurtainRed = Flat("curtain_red", C(0.52f, 0.2f, 0.17f), 0.05f); CurtainBlue = Flat("curtain_blue", C(0.36f, 0.46f, 0.56f), 0.05f);
            DoorRed = Flat("door_red", C(0.45f, 0.11f, 0.09f), 0.45f); DoorGreen = Flat("door_green", C(0.13f, 0.25f, 0.18f), 0.45f);
            DoorBlue = Flat("door_blue", C(0.16f, 0.26f, 0.38f), 0.45f); DoorWhite = Flat("door_white", C(0.86f, 0.85f, 0.81f), 0.4f);
            Gutter = Flat("gutter", C(0.8f, 0.8f, 0.77f), 0.5f, 0.1f); WindowDark = Flat("window_dark", C(0.05f, 0.06f, 0.07f), 0.92f);
            AwningRed = Mats.Register("awning_red", Mats.Lit(Color.white, Stripes(C(0.6f, 0.13f, 0.11f), C(0.92f, 0.89f, 0.8f)), 1.6f, 0.1f));
            AwningGreen = Mats.Register("awning_green", Mats.Lit(Color.white, Stripes(C(0.13f, 0.3f, 0.2f), C(0.92f, 0.89f, 0.8f)), 1.6f, 0.1f));
            AwningBlue = Mats.Register("awning_blue", Mats.Lit(Color.white, Stripes(C(0.16f, 0.26f, 0.42f), C(0.92f, 0.89f, 0.8f)), 1.6f, 0.1f));
            // painted trim: a whisper of the plaster relief instead of a flat plastic white
            P(ref Trim, "trim", "plaster", C(1.08f, 1.06f, 1.01f), 1.3f, 1f, 0.35f);
            Water = Mats.Register("water", Mats.WaterSurface(new Color(0.035f, 0.075f, 0.075f, 0.9f), 0.86f));
        }

        static Texture2D Stripes(Color a, Color b)
        {
            var t = new Texture2D(64, 4, TextureFormat.RGBA32, true) { name = "stripes", wrapMode = TextureWrapMode.Repeat, anisoLevel = 4 };
            var px = new Color[64 * 4];
            for (int i = 0; i < px.Length; i++) px[i] = (i % 64) < 32 ? a : b;
            t.SetPixels(px); t.Apply(true, false);
            return t;
        }
    }
}
