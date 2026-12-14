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
            Vinyl, VinylWarm, CeilingTile, PaintCream, PaintWhite, PaintBlue, Panel, Beige, Corkboard;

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
            BuildingBuilder.Glass = Glass;
        }
    }
}
