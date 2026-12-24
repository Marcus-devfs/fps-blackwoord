using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>
    /// F3: frame rate, frame time on the processor and on the graphics chip, and memory. Off by default. Pressing it again writes
    /// what was measured meanwhile (average, slowest 1%, longest frame) to medicoes.txt next to the saves, so that two versions or
    /// two quality levels can be compared on the same machine by numbers.
    /// </summary>
    public partial class UIManager
    {
        Text fpsText; bool fpsOn; float fpsT, fpsWorst; int fpsFrames;
        readonly List<float> fpsAll = new List<float>(); double cpuSum, gpuSum; int cpuN, gpuN; readonly FrameTiming[] timing = new FrameTiming[1];

        void UpdateFps()
        {
            if (GameInput.FpsPressed)
            {
                if (fpsOn) WriteMeasures();
                fpsOn = !fpsOn;
                if (fpsText == null && root != null)
                {
                    fpsText = UIB.Txt(root, "Fps", "", 18, new Color(0.9f, 0.95f, 0.8f), TextAnchor.UpperCenter);
                    UIB.Place(fpsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(900f, 28f));
                }
                if (fpsText != null) { fpsText.gameObject.SetActive(fpsOn); fpsText.text = fpsOn ? "medindo…" : ""; fpsText.transform.SetAsLastSibling(); }
                fpsT = 0f; fpsFrames = 0; fpsWorst = 0f; fpsAll.Clear(); cpuSum = gpuSum = 0; cpuN = gpuN = 0;
            }
            if (!fpsOn || fpsText == null) return;
            float dt = Time.unscaledDeltaTime; fpsT += dt; fpsFrames++; fpsWorst = Mathf.Max(fpsWorst, dt);
            FrameTimingManager.CaptureFrameTimings();
            if (GameManager.I != null && GameManager.I.State == GameState.Playing && fpsAll.Count < 200000)   // menus draw fewer frames on purpose
            {
                fpsAll.Add(dt); if (FrameTimingManager.GetLatestTimings(1, timing) > 0) { if (timing[0].cpuFrameTime > 0) { cpuSum += timing[0].cpuFrameTime; cpuN++; } if (timing[0].gpuFrameTime > 0) { gpuSum += timing[0].gpuFrameTime; gpuN++; } }
            }
            if (fpsT < 0.5f) return;
            float avg = fpsT / fpsFrames;
            fpsText.text = Mathf.RoundToInt(1f / avg) + " FPS   ·   " + (avg * 1000f).ToString("0.0") + " ms (pior " + (fpsWorst * 1000f).ToString("0") + ")" + (cpuN > 0 ? "   ·   CPU " + (cpuSum / cpuN).ToString("0.0") + " ms" : "") + (gpuN > 0 ? "   ·   GPU " + (gpuSum / gpuN).ToString("0.0") + " ms" : "") + "   ·   memória " + Memory() + " MB   ·   " + GraphicsQuality.Name;
            fpsT = 0f; fpsFrames = 0; fpsWorst = 0f;
        }

        static long Memory() => UnityEngine.Profiling.Profiler.GetTotalAllocatedMemoryLong() / (1024 * 1024);

        void WriteMeasures()
        {
            if (fpsAll.Count < 120) return; var l = new List<float>(fpsAll); float total = 0f; foreach (var x in l) total += x; l.Sort(); int n = Mathf.Max(1, l.Count / 100); float slow = 0f; for (int i = 0; i < n; i++) slow += l[l.Count - 1 - i]; slow /= n; var p = PlayerController.I;
            string line = System.DateTime.Now.ToString("yyyy-MM-dd HH:mm") + " | v" + Application.version + " | " + SystemInfo.graphicsDeviceName + " | " + Screen.width + "x" + Screen.height + " | " + GraphicsQuality.Name + ", " + GraphicsQuality.FrameCapLabel + " | " + (p != null ? LC.AreaName(LC.AreaOf(p.transform.position)) : "") + " | " + total.ToString("0") + " s | média " + (l.Count / total).ToString("0.0") + " FPS | 1% mais lento " + (1f / slow).ToString("0.0") + " FPS | pior quadro " + (l[l.Count - 1] * 1000f).ToString("0") + " ms | CPU " + (cpuN > 0 ? (cpuSum / cpuN).ToString("0.0") + " ms" : "?") + " | GPU " + (gpuN > 0 ? (gpuSum / gpuN).ToString("0.0") + " ms" : "?") + " | memória " + Memory() + " MB";
            try { System.IO.File.AppendAllText(System.IO.Path.Combine(Application.persistentDataPath, "medicoes.txt"), line + "\n"); Notify("Medição guardada em medicoes.txt"); } catch (System.Exception e) { Debug.LogWarning("[FPS] " + e.Message); }
            Debug.Log("[FPS] " + line);
        }
    }
}
