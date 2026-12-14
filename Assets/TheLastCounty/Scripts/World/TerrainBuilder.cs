using System.Threading.Tasks;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Builds the Unity Terrain (heightmap + splat layers) from WorldMap.</summary>
    public static class TerrainBuilder
    {
        public const int Res = 513;
        public const int AlphaRes = 512;
        public static Terrain Terrain;
        public static float[,,] Alpha;   // [z, x, layer]
        public const int LGrass = 0, LDirt = 1, LForest = 2, LRock = 3;

        public static Terrain Build(Transform parent)
        {
            var td = new TerrainData();
            td.heightmapResolution = Res;
            td.size = new Vector3(WorldMap.Size, WorldMap.HeightScale, WorldMap.Size);

            var hm = new float[Res, Res];
            float step = WorldMap.Size / (Res - 1);
            Parallel.For(0, Res, zi =>
            {
                float z = -WorldMap.Half + zi * step;
                for (int xi = 0; xi < Res; xi++)
                {
                    float x = -WorldMap.Half + xi * step;
                    hm[zi, xi] = Mathf.Clamp01(WorldMap.Height(x, z) / WorldMap.HeightScale);
                }
            });
            td.SetHeights(0, 0, hm);

            // ---- layers
            var layers = new TerrainLayer[4];
            layers[LGrass] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainGrass(11), tileSize = new Vector2(7, 7), smoothness = 0.05f };
            layers[LDirt] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainDirt(12), tileSize = new Vector2(5, 5), smoothness = 0.1f };
            layers[LForest] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainForest(13), tileSize = new Vector2(6, 6), smoothness = 0.05f };
            layers[LRock] = new TerrainLayer { diffuseTexture = ProceduralTextures.TerrainRock(14), tileSize = new Vector2(12, 12), smoothness = 0.15f };
            td.terrainLayers = layers;
            td.alphamapResolution = AlphaRes;

            var alpha = new float[AlphaRes, AlphaRes, 4];
            float astep = WorldMap.Size / AlphaRes;
            Parallel.For(0, AlphaRes, zi =>
            {
                float z = -WorldMap.Half + (zi + 0.5f) * astep;
                for (int xi = 0; xi < AlphaRes; xi++)
                {
                    float x = -WorldMap.Half + (xi + 0.5f) * astep;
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

            var go = Terrain.CreateTerrainGameObject(td);
            go.name = "Terrain";
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3(-WorldMap.Half, 0f, -WorldMap.Half);
            var t = go.GetComponent<Terrain>();
            var mat = Mats.TerrainTemplate();
            if (mat != null) t.materialTemplate = mat;
            t.drawInstanced = false;
            t.heightmapPixelError = 3f;
            t.basemapDistance = 2000f;
            t.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            t.treeDistance = 0f;
            t.detailObjectDistance = 0f;
            Terrain = t;
            return t;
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
            foreach (var r in WorldMap.Roads)
            {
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
            float altar = 1f - Ext.SmoothStep01(6f, 18f, Vector2.Distance(p, WorldMap.Altar));
            dirt = Mathf.Max(dirt, altar);
            float lake = Vector2.Distance(p, WorldMap.Lake);
            dirt = Mathf.Max(dirt, (1f - Ext.SmoothStep01(36f, 46f, lake)) * 0.9f);
            dirt = Mathf.Max(dirt, Ext.SmoothStep01(0.72f, 0.9f, n) * 0.6f);

            grass = Mathf.Max(0f, 1f - forest - dirt - rock);
            if (dirt > 0.5f) { forest *= 0.3f; }
            if (rock > 0.5f) { forest *= 0.2f; grass *= 0.2f; dirt *= 0.3f; }
        }

        /// <summary>Returns the dominant surface at a world position (for footsteps/grass).</summary>
        public static Surface SurfaceAt(Vector3 pos, out float grassWeight)
        {
            grassWeight = 0f;
            if (Alpha == null) return Surface.Grass;
            int xi = Mathf.Clamp(Mathf.FloorToInt((pos.x + WorldMap.Half) / WorldMap.Size * AlphaRes), 0, AlphaRes - 1);
            int zi = Mathf.Clamp(Mathf.FloorToInt((pos.z + WorldMap.Half) / WorldMap.Size * AlphaRes), 0, AlphaRes - 1);
            float g = Alpha[zi, xi, LGrass], d = Alpha[zi, xi, LDirt], f = Alpha[zi, xi, LForest], r = Alpha[zi, xi, LRock];
            grassWeight = g;
            if (r > 0.5f) return Surface.Concrete;
            if (d >= g && d >= f) return Surface.Dirt;
            if (f >= g) return Surface.Gravel; // forest floor: needles/twigs crunch
            return Surface.Grass;
        }
    }
}
