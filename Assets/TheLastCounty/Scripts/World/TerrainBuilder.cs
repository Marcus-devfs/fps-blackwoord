using System.Threading.Tasks;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Builds the Unity Terrain (heightmap + splat layers) from WorldMap.</summary>
    public static class TerrainBuilder
    {
        // 1800 x 1800 m since the Vale do Cedro: ~0.88 m per height sample and per splat texel (was 1.76 x 0.98 m)
        public const int Res = 2049;
        public const int AlphaRes = 2048;
        public static Terrain Terrain;
        public static float[,,] Alpha;   // [z, x, layer]
        public const int LGrass = 0, LDirt = 1, LForest = 2, LRock = 3;

        public static Terrain Build(Transform parent)
        {
            var td = new TerrainData();
            td.heightmapResolution = Res;
            td.size = new Vector3(WorldMap.SizeX, WorldMap.HeightScale, WorldMap.SizeZ);

            var clock = System.Diagnostics.Stopwatch.StartNew();
            var hm = new float[Res, Res];
            float stepX = WorldMap.SizeX / (Res - 1), stepZ = WorldMap.SizeZ / (Res - 1);
            Parallel.For(0, Res, zi =>
            {
                float z = WorldMap.MinZ + zi * stepZ;
                for (int xi = 0; xi < Res; xi++)
                {
                    float x = WorldMap.MinX + xi * stepX;
                    hm[zi, xi] = Mathf.Clamp01(WorldMap.Height(x, z) / WorldMap.HeightScale);
                }
            });
            td.SetHeights(0, 0, hm);
            long msHeights = clock.ElapsedMilliseconds;

            // ---- layers
            var layers = new TerrainLayer[4];
            layers[LGrass] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainGrass(11), tileSize = new Vector2(7, 7), smoothness = 0.05f };
            layers[LDirt] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainDirt(12), tileSize = new Vector2(5, 5), smoothness = 0.1f };
            layers[LForest] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainForest(13), tileSize = new Vector2(6, 6), smoothness = 0.05f };
            layers[LRock] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainRock(14), tileSize = new Vector2(12, 12), smoothness = 0.15f };
            // Etapa 2: photographed CC0 ground (base colour + normal + mask); the procedural paint stays as the fallback
            // (rock is only seen from afar, on the mountains: a wide tile, broken up below, keeps the pattern from showing)
            Real(layers[LGrass], "t_grass", 7.5f, 0.8f); Real(layers[LDirt], "t_dirt", 5.2f, 1f); Real(layers[LForest], "t_forest", 5.6f, 0.9f); Real(layers[LRock], "t_rock", 31f, 1.6f);
            td.terrainLayers = layers;
            td.alphamapResolution = AlphaRes;

            var alpha = new float[AlphaRes, AlphaRes, 4];
            float astepX = WorldMap.SizeX / AlphaRes, astepZ = WorldMap.SizeZ / AlphaRes;
            Parallel.For(0, AlphaRes, zi =>
            {
                float z = WorldMap.MinZ + (zi + 0.5f) * astepZ;
                for (int xi = 0; xi < AlphaRes; xi++)
                {
                    float x = WorldMap.MinX + (xi + 0.5f) * astepX;
                    ComputeSplat(x, z, out float g, out float d, out float f, out float r);
                    float sum = g + d + f + r;
                    if (sum < 0.0001f) { g = 1f; sum = 1f; }
                    alpha[zi, xi, LGrass] = g / sum;
                    alpha[zi, xi, LDirt] = d / sum;
                    alpha[zi, xi, LForest] = f / sum;
                    alpha[zi, xi, LRock] = r / sum;
                }
            });
            td.SetAlphamaps(0, 0, alpha);
            Alpha = alpha;
            Debug.Log("[Terrain] " + Res + "² alturas em " + msHeights + " ms, pintura " + AlphaRes + "² em " + (clock.ElapsedMilliseconds - msHeights) + " ms");

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(WorldMap.MinX, 0f, WorldMap.MinZ);
            var t = go.GetComponent<Terrain>();
            var mat = Mats.TerrainTemplate();
            if (mat != null)
            {
                if (layers[LGrass].normalMapTexture != null) { mat.EnableKeyword("_NORMALMAP"); mat.EnableKeyword("_MASKMAP"); }
                else { mat.DisableKeyword("_NORMALMAP"); mat.DisableKeyword("_MASKMAP"); }
                t.materialTemplate = mat;
            }
            t.drawInstanced = false;
            t.heightmapPixelError = GraphicsQuality.TerrainError;
            t.basemapDistance = 2000f;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            t.treeDistance = 0f;
            t.detailObjectDistance = 0f;
            Terrain = t;
            return t;
        }

        static void Real(TerrainLayer l, string key, float size, float bump)
        {
            var d = Mats.WorldTex(key, 'd'); var n = Mats.WorldTex(key, 'n'); var m = Mats.WorldTex(key, 'm');
            if (d == null || n == null || m == null) return;
            l.diffuseTexture = d; l.normalMapTexture = n; l.normalScale = bump; l.maskMapTexture = m;
            l.maskMapRemapMin = Vector4.zero; l.maskMapRemapMax = new Vector4(0f, 1f, 1f, 0.6f);
            l.tileSize = new Vector2(size, size);
        }

        static void ComputeSplat(float x, float z, out float grass, out float dirt, out float forest, out float rock)
        {
            float h = WorldMap.Height(x, z);
            float hx = WorldMap.Height(x + 2f, z), hz = WorldMap.Height(x, z + 2f);
            float slope = new Vector2(hx - h, hz - h).magnitude / 2f;
            var p = new Vector2(x, z);

            float n = Noise.Fbm(x * 0.05f, z * 0.05f, 3) * 0.5f + 0.5f;
            float n2 = Noise.Fbm(x * 0.2f + 9f, z * 0.2f, 2) * 0.5f + 0.5f;

            rock = Ext.SmoothStep01(0.45f, 0.8f, slope) + Ext.SmoothStep01(75f, 110f, h) * 0.7f;
            forest = WorldMap.ForestDensity(x, z) * (0.8f + n * 0.4f);
            dirt = 0f;
            for (int ri = 0; ri < WorldMap.Roads.Count; ri++)
            {
                var r = WorldMap.Roads[ri];
                if (!WorldMap.RoadBoundsOf(ri).Contains(p)) continue;   // every dirt/asphalt stain lies inside the box
                float d = WorldMap.DistanceToRoad(p, r, out _);
                float hw = r.width * 0.5f;
                if (!r.asphalt) dirt = Mathf.Max(dirt, 1f - Ext.SmoothStep01(hw - 0.3f, hw + 1.5f + n2 * 1.5f, d));
                else dirt = Mathf.Max(dirt, (1f - Ext.SmoothStep01(hw + 0.5f, hw + 3f + n2 * 2f, d)) * 0.8f);
            }
            // trampled yards
            float farm = 1f - Ext.SmoothStep01(25f, 55f, Vector2.Distance(p, WorldMap.Farm + new Vector2(10, 10)));
            dirt = Mathf.Max(dirt, farm * Ext.SmoothStep01(0.35f, 0.65f, n));
            float gas = 1f - Ext.SmoothStep01(30f, 48f, Vector2.Distance(p, WorldMap.GasStation));
            dirt = Mathf.Max(dirt, gas * 0.7f * n2);
            float cabin = 1f - Ext.SmoothStep01(8f, 20f, Vector2.Distance(p, WorldMap.Cabin));
            dirt = Mathf.Max(dirt, cabin * 0.8f);
            float clearing = 1f - Ext.SmoothStep01(4f, 14f, Vector2.Distance(p, WorldMap.ClearingCamp));
            dirt = Mathf.Max(dirt, clearing * 0.75f);
            // Ashford: gravel lots of the gas station, the industrial yards and the farms; muddy river banks
            if (x > 700f)
            {
                float ag = 1f - Ext.SmoothStep01(18f, 30f, Vector2.Distance(p, WorldMap.AshGas + new Vector2(10f, -2f)));
                dirt = Mathf.Max(dirt, ag * 0.85f);
                float ind = 1f - Ext.SmoothStep01(34f, 52f, Vector2.Distance(p, WorldMap.AshIndustrial + new Vector2(10f, -6f)));
                dirt = Mathf.Max(dirt, ind * (0.6f + 0.4f * n2));
                float hc = 1f - Ext.SmoothStep01(20f, 40f, Vector2.Distance(p, WorldMap.HollowCreek));
                dirt = Mathf.Max(dirt, hc * Ext.SmoothStep01(0.3f, 0.6f, n));
                float sm = 1f - Ext.SmoothStep01(10f, 22f, Vector2.Distance(p, WorldMap.Sawmill));
                dirt = Mathf.Max(dirt, sm * 0.9f);
            }
            float riv = WorldMap.DistanceToRiver(p, out _);
            if (riv < 26f) { dirt = Mathf.Max(dirt, (1f - Ext.SmoothStep01(12f, 26f, riv)) * 0.9f); rock = Mathf.Max(rock, (1f - Ext.SmoothStep01(4f, 12f, riv)) * 0.6f * n2); }
            if (z < -560f)
            {
                // Vale do Cedro: muddy creek banks, the pond's shore, the gravel lots of the roadside places
                float ck = WorldMap.DistanceToCreek(p, out _);
                if (ck < 11f) { dirt = Mathf.Max(dirt, (1f - Ext.SmoothStep01(5f, 11f, ck)) * 0.85f); rock = Mathf.Max(rock, (1f - Ext.SmoothStep01(1f, 4f, ck)) * 0.5f * n2); }
                foreach (var pd in WorldMap.Ponds) dirt = Mathf.Max(dirt, (1f - Ext.SmoothStep01(pd.r - 4f, pd.r + 5f, Vector2.Distance(p, pd.c))) * 0.9f);
                foreach (var po in WorldMap.Pois)
                {
                    if (po.side == 0 || po.id == "miller" || po.id == "dawson") continue;
                    float dp = Vector2.Distance(p, po.pos);
                    if (dp < po.radius + 4f) dirt = Mathf.Max(dirt, (1f - Ext.SmoothStep01(po.radius - 4f, po.radius + 4f, dp)) * (0.6f + 0.3f * n2));
                }
            }
            float lake = Vector2.Distance(p, WorldMap.Lake);
            dirt = Mathf.Max(dirt, (1f - Ext.SmoothStep01(36f, 46f, lake)) * 0.9f);
            dirt = Mathf.Max(dirt, Ext.SmoothStep01(0.72f, 0.9f, n) * 0.6f);

            grass = Mathf.Max(0f, 1f - forest - dirt - rock);
            if (dirt > 0.5f) { forest *= 0.3f; }
            if (rock > 0.5f) { forest *= 0.2f; grass *= 0.2f; dirt *= 0.3f; }
            // the mountains: bands of scree and dry grass on the gentler parts, so the rock never reads as one repeated picture
            if (rock > 0.2f)
            {
                float a = Noise.Fbm(x * 0.021f + 40f, z * 0.021f, 4) * 0.5f + 0.5f, b = Noise.Fbm(x * 0.0075f, z * 0.0075f + 70f, 3) * 0.5f + 0.5f, soft = 1f - Ext.SmoothStep01(0.9f, 1.7f, slope);
                dirt += rock * Ext.SmoothStep01(0.46f, 0.62f, a) * (0.35f + 0.45f * soft);
                grass += rock * Ext.SmoothStep01(0.48f, 0.66f, b) * 0.7f * soft;
            }
        }

        /// <summary>Returns the dominant surface at a world position (for footsteps/grass).</summary>
        public static Surface SurfaceAt(Vector3 pos, out float grassWeight)
        {
            grassWeight = 0f;
            if (Alpha == null) return Surface.Grass;
            int xi = Mathf.Clamp(Mathf.FloorToInt((pos.x - WorldMap.MinX) / WorldMap.SizeX * AlphaRes), 0, AlphaRes - 1);
            int zi = Mathf.Clamp(Mathf.FloorToInt((pos.z - WorldMap.MinZ) / WorldMap.SizeZ * AlphaRes), 0, AlphaRes - 1);
            float g = Alpha[zi, xi, LGrass], d = Alpha[zi, xi, LDirt], f = Alpha[zi, xi, LForest], r = Alpha[zi, xi, LRock];
            grassWeight = g;
            if (r > 0.5f) return Surface.Concrete;
            if (d >= g && d >= f) return Surface.Dirt;
            if (f >= g) return Surface.Gravel; // forest floor: needles/twigs crunch
            return Surface.Grass;
        }
    }
}
