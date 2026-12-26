using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace TheLastCounty
{
    public enum GameState { Loading, Menu, Playing, Paused, Dead, Ending }

    /// <summary>Top level game flow: menu, pause, death/respawn, ending, restart.</summary>
    public class GameManager : MonoBehaviour
    {
        /// <summary>What this build is, on the title screen and in the log.</summary>
        public const string Release = "Versão 1.0, candidata 2";
        public static GameManager I;
        public GameState State = GameState.Loading;
        public float DamageTakenMultiplier = 1f;
        public int Difficulty = 1; // 0 easy, 1 normal, 2 hard
        public float PlayTime;
        public int Deaths;
        public bool OverlayOpen; // document / dialogue / journal
        int overlayCount;
        public int OverlayCount => overlayCount;
        int blockUntilFrame = -10;

        void Awake() { I = this; }

        public void SetDifficulty(int d)
        {
            Difficulty = Mathf.Clamp(d, 0, 2);
            DamageTakenMultiplier = Difficulty == 0 ? 0.55f : (Difficulty == 1 ? 1f : 1.5f);
        }

        public void PushOverlay()
        {
            overlayCount++;
            OverlayOpen = true;
            GameInput.BlockGameplay = true;
            Time.timeScale = 0f;
        }

        public void PopOverlay()
        {
            overlayCount = Mathf.Max(0, overlayCount - 1);
            if (overlayCount > 0) return;
            OverlayOpen = false;
            blockUntilFrame = Time.frameCount + 1; // swallow the key that closed the overlay
            if (State == GameState.Playing) Time.timeScale = 1f;
        }

        void Update()
        {
            if (!SmokeTest.Requested) GraphicsQuality.Pace(State, IntroTrailer.Showing);
            bool lockCursor = State == GameState.Playing && !OverlayOpen;
            Cursor.lockState = lockCursor ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !lockCursor;
            if (!OverlayOpen && Time.frameCount > blockUntilFrame) GameInput.BlockGameplay = false;
            bool fresh = !OverlayOpen && Time.frameCount > blockUntilFrame && (UIManager.I == null || !UIManager.I.ClosedThisFrame);

            switch (State)
            {
                case GameState.Playing:
                    PlayTime += Time.deltaTime;
                    if (fresh)
                    {
                        if (GameInput.PausePressed) SetPaused(true);
                        else if (GameInput.InventoryPressed) UIManager.I?.ToggleJournal(true);
                    }
                    break;
                case GameState.Paused:
                    if (GameInput.PausePressed) SetPaused(false);
                    break;
            }
        }

        public void StartNewGame()
        {
            if (IntroTrailer.Showing) return;
            if (!SaveSystem.BeginNewStory())
            {
                UIManager.I?.Notify("Já existem " + SaveSystem.MaxStories + " histórias. Apague uma em Histórias para começar outra.");
                UIManager.I?.ShowStories();
                return;
            }
            UIManager.I?.ShowMenu(false);
            IntroTrailer.Play(EnterNewStory);   // the opening film, skippable; straight into the story when there is none
        }

        void EnterNewStory()
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            UIManager.I?.ShowMenu(false);
            UIManager.I?.ShowHUD(true);
            AudioManager.I?.Sting(SoundBank.I.StingStart, 0.7f);
            UIManager.I?.Notify("Nova história. As outras continuam salvas.");
            MissionManager.I?.Begin();
        }

        /// <summary>Main menu "Continuar": rebuilds the open story on the freshly generated world.</summary>
        public void ContinueGame()
        {
            var d = SaveSystem.ReadFile();
            if (d == null) { UIManager.I?.Notify("Nenhum jogo salvo encontrado"); return; }
            EnterLoaded(d);
        }

        /// <summary>Main menu list: load one story and leave the others on disk.</summary>
        public void ContinueSlot(int slot)
        {
            if (!SaveSystem.SelectStory(slot)) { UIManager.I?.Notify("Essa história não foi encontrada"); return; }
            var d = SaveSystem.ReadFile();
            if (d == null) { UIManager.I?.Notify("Essa história não foi encontrada"); return; }
            EnterLoaded(d);
        }

        void EnterLoaded(SaveData d)
        {
            State = GameState.Playing;
            Time.timeScale = 1f;
            UIManager.I?.ShowMenu(false);
            UIManager.I?.ShowHUD(true);
            SaveSystem.Apply(d);
            UIManager.I?.Fade(0f, 1.2f);
            UIManager.I?.Notify("Jogo carregado: " + (string.IsNullOrEmpty(d.missionTitle) ? "Blackwood" : d.missionTitle));
        }

        /// <summary>Pause menu "Carregar último jogo salvo": regenerates the world and continues from the save.</summary>
        public void LoadSaved()
        {
            if (!SaveSystem.HasSave) { UIManager.I?.Notify("Nenhum jogo salvo encontrado"); return; }
            SaveSystem.LoadAfterBoot = true;
            Restart();
        }

        public void SetPaused(bool p)
        {
            if (State != GameState.Playing && State != GameState.Paused) return;
            State = p ? GameState.Paused : GameState.Playing;
            Time.timeScale = p ? 0f : (OverlayOpen ? 0f : 1f);
            UIManager.I?.ShowPause(p);
            AudioListener.pause = false;
            AudioManager.UI(SoundBank.I.UIClick, 0.6f);
        }

        public void OnPlayerDied()
        {
            if (State != GameState.Playing) return;
            State = GameState.Dead;
            Deaths++;
            UIManager.I?.ShowDeath(true);
            StartCoroutine(RespawnRoutine());
        }

        IEnumerator RespawnRoutine()
        {
            yield return new WaitForSecondsRealtime(4f);
            UIManager.I?.Fade(1f, 0.6f);
            yield return new WaitForSecondsRealtime(0.7f);
            var p = PlayerController.I;
            p.Revive();
            p.Weapons?.RefillOnRespawn();
            foreach (var e in EnemyBase.All.ToArray()) if (e != null) e.ResetForCheckpoint();
            MissionManager.I?.OnRespawn();
            UIManager.I?.ShowDeath(false);
            State = GameState.Playing;
            Time.timeScale = 1f;
            yield return new WaitForSecondsRealtime(0.3f);
            UIManager.I?.Fade(0f, 1.2f);
            UIManager.I?.Notify("Você voltou ao último ponto de controle");
        }

        public void ShowEnding()
        {
            State = GameState.Ending;
            Time.timeScale = 1f;
            AudioManager.I?.Sting(SoundBank.I.StingEnding, 0.9f);
            UIManager.I?.ShowHUD(false);
            UIManager.I?.ShowEnding();
        }

        /// <summary>Closes the ending screen and lets the player keep exploring Blackwood (side cases, free roam).</summary>
        public void ContinueAfterEnding()
        {
            if (State != GameState.Ending) return;
            UIManager.I?.HideEnding();
            UIManager.I?.ShowHUD(true);
            State = GameState.Playing;
            Time.timeScale = 1f;
            UIManager.I?.Notify("Blackwood continua aberta: casos extras no diário (Tab).");
        }

        public void Restart()
        {
            Time.timeScale = 1f;
            GameInput.BlockGameplay = false;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        public void Quit()
        {
            if (MissionManager.I != null && MissionManager.I.Started && (State == GameState.Playing || State == GameState.Paused)) SaveSystem.SaveNow(true);
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
