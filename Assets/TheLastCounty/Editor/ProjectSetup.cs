using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// One-time (idempotent) project configuration, executed automatically when the project is
    /// opened in the Editor and before every build:
    ///  - creates and assigns the URP pipeline asset + renderer (Forward+, shadows, HDR)
    ///  - creates template materials in Resources/Generated so URP shader variants ship in builds
    ///  - keeps the Exp2 fog variants, sets Linear color space and player settings
    ///  - makes sure the main scene exists, contains the bootstrap and is in Build Settings
    /// Menu: The Last County > Configurar Projeto
    /// </summary>
    [InitializeOnLoad]
    public static class ProjectSetup
    {
        public const string Root = "Assets/TheLastCounty";
        public const string SettingsDir = Root + "/Settings";
        public const string GenDir = Root + "/Resources/Generated";
        public const string ScenePath = Root + "/Scenes/TheLastCounty.unity";
        const string AssetPath = SettingsDir + "/TLC_URP.asset";

        static ProjectSetup()
        {
            EditorApplication.delayCall += AutoRun;
        }

        static void AutoRun()
        {
            if (Application.isBatchMode) return; // the build script calls Run() itself
            if (EditorApplication.isPlayingOrWillChangePlaymode) return;
            if (EditorApplication.isCompiling || EditorApplication.isUpdating) { EditorApplication.delayCall += AutoRun; return; }
            if (SessionState.GetBool("TLC_SetupDone", false)) return;
            SessionState.SetBool("TLC_SetupDone", true);
            Run(false);
            // open the game scene if nothing meaningful is open
            var active = SceneManager.GetActiveScene();
            if (string.IsNullOrEmpty(active.path) && File.Exists(ScenePath) && !active.isDirty)
                EditorSceneManager.OpenScene(ScenePath);
        }

        [MenuItem("The Last County/Configurar Projeto (URP, materiais, cena)", priority = 1)]
        static void RunMenu()
        {
            Run(true);
            EditorUtility.DisplayDialog("The Last County", "Projeto configurado.\n\nAbra a cena Assets/TheLastCounty/Scenes/TheLastCounty.unity e aperte Play.", "OK");
        }

        [MenuItem("The Last County/Abrir cena do jogo", priority = 2)]
        static void OpenScene()
        {
            if (EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) EditorSceneManager.OpenScene(ScenePath);
        }

        public static void Run(bool verbose)
        {
            try
            {
                EnsureFolder(SettingsDir);
                EnsureFolder(GenDir);
                EnsureFolder(Root + "/Scenes");
                var asset = EnsureURP();
                EnsureMaterials();
                EnsureGraphicsAndPlayerSettings(asset);
                EnsureScene();
                AssetDatabase.SaveAssets();
                AssetDatabase.Refresh();
                Debug.Log("[The Last County] Configuração do projeto concluída.");
            }
            catch (Exception e)
            {
                Debug.LogError("[The Last County] Falha na configuração automática: " + e);
            }
        }

        static void EnsureFolder(string path)
        {
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path).Replace('\\', '/');
            EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }

        // ------------------------------------------------------------------ URP

        static UniversalRenderPipelineAsset EnsureURP()
        {
            var asset = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(AssetPath);
            if (asset == null)
            {
                ScriptableRendererData rd = CreateRendererData();
                asset = UniversalRenderPipelineAsset.Create(rd);
                AssetDatabase.CreateAsset(asset, AssetPath);
                Debug.Log("[The Last County] URP asset criado: " + AssetPath);
            }

            // pipeline quality settings
            asset.supportsHDR = true;
            asset.shadowDistance = 160f;
            asset.shadowCascadeCount = 4;
            asset.msaaSampleCount = 1;
            asset.renderScale = 1f;
            asset.supportsCameraDepthTexture = true;
            var so = new SerializedObject(asset);
            SetInt(so, "m_MainLightRenderingMode", 1);
            SetBool(so, "m_MainLightShadowsSupported", true);
            SetInt(so, "m_MainLightShadowmapResolution", 4096);
            SetInt(so, "m_AdditionalLightsRenderingMode", 1);
            SetInt(so, "m_AdditionalLightsPerObjectLimit", 8);
            SetBool(so, "m_AdditionalLightShadowsSupported", true);
            SetInt(so, "m_AdditionalLightsShadowmapResolution", 2048);
            SetBool(so, "m_SoftShadowsSupported", true);
            SetInt(so, "m_SoftShadowQuality", 2);
            SetBool(so, "m_SupportsHDR", true);
            SetBool(so, "m_RequireDepthTexture", true);
            SetInt(so, "m_ColorGradingMode", 1); // HDR grading
            so.ApplyModifiedPropertiesWithoutUndo();

            // renderer: Forward+ (many small lights in town)
            var rdList = asset.GetType().GetField("m_RendererDataList", BindingFlags.NonPublic | BindingFlags.Instance)?.GetValue(asset) as ScriptableRendererData[];
            if (rdList != null)
            {
                foreach (var rd in rdList)
                {
                    if (rd == null) continue;
                    var rso = new SerializedObject(rd);
                    SetInt(rso, "m_RenderingMode", 2);
                    SetInt(rso, "m_DepthPrimingMode", 0);
                    rso.ApplyModifiedPropertiesWithoutUndo();
                    EnsurePostProcessData(rd);
                    EnsureSSAO(rd);
                    EditorUtility.SetDirty(rd);
                }
            }
            EditorUtility.SetDirty(asset);

            GraphicsSettings.defaultRenderPipeline = asset;
            int current = QualitySettings.GetQualityLevel();
            for (int i = 0; i < QualitySettings.names.Length; i++)
            {
                QualitySettings.SetQualityLevel(i, false);
                QualitySettings.renderPipeline = asset;
                QualitySettings.shadows = UnityEngine.ShadowQuality.All;
            }
            QualitySettings.SetQualityLevel(current, false);
            return asset;
        }

        static ScriptableRendererData CreateRendererData()
        {
            // Preferred: URP's own (internal) factory, which also wires the default post-process data.
            try
            {
                var m = typeof(UniversalRenderPipelineAsset).GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public)
                    .FirstOrDefault(x => x.Name == "CreateRendererAsset" && x.GetParameters().Length >= 2);
                if (m != null)
                {
                    var ps = m.GetParameters();
                    var args = new object[ps.Length];
                    args[0] = AssetPath;
                    args[1] = Enum.Parse(ps[1].ParameterType, "UniversalRenderer");
                    for (int i = 2; i < ps.Length; i++)
                    {
                        if (ps[i].ParameterType == typeof(bool)) args[i] = true;
                        else if (ps[i].ParameterType == typeof(string)) args[i] = "Renderer";
                        else args[i] = ps[i].HasDefaultValue ? ps[i].DefaultValue : null;
                    }
                    var rd = m.Invoke(null, args) as ScriptableRendererData;
                    if (rd != null) return rd;
                }
            }
            catch (Exception e) { Debug.LogWarning("[The Last County] CreateRendererAsset indisponível, usando alternativa: " + e.Message); }

            var data = ScriptableObject.CreateInstance<UniversalRendererData>();
            AssetDatabase.CreateAsset(data, SettingsDir + "/TLC_URP_Renderer.asset");
            EnsurePostProcessData(data);
            return data;
        }

        static void EnsurePostProcessData(ScriptableRendererData rd)
        {
            try
            {
                var t = rd.GetType();
                var f = t.GetField("postProcessData", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                var p = t.GetProperty("postProcessData", BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance);
                object cur = f != null ? f.GetValue(rd) : p?.GetValue(rd);
                if (cur as UnityEngine.Object != null) return;
                var getDefault = typeof(PostProcessData).GetMethod("GetDefaultPostProcessData", BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);
                object def = getDefault?.Invoke(null, null);
                if (def == null)
                {
                    // fall back to the asset shipped with the URP package
                    string guid = AssetDatabase.FindAssets("t:PostProcessData", new[] { "Packages/com.unity.render-pipelines.universal" }).FirstOrDefault();
                    if (!string.IsNullOrEmpty(guid)) def = AssetDatabase.LoadAssetAtPath<PostProcessData>(AssetDatabase.GUIDToAssetPath(guid));
                }
                if (def == null) return;
                if (f != null) f.SetValue(rd, def); else if (p != null && p.CanWrite) p.SetValue(rd, def);
                EditorUtility.SetDirty(rd);
            }
            catch (Exception e) { Debug.LogWarning("[The Last County] PostProcessData: " + e.Message); }
        }

        /// <summary>
        /// Contact shadows: adds URP's own Screen Space Ambient Occlusion feature to the renderer (half resolution, depth based).
        /// The feature type is internal to URP, hence the reflection. The game keeps working without it.
        /// </summary>
        static void EnsureSSAO(ScriptableRendererData rd)
        {
            try
            {
                var t = typeof(UniversalRenderPipelineAsset).Assembly.GetType("UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
                if (t == null) { Debug.LogWarning("[The Last County] SSAO: tipo não encontrado"); return; }
                var feat = rd.rendererFeatures.FirstOrDefault(f => f != null && f.GetType() == t);
                if (feat == null)
                {
                    feat = (ScriptableRendererFeature)ScriptableObject.CreateInstance(t);
                    feat.name = "SSAO";
                    AssetDatabase.AddObjectToAsset(feat, rd);
                    AssetDatabase.TryGetGUIDAndLocalFileIdentifier(feat, out string _, out long id);
                    var rso = new SerializedObject(rd);
                    var list = rso.FindProperty("m_RendererFeatures"); var map = rso.FindProperty("m_RendererFeatureMap");
                    list.arraySize++; list.GetArrayElementAtIndex(list.arraySize - 1).objectReferenceValue = feat;
                    map.arraySize++; map.GetArrayElementAtIndex(map.arraySize - 1).longValue = id;
                    rso.ApplyModifiedPropertiesWithoutUndo();
                }
                var so = new SerializedObject(feat);
                void F(string n, float v) { var p = so.FindProperty("m_Settings." + n); if (p != null) p.floatValue = v; }
                void I(string n, int v) { var p = so.FindProperty("m_Settings." + n); if (p != null) p.intValue = v; }
                void B(string n, bool v) { var p = so.FindProperty("m_Settings." + n); if (p != null) p.boolValue = v; }
                // after the opaques: read from the depth they leave behind. Before them, the whole county was drawn twice, once only for this
                // AOMethod 1 = a pattern that stays put. 0 (blue noise) draws another random picture every frame and, without temporal
                // anti-aliasing to average them, every corner boiled like the static of an old television. BlurQuality 0 = the blur that respects edges.
                I("AOMethod", 1); B("Downsample", true); B("AfterOpaque", true); I("Source", 0); I("NormalSamples", 2);
                F("Intensity", 0.8f); F("DirectLightingStrength", 0.15f); F("Radius", 0.34f); I("Samples", 1); I("BlurQuality", 0); F("Falloff", 80f);
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(feat);
                Debug.Log("[The Last County] SSAO configurado");
            }
            catch (Exception e) { Debug.LogWarning("[The Last County] SSAO: " + e.Message); }
        }

        static void SetInt(SerializedObject so, string prop, int v) { var p = so.FindProperty(prop); if (p != null) p.intValue = v; }
        static void SetBool(SerializedObject so, string prop, bool v) { var p = so.FindProperty(prop); if (p != null) p.boolValue = v; }

        // ------------------------------------------------------------------ materials

        static void EnsureMaterials()
        {
            Shader lit = Shader.Find("Universal Render Pipeline/Lit");
            Shader unlit = Shader.Find("Universal Render Pipeline/Unlit");
            Shader particles = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            Shader terrain = Shader.Find("Universal Render Pipeline/Terrain/Lit");
            Shader sky = Shader.Find("Skybox/Procedural");
            if (lit == null) { Debug.LogWarning("[The Last County] Shaders do URP ainda não carregados; tente o menu The Last County > Configurar Projeto."); return; }

            Make("Mat_Lit", lit, m => { });
            Make("Mat_LitNormal", lit, m => { m.SetTexture("_BumpMap", Texture2D.normalTexture); m.EnableKeyword("_NORMALMAP"); });
            Make("Mat_LitEmissive", lit, m => { m.SetColor("_EmissionColor", Color.white); m.EnableKeyword("_EMISSION"); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive; });
            Make("Mat_LitCutout", lit, m => { m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_Cull", 0f); m.EnableKeyword("_ALPHATEST_ON"); m.SetTexture("_BaseMap", Texture2D.whiteTexture); });
            Make("Mat_LitTransparent", lit, m => { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); });
            // PBR templates for the real models (Resources/PH): keep these keyword sets in the build
            Action<Material> pbr = m =>
            {
                m.SetTexture("_BumpMap", Texture2D.normalTexture); m.EnableKeyword("_NORMALMAP");
                m.SetTexture("_MetallicGlossMap", Texture2D.whiteTexture); m.EnableKeyword("_METALLICSPECGLOSSMAP");
                m.SetTexture("_OcclusionMap", Texture2D.whiteTexture); m.EnableKeyword("_OCCLUSIONMAP");
            };
            Make("Mat_PBR", lit, m => { pbr(m); });
            // Realism & Immersion: skin = PBR + a shared tiled detail (pores, fine creases, tone mottling); keeps the _DETAIL_MULX2 variant
            Make("Mat_Skin", lit, m =>
            {
                pbr(m);
                var dn = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TheLastCounty/Resources/Characters/Tex/fab_skinpores_n.png");
                var da = AssetDatabase.LoadAssetAtPath<Texture2D>("Assets/TheLastCounty/Resources/Characters/Tex/fab_skinmottle_d.png");
                m.SetTexture("_DetailNormalMap", dn != null ? dn : Texture2D.normalTexture);
                m.SetTexture("_DetailAlbedoMap", da != null ? da : Texture2D.grayTexture);
                m.SetTexture("_DetailMask", Texture2D.whiteTexture);
                m.SetFloat("_DetailNormalMapScale", 0.55f); m.SetFloat("_DetailAlbedoMapScale", 1f);
                m.EnableKeyword("_DETAIL_MULX2");
            });
            Make("Mat_PBRCutout", lit, m => { pbr(m); m.SetFloat("_AlphaClip", 1f); m.SetFloat("_Cutoff", 0.5f); m.SetFloat("_Cull", 0f); m.EnableKeyword("_ALPHATEST_ON"); m.SetTexture("_BaseMap", Texture2D.whiteTexture); });
            if (unlit != null) Make("Mat_Unlit", unlit, m => { });
            if (particles != null)
            {
                Make("Mat_ParticleAdd", particles, m => { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 2f); m.SetTexture("_BaseMap", Texture2D.whiteTexture); });
                Make("Mat_ParticleAlpha", particles, m => { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetTexture("_BaseMap", Texture2D.whiteTexture); });
            }
            // Etapa 2: rippled water (transparent + normal map) and terrain layers with normal and mask maps
            Make("Mat_Water", lit, m => { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); m.SetTexture("_BumpMap", Texture2D.normalTexture); m.EnableKeyword("_NORMALMAP"); });
            if (terrain != null) Make("Mat_Terrain", terrain, m => { m.EnableKeyword("_NORMALMAP"); m.EnableKeyword("_MASKMAP"); });
            if (sky != null) Make("Mat_Skybox", sky, m => { m.SetFloat("_SunDisk", 2f); }, false);
        }

        static void Make(string name, Shader shader, Action<Material> setup, bool urp = true)
        {
            string path = GenDir + "/" + name + ".mat";
            var m = AssetDatabase.LoadAssetAtPath<Material>(path);
            bool created = false;
            if (m == null) { m = new Material(shader) { name = name }; created = true; }
            else if (m.shader != shader) m.shader = shader;
            setup(m);
            m.enableInstancing = true;
            if (urp) { ApplyUrpKeywords(m); setup(m); } // re-apply explicit keywords after URP's pass
            if (created) AssetDatabase.CreateAsset(m, path);
            EditorUtility.SetDirty(m);
        }

        /// <summary>Lets URP's own editor code derive keywords/passes/queue from the material properties.</summary>
        static void ApplyUrpKeywords(Material m)
        {
            bool done = false;
            try
            {
                var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.BaseShaderGUI")).FirstOrDefault(x => x != null);
                var mi = t?.GetMethods(BindingFlags.Public | BindingFlags.Static).FirstOrDefault(x => x.Name == "SetMaterialKeywords");
                if (mi != null)
                {
                    var ps = mi.GetParameters();
                    var args = new object[ps.Length];
                    args[0] = m;
                    mi.Invoke(null, args);
                    done = true;
                }
            }
            catch (Exception e) { Debug.LogWarning("[The Last County] SetMaterialKeywords: " + e.Message); }
            if (done) return;
            // manual fallback
            bool transparent = m.HasProperty("_Surface") && m.GetFloat("_Surface") > 0.5f;
            if (transparent)
            {
                bool add = m.HasProperty("_Blend") && Mathf.RoundToInt(m.GetFloat("_Blend")) == 2;
                m.SetOverrideTag("RenderType", "Transparent");
                m.SetFloat("_SrcBlend", (float)UnityEngine.Rendering.BlendMode.SrcAlpha);
                m.SetFloat("_DstBlend", add ? (float)UnityEngine.Rendering.BlendMode.One : (float)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
                m.SetFloat("_ZWrite", 0f);
                m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
                m.renderQueue = (int)RenderQueue.Transparent;
                m.SetShaderPassEnabled("DepthOnly", false);
                m.SetShaderPassEnabled("ShadowCaster", false);
            }
            if (m.HasProperty("_AlphaClip") && m.GetFloat("_AlphaClip") > 0.5f)
            {
                m.EnableKeyword("_ALPHATEST_ON");
                m.renderQueue = (int)RenderQueue.AlphaTest;
                m.SetOverrideTag("RenderType", "TransparentCutout");
            }
        }

        // ------------------------------------------------------------------ settings

        static void EnsureGraphicsAndPlayerSettings(UniversalRenderPipelineAsset asset)
        {
            // keep fog variants (the world turns fog on at runtime)
            try
            {
                var gs = AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/GraphicsSettings.asset").FirstOrDefault();
                if (gs != null)
                {
                    var so = new SerializedObject(gs);
                    SetInt(so, "m_FogStripping", 1);
                    SetBool(so, "m_FogKeepLinear", true);
                    SetBool(so, "m_FogKeepExp", true);
                    SetBool(so, "m_FogKeepExp2", true);
                    so.ApplyModifiedPropertiesWithoutUndo();
                }
            }
            catch (Exception e) { Debug.LogWarning("[The Last County] GraphicsSettings: " + e.Message); }

            PlayerSettings.productName = "The Last County";
            PlayerSettings.companyName = "TLC Indie";
            PlayerSettings.colorSpace = ColorSpace.Linear;
            PlayerSettings.fullScreenMode = FullScreenMode.FullScreenWindow;
            PlayerSettings.defaultIsNativeResolution = true;
            PlayerSettings.runInBackground = true;
            PlayerSettings.visibleInBackground = false;
            PlayerSettings.resizableWindow = true;
            PlayerSettings.SetApplicationIdentifier(UnityEditor.Build.NamedBuildTarget.Standalone, "com.tlcindie.thelastcounty");
            PlayerSettings.SetScriptingBackend(UnityEditor.Build.NamedBuildTarget.Standalone, ScriptingImplementation.Mono2x);
            PlayerSettings.SetUseDefaultGraphicsAPIs(BuildTarget.StandaloneOSX, true);
            PlayerSettings.bundleVersion = "1.0.0";   // the candidate number is GameManager.Release
            PlayerSettings.enableFrameTimingStats = true;   // processor and graphics time in the F3 readout
        }

        // ------------------------------------------------------------------ scene

        static void EnsureScene()
        {
            if (!File.Exists(ScenePath))
            {
                var prev = SceneManager.GetActiveScene().path;
                var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
                new GameObject("GameBootstrap").AddComponent<GameBootstrap>();
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.ExponentialSquared;
                EditorSceneManager.SaveScene(scene, ScenePath);
                Debug.Log("[The Last County] Cena criada: " + ScenePath);
                if (!string.IsNullOrEmpty(prev) && prev != ScenePath) EditorSceneManager.OpenScene(prev);
            }
            var scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Count == 0 || scenes[0].path != ScenePath)
            {
                scenes.RemoveAll(s => s.path == ScenePath);
                scenes.Insert(0, new EditorBuildSettingsScene(ScenePath, true));
                EditorBuildSettings.scenes = scenes.ToArray();
            }
        }
    }
}
