using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Smoke checks of the "vehicles, fuel and economy" update: the truck never hidden by the town streamer, the Ashford
    /// station floor above the terrain and flush with its entrance, no overlapping parked cars, light props pushed by the
    /// truck, people knocked down, progressive crash damage, fuel use/empty tank, pumps, mechanic, gun counter, mission
    /// pay (once) and the persistence of money/fuel/damage/inventory in new and old (v1) saves. Every failure is logged
    /// as a TLC_SMOKE error, which fails the build.
    /// </summary>
    public partial class SmokeTest
    {
        static void Fail(string msg) => Debug.LogError("TLC_SMOKE upd " + msg);

        /// <summary>Waits in game time (software-rendered CI runs at ~1 fps), with a real-time cap.</summary>
        static IEnumerator GameWait(float seconds, float realCap = 40f)
        {
            float t = 0f, end = Time.realtimeSinceStartup + realCap;
            while (t < seconds && Time.realtimeSinceStartup < end) { t += Time.deltaTime; yield return null; }
        }

        /// <summary>A straight, gentle stretch of Route 9 west of Blackwood for the driving tests.</summary>
        static bool TestStretch(out Vector2 a, out Vector2 dir)
        {
            var r9 = WorldMap.Roads[0];
            for (int i = 0; i + 1 < r9.pts.Length; i++)
            {
                Vector2 p = r9.pts[i], q = r9.pts[i + 1];
                if (Vector2.Distance(p, q) < 75f) continue;
                Vector2 mid = (p + q) * 0.5f;
                if (Vector2.Distance(mid, WorldMap.Town) < 160f || Vector2.Distance(mid, WorldMap.AshTown) < 160f) continue;
                if (Mathf.Abs(WorldMap.RoadSurface(p.x, p.y) - WorldMap.RoadSurface(q.x, q.y)) > 3f) continue;
                a = p + (q - p).normalized * 5f; dir = (q - p).normalized; return true;
            }
            a = Vector2.zero; dir = Vector2.right; return false;
        }

        static float Yaw(Vector2 dir) => Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg;

        /// <summary>Drives the truck along dir at the target speed until stop() or the time runs out (game time).</summary>
        static IEnumerator DriveLine(Vehicle truck, Vector2 road, Vector2 dir, float kmh, float maxT, System.Func<bool> stop)
        {
            float t = 0f, end = Time.realtimeSinceStartup + 240f;   // 60 s ended the 25 km/h run a metre before the wall on the software renderer
            Vector3 d3 = new Vector3(dir.x, 0f, dir.y);
            while (t < maxT && Time.realtimeSinceStartup < end && (stop == null || !stop()))
            {
                t += Time.deltaTime;
                // aim at a point 8 m ahead on the line (holds the lane, not just the heading)
                Vector2 tp = new Vector2(truck.transform.position.x, truck.transform.position.z);
                Vector2 aim = road + dir * (Vector2.Dot(tp - road, dir) + 8f);
                d3 = new Vector3(aim.x - tp.x, 0f, aim.y - tp.y);
                float err = Vector3.SignedAngle(Vector3.ProjectOnPlane(truck.transform.forward, Vector3.up), d3, Vector3.up);
                float thr = truck.SpeedKmh > kmh + 4f ? -0.3f : truck.SpeedKmh > kmh ? 0f : 1f;
                Vehicle.DebugDrive = new Vector2(Mathf.Clamp(err / 25f, -1f, 1f), thr);
                yield return null;
            }
        }

        static IEnumerator Brake(Vehicle truck)
        {
            Vehicle.DebugDrive = new Vector2(0f, -1f);
            yield return GameWait(2f);
            Vehicle.DebugDrive = Vector2.zero;
            yield return GameWait(0.5f);
        }

        static IEnumerator UpdateChecks(string shots)
        {
            var P = PlayerController.I; var R = WorldBuilder.I != null ? WorldBuilder.I.Refs : null; var truck = Vehicle.PlayerTruck;
            if (P == null || R == null || truck == null) { Fail("setup missing player/world/truck"); yield break; }
            bool snap = !string.IsNullOrEmpty(shots);
            void Snap(string n) { if (snap) Capture(System.IO.Path.Combine(shots, n + ".png")); }
            if (P.InVehicle) { truck.Exit(); yield return Wait(0.5f); }
            int startMoney = Economy.Money;
            DayNight.I?.SetHour(11f);

            // ---- 1. the truck is never streamed out (it used to vanish crossing the Ash bridge: it was parented to Blackwood's root)
            var rs = FindAnyObjectByType<RegionStreamer>();
            var truckRends = truck.GetComponentsInChildren<Renderer>(true);
            int managed = 0; foreach (var r in truckRends) if (rs != null && rs.Manages(r)) managed++;
            foreach (var spot in new[] { WorldMap.Bridge + new Vector2(0f, -2f), WorldMap.AshTown + new Vector2(-40f, -4f) })
            {
                truck.PlaceAt(WorldMap.Ground(spot, 0.6f), 90f);
                Physics.SyncTransforms();
                // put the truck exactly on the deck/road where the terrain is not the surface (the bridge)
                if (Physics.Raycast(new Vector3(spot.x, WorldMap.RoadSurface(spot.x, spot.y) + 6f, spot.y), Vector3.down, out var h, 12f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel)), QueryTriggerInteraction.Ignore) && !h.collider.transform.IsChildOf(truck.transform))
                    truck.PlaceAt(h.point + Vector3.up * 0.6f, 90f);
                yield return Wait(0.4f);
                truck.Enter(P);
                yield return Wait(1.8f);
                int off = 0; foreach (var r in truckRends) if (r != null && !r.enabled && !ExternalPlayerTruck.Replaced.Contains(r)) off++;
                Debug.Log("TLC_SMOKE upd truck visible at " + spot + " disabledRenderers=" + off + " managedByStreamer=" + managed + " hidden=" + (rs != null ? rs.HiddenCount : -1));
                if (off > 0 || managed > 0) Fail("truck renderers hidden by the area streamer at " + spot + " (off=" + off + " managed=" + managed + ")");
                if (spot.x < 700f) Snap("40_truck_on_bridge");
                truck.Exit();
                yield return Wait(0.6f);
            }

            // ---- 2. Ashford police station: no terrain through the floor; entrance flush with the floor (no step)
            if (R.ashStation == null) Fail("ash station missing");
            else
            {
                var st = R.ashStation; float floorY = st.position.y; int poke = 0; float worst = -9f;
                for (float x = -7.6f; x <= 7.6f; x += 0.8f)
                    for (float z = -5.6f; z <= 5.6f; z += 0.8f)
                    {
                        Vector3 w = st.TransformPoint(new Vector3(x, 0f, z));
                        float g = WorldMap.GroundHeight(w.x, w.z) - floorY;
                        worst = Mathf.Max(worst, g);
                        if (g > -0.03f) poke++;
                    }
                int mask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));
                float Surf(Vector3 local) { Vector3 w = st.TransformPoint(local); return Physics.Raycast(w + Vector3.up * 1.2f, Vector3.down, out var hh, 4f, mask, QueryTriggerInteraction.Ignore) ? hh.point.y - floorY : float.NaN; }
                float inside = Surf(new Vector3(0f, 0f, -5.2f)), landing = Surf(new Vector3(0f, 0f, -6.6f)), outside = Surf(new Vector3(0f, 0f, -7.6f));
                Debug.Log("TLC_SMOKE upd station terrainAboveFloor=" + poke + " worst=" + worst.ToString("0.00") + " floor=" + inside.ToString("0.00") + " landing=" + landing.ToString("0.00") + " sidewalk=" + outside.ToString("0.00"));
                if (poke > 0) Fail("terrain through the station floor at " + poke + " points (worst +" + worst.ToString("0.00") + " m)");
                if (float.IsNaN(landing) || Mathf.Abs(landing - inside) > 0.06f) Fail("station entrance not flush with the floor (landing " + landing.ToString("0.00") + " vs floor " + inside.ToString("0.00") + ")");
                if (float.IsNaN(outside) || Mathf.Abs(outside - landing) > 0.3f) Fail("step between sidewalk and station entrance " + (outside - landing).ToString("0.00") + " m");
                // walk in through the door: the player must end up inside on the floor
                Vector3 from = st.TransformPoint(new Vector3(0f, 0.1f, -8.2f)), to = st.TransformPoint(new Vector3(0f, 0.1f, -3.5f));
                // open the front double door the way the player does (E)
                Vector3 doorAt = st.TransformPoint(new Vector3(0f, 1f, -6f)); int opened = 0;
                foreach (var door in FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None))
                    if (Vector3.Distance(door.transform.position, doorAt) < 2.5f && !door.isOpen && !door.locked) { door.Interact(P); opened++; break; }
                Debug.Log("TLC_SMOKE upd station front door opened=" + opened);
                // townsfolk walk this sidewalk (and stop to talk): a person standing in the doorway is not a step in the
                // floor. Name whoever is in the way and give them time to move on; the walk-in itself is judged as before
                string Blockers()
                {
                    var sb = new System.Text.StringBuilder();
                    foreach (var n in FindObjectsByType<NpcCharacter>(FindObjectsSortMode.None))
                    {
                        if (n == null || !n.isActiveAndEnabled) continue;
                        Vector3 l = st.InverseTransformPoint(n.transform.position);
                        if (Mathf.Abs(l.x) < 1.8f && l.z > -9.5f && l.z < -3f && Mathf.Abs(l.y) < 2f) sb.Append(n.name).Append(" at local ").Append(l.ToString("0.0")).Append("; ");
                    }
                    return sb.ToString();
                }
                string inWay = Blockers();
                for (float bw = 0f; inWay.Length > 0 && bw < 30f; bw += 1f) { yield return Wait(1f); inWay = Blockers(); }
                Debug.Log("TLC_SMOKE upd station doorway people=" + (inWay.Length > 0 ? inWay : "none"));
                P.Teleport(from, st.eulerAngles.y);
                yield return Wait(1.2f);
                yield return Wait(0.5f);
                Snap("41_ash_station_entrance");
                float tw = 0f;
                while (tw < 4f) { tw += Time.deltaTime; GameInput.DebugMove = new Vector2(0f, 1f); yield return null; if (st.InverseTransformPoint(P.transform.position).z > -3.8f) break; }
                GameInput.DebugMove = null;
                Vector3 lp = st.InverseTransformPoint(P.transform.position);
                Debug.Log("TLC_SMOKE upd station walk-in local=" + lp.ToString("0.00"));
                if (lp.z < -4.5f || Mathf.Abs(lp.y) > 0.4f) Fail("player could not walk into the station (local " + lp + "; in the doorway: " + (Blockers() is var bl && bl.Length > 0 ? bl : "nobody") + ")");
            }

            // ---- 3. parked cars do not overlap each other nor the traffic lanes
            int pairs = 0;
            var cars = Props.ParkedCars;
            for (int i = 0; i < cars.Count; i++)
                for (int j = i + 1; j < cars.Count; j++)
                {
                    if (cars[i].name == "PlayerTruck" || cars[j].name == "PlayerTruck") continue;
                    if (Props.Overlaps(cars[i], cars[j], 0f)) { pairs++; Fail("parked cars overlap: " + cars[i].name + " " + cars[i].c + " / " + cars[j].name + " " + cars[j].c); }
                }
            int laneHits = 0;
            if (AshfordLife.I != null)
                foreach (var path in AshfordLife.I.TrafficPaths)
                    for (int i = 0; path != null && i + 1 < path.Length; i++)
                    {
                        Vector3 a = path[i], b = path[i + 1]; float len = Vector3.Distance(a, b);
                        for (float s = 0f; s < len; s += 1f)
                        {
                            Vector3 p = Vector3.Lerp(a, b, s / Mathf.Max(0.01f, len));
                            var me = new Props.CarSpot { c = new Vector2(p.x, p.z), yaw = Mathf.Atan2(b.x - a.x, b.z - a.z) * Mathf.Rad2Deg, halfLen = 2.3f, halfW = 0.95f };
                            foreach (var o in cars) if (o.name != "PlayerTruck" && Props.Overlaps(me, o, 0f)) { laneHits++; if (laneHits < 4) Fail("traffic lane crosses parked " + o.name + " at " + o.c); break; }
                        }
                    }
            Debug.Log("TLC_SMOKE upd parking cars=" + cars.Count + " overlaps=" + pairs + " laneHits=" + laneHits);

            // ---- driving tests on a straight stretch of Route 9
            if (!TestStretch(out Vector2 road, out Vector2 dir)) { Fail("no straight stretch of Route 9 for the driving tests"); yield break; }
            float yaw = Yaw(dir);
            Vector3 OnRoad(float along) { Vector2 q = road + dir * along; return new Vector3(q.x, WorldMap.RoadSurface(q.x, q.y), q.y); }
            truck.SetState(100f, 100f);

            // ---- 4. a light prop is pushed away without stopping the truck
            Debug.Log("TLC_SMOKE upd pushables=" + Pushable.All.Count);
            if (Pushable.All.Count == 0) Fail("no light props were made pushable");
            Pushable prop = null;
            // a prop the truck meets: taller than the F-150's bumper bottom (~0.42 m). A 34 cm cardboard box rolls under the
            // bumper between the wheels, as under the real truck, so it is not a push test.
            foreach (var pu in Pushable.All)
            {
                if (pu == null || pu.Released || pu.mass > 25f) continue;
                var bc = pu.GetComponent<BoxCollider>();
                if (bc != null && bc.bounds.size.y < 0.5f) continue;
                prop = pu; break;
            }
            if (prop != null)
            {
                var pb = prop.GetComponent<BoxCollider>();
                float lift = pb != null ? pb.bounds.extents.y - (pb.bounds.center.y - prop.transform.position.y) : 0.5f;
                Vector3 pp = OnRoad(30f) + Vector3.up * (lift + 0.02f);
                prop.transform.position = pp;
                truck.PlaceAt(OnRoad(0f) + Vector3.up * 0.6f, yaw);
                Physics.SyncTransforms();
                yield return Wait(0.5f);
                truck.Enter(P);
                float before = 0f, after = 999f, c0 = truck.Condition;
                yield return DriveLine(truck, road, dir, 40f, 12f, () => { float dd = Vector2.Dot(new Vector2(truck.transform.position.x, truck.transform.position.z) - road, dir); if (dd < 25f) before = truck.SpeedKmh; return dd > 26f; });
                yield return DriveLine(truck, road, dir, 40f, 1.2f, () => { after = Mathf.Min(after, truck.SpeedKmh); return false; });
                float moved = Vector3.Distance(prop.transform.position, pp);
                Vector2 tq = new Vector2(truck.transform.position.x, truck.transform.position.z) - road;
                Debug.Log("TLC_SMOKE upd push lateralOffset=" + (tq.x * dir.y - tq.y * dir.x).ToString("0.00") + "m");
                Debug.Log("TLC_SMOKE upd push prop=" + prop.name + " released=" + prop.Released + " moved=" + moved.ToString("0.0") + "m speedBefore=" + before.ToString("0") + " minAfter=" + after.ToString("0") + " damage=" + (c0 - truck.Condition).ToString("0.0"));
                if (!prop.Released || moved < 1f) Fail("the truck did not push the light prop " + prop.name + " (moved " + moved.ToString("0.0") + " m)");
                if (after < before * 0.6f) Fail("a light prop stopped the truck (" + before.ToString("0") + " -> " + after.ToString("0") + " km/h)");
                if (c0 - truck.Condition > 4f) Fail("a light prop damaged the truck by " + (c0 - truck.Condition).ToString("0.0") + "%");
                yield return Brake(truck);
                truck.Exit();
                yield return Wait(0.5f);
                // off the test lane: the next checks (a person, the wall) drive the same stretch
                var prb = prop.GetComponent<Rigidbody>();
                if (prb != null && !prb.isKinematic) prb.Sleep();
                prop.transform.position = OnRoad(30f) + new Vector3(dir.y, 0f, -dir.x) * 9f + Vector3.up * (lift + 0.3f);
                Physics.SyncTransforms();
            }

            // ---- 5. a person in the way is knocked down and gets up again
            // a person who stays where they are put: residents on a walking route (or a schedule) set off again
            // at once and leave the road before the truck arrives, which is their normal behaviour, not a miss
            NpcCharacter npc = null; Vector3 home = Vector3.zero; float homeYaw = 0f; int tried = 0;
            truck.SetState(100f, 100f);
            truck.PlaceAt(OnRoad(0f) + Vector3.up * 0.6f, yaw);
            foreach (var n in FindObjectsByType<NpcCharacter>(FindObjectsSortMode.None))
            {
                if (n == null || !n.isActiveAndEnabled || n.KnockedDown || n.npcName == null) continue;
                if (++tried > 12) break;
                Vector3 h = n.transform.position; float hy = n.transform.eulerAngles.y;
                n.Teleport(OnRoad(28f), yaw + 90f);
                yield return Wait(0.5f);
                Vector3 there = n.transform.position;
                if (!n.IsMoving && Vector2.Distance(new Vector2(there.x, there.z), new Vector2(OnRoad(28f).x, OnRoad(28f).z)) < 0.3f) { npc = n; home = h; homeYaw = hy; break; }
                Debug.Log("TLC_SMOKE upd npc knock skip " + n.npcName + " (walks off on a route)");
                n.Teleport(h, hy);
            }
            if (npc == null) Fail("no NPC for the knock-down test");
            else
            {
                truck.Enter(P);
                bool down = false;
                yield return DriveLine(truck, road, dir, 30f, 12f, () => { if (npc.KnockedDown) down = true; return down || Vector2.Dot(new Vector2(truck.transform.position.x, truck.transform.position.z) - road, dir) > 34f; });
                if (down) Snap("42_npc_knocked");
                yield return Brake(truck);
                truck.Exit();
                yield return GameWait(4f);
                bool collOn = true; foreach (var c in npc.GetComponents<Collider>()) if (!c.isTrigger && !c.enabled) collOn = false;
                Debug.Log("TLC_SMOKE upd npc knock " + npc.npcName + " down=" + down + " upAgain=" + !npc.KnockedDown + " colliders=" + collOn);
                if (!down) Fail("the truck did not knock down " + npc.npcName);
                if (npc.KnockedDown || !collOn) Fail(npc.npcName + " did not get up after being knocked down");
                npc.Teleport(home, homeYaw);
            }

            // ---- 6. progressive damage: a wall stops the truck; a harder hit costs more
            var wall = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wall.name = "SmokeWall"; wall.transform.localScale = new Vector3(8f, 3f, 1f);
            float[] dmg = new float[2], hitKmh = new float[2]; bool through = false;
            for (int k = 0; k < 2; k++)
            {
                truck.SetState(100f, 100f);
                wall.transform.position = OnRoad(60f) + Vector3.up * 1.5f; wall.transform.rotation = Quaternion.Euler(0f, yaw, 0f);
                truck.PlaceAt(OnRoad(0f) + Vector3.up * 0.6f, yaw);
                Physics.SyncTransforms();
                yield return Wait(0.5f);
                truck.Enter(P);
                float target = k == 0 ? 25f : 50f, last = 0f;
                truck.LastCrashKmh = 0f;
                yield return DriveLine(truck, road, dir, target, 14f, () => { if (truck.Condition < 100f) return true; last = truck.SpeedKmh; return false; });
                hitKmh[k] = truck.LastCrashKmh > 0f ? truck.LastCrashKmh : last;
                yield return GameWait(0.6f);
                dmg[k] = 100f - truck.Condition;
                float along = Vector2.Dot(new Vector2(truck.transform.position.x, truck.transform.position.z) - road, dir);
                if (along > 60.5f) through = true;
                Debug.Log("TLC_SMOKE upd crash k=" + k + " registered=" + (truck.LastCrashKmh > 0f) + " dv=" + truck.LastCrashDv.ToString("0.0") + "m/s at " + hitKmh[k].ToString("0") + " km/h damage=" + dmg[k].ToString("0.0") + "% speedAfter=" + truck.SpeedKmh.ToString("0") + " along=" + along.ToString("0.0"));
                if (k == 1) Snap("43_truck_crashed");
                Vehicle.DebugDrive = Vector2.zero;
                truck.Exit();
                yield return Wait(0.5f);
            }
            Object.Destroy(wall);
            if (dmg[0] < 3f) Fail("a wall hit at " + hitKmh[0].ToString("0") + " km/h did no damage");
            if (dmg[1] <= dmg[0] + 5f) Fail("damage is not progressive (" + dmg[0].ToString("0.0") + "% at " + hitKmh[0].ToString("0") + " km/h vs " + dmg[1].ToString("0.0") + "% at " + hitKmh[1].ToString("0") + ")");
            if (through) Fail("the truck went through a wall");

            // the visual state follows the damage: darker body, smoke, a broken headlight below 30%
            truck.SetState(100f, 18f);
            truck.PlaceAt(OnRoad(0f) + Vector3.up * 0.6f, yaw);
            P.Teleport(OnRoad(-8f) + new Vector3(dir.y, 0f, -dir.x) * 4f, yaw + 30f);
            yield return Wait(1.5f);
            Snap("44_truck_wrecked_look");

            // ---- 7. fuel: driving burns it; an empty tank does not move
            truck.SetState(100f, 100f);
            truck.PlaceAt(OnRoad(0f) + Vector3.up * 0.6f, yaw);
            yield return Wait(0.4f);
            truck.Enter(P);
            Vector3 f0 = truck.transform.position;
            yield return DriveLine(truck, road, dir, 50f, 6f, null);
            float burnt = 100f - truck.Fuel, dist = Vector3.Distance(f0, truck.transform.position);
            yield return Brake(truck);
            Debug.Log("TLC_SMOKE upd fuel burnt=" + burnt.ToString("0.00") + "% over " + dist.ToString("0") + " m (" + (dist > 1f ? (burnt / dist * 1000f).ToString("0.0") : "-") + "%/km)");
            if (burnt <= 0f || dist < 10f) Fail("driving did not use fuel (" + burnt + "% over " + dist + " m)");
            truck.SetState(0f, 100f);
            Vector3 e0 = truck.transform.position;
            Vehicle.DebugDrive = new Vector2(0f, 1f);
            yield return GameWait(4f);
            Vehicle.DebugDrive = Vector2.zero;
            float crept = Vector3.Distance(e0, truck.transform.position);
            Debug.Log("TLC_SMOKE upd empty tank moved=" + crept.ToString("0.0") + "m engineDead=" + truck.EngineDead);
            if (!truck.EngineDead || crept > 2f) Fail("the truck still drives with an empty tank (moved " + crept.ToString("0.0") + " m)");
            truck.Exit();
            yield return Wait(0.5f);

            // ---- 8. pumps (real menu entries; truck at the Blackwood pump)
            Transform pumps = R.bwPumps != null ? R.bwPumps : R.ashPumps;
            if (pumps == null) Fail("no fuel pumps registered");
            else
            {
                truck.SetState(10f, 100f);
                truck.PlaceAt(WorldMap.Ground(new Vector2(pumps.position.x, pumps.position.z) + new Vector2(pumps.right.x, pumps.right.z) * 4f, 0.6f), pumps.eulerAngles.y);
                Vector3 placed = truck.transform.position;
                yield return Wait(0.6f);
                float pumpD = Ext.FlatDistance(truck.transform.position, pumps.position);
                Debug.Log("TLC_SMOKE upd pump truck placed=" + placed.ToString("0.0") + " now=" + truck.transform.position.ToString("0.0") + " pumps=" + pumps.position.ToString("0.0")
                    + " flatDist=" + pumpD.ToString("0.0") + "m player=" + P.transform.position.ToString("0") + " " + truck.ParkDebug);
                Economy.Money = 5;
                var low = Economy.PumpEntries(pumps);
                if (low.Count == 0 || low[0].enabled) Fail("pump lets a full tank be bought with $5");
                if (low.Count > 0) low[0].buy?.Invoke();
                if (Economy.Money != 5 || truck.Fuel > 10.5f) Fail("pump sold fuel without money (money " + Economy.Money + ", fuel " + truck.Fuel + ")");
                Economy.Money = 200;
                var ok = Economy.PumpEntries(pumps);
                int price = Mathf.CeilToInt(90f * Economy.FuelPricePerPct);
                if (ok.Count == 0 || !ok[0].enabled) Fail("pump refuses a paying customer next to the truck (truck " + Ext.FlatDistance(truck.transform.position, pumps.position).ToString("0.0") + " m from the pumps, at " + truck.transform.position.ToString("0.0") + ", fuel " + truck.Fuel.ToString("0") + ")");
                else ok[0].buy();
                Debug.Log("TLC_SMOKE upd pump fuel=" + truck.Fuel.ToString("0") + " money=" + Economy.Money + " (expected " + (200 - price) + ")");
                if (truck.Fuel < 99.5f || Economy.Money != 200 - price) Fail("refuel failed (fuel " + truck.Fuel + ", money " + Economy.Money + ")");
                P.Teleport(pumps.TransformPoint(new Vector3(0f, 0f, -3f)), pumps.eulerAngles.y);
                Economy.OpenPump("Teste — bomba", pumps);
                yield return Wait(0.6f);
                Snap("45_pump_menu");
                UIManager.I?.CloseInquiry();
                yield return Wait(0.3f);
            }

            // ---- 9. mechanic: diagnosis, price, repair; tow when the truck is elsewhere
            Transform garage = R.bwGarage != null ? R.bwGarage : R.ashGarage;
            if (garage == null) Fail("no garage registered");
            else
            {
                truck.SetState(100f, 35f);
                Economy.Money = 20;
                truck.PlaceAt(OnRoad(0f) + Vector3.up * 0.6f, yaw);
                yield return Wait(0.4f);
                var far = Economy.GarageEntries(garage);
                if (far.Count < 2 || far[0].enabled || far[1].enabled) Fail("garage offers repair/tow without money or with the truck away");
                Economy.Money = 500;
                far = Economy.GarageEntries(garage);
                if (far.Count < 2 || !far[1].enabled) Fail("garage does not offer a tow for a truck far away");
                else far[1].buy();
                yield return Wait(0.6f);
                float gd = Ext.FlatDistance(truck.transform.position, garage.position);
                if (gd > 30f) Fail("tow did not bring the truck to the garage (" + gd.ToString("0") + " m)");
                int cost = Economy.RepairCost(truck), m0 = Economy.Money;
                var near = Economy.GarageEntries(garage);
                if (near.Count == 0 || !near[0].enabled) Fail("garage does not offer the repair");
                else near[0].buy();
                Debug.Log("TLC_SMOKE upd garage tow=" + gd.ToString("0") + "m repairCost=" + cost + " condition=" + truck.Condition.ToString("0") + " paid=" + (m0 - Economy.Money));
                if (truck.Condition < 99.5f || m0 - Economy.Money != cost || cost <= 0) Fail("repair failed (condition " + truck.Condition + ", paid " + (m0 - Economy.Money) + " of " + cost + ")");
                P.Teleport(garage.TransformPoint(new Vector3(0f, 0f, -3f)), garage.eulerAngles.y);
                truck.SetState(100f, 55f);
                Economy.OpenGarage("Teste — mecânico", garage);
                yield return Wait(0.6f);
                Snap("46_garage_menu");
                UIManager.I?.CloseInquiry();
                truck.SetState(100f, 100f);
                yield return Wait(0.3f);
            }

            // ---- 10. gun counter: price, purchase, blocked without money
            var inv = P.Inv;
            inv.AmmoReserve = 20; inv.Shells = 4;
            Economy.Money = 5;
            var gl = Economy.GunEntries();
            if (gl.Count < 4 || gl[0].enabled) Fail("gun counter sells .45 rounds for $5");
            if (gl.Count > 0) gl[0].buy?.Invoke();
            if (inv.AmmoReserve != 20 || Economy.Money != 5) Fail("gun counter gave ammo without money");
            Economy.Money = 100;
            gl = Economy.GunEntries();
            if (gl.Count >= 2) { gl[0].buy(); gl[1].buy(); }
            int exp = 100 - Economy.PistolBoxPrice - Economy.ShellBoxPrice;
            Debug.Log("TLC_SMOKE upd shop ammo45=" + inv.AmmoReserve + " shells=" + inv.Shells + " money=" + Economy.Money + " (expected " + exp + ") entries=" + gl.Count);
            if (inv.AmmoReserve != 20 + Economy.PistolBox || inv.Shells != 4 + Economy.ShellBox || Economy.Money != exp) Fail("ammo purchase did not update the inventory/money");
            foreach (var e in gl) if (e.label.StartsWith("Escopeta") && e.enabled && P.Weapons.Owns(WeaponCatalog.Shotgun)) Fail("gun counter sells a weapon Harper already has");
            if (R.store != null) P.Teleport(R.store.TransformPoint(new Vector3(2f, 0.1f, -3.9f)), R.store.eulerAngles.y + 90f);
            Economy.OpenShop("Teste — balcão de munições");
            yield return Wait(0.6f);
            Snap("47_gun_counter");
            UIManager.I?.CloseInquiry();
            yield return Wait(0.3f);

            // ---- 11. mission pay: every finished mission paid exactly once
            int unpaid = 0;
            foreach (var m in MissionManager.I.missions) if (GameEvents.Has("mission_done_" + m.id) && !GameEvents.Has("paid_m_" + m.id)) unpaid++;
            int again = Economy.Reward("m_c3_voss", 400, "teste");
            Debug.Log("TLC_SMOKE upd rewards unpaid=" + unpaid + " repaid=" + again + " moneyAtStoryEnd=" + startMoney);
            if (unpaid > 0) Fail(unpaid + " finished missions were never paid");
            if (again != 0) Fail("a mission reward was paid twice");
            if (startMoney <= Economy.StartMoney) Fail("no money was earned walking the story (" + startMoney + ")");

            // ---- 12. persistence: money, fuel, damage and inventory survive a save/load; no double pay on load
            truck.SetState(42f, 57f);
            Economy.Money = 321; inv.RifleRounds = 7;
            if (!inv.HasItem(Economy.JerricanId)) inv.AddItem(Economy.JerricanId, "Galão de gasolina", "teste");
            SaveSystem.SaveNow(true);
            var saved = SaveSystem.ReadFile();
            Economy.Money = 1; truck.SetState(100f, 100f); inv.RifleRounds = 0; inv.RemoveItem(Economy.JerricanId);
            SaveSystem.Apply(saved);
            yield return Wait(1f);
            Debug.Log("TLC_SMOKE upd persist money=" + Economy.Money + " fuel=" + truck.Fuel.ToString("0") + " cond=" + truck.Condition.ToString("0") + " rifle=" + inv.RifleRounds + " jerrican=" + inv.HasItem(Economy.JerricanId) + " version=" + (saved != null ? saved.version : -1));
            if (saved == null || saved.version < 3) Fail("save not written as version 3");
            if (Economy.Money != 321 || Mathf.Abs(truck.Fuel - 42f) > 0.5f || Mathf.Abs(truck.Condition - 57f) > 0.5f || inv.RifleRounds != 7 || !inv.HasItem(Economy.JerricanId))
                Fail("money/fuel/damage/inventory not restored from the save");
            // a v2 save (starting money was $80): brought up to the new starting money once, never down; a v3 save keeps its money
            {
                var v2 = SaveSystem.ReadFile();
                v2.version = 2; v2.money = 80;
                SaveSystem.Apply(v2);
                yield return Wait(1f);
                int low = Economy.Money;
                v2 = SaveSystem.ReadFile(); v2.version = 2; v2.money = Economy.StartMoney + 700;
                SaveSystem.Apply(v2);
                yield return Wait(1f);
                int rich = Economy.Money;
                Debug.Log("TLC_SMOKE upd start money=" + Economy.StartMoney + " v2 save $80 -> " + low + ", v2 save $" + (Economy.StartMoney + 700) + " -> " + rich);
                if (Economy.StartMoney < 1000) Fail("starting money below $1000 (" + Economy.StartMoney + ")");
                if (low != Economy.StartMoney) Fail("a v2 save with $80 was not brought up to the starting money (" + low + ")");
                if (rich != Economy.StartMoney + 700) Fail("a v2 save with more than the starting money lost money (" + rich + ")");
            }
            // an old (v1) save: no money field; back-pay what was already done, once, and a full tank
            var old = SaveSystem.ReadFile();
            old.version = 1; old.money = 0; old.truckFuel = 0f; old.truckCondition = 0f;
            old.flags.RemoveAll(f => f.StartsWith("paid_"));
            SaveSystem.Apply(old);
            yield return Wait(1f);
            int backpaid = Economy.Money;
            SaveSystem.SaveNow(true);
            SaveSystem.Apply(SaveSystem.ReadFile());
            yield return Wait(1f);
            Debug.Log("TLC_SMOKE upd old save money=" + backpaid + " afterReload=" + Economy.Money + " fuel=" + truck.Fuel.ToString("0") + " cond=" + truck.Condition.ToString("0"));
            if (backpaid <= Economy.StartMoney + 1000) Fail("old save did not get back-pay for the finished story (" + backpaid + ")");
            if (Economy.Money != backpaid) Fail("loading a save changed the money (" + backpaid + " -> " + Economy.Money + ")");
            if (truck.Fuel < 99.5f || truck.Condition < 99.5f) Fail("old save truck not initialised to a full tank and no damage");
            P.Teleport(P.SpawnPoint, 90f);
            yield return Wait(0.5f);
        }
    }
}
