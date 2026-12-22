using System;
using System.Collections;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Automated smoke test, used by CI on the built .app:
    ///   TheLastCounty.app/Contents/MacOS/... -batchmode -nographics -logFile smoke.log -tlcSmokeTest
    /// Boots the game, starts a new game, then walks the whole story: teleports to every
    /// objective, kills the enemies spawned near it, advances every step of every mission and
    /// opens the ending screen. Any exception or error logged in the process fails the test.
    /// Prints "TLC_SMOKE_RESULT ..." and quits with exit code 0 (ok) or 2 (errors) / 3 (timeout).
    /// Has no effect on normal play.
    /// </summary>
    public partial class SmokeTest : MonoBehaviour
    {
        public static bool Requested
        {
            get
            {
                foreach (var a in Environment.GetCommandLineArgs())
                    if (string.Equals(a, "-tlcSmokeTest", StringComparison.OrdinalIgnoreCase)) return true;
                return false;
            }
        }

        static bool hooked;
        static int errors;
        static string firstError;
        static readonly System.Collections.Generic.List<string> errorList = new System.Collections.Generic.List<string>();
        static float startTime;

        /// <summary>Called as early as possible (bootstrap Awake) so boot errors are counted too.</summary>
        public static void Hook()
        {
            if (hooked) return;
            hooked = true;
            startTime = Time.realtimeSinceStartup;
            Application.logMessageReceived += OnLog;
            Debug.Log("TLC_SMOKE start");
            var go = new GameObject("SmokeTestWatchdog");
            DontDestroyOnLoad(go);
            go.AddComponent<SmokeWatchdog>();
        }

        static void OnLog(string msg, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            // the smoke test's own checks report failures as "TLC_SMOKE ..." errors: they count too
            if (msg != null && msg.StartsWith("TLC_SMOKE_RESULT")) return;
            errors++;
            if (firstError == null) firstError = msg + "\n" + stack;
            if (errorList.Count < 20) { string line = msg ?? ""; int nl = line.IndexOf('\n'); errorList.Add(nl > 0 ? line.Substring(0, nl) : line); }
        }

        public static void Finish(string phase)
        {
            float t = Time.realtimeSinceStartup - startTime;
            Debug.Log("TLC_SMOKE_RESULT phase=" + phase + " errors=" + errors + " seconds=" + t.ToString("0.0"));
            for (int i = 0; i < errorList.Count; i++) Debug.Log("TLC_SMOKE_ERROR " + (i + 1) + ": " + errorList[i]);
            if (firstError != null) Debug.Log("TLC_SMOKE_FIRST_ERROR " + firstError);
            Application.Quit(phase == "complete" ? (errors == 0 ? 0 : 2) : 3);
        }

        IEnumerator Start()
        {
            Debug.Log("TLC_SMOKE boot complete, starting new game");
            var gm = GameManager.I;
            SaveSystem.ResetSmokeFolder();   // scratch folder only: the player's stories are never touched
            gm.StartNewGame();
            gm.DamageTakenMultiplier = 0f;
            yield return Wait(3f);
            Debug.Log("TLC_SMOKE real models spawned=" + PH.Spawned);
            string shots = Arg("-tlcShots");
            AudioCheck();
            CastCheck();
            if (CastLabMode) { yield return CastLab(shots); Finish("complete"); yield break; }
            if (WorldLabMode) { yield return WorldLab(shots); Finish("complete"); yield break; }
            if (HandsLabMode) { yield return HandsLab(shots); Finish("complete"); yield break; }
            if (EnemyLabMode) { yield return EnemyLab(shots); Finish("complete"); yield break; }
            if (!string.IsNullOrEmpty(shots)) yield return Tour(shots);
            yield return SceneryCheck(shots);
            yield return RuralCheck(shots);
            yield return InquiryCheck();
            yield return GearCheck(shots);
            yield return CombatCheck();
            yield return TruckShelterCheck();
            yield return SleepCheck();
            yield return LifeCheck(shots);
            yield return CountyCheck();
            yield return FaunaCheck();
            yield return LivingCheck();
            yield return RealismCheck();
            SaveRoundTrip("intro");
            yield return Wait(1f);

            var mm = MissionManager.I;
            int guard = 0;
            while (mm.Current != null && guard++ < 400)
            {
                var step = mm.CurrentStep;
                if (step == null) break;
                Debug.Log("TLC_SMOKE mission=" + mm.Current.id + " step=" + mm.stepIndex + " : " + mm.ObjectiveText);
                if (!midSaveDone && mm.Current.id == "m3" && mm.stepIndex == 1)
                {
                    midSaveDone = true;
                    SaveRoundTrip("m3");
                    yield return Wait(1f);
                    step = mm.CurrentStep;
                }
                if (!wadeShotDone && mm.Current.id == "c2_parrish" && mm.stepIndex >= 1)
                {
                    wadeShotDone = true;
                    yield return Wait(1f);
                    GroundAudit("c2_parrish");
                    var office = WorldBuilder.I != null ? WorldBuilder.I.Refs.motelOffice : null;
                    if (!string.IsNullOrEmpty(shots) && office != null && PlayerController.I != null)
                    {
                        var at = office.TransformPoint(new Vector3(-0.6f, 0.1f, -2.4f));
                        var look = office.TransformPoint(new Vector3(1.8f, 1f, 0.5f));
                        DayNight.I?.SetHour(11f);
                        PlayerController.I.Teleport(at, Mathf.Atan2(look.x - at.x, look.z - at.z) * Mathf.Rad2Deg);
                        yield return Wait(2f);
                        Capture(System.IO.Path.Combine(shots, "18_motel_wade.png"));
                    }
                    step = mm.CurrentStep;
                }
                if (!c2SaveDone && mm.Current.id == "c2_otis" && mm.stepIndex == 3)
                {
                    c2SaveDone = true;
                    SaveRoundTrip("c2_otis");
                    yield return Wait(1f);
                    step = mm.CurrentStep;
                }
                yield return Chapter3Hooks(mm, shots);
                step = mm.CurrentStep;
                if (step == null) break;
                Vector3? marker = step.marker?.Invoke();
                if (marker.HasValue && PlayerController.I != null)
                {
                    Vector3 p = marker.Value + new Vector3(2.5f, 0f, 2.5f);
                    PlayerController.I.Teleport(WorldMap.Ground(new Vector2(p.x, p.z), 0.2f), PlayerController.I.transform.eulerAngles.y);
                }
                bool c3 = mm.Current.id.StartsWith("c3");
                yield return Wait(c3 ? 1.8f : 2.5f);
                KillNearbyEnemies(80f);
                yield return Wait(c3 ? 0.6f : 1.0f);
                if (mm.CurrentStep == step) mm.DebugAdvanceStep();
                yield return Wait(c3 ? 0.3f : 0.5f);
            }
            yield return Chapter3After(shots);
            yield return UpdateChecks(shots);
            yield return StoriesCheck();

            Debug.Log("TLC_SMOKE story walked, enemies alive=" + EnemyBase.All.Count + ", opening journal and ending");
            UIManager.I?.ToggleJournal(true);
            yield return Wait(1f);
            UIManager.I?.ToggleJournal(false);
            yield return Wait(0.5f);
            gm.ShowEnding();
            yield return Wait(3f);
            Finish("complete");
        }

        static string Arg(string name)
        {
            var a = Environment.GetCommandLineArgs();
            for (int i = 0; i < a.Length - 1; i++) if (string.Equals(a[i], name, StringComparison.OrdinalIgnoreCase)) return a[i + 1];
            return null;
        }

        static bool midSaveDone, c2SaveDone, wadeShotDone;

        /// <summary>
        /// Feet/tyres vs the surface below: every active NPC and parked car is probed with a ray from just above
        /// its root; a gap over 8 cm is reported as floating, under -8 cm as sunk.
        /// </summary>
        static void GroundAudit(string label)
        {
            Physics.SyncTransforms();
            int n = 0, bad = 0; string worst = "-"; float worstD = 0f;
            void Probe(Transform t, float up)
            {
                var hits = Physics.RaycastAll(t.position + Vector3.up * up, Vector3.down, up + 2f, ~((1 << Layers.Player) | (1 << Layers.Viewmodel)), QueryTriggerInteraction.Ignore);
                float best = float.NegativeInfinity;
                foreach (var h in hits) if (!h.collider.transform.IsChildOf(t) && h.point.y > best) best = h.point.y;
                if (float.IsNegativeInfinity(best)) return;
                float d = t.position.y - best; n++;
                if (Mathf.Abs(d) > 0.08f) { bad++; Debug.LogWarning("TLC_SMOKE ground " + label + " " + t.name + " dy=" + d.ToString("0.00") + " at " + t.position); }
                if (Mathf.Abs(d) > Mathf.Abs(worstD)) { worstD = d; worst = t.name; }
            }
            foreach (var npc in FindObjectsByType<NpcCharacter>(FindObjectsSortMode.None)) if (npc.isActiveAndEnabled) Probe(npc.transform, 0.35f);
            foreach (var tr in FindObjectsByType<Transform>(FindObjectsSortMode.None))
                if (tr.name == "Car" || tr.name == "Pickup" || tr.name == "PoliceCar") Probe(tr, 0.1f);
            Debug.Log("TLC_SMOKE ground " + label + " probed=" + n + " off=" + bad + " worst=" + worst + " dy=" + worstD.ToString("0.00"));
        }

        /// <summary>Sleeps through a night (bed / truck path): clock must jump to dawn on the next day.</summary>
        static IEnumerator SleepCheck()
        {
            var dn = DayNight.I;
            if (dn == null) yield break;
            float h0 = dn.hour; int d0 = dn.day;
            dn.SetHour(23f);
            if (!SleepSystem.CanSleep(out string why)) { Debug.Log("TLC_SMOKE sleep skipped: " + why); dn.SetHour(h0); yield break; }
            SleepSystem.TrySleep("teste");
            float t = 0f;
            while (SleepSystem.Sleeping && t < 12f) { t += Time.unscaledDeltaTime; yield return null; }
            bool ok = !SleepSystem.Sleeping && Mathf.Abs(dn.hour - SleepSystem.WakeHour) < 0.1f && dn.day == d0 + 1;
            if (ok) Debug.Log("TLC_SMOKE sleep ok day=" + dn.day + " hour=" + dn.ClockText() + " weather=" + dn.WeatherName);
            else Debug.LogError("TLC_SMOKE sleep failed sleeping=" + SleepSystem.Sleeping + " day=" + dn.day + " hour=" + dn.hour);
            dn.SetDay(d0); dn.SetHour(h0);
        }

        /// <summary>Writes the save file, reads it back and rebuilds the session from it in place.</summary>
        static void SaveRoundTrip(string label)
        {
            var mm = MissionManager.I;
            string before = mm.missionIndex + "/" + mm.stepIndex;
            SaveSystem.SaveNow(true);
            var d = SaveSystem.ReadFile();
            if (d == null) { Debug.LogError("TLC_SMOKE save " + label + " not written to " + SaveSystem.FilePath); return; }
            SaveSystem.Apply(d);
            string after = mm.missionIndex + "/" + mm.stepIndex;
            Debug.Log("TLC_SMOKE save " + label + " ok flags=" + d.flags.Count + " evidence=" + d.evidence.Count + " consumed=" + d.consumed.Count + " step " + before + " -> " + after + (before == after ? "" : " MISMATCH"));
            if (before != after) Debug.LogError("TLC_SMOKE save resume mismatch " + before + " vs " + after);
        }

        /// <summary>Weapons (draw/switch/holster), the hand torch and the drivable truck (enter, drive, brake, exit).</summary>
        static IEnumerator GearCheck(string dir)
        {
            var P = PlayerController.I; var truck = Vehicle.PlayerTruck;
            if (P == null) yield break;
            bool shots = !string.IsNullOrEmpty(dir);
            void Snap(string n) { if (shots) Capture(System.IO.Path.Combine(dir, n + ".png")); }
            DayNight.I?.SetHour(10.5f);
            P.Teleport(P.SpawnPoint, 90f);
            yield return Wait(0.5f);
            var hub = P.Weapons;
            if (hub != null)
            {
                hub.Give(1); hub.Give(2);
                for (int s = 0; s < 3; s++)
                {
                    hub.Equip(s);
                    yield return Wait(1.2f);
                    // the hands are judged on these shots: wait for the draw to finish (game time)
                    { float bt = 0f, bend = Time.realtimeSinceStartup + 20f; while (hub.Current != null && hub.Current.Busy && bt < 3f && Time.realtimeSinceStartup < bend) { bt += Time.deltaTime; yield return null; } }
                    yield return Wait(0.3f);
                    Debug.Log("TLC_SMOKE gear slot=" + s + " current=" + (hub.Current != null ? hub.Current.DisplayName + " mag=" + hub.Current.Mag : "none"));
                    Snap("14_gear_slot" + s);
                    // reload from empty: exercises the hand choreography (magazine/slide, shell feeding, bolt work)
                    var gun = hub.Current;
                    if (gun != null)
                    {
                        P.Inv.AmmoReserve = Mathf.Max(P.Inv.AmmoReserve, 16); P.Inv.Shells = Mathf.Max(P.Inv.Shells, 12); P.Inv.RifleRounds = Mathf.Max(P.Inv.RifleRounds, 10);
                        gun.Mag = 0;
                        if (gun is Pistol pi) pi.StartReload(); else if (gun is LongGun lg) lg.StartReload();
                        yield return Wait(1.2f);
                        Snap("14_gear_reload" + s);
                        // wait in game time (software-rendered CI runs at ~1 fps, where real seconds are not game seconds)
                        float gameT = 0f, realEnd = Time.realtimeSinceStartup + 60f;
                        while (gameT < 6f && (gun.Busy || gun.Mag != gun.MagSize) && Time.realtimeSinceStartup < realEnd) { gameT += Time.deltaTime; yield return null; }
                        if (gun.Mag != gun.MagSize || gun.Busy) Debug.LogError("TLC_SMOKE reload failed slot=" + s + " mag=" + gun.Mag + "/" + gun.MagSize + " busy=" + gun.Busy);
                        else Debug.Log("TLC_SMOKE reload ok slot=" + s + " mag=" + gun.Mag);
                    }
                }
                hub.HolsterNow();
                yield return Wait(1f);
                if (!P.FlashlightOn) P.ToggleFlashlight();
                yield return Wait(1f);
                Snap("15_hand_torch");
                P.ToggleFlashlight();
            }
            if (truck == null) { Debug.LogError("TLC_SMOKE truck missing"); yield break; }
            Vector3 start = truck.transform.position;
            truck.Enter(P);
            Vehicle.DebugDrive = new Vector2(0f, 1f);
            yield return Wait(4f);
            Snap("16_truck_chase");
            Vehicle.DebugDrive = new Vector2(0.6f, 1f);
            yield return Wait(1.5f);
            Vehicle.DebugDrive = new Vector2(0f, -1f);
            yield return Wait(2.5f);
            Vehicle.DebugDrive = Vector2.zero;
            yield return Wait(1f);
            float moved = Vector3.Distance(start, truck.transform.position);
            Debug.Log("TLC_SMOKE truck moved=" + moved.ToString("0.0") + "m speedNow=" + truck.SpeedKmh.ToString("0") + "kmh upright=" + Vector3.Dot(truck.transform.up, Vector3.up).ToString("0.00"));
            Vehicle.DebugDrive = null;
            truck.Exit();
            yield return Wait(1f);
            Debug.Log("TLC_SMOKE truck exit ok, inVehicle=" + P.InVehicle + " playerY=" + P.transform.position.y.ToString("0.0"));
            P.Teleport(P.SpawnPoint, 90f);
            yield return Wait(0.5f);
        }

        /// <summary>Opens and drives the interrogation and deduction screens to catch UI errors.</summary>
        static IEnumerator InquiryCheck()
        {
            var ui = UIManager.I;
            if (ui == null || CaseContent.EliInterrogation == null) yield break;
            Cases.Collect("coin"); Cases.Collect("boots");
            ui.ShowInterrogation(CaseContent.EliInterrogation);
            yield return Wait(0.5f);
            ui.Ask(CaseContent.EliInterrogation.topics[1]);
            yield return Wait(0.5f);
            ui.Present(Cases.Evidence("boots"));
            yield return Wait(0.5f);
            ui.CloseInquiry();
            yield return Wait(0.5f);
            ui.ShowDeduction(CaseContent.MooreDeduction(), null);
            yield return Wait(0.5f);
            ui.CloseInquiry();
            yield return Wait(0.5f);
            Debug.Log("TLC_SMOKE inquiry ui ok, contradicted eli_dig=" + Cases.Contradicted("eli_dig"));
        }

        /// <summary>Renders the player camera (with the weapon overlay) at key places/times to PNG files.</summary>
        static IEnumerator Tour(string dir)
        {
            System.IO.Directory.CreateDirectory(dir);
            var R = WorldBuilder.I != null ? WorldBuilder.I.Refs : null;
            var P = PlayerController.I;
            if (P == null || R == null) yield break;
            Vector3 G(Vector2 p) => WorldMap.Ground(p, 0.1f);
            float Yaw(Vector3 from, Vector3 to) => Mathf.Atan2(to.x - from.x, to.z - from.z) * Mathf.Rad2Deg;
            IEnumerator Shot(string name, Vector3 pos, Vector3 look, float hour)
            {
                DayNight.I?.SetHour(hour);
                P.Teleport(pos, Yaw(pos, look));
                yield return Wait(2.2f);
                KillNearbyEnemies(60f);
                Diag(name);
                Capture(System.IO.Path.Combine(dir, name + ".png"));
            }
            yield return Lineup(dir);
            Aerial(dir, "00_aerial_town", G(WorldMap.Town) + new Vector3(-70f, 45f, -70f), G(WorldMap.Town));
            Aerial(dir, "00_aerial_church", G(WorldMap.Church) + new Vector3(30f, 25f, -40f), G(WorldMap.Church));
            Vector3 town = G(new Vector2(-48f, -3f));
            yield return Shot("01_town_morning", town, G(new Vector2(20f, 2f)), 9f);
            yield return Shot("02_town_street_sidewalk", G(new Vector2(18f, -6.4f)), G(new Vector2(-30f, 4f)), 11f);
            yield return Shot("03_sheriff_office", R.sheriffStation.TransformPoint(new Vector3(5.5f, 0.1f, -5f)), R.sheriffStation.TransformPoint(new Vector3(-3f, 0.8f, 0f)), 10f);
            yield return Shot("04_bar_interior", R.bar.TransformPoint(new Vector3(5.5f, 0.1f, -4.5f)), R.bar.TransformPoint(new Vector3(-3f, 1f, 4f)), 14f);
            if (R.store != null) yield return Shot("05_store_dorothy", R.store.TransformPoint(new Vector3(-2f, 0.1f, -5.5f)), R.store.TransformPoint(new Vector3(3.5f, 1f, -2f)), 10f);
            yield return Shot("06_church_graveyard", G(WorldMap.Church + new Vector2(-4f, -22f)), G(WorldMap.Church + new Vector2(-10f, 6f)), 16f);
            yield return Shot("07_gas_station", G(WorldMap.GasStation + new Vector2(-22f, -18f)), G(WorldMap.GasStation), 12f);
            yield return Shot("08_farm", G(WorldMap.Farmhouse + new Vector2(18f, -16f)), G(WorldMap.Farmhouse), 9.5f);
            yield return Shot("09_forest", G(new Vector2(-40f, 190f)), G(new Vector2(-60f, 240f)), 13f);
            yield return Shot("10_cabin", G(WorldMap.Cabin + new Vector2(6f, -14f)), G(WorldMap.Cabin), 15f);
            yield return Shot("11_town_sunset", town, G(new Vector2(20f, 2f)), 17.9f);
            yield return Shot("12_town_night", town, G(new Vector2(20f, 2f)), 22.5f);
            yield return Shot("13_lake", G(WorldMap.Lake + new Vector2(-20f, -58f)), G(WorldMap.Lake), 8f);
            // parked cars: tyres on the asphalt / shoulder, the Parrish wagon east of the collapsed-bridge roadblock
            if (R.parrishCar != Vector3.zero)
            {
                var pc = new Vector2(R.parrishCar.x, R.parrishCar.z);
                yield return Shot("16_parrish_car", G(pc + new Vector2(-5.5f, 5.5f)), R.parrishCar, 10.5f);
                yield return Shot("16_parrish_car_road", G(pc + new Vector2(7f, -8.5f)), R.parrishCar, 10.5f);
            }
            yield return Shot("17_parked_car_town", G(new Vector2(-30.5f, -9.8f)), G(new Vector2(-25f, -4.6f)), 11f);
            yield return Shot("17_parked_police", G(WorldMap.Sheriff + new Vector2(1f, -14.5f)), G(WorldMap.Sheriff + new Vector2(6f, -9.5f)), 11f);
            GroundAudit("tour");
            DayNight.I?.SetHour(8.5f);
            Debug.Log("TLC_SMOKE screenshots written to " + dir);
        }

        /// <summary>All modelled characters side by side, animated (idle / walk / talk / aim), far from the world.</summary>
        static IEnumerator Lineup(string dir)
        {
            yield return LineupOf(dir, new[] { "harper", "ruth", "hank", "caleb", "eli", "dorothy", "gene", "joe", "abernathy", "tommy", "ray", "martha", "bud", "lucy", "poss0", "poss1", "poss2", "poss3", "gunner", "creature", "reyes", "walter", "crane", "pruitt", "lyle", "thug0", "thug1", "thug2", "nora", "wade", "earl", "june", "otis", "amos", "vernon" }, "00_characters");
            yield return LineupOf(dir, Chapter3Ids, "00_characters_c3");
        }

        static IEnumerator LineupOf(string dir, string[] ids, string file)
        {
            var root = new GameObject("SmokeLineup").transform;
            root.position = new Vector3(0f, 900f, 0f);
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane); ground.transform.SetParent(root, false);
            ground.transform.localScale = Vector3.one * 4f; ground.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(0.42f, 0.4f, 0.36f));
            int n = 0;
            for (int i = 0; i < ids.Length; i++)
            {
                var h = new GameObject(ids[i]).transform; h.SetParent(root, false);
                h.localPosition = new Vector3((i % 10 - 4.5f) * 0.95f + (i / 10) * 0.47f, 0f, (i / 10) * 2.4f);
                h.localRotation = Quaternion.Euler(0f, 180f, 0f);
                var b = CharacterModels.Spawn(ids[i], h);
                if (b == null) { Debug.LogWarning("TLC_SMOKE character missing " + ids[i]); continue; }
                var a = HumanAnimator.Attach(b, h);
                if (i % 4 == 1) a.speedOverride = 1.3f; else if (i % 4 == 2) a.talking = true; else if (i % 4 == 3 && i >= 14) a.aiming = true;
                n++;
            }
            DayNight.I?.SetHour(11f);
            float ts = Time.timeScale; Time.timeScale = 1f;   // a start-of-game overlay may have paused time
            yield return Wait(1.5f);
            for (int f = 0; f < 20; f++) yield return null;      // slow software renderers: let the animators run several frames
            var c = TempCam(root.position + new Vector3(0f, 2.4f, -8.5f), root.position + new Vector3(0f, 0.9f, 1.2f));
            c.fieldOfView = 50f;
            Render(c, System.IO.Path.Combine(dir, file + ".png"));
            c.transform.position = root.position + new Vector3(-3.3f, 1.62f, -1.5f);
            c.transform.rotation = Quaternion.LookRotation(new Vector3(0f, -0.08f, 1f));
            c.fieldOfView = 40f;
            Render(c, System.IO.Path.Combine(dir, file + "_close.png"));
            Debug.Log("TLC_SMOKE characters spawned=" + n + "/" + ids.Length);
            Time.timeScale = ts;
            Destroy(c.gameObject); Destroy(root.gameObject);
        }

        static Camera TempCam(Vector3 pos, Vector3 look)
        {
            var go = new GameObject("SmokeCam");
            go.transform.position = pos; go.transform.rotation = Quaternion.LookRotation(look - pos);
            var c = go.AddComponent<Camera>();
            c.nearClipPlane = 0.1f; c.farClipPlane = 1500f; c.fieldOfView = 60f; c.allowHDR = true;
            c.cullingMask = ~(1 << Layers.Viewmodel);
            c.enabled = false;
            return c;
        }

        /// <summary>Known simple objects far from the world: tells a broken GPU apart from broken game geometry.</summary>
        static void Calibrate(string dir)
        {
            var root = new GameObject("SmokeCalibration").transform;
            root.position = new Vector3(0f, 900f, 0f);
            var cube = GameObject.CreatePrimitive(PrimitiveType.Cube); cube.transform.SetParent(root, false);
            cube.transform.localPosition = new Vector3(-1f, 1.6f, 7f); cube.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(0.8f, 0.15f, 0.1f));
            var sph = GameObject.CreatePrimitive(PrimitiveType.Sphere); sph.transform.SetParent(root, false);
            sph.transform.localPosition = new Vector3(1f, 1.6f, 7f); sph.GetComponent<Renderer>().sharedMaterial = Mats.Lit(new Color(0.2f, 0.6f, 0.9f));
            // real models as the game spawns them, plus two spheres with the barrel's PBR material:
            // left with its own mask, right with a black mask (rough, non-metal): if the right one looks glossy, the metallic-map variant is missing
            try
            {
                PH.Spawn("barrel", root, new Vector3(-3f, -1f, 7f), 0f, 1f, null, false);
                PH.Spawn("crate2", root, new Vector3(-1.2f, -1f, 7f), 30f, 1f, null, false);
                PH.Spawn("diningchair", root, new Vector3(1f, -1f, 7f), 200f, 1f, null, false);
                PH.Spawn("lamp1", root, new Vector3(4f, -1f, 9f), 0f, 0.6f, null, false);
                PH.GetMesh("barrel", null, out var mats);
                var ta = Resources.Load<TextAsset>("PH/Meshes/barrel");
                if (ta != null)
                {
                    var bb = ta.bytes; long sum = 0; for (int i = 0; i < bb.Length; i++) sum = (sum * 31 + bb[i]) & 0xFFFFFFF;
                    Debug.Log("TLC_SMOKE calib barrel.bytes len=" + bb.Length + " hash=" + sum + " head=" + BitConverter.ToString(bb, 0, Math.Min(48, bb.Length)));
                }
                else Debug.Log("TLC_SMOKE calib barrel.bytes missing");
                var tx = Resources.Load<Texture2D>("PH/Tex/barrel_01_d");
                Debug.Log("TLC_SMOKE calib tex barrel_01_d=" + (tx != null ? tx.width + "x" + tx.height + " " + tx.format : "null") + " any=" + (Resources.Load("PH/Tex/barrel_01_d") is UnityEngine.Object o ? o.GetType().Name : "null") +
                    " basemap=" + (mats != null && mats.Length > 0 && mats[0].GetTexture("_BaseMap") != null ? mats[0].GetTexture("_BaseMap").name : "null"));
                if (mats != null && mats.Length > 0)
                {
                    var s1 = GameObject.CreatePrimitive(PrimitiveType.Sphere); s1.transform.SetParent(root, false);
                    s1.transform.localPosition = new Vector3(-3f, 1.6f, 7f); s1.GetComponent<Renderer>().sharedMaterial = mats[0];
                    var rough = new Material(mats[0]);
                    var black = new Texture2D(2, 2, TextureFormat.RGBA32, false, true);
                    black.SetPixels(new[] { Color.clear, Color.clear, Color.clear, Color.clear }); black.Apply();
                    rough.SetTexture("_MetallicGlossMap", black);
                    var s2 = GameObject.CreatePrimitive(PrimitiveType.Sphere); s2.transform.SetParent(root, false);
                    s2.transform.localPosition = new Vector3(3f, 1.6f, 7f); s2.GetComponent<Renderer>().sharedMaterial = rough;
                    Debug.Log("TLC_SMOKE calib mat " + mats[0].shader.name + " keywords=" + string.Join(",", mats[0].shaderKeywords));
                }
            }
            catch (Exception e) { Debug.LogWarning("calib ph: " + e); }
            // boot-time meshes vs fresh copies made now (barrel + a procedural building), behind the first row
            Mesh bootBarrel = PH.GetMesh("barrel", null, out var bm), bootBuilding = null; Material[] bmats = null;
            foreach (var r in FindObjectsByType<MeshRenderer>(FindObjectsSortMode.None))
            {
                var mf = r.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && mf.sharedMesh.name.Contains("Delegacia")) { bootBuilding = mf.sharedMesh; bmats = r.sharedMaterials; break; }
            }
            void Put(Mesh m, Material[] mm, Vector3 lp, float scale, string label)
            {
                if (m == null) { Debug.Log("TLC_SMOKE calib " + label + " missing"); return; }
                var go = new GameObject("calib_" + label); go.transform.SetParent(root, false); go.transform.localPosition = lp; go.transform.localScale = Vector3.one * scale;
                go.AddComponent<MeshFilter>().sharedMesh = m; go.AddComponent<MeshRenderer>().sharedMaterials = mm;
                Debug.Log("TLC_SMOKE calib " + label + " verts=" + m.vertexCount + " readable=" + m.isReadable + " fmt=" + m.indexFormat + " attrs=" + m.vertexAttributeCount + " streams=" + m.vertexBufferCount);
            }
            var plain = new[] { Mats.Lit(new Color(0.7f, 0.6f, 0.5f)) };
            try
            {   // the built-in cube rebuilt through the runtime Mesh API (same path as every procedural/PH mesh)
                var src = Prim.Get(PrimitiveType.Cube);
                var rc = new Mesh { name = "runtime_cube" };
                rc.vertices = src.vertices; rc.normals = src.normals; rc.uv = src.uv; rc.SetTriangles(src.triangles, 0); rc.RecalculateBounds(); rc.RecalculateTangents();
                Put(rc, plain, new Vector3(-1f, 3.2f, 7f), 1f, "runtime_cube");
            }
            catch (Exception e) { Debug.LogWarning("runtime cube: " + e.Message); }
            Put(bootBarrel, plain, new Vector3(-3f, -1f, 12f), 1.5f, "barrel_boot");
            Put(bootBarrel != null && bootBarrel.isReadable ? Instantiate(bootBarrel) : null, plain, new Vector3(-1f, -1f, 12f), 1.5f, "barrel_copy_now");
            Put(bootBuilding, plain, new Vector3(-9f, -1f, 30f), 0.6f, "building_boot");
            Put(bootBuilding != null && bootBuilding.isReadable ? Instantiate(bootBuilding) : null, plain, new Vector3(6f, -1f, 30f), 0.6f, "building_copy_now");
            var c = TempCam(root.position + new Vector3(0f, 0.6f, -1f), root.position + new Vector3(0f, 0f, 7f));
            Render(c, System.IO.Path.Combine(dir, "00_calibration.png"));
            // re-send the boot meshes' data to the GPU and render again
            try
            {
                if (bootBarrel != null && bootBarrel.isReadable) { bootBarrel.MarkModified(); bootBarrel.UploadMeshData(false); }
                if (bootBuilding != null && bootBuilding.isReadable) { bootBuilding.MarkModified(); bootBuilding.UploadMeshData(false); }
            }
            catch (Exception e) { Debug.LogWarning("reupload: " + e.Message); }
            Render(c, System.IO.Path.Combine(dir, "00_calibration_reupload.png"));
            var allTex = Resources.LoadAll("PH/Tex");
            var types = new System.Collections.Generic.Dictionary<string, int>();
            foreach (var o in allTex) { var k = o.GetType().Name; types[k] = types.TryGetValue(k, out var v) ? v + 1 : 1; }
            Debug.Log("TLC_SMOKE calib PH/Tex objects=" + allTex.Length + " types=" + string.Join(",", System.Linq.Enumerable.Select(types, kv => kv.Key + ":" + kv.Value)));
            Destroy(c.gameObject); Destroy(root.gameObject);
        }

        static void Aerial(string dir, string name, Vector3 pos, Vector3 look)
        {
            var c = TempCam(pos, look);
            Render(c, System.IO.Path.Combine(dir, name + ".png"));
            Destroy(c.gameObject);
        }

        /// <summary>Logs camera, lighting and the renderers right in front of the camera (to explain a bad screenshot).</summary>
        static void Diag(string name)
        {
            try
            {
                var cam = PlayerController.I.cam; var t = cam.transform; var s = RenderSettings.sun;
                Debug.Log("TLC_SMOKE diag " + name + " cam=" + t.position + " euler=" + t.eulerAngles + " fov=" + cam.fieldOfView +
                    " sun=" + (s != null ? s.intensity.ToString("F2") + " " + s.color + " rot=" + s.transform.eulerAngles + " on=" + s.isActiveAndEnabled : "null") +
                    " amb=" + RenderSettings.ambientMode + " sky=" + RenderSettings.ambientSkyColor + " eq=" + RenderSettings.ambientEquatorColor +
                    " skybox=" + (RenderSettings.skybox != null ? RenderSettings.skybox.shader.name : "null") + " fog=" + RenderSettings.fogDensity +
                    " pipe=" + (UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline != null ? UnityEngine.Rendering.GraphicsSettings.currentRenderPipeline.name : "null") +
                    " gfx=" + SystemInfo.graphicsDeviceType + "/" + SystemInfo.graphicsDeviceName + " colorSpace=" + QualitySettings.activeColorSpace);
            }
            catch (Exception e) { Debug.LogWarning("TLC_SMOKE diag failed: " + e.Message); }
        }

        static void Capture(string path) => Render(PlayerController.I.cam, path);

        static void Render(Camera cam, string path)
        {
            try
            {
                var rt = RenderTexture.GetTemporary(1600, 900, 24, RenderTextureFormat.ARGB32);
                var prev = cam.targetTexture;
                cam.targetTexture = rt;
                cam.Render();
                var vc = cam == PlayerController.I.cam ? PlayerController.I.viewCam : null;
                bool stacked = false;
                try { stacked = cam.GetComponent<UnityEngine.Rendering.Universal.UniversalAdditionalCameraData>()?.cameraStack?.Contains(vc) ?? false; } catch { }
                if (vc != null && !stacked) { var vp = vc.targetTexture; vc.targetTexture = rt; vc.Render(); vc.targetTexture = vp; }
                cam.targetTexture = prev;
                var active = RenderTexture.active;
                RenderTexture.active = rt;
                var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
                tex.Apply();
                RenderTexture.active = active;
                RenderTexture.ReleaseTemporary(rt);
                System.IO.File.WriteAllBytes(path, tex.EncodeToPNG());
                var px = tex.GetPixels32(); double sum = 0; for (int i = 0; i < px.Length; i += 97) sum += px[i].r + px[i].g + px[i].b;
                Debug.Log("TLC_SMOKE shot mean=" + (sum / (3.0 * (px.Length / 97 + 1))).ToString("F1"));
                Destroy(tex);
                Debug.Log("TLC_SMOKE shot " + System.IO.Path.GetFileName(path));
            }
            catch (Exception e) { Debug.LogWarning("TLC_SMOKE shot failed " + path + ": " + e.Message); }
        }

        static void KillNearbyEnemies(float radius)
        {
            if (PlayerController.I == null) return;
            Vector3 pp = PlayerController.I.transform.position;
            foreach (var e in EnemyBase.All.ToArray())
            {
                if (e == null || !e.IsAlive) continue;
                if ((e.transform.position - pp).sqrMagnitude > radius * radius) continue;
                e.TakeDamage(new DamageInfo { amount = 100000f, point = e.transform.position + Vector3.up, direction = Vector3.forward, headshot = true, source = PlayerController.I.gameObject });
            }
        }

        static IEnumerator Wait(float seconds)
        {
            float end = Time.realtimeSinceStartup + seconds;
            while (Time.realtimeSinceStartup < end) yield return null;
        }

        class SmokeWatchdog : MonoBehaviour
        {
            // real seconds for the whole run; the Linux preview renders in software (llvmpipe) and passes a longer one.
            // Mac: ~1225 s before the Fase 3 life check, ~1380 s with it (two real walks of the cook), hence 1800.
            float timeout = -1f; int deaths = -1;
            void Update()
            {
                // the run plays with damage off (Start sets it), but SaveSystem.Apply restores the saved difficulty and with it
                // the damage multiplier: every save / load round trip of the checks turned damage back on for the rest of the
                // run, and a death respawns the enemies with full health in the middle of a check. Keep it off.
                var gm = GameManager.I;
                if (gm != null)
                {
                    if (gm.DamageTakenMultiplier != 0f) gm.DamageTakenMultiplier = 0f;
                    if (deaths >= 0 && gm.Deaths > deaths && gm.State == GameState.Dead) Debug.Log("TLC_SMOKE note: player died (deaths " + deaths + " -> " + gm.Deaths + ")");
                    deaths = gm.Deaths;
                }
                if (timeout < 0f) timeout = float.TryParse(Arg("-tlcSmokeTimeout"), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float t) && t > 60f ? t : 1800f;
                if (Time.realtimeSinceStartup - startTime > timeout) { enabled = false; Finish("timeout"); }
            }
        }
    }
}
