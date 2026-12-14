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

        IEnumerator Boot()
        {
            // reset static state (important after a restart)
            GameEvents.Reset();
            Mats.Reset();
            Props.NightLights.Clear();
            Props.NightEmissives.Clear();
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

            var ui = UIManager.Create(sys);
            ui.ShowLoading(true);
            ui.SetLoading(0f, "Iniciando...");
            yield return null;

            new GameObject("Audio").transform.SetParent(sys, false);
            var audioMgr = sys.Find("Audio").gameObject.AddComponent<AudioManager>();
            var bank = sys.Find("Audio").gameObject.AddComponent<SoundBank>();
            yield return bank.Generate(p => ui.SetLoading(p * 0.25f, "Gravando os sons do condado..."));
            AudioManager.I.SetMusic(bank.MusicMenu);

            var fx = new GameObject("FX").AddComponent<FX>();
            fx.transform.SetParent(sys, false);
            fx.Init();

            var worldGo = new GameObject("World");
            var world = worldGo.AddComponent<WorldBuilder>();
            yield return world.Build((p, msg) => ui.SetLoading(0.25f + p * 0.7f, msg));

            DayNight.Create(sys);
            PostFX.Create(sys);
            MistFollower.Create(sys);

            Vector3 start = WorldMap.Ground(WorldMap.PlayerStart, 0.1f);
            Destroy(tmpCam.gameObject);
            var player = PlayerController.Create(start, 90f);
            player.SpawnPoint = start; player.SpawnYaw = 90f;

            AmbientAudio.Create(sys);
            var missions = sys.gameObject.AddComponent<MissionManager>();
            missions.Init(world.Refs);
            sys.gameObject.AddComponent<NightSpawner>();

            ui.SetLoading(1f, "Pronto.");
            yield return new WaitForSecondsRealtime(0.3f);
            ui.ShowLoading(false);
            gm.State = GameState.Menu;
            ui.ShowMenu(true);
            if (SmokeTest.Requested) sys.gameObject.AddComponent<SmokeTest>();
        }
    }
}
