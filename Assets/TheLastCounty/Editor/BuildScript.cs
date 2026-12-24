using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;
using Debug = UnityEngine.Debug;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// macOS (Apple Silicon) build. Menu: The Last County > Build macOS (Apple Silicon)
    /// Command line: Unity -batchmode -quit -projectPath . -executeMethod TheLastCounty.EditorTools.BuildScript.BuildMacOS
    /// </summary>
    public static class BuildScript
    {
        public const string OutputDir = "Builds/macOS";
        public const string AppName = "TheLastCounty.app";

        [MenuItem("The Last County/Build macOS (Apple Silicon)", priority = 20)]
        static void BuildMenu()
        {
            if (!EditorSceneManagerSave()) return;
            bool ok = BuildMac(false);
            if (ok) EditorUtility.RevealInFinder(OutputArg() ?? Path.Combine(OutputDir, AppName));
        }

        static bool EditorSceneManagerSave() => UnityEditor.SceneManagement.EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo();

        /// <summary>Entry point for -executeMethod.</summary>
        public static void BuildMacOS()
        {
            bool ok = BuildMac(true);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Linux x86_64 player, used by CI only to render reference screenshots in software (Mesa).</summary>
        public static void BuildLinux()
        {
            ProjectSetup.Run(false);
            ExternalAssetCatalogBuilder.Fill();   // same imported models as the Mac build (Ford, cars, cast, CC0 scenery)
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneLinux64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneLinux64);
            string path = OutputArg() ?? "build/linux/TheLastCounty.x86_64";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneLinux64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });
            bool ok = report.summary.result == BuildResult.Succeeded;
            Debug.Log("[The Last County] Build Linux: " + report.summary.result);
            if (Application.isBatchMode) EditorApplication.Exit(ok ? 0 : 1);
        }

        /// <summary>Windows 64-bit player (CI on Linux, or the Windows module of an editor).</summary>
        [MenuItem("The Last County/Build Windows (64 bits)", priority = 21)]
        public static void BuildWindows()
        {
            ProjectSetup.Run(false);
            ExternalAssetCatalogBuilder.Fill();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneWindows64)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneWindows64);
            string path = OutputArg() ?? "Builds/Windows/TheLastCounty/TheLastCounty.exe";
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(path)));
            var report = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = path,
                target = BuildTarget.StandaloneWindows64,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            });
            Debug.Log("[The Last County] Build Windows: " + report.summary.result + " (" + report.summary.totalSize / (1024 * 1024) + " MB)");
            if (Application.isBatchMode) EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
        }

        static bool BuildMac(bool batch)
        {
            ProjectSetup.Run(false);
            ExternalAssetCatalogBuilder.Fill();
            if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.StandaloneOSX)
                EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Standalone, BuildTarget.StandaloneOSX);
            SetAppleSilicon();

            string appPath = OutputArg() ?? Path.Combine(OutputDir, AppName);
            if (!appPath.EndsWith(".app", StringComparison.OrdinalIgnoreCase)) appPath = Path.Combine(appPath, AppName);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(appPath)));
            Debug.Log("[The Last County] Gerando build macOS em: " + Path.GetFullPath(appPath));
            var options = new BuildPlayerOptions
            {
                scenes = new[] { ProjectSetup.ScenePath },
                locationPathName = appPath,
                target = BuildTarget.StandaloneOSX,
                targetGroup = BuildTargetGroup.Standalone,
                options = BuildOptions.None,
            };
            BuildReport report = BuildPipeline.BuildPlayer(options);
            var s = report.summary;
            if (s.result != BuildResult.Succeeded)
            {
                Debug.LogError("[The Last County] Build falhou: " + s.result + " (" + s.totalErrors + " erros). Veja o Console/log.");
                return false;
            }
            Debug.Log("[The Last County] Build concluído: " + Path.GetFullPath(appPath) + "  (" + (s.totalSize / (1024 * 1024)) + " MB, " + s.totalTime + ")");
            AdHocSign(appPath);
            return true;
        }

        /// <summary>Optional output path from the command line: -tlcOutput path/TheLastCounty.app</summary>
        static string OutputArg()
        {
            var args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (args[i] == "-tlcOutput" && !string.IsNullOrWhiteSpace(args[i + 1])) return args[i + 1];
            return null;
        }

        /// <summary>Sets the macOS architecture to ARM64 (Apple Silicon) via the platform extension API.</summary>
        static void SetAppleSilicon()
        {
            try
            {
                var t = AppDomain.CurrentDomain.GetAssemblies().Select(a => a.GetType("UnityEditor.OSXStandalone.UserBuildSettings")).FirstOrDefault(x => x != null);
                var prop = t?.GetProperty("architecture", System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.Static);
                if (prop != null)
                {
                    var arm = Enum.GetNames(prop.PropertyType).FirstOrDefault(n => n.Equals("ARM64", StringComparison.OrdinalIgnoreCase));
                    if (arm != null) { prop.SetValue(null, Enum.Parse(prop.PropertyType, arm)); return; }
                }
            }
            catch (Exception e) { Debug.LogWarning("[The Last County] Arquitetura via API: " + e.Message); }
            // fallback used by older editors
            EditorUserBuildSettings.SetPlatformSettings("Standalone", "OSXUniversal", "Architecture", "ARM64");
        }

        /// <summary>Ad-hoc code signature so Apple Silicon Macs accept the locally built app.</summary>
        static void AdHocSign(string appPath)
        {
            if (Application.platform != RuntimePlatform.OSXEditor) return;
            try
            {
                var psi = new ProcessStartInfo("/usr/bin/codesign", "--force --deep --sign - \"" + Path.GetFullPath(appPath) + "\"")
                { UseShellExecute = false, RedirectStandardError = true, RedirectStandardOutput = true, CreateNoWindow = true };
                using (var p = Process.Start(psi))
                {
                    p.WaitForExit(120000);
                    if (p.ExitCode == 0) Debug.Log("[The Last County] Assinatura ad-hoc aplicada.");
                    else Debug.LogWarning("[The Last County] codesign retornou " + p.ExitCode + ": " + p.StandardError.ReadToEnd());
                }
            }
            catch (Exception e) { Debug.LogWarning("[The Last County] codesign indisponível: " + e.Message); }
        }
    }
}
