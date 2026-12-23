using System;
using System.IO;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Video;

namespace TheLastCounty
{
    /// <summary>
    /// The opening trailer: a film shot inside the game (Core/SmokeTestTrailer, cut by Tools/trailer), shown before a new story and
    /// from the main menu. Space, Esc, Enter, E or a click skips it. If the film is missing or cannot be played the game simply goes on.
    /// </summary>
    public class IntroTrailer : MonoBehaviour
    {
        public static bool Showing { get; private set; }
        static string FilePath => Path.Combine(Application.streamingAssetsPath, "Trailer", "abertura.mp4");
        public static bool Available => File.Exists(FilePath);

        VideoPlayer video; RenderTexture target; RawImage picture; Text hint; Action done; bool finished, wasPaused; float t;

        /// <summary>Plays the film over everything, then calls <paramref name="then"/> (at once when there is nothing to play).</summary>
        public static void Play(Action then)
        {
            if (Showing) return;
            if (SmokeTest.Requested || !Available) { then?.Invoke(); return; }
            try { var i = new GameObject("TrailerDeAbertura").AddComponent<IntroTrailer>(); i.done = then; i.Open(); }
            catch (Exception e) { Debug.LogWarning("[Abertura] " + e.Message); Showing = false; AudioListener.pause = false; then?.Invoke(); }
        }

        void Open()
        {
            Showing = true; wasPaused = AudioListener.pause; AudioListener.pause = true;   // the film brings its own sound
            var canvas = gameObject.AddComponent<Canvas>(); canvas.renderMode = RenderMode.ScreenSpaceOverlay; canvas.sortingOrder = 5000;
            var scaler = gameObject.AddComponent<CanvasScaler>(); scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; scaler.referenceResolution = new Vector2(1920, 1080); scaler.matchWidthOrHeight = 1f;
            gameObject.AddComponent<GraphicRaycaster>();
            var root = (RectTransform)transform; var black = UIB.Img(root, "Fundo", Color.black); UIB.Stretch(black.rectTransform); black.raycastTarget = true;
            target = new RenderTexture(1920, 1080, 0); var go = new GameObject("Filme", typeof(RectTransform)); go.transform.SetParent(root, false); picture = go.AddComponent<RawImage>(); picture.texture = target; picture.color = Color.black; picture.raycastTarget = false;
            var pr = picture.rectTransform; pr.anchorMin = pr.anchorMax = pr.pivot = new Vector2(0.5f, 0.5f); Fit();
            hint = UIB.Txt(root, "Dica", "Espaço — pular", 20, new Color(1f, 1f, 1f, 0f), TextAnchor.LowerRight); UIB.Place(hint.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-40, 28), new Vector2(400, 40));
            video = gameObject.AddComponent<VideoPlayer>(); video.playOnAwake = false; video.source = VideoSource.Url; video.url = FilePath; video.renderMode = VideoRenderMode.RenderTexture; video.targetTexture = target;
            Time.timeScale = 1f; video.skipOnDrop = true; video.isLooping = false; video.audioOutputMode = VideoAudioOutputMode.Direct;
            video.errorReceived += (v, m) => { Debug.LogWarning("[Abertura] vídeo: " + m); Close(); };
            video.loopPointReached += v => Close();
            video.prepareCompleted += v => { for (ushort k = 0; k < v.audioTrackCount; k++) v.SetDirectAudioVolume(k, Mathf.Clamp01(AudioManager.MasterVolume)); v.Play(); };
            video.Prepare();
        }

        /// <summary>The whole 16:9 picture inside any screen, black around it.</summary>
        void Fit() { float w = 1080f * Screen.width / Mathf.Max(1f, Screen.height); picture.rectTransform.sizeDelta = w >= 1920f ? new Vector2(1920f, 1080f) : new Vector2(w, w * 9f / 16f); }

        void Update()
        {
            if (finished) return;
            Fit();
            t += Time.unscaledDeltaTime;
            bool rolling = video.isPlaying && video.frame > 0; if (rolling) picture.color = Color.white;
            if (!rolling && t > 6f && video.frame <= 0) { Debug.LogWarning("[Abertura] o vídeo não começou"); Close(); return; }
            hint.color = new Color(1f, 1f, 1f, 0.55f * Mathf.Clamp01(t - 1.5f) * Mathf.Clamp01(7f - t));   // shown at the start, then out of the way
            if (t > 0.4f && (GameInput.JumpPressed || GameInput.PausePressed || GameInput.InteractPressed || GameInput.FirePressed)) Close();
        }

        void Close()
        {
            if (finished) return;
            finished = true; Showing = false; AudioListener.pause = wasPaused; if (video != null) video.Stop();
            var then = done; done = null; Destroy(gameObject); then?.Invoke();
        }

        void OnDestroy() { if (!finished) { finished = true; Showing = false; AudioListener.pause = wasPaused; } if (target != null) { target.Release(); Destroy(target); } }
    }
}
