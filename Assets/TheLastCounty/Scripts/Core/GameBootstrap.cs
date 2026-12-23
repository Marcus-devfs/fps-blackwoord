using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCounty
{
    /// <summary>
    /// Entry point. Lives on the "GameBootstrap" object of the main scene; if the scene is
    /// missing it (or another scene is opened) it is created automatically at runtime.
    /// Generates audio, the world, the player and all systems, then shows the main menu.
    /// </summary>
    public class GameBootstrap : MonoBehaviour
    {
        static GameBootstrap current;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void AutoCreate()
        {
            if (FindAnyObjectByType<GameBootstrap>() != null) return;
            if (FindAnyObjectByType<EnemyWeaponLab>() != null) return;   // standalone test bench: no game boot, no saves
            new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
        }

        void Awake()
        {
            if (current != null && current != this) { Destroy(gameObject); return; }
            current = this;
            if (SmokeTest.Requested) SmokeTest.Hook();
            Application.targetFrameRate = 120;
            QualitySettings.vSyncCount = 1;
            Time.timeScale = 1f;
        }

        void OnDestroy() { if (current == this) current = null; }

        void Start() { StartCoroutine(Boot()); }

        // ------------------------------------------------------------------ robust boot
        // Every phase is timed and guarded: an exception can no longer silently kill the
        // loading coroutine (which left the game frozen on the loading screen). Optional
        // phases log and continue; a failure in an essential phase is shown on screen.

        UIManager ui;
        string fatal;
        float phaseStart;

        void Begin(string phase) { phaseStart = Time.realtimeSinceStartup; Debug.Log("[Boot] " + phase + "..."); }
        void End(string phase) { Debug.Log("[Boot] " + phase + " ok (" + ((Time.realtimeSinceStartup - phaseStart) * 1000f).ToString("0") + " ms)"); }

        bool Step(string phase, System.Action a, bool essential)
        {
            Begin(phase);
            try { a(); End(phase); return true; }
            catch (System.Exception e) { Fail(phase, e, essential); return false; }
        }

        void Fail(string phase, System.Exception e, bool essential)
        {
            Debug.LogError("[Boot] FALHA em '" + phase + "': " + e);
            if (essential && fatal == null) fatal = phase + ": " + e.GetType().Name + " - " + e.Message;
        }

        /// <summary>Runs a coroutine step by step, catching exceptions (also in nested coroutines).</summary>
        IEnumerator Guard(IEnumerator e, string phase, bool essential)
        {
            while (true)
            {
                object cur;
                try { if (!e.MoveNext()) yield break; cur = e.Current; }
                catch (System.Exception ex) { Fail(phase, ex, essential); yield break; }
                if (cur is IEnumerator nested) yield return Guard(nested, phase, essential);
                else yield return cur;
            }
        }

        IEnumerator Boot()
        {
            Debug.Log("[Boot] The Last County " + Application.version + " | " + SystemInfo.operatingSystem + " | " + SystemInfo.processorType + " x" + SystemInfo.processorCount + " | " + SystemInfo.graphicsDeviceName + " | audio " + AudioSettings.outputSampleRate + " Hz");
            // reset static state (important after a restart)
            GameEvents.Reset();
            Mats.Reset();
            Props.NightLights.Clear();
            Props.NightEmissives.Clear();
            Props.ParkedCars.Clear();
            MeshBuilder.Parts.Clear();
            Economy.ResetNewGame();
            Needs.ResetNewGame();
            EnemyBase.NavReady = false;
            GameInput.BlockGameplay = false;
            yield return Resources.UnloadUnusedAssets();

            // remove stray scene cameras/lights (the player brings its own)
            foreach (var c in FindObjectsByType<Camera>(FindObjectsSortMode.None)) if (c.GetComponentInParent<PlayerController>() == null) Destroy(c.gameObject);
            foreach (var l in FindObjectsByType<Light>(FindObjectsSortMode.None)) if (l.type == LightType.Directional) Destroy(l.gameObject);

            var sys = new GameObject("Systems").transform;
            var gm = sys.gameObject.AddComponent<GameManager>();
            gm.State = GameState.Loading;
            var tmpCam = new GameObject("LoadingCamera").AddComponent<Camera>();
            tmpCam.clearFlags = CameraClearFlags.SolidColor; tmpCam.backgroundColor = Color.black;
            tmpCam.gameObject.AddComponent<AudioListener>();

            ui = UIManager.Create(sys);
            ui.ShowLoading(true);
            ui.SetLoading(0f, "Iniciando...");
            yield return null;

            new GameObject("Audio").transform.SetParent(sys, false);
            var audioGo = sys.Find("Audio").gameObject;
            audioGo.AddComponent<AudioManager>();
            var bank = audioGo.AddComponent<SoundBank>();
            Begin("audio");
            yield return Guard(bank.Generate(p => ui.SetLoading(p * 0.25f, "Gravando os sons do condado...")), "audio", false);
            End("audio");
            Step("music", () => AudioManager.I.SetMusic(bank.MusicMenu), false);
            ui.SetLoading(0.25f, "Preparando efeitos...");
            yield return null;

            Step("fx", () =>
            {
                var fx = new GameObject("FX").AddComponent<FX>();
                fx.transform.SetParent(sys, false);
                fx.Init();
            }, false);

            var worldGo = new GameObject("World");
            var world = worldGo.AddComponent<WorldBuilder>();
            Begin("world");
            yield return Guard(world.Build((p, msg) => ui.SetLoading(0.25f + p * 0.7f, msg)), "world", true);
            End("world");
            if (fatal != null) { ShowFatal(); yield break; }

            Step("sky", () => { DayNight.Create(sys); PostFX.Create(sys); MistFollower.Create(sys); }, true);
            PlayerController player = null;
            Step("player", () =>
            {
                Vector3 start = WorldMap.Ground(WorldMap.PlayerStart, 0.1f);
                Destroy(tmpCam.gameObject);
                player = PlayerController.Create(start, 90f);
                player.SpawnPoint = start; player.SpawnYaw = 90f;
            }, true);
            Step("ambient", () => AmbientAudio.Create(sys), false);
            Step("missions", () =>
            {
                var missions = sys.gameObject.AddComponent<MissionManager>();
                missions.Init(world.Refs);
                sys.gameObject.AddComponent<NightSpawner>();
                { var tl = sys.gameObject.AddComponent<TownLife>(); tl.Init(world.Refs); tl.SetupEvening(world.Refs); }
            }, true);
            // Fase 3: people with routines and the needs. After the story cast exists (missions), in every chapter.
            Step("life", () => { Needs.Ensure(sys); LifeDirector.Create(sys, world.Refs); }, false);
            // Mundo Livre: wildlife and the places worth a detour (no campaign dependence, nothing in the save but flags)
            Step("fauna", () => FaunaDirector.Create(sys), false);
            // Living County 2.0: crimes on the roads, the organisation, the police, the partner, the horse (all optional)
            Step("living", () => LivingCounty.Create(sys), false);
            Step("culling", () => DetailCuller.Create(sys), false);
            Step("voice", () => VoiceDirector.Create(sys), false);
            Step("save", () => { sys.gameObject.AddComponent<SaveSystem>(); SaveSystem.RegisterWorld(); SleepSystem.Ensure(sys); }, false);
            if (fatal != null) { ShowFatal(); yield break; }

            ui.SetLoading(1f, "Pronto.");
            yield return new WaitForSecondsRealtime(0.3f);
            ui.ShowLoading(false);
            gm.State = GameState.Menu;
            ui.ShowMenu(true);
            if (SaveSystem.LoadAfterBoot && !SmokeTest.Requested) { SaveSystem.LoadAfterBoot = false; gm.ContinueGame(); }
            Debug.Log("[Boot] concluído em " + Time.realtimeSinceStartup.ToString("0.0") + " s");
            if (SmokeTest.Requested) sys.gameObject.AddComponent<SmokeTest>();
        }

        void ShowFatal()
        {
            string log = Application.platform == RuntimePlatform.OSXPlayer ? "~/Library/Logs/" + Application.companyName + "/" + Application.productName + "/Player.log" : "Player.log";
            ui.SetLoading(1f, "<color=#e06a5a>Erro ao carregar o jogo</color>\n" + fatal + "\n\nLog completo: " + log);
            if (SmokeTest.Requested) SmokeTest.Finish("boot-failed");
        }
    }
}
