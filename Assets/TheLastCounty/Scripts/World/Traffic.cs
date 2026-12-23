using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Every car or truck standing or moving in the county, with its footprint: how the ones that move see each other.
    /// (The town cars used to know only the town cars, the valley's only the valley's, and the staged ones nobody.)
    /// </summary>
    public class RoadVehicle : MonoBehaviour
    {
        public static readonly List<RoadVehicle> All = new List<RoadVehicle>();
        public float halfLen = 2.4f, halfW = 0.95f;
        /// <summary>Driven by a traffic driver: it will move on by itself, so the others queue behind it instead of passing.</summary>
        public bool traffic;
        /// <summary>Forward speed in m/s, kept by whoever drives it.</summary>
        public float speed;
        /// <summary>The vehicle this one is waiting for (null: driving, or stopped for something else).</summary>
        public RoadVehicle waitsFor;
        Vehicle own;

        void OnEnable() { All.Add(this); }
        void OnDisable() { All.Remove(this); speed = 0f; waitsFor = null; }

        public static RoadVehicle Tag(GameObject go, float length, float halfW, bool traffic = false)
        {
            if (go == null) return null;
            var v = go.GetComponent<RoadVehicle>() ?? go.AddComponent<RoadVehicle>();
            v.halfLen = length * 0.5f; v.halfW = halfW; v.traffic = traffic; v.own = go.GetComponent<Vehicle>();
            return v;
        }

        public float Speed => own != null ? own.SpeedKmh / 3.6f : speed;

        /// <summary>Flat distance from a point to this vehicle's box (0 = inside).</summary>
        public float Distance(Vector3 p)
        {
            var t = transform; Vector3 d = p - t.position; d.y = 0f; Vector3 f = t.forward; f.y = 0f; f.Normalize();
            float a = Mathf.Max(0f, Mathf.Abs(d.x * f.x + d.z * f.z) - halfLen), s = Mathf.Max(0f, Mathf.Abs(d.x * f.z - d.z * f.x) - halfW);
            return Mathf.Sqrt(a * a + s * s);
        }

        static Props.CarSpot Spot(Vector3 at, float yaw, float hl, float hw) => new Props.CarSpot { c = new Vector2(at.x, at.z), yaw = yaw, halfLen = hl, halfW = hw };

        /// <summary>True if a vehicle standing there would touch another one.</summary>
        public static bool Occupied(Vector3 at, float yaw, float hl, float hw, Transform self, float clearance = 0.3f)
        {
            var me = Spot(at, yaw, hl, hw);
            foreach (var o in All)
            {
                if (o == null || o.transform == self) continue; Vector3 q = o.transform.position; if ((q - at).sqrMagnitude > 400f) continue;
                if (Props.Overlaps(me, Spot(q, o.transform.eulerAngles.y, o.halfLen, o.halfW), clearance)) return true;
            }
            return false;
        }

        static readonly Collider[] buf = new Collider[48];
        /// <summary>True if something solid other than the ground stands where the car's body would be.</summary>
        public static bool Walled(Vector3 at, float yaw, float hl, float hw, Transform self)
        {
            int n = Physics.OverlapBoxNonAlloc(at + Vector3.up * 1.05f, new Vector3(hw, 0.5f, hl), buf, Quaternion.Euler(0f, yaw, 0f), ~((1 << Layers.Player) | (1 << Layers.Viewmodel) | (1 << 1)), QueryTriggerInteraction.Ignore);
            for (int i = 0; i < n; i++) { var c = buf[i]; if (c == null || c is TerrainCollider || (self != null && c.transform.IsChildOf(self))) continue; return true; }
            return false;
        }

        /// <summary>The nearest free place to stop around a wanted one: along the car first, then to the sides.</summary>
        public static Vector3 Free(Vector3 at, float yaw, float hl, float hw, Transform self)
        {
            var q = Quaternion.Euler(0f, yaw, 0f); Vector3 f = q * Vector3.forward, r = q * Vector3.right;
            foreach (float s in new[] { 0f, 1.5f, -1.5f, 3f, -3f, 4.5f, -4.5f })
                foreach (float a in new[] { 0f, -2.5f, 2.5f, -5f, 5f, -8f, 8f, -11f, 11f })
                {
                    Vector3 p = at + f * a + r * s; p.y = WorldMap.GroundHeight(p.x, p.z);
                    if (!Occupied(p, yaw, hl, hw, self) && !Walled(p, yaw, hl, hw, self)) return p;
                }
            return at;
        }
    }

    /// <summary>A closed lane sampled every metre: positions on the road, a speed for every bend, stops, and places to give way.</summary>
    public class TrafficPath
    {
        public Vector3[] pts; public float[] v; public float step, length;
        public readonly List<(float s, float seconds)> stops = new List<(float, float)>();
        public readonly List<(float s, Vector3 zone)> yields = new List<(float, Vector3)>();

        public int Index(float s) => ((Mathf.FloorToInt(s / step) % pts.Length) + pts.Length) % pts.Length;
        public float Wrap(float s) => Mathf.Repeat(s, length);
        /// <summary>Metres from a to b going forward along the loop.</summary>
        public float Ahead(float a, float b) => Mathf.Repeat(b - a, length);

        public Vector3 At(float s)
        {
            s = Wrap(s) / step; int i = Mathf.FloorToInt(s); float u = s - i; i %= pts.Length;
            return Vector3.Lerp(pts[i], pts[(i + 1) % pts.Length], u);
        }
        public Vector3 Dir(float s) { Vector3 d = At(s + 1.2f) - At(s - 1.2f); d.y = 0f; return d.sqrMagnitude > 1e-4f ? d.normalized : Vector3.forward; }
        public Vector3 Right(float s) { var d = Dir(s); return new Vector3(d.z, 0f, -d.x); }
        public float Nearest(Vector3 p) { int b = 0; float bd = float.MaxValue; for (int i = 0; i < pts.Length; i++) { float dx = pts[i].x - p.x, dz = pts[i].z - p.z, d = dx * dx + dz * dz; if (d < bd) { bd = d; b = i; } } return b * step; }

        /// <summary>From flat control points (closed): even samples, rounded corners, the height of the real ground, speeds by the bends.</summary>
        public static TrafficPath Build(List<Vector2> c)
        {
            float total = 0f; int n = c.Count; for (int i = 0; i < n; i++) total += Vector2.Distance(c[i], c[(i + 1) % n]);
            var q = Sample(c, Mathf.Max(8, Mathf.RoundToInt(total)));
            for (int pass = 0; pass < 2; pass++)
            {
                var o = new Vector2[q.Length];
                for (int i = 0; i < q.Length; i++) { Vector2 sum = Vector2.zero; for (int k = -2; k <= 2; k++) sum += q[(i + k + q.Length) % q.Length]; o[i] = sum / 5f; }
                q = o;
            }
            q = Sample(new List<Vector2>(q), q.Length);   // even again after the corners were cut
            int m = q.Length; var p = new TrafficPath { pts = new Vector3[m], v = new float[m] };
            float len = 0f; for (int i = 0; i < m; i++) len += Vector2.Distance(q[i], q[(i + 1) % m]);
            p.step = len / m; p.length = len;
            var h = new float[m]; for (int i = 0; i < m; i++) h[i] = Props.WheelGround(q[i].x, q[i].y, null);
            for (int i = 0; i < m; i++) { float y = 0f; for (int k = -2; k <= 2; k++) y += h[(i + k + m) % m]; p.pts[i] = new Vector3(q[i].x, y / 5f, q[i].y); }
            for (int i = 0; i < m; i++)
            {
                Vector2 a = q[(i - 3 + m) % m], b = q[i], d = q[(i + 3) % m]; float turn = Vector2.Angle(b - a, d - b) * Mathf.Deg2Rad;
                p.v[i] = Mathf.Clamp(Mathf.Sqrt(2.4f * 3f * p.step / Mathf.Max(0.001f, turn)), 3.2f, 30f);
            }
            for (int pass = 0; pass < 2; pass++) for (int i = m - 1; i >= 0; i--) p.v[i] = Mathf.Min(p.v[i], Mathf.Sqrt(p.v[(i + 1) % m] * p.v[(i + 1) % m] + 2f * 2f * p.step));   // slows down before the bend
            return p;
        }

        static Vector2[] Sample(List<Vector2> c, int count)
        {
            int n = c.Count; var acc = new float[n + 1]; for (int i = 0; i < n; i++) acc[i + 1] = acc[i] + Vector2.Distance(c[i], c[(i + 1) % n]);
            var o = new Vector2[count]; int j = 0;
            for (int i = 0; i < count; i++) { float s = acc[n] * i / count; while (j < n - 1 && acc[j + 1] < s) j++; o[i] = Vector2.Lerp(c[j], c[(j + 1) % n], (s - acc[j]) / Mathf.Max(1e-4f, acc[j + 1] - acc[j])); }
            return o;
        }

        // ------------------------------------------------------------------ roads, lanes and the turns at their ends

        /// <summary>A place on a road: metres along it, metres to the right of its centre line.</summary>
        public static Vector2 On(WorldMap.Road r, float u, float lat)
        {
            for (int i = 0; i + 1 < r.pts.Length; i++)
            {
                float l = Vector2.Distance(r.pts[i], r.pts[i + 1]);
                if (u <= l || i + 2 == r.pts.Length) { Vector2 d = (r.pts[i + 1] - r.pts[i]) / Mathf.Max(0.01f, l); return r.pts[i] + d * u + new Vector2(d.y, -d.x) * lat; }
                u -= l;
            }
            return r.pts[0];
        }
        public static float Length(WorldMap.Road r) { float l = 0f; for (int i = 0; i + 1 < r.pts.Length; i++) l += Vector2.Distance(r.pts[i], r.pts[i + 1]); return l; }
        /// <summary>Metres along a road (that runs west to east) where it crosses this x.</summary>
        public static float AtX(WorldMap.Road r, float x) { float l = 0f; for (int i = 0; i + 1 < r.pts.Length; i++) { Vector2 a = r.pts[i], b = r.pts[i + 1]; if (x <= b.x) return l + Vector2.Distance(a, b) * Mathf.InverseLerp(a.x, b.x, x); l += Vector2.Distance(a, b); } return l; }

        /// <summary>The turn at the end of a stretch: drift to the right verge, half circle to the left, back into the other lane. sign: +1 at the far end, -1 at the start.</summary>
        static List<Vector2> Turn(WorldMap.Road r, float u, float sign, float lane, float R, float start, out Vector2 zone, out int arcAt)
        {
            Vector2 W(float du, float lat) => On(r, u + du * sign, lat * sign); var o = new List<Vector2>();
            for (int k = 0; k <= 6; k++) { float t = k / 6f; o.Add(W(-14f + 14f * t, Mathf.Lerp(lane, start, t * t * (3f - 2f * t)))); }
            arcAt = o.Count - 1;
            for (int k = 1; k <= 12; k++) { float a = Mathf.PI * k / 12f; o.Add(W(R * Mathf.Sin(a), start - R + R * Mathf.Cos(a))); }
            float end = start - 2f * R; for (int k = 1; k <= 6; k++) { float t = k / 6f; o.Add(W(-14f * t, Mathf.Lerp(end, -lane, t * t * (3f - 2f * t)))); }
            zone = W(R * 0.7f, -lane); return o;
        }

        /// <summary>Looks along the last metres of the stretch for the turn that touches nothing and stays level.</summary>
        static List<Vector2> BestTurn(WorldMap.Road r, float u, float inward, float sign, float lane, out Vector2 zone, out int arcAt, out float at)
        {
            float best = float.MaxValue; List<Vector2> pick = null; zone = Vector2.zero; arcAt = 0; at = u;
            foreach (float R in new[] { 6f, 5.4f, 4.8f, 4.2f, 3.4f })
                foreach (float start in new[] { lane, lane + 1.2f, lane + 2.4f, lane + 3.6f })
                    for (float du = 0f; du <= inward; du += 3f)
                    {
                        var t = Turn(r, u - du * sign, sign, lane, R, start, out var z, out int ai); float cost = (6f - R) * 14f + du * 0.4f + (start - lane) * 2f, last = float.NaN;
                        for (int i = 0; i + 1 < t.Count && cost < best; i++)
                        {
                            Vector2 a = t[i], b = t[i + 1]; float yaw = Mathf.Atan2(b.x - a.x, b.y - a.y) * Mathf.Rad2Deg, y = Props.WheelGround(a.x, a.y, null);
                            if (RoadVehicle.Walled(new Vector3(a.x, y, a.y), yaw, 2.3f, 1.05f, null)) cost += 200f;
                            if (!float.IsNaN(last)) { float slope = Mathf.Abs(y - last) / Mathf.Max(0.5f, Vector2.Distance(a, t[Mathf.Max(0, i - 1)])); if (slope > 0.12f) cost += 120f * slope; } last = y;
                        }
                        if (cost < best) { best = cost; pick = t; zone = z; arcAt = ai; at = u - du * sign; }
                    }
            Debug.Log("[Trânsito] retorno em " + zone.ToString("0") + " (" + r.name + "), custo " + best.ToString("0")); return pick;
        }

        /// <summary>A round trip on a road between two distances along it. detour: extra control points on the way out, inserted between two of its distances.</summary>
        public static TrafficPath Loop(WorldMap.Road r, float u0, float u1, float inward, float lane, (float from, float to, Vector2[] pts, int stopAt, float stopSeconds)? detour = null, float farStop = 0f)
        {
            var far = BestTurn(r, u1, inward, 1f, lane, out var zf, out int af, out float f1); var near = BestTurn(r, u0, inward, -1f, lane, out var zn, out int an, out float f0);
            var c = new List<Vector2>(); Vector2 stop = Vector2.zero, rejoin = Vector2.zero;
            for (float u = f0 + 18f; u < f1 - 16f; u += 4f)
            {
                if (detour != null && u > detour.Value.from) { var d = detour.Value; c.AddRange(d.pts); stop = d.pts[d.stopAt]; rejoin = d.pts[d.pts.Length - 1]; u = d.to; detour = null; }
                c.Add(On(r, u, lane));
            }
            Vector2 farArc = far[af], nearArc = near[an]; c.AddRange(far);
            for (float u = f1 - 18f; u > f0 + 16f; u -= 4f) c.Add(On(r, u, -lane));
            c.AddRange(near);
            var p = Build(c); float S(Vector2 x) => p.Nearest(new Vector3(x.x, 0f, x.y));
            p.yields.Add((S(farArc), new Vector3(zf.x, 0f, zf.y))); p.yields.Add((S(nearArc), new Vector3(zn.x, 0f, zn.y)));
            if (stop != Vector2.zero) { p.stops.Add((S(stop), 14f)); p.yields.Add((p.Wrap(S(rejoin) - 6f), new Vector3(rejoin.x, 0f, rejoin.y))); }
            if (farStop > 0f) p.stops.Add((p.Wrap(S(farArc) - 2f), farStop));
            return p;
        }
    }

    /// <summary>
    /// One driver on a <see cref="TrafficPath"/>. Looks along its own lane (not in a cone) for cars, people and animals, brakes
    /// so as to stop short of them, gives way before crossing the other lane, goes round what stands in the road once the
    /// other lane is free, backs up when two of them face each other, and as a last resort is moved out of the player's sight.
    /// </summary>
    public class TrafficDriver
    {
        public GameObject go; public TrafficPath path; public RoadVehicle body; public float s, cur, wait, top;
        public int Passes, Backs, Moves; public float Blocked => blockT; public float Front => body.halfLen;
        float blockT, backLeft, roomT, yieldT, stillT, honkT, scanT, yaw; bool passing; float pass0, pass1; float skipYield = -1f, skipStop = -1f;
        const float Brake = 4.5f, Ramp = 9f, Axle = 1.45f; float passLat = -3.6f; bool abort;
        static readonly float[] sides = { -3.1f, -2.7f, -3.6f };   // how far out it pulls: enough for what stands in the lane, and not into a car parked across the street
        readonly List<RoadVehicle> near = new List<RoadVehicle>(); readonly List<Transform> people = new List<Transform>();
        static AudioClip horn;

        public TrafficDriver(GameObject g, TrafficPath p, float s0, float topSpeed, float length) { go = g; path = p; s = s0; top = topSpeed; body = RoadVehicle.Tag(g, length, 0.95f, true); Place(1f, true); }

        /// <summary>Metres left (negative) or right of the lane at a distance along the path: only while passing something.</summary>
        float Lat(float x)
        {
            if (!passing) return 0f; float a = Rel(x) - Rel(pass0), b = Rel(x) - Rel(pass1);
            return passLat * Mathf.SmoothStep(0f, 1f, a / Ramp) * (1f - Mathf.SmoothStep(0f, 1f, b / Ramp));
        }
        float Rel(float x) { float d = path.Wrap(x - s); return d > path.length * 0.5f ? d - path.length : d; }   // signed distance from the car
        Vector3 Point(float x) { float l = Lat(x); return l == 0f ? path.At(x) : path.At(x) + path.Right(x) * l; }

        void Scan(Vector3 player)
        {
            Vector3 pos = go.transform.position; near.Clear(); people.Clear();
            foreach (var o in RoadVehicle.All) if (o != null && o != body && (o.transform.position - pos).sqrMagnitude < 55f * 55f) near.Add(o);
            if ((player - pos).sqrMagnitude > 160f * 160f) return;
            void Add(Component c) { if (c != null && c.gameObject.activeInHierarchy && (c.transform.position - pos).sqrMagnitude < 26f * 26f) people.Add(c.transform); }
            foreach (var n in NpcCharacter.All) Add(n); foreach (var n in LcActor.All) Add(n); foreach (var n in EnemyBase.All) if (n != null && n.IsAlive) Add(n);
            foreach (var n in Critter.Cows) Add(n);
        }

        /// <summary>Free metres in front of the bumper (up to look), and what ends them.</summary>
        float Gap(float look, Vector3 player, out RoadVehicle car, out bool person, float from = -1f)
        {
            car = null; person = false; float hw = body.halfW + 0.06f; if (from < 0f) from = body.halfLen;
            for (float d = from; d < body.halfLen + look; d += 0.8f)
            {
                Vector3 q = Point(s + d);
                foreach (var o in near) if (o != null && o.isActiveAndEnabled && Mathf.Abs(o.transform.position.y - q.y) < 3f && o.Distance(q) < hw) { car = o; return Mathf.Max(0f, d - body.halfLen); }
                if (Flat2(q, player) < 1.9f * 1.9f && Mathf.Abs(player.y - q.y) < 3f) { person = true; return Mathf.Max(0f, d - body.halfLen); }
                foreach (var t in people) if (t != null && Flat2(q, t.position) < 1.7f * 1.7f && Mathf.Abs(t.position.y - q.y) < 2.5f) { person = true; return Mathf.Max(0f, d - body.halfLen); }
            }
            return float.MaxValue;
        }
        static float Flat2(Vector3 a, Vector3 b) { float x = a.x - b.x, z = a.z - b.z; return x * x + z * z; }

        /// <summary>Somebody about to reach the place this car wants to cross.</summary>
        bool Coming(Vector3 zone)
        {
            Vector3 f = go.transform.forward;
            foreach (var o in near)
            {
                if (o == null || !o.isActiveAndEnabled || Mathf.Abs(o.Speed) < 1f) continue; Vector3 to = zone - o.transform.position; to.y = 0f; float d = to.magnitude; if (d < 5f) return true;
                Vector3 of = o.transform.forward; if (Vector3.Dot(of, f) > 0.6f) continue; if (Vector3.Dot(of, to / d) > 0.8f && d / Mathf.Max(3f, o.Speed) < 4.5f) return true;
            }
            return false;
        }

        /// <param name="ask">only asks if it could be done with room to pull out</param>
        bool TryPass(float gap, RoadVehicle car, Vector3 player, bool ask = false)
        {
            if (!ask && gap < Ramp - 1f || gap > 40f) return false;
            float o0 = s + body.halfLen + gap;
            // where the obstacle (or the row of them) ends, along the lane
            float o1 = o0, x = o0; for (; x < o0 + 40f; x += 1f) { Vector3 q = path.At(x); bool hit = false; foreach (var o in near) if (o != null && Mathf.Abs(o.Speed) < 0.5f && o.Distance(q) < 1.05f) hit = true; foreach (var t in people) if (t != null && Flat2(q, t.position) < 4f) hit = true; if (Flat2(q, player) < 4f) hit = true; if (hit) o1 = x; else if (x > o1 + 6f) break; }
            if (o1 > o0 + 32f) return false;
            float end = o1 - s + Ramp + 4f; Vector3 f = path.Dir(o0); foreach (var y in path.yields) if (path.Ahead(s, y.s) < end + 1f) return false;   // not over a turn
            foreach (var o in near) { if (o == null || Vector3.Dot(o.transform.forward, f) > -0.3f || o.Speed < 1f) continue; float a = Vector3.Dot(o.transform.position - go.transform.position, f); if (a > -4f && a < end + o.Speed * 5f) return false; }
            if (ask) return true;
            passing = true; pass0 = path.Wrap(o0 - 0.8f - Ramp); pass1 = path.Wrap(o1 + 1.5f);
            foreach (float side in sides)
            {
                passLat = side; if (Gap(end, player, out _, out _) < end) continue;
                // the whole body, all the way out and back in: one that pulled out beside a parked pickup stood there across both lanes for good
                bool clear = true; for (float d = 0.8f; d < end + body.halfLen && clear; d += 0.8f) if (Hits(s + d)) clear = false; if (!clear) continue;
                abort = false; Passes++; return true;
            }
            passing = false; return false;
        }

        /// <summary>The whole body, at a place along the path, would touch another vehicle.</summary>
        bool Hits(float x)
        {
            Vector3 a = Point(x + Axle), b = Point(x - Axle), m = (a + b) * 0.5f, d = a - b; bool any = false; foreach (var o in near) if (o != null && Flat2(o.transform.position, m) < 90f) { any = true; break; }
            return any && RoadVehicle.Occupied(m, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, body.halfLen, body.halfW, go.transform, 0.12f);
        }

        bool RearFree(Vector3 player)
        {
            for (float d = body.halfLen; d < body.halfLen + 2.4f; d += 0.8f) { Vector3 q = Point(s - d); foreach (var o in near) if (o != null && o.Distance(q) < 1.1f) return false; foreach (var t in people) if (t != null && Flat2(q, t.position) < 2.5f) return false; if (Flat2(q, player) < 3.2f) return false; }
            return true;
        }

        public void Tick(float dt, Vector3 player)
        {
            scanT -= dt; if (scanT <= 0f) { scanT = 0.2f; Scan(player); }
            if (wait > 0f) { wait -= dt; cur = 0f; body.speed = 0f; body.waitsFor = null; blockT = 0f; Place(dt); return; }
            if (passing && Rel(pass1) < -(Ramp + body.halfLen)) passing = false;
            if (passing && abort && Rel(pass0) >= 0f) { passing = abort = false; backLeft = 0f; }

            if (backLeft > 0f)
            {
                bool ok = RearFree(player); float step = ok ? 1.6f * dt : 0f; if (ok && Hits(s - step) && !Hits(s)) { ok = false; step = 0f; } s = path.Wrap(s - step); backLeft -= ok ? step : dt * 4f; cur = 0f; body.speed = ok ? -1.6f : 0f; Place(dt);
                return;
            }

            float look = cur * cur / (2f * Brake) + 14f, gap = Gap(look, player, out var car, out bool person), limit = Mathf.Min(top, path.v[path.Index(s)]), want = limit;
            bool still = car != null && !car.traffic && Mathf.Abs(car.Speed) < 0.5f; float margin = still || (person && roomT > 0f) ? Ramp + 0.5f : person ? 3.5f : 2.2f; roomT -= dt; if (passing) margin = 1.2f;
            if (gap < float.MaxValue)
            {
                float lead = car != null ? Mathf.Max(0f, car.Speed * Vector3.Dot(car.transform.forward, go.transform.forward)) : 0f;
                want = Mathf.Min(want, Mathf.Sqrt(lead * lead + 2f * Brake * 0.8f * Mathf.Max(0f, gap - margin))); if (gap < margin + 0.2f && lead < 0.5f) want = 0f;
            }
            // give way before crossing the other lane
            foreach (var y in path.yields)
            {
                float d = path.Ahead(s, y.s) - body.halfLen; if (d > 22f || d < -body.halfLen || skipYield == y.s) continue;
                if (yieldT < 14f && Coming(y.zone)) { want = Mathf.Min(want, Mathf.Sqrt(2f * 3f * Mathf.Max(0f, d - 0.5f))); if (d < 1.2f) { want = 0f; yieldT += dt; } }
                else if (d < 1.5f) { skipYield = y.s; yieldT = 0f; }
            }
            if (skipYield >= 0f && path.Ahead(skipYield, s) > 12f && path.Ahead(skipYield, s) < path.length * 0.5f) skipYield = -1f;
            foreach (var st in path.stops)
            {
                float d = path.Ahead(s, st.s); if (d > path.length - 3f) d = 0f; if (skipStop == st.s) { if (d > 4f && d < path.length - 4f) skipStop = -1f; continue; }
                if (d < 20f) want = Mathf.Min(want, Mathf.Sqrt(2f * 2f * d) + 0.3f); if (d < 0.5f) { wait = st.seconds; skipStop = st.s; }
            }
            cur = Mathf.MoveTowards(cur, want, (want < cur ? (gap < 4f ? 9f : 6f) : 2.4f) * dt);
            if (gap < float.MaxValue) cur = Mathf.Min(cur, Mathf.Max(0f, gap - 0.4f) / Mathf.Max(0.02f, dt));   // never into it
            float ds = cur * dt; if (ds > 0f && Hits(s + ds) && !Hits(s)) { ds = 0f; cur = 0f; gap = 0f; }   // whatever the look-ahead missed: it stops short of it
            s = path.Wrap(s + ds); body.speed = cur; body.waitsFor = want < 0.5f ? car : null;

            bool held = cur < 0.4f && gap < float.MaxValue; blockT = held ? blockT + dt : Mathf.Max(0f, blockT - dt * 3f); stillT = cur < 0.2f ? stillT + dt : 0f; honkT -= dt;
            if (held && person && blockT > 5f && honkT <= 0f && Flat2(go.transform.position, player) < 12f * 12f) { honkT = 9f; Honk(); }
            if (held && !passing)
            {
                bool face = car != null && car.traffic && car.waitsFor == body;
                if (face && blockT > 3.5f && body.GetInstanceID() < car.GetInstanceID()) { backLeft = 7f; blockT = 0f; Backs++; }
                else if ((still && blockT > 2f) || (person && blockT > 8f) || blockT > 30f)
                {
                    if (!TryPass(gap, car, player) && gap < Ramp && RearFree(player) && TryPass(gap, car, player, true)) { roomT = 12f; backLeft = Ramp + 1.5f - gap; Backs++; blockT = Mathf.Max(0f, blockT - 1.5f); }
                }
            }
            else if (held && passing && blockT > 6f) { abort = true; backLeft = Mathf.Max(1f, 0.2f - Rel(pass0)); blockT = 2f; Backs++; }   // somebody came the other way: all the way back into its own lane
            if (stillT > 40f && Hidden(go.transform.position, player)) Move(player);
            Place(dt);
        }

        static bool Hidden(Vector3 p, Vector3 player) => (p - player).sqrMagnitude > 35f * 35f && !LC.Visible(p, 260f);

        /// <summary>Stuck for good and nobody looking: goes on from a free stretch of its loop, also out of sight.</summary>
        void Move(Vector3 player)
        {
            for (int k = 0; k < 24; k++)
            {
                float x = path.Wrap(s + path.length * (k + 1) / 25f); Vector3 p = path.At(x); if (!Hidden(p, player)) continue;
                if (!FreeAt(x)) continue; s = x; cur = 0f; passing = false; stillT = blockT = 0f; Moves++; Place(1f, true); return;
            }
            stillT = 20f;
        }

        public bool FreeAt(float x) { Vector3 p = path.At(x); foreach (var o in RoadVehicle.All) if (o != null && o != body && Flat2(o.transform.position, p) < 11f * 11f) return false; return true; }

        /// <summary>Stands on its two axles on the lane: the nose follows the road, it never turns on the spot.</summary>
        void Place(float dt, bool snap = false)
        {
            Vector3 a = Point(s + Axle), b = Point(s - Axle), m = (a + b) * 0.5f, d = a - b; if (d.sqrMagnitude < 0.01f) return;
            float h = Mathf.Sqrt(d.x * d.x + d.z * d.z); yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg; float pitch = Mathf.Clamp(-Mathf.Atan2(d.y, h) * Mathf.Rad2Deg, -14f, 14f);
            if (Lat(s) != 0f) m.y = Mathf.Max(m.y, WorldMap.RoadSurface(m.x, m.z));
            var rot = Quaternion.Euler(pitch, yaw, 0f); var t = go.transform; t.SetPositionAndRotation(m, snap ? rot : Quaternion.Slerp(t.rotation, rot, 1f - Mathf.Exp(-dt * 12f)));
        }

        void Honk()
        {
            if (horn == null)
            {
                int rate = 22050, n = (int)(rate * 0.55f); var data = new float[n];
                for (int i = 0; i < n; i++) { float t = i / (float)rate, w = t * Mathf.PI * 2f, env = Mathf.Clamp01(t * 60f) * Mathf.Clamp01((0.55f - t) * 25f); float x = 0f; for (int k = 1; k < 7; k++) x += (Mathf.Sin(w * 415f * k) + Mathf.Sin(w * 522f * k)) / (k * 1.3f); data[i] = x * 0.22f * env; }
                horn = Synth.Clip("buzina", data, rate, 0.5f);
            }
            AudioManager.At(horn, go.transform.position + Vector3.up, 0.45f, 0.04f, 5f, 60f);
        }
    }
}
