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
    public class SmokeTest : MonoBehaviour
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
            if (msg != null && msg.StartsWith("TLC_SMOKE")) return;
            errors++;
            if (firstError == null) firstError = msg + "\n" + stack;
        }

        public static void Finish(string phase)
        {
            float t = Time.realtimeSinceStartup - startTime;
            Debug.Log("TLC_SMOKE_RESULT phase=" + phase + " errors=" + errors + " seconds=" + t.ToString("0.0"));
            if (firstError != null) Debug.Log("TLC_SMOKE_FIRST_ERROR " + firstError);
            Application.Quit(phase == "complete" ? (errors == 0 ? 0 : 2) : 3);
        }

        IEnumerator Start()
        {
            Debug.Log("TLC_SMOKE boot complete, starting new game");
            var gm = GameManager.I;
            gm.StartNewGame();
            gm.DamageTakenMultiplier = 0f;
            yield return Wait(3f);

            var mm = MissionManager.I;
            int guard = 0;
            while (mm.Current != null && guard++ < 200)
            {
                var step = mm.CurrentStep;
                if (step == null) break;
                Debug.Log("TLC_SMOKE mission=" + mm.Current.id + " step=" + mm.stepIndex + " : " + mm.ObjectiveText);
                Vector3? marker = step.marker?.Invoke();
                if (marker.HasValue && PlayerController.I != null)
                {
                    Vector3 p = marker.Value + new Vector3(2.5f, 0f, 2.5f);
                    PlayerController.I.Teleport(WorldMap.Ground(new Vector2(p.x, p.z), 0.2f), PlayerController.I.transform.eulerAngles.y);
                }
                yield return Wait(2.5f);
                KillNearbyEnemies(80f);
                yield return Wait(1.0f);
                if (mm.CurrentStep == step) mm.DebugAdvanceStep();
                yield return Wait(0.5f);
            }

            Debug.Log("TLC_SMOKE story walked, enemies alive=" + EnemyBase.All.Count + ", opening journal and ending");
            UIManager.I?.ToggleJournal(true);
            yield return Wait(1f);
            UIManager.I?.ToggleJournal(false);
            yield return Wait(0.5f);
            gm.ShowEnding();
            yield return Wait(3f);
            Finish("complete");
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
            const float Timeout = 600f;
            void Update()
            {
                if (Time.realtimeSinceStartup - startTime > Timeout) { enabled = false; Finish("timeout"); }
            }
        }
    }
}
