using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// Graphics quality option (pause menu): Desempenho / Equilibrado / Alto. "Alto" is the original look (sun shadows
    /// to 160 m in 4 cascades, native resolution). "Equilibrado" (default) keeps the look close and is much lighter on
    /// an M1: sun shadows to 90 m in 2 cascades and, on large Retina screens, 80% render scale. The URP asset is
    /// changed at runtime only (never saved); the choice is kept in PlayerPrefs.
    /// </summary>
    public static class GraphicsQuality
    {
        public const int Performance = 0, Balanced = 1, High = 2;
        public static readonly string[] Names = { "Desempenho", "Equilibrado", "Alto" };
        public static int Level { get; private set; } = Balanced;
        /// <summary>Distance up to which vegetation casts shadows (follows the sun shadow distance).</summary>
        public static float VegetationShadowDist = 170f;
        public static float GrassDistScale = 1f;

        public static void Load() => Apply(PlayerPrefs.GetInt("gfx", Balanced));

        public static void Cycle()
        {
            Apply((Level + 2) % 3);   // Equilibrado → Desempenho → Alto → Equilibrado ...
            PlayerPrefs.SetInt("gfx", Level);
        }

        public static void Apply(int level)
        {
            Level = Mathf.Clamp(level, 0, 2);
            bool retina = Screen.height > 1250;
            float scale, shadow; int cascades;
            switch (Level)
            {
                case High: scale = 1f; shadow = 160f; cascades = 4; break;
                case Performance: scale = retina ? 0.67f : 0.85f; shadow = 55f; cascades = 1; break;
                default: scale = retina ? 0.8f : 1f; shadow = 90f; cascades = 2; break;
            }
            VegetationShadowDist = Mathf.Min(170f, shadow);
            GrassDistScale = Level == Performance ? 0.7f : 1f;
            try
            {
                if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                {
                    urp.renderScale = scale;
                    urp.shadowDistance = shadow;
                    urp.shadowCascadeCount = cascades;
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Gráficos] não foi possível aplicar a qualidade: " + e.Message); }
            QualitySettings.lodBias = Level == Performance ? 0.7f : 1f;
            Debug.Log("[Gráficos] qualidade " + Names[Level] + " escala=" + scale + " sombras=" + shadow + "m/" + cascades + " tela=" + Screen.width + "x" + Screen.height);
        }
    }
}
