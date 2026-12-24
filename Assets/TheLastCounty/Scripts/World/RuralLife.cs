using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Life on the Estrada do Vale: traffic in both directions (sedans, SUVs, pickups, a patrol car, a utility van, a box
    /// truck and two semis) with speeds set by the road (canyon 50 km/h, valley up to 75 km/h, slower in bends, trucks
    /// slower still), cars that pull into the fuel station, the store, the diner, the garage and the truck stop and leave
    /// again, a reserve pool that swaps vehicles out of sight for variety, and the road occurrences (<see cref="RoadEvents"/>).
    /// Cost: one pool for the whole region, renderers hidden past 600 m, simplified movement past 350 m (every 4th frame,
    /// no terrain queries past 900 m), the valley's places streamed in and out by distance, their lamps culled at 150 m.
    /// The wheels are the same <see cref="CarWheels"/> pivots as Ashford's traffic (roll by distance, bicycle steering).
    /// </summary>
    public class RuralLife : MonoBehaviour
    {
        public static RuralLife I;

        public class Rider
        {
            public GameObject go; public RoadVehicle body; public string type; public bool truck; public float length = 4.6f;
            public Vector3[] pts; public float[] vmax; public int idx; public float cur, wait, yaw, topSpeed;
            public List<Vector3> detour; public List<float> detourWait; public int detourIdx; public int rejoinIdx;
            public bool reserve, shown = true; public Light head; public int frameSkip;
            public string lastStop;
            public float travelled;
            /// <summary>Seconds held back by another rider, and seconds left ignoring the others to get out of a standoff.</summary>
            public float riderBlockedT, unjamT;
        }

        readonly List<Rider> riders = new List<Rider>();
        readonly List<Rider> reserve = new List<Rider>();
        Vector3[] loop; float[] loopV; int halfCount, westCount;
        Rng rng = new Rng(4402);
        int frame;
        public RoadEvents Events { get; private set; }

        /// <summary>Tests: every vehicle on the road now.</summary>
        /// <summary>Tests: east-end turns made out of the player's sight (a lane change, no U-turn).</summary>
        public int EastTurnsHidden { get; private set; }
        /// <summary>Tests: times a rider waited on the east-end shoulder for the player to clear its turn.</summary>
        public int EastWaits { get; private set; }
        /// <summary>Tests: rider updates held back by the player's truck standing in the lane.</summary>
        public int TruckWaits { get; private set; }
        /// <summary>Tests: standoffs between two riders broken by letting one drive on.</summary>
        public int Unjams { get; private set; }
        public IEnumerable<Rider> Riders { get { foreach (var r in riders) yield return r; } }
        public int ReserveCount => reserve.Count;
        public int StopsMade { get; private set; }
        public int Swaps { get; private set; }
        public int DetoursStarted { get; private set; }
        /// <summary>Tests: true for the J1 to J2 direction (toward Ashford), false for the way back.</summary>
        public bool TowardAshford(Rider r) => r.detour != null ? r.rejoinIdx < halfCount : r.idx < halfCount;
        /// <summary>Tests: true while the vehicle is pulling into or out of a place.</summary>
        public static bool InDetour(Rider r) => r.detour != null;

        // ------------------------------------------------------------------ setup

        public static RuralLife Create(Transform parent, WorldRefs refs)
        {
            if (refs == null || refs.valleyRoot == null || WorldMap.ValleyRoute == null) return null;
            var go = new GameObject("RuralLife");
            go.transform.SetParent(parent, false);
            var rl = go.AddComponent<RuralLife>();
            rl.Init(refs);
            return rl;
        }

        WorldRefs R;
        struct Stop { public string poi; public Vector3 spot; public float yaw, s, wait; public bool trucks; }
        readonly List<Stop> stops = new List<Stop>();

        void Init(WorldRefs refs)
        {
            I = this; R = refs;
            BuildLoop();
            passQuiet = PassBusy();
            foreach (var sp in refs.valleySpots)
            {
                float w = sp.kind == "bomba" ? 16f : sp.kind == "caminhao" ? 45f : sp.kind == "estacionamento" ? 30f : -1f;
                if (w < 0f) continue;
                var poi = WorldMap.PoiById(sp.poi);
                if (poi == null || poi.id == "mirante" && sp.kind != "estacionamento") continue;
                if (poi.id == "prainha") continue;   // a shoulder pull-off on the river bank: the straight detour would cross the bank
                stops.Add(new Stop { poi = sp.poi, spot = sp.pos, yaw = sp.yaw, s = poi.s, wait = w, trucks = sp.kind == "caminhao" });
            }
            // the moving pool: who is on the road and who waits out of sight to take a turn
            var types = new (string t, Material m)[]
            {
                ("Car", WM.CarBlue), ("Car", WM.CarWhite), ("Pickup", WM.CarRed), ("Car", WM.CarRed), ("Semi", WM.CarBlue), ("Pickup", WM.CarWhite),
                ("Van", WM.White), ("Car", WM.CarWhite), ("BoxTruck", WM.CarWhite), ("PoliceCar", WM.CarPolice), ("Semi", WM.CarRed), ("Car", WM.CarBlue),
                ("Pickup", WM.CarBlue), ("Car", WM.CarRed),
            };
            const int onRoad = 10;
            for (int i = 0; i < types.Length; i++)
            {
                int start = (i * loop.Length / onRoad + rng.Range(0, 6)) % loop.Length;
                if (passQuiet && OnPassStretch(start)) start = westCount + 2 + i * 9;
                var r = Make(types[i].t, types[i].m, start);
                if (r == null) continue;
                if (i < onRoad) riders.Add(r);
                else { r.reserve = true; r.go.SetActive(false); reserve.Add(r); }
            }
            Physics.SyncTransforms();
            ExternalWorldDressing.DressTraffic(transform);
            Events = new RoadEvents(this, transform);
            CollectStreaming();
            Debug.Log("[Vale] tráfego: " + riders.Count + " na estrada, " + reserve.Count + " na reserva, laço de " + loop.Length + " pontos; " + stops.Count + " paradas");
        }

        Rider Make(string type, Material paint, int start)
        {
            Vector3 p = loop[start];
            GameObject go; float len; bool truck = false;
            switch (type)
            {
                case "Semi": go = RuralVehicles.Build(transform, p, 0f, RuralVehicles.Kind.Semi, paint, true); len = 16.4f; truck = true; break;
                case "BoxTruck": go = RuralVehicles.Build(transform, p, 0f, RuralVehicles.Kind.BoxTruck, paint, true); len = 7.8f; truck = true; break;
                case "Van": go = RuralVehicles.Build(transform, p, 0f, RuralVehicles.Kind.Van, paint, true); len = 5.3f; break;
                default: go = Props.Car(transform, p, 0f, paint, type == "PoliceCar", false, type == "Pickup", false); len = type == "Pickup" ? 5.8f : 4.7f; break;
            }
            if (go == null) return null;
            float top = truck ? 0.8f : type == "Van" ? 0.9f : 1f;
            var r = new Rider { go = go, type = type, truck = truck, length = len, pts = loop, vmax = loopV, idx = (start + 1) % loop.Length, topSpeed = top };
            if (SoundBank.I != null && SoundBank.I.EngineIdle != null)
            {
                var src = go.AddComponent<AudioSource>();
                src.clip = SoundBank.I.EngineIdle; src.loop = true; src.spatialBlend = 1f; src.volume = truck ? 0.4f : 0.26f;
                src.minDistance = 3f; src.maxDistance = truck ? 60f : 38f; src.rolloffMode = AudioRolloffMode.Linear; src.dopplerLevel = 0f;
                src.pitch = truck ? 0.7f : 0.9f;
                src.Play();
            }
            r.body = RoadVehicle.Tag(go, len, truck ? 1.25f : 0.95f, true);
            Vector3 d = loop[(start + 1) % loop.Length] - p; d.y = 0f;
            r.yaw = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg;
            go.transform.rotation = Quaternion.Euler(0f, r.yaw, 0f);
            return r;
        }

        /// <summary>
        /// One closed lane loop: Route 9 from the west side of the pass to J1, the valley road to J2 and a short way
        /// toward the bridge (right lane), then the same way back (the other lane). Each point carries its speed limit.
        /// </summary>
        /// <summary>Where the loop turns back on Route 9 east of the valley junction (past the Ash bridge).</summary>
        public const float EastEnd = 752f;

        void BuildLoop()
        {
            var r9 = WorldMap.Roads[0];
            var path = new List<Vector2>();
            // Route 9 from x 470 to J1
            for (float x = 470f; x < WorldMap.ValleyJ1.x - 6f; x += 8f) { WorldMap.DistanceToRoad(new Vector2(x, 40f), r9, out Vector2 q); path.Add(q); }
            westCount = path.Count;
            foreach (var p in WorldMap.ValleyRoute) path.Add(p);
            // J2 over the Ash bridge (667..713) to x 752: the turn at the east end happens on land, clear of the bridge
            // and short of Ashford's own traffic (x 780 on); it used to be at x 664, where a semi turning across both
            // lanes blocked the bridge's mouth
            for (float x = WorldMap.ValleyJ2.x + 6f; x <= EastEnd; x += 7f) { WorldMap.DistanceToRoad(new Vector2(x, 30f), r9, out Vector2 q); path.Add(q); }
            var fwd = Lane(path, 2.1f);
            // the east end: pull onto the right shoulder first, so a car or a semi that waits there to turn waits off the road
            {
                // in 14 m of ramp and 14 m straight along the verge: with the last point alone off the road a 16 m semi stopped
                // at 36 degrees with its tail across the right lane, and waited there for as long as the player was behind it
                float full = r9.width * 0.5f + 1.3f;
                for (int k = 0; k < 4; k++)
                {
                    int i = fwd.Count - 1 - k; Vector2 pe = path[i], de = (pe - path[i - 1]).normalized;
                    Vector2 q = pe + new Vector2(de.y, -de.x) * (k < 3 ? full : (2.1f + full) * 0.5f);
                    fwd[i] = new Vector3(q.x, WorldMap.RoadSurface(q.x, q.y) + 0.12f, q.y);
                }
            }
            path.Reverse();
            var back = Lane(path, 2.1f);
            var all = new List<Vector3>(fwd); halfCount = fwd.Count; all.AddRange(back);
            loop = all.ToArray();
            loopV = new float[loop.Length];
            for (int i = 0; i < loop.Length; i++)
            {
                Vector3 a = loop[(i - 2 + loop.Length) % loop.Length], b = loop[i], c = loop[(i + 2) % loop.Length];
                Vector3 u = b - a, v = c - b; u.y = 0f; v.y = 0f;
                float turn = Vector3.Angle(u, v) * Mathf.Deg2Rad;
                float radius = (u.magnitude + v.magnitude) * 0.5f / Mathf.Max(0.001f, turn);
                float limit = b.z > -735f ? 13.9f : 20.8f;   // 50 km/h in the canyons and on Route 9's pass, 75 km/h on the valley floor
                // the two ends are U-turns: crawl
                if (i < 2 || Mathf.Abs(i - halfCount) < 2 || i > loop.Length - 3) limit = 4f;
                loopV[i] = Mathf.Min(limit, Mathf.Sqrt(2.6f * radius));
            }
            // brake ahead of the bends (2.5 m/s²)
            for (int pass = 0; pass < 2; pass++)
                for (int i = loop.Length - 1; i >= 0; i--)
                {
                    int n = (i + 1) % loop.Length;
                    float ds = Vector3.Distance(loop[i], loop[n]);
                    loopV[i] = Mathf.Min(loopV[i], Mathf.Sqrt(loopV[n] * loopV[n] + 2f * 2.5f * ds));
                }
        }

        static List<Vector3> Lane(List<Vector2> path, float offset)
        {
            var o = new List<Vector3>();
            for (int i = 0; i < path.Count; i++)
            {
                Vector2 d = (i + 1 < path.Count ? path[i + 1] - path[i] : path[i] - path[i - 1]).normalized;
                Vector2 right = new Vector2(d.y, -d.x);
                Vector2 q = path[i] + right * offset;
                o.Add(new Vector3(q.x, WorldMap.RoadSurface(q.x, q.y) + 0.12f, q.y));
            }
            return o;
        }

        /// <summary>Lane point index nearest to a route arc length, in the half of the loop going this way (+1 J1->J2, -1 back).</summary>
        public int LoopIndexAt(float s, int dirSign)
        {
            Vector2 p = WorldMap.ValleyPoint(s, out _);
            int best = 0; float bd = float.MaxValue;
            int a = dirSign > 0 ? 0 : halfCount, b = dirSign > 0 ? halfCount : loop.Length;
            for (int i = a; i < b; i++) { float d = (new Vector2(loop[i].x, loop[i].z) - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            return best;
        }

        // ------------------------------------------------------------------ streaming of the valley's places

        class Stream { public Renderer[] rends; public Light[] lights; public Vector2 c; public bool shown = true; }
        readonly List<Stream> streams = new List<Stream>();
        Light[] interiorLights;
        float streamT;

        void CollectStreaming()
        {
            var night = new HashSet<Light>(Props.NightLights);
            var emis = new HashSet<Renderer>(Props.NightEmissives);
            foreach (var root in R.valleyPoiRoots)
            {
                if (root == null) continue;
                var poi = WorldMap.PoiById(root.name.Replace("Vale_", ""));
                var rs = new List<Renderer>();
                foreach (var r in root.GetComponentsInChildren<Renderer>(true)) if (r.enabled && !emis.Contains(r)) rs.Add(r);
                streams.Add(new Stream { rends = rs.ToArray(), c = poi != null ? poi.pos : new Vector2(root.position.x, root.position.z) });
            }
            var ls = new List<Light>();
            foreach (var l in R.valleyRoot.GetComponentsInChildren<Light>(true)) if (!night.Contains(l)) ls.Add(l);
            interiorLights = ls.ToArray();
        }

        void UpdateStreaming(Vector3 cam)
        {
            Vector2 c = new Vector2(cam.x, cam.z);
            foreach (var s in streams)
            {
                float d = Vector2.Distance(c, s.c);
                bool want = s.shown ? d < 450f : d < 400f;
                if (want == s.shown) continue;
                s.shown = want;
                foreach (var r in s.rends) if (r != null) r.enabled = want;
            }
            foreach (var l in interiorLights) if (l != null) { bool on = (l.transform.position - cam).sqrMagnitude < DayNight.LampLightRange * DayNight.LampLightRange; if (l.enabled != on) l.enabled = on; }
        }

        /// <summary>Tests: places currently hidden by distance.</summary>
        public int HiddenPlaces { get { int n = 0; foreach (var s in streams) if (!s.shown) n++; return n; } }

        // ------------------------------------------------------------------ update

        void Update()
        {
            var cam = Camera.main;
            if (cam == null) return;
            Vector3 cp = cam.transform.position;
            float dt = Time.deltaTime;
            frame++;
            streamT -= dt;
            if (streamT <= 0f) { streamT = 0.5f; UpdateStreaming(cp); }
            var pc = PlayerController.I;
            Vector3 player = pc != null ? pc.transform.position : cp;
            bool night = DayNight.I != null && DayNight.I.Night01 > 0.3f;
            passT -= dt;
            if (passT <= 0f) { passT = 1f; passQuiet = PassBusy(); }
            for (int i = 0; i < riders.Count; i++) UpdateRider(riders[i], dt, player, cp, night);
            Events?.Update(dt, player, cp);
        }

        /// <summary>The first vehicle standing or driving in this rider's lane, looking along its next points as far as it needs to stop.</summary>
        RoadVehicle LaneAhead(Rider c, Vector3 pos, Vector3 tgt, bool inDetour, bool near, out float gap)
        {
            float half = c.length * 0.5f, look = half + c.cur * c.cur / 8f + 7f; gap = float.MaxValue; laneNear.Clear();
            foreach (var o in RoadVehicle.All)
            {
                if (o == null || o == c.body || (!near && !o.traffic)) continue; float dx = o.transform.position.x - pos.x, dz = o.transform.position.z - pos.z, r = look + o.halfLen + 2f; if (dx * dx + dz * dz > r * r) continue;
                if (inDetour && !o.traffic) continue;   // a lot is full of parked cars: only the ones that move matter there
                laneNear.Add(o);
            }
            if (laneNear.Count == 0) return null;
            Vector3 a = pos, b = tgt; int k = c.idx; float run = 0f, hw = c.body.halfW + 0.1f;
            for (int i = 0; i < 12 && run < look; i++)
            {
                Vector3 d = b - a; d.y = 0f; float l = d.magnitude; if (l > 0.01f) d /= l;
                for (float x = 0f; x < l && run + x < look; x += 1f) { if (run + x < half) continue; Vector3 q = a + d * x; foreach (var o in laneNear) if (o.Distance(q) < hw) { gap = run + x - half; return o; } }
                run += l; a = b; if (inDetour) { a = b; b = a + d * 6f; } else { k = (k + 1) % c.pts.Length; b = c.pts[k]; }
            }
            return null;
        }
        readonly List<RoadVehicle> laneNear = new List<RoadVehicle>();

        /// <summary>Times a rider stood still instead of stepping into the player's truck.</summary>
        public int TruckHolds;

        /// <summary>Would this step put the rider inside the player's truck? It is moved by hand: at a low frame rate one step is metres long, and
        /// landing inside the truck throws it into the air. Moving away from it is always allowed.</summary>
        static bool IntoTruck(Rider c, Vector3 from, Vector3 to)
        {
            var truck = Vehicle.PlayerTruck; if (truck == null || !truck.gameObject.activeInHierarchy) return false;
            var tt = truck.transform; Vector3 tp = tt.position; float reach = c.length * 0.5f + 4f + Vector3.Distance(from, to); if ((tp - from).sqrMagnitude > reach * reach || (tp - to).sqrMagnitude >= (tp - from).sqrMagnitude && Vector3.Distance(from, to) < 1f) return false;
            Vector3 f = Quaternion.Euler(0f, c.yaw, 0f) * Vector3.forward; float half = c.length * 0.5f, hw = c.body.halfW + 0.15f; int steps = Mathf.Max(1, Mathf.CeilToInt(Vector3.Distance(from, to)));
            for (int s = 1; s <= steps; s++)
            {
                Vector3 at = Vector3.Lerp(from, to, s / (float)steps); if ((tp - at).sqrMagnitude >= (tp - from).sqrMagnitude) continue;
                for (int k = 0; k <= 4; k++)
                {
                    Vector3 l = Quaternion.Inverse(tt.rotation) * (at + f * Mathf.Lerp(-half, half, k / 4f) - tp);
                    if (Mathf.Abs(l.x) < 1f + hw && Mathf.Abs(l.z) < 2.75f + 0.15f) return true;
                }
            }
            return false;
        }

        void UpdateRider(Rider c, float dt, Vector3 player, Vector3 cam, bool night)
        {
            if (c.go == null) return;
            Vector3 pos = c.go.transform.position;
            float camD = (pos - cam).sqrMagnitude;
            // level of detail: full near the camera, every 4th frame farther, coarse and invisible far away
            int skip = camD < 350f * 350f ? 1 : camD < 900f * 900f ? 4 : 10;
            bool show = camD < 600f * 600f;
            if (show != c.shown) { c.shown = show; foreach (var r in c.go.GetComponentsInChildren<Renderer>()) r.enabled = show; }
            Lamps(c, night && show, cam);
            if ((frame + c.go.GetInstanceID()) % skip != 0) return;
            dt *= skip;
            if (c.wait > 0f) { c.wait -= dt; c.cur = 0f; c.body.speed = 0f; return; }
            if (passQuiet && OnPassStretch(c.idx) && c.detour == null && OutOfSight(pos, cam)) { Jump(c, westCount); return; }

            bool inDetour = c.detour != null;
            Vector3 tgt = inDetour ? c.detour[c.detourIdx] : c.pts[c.idx];
            Vector3 dir = tgt - pos; dir.y = 0f;
            float dist = dir.magnitude;
            Vector3 fwd = c.go.transform.forward;
            bool blocked = false;
            if (skip == 1)
            {
                Vector3 toP = player - pos; toP.y = 0f;
                float ahead = Vector3.Dot(fwd, toP), side = Mathf.Abs(Vector3.Dot(c.go.transform.right, toP));
                if (ahead > 0f && ahead < c.length * 0.5f + 9f && side < 2.6f) blocked = true;
            }
            // the player's truck left in the lane, near the camera or not (the riders are moved by hand: driving through
            // its rigidbody would throw it off the road and wreck it)
            if (!blocked && Vehicle.PlayerTruck != null && !Vehicle.PlayerTruck.Driving && Vehicle.PlayerTruck.gameObject.activeInHierarchy)
            {
                Vector3 toT = Vehicle.PlayerTruck.transform.position - pos; toT.y = 0f;
                float at = Vector3.Dot(fwd, toT), st = Mathf.Abs(Vector3.Dot(c.go.transform.right, toT));
                if (at > 0f && at < c.length * 0.5f + 12f && st < 2.6f) { blocked = true; TruckWaits++; }
            }
            // everything else on wheels ahead along the lane (the other riders, Ashford's cars, the staged ones), from as far as it
            // takes to stop: the old rule braked 5 m before the next bumper at any speed, and ran into it
            bool byRider = false; float gap = float.MaxValue, lead = 0f;
            if (!blocked)
            {
                var o = LaneAhead(c, pos, tgt, inDetour, skip == 1, out gap); byRider = o != null;
                if (o != null)
                {
                    lead = Mathf.Max(0f, o.Speed * Vector3.Dot(o.transform.forward, fwd)); c.body.waitsFor = o;
                    // two riders facing each other, or something left standing in the lane: after a while this one drives on. One that
                    // queues behind another in the same lane keeps its place (it used to drive into it at the east end)
                    bool same = o.traffic && Vector3.Dot(o.transform.forward, fwd) > 0.3f;
                    if (gap < 5f && c.cur < 0.5f && !same) c.riderBlockedT += dt; if (c.riderBlockedT > (o.traffic ? 6f : 14f)) { c.riderBlockedT = 0f; c.unjamT = 5f; Unjams++; }
                }
                else { c.riderBlockedT = 0f; c.body.waitsFor = null; }
            }
            c.unjamT = Mathf.Max(0f, c.unjamT - dt); if (c.unjamT > 0f) { byRider = false; gap = float.MaxValue; }
            float limit = inDetour ? 5f : c.vmax[c.idx] * c.topSpeed;
            float want = blocked ? 0f : byRider ? Mathf.Min(limit, Mathf.Sqrt(lead * lead + 2f * 4f * Mathf.Max(0f, gap - 3f))) : limit;
            c.cur = Mathf.MoveTowards(c.cur, want, (want < c.cur ? 6f : (c.truck ? 1.2f : 2.2f)) * dt);
            c.body.speed = c.cur; float step = c.cur * dt;
            c.travelled += step;
            if (dist <= Mathf.Max(step, 0.4f))
            {
                pos = tgt;
                if (inDetour)
                {
                    float w = c.detourWait[c.detourIdx];
                    c.detourIdx++;
                    if (w > 0f) { c.wait = w; StopsMade++; }
                    if (c.detourIdx >= c.detour.Count) { c.detour = null; c.idx = c.rejoinIdx; }
                }
                else
                {
                    c.idx = (c.idx + 1) % c.pts.Length;
                    bool turn = c.idx == 0 || c.idx == halfCount;
                    // nobody sees the east end: cross to the other lane at once instead of a slow U-turn in the road
                    if (c.idx == halfCount)
                    {
                        if (OutOfSight(pos, cam) && OutOfSight(loop[halfCount], cam)) { Jump(c, halfCount); pos = c.go.transform.position; EastTurnsHidden++; }
                        // in sight with the player close: wait on the shoulder and turn once they are past or gone
                        else if ((player - pos).sqrMagnitude < 60f * 60f) { c.idx = halfCount - 1; c.wait = 1f; c.cur = 0f; turn = false; EastWaits++; }
                    }
                    if (turn) TurnedAround(c, cam);
                    // the pass is a mission scene right now: turn back at the junction instead of driving into it
                    if (passQuiet && c.idx == loop.Length - westCount) { c.cur = 0f; if (OutOfSight(pos, cam)) Jump(c, westCount); else c.idx = loop.Length - westCount - 1; }
                    TryStop(c);
                }
            }
            else pos += dir / dist * step;
            if (dist > 0.2f) c.yaw = Mathf.Atan2(dir.x, dir.z) * Mathf.Rad2Deg;
            if (skip == 1 && IntoTruck(c, c.go.transform.position, pos)) { pos = c.go.transform.position; c.cur = 0f; c.body.speed = 0f; TruckHolds++; }
            // always on the road surface: far cars (skip 10) used to keep the straight line between two loop points,
            // up to ~0.6 m above or into a hilly road (one height lookup every 10 frames is cheap)
            pos.y = WorldMap.RoadSurface(pos.x, pos.z) + 0.1f;
            // near and (almost) stopped, e.g. pulled onto a shoulder or a lot: the four wheels on the real ground (terrain or
            // asphalt by raycast), with roll. Off the asphalt the road-height function sits above a sloping verge, and the car
            // used to hang over the grass with one side in the air.
            if (skip == 1 && c.cur < 1.5f)
            {
                float hl = Mathf.Clamp(c.length * 0.31f, 1.3f, 4.5f), ht = c.truck ? 1.0f : 0.8f;
                Props.CarPose(pos, c.yaw, hl, ht, c.go.transform, out float gy, out var grot);
                pos.y = gy;
                c.go.transform.position = pos;
                c.go.transform.rotation = Quaternion.Slerp(c.go.transform.rotation, grot, dt * 4f);
                return;
            }
            c.go.transform.position = pos;
            float pitch = skip == 1 ? Pitch(pos, c.yaw, c.length) : 0f;
            c.go.transform.rotation = skip == 1 ? Quaternion.Slerp(c.go.transform.rotation, Quaternion.Euler(pitch, c.yaw, 0f), dt * 3f) : Quaternion.Euler(pitch, c.yaw, 0f);
        }

        // ------------------------------------------------------------------ the Crow Pass belongs to the story

        bool passQuiet; float passT;
        /// <summary>Tests: true while the rural traffic keeps off Route 9 west of the valley junction.</summary>
        public bool PassQuiet => passQuiet;

        /// <summary>
        /// Route 9 between the pass and the valley junction carries rural traffic only while no story happens there:
        /// not during Chapter 3's ambush scene (Ortega's car across the road until the witness is safe), and not while
        /// any hostile is within 250 m of the pass.
        /// </summary>
        static bool PassBusy()
        {
            if (GameEvents.Has("rosa_blackwood") && !GameEvents.Has("c3w_safe")) return true;
            Vector2 pass = WorldMap.CrowPass;
            foreach (var e in EnemyBase.All)
            {
                if (e == null || !e.gameObject.activeInHierarchy) continue;
                Vector3 q = e.transform.position;
                if ((new Vector2(q.x, q.z) - pass).sqrMagnitude < 250f * 250f) return true;
            }
            return false;
        }

        bool OnPassStretch(int i) => i < westCount || i >= loop.Length - westCount;

        /// <summary>Tests: the first vehicle of a type, sent to drive the last points before the east end; null if none is on the road.</summary>
        public Rider SendToEastEnd(string type)
        {
            foreach (var r in riders) if (r.type == type && r.go != null)
                {
                    // whoever waits there goes on first: the shoulder holds one lorry, the next one queues behind it
                    int k = 40; foreach (var o in riders) if (o != r && o.go != null && o.go.transform.position.x > EastEnd - 90f) { o.wait = 0f; Jump(o, (halfCount + k) % loop.Length); k += 6; }
                    r.wait = 0f; Jump(r, halfCount - 5); return r;
                }
            return null;
        }
        /// <summary>Tests: true while it waits on the east-end shoulder.</summary>
        public bool WaitsAtEastEnd(Rider r) => r.idx == halfCount - 1 && r.wait > 0f && r.cur <= 0f;

        static bool OutOfSight(Vector3 p, Vector3 cam)
        {
            Vector3 d = p - cam;
            if (d.sqrMagnitude > 260f * 260f) return true;
            var c = Camera.main;
            return c != null && d.sqrMagnitude > 50f * 50f && Vector3.Dot(c.transform.forward, d.normalized) < 0.2f;
        }

        void Jump(Rider c, int idx)
        {
            Vector3 p = loop[idx], n = loop[(idx + 1) % loop.Length] - p; n.y = 0f;
            c.idx = (idx + 1) % loop.Length; c.cur = 0f; c.detour = null;
            c.yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg;
            c.go.transform.SetPositionAndRotation(p, Quaternion.Euler(0f, c.yaw, 0f));
        }

        /// <summary>Nose angle from the road under the axles (the road surface spans the creeks: never the carved bed).</summary>
        static float Pitch(Vector3 p, float yaw, float length)
        {
            float half = Mathf.Clamp(length * 0.35f, 1.4f, 5f);
            Vector3 f = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * half;
            float hf = WorldMap.RoadSurface(p.x + f.x, p.z + f.z), hr = WorldMap.RoadSurface(p.x - f.x, p.z - f.z);
            return Mathf.Clamp(-Mathf.Atan2(hf - hr, 2f * half) * Mathf.Rad2Deg, -12f, 12f);
        }

        /// <summary>At a loop end (out of sight): sometimes a reserve vehicle takes this one's place.</summary>
        void TurnedAround(Rider c, Vector3 cam)
        {
            if (reserve.Count == 0 || (c.go.transform.position - cam).sqrMagnitude < 250f * 250f || !rng.Chance(0.35f)) return;
            var n = reserve[rng.Range(0, reserve.Count)];
            reserve.Remove(n);
            n.go.SetActive(true);
            n.go.transform.SetPositionAndRotation(c.go.transform.position, c.go.transform.rotation);
            n.idx = c.idx; n.yaw = c.yaw; n.cur = 0f; n.wait = 0f; n.detour = null; n.reserve = false; n.lastStop = null;
            n.shown = true; foreach (var r in n.go.GetComponentsInChildren<Renderer>()) r.enabled = true;   // the next update hides it again if far
            riders[riders.IndexOf(c)] = n;
            c.go.SetActive(false); c.reserve = true; c.detour = null;
            reserve.Add(c);
            Swaps++;
        }

        /// <summary>Passing the entrance of a place: a third of the drivers pull in, stop, and drive back out.</summary>
        void TryStop(Rider c)
        {
            int dirSign = c.idx < halfCount ? 1 : -1;
            Vector3 p = c.pts[c.idx];
            foreach (var st in stops)
            {
                if (st.trucks != c.truck) continue;   // semis and the box truck use the truck stop, everyone else the lots
                if (c.lastStop == st.poi) continue;
                var poi = WorldMap.PoiById(st.poi);
                Vector2 rp = poi.roadPt;
                // 18 m before the entrance, in this direction of travel
                Vector2 before = rp - poi.roadDir * dirSign * 18f;
                if ((new Vector2(p.x, p.z) - before).sqrMagnitude > 7f * 7f) continue;
                c.lastStop = st.poi;
                if (!rng.Chance(c.type == "PoliceCar" ? 0.15f : 0.33f)) return;
                Vector2 toPlace = (poi.pos - rp).normalized;
                Vector2 mouth = rp + toPlace * (WorldMap.ValleyRoadWidth * 0.5f + 5f);
                Vector2 spot = new Vector2(st.spot.x, st.spot.z);
                Vector2 f = new Vector2(Mathf.Sin(st.yaw * Mathf.Deg2Rad), Mathf.Cos(st.yaw * Mathf.Deg2Rad));
                var d = new List<Vector3>(); var w = new List<float>();
                void Add(Vector2 q, float wait) { d.Add(new Vector3(q.x, WorldMap.RoadSurface(q.x, q.y) + 0.1f, q.y)); w.Add(wait); }
                Add(rp - poi.roadDir * dirSign * 4f + toPlace * 1.5f, 0f);
                Add(mouth, 0f);
                Add(spot - f * 6f, 0f);
                Add(spot, st.wait * rng.Range(0.6f, 1.4f));
                Vector2 right = new Vector2(f.y, -f.x);
                Add(spot + f * 2f + right * 5f, 0f);
                Add(mouth + poi.roadDir * dirSign * 6f, 0f);
                int rejoin = LoopIndexAt(poi.s + dirSign * 26f, dirSign);
                c.detour = d; c.detourWait = w; c.detourIdx = 0; c.rejoinIdx = rejoin;
                DetoursStarted++;
                return;
            }
        }

        // ------------------------------------------------------------------ lamps

        void Lamps(Rider c, bool on, Vector3 cam)
        {
            bool near = on && (c.go.transform.position - cam).sqrMagnitude < DayNight.LampLightRange * DayNight.LampLightRange;
            if (c.head == null && !near) return;
            if (c.head == null)
            {
                var anchor = c.go.transform.Find("FrontAnchor");
                Vector3 local;
                if (anchor != null) local = anchor.localPosition;
                else
                {
                    var b = new Bounds(); bool any = false;
                    foreach (var mf in c.go.GetComponentsInChildren<MeshFilter>())
                    {
                        if (mf.sharedMesh == null) continue;
                        var wb = mf.GetComponent<Renderer>() != null ? mf.GetComponent<Renderer>().bounds : default;
                        Vector3 mn = c.go.transform.InverseTransformPoint(wb.min), mx = c.go.transform.InverseTransformPoint(wb.max);
                        var lb = new Bounds((mn + mx) * 0.5f, Vector3.zero); lb.Encapsulate(mn); lb.Encapsulate(mx);
                        if (!any) { b = lb; any = true; } else b.Encapsulate(lb);
                    }
                    local = new Vector3(0f, 0.75f, any ? b.max.z + 0.15f : 2.4f);
                }
                var lgo = new GameObject("TrafficHeadlight");
                lgo.transform.SetParent(c.go.transform, false);
                lgo.transform.localPosition = local; lgo.transform.localRotation = Quaternion.Euler(8f, 0f, 0f);
                var l = lgo.AddComponent<Light>();
                l.type = LightType.Spot; l.range = c.truck ? 38f : 30f; l.spotAngle = 75f; l.intensity = 45f; l.color = new Color(1f, 0.95f, 0.85f); l.shadows = LightShadows.None;
                c.head = l;
            }
            if (c.head.enabled != near) c.head.enabled = near;
        }
    }
}
