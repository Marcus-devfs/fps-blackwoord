using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Etapa 2: what people put around the places they live and work in. Hedges, flower beds, picket fences, shade trees,
    /// air conditioners, garden tools and patio sets round the houses; planters and benches at the shop fronts. Works from the
    /// list of buildings, checks colliders, triggers and roads before placing anything, and always leaves the way to every
    /// door free. Runs before the trees are planted and before the navmesh.
    /// </summary>
    public static class Yards
    {
        static Transform root;
        static int placed;
        static Material leaf;
        static readonly Collider[] buf = new Collider[32];

        public static void Build(Transform parent)
        {
            root = parent.NewChild("Yards"); placed = 0; leaf = Vegetation.I.LeafMaterial;
            Physics.SyncTransforms();
            foreach (var s in Vegetation.I.Buildings.ToArray())
            {
                try { Dress(s); }
                catch (System.Exception e) { Debug.LogWarning("[Quintais] " + s.name + ": " + e.Message); }
            }
            Debug.Log("[Quintais] " + placed + " elementos em volta de " + Vegetation.I.Buildings.Count + " construções");
        }

        /// <summary>Is a box standing on the ground at p clear of colliders and roads? y = ground height there.</summary>
        static bool Free(Vector2 p, float yaw, Vector3 size, float roadMargin, out float y)
        {
            y = 0f;
            if (WorldMap.NearestRoad(p, out _) < Mathf.Max(size.x, size.z) * 0.5f * 0.7f + roadMargin) return false;
            Vector3 g = WorldMap.Ground(p);
            if (!Physics.Raycast(g + Vector3.up * 2.2f, Vector3.down, out var hit, 5f, ~0, QueryTriggerInteraction.Ignore) || hit.normal.y < 0.88f) return false;
            y = hit.point.y;
            int n = Physics.OverlapBoxNonAlloc(new Vector3(p.x, y + 0.12f + size.y * 0.5f, p.y), new Vector3(size.x * 0.5f, size.y * 0.5f, size.z * 0.5f), buf, Quaternion.Euler(0, yaw, 0), ~0, QueryTriggerInteraction.Collide);
            for (int i = 0; i < n; i++)
            {
                if (buf[i] is TerrainCollider || buf[i].bounds.max.y <= y + 0.14f) continue;
                if (buf[i].isTrigger && buf[i].bounds.size.sqrMagnitude > 400f) continue;
                return false;
            }
            return true;
        }

        static void Dress(BuildingSpec s)
        {
            var style = BuildingBuilder.StyleOf(s);
            bool house = style == BuildingStyle.House, shop = style == BuildingStyle.Shop || style == BuildingStyle.Office || style == BuildingStyle.Motel, church = style == BuildingStyle.Church;
            if (!house && !shop && !church || s.Abandoned) return;
            var rng = new Rng(s.Seed * 13 + 5);
            var q = Quaternion.Euler(0, s.yRot, 0); Vector3 o = new Vector3(s.pos.x, 0, s.pos.y);
            Vector2 W(float x, float z) { var v = o + q * new Vector3(x, 0, z); return new Vector2(v.x, v.z); }
            var k = new Kit("Yard", root, WorldMap.Ground(s.pos), s.yRot);
            float baseY = k.root.position.y, hw = s.w * 0.5f, hd = s.d * 0.5f, porch = s.porch ? s.porchDepth : 0f;

            bool Item(string n, float x, float z, float yaw, Vector3 size, float scale = 1f, string part = null, float road = 0.4f, float sink = 0f)
            {
                if (!PH.Has(n) || !Free(W(x, z), s.yRot + yaw, size, road, out float y)) return false;
                PH.Spawn(n, k.root, new Vector3(x, y - baseY - sink, z), yaw, scale, part, true); placed++; Physics.SyncTransforms(); return true;
            }

            // ---- planting along the walls: clear of the doors, low under the windows
            void Bed(float x0, float x1, float z, bool hedge, int side, float len)
            {
                if (x1 - x0 < 1.1f) return;
                float c = (x0 + x1) * 0.5f, L = x1 - x0; bool along = side == 0;
                float lx = along ? c : z, lz = along ? z : c;
                if (!Free(W(lx, lz), s.yRot, along ? new Vector3(L + 0.2f, 0.7f, 0.75f) : new Vector3(0.75f, 0.7f, L + 0.2f), 0.5f, out float y)) return;
                float ly = y - baseY; placed++;
                if (hedge) Hedge(k, new Vector3(lx, ly, lz), along ? 0f : 90f, L, rng.Range(0.6f, 0.78f), 0.55f, rng);
                else
                {
                    k.mb.Box(WM.Mulch, new Vector3(lx, ly + 0.02f, lz), along ? new Vector3(L, 0.12f, 0.62f) : new Vector3(0.62f, 0.12f, L));
                    // stone edging
                    for (float t = -L * 0.5f + 0.12f; t < L * 0.5f; t += 0.24f)
                    {
                        Vector3 e = along ? new Vector3(lx + t, ly + 0.05f, lz - 0.34f) : new Vector3(lx + Mathf.Sign(lx) * 0.34f, ly + 0.05f, lz + t);
                        k.detail.Sphere(WM.Stone, e, new Vector3(0.115f, 0.07f, 0.08f) * rng.Range(0.85f, 1.15f), 7, 5, 0.12f, rng.Range(0, 99));
                    }
                    for (float t = -L * 0.5f + 0.25f; t < L * 0.5f - 0.1f; t += rng.Range(0.26f, 0.42f))
                    {
                        string f = rng.Chance(0.55f) ? "gazania" : "periwinkle"; float dz = rng.Range(-0.16f, 0.16f);
                        PH.Spawn(f, k.root, new Vector3(along ? lx + t : lx + dz, ly + 0.07f, along ? lz + dz : lz + t), rng.Range(0f, 360f), f == "gazania" ? rng.Range(1.1f, 1.6f) : rng.Range(0.9f, 1.3f), PH.PartName(f, rng.Range(0, 4)), false);
                    }
                }
                Physics.SyncTransforms();
            }

            if (house || church)
            {
                float doorX = 0f, doorW = 1.4f; foreach (var op in s.front) if (op.door) { doorX = op.center; doorW = op.width; }
                float fz = -hd - porch - 0.42f; int plant = s.Seed % 3; float gap = doorW * 0.5f + (porch > 0f ? 1.1f : 0.9f);
                Bed(-hw + 0.15f, doorX - gap, fz, plant == 0, 0, s.w); Bed(doorX + gap, hw - 0.15f, fz, plant != 2, 0, s.w);
                // side walls
                foreach (int e in new[] { -1, 1 })
                {
                    var ops = e < 0 ? s.left : s.right; if (ops.Exists(a => a.door)) continue;
                    Bed(-hd + 0.4f, -hd + 0.4f + s.d * rng.Range(0.3f, 0.5f), e * (hw + 0.42f), rng.Chance(0.6f), 1, s.d);
                }
            }

            if (house)
            {
                bool backDoor = s.back.Exists(a => a.door);
                Item("aircon", (rng.Chance(0.5f) ? -1f : 1f) * (hw + 0.55f), hd - rng.Range(0.9f, 1.8f), 90f, new Vector3(0.9f, 0.8f, 0.8f), 1f, "a");
                Item("trashcan", (rng.Chance(0.5f) ? -1f : 1f) * (hw - 0.6f), hd + 0.55f, rng.Range(0f, 360f), new Vector3(0.7f, 0.9f, 0.7f));
                if (rng.Chance(0.55f)) Item("gnome", rng.Range(-hw, hw), -hd - porch - 1.2f, 180f + rng.Range(-30f, 30f), new Vector3(0.4f, 0.5f, 0.4f));
                if (rng.Chance(0.6f)) { float px = rng.Range(-1f, 1f) * hw * 0.5f; if (Item("patio", px, hd + 3.1f, rng.Range(0f, 40f), new Vector3(2.4f, 1f, 2.4f), 1f, "table")) for (int i = 0; i < 3; i++) { float a = i * 2.1f + 0.4f; Item("patio", px + Mathf.Sin(a) * 1.05f, hd + 3.1f + Mathf.Cos(a) * 1.05f, a * Mathf.Rad2Deg + 180f, new Vector3(0.3f, 0.8f, 0.3f), 1f, "chair"); } }
                else if (rng.Chance(0.5f)) Item("firepit", rng.Range(-2f, 2f), hd + 3.6f, 0f, new Vector3(1.4f, 0.7f, 1.4f));
                if (rng.Chance(0.5f)) Item("wateringcan", hw - 1.5f, hd + 0.5f, rng.Range(0f, 360f), new Vector3(0.4f, 0.4f, 0.4f));
                if (rng.Chance(0.4f)) { Item("compost", -hw + 1.4f, hd + 0.8f, 0f, new Vector3(1f, 1f, 1f), 1f, "a"); Item("spade", -hw + 2.3f, hd + 0.35f, 0f, new Vector3(0.3f, 1f, 0.2f)); }

                // white picket fence along the street, open in front of the door
                if (s.Seed % 5 < 3)
                {
                    float fz = -hd - porch - 3.4f, X = hw + 2.2f, g = 1.5f;
                    float dx = 0f; foreach (var op in s.front) if (op.door) dx = op.center;
                    Picket(k, W, s.yRot, baseY, new Vector2(-X, fz), new Vector2(dx - g, fz)); Picket(k, W, s.yRot, baseY, new Vector2(dx + g, fz), new Vector2(X, fz));
                    Picket(k, W, s.yRot, baseY, new Vector2(-X, fz), new Vector2(-X, -hd)); Picket(k, W, s.yRot, baseY, new Vector2(X, fz), new Vector2(X, -hd));
                    Physics.SyncTransforms();
                }
                // stepping stones to the door
                {
                    float dx = 0f; foreach (var op in s.front) if (op.door) dx = op.center;
                    for (float z = -hd - porch - 1.7f; z > -hd - porch - 7f; z -= 0.72f)
                    {
                        var wp = W(dx, z); if (WorldMap.NearestRoad(wp, out _) < 0.8f) break;
                        if (!Physics.Raycast(WorldMap.Ground(wp) + Vector3.up * 2f, Vector3.down, out var h, 4f, ~0, QueryTriggerInteraction.Ignore) || !(h.collider is TerrainCollider)) break;
                        k.mb.Box(WM.Sidewalk, new Vector3(dx + rng.Range(-0.05f, 0.05f), h.point.y - baseY + 0.005f, z), new Vector3(rng.Range(0.75f, 0.9f), 0.07f, 0.56f), Quaternion.Euler(0, rng.Range(-4f, 4f), 0));
                    }
                }
            }

            // ---- shade trees
            if (house || church)
            {
                int want = church ? 3 : rng.Range(1, 3);
                for (int t = 0; t < 14 && want > 0; t++)
                {
                    float x = (rng.Chance(0.5f) ? -1f : 1f) * (hw + rng.Range(3.2f, 6.5f)), z = rng.Range(-hd - porch - 5f, hd + 6f); var p = W(x, z);
                    if (!Free(p, 0f, new Vector3(1.6f, 3f, 1.6f), 2.2f, out float y) || Mathf.Abs(y - WorldMap.Ground(p).y) > 0.15f || !Roomy(p, 3.0f)) continue;
                    Vegetation.I.PlantBroadleaf(new Vector3(p.x, y, p.y), rng.Range(0, 100), rng.Range(0.62f, 0.86f), rng.Range(0f, 360f), rng.Chance(0.12f)); placed++; want--;
                    Physics.SyncTransforms();
                }
            }

            if (shop)
            {
                // against the front, between the door and the corner, where the pavement is wide enough
                float zf = -hd - 0.42f; int n = 0;
                foreach (float x in new[] { -hw + 0.7f, hw - 0.7f })
                {
                    if (s.front.Exists(a => a.door && Mathf.Abs(a.center - x) < a.width * 0.5f + 0.9f)) continue;
                    if (Item(n % 2 == 0 ? "planter1" : "planter2", x, zf, 0f, new Vector3(0.7f, 0.9f, 0.55f), 1f, null, 0.8f)) n++;
                }
                Item("aircon", hw * 0.4f, hd + 0.6f, 180f, new Vector3(1f, 0.9f, 0.8f), 1f, "b", 0.6f);
                Item("trashbag", -hw * 0.6f, hd + 0.6f, rng.Range(0f, 360f), new Vector3(0.8f, 0.8f, 0.8f), 1f, null, 0.6f);
                Item("pcrate1", -hw * 0.6f + 1f, hd + 0.5f, rng.Range(-15f, 15f), new Vector3(0.7f, 0.5f, 0.6f), 1.2f, null, 0.6f);
            }
            k.Finish();
        }

        static bool Roomy(Vector2 p, float r)
        {
            foreach (var b in Vegetation.I.Buildings)
            {
                var l = Quaternion.Euler(0, -b.yRot, 0) * new Vector3(p.x - b.pos.x, 0, p.y - b.pos.y);
                if (Mathf.Abs(l.x) < b.w * 0.5f + r && Mathf.Abs(l.z) < b.d * 0.5f + r) return false;
            }
            return true;
        }

        /// <summary>Clipped hedge: a dark core wrapped in leaf cards.</summary>
        public static void Hedge(Kit k, Vector3 p, float yaw, float len, float h, float depth, Rng rng)
        {
            var q = Quaternion.Euler(0, yaw, 0);
            k.mb.Box(WM.Hedge, p + Vector3.up * (h * 0.47f), new Vector3(len - 0.12f, h * 0.9f, depth - 0.14f), q);
            k.Collider(p + Vector3.up * h * 0.5f, new Vector3(len, h, depth), q, Surface.Grass);
            int n = Mathf.CeilToInt(len * 15f);
            for (int i = 0; i < n; i++)
            {
                float x = rng.Range(-0.5f, 0.5f) * len; int f = rng.Range(0, 5); Vector3 c, nrm;
                if (f < 2) { c = new Vector3(x, rng.Range(0.1f, 0.92f) * h, -depth * 0.5f); nrm = new Vector3(0, 0.35f, -1f); }
                else if (f == 2) { c = new Vector3(x, rng.Range(0.1f, 0.92f) * h, depth * 0.5f); nrm = new Vector3(0, 0.35f, 1f); }
                else { c = new Vector3(x, h * rng.Range(0.94f, 1.02f), rng.Range(-0.4f, 0.4f) * depth); nrm = Vector3.up; }
                if (i % 9 == 0) { c = new Vector3((i % 2 == 0 ? -0.5f : 0.5f) * len, rng.Range(0.2f, 0.9f) * h, rng.Range(-0.3f, 0.3f) * depth); nrm = new Vector3(i % 2 == 0 ? -1f : 1f, 0.35f, 0f); }
                nrm = (nrm + new Vector3(rng.Range(-0.35f, 0.35f), rng.Range(-0.2f, 0.35f), rng.Range(-0.35f, 0.35f))).normalized;
                LeafCard(k.mb, p + q * c, q * nrm, rng.Range(0.36f, 0.52f), rng);
            }
        }

        static void LeafCard(MeshBuilder mb, Vector3 c, Vector3 n, float size, Rng rng)
        {
            if (leaf == null) return;
            var r = Quaternion.LookRotation(n, Mathf.Abs(n.y) > 0.9f ? Vector3.forward : Vector3.up) * Quaternion.Euler(0, 0, rng.Range(0f, 360f));
            Vector3 a = r * Vector3.right * size * 0.5f, b = r * Vector3.up * size * 0.5f; int t = rng.Range(0, 4); float u = (t % 2) * 0.5f, v = (t / 2) * 0.5f; int i0 = mb.N.Count;
            mb.Quad(leaf, c - a - b, c + a - b, c + a + b, c - a + b, new Vector2(u, v), new Vector2(u + 0.5f, v), new Vector2(u + 0.5f, v + 0.5f), new Vector2(u, v + 0.5f));
            for (int i = i0; i < mb.N.Count; i++) mb.N[i] = (n + Vector3.up * 0.4f).normalized;
        }

        static void Picket(Kit k, System.Func<float, float, Vector2> W, float yRot, float baseY, Vector2 a, Vector2 b)
        {
            float len = Vector2.Distance(a, b); if (len < 1.4f) return;
            int n = Mathf.Max(1, Mathf.RoundToInt(len / 2f)); Vector2 d = (b - a) / len; float yaw = Mathf.Atan2(d.x, d.y) * Mathf.Rad2Deg;
            for (int i = 0; i < n; i++)
            {
                Vector2 p0 = a + d * (len * i / n), p1 = a + d * (len * (i + 1) / n), m = (p0 + p1) * 0.5f; float seg = len / n;
                if (!Free(W(m.x, m.y), yRot + yaw, new Vector3(0.5f, 0.9f, seg - 0.1f), 1.3f, out _)) continue;
                float y0 = WorldMap.Ground(W(p0.x, p0.y)).y - baseY, y1 = WorldMap.Ground(W(p1.x, p1.y)).y - baseY; if (Mathf.Abs(y1 - y0) > 0.6f) continue;
                Vector3 v0 = new Vector3(p0.x, y0, p0.y), v1 = new Vector3(p1.x, y1, p1.y), dir = v1 - v0; var q = Quaternion.LookRotation(dir); var up = Quaternion.Euler(0, yaw, 0); placed++;
                foreach (var v in new[] { v0, v1 }) { k.mb.Box(WM.Trim, v + Vector3.up * 0.5f, new Vector3(0.09f, 1.1f, 0.09f), up); k.detail.Box(WM.Trim, v + Vector3.up * 1.07f, new Vector3(0.12f, 0.04f, 0.12f), up); }
                foreach (float h in new[] { 0.3f, 0.72f }) k.mb.Box(WM.Trim, (v0 + v1) * 0.5f + Vector3.up * h, new Vector3(0.03f, 0.07f, dir.magnitude), q);
                int pk = Mathf.RoundToInt(seg / 0.145f);
                for (int j = 1; j < pk; j++)
                {
                    Vector3 c = Vector3.Lerp(v0, v1, j / (float)pk) + up * new Vector3(-0.026f, 0, 0);
                    k.mb.Box(WM.Trim, c + Vector3.up * 0.49f, new Vector3(0.018f, 0.82f, 0.075f), up);
                    k.detail.Box(WM.Trim, c + Vector3.up * 0.9f, new Vector3(0.018f, 0.053f, 0.053f), up * Quaternion.Euler(45f, 0, 0));
                }
                k.Collider((v0 + v1) * 0.5f + Vector3.up * 0.5f, new Vector3(0.12f, 1f, dir.magnitude), q, Surface.Wood);
            }
        }
    }

    /// <summary>Drifts the ripple normals of every water surface (they share one material).</summary>
    public class WaterRipples : MonoBehaviour
    {
        void Update()
        {
            if (WM.Water == null) return;
            float t = Time.time;
            WM.Water.SetTextureOffset("_BaseMap", new Vector2(t * 0.012f + Mathf.Sin(t * 0.21f) * 0.03f, t * 0.017f + Mathf.Cos(t * 0.17f) * 0.03f));
        }
    }
}
