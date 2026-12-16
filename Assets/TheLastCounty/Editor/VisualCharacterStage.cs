using System;
using System.IO;
using System.Reflection;
using System.Text;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.SceneManagement;

namespace TheLastCounty.EditorTools
{
    /// <summary>
    /// Comparison scene plus an in-game pass for the new guns and the two extra residents.
    /// -executeMethod TheLastCounty.EditorTools.VisualCharacterStage.RunBatch
    /// </summary>
    [InitializeOnLoad]
    public static class VisualCharacterStage
    {
        const string GameScene = "Assets/TheLastCounty/Scenes/TheLastCounty.unity";
        const string StageScene = "Assets/TheLastCounty/Scenes/VisualCharacterStage.unity";
        static string Folder => Path.GetFullPath(Path.Combine(Application.dataPath, "..", "Logs", "visual-character-stage"));
        static string PhaseFile => Path.Combine(Folder, "PHASE.txt");
        static string ReportFile => Path.Combine(Folder, "RELATORIO.txt");

        static int wait, step, armedSlot = -2;
        static StringBuilder play = new StringBuilder();
        static Vector3 harlanAt, colbyAt;
        static bool marked;
        static StageProbe probe;
        static int pistolMag = -1, shotMag = -1, rifleMag = -1;

        static VisualCharacterStage()
        {
            if (!File.Exists(PhaseFile)) return;
            wait = 0; step = 0; marked = false;
            EditorApplication.update += Tick;
        }

        public static void RunBatch()
        {
            Directory.CreateDirectory(Folder);
            if (File.Exists(PhaseFile)) File.Delete(PhaseFile);
            var report = new StringBuilder();
            report.AppendLine("THE LAST COUNTY — armas e NPCs");
            report.AppendLine(DateTime.Now.ToString("yyyy-MM-dd HH:mm"));
            report.AppendLine();
            try
            {
                BuildComparison(report);
            }
            catch (Exception e)
            {
                report.AppendLine("Cena de comparação falhou: " + e);
                Debug.LogError(e);
            }
            File.WriteAllText(ReportFile, report.ToString());
            File.WriteAllText(PhaseFile, "play");
            EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Single);
            EditorApplication.EnterPlaymode();
        }

        static void BuildComparison(StringBuilder report)
        {
            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            var shader = Shader.Find("Universal Render Pipeline/Lit");
            var ground = GameObject.CreatePrimitive(PrimitiveType.Plane);
            ground.name = "Chao";
            ground.transform.position = new Vector3(2f, 0f, 2f);
            ground.transform.localScale = new Vector3(4f, 1f, 4f);
            if (shader != null)
            {
                var mat = new Material(shader);
                mat.SetColor("_BaseColor", new Color(0.58f, 0.58f, 0.56f));
                mat.SetFloat("_Smoothness", 0.08f);
                ground.GetComponent<Renderer>().sharedMaterial = mat;
            }
            var sun = new GameObject("Sol").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.2f;
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(46f, -28f, 0f);
            var fill = new GameObject("Fill").AddComponent<Light>();
            fill.type = LightType.Directional;
            fill.color = new Color(0.75f, 0.82f, 0.9f);
            fill.intensity = 0.35f;
            fill.shadows = LightShadows.None;
            fill.transform.rotation = Quaternion.Euler(20f, 150f, 0f);

            var pistol = GunRig("PistolaNova", new Vector3(0f, 8f, 0f), new Vector3(0.125f, -0.115f, 0.32f), out var pGun, out var pSlide, out var pMag);
            var pArms = FpsArms.Create(pistol, pGun, 0);
            ExternalFirearm.DressPistol(pGun, pSlide, pMag, Child(pGun, "Muzzle"), Child(pGun, "Sight"));
            if (pArms != null) pArms.trigger = 0.65f;
            Pose(pArms);
            Shadows(pGun);
            Shot(Path.Combine(Folder, "01_pistola.png"), pistol.position, pistol.position + Vector3.forward, 50f, 0.02f);
            var grip = pGun.position + pGun.rotation * (pArms != null && pArms.gripR != null ? pArms.gripR.localPosition : new Vector3(0f, -0.04f, -0.08f));
            Shot(Path.Combine(Folder, "04_empunhadura.png"), grip + pistol.right * 0.22f + pistol.up * 0.06f - pistol.forward * 0.05f, grip + pistol.forward * 0.04f, 28f, 0.01f);

            if (pArms != null) pArms.trigger = 1f;
            pSlide.localPosition = new Vector3(0f, 0f, -0.045f);
            Pose(pArms);
            Shot(Path.Combine(Folder, "05_disparo.png"), pistol.position, pistol.position + Vector3.forward, 55f, 0.02f);
            pSlide.localPosition = Vector3.zero;
            pMag.localPosition = new Vector3(0f, -0.16f, -0.03f);
            if (pArms != null)
            {
                var grab = new GameObject("MagGrab").transform;
                grab.SetParent(pMag, false);
                grab.localPosition = new Vector3(-0.02f, -0.04f, 0f);
                pArms.magGrab = grab;
                pArms.leftOnMag = 1f;
                pArms.trigger = 0f;
                Pose(pArms);
            }
            Shot(Path.Combine(Folder, "05_recarga.png"), pistol.position + new Vector3(0.05f, -0.02f, 0f), pistol.position + new Vector3(0.05f, -0.08f, 0.35f), 48f, 0.02f);

            var rifle = GunRig("RifleNovo", new Vector3(0f, 12f, 0f), new Vector3(0.13f, -0.15f, 0.34f), out var rGun, out var rAction, out _);
            var rArms = FpsArms.Create(rifle, rGun, 0);
            ExternalFirearm.DressRifle(rGun, rAction, rArms, Child(rGun, "Muzzle"), Child(rGun, "Sight"), null);
            if (rArms != null) { rArms.styleL = FpsArms.Grip.ForeEnd; rArms.styleR = FpsArms.Grip.Pistol; }
            Pose(rArms);
            Shadows(rGun);
            Shot(Path.Combine(Folder, "02_rifle.png"), rifle.position, rifle.position + Vector3.forward, 55f, 0.02f);

            var shot = GunRig("EscopetaNova", new Vector3(0f, 16f, 0f), new Vector3(0.13f, -0.135f, 0.34f), out var sGun, out var sPump, out _);
            var sArms = FpsArms.Create(shot, sGun, 0);
            ExternalFirearm.DressShotgun(sGun, sPump, sArms, Child(sGun, "Muzzle"), Child(sGun, "Sight"));
            if (sArms != null) { sArms.styleL = FpsArms.Grip.ForeEnd; sArms.styleR = FpsArms.Grip.Pistol; }
            Pose(sArms);
            Shadows(sGun);
            Shot(Path.Combine(Folder, "03_escopeta.png"), shot.position, shot.position + Vector3.forward, 55f, 0.02f);

            PlaceLegacy(report);
            var bubbaIdle = Actor(ExternalCast.BubbaPrefab, ExternalCast.BubbaIdle, new Vector3(0f, 0f, -16f), 0.5f, "idle");
            var bubbaWalk = Actor(ExternalCast.BubbaPrefab, ExternalCast.BubbaWalk, new Vector3(1.8f, 0f, -16f), 0.42f, "caminhada");
            var bubbaRun = Actor(ExternalCast.BubbaPrefab, ExternalCast.BubbaRun, new Vector3(3.6f, 0f, -16f), 0.22f, "corrida");
            var scavIdle = Actor(ExternalCast.ScavengerPrefab, ExternalCast.ScavengerController, new Vector3(0f, 0f, -24f), 0.05f, "parado");
            var scavWalk = Actor(ExternalCast.ScavengerPrefab, ExternalCast.ScavengerController, new Vector3(1.8f, 0f, -24f), 0.42f, "caminhada");
            Freeze(scavIdle);
            Shot(Path.Combine(Folder, "06_bubba.png"), new Vector3(-2.4f, 1.25f, -12.8f), new Vector3(1.8f, 1.05f, -16f), 32f, 0.05f);
            Shot(Path.Combine(Folder, "07_scavenger.png"), new Vector3(-2.4f, 1.2f, -20.8f), new Vector3(0.9f, 1.0f, -24f), 30f, 0.05f);
            Shot(Path.Combine(Folder, "08_comparacao.png"), new Vector3(-2.2f, 1.35f, 10.2f), new Vector3(1.6f, 0.85f, 7.2f), 36f, 0.05f);

            report.AppendLine(ExternalFirearm.LastReport);
            report.AppendLine("Bubba ver. 1 tris " + ExternalFirearm.Tris(bubbaIdle) + " (três poses na cena).");
            report.AppendLine("Scavenger tris " + ExternalFirearm.Tris(scavIdle) + ". O pacote só tem caminhada; o parado é o clipe com velocidade zero.");
            report.AppendLine("WRAD não empunha: malha estática, sem osso de dedo. As mãos da cena são as de Harper, com o indicador no gatilho.");
            if (bubbaWalk == null || bubbaRun == null || scavWalk == null) report.AppendLine("Alguma pose de personagem não carregou.");
            EditorSceneManager.SaveScene(scene, StageScene);
            report.AppendLine("Cena: " + StageScene);
        }

        static Transform GunRig(string name, Vector3 at, Vector3 hip, out Transform gun, out Transform slide, out Transform mag)
        {
            var rig = new GameObject(name);
            rig.transform.position = at;
            gun = new GameObject("Gun").transform;
            gun.SetParent(rig.transform, false);
            gun.localPosition = hip;
            slide = new GameObject("Slide").transform;
            slide.SetParent(gun, false);
            mag = new GameObject("Mag").transform;
            mag.SetParent(gun, false);
            return rig.transform;
        }

        static Transform Child(Transform parent, string name)
        {
            var t = new GameObject(name).transform;
            t.SetParent(parent, false);
            return t;
        }

        static void Pose(FpsArms arms)
        {
            if (arms == null) return;
            var m = typeof(FpsArms).GetMethod("LateUpdate", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m != null) m.Invoke(arms, null);
        }

        static void Shadows(Transform t)
        {
            foreach (var r in t.GetComponentsInChildren<Renderer>(true))
            {
                if (!r.enabled) continue;
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
                r.receiveShadows = true;
            }
        }

        static void PlaceLegacy(StringBuilder report)
        {
            var root = new GameObject("Comparacao");
            root.transform.position = new Vector3(0f, 0f, 7.2f);
            GameObject neu(string title, float x, System.Action<Transform, Transform, Transform, Transform, Transform> dress)
            {
                var host = new GameObject(title);
                host.transform.SetParent(root.transform, false);
                host.transform.localPosition = new Vector3(x, 1.05f, 0f);
                host.transform.localRotation = Quaternion.Euler(0f, -70f, 0f);
                var gun = Child(host.transform, "Gun");
                var slide = Child(gun, "Slide");
                var mag = Child(gun, "Mag");
                dress(gun, slide, mag, Child(gun, "Muzzle"), Child(gun, "Sight"));
                Shadows(gun);
                Label(title, host.transform.position + Vector3.up * 0.45f);
                return host;
            }
            neu("Pistola nova", 0f, (g, s, m, mz, si) => ExternalFirearm.DressPistol(g, s, m, mz, si));
            neu("Rifle novo", 1.6f, (g, s, m, mz, si) => ExternalFirearm.DressRifle(g, s, null, mz, si, null));
            neu("Escopeta nova", 3.2f, (g, s, m, mz, si) => ExternalFirearm.DressShotgun(g, s, null, mz, si));

            if (PH.Has("pistol"))
            {
                var old = new GameObject("Pistola atual");
                old.transform.SetParent(root.transform, false);
                old.transform.localPosition = new Vector3(0f, 1.05f, 1.5f);
                old.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                foreach (var part in new[] { "frame", "slide", "hammer", "trigger", "mag" })
                {
                    var mesh = PH.GetMesh("pistol", part, out var mats);
                    if (mesh == null) continue;
                    var go = new GameObject(part);
                    go.transform.SetParent(old.transform, false);
                    go.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
                    go.transform.localPosition = new Vector3(0f, -0.035f, -0.038f);
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                }
                Label("Pistola atual", old.transform.position + Vector3.up * 0.35f);
            }
            else report.AppendLine("Poly Haven da pistola não estava disponível para a comparação.");

            var oldShot = new GameObject("Escopeta atual");
            oldShot.transform.SetParent(root.transform, false);
            oldShot.transform.localPosition = new Vector3(3.2f, 1.05f, 1.5f);
            LongGun.ShotgunModel(oldShot.transform, out _);
            Label("Escopeta atual", oldShot.transform.position + Vector3.up * 0.35f);

            if (PH.Has("rifle"))
            {
                var old = new GameObject("Rifle atual");
                old.transform.SetParent(root.transform, false);
                old.transform.localPosition = new Vector3(1.6f, 1.05f, 1.5f);
                old.transform.localRotation = Quaternion.Euler(0f, 20f, 0f);
                var rot = Quaternion.Euler(0f, 90f, 0f);
                foreach (var part in new[] { "body", "bolt" })
                {
                    var mesh = PH.GetMesh("rifle", part, out var mats);
                    if (mesh == null) continue;
                    var go = new GameObject(part);
                    go.transform.SetParent(old.transform, false);
                    go.transform.localRotation = rot;
                    go.AddComponent<MeshFilter>().sharedMesh = mesh;
                    go.AddComponent<MeshRenderer>().sharedMaterials = mats;
                }
                Label("Rifle atual", old.transform.position + Vector3.up * 0.45f);
            }
            else report.AppendLine("Poly Haven do rifle não estava disponível para a comparação.");
        }

        static GameObject Actor(string prefab, string controller, Vector3 at, float sample, string caption)
        {
            var go = ExternalCast.Spawn(prefab, null);
            if (go == null) return null;
            go.transform.position = at;
            foreach (var c in go.GetComponentsInChildren<Camera>(true)) c.enabled = false;
            foreach (var l in go.GetComponentsInChildren<Light>(true)) l.enabled = false;
            var anim = go.GetComponentInChildren<Animator>();
            var ctrl = ExternalCast.Ctrl(controller);
            if (anim != null && ctrl != null)
            {
                anim.applyRootMotion = false;
                anim.cullingMode = AnimatorCullingMode.AlwaysAnimate;
                anim.runtimeAnimatorController = ctrl;
                anim.Update(sample);
            }
            float min = float.PositiveInfinity;
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
                if (r.enabled) min = Mathf.Min(min, r.bounds.min.y);
            if (min < 10000f) go.transform.position += Vector3.up * (at.y - min);
            Label(caption, go.transform.position + Vector3.up * 2.05f);
            return go;
        }

        static void Freeze(GameObject go)
        {
            if (go == null) return;
            var anim = go.GetComponentInChildren<Animator>();
            if (anim != null) anim.speed = 0f;
        }

        static float Span(GameObject go)
        {
            bool any = false; Bounds b = new Bounds();
            foreach (var r in go.GetComponentsInChildren<Renderer>(true))
            {
                if (!any) { b = r.bounds; any = true; }
                else b.Encapsulate(r.bounds);
            }
            return any ? b.size.y : 0f;
        }

        static void Label(string text, Vector3 pos)
        {
            var go = new GameObject("Etiqueta");
            go.transform.position = pos;
            go.transform.rotation = Quaternion.Euler(20f, 180f, 0f);
            var tm = go.AddComponent<TextMesh>();
            tm.text = text;
            tm.characterSize = 0.05f;
            tm.fontSize = 64;
            tm.anchor = TextAnchor.MiddleCenter;
            tm.color = new Color(0.12f, 0.1f, 0.08f);
            tm.alignment = TextAlignment.Center;
        }

        static void Shot(string file, Vector3 from, Vector3 look, float fov, float near)
        {
            var camGo = new GameObject("ShotCam");
            camGo.transform.position = from;
            Vector3 forward = look - from;
            if (forward.sqrMagnitude < 1e-6f) forward = Vector3.forward;
            forward.Normalize();
            Vector3 right = Vector3.Cross(Vector3.up, forward);
            if (right.sqrMagnitude < 1e-6f) right = Vector3.right;
            right.Normalize();
            Vector3 up = Vector3.Cross(forward, right).normalized;
            var basis = Matrix4x4.identity;
            basis.SetColumn(0, new Vector4(right.x, right.y, right.z, 0f));
            basis.SetColumn(1, new Vector4(up.x, up.y, up.z, 0f));
            basis.SetColumn(2, new Vector4(forward.x, forward.y, forward.z, 0f));
            camGo.transform.rotation = basis.rotation;
            var cam = camGo.AddComponent<Camera>();
            cam.nearClipPlane = near;
            cam.farClipPlane = 80f;
            cam.fieldOfView = fov;
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.73f, 0.73f, 0.71f);
            cam.enabled = false;
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            cam.targetTexture = rt;
            try
            {
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(file, tex.EncodeToPNG());
                UnityEngine.Object.DestroyImmediate(tex);
            }
            catch (Exception e) { Debug.LogWarning("[Stage] " + file + " " + e.Message); }
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(camGo);
        }

        static void Tick()
        {
            try
            {
                if (!File.Exists(PhaseFile)) { EditorApplication.update -= Tick; return; }
                if (!EditorApplication.isPlaying)
                {
                    if (EditorApplication.isPlayingOrWillChangePlaymode) return;
                    return;
                }
                if (GameManager.I == null || PlayerController.I == null || DayNight.I == null || !EnemyBase.NavReady)
                {
                    if (++wait > 24000) Fail("O jogo não chegou ao menu.");
                    return;
                }
                if (GameManager.I.State == GameState.Loading)
                {
                    if (++wait > 24000) Fail("O carregamento não terminou.");
                    return;
                }
                EditorApplication.isPaused = false;
                Time.timeScale = 1f;
                switch (step)
                {
                    case 0: Boot(); break;
                    case 1: Weapons(); break;
                    case 2: People(); break;
                    case 3: SaveAndExit(); break;
                }
            }
            catch (Exception e)
            {
                Fail(e.ToString());
            }
        }

        static void Boot()
        {
            var p = PlayerController.I;
            var hub = p.Weapons;
            play.AppendLine("Estado ao terminar o boot: " + GameManager.I.State + (DayNight.I.IsNight ? " (noite)" : " (dia)"));
            play.AppendLine(ExternalFirearm.LastReport);
            play.AppendLine(ExternalCast.LastReport);
            if (hub == null) { Fail("WeaponHub ausente."); return; }
            hub.Give(WeaponCatalog.Shotgun, false);
            hub.Give(WeaponCatalog.Rifle, false);
            p.Inv.AmmoReserve = Mathf.Max(p.Inv.AmmoReserve, 24);
            p.Inv.Shells = Mathf.Max(p.Inv.Shells, 12);
            p.Inv.RifleRounds = Mathf.Max(p.Inv.RifleRounds, 10);
            play.AppendLine("timeScale " + Time.timeScale.ToString("0.00") + " delta " + Time.deltaTime.ToString("0.000"));
            step = 1; wait = 0;
        }

        static void Weapons()
        {
            var p = PlayerController.I;
            Show(WeaponCatalog.Pistol);
            var pistol = (Pistol)p.Weapons.Slot(WeaponCatalog.Pistol);
            Capture(p, Path.Combine(Folder, "jogo_pistola.png"));
            CaptureView(p, Path.Combine(Folder, "jogo_pistola_mira.png"));
            PlaceProbe(p);
            pistolMag = pistol.Mag;
            InvokeFire(pistol);
            InvokeUpdate(pistol);
            play.AppendLine("Pistola Mag " + pistolMag + " → " + pistol.Mag + " (tamanho " + pistol.MagSize + ", dano " + pistol.Damage + ")");
            play.AppendLine("Sonda de dano: " + (probe != null ? probe.amount.ToString("0.0") : "sem sonda"));
            Capture(p, Path.Combine(Folder, "jogo_pistola_disparo.png"));
            Reload(pistol, "pistola");
            SetField(pistol, "reloadT", 0.3f);
            InvokeUpdate(pistol);
            Capture(p, Path.Combine(Folder, "jogo_pistola_recarga.png"));
            FinishReload(pistol, "pistola");

            Show(WeaponCatalog.Shotgun);
            var shot = (LongGun)p.Weapons.Slot(WeaponCatalog.Shotgun);
            Capture(p, Path.Combine(Folder, "jogo_escopeta.png"));
            CaptureView(p, Path.Combine(Folder, "jogo_escopeta_mira.png"));
            PlaceProbe(p);
            int before = shot.Mag;
            InvokeFire(shot);
            InvokeUpdate(shot);
            play.AppendLine(shot.DisplayName + " Mag " + before + " → " + shot.Mag + " (tamanho " + shot.MagSize + "). Sonda " + (probe != null ? probe.amount.ToString("0.0") : "?"));
            Reload(shot, "escopeta");
            FinishReload(shot, "escopeta");

            Show(WeaponCatalog.Rifle);
            var rifle = (LongGun)p.Weapons.Slot(WeaponCatalog.Rifle);
            Capture(p, Path.Combine(Folder, "jogo_rifle.png"));
            CaptureView(p, Path.Combine(Folder, "jogo_rifle_mira.png"));
            PlaceProbe(p);
            before = rifle.Mag;
            InvokeFire(rifle);
            InvokeUpdate(rifle);
            play.AppendLine(rifle.DisplayName + " Mag " + before + " → " + rifle.Mag + " (tamanho " + rifle.MagSize + "). Sonda " + (probe != null ? probe.amount.ToString("0.0") : "?"));
            Reload(rifle, "rifle");
            FinishReload(rifle, "rifle");
            step = 2; wait = 0;
        }

        static void Show(int slot)
        {
            var hub = PlayerController.I.Weapons;
            hub.HolsterNow();
            hub.Equip(slot);
            InvokeUpdate(hub);
            var gun = hub.Slot(slot);
            SetField(gun, "equipT", 0f);
            SetField(gun, "holstering", false);
            InvokeUpdate(gun);
            play.AppendLine("Sacou " + WeaponCatalog.Names[slot] + " slot " + hub.CurrentSlot);
        }

        static void Reload(Component gun, string name)
        {
            var mag = gun as IFirearm;
            if (mag == null) return;
            mag.Mag = Mathf.Max(0, mag.MagSize - 1);
            if (gun is Pistol pistol) pistol.StartReload();
            else if (gun is LongGun longGun) longGun.StartReload();
            play.AppendLine("Recarga pedida " + name + " Reloading=" + mag.Reloading);
        }

        static void FinishReload(Component gun, string name)
        {
            if (!(gun as IFirearm).Reloading) Reload(gun, name);
            int before = (gun as IFirearm).Mag;
            if (gun is Pistol)
            {
                SetField(gun, "reloadT", 0.793f);
                InvokeUpdate(gun);
                SetField(gun, "reloadT", 1.6f);
                InvokeUpdate(gun);
            }
            else
            {
                SetField(gun, "reloadT", 0.7f);
                InvokeUpdate(gun);
            }
            var mag = gun as IFirearm;
            play.AppendLine("Recarga " + name + ": Mag " + before + " → " + mag.Mag + "/" + mag.MagSize + (mag.Reloading ? " (ainda recarregando)" : " concluída"));
        }

        static void People()
        {
            var harlan = Npc("Harlan Briggs");
            var colby = Npc("Colby Vess");
            if (!marked)
            {
                if (harlan != null) harlanAt = harlan.transform.position;
                if (colby != null) colbyAt = colby.transform.position;
                marked = true;
                return;
            }
            if (wait++ < 90) return;
            foreach (var body in UnityEngine.Object.FindObjectsByType<ExternalResident>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                body.Nudge(body.npc != null && body.npc.npcName == "Harlan Briggs" ? 0.45f : 0.35f);
            if (harlan != null)
            {
                Portrait(harlan, Path.Combine(Folder, "jogo_harlan.png"));
                play.AppendLine("Harlan deslocou " + Vector3.Distance(harlanAt, harlan.transform.position).ToString("0.00") + " m. Colisor " + (harlan.GetComponent<Collider>() != null));
            }
            else play.AppendLine("Harlan Briggs não apareceu.");
            if (colby != null)
            {
                Portrait(colby, Path.Combine(Folder, "jogo_colby.png"));
                play.AppendLine("Colby deslocou " + Vector3.Distance(colbyAt, colby.transform.position).ToString("0.00") + " m. Colisor " + (colby.GetComponent<Collider>() != null));
            }
            else play.AppendLine("Colby Vess não apareceu.");
            var path = new NavMeshPath();
            bool nav = NavMesh.CalculatePath(new Vector3(-70f, 0.2f, 6.4f), new Vector3(-2f, 0.2f, 6.4f), NavMesh.AllAreas, path);
            play.AppendLine("Navegação da calçada norte: " + (nav ? path.status.ToString() : "sem caminho") + ", NavReady=" + EnemyBase.NavReady);
            step = 3; wait = 0;
        }

        static void SaveAndExit()
        {
            play.AppendLine("Save em disco: " + SaveSystem.HasSave);
            if (SaveSystem.HasSave)
            {
                var data = SaveSystem.ReadFile();
                play.AppendLine(data != null ? "Save lido: " + SaveSystem.Describe() : "O arquivo não deserializou.");
                if (data != null)
                {
                    try
                    {
                        GameManager.I.ContinueGame();
                        play.AppendLine("ContinueGame aplicou o save. Estado " + GameManager.I.State + ". Jogador " + (PlayerController.I != null));
                    }
                    catch (Exception e) { play.AppendLine("ContinueGame falhou: " + e.Message); }
                }
            }
            else play.AppendLine("Não havia save para carregar. O arquivo em disco não foi alterado.");
            File.AppendAllText(ReportFile, "\nJOGO\n" + play);
            if (File.Exists(PhaseFile)) File.Delete(PhaseFile);
            EditorApplication.Exit(0);
        }

        static void PlaceProbe(PlayerController p)
        {
            if (probe != null) UnityEngine.Object.Destroy(probe.gameObject);
            var cam = p.cam.transform;
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = "StageProbe";
            go.transform.position = cam.position + cam.forward * 5f + Vector3.up * 0.4f;
            go.transform.localScale = Vector3.one * 3f;
            Physics.SyncTransforms();
            probe = go.AddComponent<StageProbe>();
        }

        static void InvokeFire(Component gun)
        {
            var m = gun.GetType().GetMethod("Fire", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m == null) { play.AppendLine("Fire() não encontrado em " + gun.GetType().Name); return; }
            m.Invoke(gun, null);
        }

        static void InvokeUpdate(object o)
        {
            if (o == null) return;
            var m = o.GetType().GetMethod("Update", BindingFlags.Instance | BindingFlags.NonPublic);
            if (m != null) m.Invoke(o, null);
        }

        static void SetField(object o, string name, object value)
        {
            var f = o.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            if (f != null) f.SetValue(o, value);
        }

        static NpcCharacter Npc(string name)
        {
            foreach (var n in UnityEngine.Object.FindObjectsByType<NpcCharacter>(FindObjectsInactive.Exclude, FindObjectsSortMode.None))
                if (n.npcName == name) return n;
            return null;
        }

        static void Portrait(NpcCharacter npc, string file)
        {
            var p = npc.transform.position;
            Shot(file, p + new Vector3(-2.1f, 1.55f, 2.3f), p + Vector3.up * 1.15f, 28f, 0.05f);
        }

        static void CaptureView(PlayerController p, string file)
        {
            if (p.viewCam == null) return;
            var view = p.viewCam;
            var clear = view.clearFlags;
            var bg = view.backgroundColor;
            view.clearFlags = CameraClearFlags.SolidColor;
            view.backgroundColor = new Color(0.62f, 0.7f, 0.74f);
            var prev = view.targetTexture;
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            view.targetTexture = rt;
            try
            {
                view.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(file, tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
            }
            catch (Exception e) { play.AppendLine("Captura " + file + ": " + e.Message); }
            view.targetTexture = prev;
            view.clearFlags = clear;
            view.backgroundColor = bg;
            RenderTexture.active = null;
            UnityEngine.Object.Destroy(rt);
        }

        static void Capture(PlayerController p, string file)
        {
            if (p.cam == null) return;
            if (probe != null) { UnityEngine.Object.DestroyImmediate(probe.gameObject); probe = null; }
            const int w = 1280, h = 720;
            var rt = new RenderTexture(w, h, 24, RenderTextureFormat.ARGB32);
            var go = new GameObject("ComboCam");
            go.transform.SetPositionAndRotation(p.cam.transform.position, p.cam.transform.rotation);
            var cam = go.AddComponent<Camera>();
            cam.fieldOfView = p.viewCam != null ? p.viewCam.fieldOfView : p.cam.fieldOfView;
            cam.nearClipPlane = 0.02f;
            cam.farClipPlane = p.cam.farClipPlane;
            cam.cullingMask = p.cam.cullingMask | (1 << Layers.Viewmodel);
            cam.clearFlags = p.cam.clearFlags;
            cam.backgroundColor = p.cam.backgroundColor;
            cam.enabled = false;
            cam.targetTexture = rt;
            try
            {
                cam.Render();
                RenderTexture.active = rt;
                var tex = new Texture2D(w, h, TextureFormat.RGB24, false);
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(file, tex.EncodeToPNG());
                UnityEngine.Object.Destroy(tex);
            }
            catch (Exception e) { play.AppendLine("Captura " + file + ": " + e.Message); }
            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.Destroy(go);
            UnityEngine.Object.Destroy(rt);
        }

        static void Fail(string why)
        {
            play.AppendLine("FALHA: " + why);
            File.AppendAllText(ReportFile, "\nJOGO\n" + play);
            if (File.Exists(PhaseFile)) File.Delete(PhaseFile);
            Debug.LogError("[Stage] " + why);
            EditorApplication.Exit(1);
        }
    }

    class StageProbe : MonoBehaviour, IDamageable
    {
        public float amount;
        public void TakeDamage(DamageInfo info) { amount += info.amount; }
    }
}
