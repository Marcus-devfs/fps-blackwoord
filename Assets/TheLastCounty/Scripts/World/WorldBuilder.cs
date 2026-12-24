using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.AI;

namespace TheLastCounty
{
    /// <summary>References to world objects that missions need.</summary>
    public class WorldRefs
    {
        public NpcCharacter sheriff, bartender, caleb;
        public Transform sheriffStation, bar, church, store;
        // services (fuel, mechanic, gun counter)
        public Transform bwPumps, ashPumps, bwGarage;
        public DocumentItem gasNotebook;
        public Transform garageDoor; public Vector3 garageInside;
        public List<GameObject> gasClues = new List<GameObject>();
        public DoorInteractable barnDoor;
        public Vector3 barnInside, farmYard;
        public Transform barnCargo;
        public ActionInteractable redLanterns;
        public Vector3 clearingPos, cabinPos, gangCamp;
        public Transform cabin;
        public GameObject redLanternsLit;
        public Vector3 calebSafeSpot;
        public float calebSafeYaw;
        public List<Light> townLights = new List<Light>();
        // chapter 2
        public Transform motelOffice, motelRooms, hunterCabin, whitakerHouse, whitakerShed, warehouse;
        public DoorInteractable warehouseGate;
        public Vector3 parrishCar, ravine, lakeLights;
        // chapter 3 (Ashford)
        public GameObject eastRoadblock;
        public NpcCharacter ashSheriff, ashBartender;
        public Transform ashStation, ashDiner, ashHardware, ashMarket, vossOffice, ashAgro, ashInn, ashLaundry, ashGarage, ashGas,
            reedHouse, warehouse3, warehouse1, vossMansion, vossGatehouse, hollowBarn, hollowHouse, sawmill, ashCourt, ashCinema, yardOffice;
        public DoorInteractable wh3Gate, vossGate, vossSafeRoom;
        public Vector3 reedCar, smuggleTruck, hikerCar, ashCheckpoint, vossBackGate;
        public List<Light> ashLights = new List<Light>();
        // phase 2: the new neighbourhoods and roadside places (smoke test), and the rural junction lamps
        public List<Transform> expansion = new List<Transform>();
        public List<Vector2> expansionSize = new List<Vector2>();   // width (local x) and depth (local z) of each
        public List<Light> roadsideLights = new List<Light>();
        // Vale do Cedro (rural region between the towns)
        public Transform valleyRoot, ruralPumps, ruralGarage, slopeWorks;
        public List<Transform> valleyPoiRoots = new List<Transform>();
        public List<Transform> valleyBuildings = new List<Transform>();
        public List<Vector2> valleyBuildingSize = new List<Vector2>();
        public List<Light> valleyLights = new List<Light>();
        /// <summary>Places where future people stand or park: counters, pumps, tables, work spots, parking bays.</summary>
        public struct ValleySpot { public string poi, kind; public Vector3 pos; public float yaw; }
        public List<ValleySpot> valleySpots = new List<ValleySpot>();
    }

    /// <summary>Builds the whole county at runtime (deterministic).</summary>
    public partial class WorldBuilder : MonoBehaviour
    {
        public static WorldBuilder I;
        /// <summary>Editor checks set this so they can build a local navmesh themselves. The game leaves it false.</summary>
        public static bool SkipNavMesh;
        public WorldRefs Refs = new WorldRefs();
        Transform root;
        NavMeshData navData;
        NavMeshDataInstance navInstance;

        public IEnumerator Build(System.Action<float, string> progress)
        {
            I = this;
            root = transform;
            progress(0.02f, "Gerando materiais...");
            yield return null;
            WM.Init();
            BuildingBuilder.Built.Clear(); Props.Tops.Clear();
            progress(0.15f, "Esculpindo o terreno...");
            yield return null;
            var veg = new GameObject("Vegetation").AddComponent<Vegetation>();
            veg.transform.SetParent(root, false);
            veg.Init(root);
            TerrainBuilder.Build(root);
            progress(0.3f, "Abrindo estradas...");
            yield return null;
            BuildRoads();
            BuildBoundary();
            progress(0.4f, "Erguendo a cidade de Blackwood...");
            yield return null;
            BuildTown();
            progress(0.5f, "Posto Petro 9...");
            yield return null;
            BuildGasStation();
            progress(0.58f, "Fazenda Hale...");
            yield return null;
            BuildFarm();
            progress(0.66f, "Bosque dos Corvos...");
            yield return null;
            BuildForestAndCabin();
            BuildLake();
            try { BuildChapter2(); } catch (System.Exception e) { Debug.LogError("[Capítulo 2] mapa: " + e); }
            progress(0.7f, "Passo do Corvo e o Rio Ash...");
            yield return null;
            try { BuildRiverAndBridge(); } catch (System.Exception e) { Debug.LogError("[Ashford] rio/ponte: " + e); }
            progress(0.72f, "Erguendo Ashford...");
            yield return null;
            try { BuildAshford(); } catch (System.Exception e) { Debug.LogError("[Ashford] mapa: " + e); }
            try { BuildRoadside(); } catch (System.Exception e) { Debug.LogError("[Rota 9] beira de estrada: " + e); }
            progress(0.73f, "Vale do Cedro...");
            yield return null;
            try { BuildValleyRegion(); } catch (System.Exception e) { Debug.LogError("[Vale] região rural: " + e); }
            progress(0.74f, "Plantando a floresta...");
            yield return null;
            // Mundo Livre: cabins, camps and caches worth a detour (before the trees, so none grows through them)
            try { Discoveries.Build(root); } catch (System.Exception e) { Debug.LogError("[Descobertas] falhou: " + e); }
            // Living County 2.0: the organisation's hideouts, the homes for sale, the bar's pool table (before the trees and the navmesh)
            try { Hideouts.Build(root); } catch (System.Exception e) { Debug.LogError("[Esconderijos] falhou: " + e); }
            try { LcHomes.Build(root); } catch (System.Exception e) { Debug.LogError("[Casas] falhou: " + e); }
            try { PoolGame.Setup(Refs.bar); } catch (System.Exception e) { Debug.LogError("[Sinuca] falhou: " + e); }
            ExternalWorldDressing.Reserve(veg);
            try { Yards.Build(root); } catch (System.Exception e) { Debug.LogError("[Quintais] falhou: " + e); }
            root.gameObject.AddComponent<WaterRipples>();
            veg.Populate(2024);
            progress(0.8f, "Mobiliando o condado...");
            yield return null;
            try { WorldDressing.Build(root); }
            catch (System.Exception e) { Debug.LogError("[Dressing] falhou: " + e); }
            try { ExternalWorldDressing.Place(root); }
            catch (System.Exception e) { Debug.LogError("[External] falhou: " + e); }
            try { InteriorDresser.Run(root); }
            catch (System.Exception e) { Debug.LogError("[Interiores] falhou: " + e); }
            progress(0.85f, "Calculando caminhos (IA)...");
            yield return null;
            if (!SkipNavMesh) yield return BuildNavMesh();
            progress(0.95f, "Finalizando...");
            yield return null;
        }

        // ------------------------------------------------------------------ roads

        void BuildRoads()
        {
            var parent = root.NewChild("Roads");
            foreach (var r in WorldMap.Roads)
            {
                if (!r.asphalt) continue;
                Vector3 GL(Vector2 q) => G(q) + Vector3.up * r.lift;
                var mb = new MeshBuilder();
                var lines = new MeshBuilder();
                float dist = 0f;
                for (int i = 0; i < r.pts.Length - 1; i++)
                {
                    Vector2 a = r.pts[i], b = r.pts[i + 1];
                    float len = Vector2.Distance(a, b);
                    int steps = Mathf.Max(1, Mathf.CeilToInt(len / 2.5f));
                    Vector2 dir = (b - a).normalized;
                    Vector2 perp = new Vector2(-dir.y, dir.x);
                    for (int s = 0; s < steps; s++)
                    {
                        Vector2 p0 = Vector2.Lerp(a, b, s / (float)steps), p1 = Vector2.Lerp(a, b, (s + 1) / (float)steps);
                        float hw = r.width * 0.5f;
                        Vector3 l0 = GL(p0 + perp * hw), r0 = GL(p0 - perp * hw), l1 = GL(p1 + perp * hw), r1 = GL(p1 - perp * hw);
                        float d0 = dist, d1 = dist + Vector2.Distance(p0, p1);
                        // Deck must face up. Quad's normal is Cross(d-a, b-a); (r0,l0,l1,r1) pointed that
                        // cross down, so the ribbon was backface-culled and the terrain paint showed through.
                        // (l0,r0,r1,l1) is Cross(forward, right) = +Y. Vertices stay on the same surface.
                        // Four strips across: one flat quad let the ground come through where a flattened lot crowns the road.
                        const int Strips = 4; Vector3 pl0 = l0, pl1 = l1;
                        for (int q = 1; q <= Strips; q++)
                        {
                            float x = r.width * q / Strips, ux0 = r.width * (1f - (q - 1f) / Strips), ux1 = r.width - x;
                            Vector3 n0 = GL(p0 + perp * (hw - x)), n1 = GL(p1 + perp * (hw - x));
                            mb.Quad(WM.Asphalt, pl0, n0, n1, pl1, new Vector2(ux0, d0), new Vector2(ux1, d0), new Vector2(ux1, d1), new Vector2(ux0, d1));
                            pl0 = n0; pl1 = n1;
                        }
                        // edges (shoulder skirt so the ribbon never floats)
                        mb.Quad(WM.Asphalt, l0 + Vector3.down * 0.4f, l1 + Vector3.down * 0.4f, l1, l0, new Vector2(d0, 0), new Vector2(d1, 0), new Vector2(d1, 0.4f), new Vector2(d0, 0.4f));
                        mb.Quad(WM.Asphalt, r1 + Vector3.down * 0.4f, r0 + Vector3.down * 0.4f, r0, r1, new Vector2(d1, 0), new Vector2(d0, 0), new Vector2(d0, 0.4f), new Vector2(d1, 0.4f));
                        // dashed center line
                        if (r.width > 8f && Mathf.Repeat(d0, 6f) < 3f)
                        {
                            Vector3 c0 = GL(p0) + Vector3.up * 0.025f, c1 = GL(p1) + Vector3.up * 0.025f;
                            Vector3 pp = new Vector3(perp.x, 0, perp.y) * 0.07f;
                            lines.Quad(WM.LineYellow, c0 + pp, c0 - pp, c1 - pp, c1 + pp, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                        }
                        if (r.width > 8f)
                            foreach (float side in new[] { -1f, 1f })
                            {
                                Vector2 o = perp * (hw - 0.35f) * side;
                                Vector3 c0 = GL(p0 + o) + Vector3.up * 0.025f, c1 = GL(p1 + o) + Vector3.up * 0.025f;
                                Vector3 pp = new Vector3(perp.x, 0, perp.y) * 0.06f;
                                lines.Quad(WM.LineWhite, c0 + pp, c0 - pp, c1 - pp, c1 + pp, Vector2.zero, Vector2.right, Vector2.one, Vector2.up);
                            }
                        dist = d1;
                    }
                }
                var go = mb.BuildObject("Road_" + r.name, parent);
                var mc = go.AddComponent<MeshCollider>();
                mc.sharedMesh = go.GetComponent<MeshFilter>().sharedMesh;
                go.AddComponent<SurfaceTag>().surface = Surface.Asphalt;
                if (!lines.IsEmpty) lines.BuildObject("Lines_" + r.name, parent, false);
            }
        }

        static Vector3 G(Vector2 p) => new Vector3(p.x, WorldMap.RoadSurface(p.x, p.y) + 0.12f, p.y);

        void BuildBoundary()
        {
            var parent = root.NewChild("Boundary");
            float x0 = WorldMap.PlayMinX - 1f, x1 = WorldMap.PlayMaxX + 1f, z0 = WorldMap.PlayMinZ - 1f, z1 = WorldMap.PlayMaxZ + 1f;
            float cx = (x0 + x1) * 0.5f, cz = (z0 + z1) * 0.5f, sx = x1 - x0, sz = z1 - z0;
            void Wall(Vector3 c, Vector3 s) { var go = new GameObject("Wall"); go.transform.SetParent(parent, false); go.transform.position = c; go.AddComponent<BoxCollider>().size = s; go.layer = 1; }
            Wall(new Vector3(cx, 100, z1), new Vector3(sx, 300, 2));
            Wall(new Vector3(cx, 100, z0), new Vector3(sx, 300, 2));
            Wall(new Vector3(x1, 100, cz), new Vector3(2, 300, sz));
            Wall(new Vector3(x0, 100, cz), new Vector3(2, 300, sz));

            // diegetic roadblocks where the highway leaves the region
            Roadblock(parent, new Vector2(-382, -13), 90f, "ESTRADA INTERDITADA\nPONTE DO RIO CROW DESABADA");
            // the landslide east of Blackwood: closed until the state crews clear the Crow Pass (after chapter 2)
            Refs.eastRoadblock = Roadblock(parent, new Vector2(382, 27), -90f, "ESTRADA INTERDITADA\nDESLIZAMENTO DE TERRA");
            Roadblock(parent, new Vector2(1182, 41), -90f, "ESTRADA FECHADA\nOBRAS DO ESTADO — DESVIO PELA RODOVIA 41");
            Roadblock(parent, new Vector2(1158, -385), 200f, "PROPRIEDADE PARTICULAR\nPASSAGEM PROIBIDA");
        }

        GameObject Roadblock(Transform parent, Vector2 pos, float rot, string text)
        {
            var k = Props.Standalone("Roadblock", parent, pos, rot);
            var stripe = Mats.Named("stripe") ?? Mats.Register("stripe", Mats.Lit(new Color(0.85f, 0.55f, 0.1f), null, 1f, 0.3f));
            for (int i = -2; i <= 2; i++)
            {
                k.Box(stripe, new Vector3(i * 2.2f, 1f, 0), new Vector3(2f, 0.25f, 0.08f));
                k.Box(WM.Plank, new Vector3(i * 2.2f - 0.8f, 0.5f, 0), new Vector3(0.1f, 1f, 0.6f), false);
                k.Box(WM.Plank, new Vector3(i * 2.2f + 0.8f, 0.5f, 0), new Vector3(0.1f, 1f, 0.6f), false);
            }
            k.mb.Cylinder(WM.Log, new Vector3(-7f, 0.5f, 5f), 16f, 0.5f, 0.35f, 10, true, Quaternion.Euler(0, 0, -85f));
            k.Collider(new Vector3(1f, 0.5f, 5f), new Vector3(16f, 1f, 1f), Quaternion.identity, Surface.Wood);
            k.Finish();
            Props.SignText(k.root, k.World(new Vector3(0, 2.2f, -0.2f)), k.root.rotation, text, 4.2f, 1.2f, 28, new Color(0.1f, 0.08f, 0.05f), stripe);
            return k.root.gameObject;
        }

        // ------------------------------------------------------------------ lake

        void BuildLake()
        {
            var parent = root.NewChild("Lake");
            float level = WorldMap.LakeWaterLevel;
            var mb = new MeshBuilder();
            Vector3 c = new Vector3(WorldMap.Lake.x, level, WorldMap.Lake.y);
            int seg = 48; float r = 46f;
            for (int i = 0; i < seg; i++)
            {
                float a0 = i / (float)seg * Mathf.PI * 2f, a1 = (i + 1) / (float)seg * Mathf.PI * 2f;
                Vector3 p0 = c + new Vector3(Mathf.Cos(a0), 0, Mathf.Sin(a0)) * r, p1 = c + new Vector3(Mathf.Cos(a1), 0, Mathf.Sin(a1)) * r;
                mb.Triangle(WM.Water, c, p1, p0, false);
            }
            var w = mb.BuildObject("Water", parent, false);
            // dock
            Vector2 dockBase = WorldMap.Lake + new Vector2(-2f, -36f);
            var k = new Kit("Dock", parent, new Vector3(dockBase.x, level + 0.5f, dockBase.y), 0f);
            k.surface = Surface.Wood;
            k.Box(WM.Plank, new Vector3(0, 0, 6f), new Vector3(2.4f, 0.15f, 14f));
            for (int i = 0; i < 5; i++)
            {
                k.Box(WM.Log, new Vector3(-1.15f, -1f, i * 3.2f), new Vector3(0.2f, 2.4f, 0.2f), false);
                k.Box(WM.Log, new Vector3(1.15f, -1f, i * 3.2f), new Vector3(0.2f, 2.4f, 0.2f), false);
            }
            // rowboat
            k.mb.Box(WM.Plank, new Vector3(3f, -0.35f, 9f), new Vector3(1.2f, 0.4f, 3.2f), Quaternion.Euler(0, 12f, 3f));
            k.Finish();
            Props.Document(parent, k.World(new Vector3(0.3f, 0.08f, 12.5f)), 0f, "lake_note");
            Props.Medkit(parent, k.World(new Vector3(-0.6f, 0.08f, 11.5f)));
            Props.Bench(new Kit("LakeBench", parent, WorldMap.Ground(dockBase + new Vector2(4f, -5f)), 200f), Vector3.zero, 0f);
        }

        // ------------------------------------------------------------------ navmesh

        IEnumerator BuildNavMesh()
        {
            var sources = new List<NavMeshBuildSource>();
            var markups = new List<NavMeshBuildMarkup>();
            // the old county only: nobody walks the Vale do Cedro yet (its places keep spots ready for future people)
            var bounds = new Bounds(new Vector3((WorldMap.PlayMinX + WorldMap.PlayMaxX) * 0.5f, 60, (WorldMap.CoreMinZ + WorldMap.PlayMaxZ) * 0.5f),
                new Vector3(WorldMap.PlayMaxX - WorldMap.PlayMinX + 10f, 200f, WorldMap.PlayMaxZ - WorldMap.CoreMinZ + 10f));
            int mask = ~((1 << 1) | (1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << EnemyBase.EnemyLayer));
            NavMeshBuilder.CollectSources(root, mask, NavMeshCollectGeometry.PhysicsColliders, 0, markups, sources);
            sources.RemoveAll(s => s.component != null && s.component.GetComponent<Collider>() != null && s.component.GetComponent<Collider>().isTrigger);
            // nobody walks on roofs: they were islands of the mesh, and the nearest walkable spot to a man placed by a shop's wall was often up there
            foreach (var b in BuildingBuilder.Built)
            {
                var s = b.Key; var r = b.Value.root; if (r == null) continue; const float From = 1.9f; float top = s.h + s.upper + Mathf.Max(s.w, s.d) * 0.8f + 2f, front = s.porch ? s.porchDepth + 0.5f : 0.6f;
                sources.Add(new NavMeshBuildSource { shape = NavMeshBuildSourceShape.ModifierBox, area = 1, size = new Vector3(s.w + 1.6f, top - From, s.d + 0.8f + front), transform = Matrix4x4.TRS(r.TransformPoint(new Vector3(0f, (top + From) * 0.5f, (0.8f - front) * 0.5f)), r.rotation, Vector3.one) });
            }
            var settings = NavMesh.GetSettingsByID(0);
            settings.agentRadius = 0.35f;
            settings.agentHeight = 2f;
            settings.agentClimb = 0.5f;
            settings.agentSlope = 45f;
            settings.overrideVoxelSize = true;
            settings.voxelSize = 0.2f;
            settings.overrideTileSize = true;
            settings.tileSize = 256;
            navData = new NavMeshData(0);
            navInstance = NavMesh.AddNavMeshData(navData);
            var op = NavMeshBuilder.UpdateNavMeshDataAsync(navData, settings, sources, bounds);
            float t = 0f;
            while (!op.isDone && t < 90f) { t += Time.unscaledDeltaTime; yield return null; }
            EnemyBase.NavReady = true;
            Debug.Log("[World] NavMesh ready in " + t.ToString("0.0") + "s, sources: " + sources.Count);
        }

        void OnDestroy()
        {
            if (navInstance.valid) navInstance.Remove();
            EnemyBase.NavReady = false;
        }
    }
}
