using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>
    /// F3: a small frame-rate readout (FPS, average and worst frame time over half a second, animals alive).
    /// Off by default and never saved; it is for telling where the game slows down.
    /// </summary>
    public partial class UIManager
    {
        Text fpsText;
        bool fpsOn;
        float fpsT, fpsWorst; int fpsFrames;

        void UpdateFps()
        {
            if (GameInput.FpsPressed)
            {
                fpsOn = !fpsOn;
                if (fpsText == null && root != null)
                {
                    fpsText = UIB.Txt(root, "Fps", "", 18, new Color(0.9f, 0.95f, 0.8f), TextAnchor.UpperCenter);
                    UIB.Place(fpsText.rectTransform, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -64f), new Vector2(520f, 28f));
                }
                if (fpsText != null) { fpsText.gameObject.SetActive(fpsOn); fpsText.text = fpsOn ? "medindo…" : ""; fpsText.transform.SetAsLastSibling(); }
                fpsT = 0f; fpsFrames = 0; fpsWorst = 0f;
            }
            if (!fpsOn || fpsText == null) return;
            float dt = Time.unscaledDeltaTime;
            fpsT += dt; fpsFrames++; fpsWorst = Mathf.Max(fpsWorst, dt);
            if (fpsT < 0.5f) return;
            float avg = fpsT / fpsFrames;
            int animals = FaunaDirector.I != null ? FaunaDirector.I.Animals.Count : 0;
            fpsText.text = Mathf.RoundToInt(1f / avg) + " FPS   ·   " + (avg * 1000f).ToString("0.0") + " ms (pior " + (fpsWorst * 1000f).ToString("0") + " ms)   ·   animais " + animals;
            fpsT = 0f; fpsFrames = 0; fpsWorst = 0f;
        }
    }
}
