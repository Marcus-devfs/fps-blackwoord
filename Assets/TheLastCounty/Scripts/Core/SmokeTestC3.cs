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
                    Debug.Log("TLC_SMOKE c3 brandt hp=" + (brandt != null ? brandt.health.ToString("0") : "gone") + " surrendered=" + ok);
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
        /// Blackwood to Ashford without teleports: samples Route 9 from the Blackwood town to Ashford for holes, then
        /// drives the player's truck down the Crow Pass and over the Ash bridge with a simple autopilot.
        /// </summary>
        static IEnumerator TravelCheck()
        {
            var P = PlayerController.I;
            var R = WorldBuilder.I.Refs;
            if (R.eastRoadblock != null && R.eastRoadblock.activeSelf) Debug.LogError("TLC_SMOKE c3 travel: Route 9 roadblock still closed after the briefing");
            // 1) the road surface along Route 9, x 150..1100: a collider under every sample, no cliffs
            Physics.SyncTransforms();
            var r9 = WorldMap.Roads[0];
            int samples = 0, miss = 0, sunk = 0; float maxStep = 0f, prevY = float.NaN; Vector2 worst = Vector2.zero; string worstHit = "";
            int mask = ~((1 << Layers.Player) | (1 << Layers.Viewmodel));
            for (int i = 0; i + 1 < r9.pts.Length; i++)
            {
                Vector2 a = r9.pts[i], b = r9.pts[i + 1];
                if (b.x < 150f || a.x > 1100f) continue;
                int n = Mathf.Max(1, Mathf.CeilToInt(Vector2.Distance(a, b) / 3f));
                for (int k = 0; k < n; k++)
                {
                    Vector2 p = Vector2.Lerp(a, b, k / (float)n);
                    float h = WorldMap.Height(p.x, p.y);
                    samples++;
                    if (!Physics.Raycast(new Vector3(p.x, h + 25f, p.y), Vector3.down, out var hit, 40f, mask, QueryTriggerInteraction.Ignore)) { miss++; worst = p; prevY = float.NaN; continue; }
                    if (!float.IsNaN(prevY)) { float st = Mathf.Abs(hit.point.y - prevY); if (st > maxStep) { maxStep = st; worst = p; worstHit = hit.collider.name; } }
                    // what the wheels ride must be the road's own height (the carved river bed is not a road)
                    if (hit.point.y < WorldMap.RoadSurface(p.x, p.y) - 0.35f) sunk++;
                    prevY = hit.point.y;
                }
            }
            Debug.Log("TLC_SMOKE c3 travel route9 samples=" + samples + " miss=" + miss + " maxStep=" + maxStep.ToString("0.00") + "m at " + worst + " (" + worstHit + ") belowRoad=" + sunk);
            if (miss > 0) Debug.LogError("TLC_SMOKE c3 travel: holes in Route 9 near " + worst);
            if (sunk > 0) Debug.LogError("TLC_SMOKE c3 travel: " + sunk + " Route 9 samples have no surface at road height (bridge deck?)");
            if (maxStep > 1.2f) Debug.LogError("TLC_SMOKE c3 travel: step of " + maxStep.ToString("0.0") + " m on Route 9 near " + worst);

            // 2) the truck down the pass and over the bridge
            var truck = Vehicle.PlayerTruck;
            if (truck == null) { Debug.LogError("TLC_SMOKE c3 travel: no truck"); yield break; }
            Vector2 s = new Vector2(565f, 36f);
            truck.PlaceAt(WorldMap.Ground(s, 0.6f), 92f);
            yield return Wait(0.6f);
            truck.Enter(P);
            float t = 0f, minY = float.MaxValue, landRide = float.NaN, minRide = float.MaxValue; bool crossed = false;
            var lane = new List<Vector2>();
            foreach (var p in r9.pts) if (p.x >= 540f && p.x <= 900f) lane.Add(p + new Vector2(0f, -2f));
            int li = 0;
            while (t < 40f)
            {
                t += Time.deltaTime;
                Vector3 tp = truck.transform.position;
                while (li < lane.Count - 1 && lane[li].x < tp.x + 6f) li++;
                Vector3 to = new Vector3(lane[li].x - tp.x, 0f, lane[li].y - tp.z);
                float err = Vector3.SignedAngle(Vector3.ProjectOnPlane(truck.transform.forward, Vector3.up), to, Vector3.up);
                float steer = Mathf.Clamp(err / 25f, -1f, 1f);
                float thr = truck.SpeedKmh > 62f ? -0.4f : truck.SpeedKmh > 50f ? 0f : 1f;
                Vehicle.DebugDrive = new Vector2(steer, thr);
                float ride = tp.y - WorldMap.RoadSurface(tp.x, tp.z);
                if (tp.x > 640f && tp.x < 660f) landRide = ride;
                if (tp.x > 660f && tp.x < 720f) { minY = Mathf.Min(minY, tp.y); minRide = Mathf.Min(minRide, ride); }
                if (tp.x > 760f) { crossed = true; break; }
                yield return null;
            }
            Vehicle.DebugDrive = Vector2.zero;
            yield return Wait(1f);
            float river = WorldMap.RiverLevel(WorldMap.Bridge);
            Vector3 end = truck.transform.position;
            float up = Vector3.Dot(truck.transform.up, Vector3.up);
            Debug.Log("TLC_SMOKE c3 travel truck crossed=" + crossed + " t=" + t.ToString("0.0") + "s end=" + end + " minYOnBridge=" + minY.ToString("0.0") + " river=" + river.ToString("0.0") + " upright=" + up.ToString("0.00") + " rideLand=" + landRide.ToString("0.00") + " rideBridge=" + minRide.ToString("0.00"));
            if (!crossed) Debug.LogError("TLC_SMOKE c3 travel: truck did not reach Ashford from the pass");
            if (minY < river + 0.5f || (!float.IsNaN(landRide) && minRide < landRide - 0.5f)) Debug.LogError("TLC_SMOKE c3 travel: truck fell off the bridge deck");
            if (up < 0.7f) Debug.LogError("TLC_SMOKE c3 travel: truck overturned");
            Vehicle.DebugDrive = null;
            truck.Exit();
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
