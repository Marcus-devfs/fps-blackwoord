using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The sidewalks of Ashford as a graph (Fase 3, Condado Vivo), so the residents walk from their front door to the
    /// diner along the streets instead of through the buildings. Made once from the road list of <see cref="WorldMap"/>:
    /// a line of points on each side of every town street (every ~6 m), crossings at the ends and every ~30 m, links
    /// between streets that meet, and short links over open ground where nothing large stands in the way (alleys,
    /// the gap between Oak Street and the Mill Road). Points that fall on another street's carriageway or inside a
    /// building are moved aside or dropped. Nothing in the world is changed.
    /// </summary>
    public static class Walkways
    {
        // Ashford and its farms (the trails into the woods are left out)
        const float MinX = 690f, MaxX = 1110f, MinZ = -95f, MaxZ = 215f;
        const float Spacing = 6f;

        static readonly List<Vector3> nodes = new List<Vector3>();
        static readonly List<int> roadOf = new List<int>();
        static readonly List<List<int>> adj = new List<List<int>>();
        static readonly Dictionary<long, List<Vector3>> cache = new Dictionary<long, List<Vector3>>();
        static bool built;
        public static int NodeCount => nodes.Count;
        public static int Components { get; private set; }
        public static int Fallbacks { get; private set; }

        public static bool Inside(Vector3 p) => p.x >= MinX && p.x <= MaxX && p.z >= MinZ && p.z <= MaxZ;

        static bool TownRoad(WorldMap.Road r)
        {
            if (r.name.StartsWith("Trilha")) return false;
            foreach (var p in r.pts) if (p.x >= MinX && p.x <= MaxX && p.y >= MinZ && p.y <= MaxZ) return true;
            return false;
        }

        /// <summary>Something a walker cannot steer around: walls, fences, parked cars. Lamp posts, signs, mailboxes and the
        /// ground itself do not count (the walker's own steering goes round the small things).</summary>
        static bool Big(Collider c)
        {
            if (c == null || c.isTrigger || c is TerrainCollider) return false;
            if (c.GetComponentInParent<NpcCharacter>() != null) return false;
            if (c.attachedRigidbody != null && !c.attachedRigidbody.isKinematic) return false;
            if (AshfordLife.I != null && c.transform.IsChildOf(AshfordLife.I.transform)) return false;   // traffic
            if (c.GetComponentInParent<DoorInteractable>() != null) return false;                         // people open doors
            var b = c.bounds.size;
            return Mathf.Max(b.x, b.z) > 0.9f && b.y > 0.5f;
        }

        const int Mask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));

        static bool Blocked(Vector3 p)
        {
            foreach (var c in Physics.OverlapSphere(p + Vector3.up * 0.95f, 0.38f, Mask, QueryTriggerInteraction.Ignore))
                if (Big(c)) return true;
            return false;
        }

        static bool Clear(Vector3 a, Vector3 b)
        {
            Vector3 o = a + Vector3.up * 0.95f, d = (b + Vector3.up * 0.95f) - o;
            float len = d.magnitude;
            if (len < 0.01f) return true;
            foreach (var h in Physics.SphereCastAll(o, 0.25f, d / len, len, Mask, QueryTriggerInteraction.Ignore))
            {
                if (h.normal.y > 0.6f) continue;   // the ground rising under the line
                if (Big(h.collider)) return false;
            }
            return true;
        }

        static float DistToRoad(Vector2 p, WorldMap.Road r)
        {
            float best = float.MaxValue;
            for (int i = 1; i < r.pts.Length; i++)
            {
                Vector2 a = r.pts[i - 1], b = r.pts[i], ab = b - a;
                float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-4f, ab.sqrMagnitude));
                best = Mathf.Min(best, Vector2.Distance(p, a + ab * t));
            }
            return best;
        }

        public static void Build()
        {
            nodes.Clear(); roadOf.Clear(); adj.Clear(); cache.Clear(); Fallbacks = 0;
            built = true;
            Physics.SyncTransforms();
            var roads = new List<WorldMap.Road>();
            foreach (var r in WorldMap.Roads) if (TownRoad(r)) roads.Add(r);
            var runEnds = new List<int>();
            for (int ri = 0; ri < roads.Count; ri++)
            {
                var r = roads[ri];
                float off = r.width * 0.5f + (r.name == "Rota 9" ? 2.1f : 1.4f);
                // resample the centre line
                var samples = new List<Vector2>(); var dirs = new List<Vector2>();
                for (int i = 1; i < r.pts.Length; i++)
                {
                    Vector2 a = r.pts[i - 1], b = r.pts[i];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / Spacing));
                    for (int k = (i == 1 ? 0 : 1); k <= n; k++) { samples.Add(Vector2.Lerp(a, b, k / (float)n)); dirs.Add((b - a).normalized); }
                }
                foreach (int side in new[] { 1, -1 })
                {
                    int prev = -1;
                    var line = new List<int>();
                    for (int i = 0; i < samples.Count; i++)
                    {
                        Vector2 c = samples[i];
                        if (c.x < MinX || c.x > MaxX || c.y < MinZ || c.y > MaxZ) { prev = -1; continue; }
                        Vector2 left = new Vector2(-dirs[i].y, dirs[i].x) * side;
                        int id = -1;
                        foreach (float extra in new[] { 0f, 0.7f, -0.7f, 1.4f, -1.2f })
                        {
                            Vector2 q = c + left * (off + extra);
                            bool onOther = false;
                            foreach (var o in roads) if (o != r && DistToRoad(q, o) < o.width * 0.5f + 0.6f) { onOther = true; break; }
                            if (onOther) break;
                            if (DistToRoad(q, r) < r.width * 0.5f + 0.5f) continue;
                            Vector3 w = WorldMap.Ground(q);
                            if (Blocked(w)) continue;
                            id = AddNode(w, ri);
                            break;
                        }
                        if (id < 0) { prev = -1; continue; }
                        if (prev >= 0 && (Clear(nodes[prev], nodes[id]) || Vector3.Distance(nodes[prev], nodes[id]) < 2f)) Link(prev, id);
                        if (prev < 0) runEnds.Add(id);
                        else if (!adj[prev].Contains(id)) { runEnds.Add(prev); runEnds.Add(id); }   // a gap in the line
                        prev = id; line.Add(id);
                    }
                    if (line.Count > 0) runEnds.Add(line[line.Count - 1]);
                }
            }
            // crossings: the nearest node on the other side of the same road, every ~30 m and at the ends
            int count = nodes.Count;
            for (int i = 0; i < count; i++)
            {
                bool end = runEnds.Contains(i);
                if (!end && (i % 5) != 0) continue;
                int best = -1; float bd = float.MaxValue;
                var rd = roads[roadOf[i]];
                float maxCross = rd.width + 2f * (rd.width * 0.5f + 2.1f) + 2f;
                for (int j = 0; j < count; j++)
                {
                    if (j == i || roadOf[j] != roadOf[i] || adj[i].Contains(j)) continue;
                    float d = Ext.FlatDistance(nodes[i], nodes[j]);
                    if (d > maxCross || d >= bd) continue;
                    // the other side: the segment between them crosses the centre line
                    Vector2 mid = new Vector2((nodes[i].x + nodes[j].x) * 0.5f, (nodes[i].z + nodes[j].z) * 0.5f);
                    if (DistToRoad(mid, rd) > 1.5f) continue;
                    best = j; bd = d;
                }
                if (best >= 0 && Clear(nodes[i], nodes[best])) Link(i, best);
            }
            // streets that meet, and short links over open ground (alleys, lots, the ends of dead-end streets)
            for (int i = 0; i < count; i++)
            {
                bool end = runEnds.Contains(i);
                float reach = end ? 32f : 9f;
                var near = new List<(float d, int j)>();
                for (int j = 0; j < count; j++)
                {
                    if (j == i || roadOf[j] == roadOf[i] || adj[i].Contains(j)) continue;
                    float d = Ext.FlatDistance(nodes[i], nodes[j]);
                    if (d <= reach) near.Add((d, j));
                }
                near.Sort((x, y) => x.d.CompareTo(y.d));
                int made = 0;
                foreach (var n in near)
                {
                    if (made >= (end ? 2 : 1)) break;
                    if (Clear(nodes[i], nodes[n.j])) { Link(i, n.j); made++; }
                }
            }
            Components = CountComponents();
            Debug.Log("[Calçadas] " + nodes.Count + " pontos em " + roads.Count + " ruas de Ashford, " + Components + " parte(s) ligada(s)");
        }

        static int AddNode(Vector3 p, int road) { nodes.Add(p); roadOf.Add(road); adj.Add(new List<int>()); return nodes.Count - 1; }

        static void Link(int a, int b) { if (a == b || adj[a].Contains(b)) return; adj[a].Add(b); adj[b].Add(a); }

        static int CountComponents()
        {
            var seen = new bool[nodes.Count]; int comps = 0;
            var stack = new Stack<int>();
            for (int s = 0; s < nodes.Count; s++)
            {
                if (seen[s]) continue;
                comps++; seen[s] = true; stack.Push(s);
                while (stack.Count > 0) { int u = stack.Pop(); foreach (int v in adj[u]) if (!seen[v]) { seen[v] = true; stack.Push(v); } }
            }
            return comps;
        }

        /// <summary>The node closest to p that p can walk to in a straight line (or simply the closest).</summary>
        static int Nearest(Vector3 p)
        {
            int best = -1, any = -1; float bd = float.MaxValue, ad = float.MaxValue;
            var cand = new List<(float d, int i)>();
            for (int i = 0; i < nodes.Count; i++)
            {
                float d = Ext.FlatDistance(p, nodes[i]);
                if (d < ad) { ad = d; any = i; }
                if (d < 40f) cand.Add((d, i));
            }
            cand.Sort((x, y) => x.d.CompareTo(y.d));
            int tries = 0;
            foreach (var c in cand)
            {
                if (tries++ > 6) break;
                if (Clear(p, nodes[c.i])) { best = c.i; bd = c.d; break; }
            }
            return best >= 0 ? best : any;
        }

        /// <summary>
        /// The sidewalk points from near a to near b (both ends excluded: the caller adds its own doors). Falls back to the
        /// straight line (an empty list) when the town has no sidewalks or a and b lie in parts that do not connect.
        /// </summary>
        public static List<Vector3> Path(Vector3 a, Vector3 b)
        {
            if (!built) Build();
            var res = new List<Vector3>();
            if (nodes.Count == 0) { Fallbacks++; return res; }
            int s = Nearest(a), t = Nearest(b);
            if (s < 0 || t < 0) { Fallbacks++; return res; }
            long key = (long)s * 1000003L + t;
            if (cache.TryGetValue(key, out var hit)) return new List<Vector3>(hit);
            int n = nodes.Count;
            var dist = new float[n]; var prev = new int[n]; var done = new bool[n];
            for (int i = 0; i < n; i++) { dist[i] = float.MaxValue; prev[i] = -1; }
            dist[s] = 0f;
            // Dijkstra on a binary heap (a node may sit in the heap more than once; stale entries are skipped)
            var heap = new List<(float d, int i)> { (0f, s) };
            while (heap.Count > 0)
            {
                var (du, u) = heap[0];
                var last = heap[heap.Count - 1]; heap.RemoveAt(heap.Count - 1);
                if (heap.Count > 0)
                {
                    int k = 0;
                    while (true)
                    {
                        int l = 2 * k + 1, r = l + 1, m = k;
                        float md = last.d;
                        if (l < heap.Count && heap[l].d < md) { m = l; md = heap[l].d; }
                        if (r < heap.Count && heap[r].d < md) m = r;
                        if (m == k) break;
                        heap[k] = heap[m]; k = m;
                    }
                    heap[k] = last;
                }
                if (done[u] || du > dist[u]) continue;
                if (u == t) break;
                done[u] = true;
                foreach (int v in adj[u])
                {
                    float nd = du + Ext.FlatDistance(nodes[u], nodes[v]);
                    if (nd >= dist[v]) continue;
                    dist[v] = nd; prev[v] = u;
                    heap.Add((nd, v));
                    int c = heap.Count - 1;
                    while (c > 0) { int pa = (c - 1) / 2; if (heap[pa].d <= heap[c].d) break; (heap[pa], heap[c]) = (heap[c], heap[pa]); c = pa; }
                }
            }
            if (dist[t] == float.MaxValue)
            {
                Fallbacks++;
                Debug.LogWarning("[Calçadas] sem ligação entre " + a.ToString("0") + " e " + b.ToString("0") + ": linha reta");
                cache[key] = res;
                return new List<Vector3>(res);
            }
            for (int v = t; v >= 0; v = prev[v]) res.Add(nodes[v]);
            res.Reverse();
            cache[key] = res;
            return new List<Vector3>(res);
        }
    }
}
