using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Plays the game twice (without, then with the new dressing) and writes shots.
    /// -executeMethod TheLastCounty.EditorTools.ExternalWorldCheck.RunBatch
    /// </summary>
    [InitializeOnLoad]
    public static class ExternalWorldCheck
    {
        const string ScenePath = "Assets/TheLastCounty/Scenes/TheLastCounty.unity";
        static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "visual-world"));
        static string PhaseFile => Path.Combine(Folder, "PHASE.txt");
        static string OffFile => Path.Combine(Folder, "OFF.txt");
        static string EnteredFile => Path.Combine(Folder, "ENTERED.txt");
        static string ReportFile => Path.Combine(Folder, "RELATORIO.txt");

        static int wait;
        static bool captured;

        static string QuitFile => Path.Combine(Folder, "QUIT.txt");

        static ExternalWorldCheck()
        {
            if (File.Exists(QuitFile))
            {
                EditorApplication.delayCall += () =>
                {
                    if (File.Exists(QuitFile)) File.Delete(QuitFile);
                    EditorApplication.Exit(0);
                };
                return;
            }
            if (!File.Exists(PhaseFile)) return;
            captured = false;
            wait = 0;
            EditorApplication.update += Tick;
        }

        public static void RunBatch()
        {
            Directory.CreateDirectory(Folder);
            foreach (var name in new[] { "PHASE.txt", "OFF.txt", "ENTERED.txt", "QUIT.txt" })
            {
                var p = Path.Combine(Folder, name);
                if (File.Exists(p)) File.Delete(p);
            }
            File.WriteAllText(ReportFile, "THE LAST COUNTY — integração visual em Blackwood\n" + DateTime.Now.ToString("yyyy-MM-dd HH:mm") + "\n\n");
            File.WriteAllText(PhaseFile, "before");
            File.WriteAllText(OffFile, "1");
            File.WriteAllText(EnteredFile, "1");
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        static void Tick()
        {
            try
            {
                if (!File.Exists(PhaseFile))
                {
                    EditorApplication.update -= Tick;
                    return;
                }
                if (EditorApplication.isCompiling || EditorApplication.isUpdating) return;
                string phase = File.ReadAllText(PhaseFile).Trim();

                if (!EditorApplication.isPlaying)
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    if (!File.Exists(EnteredFile))
                    {
                        File.WriteAllText(EnteredFile, "1");
                        captured = false;
                        wait = 0;
                        EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
                        EditorApplication.EnterPlaymode();
                    }
                    return;
                }

                if (captured) return;
                if (!EnemyBase.NavReady || UnityEngine.Object.FindAnyObjectByType<DayNight>() == null)
                {
                    wait++;
                    if (wait == 1 || wait % 300 == 0)
                        UnityEngine.Debug.Log("[ExternalCheck] esperando " + phase + " playing=" + EditorApplication.isPlaying + " nav=" + EnemyBase.NavReady + " frames=" + wait);
                    if (wait > 24000)
                    {
                        Fail("O jogo não terminou de carregar.");
                    }
                    return;
                }
                if (wait < 30) { wait++; return; }

                captured = true;
                var tag = phase == "before" ? "antes" : "depois";
                var streetFrom = At(0f, 22f, -48f);
                var streetTo = At(0f, 1.2f, 8f);
                var housesFrom = At(96f, 7f, -22f);
                var housesTo = At(68f, 1.2f, 6f);
                var groveFrom = At(8f, 8f, 128f);
                var groveTo = At(40f, 7f, 164f);
                Shot(Path.Combine(Folder, "01_rua_" + tag + ".png"), streetFrom, streetTo);
                Shot(Path.Combine(Folder, "02_casas_" + tag + ".png"), housesFrom, housesTo);
                Shot(Path.Combine(Folder, "03_bosque_" + tag + ".png"), groveFrom, groveTo);
                float street = TimeRenders(streetFrom, streetTo);
                float grove = TimeRenders(groveFrom, groveTo);
                var block = new StringBuilder();
                block.AppendLine(tag.ToUpperInvariant());
                block.AppendLine("render rua " + street.ToString("0.0") + " ms, bosque " + grove.ToString("0.0") + " ms");
                if (phase != "before")
                {
                    block.AppendLine(ExternalWorldDressing.LastReport.TrimEnd());
                    block.AppendLine("colocação " + ExternalWorldDressing.LastPlaceMs.ToString("0") + " ms, tris " + ExternalWorldDressing.LastTris);
                    Check(block);
                }
                else block.AppendLine("Sem os carros novos e sem o trecho de pinheiros.");
                File.AppendAllText(ReportFile, block + "\n");
                UnityEngine.Debug.Log("[ExternalCheck]\n" + block);

                File.Delete(EnteredFile);
                if (phase == "before")
                {
                    if (File.Exists(OffFile)) File.Delete(OffFile);
                    File.WriteAllText(PhaseFile, "after");
                    EditorApplication.ExitPlaymode();
                    return;
                }
                File.Delete(PhaseFile);
                if (File.Exists(OffFile)) File.Delete(OffFile);
                if (File.Exists(EnteredFile)) File.Delete(EnteredFile);
                EditorApplication.update -= Tick;
                EditorApplication.Exit(0);
            }
            catch (Exception e)
            {
                Fail(e.ToString());
            }
        }

        static void Fail(string message)
        {
            File.AppendAllText(ReportFile, "FALHA\n" + message + "\n");
            UnityEngine.Debug.LogError("[ExternalCheck] " + message);
            if (File.Exists(PhaseFile)) File.Delete(PhaseFile);
            if (File.Exists(OffFile)) File.Delete(OffFile);
            if (File.Exists(EnteredFile)) File.Delete(EnteredFile);
            EditorApplication.update -= Tick;
            EditorApplication.Exit(1);
        }

        static void Check(StringBuilder report)
        {
            report.AppendLine("COLISÃO E CAMINHOS");
            var dressing = GameObject.Find(ExternalWorldDressing.RootName);
            int carsOnRoad = 0, carsOnWalk = 0, carCount = 0, treeCount = 0;
            if (dressing != null)
            {
                foreach (var box in dressing.GetComponentsInChildren<BoxCollider>())
                {
                    carCount++;
                    var b = box.bounds;
                    bool road = b.min.z < 4.6f && b.max.z > -4.6f;
                    bool walk = (b.min.z < 8.3f && b.max.z > 5.0f) || (b.max.z > -8.3f && b.min.z < -5.0f);
                    if (road) carsOnRoad++;
                    if (walk) carsOnWalk++;
                    report.AppendLine(box.name + " z " + b.min.z.ToString("0.00") + ".." + b.max.z.ToString("0.00")
                        + (road ? " NA PISTA" : " fora da pista")
                        + (walk ? " NA CALÇADA" : " fora da calçada"));
                }
                treeCount = dressing.GetComponentsInChildren<CapsuleCollider>().Length;
            }
            else report.AppendLine("ExternalDressing não apareceu no mundo.");
            report.AppendLine("carros=" + carCount + " na pista=" + carsOnRoad + " na calçada=" + carsOnWalk + " troncos=" + treeCount);
            PathLine(report, "calçada norte", new Vector2(-90f, 6.6f), new Vector2(80f, 6.6f));
            PathLine(report, "calçada sul", new Vector2(-90f, -6.6f), new Vector2(80f, -6.6f));
            PathLine(report, "trilha até a capela", new Vector2(-8f, 128f), new Vector2(2f, 80f));
            bool blocked = NavBlocked(new Vector2(80f, 6.2f), new Vector2(80f, 16f));
            report.AppendLine(blocked
                ? "A picape em x=80 bloqueia a travessia reta."
                : "A picape em x=80 não bloqueou a travessia reta.");
        }

        static void PathLine(StringBuilder report, string label, Vector2 a, Vector2 b)
        {
            if (!Snap(a, out var sa) || !Snap(b, out var sb))
            {
                report.AppendLine(label + ": ponto fora do navmesh.");
                return;
            }
            var path = new NavMeshPath();
            bool ok = NavMesh.CalculatePath(sa, sb, NavMesh.AllAreas, path);
            report.AppendLine(label + ": " + (ok ? path.status.ToString() : "sem caminho") + " cantos=" + path.corners.Length);
        }

        static bool Snap(Vector2 p, out Vector3 on)
        {
            on = default;
            float y = WorldMap.GroundHeight(p.x, p.y);
            if (!NavMesh.SamplePosition(new Vector3(p.x, y + 0.2f, p.y), out var hit, 6f, NavMesh.AllAreas))
                return false;
            on = hit.position;
            return true;
        }

        static bool NavBlocked(Vector2 a, Vector2 b)
        {
            if (!Snap(a, out var sa) || !Snap(b, out var sb)) return false;
            return NavMesh.Raycast(sa, sb, out _, NavMesh.AllAreas);
        }

        static Vector3 At(float x, float up, float z) => new Vector3(x, WorldMap.GroundHeight(x, z) + up, z);

        static void Shot(string path, Vector3 from, Vector3 at)
        {
            var camGo = new GameObject("ShotCam");
            var cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.Skybox;
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 500f;
            cam.transform.position = from;
            Aim(cam, from, at);
            var rt = new RenderTexture(1600, 900, 24);
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            var tex = new Texture2D(rt.width, rt.height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, rt.width, rt.height), 0, 0);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.Destroy(tex);
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(camGo);
        }

        static float TimeRenders(Vector3 from, Vector3 at)
        {
            var camGo = new GameObject("TimeCam");
            var cam = camGo.AddComponent<Camera>();
            cam.fieldOfView = 46f;
            cam.nearClipPlane = 0.15f;
            cam.farClipPlane = 500f;
            cam.transform.position = from;
            Aim(cam, from, at);
            var rt = new RenderTexture(1280, 720, 24);
            cam.targetTexture = rt;
            cam.Render();
            var clock = System.Diagnostics.Stopwatch.StartNew();
            for (int i = 0; i < 8; i++) cam.Render();
            clock.Stop();
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.Destroy(rt);
            UnityEngine.Object.Destroy(camGo);
            return (float)(clock.Elapsed.TotalMilliseconds / 8.0);
        }

        static void Aim(Camera cam, Vector3 from, Vector3 at)
        {
            Vector3 forward = (at - from).normalized;
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 0.0001f) right = Vector3.right;
            right.Normalize();
            cam.transform.rotation = Quaternion.LookRotation(forward, Vector3.Cross(forward, right));
        }
    }
}
