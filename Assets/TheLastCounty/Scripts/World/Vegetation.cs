using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// GPU-instanced rendering for trees, rocks, bushes and grass (thousands of objects at low cost).
    /// Trees get lightweight capsule colliders.
    /// </summary>
    public class Vegetation : MonoBehaviour
    {
        public static Vegetation I;

        class Batch
        {
            public Mesh mesh; public int sub; public Material mat;
            public List<Matrix4x4> list = new List<Matrix4x4>();
            public Matrix4x4[] arr; public Bounds bounds; public bool shadows = true; public float maxDist = 330f, minDist; public Merged merged;
        }

        class Cell
        {
            public Vector2Int key; public Vector3 center; public readonly List<Batch> batches = new List<Batch>();
            public Batch Get(Mesh m, int sub, Material mat, bool shadows, float maxDist, float minDist = 0f)
            {
                foreach (var b in batches) if (b.mesh == m && b.sub == sub && b.mat == mat) return b;
                var nb = new Batch { mesh = m, sub = sub, mat = mat, shadows = shadows, maxDist = maxDist, minDist = minDist };
                batches.Add(nb); return nb;
            }
        }

        const float CellSize = 64f;
        readonly Dictionary<Vector2Int, Cell> cells = new Dictionary<Vector2Int, Cell>();
        readonly Dictionary<Vector2Int, Cell> grassCells = new Dictionary<Vector2Int, Cell>();
        const float GrassCell = 16f, GrassDist = 70f;

        public readonly List<Rect> NoVegetation = new List<Rect>();
        /// <summary>Every building raised so far (yards, hedges and shade trees are laid out around them).</summary>
        public readonly List<BuildingSpec> Buildings = new List<BuildingSpec>();
        public void RegisterBuilding(BuildingSpec s) { Buildings.Add(s); }

        // meshes/materials
        Mesh[] flowers; Mesh[] pineMeshes, firMeshes, oakMeshes, deadMesh, bushMesh, rockMeshes, fernMeshes; Mesh grassMesh, fernMesh, cornMesh;
        Material bark, pine, leaves, leavesAutumn, rockMat, grassMat, fernMat, cornMat, deadBark, needles;
        float rockScale = 1f;
        // broadleaf trees generated offline (Tools/vegetation/make_trees.py): three levels of detail, shared leaf atlas
        class Broad { public Mesh[] lod = new Mesh[3]; }
        Broad[] broad; Material[] leafGreen, leafLight, leafAutumn;
        static readonly string[] BroadNames = { "oak_a", "oak_b", "maple_a", "maple_b", "birch_a", "young_a" };
        /// <summary>Leaf atlas (four clusters) shared by trees and hedges.</summary>
        public Material LeafMaterial => leafGreen != null ? leafGreen[1] : leaves;
        /// <summary>Cell-centre distance where the card-built firs give way to the cheap cone pines.</summary>
        const float TreeLod = 165f;
        Transform colliderRoot;
        Camera cam;
        Plane[] planes = new Plane[6];

        public void Init(Transform parent)
        {
            I = this;
            colliderRoot = parent.NewChild("TreeColliders");
            bark = Mats.Lit(new Color(0.55f, 0.48f, 0.42f), ProceduralTextures.Bark(new Color(0.42f, 0.34f, 0.27f), 3, out var bn), 0.6f, 0.05f, 0f, bn, 1.2f);
            deadBark = Mats.Lit(new Color(0.6f, 0.58f, 0.55f), ProceduralTextures.Bark(new Color(0.45f, 0.43f, 0.4f), 8, out var dbn), 0.6f, 0.05f, 0f, dbn, 1.2f);
            pine = Mats.Lit(Color.white, ProceduralTextures.PineFoliage(4, out var pn), 0.5f, 0.05f, 0f, pn, 1.5f);
            leaves = Mats.Cutout(ProceduralTextures.LeafCard(new Color(0.24f, 0.33f, 0.12f), 5), Color.white, 0.45f);
            leavesAutumn = Mats.Cutout(ProceduralTextures.LeafCard(new Color(0.55f, 0.32f, 0.1f), 6), Color.white, 0.45f);
            rockMat = Mats.Lit(Color.white, ProceduralTextures.Rock(new Color(0.48f, 0.47f, 0.44f), 7, out var rn), 0.4f, 0.15f, 0f, rn, 1.2f);
            // foliage cards baked from Poly Haven CC0 models (Tools/vegetation/make_cards.py); procedural fallback
            var firTex = Resources.Load<Texture2D>("PH/Tex/veg_fir_top_d");
            var grassTex = Resources.Load<Texture2D>("PH/Tex/veg_grass_d");
            if (firTex != null) needles = Mats.Cutout(firTex, new Color(0.9f, 0.95f, 0.86f), 0.42f, 0.08f);
            grassMat = grassTex != null ? Mats.Cutout(grassTex, new Color(0.93f, 0.93f, 0.86f), 0.45f, 0.05f)
                                        : Mats.Cutout(ProceduralTextures.GrassCard(8), new Color(0.95f, 0.95f, 0.85f), 0.4f);
            fernMat = Mats.Cutout(ProceduralTextures.LeafCard(new Color(0.16f, 0.26f, 0.09f), 9), Color.white, 0.45f);
            cornMat = Mats.Cutout(ProceduralTextures.GrassCard(10), new Color(0.95f, 0.78f, 0.5f), 0.4f);

            pineMeshes = new[] { PineMesh(1, 14f), PineMesh(2, 18f), PineMesh(3, 11f), PineMesh(4, 22f) };
            if (needles != null) firMeshes = new[] { FirMesh(1, 14f), FirMesh(2, 18f), FirMesh(3, 11f), FirMesh(4, 22f) };
            oakMeshes = new[] { OakMesh(11), OakMesh(12) };
            deadMesh = new[] { DeadMesh(21), DeadMesh(22) };
            bushMesh = new[] { BushMesh(31), BushMesh(32) };
            rockMeshes = new[] { RockMesh(41), RockMesh(42), RockMesh(43) };
            grassMesh = grassTex != null ? CardMesh(1.0f, 0.55f, 3) : CardMesh(0.9f, 0.55f, 3);
            // scanned CC0 rocks, shrubs and ferns (Resources/PH) replace the blobs when present
            var phRocks = PHParts("rock"); if (phRocks != null) { rockMeshes = phRocks; rockScale = 0.72f; }
            bushMesh = PHParts("shrub") ?? bushMesh;
            fernMeshes = PHParts("fern");
            flowers = PHParts("periwinkle") ?? flowers;
            LoadBroadleaf();
            fernMesh = CardMesh(1.2f, 0.7f, 4);
            cornMesh = CardMesh(1.1f, 2.1f, 2);
        }

        // ------------------------------------------------------------------ meshes

        void LoadBroadleaf()
        {
            var atlas = Resources.Load<Texture2D>("World/Tex/leaf_oak_d"); if (atlas == null) return;
            var list = new List<Broad>();
            foreach (var n in BroadNames)
            {
                var ms = PH.ReadContainer("World/Trees/" + n); if (ms == null) return;
                var b = new Broad();
                for (int i = 0; i < 3; i++) if (!ms.TryGetValue("lod" + i, out b.lod[i])) return;
                list.Add(b);
            }
            Material[] M(Color c) => new[] { WM.Bark != null ? WM.Bark : bark, Mats.PbrCutout(atlas, c, 0.36f) };
            leafGreen = M(new Color(0.95f, 1f, 0.86f)); leafLight = M(new Color(1.12f, 1.14f, 0.8f)); leafAutumn = M(new Color(1.75f, 0.98f, 0.5f));
            broad = list.ToArray();
        }

        /// <summary>Plants one broadleaf tree. kind picks the species; far copies use lighter meshes.</summary>
        public void PlantBroadleaf(Vector3 pos, int kind, float scale, float yaw, bool autumn)
        {
            if (broad == null) { AddInstance(oakMeshes[kind % 2], Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale), pos, true, 380f); AddCollider(pos + Vector3.up * 2f, 0.4f * scale, 5f); return; }
            int sp = kind % 10; var b = broad[sp < 2 ? 0 : sp < 4 ? 1 : sp < 6 ? 2 : sp < 7 ? 3 : sp < 9 ? 4 : 5];
            var mats = autumn ? leafAutumn : kind % 3 == 0 ? leafLight : leafGreen; var trs = Matrix4x4.TRS(pos, Quaternion.Euler(0, yaw, 0), Vector3.one * scale);
            AddInstance(b.lod[0], trs, pos, true, BroadNear - CellSize, 0f, mats);
            AddInstance(b.lod[1], trs, pos, true, BroadFar - CellSize, BroadNear, mats);
            AddInstance(b.lod[2], trs, pos, true, 380f, BroadFar, mats);
            AddCollider(pos + Vector3.up * 2f, (b == broad[0] ? 0.5f : 0.34f) * scale, 5f);
        }
        const float BroadNear = 74f, BroadFar = 150f;

        Mesh PineMesh(int seed, float height)
        {
            var mb = new MeshBuilder(); var rng = new Rng(seed);
            mb.Cylinder(bark, Vector3.down * 0.5f, height * 0.75f, 0.32f * height / 16f + 0.1f, 0.08f, 7, false);
            int layers = 7;
            for (int i = 0; i < layers; i++)
            {
                float t = i / (float)layers;
                float y = height * (0.18f + t * 0.7f);
                float r = Mathf.Lerp(height * 0.18f, height * 0.05f, t) * rng.Range(0.85f, 1.1f);   // matches the card-built firs (far LOD)
                float h = height * 0.28f * (1f - t * 0.4f);
                mb.Cylinder(pine, new Vector3(rng.Range(-0.2f, 0.2f), y, rng.Range(-0.2f, 0.2f)), h, r, 0.02f, 9, true,
                    Quaternion.Euler(rng.Range(-4f, 4f), rng.Range(0f, 360f), rng.Range(-4f, 4f)));
            }
            mb.Cylinder(pine, new Vector3(0, height * 0.86f, 0), height * 0.18f, height * 0.05f, 0f, 7, false);
            return mb.Build("pine");
        }

        /// <summary>
        /// A fir/pine built like real-time foliage: a tapering trunk and stacked, drooping branch whorls (octagonal
        /// umbrellas textured with a whorl of needles seen from above). ~1k triangles, alpha-tested, instanced.
        /// </summary>
        Mesh FirMesh(int seed, float height)
        {
            var mb = new MeshBuilder(); var rng = new Rng(seed + 100);
            mb.Cylinder(bark, Vector3.down * 0.5f, height * 0.98f + 0.5f, 0.2f * height / 16f + 0.08f, 0.03f, 8, false);
            int n0 = mb.V.Count;
            float yb = height * rng.Range(0.1f, 0.2f);
            int n = Mathf.Max(10, Mathf.RoundToInt(height * 1.8f));
            for (int i = 0; i < n; i++)
            {
                float t = i / (float)(n - 1);
                float y = Mathf.Lerp(yb, height * 0.97f, Mathf.Pow(t, 1.12f));
                float r = Mathf.Lerp(height * 0.16f, height * 0.04f, Mathf.Pow(t, 0.75f)) * rng.Range(0.85f, 1.12f);
                var c = new Vector3(rng.Range(-0.08f, 0.08f), y, rng.Range(-0.08f, 0.08f));
                Whorl(mb, c, r, r * rng.Range(0.3f, 0.45f), rng);
                if (i < n - 1 && rng.Chance(0.8f)) Whorl(mb, c + Vector3.down * ((height - yb) / n) * 0.5f, r * rng.Range(0.72f, 0.92f), r * 0.4f, rng);
            }
            // foliage normals: mostly up and outwards, so the crown reads lit from above, dark inside
            for (int i = n0; i < mb.N.Count; i++)
            {
                var v = mb.V[i]; var radial = new Vector3(v.x, 0, v.z);
                mb.N[i] = (radial.normalized * 0.55f + Vector3.up * 0.85f).normalized;
            }
            return mb.Build("fir");
        }

        void Whorl(MeshBuilder mb, Vector3 c, float r, float droop, Rng rng)
        {
            const int seg = 8;
            var q = Quaternion.Euler(rng.Range(-6f, 6f), rng.Range(0f, 360f), rng.Range(-6f, 6f));
            float R = r / 0.92f;                      // the octagon fully contains the round whorl texture
            Vector2 UV(Vector3 l) => new Vector2(0.5f + l.x / (2f * r), 0.5f + l.z / (2f * r));
            var ctr = new Vector3(0, droop * 0.12f, 0);
            var inner = new Vector3[seg + 1]; var outer = new Vector3[seg + 1];
            for (int j = 0; j <= seg; j++)
            {
                float a = (j % seg) * Mathf.PI * 2f / seg;
                var d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a));
                inner[j] = d * R * 0.45f + Vector3.down * droop * 0.25f;
                outer[j] = d * R + Vector3.down * droop;
            }
            for (int j = 0; j < seg; j++)
            {
                mb.Quad(needles, c + q * ctr, c + q * inner[j], c + q * inner[j + 1], c + q * ctr, UV(ctr), UV(inner[j]), UV(inner[j + 1]), UV(ctr));
                mb.Quad(needles, c + q * inner[j], c + q * outer[j], c + q * outer[j + 1], c + q * inner[j + 1], UV(inner[j]), UV(outer[j]), UV(outer[j + 1]), UV(inner[j + 1]));
            }
        }

        Mesh[] PHParts(string name)
        {
            if (!PH.Has(name)) return null;
            var list = new List<Mesh>();
            for (int i = 0; i < PH.PartCount(name); i++)
            {
                var m = PH.GetMesh(name, PH.PartName(name, i), out var mats);
                if (m != null && mats != null) { list.Add(m); Register(m, mats); }
            }
            return list.Count > 0 ? list.ToArray() : null;
        }

        Mesh OakMesh(int seed)
        {
            var mb = new MeshBuilder(); var rng = new Rng(seed);
            float h = rng.Range(5f, 7f);
            mb.Cylinder(bark, Vector3.down * 0.4f, h, 0.45f, 0.25f, 8, false);
            for (int b = 0; b < 4; b++)
            {
                var rot = Quaternion.Euler(rng.Range(35f, 60f), b * 90f + rng.Range(-20f, 20f), 0f);
                mb.Cylinder(bark, new Vector3(0, h * rng.Range(0.6f, 0.85f), 0), rng.Range(2.5f, 3.5f), 0.2f, 0.08f, 6, false, rot);
            }
            for (int c = 0; c < 7; c++)
            {
                Vector3 p = new Vector3(rng.Range(-2.6f, 2.6f), h + rng.Range(-0.5f, 2.5f), rng.Range(-2.6f, 2.6f));
                float s = rng.Range(1.8f, 2.8f);
                mb.Sphere(leaves, p, new Vector3(s, s * 0.8f, s), 10, 7, 0.25f, seed * 10 + c);
            }
            return mb.Build("oak");
        }

        Mesh DeadMesh(int seed)
        {
            var mb = new MeshBuilder(); var rng = new Rng(seed);
            float h = rng.Range(7f, 11f);
            mb.Cylinder(deadBark, Vector3.down * 0.4f, h, 0.32f, 0.05f, 7, false);
            for (int b = 0; b < 6; b++)
            {
                var rot = Quaternion.Euler(rng.Range(40f, 75f), rng.Range(0f, 360f), 0f);
                mb.Cylinder(deadBark, new Vector3(0, h * rng.Range(0.35f, 0.9f), 0), rng.Range(1.2f, 3f), 0.1f, 0.02f, 5, false, rot);
            }
            return mb.Build("dead");
        }

        Mesh BushMesh(int seed)
        {
            var mb = new MeshBuilder(); var rng = new Rng(seed);
            for (int c = 0; c < 4; c++)
            {
                Vector3 p = new Vector3(rng.Range(-0.6f, 0.6f), rng.Range(0.3f, 0.7f), rng.Range(-0.6f, 0.6f));
                float s = rng.Range(0.6f, 0.95f);
                mb.Sphere(leaves, p, new Vector3(s, s * 0.75f, s), 8, 6, 0.3f, seed + c);
            }
            return mb.Build("bush");
        }

        Mesh RockMesh(int seed)
        {
            var mb = new MeshBuilder();
            mb.Sphere(rockMat, Vector3.zero, new Vector3(1f, 0.6f, 0.85f), 10, 7, 0.28f, seed);
            return mb.Build("rock");
        }

        Mesh CardMesh(float w, float h, int cards)
        {
            var mb = new MeshBuilder();
            var dummy = grassMat;
            for (int i = 0; i < cards; i++)
            {
                float a = i * Mathf.PI / cards;
                Vector3 d = new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * w * 0.5f;
                Vector3 up = Vector3.up * h;
                mb.Quad(dummy, -d, d, d + up, -d + up, new Vector2(0, 0), new Vector2(1, 0), new Vector2(1, 1), new Vector2(0, 1));
            }
            // upward-facing normals look better for grass lighting
            for (int i = 0; i < mb.N.Count; i++) mb.N[i] = Vector3.Lerp(mb.N[i], Vector3.up, 0.7f).normalized;
            return mb.Build("card");
        }

        // ------------------------------------------------------------------ placement

        bool Blocked(float x, float z)
        {
            foreach (var r in NoVegetation) if (r.Contains(new Vector2(x, z))) return true;
            return false;
        }

        Cell CellFor(Dictionary<Vector2Int, Cell> dict, Vector3 p, float size)
        {
            var key = new Vector2Int(Mathf.FloorToInt(p.x / size), Mathf.FloorToInt(p.z / size));
            if (!dict.TryGetValue(key, out var c))
            {
                c = new Cell { key = key, center = new Vector3((key.x + 0.5f) * size, p.y, (key.y + 0.5f) * size) };
                dict[key] = c;
            }
            return c;
        }

        void AddInstance(Mesh mesh, Matrix4x4 m, Vector3 pos, bool shadows = true, float maxDist = 330f, float minDist = 0f, Material[] mats = null)
        {
            var cell = CellFor(cells, pos, CellSize);
            var mr = mesh.subMeshCount;
            for (int s = 0; s < mr; s++)
            {
                // material is encoded by submesh order the mesh was built with
                Material mat = mats != null ? mats[Mathf.Min(s, mats.Length - 1)] : MaterialFor(mesh, s);
                cell.Get(mesh, s, mat, shadows, maxDist, minDist).list.Add(m);
            }
        }

        readonly Dictionary<Mesh, Material[]> meshMats = new Dictionary<Mesh, Material[]>();
        Material MaterialFor(Mesh mesh, int sub) => meshMats.TryGetValue(mesh, out var arr) && sub < arr.Length ? arr[sub] : rockMat;

        void Register(Mesh m, params Material[] mats) { meshMats[m] = mats; }

        public void Populate(int seed)
        {
            foreach (var m in pineMeshes) Register(m, bark, pine);
            if (firMeshes != null) foreach (var m in firMeshes) Register(m, bark, needles);
            foreach (var m in oakMeshes) Register(m, bark, leaves);
            foreach (var m in deadMesh) Register(m, deadBark);
            foreach (var m in bushMesh) if (!meshMats.ContainsKey(m)) Register(m, leaves);
            foreach (var m in rockMeshes) if (!meshMats.ContainsKey(m)) Register(m, rockMat);
            Register(grassMesh, grassMat); Register(fernMesh, fernMat); Register(cornMesh, cornMat);

            var rng = new Rng(seed);
            int trees = 0;
            float spacing = 7.5f;
            void Cell(Rng rg, float x, float z)
            {
                float px = x + rg.Range(-3f, 3f), pz = z + rg.Range(-3f, 3f);
                float dens = WorldMap.ForestDensity(px, pz);
                float roll = rg.Value;
                if (Blocked(px, pz)) return;
                var p = new Vector2(px, pz);
                if (WorldMap.NearestRoad(p, out _) < 2.5f) return;
                float y = WorldMap.GroundHeight(px, pz);
                Vector3 pos = new Vector3(px, y, pz);
                if (roll < dens * 0.85f)
                {
                    PlaceTree(rg, pos, dens);
                    trees++;
                }
                else if (roll < dens * 0.85f + 0.035f && WorldMap.ZoneInfluence(p, 4f) < 0.5f)
                {
                    // lonely field trees
                    PlaceTree(rg, pos, 0.2f);
                    trees++;
                }
                // undergrowth
                if (dens > 0.3f && rg.Chance(0.5f))
                {
                    var q = pos + new Vector3(rg.Range(-3f, 3f), 0, rg.Range(-3f, 3f));
                    q.y = WorldMap.GroundHeight(q.x, q.z);
                    if (rg.Chance(0.5f)) AddInstance(rg.Pick(bushMesh), Matrix4x4.TRS(q, Quaternion.Euler(0, rg.Range(0, 360f), 0), Vector3.one * rg.Range(0.7f, 1.4f)), q, false, 120f);
                    else if (fernMeshes != null) AddInstance(rg.Pick(fernMeshes), Matrix4x4.TRS(q, Quaternion.Euler(0, rg.Range(0, 360f), 0), Vector3.one * rg.Range(1.1f, 1.9f)), q, false, 70f);
                    else AddInstance(fernMesh, Matrix4x4.TRS(q, Quaternion.Euler(0, rg.Range(0, 360f), 0), Vector3.one * rg.Range(0.8f, 1.4f)), q, false, 90f);
                }
                if (rg.Chance(0.04f + dens * 0.05f))
                {
                    var q = pos + new Vector3(rg.Range(-3f, 3f), 0, rg.Range(-3f, 3f));
                    q.y = WorldMap.GroundHeight(q.x, q.z) - 0.2f;
                    if (!Blocked(q.x, q.z) && WorldMap.NearestRoad(new Vector2(q.x, q.z), out _) > 2f)
                    {
                        float s = rg.Range(0.5f, 2.2f);
                        AddInstance(rg.Pick(rockMeshes), Matrix4x4.TRS(q, Quaternion.Euler(rg.Range(-10, 10), rg.Range(0, 360f), rg.Range(-10, 10)), Vector3.one * s * rockScale), q, true, 220f);
                        if (s > 1.2f) AddCollider(q + Vector3.up * 0.3f * s, 0.8f * s, 1.2f * s);
                    }
                }
            }
            for (float x = -WorldMap.Boundary - 60f; x < WorldMap.Boundary + 60f; x += spacing)
                for (float z = -WorldMap.Boundary - 60f; z < WorldMap.Boundary + 60f; z += spacing)
                    Cell(rng, x, z);

            // corn field at the farm
            for (float x = -205f; x < -160f; x += 1.3f)
                for (float z = -265f; z < -225f; z += 1.6f)
                {
                    if (rng.Chance(0.12f)) continue;
                    var q = new Vector3(x + rng.Range(-0.3f, 0.3f), 0, z + rng.Range(-0.3f, 0.3f));
                    q.y = WorldMap.GroundHeight(q.x, q.z);
                    AddInstance(cornMesh, Matrix4x4.TRS(q, Quaternion.Euler(rng.Range(-6, 6), rng.Range(0, 360f), rng.Range(-6, 6)), Vector3.one * rng.Range(0.8f, 1.15f)), q, true, 200f);
                }

            // east of Blackwood: the Crow Pass, the Ash river valley and Ashford (own stream, so Blackwood's woods stay as they were)
            var rng2 = new Rng(seed + 7);
            for (float x = WorldMap.Boundary + 60f; x < WorldMap.PlayMaxX + 60f; x += spacing)
                for (float z = WorldMap.CoreMinZ - 60f; z < WorldMap.PlayMaxZ + 60f; z += spacing)
                    Cell(rng2, x, z);

            // south of the old county: the canyons and the Vale do Cedro (own stream too)
            var rng3 = new Rng(seed + 13);
            for (float x = -WorldMap.Boundary - 60f; x < WorldMap.PlayMaxX + 60f; x += spacing)
                for (float z = WorldMap.PlayMinZ - 60f; z < -WorldMap.Boundary - 60f; z += spacing)
                    Cell(rng3, x, z);

            foreach (var c in cells.Values) Finalize(c, CellSize);
            Debug.Log("[Vegetation] trees: " + trees + " cells: " + cells.Count);
        }

        /// <summary>Lake, ponds and river: nothing with a trunk stands in the water or right at its edge.</summary>
        static bool InWater(Vector3 pos)
        {
            var p = new Vector2(pos.x, pos.z);
            if (Vector2.Distance(p, WorldMap.Lake) < 48f && pos.y < WorldMap.LakeWaterLevel + 0.5f) return true;
            foreach (var pd in WorldMap.Ponds) if (Vector2.Distance(p, pd.c) < pd.r + 4f && pos.y < WorldMap.PondLevel(pd) + 0.4f) return true;
            return WorldMap.DistanceToRiver(p, out _) < 24f && pos.y < WorldMap.RiverLevel(p) + 0.4f;
        }

        void PlaceTree(Rng rng, Vector3 pos, float dens)
        {
            Mesh m; float scale = rng.Range(0.8f, 1.25f);
            float k = rng.Value;
            bool forest = dens > 0.5f;
            if (forest) m = k < 0.78f ? rng.Pick(pineMeshes) : (k < 0.92f ? rng.Pick(oakMeshes) : rng.Pick(deadMesh));
            else m = k < 0.45f ? rng.Pick(oakMeshes) : (k < 0.8f ? rng.Pick(pineMeshes) : rng.Pick(deadMesh));
            var rot = Quaternion.Euler(rng.Range(-3f, 3f), rng.Range(0f, 360f), rng.Range(-3f, 3f));
            var trs = Matrix4x4.TRS(pos, rot, Vector3.one * scale);
            if (InWater(pos)) return;   // (after the draws, so the rest of the woods keeps its layout)
            if (broad != null && System.Array.IndexOf(oakMeshes, m) >= 0)
            {
                // species, tint and turn from the position, so the rest of the woods keeps its layout
                int h = Mathf.Abs((int)(pos.x * 13.7f) * 7 + (int)(pos.z * 9.1f) * 3);
                PlantBroadleaf(pos + Vector3.down * 0.05f, h, scale * 0.92f, rot.eulerAngles.y, h % 11 == 0);
                return;
            }
            int pi = firMeshes != null ? System.Array.IndexOf(pineMeshes, m) : -1;
            if (pi >= 0)
            {
                // near: card-built fir; far: the cone pine of the same size
                AddInstance(firMeshes[pi], trs, pos, true, TreeLod - CellSize);
                AddInstance(m, trs, pos, true, 380f, TreeLod);
            }
            else AddInstance(m, trs, pos, true, 380f);
            AddCollider(pos + Vector3.up * 2f, 0.4f * scale, 5f);
        }

        void AddCollider(Vector3 pos, float radius, float height)
        {
            var go = new GameObject("c");
            go.transform.SetParent(colliderRoot, false);
            go.transform.position = pos;
            var c = go.AddComponent<CapsuleCollider>();
            c.radius = radius; c.height = height;
        }

        void Finalize(Cell c, float size)
        {
            foreach (var b in c.batches)
            {
                b.arr = b.list.ToArray();
                var bounds = new Bounds(c.center, Vector3.zero);
                bool first = true;
                foreach (var m in b.arr)
                {
                    Vector3 p = m.GetColumn(3);
                    if (first) { bounds = new Bounds(p, Vector3.one); first = false; }
                    else bounds.Encapsulate(p);
                }
                bounds.Expand(new Vector3(14f, 30f, 14f));
                bounds.center += Vector3.up * 10f;
                b.bounds = bounds;
            }
        }

        // ------------------------------------------------------------------ grass near the player

        Cell BuildGrassCell(Vector2Int key)
        {
            var cell = new Cell { key = key, center = new Vector3((key.x + 0.5f) * GrassCell, 0, (key.y + 0.5f) * GrassCell) };
            var rng = new Rng(key.x * 73856093 ^ key.y * 19349663);
            int count = GraphicsQuality.Level == GraphicsQuality.High ? 340 : GraphicsQuality.Level == GraphicsQuality.Performance ? 150 : 250;
            for (int i = 0; i < count; i++)
            {
                float x = (key.x + rng.Value) * GrassCell, z = (key.y + rng.Value) * GrassCell;
                var p = new Vector2(x, z);
                float roadD = WorldMap.NearestRoad(p, out _); if (roadD < 0.6f) continue;
                // lawns: around buildings the grass is short and only grows where the ground itself is bare terrain
                bool lawn = Blocked(x, z);
                if ((lawn || roadD < 6f) && (   // (sidewalks too: no grass through the slabs)
                    !Physics.Raycast(WorldMap.Ground(p) + Vector3.up * 2.5f, Vector3.down, out var under, 5f, ~0, QueryTriggerInteraction.Ignore) || !(under.collider is TerrainCollider))) continue;
                if (Vector2.Distance(p, WorldMap.Lake) < 40f) continue;
                if (WorldMap.DistanceToRiver(p, out _) < 10f) continue;
                float y = WorldMap.GroundHeight(x, z);
                var pos = new Vector3(x, y, z);
                TerrainBuilder.SurfaceAt(pos, out float gw);
                if (rng.Value > gw * 1.1f) continue;
                if (!lawn && FarmDirector.I != null && FarmDirector.I.Scratched(p)) { lawn = true; if (i % 3 != 0) continue; }
                var m = Matrix4x4.TRS(pos, Quaternion.Euler(0, rng.Range(0f, 360f), 0), new Vector3(1f, rng.Range(0.6f, 1.4f) * (lawn ? 0.42f : 1f), 1f) * rng.Range(0.8f, 1.3f) * (lawn ? 0.8f : 1f));
                if (flowers != null && rng.Value < (lawn ? 0.012f : 0.03f)) { var fm = flowers[rng.Range(0, flowers.Length)]; cell.Get(fm, 0, MaterialFor(fm, 0), false, 42f).list.Add(Matrix4x4.TRS(pos, Quaternion.Euler(0, rng.Range(0f, 360f), 0), Vector3.one * rng.Range(1f, 1.7f))); }
                cell.Get(grassMesh, 0, grassMat, false, GrassDist).list.Add(m);
            }
            Finalize(cell, GrassCell);
            return cell;
        }

        // ------------------------------------------------------------------ rendering

        void Update()
        {
            if (cam == null || !cam.isActiveAndEnabled) cam = Camera.main;
            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            GeometryUtility.CalculateFrustumPlanes(cam, planes); Calls = 0;

            foreach (var c in cells.Values)
            {
                float d = Ext.FlatDistance(c.center, cp);
                if (d > 420f) continue;
                foreach (var b in c.batches) Draw(b, d, cp);
            }

            // grass
            if (pineMeshes == null) { Flush(); return; }
            float gd = GrassDist * GraphicsQuality.GrassDistScale;
            int r = Mathf.CeilToInt(gd / GrassCell);
            var center = new Vector2Int(Mathf.FloorToInt(cp.x / GrassCell), Mathf.FloorToInt(cp.z / GrassCell));
            int built = 0;
            for (int x = -r; x <= r; x++)
                for (int z = -r; z <= r; z++)
                {
                    var key = new Vector2Int(center.x + x, center.y + z);
                    Vector3 cc = new Vector3((key.x + 0.5f) * GrassCell, cp.y, (key.y + 0.5f) * GrassCell);
                    float d = Ext.FlatDistance(cc, cp);
                    if (d > gd + GrassCell) continue;
                    if (!grassCells.TryGetValue(key, out var cell))
                    {
                        if (built > 3) continue; // spread generation across frames
                        cell = BuildGrassCell(key); grassCells[key] = cell; built++;
                    }
                    foreach (var b in cell.batches) Draw(b, d, cp);
                }
            Flush();
        }

        void Draw(Batch b, float dist, Vector3 cp)
        {
            if (b.arr == null || b.arr.Length == 0) return;
            if (dist - CellSize > b.maxDist || dist < b.minDist) return;
            if (!GeometryUtility.TestPlanesAABB(planes, b.bounds)) return;
            if (!NoMerge && !(b.shadows && dist < GraphicsQuality.VegetationShadowDist)) { Merge(b); return; }
            var rp = new RenderParams(b.mat)
            {
                worldBounds = b.bounds,
                shadowCastingMode = b.shadows && dist < GraphicsQuality.VegetationShadowDist ? ShadowCastingMode.On : ShadowCastingMode.Off,
                receiveShadows = true,
                layer = 0
            };
            const int chunk = 500; Calls += (b.arr.Length + chunk - 1) / chunk;
            for (int i = 0; i < b.arr.Length; i += chunk)
                Graphics.RenderMeshInstanced(rp, b.mesh, b.sub, b.arr, Mathf.Min(chunk, b.arr.Length - i), i);
        }

        // ---- plants of the same kind that cast no shadow are drawn together, whatever cell they stand in: cell by cell, a view
        // over the valley took more than two thousand calls of a dozen plants each

        class Merged { public Mesh mesh; public int sub; public Material mat; public Matrix4x4[] arr = new Matrix4x4[256]; public int n; public Bounds bounds; }
        readonly Dictionary<(Mesh, int, Material), Merged> merged = new Dictionary<(Mesh, int, Material), Merged>(); readonly List<Merged> mergedList = new List<Merged>();
        /// <summary>Tests: draw calls asked for in the last frame; merging off = as it was.</summary>
        public int Calls { get; private set; } public static bool NoMerge;

        void Merge(Batch b)
        {
            if (b.merged == null) { var k = (b.mesh, b.sub, b.mat); if (!merged.TryGetValue(k, out b.merged)) { b.merged = new Merged { mesh = b.mesh, sub = b.sub, mat = b.mat }; merged[k] = b.merged; mergedList.Add(b.merged); } }
            var m = b.merged; int need = m.n + b.arr.Length; if (need > m.arr.Length) System.Array.Resize(ref m.arr, Mathf.Max(need, m.arr.Length * 2));
            System.Array.Copy(b.arr, 0, m.arr, m.n, b.arr.Length); if (m.n == 0) m.bounds = b.bounds; else m.bounds.Encapsulate(b.bounds); m.n = need;
        }

        void Flush()
        {
            const int chunk = 500;
            foreach (var m in mergedList)
            {
                if (m.n == 0) continue; var rp = new RenderParams(m.mat) { worldBounds = m.bounds, shadowCastingMode = ShadowCastingMode.Off, receiveShadows = true, layer = 0 };
                for (int i = 0; i < m.n; i += chunk) { Graphics.RenderMeshInstanced(rp, m.mesh, m.sub, m.arr, Mathf.Min(chunk, m.n - i), i); Calls++; } m.n = 0;
            }
        }
    }
}
