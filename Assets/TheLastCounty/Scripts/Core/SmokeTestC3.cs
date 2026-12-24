using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Chapter 3 part of the smoke test: an old chapter-2 save continuing into chapter 3, the drive over the Crow Pass and
    /// the Ash bridge (real truck physics), area streaming between the towns, Ashford's ground/traffic/frame time,
    /// save round-trips in Ashford, Brandt's surrender, and every chapter 3 interrogation driven through the real UI.
    /// </summary>
    public partial class SmokeTest
    {
        static readonly string[] Chapter3Ids =
        {
            "voss", "mercer", "okafor", "ortega", "reed", "ellen", "doyle", "rosa", "brandt", "sal", "gus", "henry",
            "peggy", "danny", "paul", "pike", "guard0", "guard1", "ash_m0", "ash_m1", "ash_m2", "ash_f0", "ash_f1", "ash_f2",
            "ash_farmer", "ash_farmwife", "ash_butcher", "ash_carpenter", "ash_guard", "ash_guardf", "ash_clerk", "ash_traveler", "ash_postman",
        };

        static bool c3Compat, c3Travel, c3Ashford, c3Estate, c3Brandt, c3Voss;

        static IEnumerator Chapter3Hooks(MissionManager mm, string shots)
        {
            var cur = mm.Current;
            if (cur == null) yield break;
            if (!c3Compat && cur.id == "c3_arrive" && mm.stepIndex == 0)
            {
                c3Compat = true;
                yield return OldSaveCheck(mm);
            }
            if (!c3Travel && cur.id == "c3_arrive" && mm.stepIndex == 1)
            {
                c3Travel = true;
                yield return Wait(0.5f);
                yield return TravelCheck();
            }
            if (!c3Ashford && cur.id == "c3_reed" && mm.stepIndex == 0)
            {
                c3Ashford = true;
                yield return Wait(1f);
                GroundAudit("ashford");
                SaveRoundTrip("c3_reed");
                yield return Wait(1f);
                for (int q = 2; q >= 0; q--)
                {
                    GraphicsQuality.Apply(q);
                    yield return PerfSample("ashford_main_" + GraphicsQuality.Names[q], new Vector2(846f, 17f), new Vector2(940f, 22f));
                }
                GraphicsQuality.Apply(GraphicsQuality.Balanced);
                if (!string.IsNullOrEmpty(shots)) yield return AshfordShots(shots);
            }
            if (!c3Estate && cur.id == "c3_estate" && mm.stepIndex == 1)
            {
                c3Estate = true;
                SaveRoundTrip("c3_estate");
                yield return Wait(1f);
            }
            if (!c3Brandt && cur.id == "c3_siege" && mm.stepIndex == 3)
            {
                c3Brandt = true;
                yield return Wait(1f);
                EnemyBase brandt = null;
                foreach (var e in EnemyBase.All) if (e != null && e.IsAlive && e.name == "KarlBrandt") brandt = e;
                if (brandt == null) Debug.LogError("TLC_SMOKE c3 brandt not spawned");
                else
                {
                    brandt.TakeDamage(new DamageInfo { amount = brandt.maxHealth * 0.75f, point = brandt.transform.position + Vector3.up, direction = Vector3.forward, source = PlayerController.I.gameObject });
                    yield return Wait(1f);
                    bool ok = GameEvents.Has("brandt_surrendering");
                    Debug.Log("TLC_SMOKE c3 brandt hp=" + (brandt != null ? brandt.health.ToString("0") : "gone") + " surrendered=" + ok + " deaths=" + (GameManager.I != null ? GameManager.I.Deaths : -1) + " state=" + (GameManager.I != null ? GameManager.I.State.ToString() : "-"));
                    if (!ok) Debug.LogError("TLC_SMOKE c3 brandt did not surrender");
                }
            }
            if (!c3Voss && cur.id == "c3_voss" && mm.stepIndex == 1)
            {
                c3Voss = true;
                foreach (var ev in new[] { "w_crates", "r_testimony", "v_photos" }) Cases.Collect(ev);
                yield return DriveInterrogation(mm.DebugInterrogation("voss"), "voss", 3);
                if (!GameEvents.Has("voss_talked")) Debug.LogError("TLC_SMOKE c3 voss interrogation did not close");
            }
        }

        /// <summary>A save written when chapter 2 was the end of the game resumes at the start of chapter 3.</summary>
        static IEnumerator OldSaveCheck(MissionManager mm)
        {
            SaveSystem.SaveNow(true);
            var d = SaveSystem.ReadFile();
            if (d == null) { Debug.LogError("TLC_SMOKE c3 compat: save not written"); yield break; }
            int c3 = mm.missions.FindIndex(x => x.id == "c3_arrive");
            d.missionIndex = c3;
            d.stepIndex = 6;   // an old build leaves stepIndex past the last chapter 2 step when the story ends
            d.flags.RemoveAll(f => f.StartsWith("c3"));
            SaveSystem.Apply(d);
            yield return Wait(1f);
            bool ok = mm.Current != null && mm.Current.id == "c3_arrive" && mm.stepIndex == 0 && GameEvents.Has("mission_done_c2_blake");
            Debug.Log("TLC_SMOKE c3 compat old chapter-2 save -> " + (mm.Current != null ? mm.Current.id : "none") + "/" + mm.stepIndex + (ok ? " ok" : " FAIL"));
            if (!ok) Debug.LogError("TLC_SMOKE c3 compat failed");
            var R = WorldBuilder.I.Refs;
            if (R.eastRoadblock != null && !R.eastRoadblock.activeSelf) Debug.LogError("TLC_SMOKE c3 roadblock open before Ruth's briefing");
        }

        /// <summary>
        /// Blackwood to Ashford without teleports: samples Route 9 (minus the stretch closed by the slope works) and the
        /// whole Estrada do Vale for holes, steps and missing bridge decks, checks that the works really close Route 9,
        /// then drives the player's truck from the Crow Pass down the canyon, through the valley, back up the Ash and over
        /// the bridge with a simple autopilot, and estimates the whole Blackwood to Ashford trip from the time it took.
        /// </summary>
        /// <summary>
        /// Reads every dialogue line, closes documents, the journal and any inquiry the way a player would, then checks
        /// that time runs again: an overlay left pushed with nothing on screen is an error, never hidden.
        /// </summary>
        internal static IEnumerator CloseScreens(string label)
        {
            var ui = UIManager.I; var gm = GameManager.I;
            if (ui == null || gm == null) yield break;
            string before = "overlays=" + gm.OverlayCount + " timeScale=" + Time.timeScale.ToString("0.##") + " dialogue=" + ui.DialogueOpen + " doc=" + ui.DocumentOpen
                + " journal=" + ui.JournalOpen + " inquiry=" + ui.InquiryOpen + " queued=" + ui.QueuedScreens + " sleeping=" + SleepSystem.Sleeping + " state=" + gm.State;
            int lines = 0;
            for (int i = 0; i < 200 && (ui.DialogueOpen || ui.DocumentOpen || ui.JournalOpen || ui.InquiryOpen); i++)
            {
                if (ui.InquiryOpen) ui.CloseInquiry();
                else if (ui.DialogueOpen) { ui.DebugAdvanceDialogue(); lines++; }
                else if (ui.DocumentOpen) ui.DebugCloseDocument();
                else ui.ToggleJournal(false);
                yield return null; yield return null;
            }
            for (float w = 0f; w < 8f && SleepSystem.Sleeping; w += Time.unscaledDeltaTime) yield return null;
            yield return null;
            Debug.Log("TLC_SMOKE " + label + " screens before: " + before + " | after " + lines + " clicks: overlays=" + gm.OverlayCount
                + " timeScale=" + Time.timeScale.ToString("0.##") + " dialogue=" + ui.DialogueOpen + " doc=" + ui.DocumentOpen);
            if (gm.OverlayOpen || (gm.State == GameState.Playing && Time.timeScale < 0.5f))
                Debug.LogError("TLC_SMOKE " + label + ": the game is still frozen with nothing to close (overlays=" + gm.OverlayCount + ", timeScale=" + Time.timeScale + ")");
        }

        /// <summary>The same polyline with a point every <paramref name="step"/> metres.</summary>
        static List<Vector2> Resample(List<Vector2> line, float step)
        {
            var o = new List<Vector2> { line[0] };
            float carry = 0f;
            for (int i = 0; i + 1 < line.Count; i++)
            {
                Vector2 a = line[i], b = line[i + 1]; float len = Vector2.Distance(a, b);
                for (float d = step - carry; d < len; d += step) o.Add(Vector2.Lerp(a, b, d / len));
                carry = (carry + len) % step;
            }
            if ((o[o.Count - 1] - line[line.Count - 1]).sqrMagnitude > 0.01f) o.Add(line[line.Count - 1]);
            return o;
        }

        /// <summary>Replaces the points within <paramref name="r"/> of a corner by a curve through it (a quadratic Bézier).</summary>
        static List<Vector2> Fillet(List<Vector2> line, Vector2 corner, float r)
        {
            int first = -1, last = -1;
            for (int i = 0; i < line.Count; i++)
                if ((line[i] - corner).sqrMagnitude < r * r) { if (first < 0) first = i; last = i; }
            if (first <= 0 || last >= line.Count - 1) return line;
            Vector2 a = line[first - 1], b = line[last + 1];
            int n = Mathf.Max(4, Mathf.CeilToInt((Vector2.Distance(a, corner) + Vector2.Distance(corner, b)) / 2f));
            var o = new List<Vector2>(line.GetRange(0, first));
            for (int k = 1; k < n; k++)
            {
                float u = k / (float)n;
                o.Add((1 - u) * (1 - u) * a + 2f * (1 - u) * u * corner + u * u * b);
            }
            o.AddRange(line.GetRange(last + 1, line.Count - last - 1));
            return o;
        }

        static readonly RaycastHit[] castHits = new RaycastHit[16];

        static IEnumerator TravelCheck()
        {
            var P = PlayerController.I;
            var R = WorldBuilder.I.Refs;
            if (R.eastRoadblock != null && R.eastRoadblock.activeSelf) Debug.LogError("TLC_SMOKE c3 travel: Route 9 roadblock still closed after the briefing");
            Physics.SyncTransforms();
            var r9 = WorldMap.Roads[0];
            int mask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));
            float closedA = WorldMap.ValleyJ1.x + 6f, closedB = WorldMap.ValleyJ2.x - 6f;
            // 1) the road surfaces: a collider under every sample at the road's own height, no cliffs
            void Sample(string label, List<Vector2> line, float maxStepAllowed)
            {
                int samples = 0, miss = 0, sunk = 0; float maxStep = 0f, prevY = float.NaN; Vector2 worst = Vector2.zero, holeAt = Vector2.zero, sunkAt = Vector2.zero; string worstHit = "";
                for (int i = 0; i + 1 < line.Count; i++)
                {
                    Vector2 a = line[i], b = line[i + 1];
                    int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 3f));
                    for (int k = 0; k < n; k++)
                    {
                        Vector2 p = Vector2.Lerp(a, b, k / (float)n);
                        if (p.x > closedA && p.x < closedB && label == "route9") { prevY = float.NaN; continue; }
                        float h = WorldMap.RoadSurface(p.x, p.y);
                        samples++;
                        if (!Physics.Raycast(new Vector3(p.x, h + 25f, p.y), Vector3.down, out var hit, 40f, mask, QueryTriggerInteraction.Ignore)) { miss++; holeAt = p; prevY = float.NaN; continue; }
                        if (!float.IsNaN(prevY)) { float st = Mathf.Abs(hit.point.y - prevY); if (st > maxStep) { maxStep = st; worst = p; worstHit = hit.collider.name; } }
                        // what the wheels ride must be the road's own height (a carved river or creek bed is not a road)
                        if (hit.point.y < h - 0.35f) { sunk++; sunkAt = p; }
                        prevY = hit.point.y;
                    }
                }
                Debug.Log("TLC_SMOKE c3 travel " + label + " samples=" + samples + " miss=" + miss + " maxStep=" + maxStep.ToString("0.00") + "m at " + worst + " (" + worstHit + ") belowRoad=" + sunk);
                if (miss > 0) Debug.LogError("TLC_SMOKE c3 travel: holes in " + label + " near " + holeAt);
                if (sunk > 0) Debug.LogError("TLC_SMOKE c3 travel: " + sunk + " " + label + " samples have no surface at road height near " + sunkAt + " (bridge deck?)");
                if (maxStep > maxStepAllowed) Debug.LogError("TLC_SMOKE c3 travel: step of " + maxStep.ToString("0.0") + " m on " + label + " near " + worst);
            }
            var r9line = new List<Vector2>();
            foreach (var p in r9.pts) if (p.x >= 150f && p.x <= 1100f) r9line.Add(p);
            Sample("route9", r9line, 1.2f);
            Sample("estrada_do_vale", new List<Vector2>(WorldMap.ValleyRoute), 1.2f);
            // the slope works close Route 9: something solid and tall across the whole road at the works
            {
                Vector2 c = WorldMap.SlopeWorks; int blocked = 0;
                for (float o = -4f; o <= 4f; o += 2f)
                {
                    Vector2 q = c + new Vector2(0f, o);
                    float h = WorldMap.RoadSurface(q.x, q.y);
                    if (Physics.Raycast(new Vector3(q.x, h + 20f, q.y), Vector3.down, out var hit, 30f, mask, QueryTriggerInteraction.Ignore) && hit.point.y > h + 2f) blocked++;
                }
                Debug.Log("TLC_SMOKE c3 travel slope works blocked=" + blocked + "/5 root=" + (R.slopeWorks != null));
                if (blocked < 5) Debug.LogError("TLC_SMOKE c3 travel: the slope works do not close Route 9");
            }

            // 2) the truck from the pass, down the valley and over the bridge
            var truck = Vehicle.PlayerTruck;
            if (truck == null) { Debug.LogError("TLC_SMOKE c3 travel: no truck"); yield break; }
            DayNight.I?.SetHour(10f);
            // the route: Route 9 to J1, the valley road, Route 9 from J2 over the bridge; right lane, 2 m off the centre
            var centre = new List<Vector2>();
            foreach (var p in r9.pts) if (p.x >= 540f && p.x < WorldMap.ValleyJ1.x - 4f) centre.Add(p);
            centre.AddRange(WorldMap.ValleyRoute);
            foreach (var p in r9.pts) if (p.x > WorldMap.ValleyJ2.x + 4f && p.x <= 900f) centre.Add(p);
            // a driver takes the two T junctions in an arc, not on the corner: the valley road meets Route 9 at J2 at a
            // right angle 17 m before the bridge parapets, and an autopilot aiming at the corner swung into them
            centre = Resample(centre, 2f);
            centre = Fillet(centre, WorldMap.ValleyJ1, 13f);
            centre = Fillet(centre, new Vector2(WorldMap.ValleyJ2.x, WorldMap.ValleyJ2.y - 2f), 13f);
            var lane = new List<Vector2>(); var vmax = new List<float>();
            for (int i = 0; i < centre.Count; i++)
            {
                Vector2 d = (i + 1 < centre.Count ? centre[i + 1] - centre[i] : centre[i] - centre[i - 1]).normalized;
                lane.Add(centre[i] + new Vector2(d.y, -d.x) * 2f);
            }
            for (int i = 0; i < lane.Count; i++)
            {
                int a = Mathf.Max(0, i - 2), b = Mathf.Min(lane.Count - 1, i + 2);
                Vector2 u = lane[i] - lane[a], v = lane[b] - lane[i];
                float turn = Vector2.Angle(u, v) * Mathf.Deg2Rad;
                float radius = (u.magnitude + v.magnitude) * 0.5f / Mathf.Max(0.001f, turn);
                float limit = lane[i].y > -735f ? 50f / 3.6f : 70f / 3.6f;
                vmax.Add(Mathf.Min(limit, Mathf.Sqrt(2.8f * radius)));
            }
            for (int i = lane.Count - 2; i >= 0; i--) vmax[i] = Mathf.Min(vmax[i], Mathf.Sqrt(vmax[i + 1] * vmax[i + 1] + 2f * 2.2f * Vector2.Distance(lane[i], lane[i + 1])));
            Vector2 s0 = new Vector2(565f, 36f);
            // the state the story left the truck in (a run once stood still here for 40 s: no fuel, a dead engine or no driver)
            Debug.Log("TLC_SMOKE c3 travel truck before fuel=" + truck.Fuel.ToString("0.0") + " cond=" + truck.Condition.ToString("0.0") + " engineDead=" + truck.EngineDead
                + " playerInVehicle=" + P.InVehicle + " playerDead=" + P.IsDead + " state=" + (GameManager.I != null ? GameManager.I.State.ToString() : "-"));
            // the check is about the road: it starts with a full tank and a sound engine whatever the story left
            // what the briefing left on screen: a player reads the lines and closes the papers before driving off;
            // an overlay still counted once nothing is on screen is a leak that freezes the game, and is reported
            yield return CloseScreens("c3 travel");
            float fuelBefore = truck.Fuel, condBefore = truck.Condition;
            truck.Repair(); truck.Refuel(100f);
            truck.PlaceAt(WorldMap.Ground(s0, 0.6f), 92f);
            yield return Wait(0.6f);
            truck.Enter(P);
            yield return null;
            Debug.Log("TLC_SMOKE c3 travel truck entered=" + P.InVehicle + " kinematic=" + truck.GetComponent<Rigidbody>().isKinematic + " engineDead=" + truck.EngineDead);
            if (!P.InVehicle) Debug.LogError("TLC_SMOKE c3 travel: the player could not get into the truck");
            float ride0 = truck.transform.position.y - WorldMap.RoadSurface(truck.transform.position.x, truck.transform.position.z);
            float t = 0f, minY = float.MaxValue, landRide = float.NaN, minRide = float.MaxValue, dist = 0f, worstUp = 1f, offRoad = 0f;
            bool crossed = false, inValley = false; float valleyIn = -1f, valleyOut = -1f;
            string worstAt = "-", offRoadAt = "-";
            int li = 0, yields = 0, blockedBrakes = 0;
            Vector3 last = truck.transform.position;
            float realEnd = Time.realtimeSinceStartup + 3300f;   // the Linux software renderer drives the 4 km at ~0.17x real time
            bool stuck = false, frozen = false;
            float realStart = Time.realtimeSinceStartup;
            while (t < 480f && Time.realtimeSinceStartup < realEnd)
            {
                t += Time.deltaTime;
                if (t > 15f && dist < 3f) { stuck = true; break; }
                if (t < 1f && Time.realtimeSinceStartup - realStart > 30f) { frozen = true; break; }
                Vector3 tp = truck.transform.position;
                Vector2 t2 = new Vector2(tp.x, tp.z);
                dist += Vector2.Distance(t2, new Vector2(last.x, last.z)); last = tp;
                // advance along the lane: the nearest of the next points, then aim a few metres past it
                for (int k = li; k < Mathf.Min(lane.Count, li + 30); k++) if ((lane[k] - t2).sqrMagnitude < (lane[li] - t2).sqrMagnitude) li = k;
                float look = Mathf.Clamp(truck.SpeedKmh / 3.6f * 0.6f, 6f, 14f);
                int ai = li; while (ai < lane.Count - 1 && Vector2.Distance(lane[ai], t2) < look) ai++;
                Vector3 to = new Vector3(lane[ai].x - tp.x, 0f, lane[ai].y - tp.z);
                float err = Vector3.SignedAngle(Vector3.ProjectOnPlane(truck.transform.forward, Vector3.up), to, Vector3.up);
                float steer = Mathf.Clamp(err / 25f, -1f, 1f);
                float target = vmax[Mathf.Min(lane.Count - 1, li + 2)] * 3.6f;
                // keep a distance from valley traffic in the same lane
                if (RuralLife.I != null)
                    foreach (var rd in RuralLife.I.Riders)
                    {
                        if (rd.go == null || !rd.go.activeSelf) continue;
                        // one parked on the shoulder waits for the truck to go past (the east end): behind it both would wait for ever
                        float off = float.MaxValue; Vector2 rq = new Vector2(rd.go.transform.position.x, rd.go.transform.position.z);
                        for (int k = li; k < Mathf.Min(lane.Count, li + 40); k++) off = Mathf.Min(off, (lane[k] - rq).sqrMagnitude);
                        if (rd.cur < 0.1f && off > 2.9f * 2.9f) continue;
                        Vector3 rel = rd.go.transform.position - tp; rel.y = 0f;
                        float ahead = Vector3.Dot(truck.transform.forward, rel), side = Mathf.Abs(Vector3.Dot(truck.transform.right, rel));
                        if (ahead > 0f && ahead < 30f + rd.length * 0.5f && side < 2.4f) { target = Mathf.Min(target, Mathf.Max(0f, (ahead - 12f - rd.length * 0.5f) * 1.5f)); yields++; }
                    }
                // and brake for any of them actually in the way (one turning across the road included), like a driver
                if (RuralLife.I != null && truck.SpeedKmh > 1f)
                {
                    float vs = truck.SpeedKmh / 3.6f, reach = vs * vs / (2f * 4f) + 10f;
                    Vector3 f = Vector3.ProjectOnPlane(truck.transform.forward, Vector3.up).normalized;
                    int nh = Physics.BoxCastNonAlloc(tp + Vector3.up * 1.2f, new Vector3(1.2f, 0.5f, 0.5f), f, castHits, Quaternion.LookRotation(f), reach, ~0, QueryTriggerInteraction.Ignore);
                    for (int h = 0; h < nh; h++)
                    {
                        var hc = castHits[h].collider;
                        if (hc == null || hc.attachedRigidbody == truck.GetComponent<Rigidbody>()) continue;
                        foreach (var rd in RuralLife.I.Riders)
                            if (rd.go != null && rd.go.activeSelf && hc.transform.IsChildOf(rd.go.transform))
                            { target = Mathf.Min(target, Mathf.Max(0f, (castHits[h].distance - 7f) * 1.5f)); blockedBrakes++; break; }
                    }
                }
                float thr = truck.SpeedKmh > target + 6f ? -0.6f : truck.SpeedKmh > target ? 0f : 1f;
                Vehicle.DebugDrive = new Vector2(steer, thr);
                float ride = tp.y - WorldMap.RoadSurface(tp.x, tp.z);
                if (Mathf.Abs(ride - ride0) > 1.5f) { if (offRoad == 0f) offRoadAt = "t=" + t.ToString("0.0") + "s at " + tp.ToString("0") + " ride=" + ride.ToString("0.0"); offRoad += Time.deltaTime; }
                float upNow = Vector3.Dot(truck.transform.up, Vector3.up);
                if (upNow < worstUp)
                {
                    // where it happened, for a run that tips: the speed, the frame time and the nearest valley car
                    string near = "-"; float nd = float.MaxValue;
                    if (RuralLife.I != null)
                        foreach (var rd in RuralLife.I.Riders)
                            if (rd.go != null && rd.go.activeSelf) { float dd = Vector3.Distance(rd.go.transform.position, tp); if (dd < nd) { nd = dd; near = rd.type + " " + dd.ToString("0.0") + "m"; } }
                    worstAt = "t=" + t.ToString("0.0") + "s at " + tp.ToString("0") + " v=" + truck.SpeedKmh.ToString("0") + "km/h dt=" + Time.deltaTime.ToString("0.000") + " ride=" + ride.ToString("0.0") + " nearestCar=" + near + " riderHolds=" + (RuralLife.I != null ? RuralLife.I.TruckHolds : 0);
                    // what the truck is touching when it really tips
                    if (upNow < 0.85f) foreach (var q in Physics.OverlapBox(tp + Vector3.up * 0.8f, new Vector3(1.6f, 1.2f, 3.4f), truck.transform.rotation, ~0, QueryTriggerInteraction.Ignore)) if (q != null && !q.transform.IsChildOf(truck.transform) && !(q is TerrainCollider)) worstAt += " +" + q.transform.root.name + "/" + q.name;
                }
                worstUp = Mathf.Min(worstUp, upNow);
                bool v = WorldMap.InValley(tp);
                if (v && !inValley && valleyIn < 0f) valleyIn = t;
                if (!v && inValley) valleyOut = t;
                inValley = v;
                if (tp.x > 640f && tp.x < 660f && tp.z > 15f) landRide = ride;
                if (tp.x > 668f && tp.x < 712f && tp.z > 15f) { minY = Mathf.Min(minY, tp.y); minRide = Mathf.Min(minRide, ride); }
                // Ashford's side of the bridge, at the end of the route (the valley floor also has x > 760)
                if (tp.x > 760f && tp.z > 0f && li > lane.Count * 9 / 10) { crossed = true; break; }
                yield return null;
            }
            Vehicle.DebugDrive = Vector2.zero;
            yield return Wait(1f);
            float river = WorldMap.RiverLevel(WorldMap.Bridge);
            Vector3 end = truck.transform.position;
            float up = Vector3.Dot(truck.transform.up, Vector3.up);
            float avgKmh = t > 1f ? dist / t * 3.6f : 0f;
            // the rest of the trip on Route 9: Blackwood's square to the pass, and the bridge to Ashford's main street
            float r9Len(float xa, float xb)
            {
                float l = 0f;
                for (int i = 0; i + 1 < r9.pts.Length; i++)
                {
                    Vector2 a = r9.pts[i], b = r9.pts[i + 1];
                    if (b.x <= xa || a.x >= xb) continue;
                    Vector2 ca = a.x < xa ? Vector2.Lerp(a, b, (xa - a.x) / (b.x - a.x)) : a, cb = b.x > xb ? Vector2.Lerp(a, b, (xb - a.x) / (b.x - a.x)) : b;
                    l += Vector2.Distance(ca, cb);
                }
                return l;
            }
            float before = r9Len(WorldMap.Town.x, s0.x), after = r9Len(760f, WorldMap.AshTown.x);
            float tripM = before + dist + after;
            // town roads at 50 km/h, the open Route 9 at 80 km/h (what the speed signs ask)
            float tripS = before / (70f / 3.6f) + t + after / (50f / 3.6f);
            Debug.Log("TLC_SMOKE c3 travel truck crossed=" + crossed + " t=" + t.ToString("0.0") + "s dist=" + dist.ToString("0") + "m avg=" + avgKmh.ToString("0") + "km/h valley=" + valleyIn.ToString("0") + ".." + valleyOut.ToString("0") + "s yields=" + yields + " brakes=" + blockedBrakes + " eastTurnsHidden=" + (RuralLife.I != null ? RuralLife.I.EastTurnsHidden : -1)
                + " end=" + end + " minYOnBridge=" + minY.ToString("0.0") + " river=" + river.ToString("0.0") + " upright=" + up.ToString("0.00") + " worstUpright=" + worstUp.ToString("0.00") + " offRoadS=" + offRoad.ToString("0.0")
                + " rideLand=" + landRide.ToString("0.00") + " rideBridge=" + minRide.ToString("0.00"));
            Debug.Log("TLC_SMOKE c3 travel worst upright " + worstAt + " | first off road " + offRoadAt);
            Debug.Log("TLC_SMOKE c3 trip blackwood_ashford km=" + (tripM / 1000f).ToString("0.0") + " min=" + (tripS / 60f).ToString("0.0") + " (Route 9 " + (before / 1000f).ToString("0.0") + " km + vale " + (dist / 1000f).ToString("0.0") + " km + Ashford " + (after / 1000f).ToString("0.0") + " km)");
            float fuelUsed = 100f - truck.Fuel;
            Debug.Log("TLC_SMOKE c3 trip fuel used=" + fuelUsed.ToString("0.0") + "% of a tank (story left " + fuelBefore.ToString("0.0") + "%)");
            // the tank must carry the trip comfortably (the economy was tuned for the longer road)
            if (crossed && fuelUsed > 30f) Debug.LogError("TLC_SMOKE c3 travel: the valley trip used " + fuelUsed.ToString("0") + "% of a tank");
            if (crossed && minY == float.MaxValue) Debug.LogError("TLC_SMOKE c3 travel: the truck reached Ashford without crossing the bridge deck");
            if (frozen) Debug.LogError("TLC_SMOKE c3 travel: game time did not run for 30 s (timeScale " + Time.timeScale + ", overlays " + (GameManager.I != null ? GameManager.I.OverlayCount : -1) + ")");
            if (stuck) Debug.LogError("TLC_SMOKE c3 travel: the truck did not move in 15 s (fuel " + truck.Fuel.ToString("0.0") + ", cond " + truck.Condition.ToString("0.0") + ", kinematic " + truck.GetComponent<Rigidbody>().isKinematic + ", inVehicle " + P.InVehicle + ")");
            else if (!crossed) Debug.LogError("TLC_SMOKE c3 travel: truck did not reach Ashford through the valley (at " + end + ", lane point " + li + "/" + lane.Count + ")");
            if (valleyIn < 0f) Debug.LogError("TLC_SMOKE c3 travel: the truck never entered the valley");
            if (minY < river + 0.5f || (!float.IsNaN(landRide) && minRide < landRide - 0.5f)) Debug.LogError("TLC_SMOKE c3 travel: truck fell off the bridge deck");
            if (up < 0.7f || worstUp < 0.5f) Debug.LogError("TLC_SMOKE c3 travel: truck overturned");
            if (offRoad > 3f) Debug.LogError("TLC_SMOKE c3 travel: truck left the road surface for " + offRoad.ToString("0.0") + " s");
            Vehicle.DebugDrive = null;
            truck.Exit();
            truck.SetState(fuelBefore, condBefore);   // the story continues with the fuel and engine it had
            yield return Wait(1f);

            // 3) area streaming: Blackwood hidden from Ashford, Ashford hidden from Blackwood, and back
            var rs = FindAnyObjectByType<RegionStreamer>();
            P.Teleport(WorldMap.Ground(WorldMap.AshTown + new Vector2(-50f, -4f), 0.2f), 90f);
            yield return Wait(1.6f);
            int hiddenAsh = rs != null ? rs.HiddenCount : -1;
            bool grounded = Mathf.Abs(P.transform.position.y - WorldMap.Ground(new Vector2(P.transform.position.x, P.transform.position.z)).y) < 0.6f;
            P.Teleport(WorldMap.Ground(WorldMap.Town + new Vector2(0f, -6f), 0.2f), 90f);
            yield return Wait(1.6f);
            int hiddenBw = rs != null ? rs.HiddenCount : -1;
            Debug.Log("TLC_SMOKE c3 streaming hiddenInAshford=" + hiddenAsh + " hiddenInBlackwood=" + hiddenBw + " groundedInAshford=" + grounded + " inAshford=" + WorldMap.InAshford(new Vector3(WorldMap.AshTown.x, 0f, WorldMap.AshTown.y)));
            if (hiddenAsh != 1 || hiddenBw != 1) Debug.LogError("TLC_SMOKE c3 streaming did not swap the towns");
            if (!grounded) Debug.LogError("TLC_SMOKE c3 player not on the ground in Ashford");
        }

        /// <summary>Frame time on Ashford's busiest street (informative: CI machines are not a player's Mac).</summary>
        static IEnumerator PerfSample(string label, Vector2 at, Vector2 look)
        {
            var P = PlayerController.I;
            DayNight.I?.SetHour(17.5f);
            Vector3 pos = WorldMap.Ground(at, 0.2f), lk = WorldMap.Ground(look, 1.5f);
            P.Teleport(pos, Mathf.Atan2(lk.x - pos.x, lk.z - pos.z) * Mathf.Rad2Deg);
            yield return Wait(1.5f);
            int frames = 0; float t0 = Time.realtimeSinceStartup, worst = 0f;
            while (Time.realtimeSinceStartup - t0 < 3f) { frames++; worst = Mathf.Max(worst, Time.unscaledDeltaTime); yield return null; }
            float avg = (Time.realtimeSinceStartup - t0) / Mathf.Max(1, frames);
            int rends = 0; foreach (var r in FindObjectsByType<Renderer>(FindObjectsSortMode.None)) if (r.enabled && r.gameObject.activeInHierarchy && (r.bounds.center - pos).sqrMagnitude < 150f * 150f) rends++;
            int npcs = 0; foreach (var n in FindObjectsByType<NpcCharacter>(FindObjectsSortMode.None)) if (n.isActiveAndEnabled) npcs++;
            Debug.Log("TLC_SMOKE perf " + label + " avgMs=" + (avg * 1000f).ToString("0.0") + " worstMs=" + (worst * 1000f).ToString("0.0") + " frames=" + frames + " renderersWithin150m=" + rends + " npcs=" + npcs);
        }

        /// <summary>Opens an interrogation, asks every topic, presents the matching evidence for each lie, closes it.</summary>
        static IEnumerator DriveInterrogation(Interrogation it, string label, int expected)
        {
            var ui = UIManager.I;
            if (ui == null || it == null) { Debug.LogError("TLC_SMOKE c3 interrogation " + label + " missing"); yield break; }
            foreach (var c in it.contradictions) Cases.Collect(c.evidenceId);
            ui.ShowInterrogation(it);
            yield return Wait(0.4f);
            foreach (var t in it.topics) { if (t.available == null || t.available()) { ui.Ask(t); yield return Wait(0.15f); } }
            foreach (var c in it.contradictions) { ui.Present(Cases.Evidence(c.evidenceId)); yield return Wait(0.2f); }
            int found = 0; foreach (var c in it.contradictions) if (Cases.Contradicted(c.statementId)) found++;
            ui.CloseInquiry();
            yield return Wait(0.6f);
            // close whatever the confession opened (dialogue, decision)
            for (int i = 0; i < 80 && (ui.DialogueOpen || ui.InquiryOpen); i++)
            {
                if (ui.InquiryOpen) ui.CloseInquiry(); else ui.DebugAdvanceDialogue();
                yield return null; yield return null;
            }
            Debug.Log("TLC_SMOKE c3 interrogation " + label + " contradictions=" + found + "/" + expected);
            if (found != expected) Debug.LogError("TLC_SMOKE c3 interrogation " + label + " found " + found + " of " + expected);
        }

        static IEnumerator AshfordShots(string dir)
        {
            var P = PlayerController.I;
            var R = WorldBuilder.I.Refs;
            Vector3 G(Vector2 p) => WorldMap.Ground(p, 0.1f);
            IEnumerator Shot(string name, Vector3 pos, Vector3 look, float hour)
            {
                DayNight.I?.SetHour(hour);
                P.Teleport(pos, Mathf.Atan2(look.x - pos.x, look.z - pos.z) * Mathf.Rad2Deg);
                yield return Wait(2f);
                KillNearbyEnemies(60f);
                Capture(System.IO.Path.Combine(dir, name + ".png"));
            }
            Aerial(dir, "30_aerial_ashford", G(new Vector2(860f, -60f)) + new Vector3(0f, 70f, 0f), G(WorldMap.AshTown));
            yield return Shot("31_ashford_main_day", G(new Vector2(838f, 16f)), G(new Vector2(930f, 26f)), 10.5f);
            yield return Shot("32_ashford_main_night", G(new Vector2(838f, 16f)), G(new Vector2(930f, 26f)), 22f);
            yield return Shot("33_ash_bridge", G(new Vector2(640f, 44f)), G(WorldMap.Bridge), 9f);
            if (R.warehouse3 != null) yield return Shot("34_depot3_inside", R.warehouse3.TransformPoint(new Vector3(8f, 0.2f, -6f)), R.warehouse3.TransformPoint(new Vector3(-8f, 1f, 4f)), 13f);
            yield return Shot("35_voss_estate", G(WorldMap.VossEstate + new Vector2(6f, -50f)), G(WorldMap.VossEstate + new Vector2(0f, 10f)), 16f);
            yield return Shot("36_ashford_gas", G(new Vector2(790f, 22f)), G(new Vector2(806f, 6f)), 12f);
            yield return Shot("37_hollow_creek", G(WorldMap.HollowCreek + new Vector2(-20f, -30f)), G(WorldMap.HollowCreek), 15f);
            // Fase 2: the new streets, the east exit and Blackwood's back street, by day and by night
            Aerial(dir, "39_aerial_expansao_ashford", G(new Vector2(905f, -110f)) + new Vector3(0f, 95f, 0f), G(new Vector2(910f, 20f)));
            yield return Shot("40_rua_maple", G(new Vector2(958f, -36f)), G(new Vector2(880f, -30f)), 10f);
            yield return Shot("41_rua_oak", G(new Vector2(842f, 60f)), G(new Vector2(930f, 72f)), 16f);
            yield return Shot("42_saida_leste_dia", G(new Vector2(1005f, 18f)), G(new Vector2(1045f, 22f)), 13f);
            yield return Shot("43_saida_leste_noite", G(new Vector2(1005f, 18f)), G(new Vector2(1045f, 22f)), 22f);
            yield return Shot("44_rua_maple_noite", G(new Vector2(958f, -36f)), G(new Vector2(880f, -30f)), 22.5f);
            yield return Shot("45_blackwood_pinheiros", G(new Vector2(46f, -26f)), G(new Vector2(78f, -46f)), 11f);
            yield return Shot("46_borracharia_rota9", G(new Vector2(312f, 24f)), G(new Vector2(334f, 8f)), 15f);
            if (R.ashDiner != null) yield return Shot("38_copper_kettle", R.ashDiner.TransformPoint(new Vector3(6f, 0.2f, -4.6f)), R.ashDiner.TransformPoint(new Vector3(-4f, 1.2f, 3f)), 9f);
            GroundAudit("ashford_tour");
            DayNight.I?.SetHour(9f);
        }

        /// <summary>After the walk: every chapter 3 interrogation through the UI, the side cases, and a last save.</summary>
        static IEnumerator Chapter3After(string shots)
        {
            var mm = MissionManager.I;
            if (mm == null || !mm.Chapter3Ready) { Debug.LogError("TLC_SMOKE c3 chapter 3 not built"); yield break; }
            Debug.Log("TLC_SMOKE c3 spots missing evidence=" + mm.DebugChapter3MissingEvidence());
            if (mm.DebugChapter3MissingEvidence() > 0) Debug.LogError("TLC_SMOKE c3 examine spots point to undefined evidence");
            foreach (var who in new[] { "doyle", "rosa", "mercer", "danny", "walt" })
                yield return DriveInterrogation(mm.DebugInterrogation(who), who, who == "walt" ? 1 : 2);
            // the hiker: the red car, the canteen, then Nina in the woods
            Cases.Collect("h_car");
            yield return Wait(0.5f);
            Cases.Collect("h_canteen");
            PlayerController.I.Teleport(WorldMap.Ground(new Vector2(878f, 232f), 0.2f), 30f);
            yield return Wait(1.2f);
            Debug.Log("TLC_SMOKE c3 side hiker started=" + GameEvents.Has("hiker_started") + " found=" + GameEvents.Has("hiker_found")
                + " theft=" + GameEvents.Has("danny_confessed") + " water=" + GameEvents.Has("walt_admitted"));
            if (!GameEvents.Has("hiker_found")) Debug.LogError("TLC_SMOKE c3 side case hiker not triggered");
            int open = 0, solved = 0;
            foreach (var c in Cases.All) if (c.id.StartsWith("c3")) { if (c.status == CaseStatus.Solved) solved++; else if (c.status == CaseStatus.Open) open++; }
            Debug.Log("TLC_SMOKE c3 cases open=" + open + " solved=" + solved + " strength=" + mm.DebugCaseStrength());
            SaveRoundTrip("c3_end");
            yield return Wait(1f);
        }
    }
}
