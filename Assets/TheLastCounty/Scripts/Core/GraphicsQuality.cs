using System.Reflection;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// Graphics quality (pause menu): Baixo / Médio / Alto / Muito alto, plus a frame rate limit. "Muito alto" is the full look (native
    /// resolution, sun shadows to 160 m in 4 cascades); "Médio" (default) keeps the look close and is much lighter on a MacBook
    /// Air. The URP asset is changed at runtime only (never saved); the choices are kept in PlayerPrefs.
    /// </summary>
    public static class GraphicsQuality
    {
        public const int Low = 0, Medium = 1, High = 2, Ultra = 3;
        public static readonly string[] Names = { "Baixo", "Médio", "Alto", "Muito alto" };
        public static int Level { get; private set; } = Medium;
        /// <summary>Distance up to which vegetation casts shadows (follows the sun shadow distance).</summary>
        public static float VegetationShadowDist = 170f;
        public static float GrassDistScale = 1f;
        /// <summary>How many pixels the far ground may differ from its exact shape.</summary>
        public static float TerrainError => Pick(7f, 4.5f, 3.6f, 3f);

        /// <summary>The value of the current level.</summary>
        public static float Pick(float low, float medium, float high, float ultra) => Level == Low ? low : Level == Medium ? medium : Level == High ? high : ultra;

        public static void Load()
        {
            // the three old levels (Desempenho / Equilibrado / Alto) become Baixo / Médio / Muito alto
            int q = PlayerPrefs.HasKey("gfx4") ? PlayerPrefs.GetInt("gfx4") : PlayerPrefs.HasKey("gfx") ? (PlayerPrefs.GetInt("gfx") >= 2 ? Ultra : PlayerPrefs.GetInt("gfx")) : Medium;
            FrameCap = PlayerPrefs.GetInt("fpscap", 0);
            Apply(q);
            ApplyFrameCap();
        }

        /// <summary>Contact shadows (SSAO renderer feature) are skipped on the lightest setting.</summary>
        internal static void SetAmbientOcclusion(bool on)
        {
            try
            {
                var urp = GraphicsSettings.currentRenderPipeline; if (urp == null) return;
                var f = urp.GetType().GetField("m_RendererDataList", BindingFlags.Instance | BindingFlags.NonPublic);
                if (!(f?.GetValue(urp) is ScriptableRendererData[] list)) return;
                foreach (var rd in list) if (rd != null) foreach (var feat in rd.rendererFeatures) if (feat != null && feat.name == "SSAO") feat.SetActive(on);
            }
            catch (System.Exception e) { Debug.LogWarning("[Gráficos] oclusão de ambiente: " + e.Message); }
        }

        /// <summary>Size of the sun's shadow map (the asset has no public setter in every URP version).</summary>
        static void SetSunMap(UniversalRenderPipelineAsset urp, int size)
        {
            try
            {
                var f = typeof(UniversalRenderPipelineAsset).GetField("m_MainLightShadowmapResolution", BindingFlags.Instance | BindingFlags.NonPublic);
                if (f != null) f.SetValue(urp, System.Enum.ToObject(f.FieldType, size));
            }
            catch (System.Exception e) { Debug.LogWarning("[Gráficos] mapa de sombras: " + e.Message); }
        }

        public static void Cycle()
        {
            Apply((Level + 1) % Names.Length);
            PlayerPrefs.SetInt("gfx4", Level);
        }

        public static void Apply(int level)
        {
            Level = Mathf.Clamp(level, Low, Ultra);
            bool retina = Screen.height > 1250;
            float scale = retina ? Pick(0.6f, 0.75f, 0.9f, 1f) : Pick(0.8f, 1f, 1f, 1f);
            float shadow = Pick(50f, 85f, 120f, 160f);
            int cascades = (int)Pick(1, 2, 4, 4), map = (int)Pick(2048, 4096, 4096, 4096);
            VegetationShadowDist = Mathf.Min(170f, shadow);
            GrassDistScale = Pick(0.7f, 1f, 1f, 1f);
            if (Terrain.activeTerrain != null) Terrain.activeTerrain.heightmapPixelError = TerrainError;
            try
            {
                if (GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset urp)
                {
                    urp.renderScale = scale;
                    urp.shadowDistance = shadow;
                    urp.shadowCascadeCount = cascades;
                    SetSunMap(urp, map);
                }
            }
            catch (System.Exception e) { Debug.LogWarning("[Gráficos] não foi possível aplicar a qualidade: " + e.Message); }
            SetAmbientOcclusion(Level != Low);
            QualitySettings.lodBias = Pick(0.7f, 1f, 1f, 1.15f);
            Debug.Log("[Gráficos] qualidade " + Names[Level] + " escala=" + scale + " sombras=" + shadow + "m/" + cascades + "/" + map + " tela=" + Screen.width + "x" + Screen.height);
        }

        // ------------------------------------------------------------------ frame rate limit (energy)

        /// <summary>0 = the screen's refresh rate (at most 120), otherwise 30 or 60 frames per second.</summary>
        public static int FrameCap { get; private set; }
        public static string Name => Names[Level];
        public static string FrameCapLabel => "Limite de quadros: " + (FrameCap == 0 ? "ritmo da tela" : FrameCap == 30 ? "30 por segundo (economia)" : FrameCap + " por segundo");

        public static void CycleFrameCap()
        {
            FrameCap = FrameCap == 0 ? 60 : FrameCap == 60 ? 30 : 0;
            PlayerPrefs.SetInt("fpscap", FrameCap);
            ApplyFrameCap();
        }

        static void ApplyFrameCap()
        {
            // a multiple of the screen's own rhythm paces evenly; a free-running limit would judder
            double hz = Screen.currentResolution.refreshRateRatio.value; if (hz < 24 || hz > 500) hz = 60;
            QualitySettings.vSyncCount = FrameCap == 0 ? 1 : Mathf.Clamp(Mathf.RoundToInt((float)hz / FrameCap), 1, 4);
            Application.targetFrameRate = FrameCap == 0 ? 120 : FrameCap;
        }

        /// <summary>
        /// Called by the game loop: the menus and the pause draw half the frames (the picture behind them is still); play and
        /// the opening film draw them all.
        /// </summary>
        public static void Pace(GameState state, bool film)
        {
            // hidden behind another window the game stops instead of drawing for nobody (never while loading)
            bool back = state == GameState.Loading; if (Application.runInBackground != back) Application.runInBackground = back;
            int every = film || state == GameState.Loading || state == GameState.Playing || state == GameState.Dead || state == GameState.Ending ? 1 : FrameCap == 30 ? 1 : 2;
            if (OnDemandRendering.renderFrameInterval != every) OnDemandRendering.renderFrameInterval = every;
        }
    }
}
