using System;
using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.Rendering;

namespace TheLastCounty
{
    /// <summary>
    /// Puts the approved CC0 candidates (Assets/Game/Art/Candidates) and the Mint CC0 people
    /// (Assets/Game/Art/Incoming/Characters) into the playable county.
    ///
    /// Nothing existing is replaced. Every spot is checked the same way WorldDressing does it: solid ground,
    /// an empty volume above it (no building, door, prop, trigger or vehicle) and a margin from the road.
    /// A spot that fails is skipped and counted, so a model can never block a mission, a door or a road.
    /// Runs before the NavMesh bake, so the AI walks around the new colliders.
    ///
    /// The Mint models have no skeleton: they stand or sit still, as townsfolk waiting on a sidewalk.
    /// They have no dialogue and are not mission characters.
    /// </summary>
    public static class CountyScenery
    {
        const string C = "Assets/Game/Art/Candidates/";
        const string M = "Assets/Game/Art/Incoming/Characters/";

        // buildings and yard
        const string WaterTower = C + "Construcoes/oga_wooden_water_tower.glb";
        const string Warehouse = C + "Construcoes/oga_brick_warehouse.glb";
        const string Woodshed = C + "Construcoes/oga_old_wood_barn.glb";
        const string UtilityBox = C + "Construcoes/ph_utility_box_02/utility_box_02_1k.gltf";
        const string Drum = C + "Quintal/ph_Barrel_02/Barrel_02_1k.gltf";
        const string Crate1 = C + "Quintal/ph_wooden_crate_01/wooden_crate_01_1k.gltf";
        const string Crate2 = C + "Quintal/ph_wooden_crate_02/wooden_crate_02_1k.gltf";
        const string MarketCrate = C + "Quintal/oga_nobiax_crate_01.glb";
        const string Ladder = C + "Quintal/ph_ladder_sectioned_01/ladder_sectioned_01_1k.gltf";
        const string Spade = C + "Quintal/ph_rusted_spade_01/rusted_spade_01_1k.gltf";
        const string Sledge = C + "Quintal/ph_sledgehammer_01/sledgehammer_01_1k.gltf";
        // vegetation and ground
        const string Bush1 = C + "Vegetacao/oga_nobiax_bush_01.glb";
        const string Bush3 = C + "Vegetacao/oga_nobiax_bush_03.glb";
        const string Weeds3 = C + "Vegetacao/oga_nobiax_weeds_03.glb";
        const string Shrub3 = C + "Vegetacao/ph_shrub_03/shrub_03_1k.gltf";
        const string WeedPlant = C + "Vegetacao/ph_weed_plant_02/weed_plant_02_1k.gltf";
        const string Nettle = C + "Vegetacao/ph_nettle_plant/nettle_plant_1k.gltf";
        const string Dandelion = C + "Vegetacao/ph_dandelion_01/dandelion_01_1k.gltf";
        const string Branches = C + "Vegetacao/ph_dry_branches_medium_01/dry_branches_medium_01_1k.gltf";
        const string MossRocks = C + "Vegetacao/ph_rock_moss_set_02/rock_moss_set_02_1k.gltf";
        const string Stump = C + "Vegetacao/ph_tree_stump_02/tree_stump_02_1k.gltf";
        const string DeadTrunk = C + "Vegetacao/ph_dead_tree_trunk/dead_tree_trunk_1k.gltf";
        // people
        const string Butcher = M + "butcher-character.glb";
        const string Carpenter = M + "carpenter-character.glb";
        const string Farmer = M + "farmer-in-overalls.glb";
        const string FarmerWoman = M + "female-farmer-character.glb";
        const string GuardWoman = M + "female-security-guard.glb";
        const string OfficeWorker = M + "office-worker-character.glb";
        const string Warden = M + "prison-guard-character.glb";
        const string Guard = M + "security-guard-character.glb";
        const string Traveler = M + "traveler-with-suitcase.glb";

        /// <summary>Every file this class can place: the build catalog ships exactly these.</summary>
        public static string[] ModelPaths() => new[]
        {
            WaterTower, Warehouse, Woodshed, UtilityBox, Drum, Crate1, Crate2, MarketCrate, Ladder, Spade, Sledge,
            Bush1, Bush3, Weeds3, Shrub3, WeedPlant, Nettle, Dandelion, Branches, MossRocks, Stump, DeadTrunk,
        };

        /// <summary>
        /// The static Mint figures are no longer placed (Etapa 8): the townsfolk are animated MakeHuman people on routines
        /// (AshfordLife.Work). Set true only to look at the old figures again.
        /// </summary>
        public static bool PlaceStaticPeople = false;
        public static string[] PeoplePaths() => new[] { Butcher, Carpenter, Farmer, FarmerWoman, GuardWoman, OfficeWorker, Warden, Guard, Traveler };

        public const string RootName = "CountyScenery";
        public static bool Enabled = true;
        public static int Placed, Rejected, Missing;
        public static string LastReport = "";
        /// <summary>Where some placements ended up, for the smoke test's captures (label → position, facing).</summary>
        public static readonly List<KeyValuePair<string, Pose>> Showcase = new List<KeyValuePair<string, Pose>>();
        public static readonly List<Transform> People = new List<Transform>();
        /// <summary>Tests: every placed building and prop (not plants, ground cover or people), with its label.</summary>
        public static readonly List<KeyValuePair<string, Transform>> Pieces = new List<KeyValuePair<string, Transform>>();

        enum Kind { Building, Prop, Tool, Plant, Ground, Person }

        static Transform root;
        static StringBuilder report;
        static readonly Dictionary<string, GameObject> cache = new Dictionary<string, GameObject>();
        static readonly HashSet<string> missingPaths = new HashSet<string>();

        public static void Place(Transform world, StringBuilder outer)
        {
            Placed = Rejected = Missing = 0;
            Showcase.Clear(); People.Clear(); Pieces.Clear(); missingPaths.Clear();
            if (!Enabled || world == null) return;
            root = world.NewChild(RootName);
            report = new StringBuilder();
            Physics.SyncTransforms();
            var rng = new Rng(7177);
            try { Farms(rng); } catch (Exception e) { Fail("fazendas", e); }
            // Main Street sidewalks sit under shop awnings: those fixed spots skip the open-sky rule
            openSky = false;
            try { AshfordStreet(rng); } catch (Exception e) { Fail("Ashford", e); }
            openSky = true;
            try { Yards(rng); } catch (Exception e) { Fail("quintais", e); }
            try { Roadsides(rng); } catch (Exception e) { Fail("beira de estrada", e); }
            try { Woods(rng); } catch (Exception e) { Fail("mata", e); }
            foreach (var kv in cache) if (kv.Value != null) UnityEngine.Object.Destroy(kv.Value);
            cache.Clear();
            string line = "cenário CC0 colocados=" + Placed + " recusados=" + Rejected + " ausentes=" + Missing + " pessoas=" + People.Count;
            report.AppendLine(line);
            LastReport = report.ToString();
            outer?.AppendLine(line);
            Debug.Log("[Cenário]\n" + LastReport);
        }

        static void Fail(string what, Exception e)
        {
            report.AppendLine("FALHA " + what + ": " + e.Message);
            Debug.LogError("[Cenário] " + what + ": " + e);
        }

        // ------------------------------------------------------------------ places

        /// <summary>Hale farm: water tower at the field edge and a wood shed behind the barn. Ashford farms: the two farmers.</summary>
        static void Farms(Rng rng)
        {
            Ring(rng, "Caixa d'água (fazenda Hale)", WaterTower, null, Kind.Building, WorldMap.Farm, 30f, 52f, 7.5f, 16f, 3f, true, 24);
            Ring(rng, "Galpão de lenha (fazenda Hale)", Woodshed, null, Kind.Building, WorldMap.Barn, 14f, 30f, 3.6f, 4.4f, 2f, true, 24);
            if (PlaceStaticPeople) PersonAround(rng, "Fazendeiro (Ashford)", Farmer, WorldMap.AshFarmA, 6f, 18f);
            if (PlaceStaticPeople) PersonAround(rng, "Fazendeira (Ashford)", FarmerWoman, WorldMap.AshFarmB, 6f, 18f, Woman);
            Ring(rng, "Armazém de tijolo (Ashford)", Warehouse, null, Kind.Building, WorldMap.AshIndustrial, 30f, 80f, 14f, 9f, 3f, false, 40);
        }

        /// <summary>Main Street sidewalks (north row fronts at z 28.8, south row at 11.2), beside the doors, never in front of them.</summary>
        static void AshfordStreet(Rng rng)
        {
            if (PlaceStaticPeople) PersonAt(rng, "Guarda (delegacia)", Warden, new Vector2(856f, 27.4f), 180f);
            if (PlaceStaticPeople) PersonAt(rng, "Funcionário (Copper Kettle)", OfficeWorker, new Vector2(877.5f, 27.4f), 180f);
            if (PlaceStaticPeople) PersonAt(rng, "Carpinteiro (ferragens)", Carpenter, new Vector2(895.5f, 27.4f), 180f);
            if (PlaceStaticPeople) PersonAt(rng, "Açougueiro (mercado)", Butcher, new Vector2(915f, 27.4f), 180f);
            if (PlaceStaticPeople) PersonAt(rng, "Viajante (pensão)", Traveler, new Vector2(858f, 12.6f), 0f, Woman);
            if (PlaceStaticPeople) PersonAt(rng, "Segurança (cinema)", Guard, new Vector2(914f, 12.6f), 0f);
            if (PlaceStaticPeople) PersonAt(rng, "Segurança (fórum)", GuardWoman, new Vector2(936.5f, 12.6f), 0f, Woman);
            // produce crates outside the market, utility cabinets on the kerb
            for (int i = 0; i < 3; i++)
                Near(rng, "Caixa de feira", MarketCrate, null, Kind.Prop, new Vector2(905.5f + i * 0.7f, 27.0f), 0f, 0.6f, 0.3f, 0.3f, -1f, false);
            foreach (var p in new[] { new Vector2(842f, 25.4f), new Vector2(884f, 14.6f), new Vector2(944f, 25.4f), new Vector2(964f, 14.6f) })
                Near(rng, "Armário elétrico", UtilityBox, null, Kind.Prop, p, 0f, 1.2f, 0.5f, 1.2f, -1f, true, p.y > 20f ? 180f : 0f);
        }

        /// <summary>Gas stations, Gus's garage, the farms and Silas's cabin: drums, crates, a ladder and tools lying in the yard.</summary>
        static void Yards(Rng rng)
        {
            var spots = new[]
            {
                (WorldMap.GasStation, 8f, 22f), (WorldMap.AshGas, 8f, 20f), (WorldMap.AshGarage, 6f, 18f),
                (WorldMap.Farm + new Vector2(6f, 4f), 4f, 18f), (WorldMap.AshFarmA, 6f, 20f), (WorldMap.AshFarmB, 6f, 20f),
            };
            foreach (var (c, r0, r1) in spots)
            {
                for (int i = 0; i < 2; i++) Near(rng, "Tambor plástico", Drum, null, Kind.Prop, c, r0, r1, 0.35f, 1f, 0.6f, true);
                Near(rng, "Caixote", rng.Chance(0.5f) ? Crate1 : Crate2, null, Kind.Prop, c, r0, r1, 0.7f, 0.6f, 0.6f, true);
            }
            Near(rng, "Escada deitada", Ladder, "ladder_section_01", Kind.Tool, WorldMap.Barn, 8f, 14f, 1.2f, 0.3f, 0.6f, false);
            Near(rng, "Escada deitada", Ladder, "ladder_section_02", Kind.Tool, WorldMap.AshGarage, 5f, 14f, 1.2f, 0.3f, 0.6f, false);
            Near(rng, "Pá enferrujada", Spade, null, Kind.Tool, WorldMap.Farm + new Vector2(6f, 4f), 3f, 14f, 0.6f, 0.2f, 0.6f, false);
            Near(rng, "Marreta", Sledge, null, Kind.Tool, WorldMap.Farm + new Vector2(6f, 4f), 3f, 14f, 0.6f, 0.2f, 0.6f, false);
            Near(rng, "Pá enferrujada", Spade, null, Kind.Tool, WorldMap.Cabin, 4f, 9f, 0.6f, 0.2f, 0.6f, false);
            Near(rng, "Marreta", Sledge, null, Kind.Tool, WorldMap.AshFarmA, 5f, 14f, 0.6f, 0.2f, 0.6f, false);
        }

        /// <summary>Bushes, tall weeds, nettles and dandelions along the county roads, outside towns and mission sites.</summary>
        static void Roadsides(Rng rng)
        {
            var plants = new (string path, string node, float radius, float height, float scale)[]
            {
                (Bush1, null, 0.7f, 1.6f, 1f), (Bush3, null, 0.5f, 1f, 1f), (Weeds3, null, 0.3f, 1.3f, 1f),
                (Shrub3, "shrub_03_a", 0.6f, 0.9f, 1.4f), (Shrub3, "shrub_03_b", 0.6f, 0.9f, 1.4f), (Shrub3, "shrub_03_c", 0.5f, 0.8f, 1.4f),
                (WeedPlant, "weed_plant_02_a_LOD0", 0.3f, 0.6f, 1.2f), (WeedPlant, "weed_plant_02_c_LOD0", 0.3f, 0.6f, 1.2f),
                (Nettle, "nettle_plant_tall_a_LOD0", 0.3f, 1f, 1f), (Nettle, "nettle_plant_medium_a_LOD0", 0.3f, 0.7f, 1f),
                (Dandelion, "dandelion_01_c_LOD0", 0.2f, 0.4f, 1f), (Dandelion, "dandelion_01_d_LOD0", 0.2f, 0.4f, 1f),
            };
            int made = 0;
            foreach (var road in WorldMap.Roads)
            {
                for (int i = 0; i < road.pts.Length - 1; i++)
                {
                    Vector2 a = road.pts[i], b = road.pts[i + 1];
                    float len = Vector2.Distance(a, b);
                    Vector2 dir = (b - a) / Mathf.Max(len, 0.01f), side = new Vector2(-dir.y, dir.x);
                    for (float t = 4f; t < len - 4f; t += 11f)
                    {
                        if (!rng.Chance(0.4f)) continue;
                        float s = rng.Chance(0.5f) ? 1f : -1f;
                        var p = a + dir * (t + rng.Range(-3f, 3f)) + side * s * (road.width * 0.5f + rng.Range(1.6f, 4.5f));
                        if (!WorldMap.InsideBounds(new Vector3(p.x, 0f, p.y)) || WorldMap.ZoneInfluence(p, 4f) > 0.05f) continue;
                        var pl = plants[rng.Range(0, plants.Length)];
                        if (Put("Beira de estrada", pl.path, pl.node, Kind.Plant, p, rng.Range(0f, 360f), pl.radius * pl.scale, pl.height * pl.scale, 0.9f, false, pl.scale)) made++;
                    }
                }
            }
            report.AppendLine("beira de estrada: " + made + " plantas");
        }

        /// <summary>Forest floor: mossy rocks, dry branches, stumps and a few fallen trunks, in Blackwood and in Ashford's woods.</summary>
        static void Woods(Rng rng)
        {
            int rocks = 0, branches = 0, stumps = 0, trunks = 0;
            string[] rockNodes = { "rock_moss_set_02_rock07", "rock_moss_set_02_rock08", "rock_moss_set_02_rock09", "rock_moss_set_02_rock10", "rock_moss_set_02_rock11", "rock_moss_set_02_rock12", "rock_moss_set_02_rock13" };
            string[] branchNodes = { "dry_branches_medium_01_a", "dry_branches_medium_01_b", "dry_branches_medium_01_c" };
            for (int t = 0; t < 6000 && (rocks < 28 || branches < 30 || stumps < 8 || trunks < 3); t++)
            {
                var p = new Vector2(rng.Range(WorldMap.PlayMinX + 10f, WorldMap.PlayMaxX - 10f), rng.Range(WorldMap.CoreMinZ + 10f, WorldMap.PlayMaxZ - 10f));
                if (WorldMap.ForestDensity(p.x, p.y) < 0.45f || WorldMap.ZoneInfluence(p, 8f) > 0.05f) continue;
                float r = rng.Value;
                if (r < 0.35f && rocks < 28) { if (Put("Pedra com musgo", MossRocks, rng.Pick(rockNodes), Kind.Ground, p, rng.Range(0f, 360f), 0.8f, 0.8f, 1.5f, true, rng.Range(0.8f, 1.4f), 0.08f)) rocks++; }
                else if (r < 0.7f && branches < 30) { if (Put("Galhos secos", Branches, rng.Pick(branchNodes), Kind.Plant, p, rng.Range(0f, 360f), 0.7f, 0.4f, 1.5f, false, 1f)) branches++; }
                else if (r < 0.9f && stumps < 8) { if (Put("Toco", Stump, null, Kind.Ground, p, rng.Range(0f, 360f), 0.8f, 0.7f, 2f, true, 1f, 0.05f)) stumps++; }
                else if (trunks < 3) { if (Put("Tronco caído", DeadTrunk, null, Kind.Ground, p, rng.Range(0f, 360f), 1.7f, 0.6f, 2f, true, 1f, 0.05f)) trunks++; }
            }
            report.AppendLine("mata: " + rocks + " pedras, " + branches + " galhos, " + stumps + " tocos, " + trunks + " troncos");
        }

        // ------------------------------------------------------------------ placement

        static bool Ring(Rng rng, string label, string path, string node, Kind kind, Vector2 c, float r0, float r1, float radius, float height,
            float roadMargin, bool show, int tries)
        {
            for (int t = 0; t < tries; t++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f), d = rng.Range(r0, r1);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                float yaw = Mathf.Atan2(c.x - p.x, c.y - p.y) * Mathf.Rad2Deg;   // faces the yard it belongs to
                if (Put(label, path, node, kind, p, yaw, radius, height, roadMargin, true, 1f, 0f, show)) return true;
            }
            report.AppendLine("sem lugar livre: " + label);
            return false;
        }

        static bool Near(Rng rng, string label, string path, string node, Kind kind, Vector2 c, float r0, float r1, float radius, float height,
            float roadMargin, bool collide, float yaw = -1f)
        {
            for (int t = 0; t < 10; t++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f), d = rng.Range(r0, r1);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (Put(label, path, node, kind, p, yaw >= 0f ? yaw : rng.Range(0f, 360f), radius, height, roadMargin, collide)) return true;
            }
            return false;
        }

        /// <summary>A Mint person within a few metres of a spot, facing the given way (or the nearest road).</summary>
        // The Mint figures all come at ~1.9 m (their catalogue says they are not to scale): each is resized to a real
        // adult height. Man is the reference (scale 1 = 1.78 m); women stand at 1.66 m.
        const float ManHeight = 1.78f, Woman = 1.66f / ManHeight;

        static void PersonAt(Rng rng, string label, string path, Vector2 c, float yaw, float size = 1f)
        {
            for (int t = 0; t < 12; t++)
            {
                var p = c + (t == 0 ? Vector2.zero : new Vector2(rng.Range(-2.5f, 2.5f), rng.Range(-0.8f, 0.8f)));
                if (Put(label, path, null, Kind.Person, p, yaw, 0.35f, 1.85f, -1f, true, size, 0f, true)) return;
            }
            report.AppendLine("sem lugar livre: " + label);
        }

        static void PersonAround(Rng rng, string label, string path, Vector2 c, float r0, float r1, float size = 1f)
        {
            for (int t = 0; t < 16; t++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f), d = rng.Range(r0, r1);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                float yaw = Mathf.Atan2(c.x - p.x, c.y - p.y) * Mathf.Rad2Deg + rng.Range(-40f, 40f);
                if (Put(label, path, null, Kind.Person, p, yaw, 0.35f, 1.85f, 1f, true, size, 0f, true)) return;
            }
            report.AppendLine("sem lugar livre: " + label);
        }

        /// <summary>Same test as WorldDressing.Spot: standable ground and nothing in the volume above it.</summary>
        static bool openSky = true;

        static bool Spot(Vector2 p, float radius, float height, float roadMargin, out Vector3 at)
        {
            at = Vector3.zero;
            if (roadMargin >= 0f && WorldMap.NearestRoad(p, out _) < radius + roadMargin) return false;
            Vector3 g = WorldMap.Ground(p);
            if (!Physics.Raycast(g + Vector3.up * 1.4f, Vector3.down, out var hit, 4f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.8f) return false;
            at = hit.point;
            var c = at + Vector3.up * (0.1f + height * 0.5f);
            foreach (var h in Physics.OverlapBox(c, new Vector3(radius, height * 0.5f, radius), Quaternion.identity, ~0, QueryTriggerInteraction.Collide))
            {
                if (h is TerrainCollider) continue;
                if (h.bounds.max.y <= at.y + 0.12f) continue;   // the surface we stand on
                return false;
            }
            // outdoors only: open sky above (a house's empty room would otherwise pass the checks above)
            if (openSky)
            foreach (var h in Physics.RaycastAll(at + Vector3.up * (height + 0.2f), Vector3.up, 25f, ~0, QueryTriggerInteraction.Ignore))
                if (!(h.collider is TerrainCollider)) return false;
            if (radius > 2f)
            {
                // big footprints: the ground must be roughly level under the whole base
                float lo = at.y, hi = at.y;
                for (int i = 0; i < 8; i++)
                {
                    float a = i * Mathf.PI * 0.25f;
                    float y = WorldMap.GroundHeight(p.x + Mathf.Cos(a) * radius, p.y + Mathf.Sin(a) * radius);
                    lo = Mathf.Min(lo, y); hi = Mathf.Max(hi, y);
                }
                if (hi - lo > Mathf.Max(1.2f, radius * 0.12f)) return false;
                at.y = lo + (at.y - lo) * 0.35f;   // sink the base a little on the high side instead of floating on the low side
            }
            return true;
        }

        static bool Put(string label, string path, string node, Kind kind, Vector2 p, float yaw, float radius, float height,
            float roadMargin, bool collide, float scale = 1f, float sink = 0f, bool show = false)
        {
            if (!Spot(p, radius, height, roadMargin, out var at)) { Rejected++; return false; }
            var go = Make(path, node, kind, scale, collide);
            if (go == null) return false;
            var t = go.transform;
            t.SetParent(root, true);
            // bottom-centre of the model on the spot, turned to the requested heading
            var lb = (Bounds)go.GetComponent<SceneryInfo>().local;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            t.rotation = rot;
            t.position = at + Vector3.down * sink - rot * new Vector3(lb.center.x, lb.min.y, lb.center.z);
            Physics.SyncTransforms();
            Placed++;
            if (kind == Kind.Person)
            {
                People.Add(t);
                go.AddComponent<StillPerson>();
            }
            if (kind != Kind.Plant && kind != Kind.Ground && kind != Kind.Person) Pieces.Add(new KeyValuePair<string, Transform>(label, t));
            if (show) Showcase.Add(new KeyValuePair<string, Pose>(label, new Pose(at, rot)));
            if (kind != Kind.Plant && kind != Kind.Ground)
                report.AppendLine(label + " em (" + at.x.ToString("0.0") + ", " + at.z.ToString("0.0") + ") tris=" + ExternalFirearm.Tris(go));
            return true;
        }

        /// <summary>
        /// A ready copy of the model (or of one named variant node of a kit), materials fixed for URP, its local box measured,
        /// a collider fitted, shadows and culling set by kind. Returns null when this build does not have the file.
        /// </summary>
        static GameObject Make(string path, string node, Kind kind, float scale, bool collide)
        {
            string key = path + "|" + node + "|" + scale.ToString("0.00");
            if (!cache.TryGetValue(key, out var tpl))
            {
                tpl = Template(path, node, kind, scale);
                cache[key] = tpl;
                if (tpl == null && missingPaths.Add(path))
                {
                    Missing++;
                    report.AppendLine("não entrou nesta build: " + path + (node != null ? " [" + node + "]" : ""));
                }
            }
            if (tpl == null) return null;
            var go = UnityEngine.Object.Instantiate(tpl);
            go.name = tpl.name;
            go.SetActive(true);
            if (collide)
            {
                var lb = (Bounds)go.GetComponent<SceneryInfo>().local;
                var box = go.AddComponent<BoxCollider>();
                // people and plants get a slimmer body than their full box (arms, leaves)
                float shrink = kind == Kind.Person ? 0.55f : kind == Kind.Building ? 0.96f : 0.9f;
                box.center = lb.center;
                box.size = new Vector3(lb.size.x * shrink, lb.size.y, lb.size.z * shrink);
                if (kind == Kind.Person) go.layer = 0;
            }
            return go;
        }

        static GameObject Template(string path, string node, Kind kind, float scale)
        {
            var src = ExternalAssets.LoadModel(path);
            if (src == null) return null;
            var inst = UnityEngine.Object.Instantiate(src);
            // keep the file's own root rotation: a single-node glTF root can carry its axis fix (the water tower's root
            // turns Z-up into Y-up; resetting it laid the tower on its side)
            inst.transform.position = Vector3.zero;
            Transform part = inst.transform;
            if (node != null)
            {
                part = FindDeep(inst.transform, node);
                if (part == null) { UnityEngine.Object.Destroy(inst); return null; }
            }
            var holder = new GameObject(System.IO.Path.GetFileNameWithoutExtension(path) + (node != null ? "_" + node : ""));
            var model = new GameObject("Model");
            model.transform.SetParent(holder.transform, false);
            part.SetParent(model.transform, true);
            if (part != inst.transform) UnityEngine.Object.Destroy(inst);
            part.localPosition = part.localPosition - new Vector3(part.position.x, 0f, part.position.z);
            if (kind == Kind.Tool) model.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);   // tools and ladders lie on the ground
            model.transform.localScale = Vector3.one * scale;
            foreach (var c in holder.GetComponentsInChildren<Collider>(true)) UnityEngine.Object.Destroy(c);
            foreach (var c in holder.GetComponentsInChildren<Camera>(true)) UnityEngine.Object.Destroy(c);
            foreach (var l in holder.GetComponentsInChildren<Light>(true)) UnityEngine.Object.Destroy(l);
            foreach (var a in holder.GetComponentsInChildren<Animator>(true)) a.enabled = false;
            FixMaterials(holder, kind == Kind.Plant);
            var b = BoundsOf(holder);
            if (kind == Kind.Person && b.size.y > 0.01f)
            {
                // people: real adult height (scale is the size relative to a 1.78 m man)
                model.transform.localScale *= ManHeight * scale / b.size.y;
                b = BoundsOf(holder);
            }
            if (b.size.y < 0.02f || b.size.y > 40f || Mathf.Max(b.size.x, b.size.z) > 80f)
            {
                Debug.LogWarning("[Cenário] tamanho fora do esperado, ignorado: " + path + " " + b.size);
                UnityEngine.Object.Destroy(holder);
                return null;
            }
            holder.AddComponent<SceneryInfo>().local = b;
            foreach (var r in holder.GetComponentsInChildren<Renderer>(true))
            {
                bool small = kind == Kind.Plant || (kind == Kind.Ground && b.size.y < 0.6f) || kind == Kind.Tool;
                r.shadowCastingMode = small && b.size.y < 0.9f ? ShadowCastingMode.Off : ShadowCastingMode.On;
            }
            if (kind != Kind.Building)
            {
                // small things are drawn only while they are big enough on screen to matter
                var lod = holder.AddComponent<LODGroup>();
                float cull = kind == Kind.Person ? 0.012f : kind == Kind.Plant ? 0.025f : 0.015f;
                lod.SetLODs(new[] { new LOD(cull, holder.GetComponentsInChildren<Renderer>(true)) });
                lod.RecalculateBounds();
            }
            holder.SetActive(false);
            return holder;
        }

        /// <summary>glTF materials become URP/Lit with their colour and normal maps; plant cards become alpha-tested and two-sided.</summary>
        static void FixMaterials(GameObject go, bool foliage)
        {
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) return;
            var made = new Dictionary<Material, Material>();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                var mats = r.sharedMaterials;
                for (int i = 0; i < mats.Length; i++)
                {
                    var src = mats[i];
                    if (src == null) { mats[i] = new Material(shader) { name = "Sem material" }; continue; }
                    if (made.TryGetValue(src, out var done)) { mats[i] = done; continue; }
                    Texture albedo = null, normal = null;
                    Color tint = Color.white;
                    foreach (var n in src.GetTexturePropertyNames())
                    {
                        var t = src.GetTexture(n);
                        if (t == null) continue;
                        string l = n.ToLowerInvariant();
                        if (normal == null && (l.Contains("normal") || l.Contains("bump"))) normal = t;
                        else if (albedo == null && (l.Contains("basecolor") || l.Contains("basemap") || l.Contains("maintex") || l.Contains("albedo") || l.Contains("diffuse"))) albedo = t;
                    }
                    if (src.HasProperty("baseColorFactor")) tint = src.GetColor("baseColorFactor");
                    else if (src.HasProperty("_BaseColor")) tint = src.GetColor("_BaseColor");
                    var m = new Material(shader) { name = src.name + "_URP" };
                    if (albedo != null) m.SetTexture("_BaseMap", albedo);
                    m.SetColor("_BaseColor", new Color(tint.r, tint.g, tint.b, 1f));
                    if (normal != null) { m.SetTexture("_BumpMap", normal); m.EnableKeyword("_NORMALMAP"); }
                    m.SetFloat("_Metallic", 0f);
                    m.SetFloat("_Smoothness", foliage ? 0.08f : 0.22f);
                    if (foliage)
                    {
                        m.SetFloat("_AlphaClip", 1f);
                        m.SetFloat("_Cutoff", 0.4f);
                        m.SetFloat("_Cull", 0f);
                        m.EnableKeyword("_ALPHATEST_ON");
                        m.SetOverrideTag("RenderType", "TransparentCutout");
                        m.renderQueue = (int)RenderQueue.AlphaTest;
                    }
                    m.enableInstancing = true;
                    made[src] = m;
                    mats[i] = m;
                }
                r.sharedMaterials = mats;
            }
        }

        static Transform FindDeep(Transform t, string name)
        {
            if (string.Equals(t.name, name, StringComparison.OrdinalIgnoreCase)) return t;
            for (int i = 0; i < t.childCount; i++)
            {
                var f = FindDeep(t.GetChild(i), name);
                if (f != null) return f;
            }
            return null;
        }

        static Bounds BoundsOf(GameObject go)
        {
            bool any = false;
            var b = new Bounds(go.transform.position, Vector3.zero);
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return b;
        }
    }

    /// <summary>The placed model's box in its own space (measured once on the template).</summary>
    public class SceneryInfo : MonoBehaviour
    {
        public SerializableBounds local;
    }

    [Serializable]
    public struct SerializableBounds
    {
        public Vector3 center, size;
        public static implicit operator Bounds(SerializableBounds s) => new Bounds(s.center, s.size);
        public static implicit operator SerializableBounds(Bounds b) => new SerializableBounds { center = b.center, size = b.size };
    }

    /// <summary>
    /// A Mint person has no skeleton: a slow weight shift (under half a degree) keeps them from reading as a statue.
    /// Only while the player is near enough to notice.
    /// </summary>
    public class StillPerson : MonoBehaviour
    {
        Quaternion baseRot;
        float phase, speed;

        void Start()
        {
            baseRot = transform.rotation;
            phase = UnityEngine.Random.value * 10f;
            speed = UnityEngine.Random.Range(0.18f, 0.26f);
        }

        void Update()
        {
            var cam = Camera.main;
            if (cam == null || (cam.transform.position - transform.position).sqrMagnitude > 40f * 40f) return;
            float t = Time.time * speed * Mathf.PI * 2f + phase;
            transform.rotation = baseRot * Quaternion.Euler(Mathf.Sin(t * 0.5f) * 0.25f, Mathf.Sin(t * 0.37f) * 0.8f, Mathf.Sin(t) * 0.4f);
        }
    }
}
