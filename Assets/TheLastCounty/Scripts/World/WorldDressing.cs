using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Dresses the county with the real 3D models (Resources/PH): street furniture in Blackwood,
    /// garage clutter at the gas station, farm tools, the cabin camp, lake picnic area and
    /// natural detail (rocks, stumps, fallen trunks, ferns, shrubs) in the woods.
    /// Every placement is collision-checked, so nothing blocks doors, roads or interactables.
    /// </summary>
    public static class WorldDressing
    {
        static Transform root;
        static int placed, rejected;

        public static void Build(Transform parent)
        {
            if (!PH.Has("barrel")) { Debug.Log("[Dressing] modelos reais indisponíveis — pulando"); return; }
            root = parent.NewChild("Dressing");
            placed = rejected = 0;
            Physics.SyncTransforms();
            var rng = new Rng(9091);
            Town(rng);
            GasStation(rng);
            Farm(rng);
            Cabin(rng);
            Lake(rng);
            Wilderness(rng);
            Debug.Log("[Dressing] " + placed + " modelos colocados, " + rejected + " posições recusadas (colisão/estrada)");
        }

        /// <summary>Finds the surface under p (terrain, sidewalk, porch) and checks the volume above is empty.</summary>
        static bool Spot(Vector2 p, float radius, float height, float roadMargin, out Vector3 at)
        {
            at = Vector3.zero;
            if (roadMargin >= 0f && WorldMap.NearestRoad(p, out _) < radius + roadMargin) return false;
            Vector3 g = WorldMap.Ground(p);
            if (!Physics.Raycast(g + Vector3.up * 2.4f, Vector3.down, out var hit, 6f, ~0, QueryTriggerInteraction.Ignore)) return false;
            if (hit.normal.y < 0.82f) return false;
            at = hit.point;
            var c = at + Vector3.up * (0.08f + height * 0.5f);
            var hits = Physics.OverlapBox(c, new Vector3(radius, height * 0.5f, radius), Quaternion.identity, ~0, QueryTriggerInteraction.Collide);
            foreach (var h in hits)
            {
                if (h is TerrainCollider) continue;
                if (h.transform.IsChildOf(root)) return false;
                if (h.bounds.max.y <= at.y + 0.1f) continue; // the surface we stand on
                return false;
            }
            return true;
        }

        static bool Put(string name, Vector2 p, float rot, float radius, float height, float scale = 1f, string part = null,
            bool collide = true, Surface s = Surface.Wood, float roadMargin = 0.6f, float sink = 0f)
        {
            if (!Spot(p, radius * scale, height * scale, roadMargin, out var at)) { rejected++; return false; }
            var go = PH.Spawn(name, root, Vector3.zero, 0f, scale, part, collide, s);
            if (go == null) return false;
            go.transform.position = at + Vector3.down * sink;
            go.transform.rotation = Quaternion.Euler(0, rot, 0);
            Physics.SyncTransforms();
            placed++;
            return true;
        }

        /// <summary>Tries several random spots in a ring around a centre.</summary>
        static bool Near(Rng rng, string name, Vector2 c, float r0, float r1, float radius, float height, float scale = 1f, string part = null,
            bool collide = true, Surface s = Surface.Wood, float roadMargin = 0.6f, int tries = 10)
        {
            for (int t = 0; t < tries; t++)
            {
                float a = rng.Range(0f, Mathf.PI * 2f), d = rng.Range(r0, r1);
                var p = c + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                if (Put(name, p, rng.Range(0f, 360f), radius, height, scale, part, collide, s, roadMargin)) return true;
            }
            return false;
        }

        // ------------------------------------------------------------------ Blackwood

        static void Town(Rng rng)
        {
            // fire hydrants and utility boxes along the sidewalks (sidewalk band z = ±5..8.2)
            float[] hx = { -78f, -52f, -20f, 8f, 34f, 62f, 84f };
            for (int i = 0; i < hx.Length; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Put("hydrant", new Vector2(hx[i], side * 5.55f), side > 0 ? 180f : 0f, 0.2f, 0.8f, 1f, null, true, Surface.Metal, -1f);
            }
            float[] ux = { -64f, -6f, 26f, 72f };
            foreach (float x in ux) Put("utilitybox", new Vector2(x, x > 0 ? -7.9f : 7.9f), x > 0 ? 0f : 180f, 0.3f, 1.1f, 1f, null, true, Surface.Metal, -1f);
            float[] tx = { -44f, 2f, 46f };
            foreach (float x in tx) Put("trashcan", new Vector2(x, x > 10f ? 5.6f : -5.6f), rng.Range(0f, 360f), 0.4f, 0.9f, 1f, null, true, Surface.Metal, -1f);
            // daytime life: chalkboard menus and café tables in front of the bar and the store
            Put("chalkboard", WorldMap.Bar + new Vector2(2.5f, 7.2f), 170f, 0.5f, 1.5f, 1f, null, true, Surface.Wood, -1f);
            Put("chalkboard", new Vector2(-17.5f, 9.8f), 20f, 0.5f, 1.5f, 1f, null, true, Surface.Wood, -1f);
            Put("picnic", WorldMap.Bar + new Vector2(-12f, -12f), 15f, 1.3f, 0.8f);
            Put("picnic", WorldMap.Church + new Vector2(-24f, -6f), 80f, 1.3f, 0.8f);
            Put("picnic", WorldMap.Church + new Vector2(24f, -2f), 100f, 1.3f, 0.8f);
            // backyards
            for (int i = 0; i < 14; i++)
            {
                string n = rng.Pick(new[] { "barrel", "barrel3", "crate", "box", "tyre", "wateringcan", "bucket", "ladder", "propane" });
                float side = rng.Chance(0.5f) ? 1f : -1f;
                var p = new Vector2(rng.Range(-85f, 85f), side * rng.Range(20f, 34f));
                Put(n, p, rng.Range(0f, 360f), 0.5f, 1.2f, 1f, null, true, Surface.Wood);
            }
            Near(rng, "coveredcar", WorldMap.Sheriff + new Vector2(-16f, 18f), 0f, 8f, 2.3f, 1.5f, 1f, null, true, Surface.Metal);
        }

        // ------------------------------------------------------------------ Petro 9

        static void GasStation(Rng rng)
        {
            var c = WorldMap.GasStation;
            string[] junk = { "tyre", "tyre", "rim", "jerrycan", "propane", "oiltin", "barrel", "barrel3", "toolchest", "box", "handtruck" };
            Near(rng, "toolcart", c, 10f, 18f, 0.7f, 1f, 1f, null, true, Surface.Metal);
            Near(rng, "generator", c, 10f, 18f, 0.5f, 0.6f, 1f, null, true, Surface.Metal);
            Near(rng, "coveredcar", c, 14f, 26f, 2.3f, 1.5f, 1f, null, true, Surface.Metal);
            for (int i = 0; i < 16; i++) Near(rng, rng.Pick(junk), c, 7f, 24f, 0.45f, 0.9f, 1f, null, true, Surface.Metal);
            for (int i = 0; i < 6; i++) Near(rng, "tyre", c + new Vector2(12f, -10f), 0f, 4f, 0.32f, 0.6f, 1f, null, true, Surface.Wood);
        }

        // ------------------------------------------------------------------ Hale farm

        static void Farm(Rng rng)
        {
            Vector2 yard = WorldMap.Farm + new Vector2(6f, 4f);
            string[] tools = { "bucket", "bucket", "wateringcan", "basket", "crate", "crate2", "axe", "barrel", "box" };
            for (int i = 0; i < 14; i++) Near(rng, rng.Pick(tools), yard, 3f, 16f, 0.45f, 0.9f);
            Near(rng, "ladder", WorldMap.Barn, 9f, 13f, 0.6f, 1.4f);
            Near(rng, "handtruck", WorldMap.Barn, 9f, 14f, 0.45f, 1.4f, 1f, null, true, Surface.Metal);
            Near(rng, "coveredcar", WorldMap.Barn + new Vector2(14f, 0f), 0f, 8f, 2.3f, 1.5f, 1f, null, true, Surface.Metal);
            Near(rng, "picnic", WorldMap.Farmhouse, 9f, 14f, 1.3f, 0.8f);
            Near(rng, "rocking", WorldMap.Farmhouse + new Vector2(0, -12f), 0f, 4f, 0.45f, 1f);
            for (int i = 0; i < 8; i++) Near(rng, "stump", WorldMap.Farm, 40f, 70f, 0.8f, 0.6f, rng.Range(0.7f, 1.1f), null, true, Surface.Wood, 1f);
        }

        // ------------------------------------------------------------------ Silas Crane's cabin

        static void Cabin(Rng rng)
        {
            var c = WorldMap.Cabin;
            Near(rng, "firepit", c, 7f, 10f, 0.8f, 0.4f, 1f, null, true, Surface.Dirt);
            Near(rng, "stump", c, 6f, 11f, 0.8f, 0.6f, 0.7f);
            Near(rng, "axe", c, 5f, 9f, 0.2f, 0.7f, 1f, null, false);
            Near(rng, "lantern", c, 4f, 8f, 0.2f, 0.6f, 1f, null, false);
            Near(rng, "bucket", c, 4f, 8f, 0.25f, 0.6f);
            for (int i = 0; i < 5; i++) Near(rng, "crate", c, 5f, 12f, 0.5f, 0.5f);
            for (int i = 0; i < 4; i++) Near(rng, "deadtrunk", c, 12f, 22f, 2.2f, 1.1f, rng.Range(0.8f, 1.1f), null, true, Surface.Wood, 1f);
        }

        // ------------------------------------------------------------------ Lake

        static void Lake(Rng rng)
        {
            var c = WorldMap.Lake;
            for (int i = 0; i < 2; i++) Near(rng, "picnic", c + new Vector2(-18f, -50f), 0f, 10f, 1.3f, 0.8f);
            Near(rng, "firepit", c + new Vector2(-12f, -54f), 0f, 6f, 0.8f, 0.4f, 1f, null, true, Surface.Dirt);
            for (int i = 0; i < 10; i++) Near(rng, "rock", c, 50f, 64f, 1.2f, 1.2f, rng.Range(0.35f, 0.7f), PH.PartName("rock", i), true, Surface.Concrete, 1f);
        }

        // ------------------------------------------------------------------ woods & countryside

        static void Wilderness(Rng rng)
        {
            int rocks = 0, boulders = 0, stumps = 0, trunks = 0, ferns = 0, shrubs = 0;
            for (int t = 0; t < 9000; t++)
            {
                var p = new Vector2(rng.Range(-380f, 380f), rng.Range(-380f, 380f));
                float dens = WorldMap.ForestDensity(p.x, p.y);
                if (WorldMap.ZoneInfluence(p, 6f) > 0.05f) continue;
                float r = rng.Value;
                if (dens > 0.45f)
                {
                    if (r < 0.40f && ferns < 560) { if (Put("fern", p, rng.Range(0f, 360f), 0.35f, 0.4f, rng.Range(0.9f, 1.5f), PH.PartName("fern", t), false, Surface.Grass, 1f, 0.02f)) ferns++; }
                    else if (r < 0.55f && shrubs < 170) { if (Put("shrub", p, rng.Range(0f, 360f), 0.6f, 1.2f, rng.Range(0.8f, 1.2f), PH.PartName("shrub", t), false, Surface.Grass, 1.5f, 0.05f)) shrubs++; }
                    else if (r < 0.68f && rocks < 160) { if (Put("rock", p, rng.Range(0f, 360f), 1f, 1f, rng.Range(0.3f, 0.8f), PH.PartName("rock", t), true, Surface.Concrete, 1.5f, 0.15f)) rocks++; }
                    else if (r < 0.76f && stumps < 70) { if (Put("stump", p, rng.Range(0f, 360f), 0.8f, 0.6f, rng.Range(0.6f, 1f), null, true, Surface.Wood, 1.5f, 0.05f)) stumps++; }
                    else if (r < 0.83f && trunks < 55) { if (Put("deadtrunk", p, rng.Range(0f, 360f), 2.1f, 1f, rng.Range(0.8f, 1.2f), null, true, Surface.Wood, 2f, 0.1f)) trunks++; }
                    else if (r < 0.88f && boulders < 50) { if (Put("boulder", p, rng.Range(0f, 360f), 1f, 1f, rng.Range(0.8f, 1.6f), null, true, Surface.Concrete, 2f, 0.2f)) boulders++; }
                }
                else if (dens >= 0.2f)
                {
                    // forest edge: undergrowth thickens before the trees start
                    if (r < 0.22f && ferns < 560) { if (Put("fern", p, rng.Range(0f, 360f), 0.35f, 0.4f, rng.Range(0.8f, 1.3f), PH.PartName("fern", t), false, Surface.Grass, 1f, 0.02f)) ferns++; }
                    else if (r < 0.34f && shrubs < 170) { if (Put("shrub", p, rng.Range(0f, 360f), 0.6f, 1.2f, rng.Range(0.7f, 1.1f), PH.PartName("shrub", t), false, Surface.Grass, 1.5f, 0.05f)) shrubs++; }
                }
                else if (r < 0.03f && rocks < 160)
                {
                    if (Put("rock", p, rng.Range(0f, 360f), 1f, 1f, rng.Range(0.25f, 0.5f), PH.PartName("rock", t), true, Surface.Concrete, 3f, 0.12f)) rocks++;
                }
                else if (r < 0.05f && shrubs < 170)
                {
                    // open fields: lone bushes along fences and ditches
                    if (Put("shrub", p, rng.Range(0f, 360f), 0.6f, 1.2f, rng.Range(0.6f, 1f), PH.PartName("shrub", t), false, Surface.Grass, 2.5f, 0.05f)) shrubs++;
                }
            }
            Debug.Log($"[Dressing] natureza: {ferns} samambaias, {shrubs} arbustos, {rocks} rochas, {boulders} pedras, {stumps} tocos, {trunks} troncos");
        }
    }
}
