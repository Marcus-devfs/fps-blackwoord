using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Rocketbox cast check. CastCheck (every smoke run) verifies that the six converted bodies load, with the bone names
    /// the game looks up and the facial blendshapes. The cast lab (-tlcCastLab) runs the real game and photographs them
    /// in Blackwood's main street: a group scene by day and by night, every animation state, faces (visemes, smile, anger,
    /// blink), Harper in first and third person, the world's own Ruth speaking a voiced line, residents on their routines
    /// and a fright reaction. Nothing here touches the player's saves (the smoke test plays in its scratch folder).
    /// </summary>
    public partial class SmokeTest
    {
        static bool CastLabMode
        {
            get { foreach (var a in Environment.GetCommandLineArgs()) if (string.Equals(a, "-tlcCastLab", StringComparison.OrdinalIgnoreCase)) return true; return false; }
        }

        /// <summary>Game ids that load a Rocketbox body (Tools/characters/rb_cast.txt).</summary>
        public static readonly string[] CastIds = { "harper", "ruth", "ash_m0", "ash_f1", "ash_guard", "thug0" };
        /// <summary>Every id with a Rocketbox body (Tools/characters/rb_cast.txt); the supernatural bodies (poss0-3, creature) keep theirs.</summary>
        public static readonly string[] AllCast = { "harper", "ruth", "ash_m0", "ash_f1", "ash_guard", "thug0", "hank", "caleb", "tommy", "eli", "dorothy", "gene", "joe", "abernathy", "ray", "martha", "bud", "lucy", "nora", "walter", "crane", "pruitt", "lyle", "reyes", "earl", "june", "amos", "vernon", "otis", "wade", "cody", "voss", "mercer", "ortega", "okafor", "ellen", "rosa", "gus", "henry", "peggy", "danny", "pike", "ash_clerk", "ash_cook", "ash_f0", "ash_f2", "ash_f3", "ash_f4", "ash_farmwife", "ash_guardf", "ash_traveler", "vale_clerk2", "vale_cook", "vale_grocer", "reed", "doyle", "brandt", "sal", "paul", "ash_butcher", "ash_carpenter", "ash_cook2", "ash_farmer", "ash_m1", "ash_m2", "ash_m3", "ash_m4", "ash_postman", "vale_clerk", "vale_mechanic", "guard0", "guard1", "gunner", "thug1", "thug2" };
        static readonly string[] CastBones = { "root", "spine05", "spine03", "spine01", "neck01", "head", "jaw", "eye.L", "eye.R", "clavicle.L", "upperarm01.L", "upperarm02.R",
                                               "lowerarm01.R", "lowerarm02.L", "wrist.L", "wrist.R", "finger2-1.R", "finger1-3.L", "upperleg01.L", "lowerleg01.R", "foot.R" };
        static readonly string[] CastShapes = { "AK_EyeBlinkLeft", "AK_EyeBlinkRight", "AA_VI_10_aa", "AA_VI_13_O", "AA_VI_07_SS", "AA_VI_12_I", "AK_MouthSmileLeft", "AK_BrowDownLeft", "AK_JawOpen" };

        class LipFeeder : MonoBehaviour
        {
            public HumanAnimator a; public float level = -1f; public int shape;
            void Update() { if (a != null && level >= 0f) a.Lip(level, shape); }
        }

        static void CastCheck(bool all = false)
        {
            int ok = 0; var list = all ? AllCast : CastIds;
            foreach (var id in list)
            {
                var d = CharacterModels.Get(id);
                if (d == null) { Debug.LogError("TLC_SMOKE cast " + id + ": modelo não carregou"); continue; }
                Debug.Log("TLC_SMOKE cast " + id + " rocketbox=" + d.rocketbox + " verts=" + d.mesh.vertexCount + " tris=" + (d.mesh.triangles.Length / 3) + " bones=" + d.bones.Length +
                          " shapes=" + d.mesh.blendShapeCount + " height=" + d.height.ToString("0.00") + " hip=" + d.heads[0].y.ToString("0.00") + " subs=" + d.mats.Length);
                bool good = true;
                if (CharacterModels.NewCast && !d.rocketbox) { Debug.LogError("TLC_SMOKE cast " + id + ": o corpo novo não carregou (ficou o original)"); good = false; }
                foreach (var n in CastBones) if (Array.IndexOf(d.bones, n) < 0) { Debug.LogError("TLC_SMOKE cast " + id + ": falta o osso " + n); good = false; }
                if (d.rocketbox)
                {
                    foreach (var s in CastShapes) if (d.mesh.GetBlendShapeIndex(s) < 0) { Debug.LogError("TLC_SMOKE cast " + id + ": falta a expressão " + s); good = false; }
                    if (d.height < 1.5f || d.height > 2.0f || d.heads[0].y < 0.75f || d.heads[0].y > 1.1f) { Debug.LogError("TLC_SMOKE cast " + id + ": altura fora do normal"); good = false; }
                    foreach (var m in d.mats) if (m == null || m.GetTexture("_BaseMap") == null || m.GetTexture("_BaseMap") == Texture2D.whiteTexture) { Debug.LogError("TLC_SMOKE cast " + id + ": material sem textura"); good = false; break; }
                }
                if (good) ok++;
            }
            Debug.Log("TLC_SMOKE cast ok=" + ok + "/" + list.Length + " all=" + all + " newCast=" + CharacterModels.NewCast);
        }

        static IEnumerator CastLab(string dir)
        {
            CastCheck(true);
            var P = PlayerController.I;
            if (P == null) { Debug.LogError("TLC_SMOKE cast lab: sem jogador"); yield break; }
            bool shots = !string.IsNullOrEmpty(dir);
            if (shots) Directory.CreateDirectory(dir);
            // ---------------------------------------------------------------- 0. the whole Rocketbox cast, ten at a time
            if (shots)
                for (int k = 0; k * 10 < AllCast.Length; k++)
                {
                    int n = Mathf.Min(10, AllCast.Length - k * 10);
                    var ids = new string[n]; Array.Copy(AllCast, k * 10, ids, 0, n);
                    yield return LineupOf(dir, ids, "cast_05_elenco_" + k);
                }
            string F(string n) => Path.Combine(dir, "cast_" + n + ".png");
            float ts = Time.timeScale; Time.timeScale = 1f;
            Vector3 G(float x, float z) => WorldMap.Ground(new Vector2(x, z), 0f);
            var root = new GameObject("CastLab").transform;
            const float W = 270f;   // everyone faces west, toward the camera at the west end of the main street

            // ---------------------------------------------------------------- 1. group scene in the street (day, night)
            if (!PlayerView.Third) PlayerView.I?.Toggle();
            DayNight.I?.SetHour(10.5f);
            P.Teleport(G(-34f, 2.4f), W);
            var ruth = NpcCharacter.Create(root, G(-34f, -0.6f), W, "Xerife (laboratório)", Color.grey, Color.black, Color.white, false, true, 1f, "ruth");
            var hal = NpcCharacter.Create(root, G(-30.5f, 4.6f), 90f, "Morador (laboratório)", Color.grey, Color.black, Color.white, false, false, 1f, "ash_m0");
            var darl = NpcCharacter.Create(root, G(-35.2f, -2.6f), 20f, "Moradora (laboratório)", Color.grey, Color.black, Color.white, false, true, 1f, "ash_f1");
            var cop = LcActor.Create(root, G(-31.6f, -3.2f), 250f, "ash_guard", NpcGun.Pistol, "Policial (laboratório)", false);
            var crook = LcActor.Create(root, G(-28.6f, 0.8f), 110f, "thug0", NpcGun.Pistol, "Criminoso (laboratório)", true);
            yield return Wait(0.5f);
            if (ruth.human != null) { ruth.human.talking = true; ruth.human.mood = Mood.Smile; ruth.human.moodAmount = 0.5f; ruth.human.lookTarget = P.transform; ruth.human.lookWeight = 1f; }
            if (darl.human != null) { darl.human.lookTarget = ruth.transform; darl.human.lookWeight = 1f; darl.human.mood = Mood.Doubt; darl.human.moodAmount = 0.7f; }
            cop.aimAt = crook.transform; cop.aiming = true; cop.Face(crook.transform.position);
            crook.aimAt = cop.transform; crook.aiming = true; crook.Face(cop.transform.position);
            hal.WalkTo(G(-38f, 4.6f));
            yield return Wait(2.5f);
            for (int f = 0; f < 15; f++) yield return null;
            var cam = TempCam(G(-41.5f, 0.4f) + Vector3.up * 1.75f, G(-32.5f, 0.4f) + Vector3.up * 1.05f);
            cam.fieldOfView = 42f;
            if (shots) Render(cam, F("01_rua_dia"));
            Debug.Log("TLC_SMOKE cast group hal=" + hal.transform.position.ToString("0.0") + " cop aiming=" + cop.aiming + " crook=" + crook.transform.position.ToString("0.0"));
            DayNight.I?.SetHour(22.5f);
            hal.Teleport(G(-30.5f, 4.6f), 90f); hal.WalkTo(G(-38f, 4.6f));
            yield return Wait(2.5f);
            if (shots) Render(cam, F("02_rua_noite"));
            // close, from the side of the group
            DayNight.I?.SetHour(16.5f);
            yield return Wait(1f);
            cam.transform.position = G(-37.5f, -4.5f) + Vector3.up * 1.6f; cam.transform.rotation = Quaternion.LookRotation(G(-33f, 0f) + Vector3.up * 1.25f - cam.transform.position);
            cam.fieldOfView = 38f;
            if (shots) Render(cam, F("03_rua_tarde_perto"));
            Destroy(ruth.gameObject); Destroy(hal.gameObject); Destroy(darl.gameObject); Destroy(cop.gameObject); Destroy(crook.gameObject);
            if (PlayerView.Third) PlayerView.I?.Toggle();
            P.Teleport(G(-46f, 9f), 90f);

            // ---------------------------------------------------------------- 2. animation states, all six side by side
            DayNight.I?.SetHour(11f);
            string[] states = { "idle", "walk", "run", "talk", "aim", "attack", "scared", "hurt", "die" };
            var row = new List<HumanAnimator>(); var feeders = new List<LipFeeder>();
            for (int s = 0; s < states.Length; s++)
            {
                foreach (Transform c in root) Destroy(c.gameObject);
                row.Clear(); feeders.Clear();
                yield return null;
                for (int i = 0; i < CastIds.Length; i++)
                {
                    var h = new GameObject("cast_" + CastIds[i]).transform; h.SetParent(root, false);
                    h.position = G(-33.5f, -3.75f + i * 1.5f); h.rotation = Quaternion.Euler(0f, W, 0f);
                    var b = CharacterModels.Spawn(CastIds[i], h);
                    if (b == null) continue;
                    var a = HumanAnimator.Attach(b, h);
                    var fd = h.gameObject.AddComponent<LipFeeder>(); fd.a = a;
                    row.Add(a); feeders.Add(fd);
                }
                yield return null;
                for (int i = 0; i < row.Count; i++)
                {
                    var a = row[i];
                    switch (states[s])
                    {
                        case "walk": a.speedOverride = 1.35f; break;
                        case "run": a.speedOverride = 3.8f; break;
                        case "talk": a.talking = true; feeders[i].level = 0.75f; feeders[i].shape = i % 4; a.mood = (Mood)(1 + i % 4); a.moodAmount = 0.6f; break;
                        case "aim": a.aiming = true; break;
                        case "attack": a.AttackPhase(0.45f); break;
                        case "scared": a.scared = true; break;
                        case "die": a.Die(); break;
                    }
                }
                float wait = states[s] == "die" ? 3f : 2f;
                float end = Time.realtimeSinceStartup + wait;
                while (Time.realtimeSinceStartup < end)
                {
                    if (states[s] == "hurt") foreach (var a in row) a.Hurt(new Vector3(0f, 0f, 1f));
                    yield return null;
                }
                for (int f = 0; f < 8; f++) yield return null;
                if (states[s] == "hurt") foreach (var a in row) a.Hurt(new Vector3(0f, 0f, 1f));
                yield return null;
                var c0 = TempCam(G(-40.5f, 0f) + Vector3.up * 1.25f, G(-33.5f, 0f) + Vector3.up * 0.95f);
                c0.fieldOfView = 44f;
                if (shots) Render(c0, F("10_anim_" + (s + 1) + "_" + states[s]));
                Destroy(c0.gameObject);
                // hands and feet: one close view per state for Harper and the policeman
                if (states[s] == "idle" || states[s] == "aim" || states[s] == "walk")
                {
                    foreach (int k in new[] { 0, 4 })
                    {
                        if (k >= row.Count) continue;
                        var b = row[k].body;
                        var c1 = TempCam(b.transform.position + b.transform.forward * 1.7f + b.transform.right * 0.9f + Vector3.up * 1.0f, b.transform.position + Vector3.up * 0.75f);
                        c1.fieldOfView = 48f;
                        if (shots) Render(c1, F("11_" + states[s] + "_corpo_" + CastIds[k]));
                        Destroy(c1.gameObject);
                    }
                }
            }

            // ---------------------------------------------------------------- 3. faces: visemes, moods, blink (day light, then night)
            foreach (Transform c in root) Destroy(c.gameObject);
            yield return null;
            var faces = new List<HumanAnimator>(); var ff = new List<LipFeeder>();
            for (int i = 0; i < CastIds.Length; i++)
            {
                var h = new GameObject("face_" + CastIds[i]).transform; h.SetParent(root, false);
                h.position = G(-33.5f, -5f + i * 2f); h.rotation = Quaternion.Euler(0f, W, 0f);
                var b = CharacterModels.Spawn(CastIds[i], h);
                if (b == null) continue;
                var a = HumanAnimator.Attach(b, h);
                var fd = h.gameObject.AddComponent<LipFeeder>(); fd.a = a;
                faces.Add(a); ff.Add(fd);
            }
            string[] fx = { "neutro", "fala_aa", "fala_o", "fala_i", "sorriso", "raiva", "piscada" };
            for (int e = 0; e < fx.Length; e++)
            {
                for (int i = 0; i < faces.Count; i++)
                {
                    var a = faces[i]; a.mood = Mood.Neutral; a.moodAmount = 0f; a.lidOverride = -1f; a.talking = false; ff[i].level = -1f;
                    switch (fx[e])
                    {
                        case "fala_aa": ff[i].level = 0.9f; ff[i].shape = 3; break;
                        case "fala_o": ff[i].level = 0.8f; ff[i].shape = 0; break;
                        case "fala_i": ff[i].level = 0.8f; ff[i].shape = 2; break;
                        case "sorriso": a.mood = Mood.Smile; a.moodAmount = 1f; break;
                        case "raiva": a.mood = Mood.Angry; a.moodAmount = 1f; break;
                        case "piscada": a.lidOverride = 1f; break;
                        default: a.lidOverride = 0.1f; break;
                    }
                }
                yield return Wait(1.2f);
                for (int f = 0; f < 6; f++) yield return null;
                for (int i = 0; i < faces.Count; i++)
                {
                    var b = faces[i].body; var hd = b.head;
                    if (hd == null) continue;
                    if (e == 1 && b.smr != null && b.smr.sharedMesh.blendShapeCount > 0)
                    {
                        int vi = b.smr.sharedMesh.GetBlendShapeIndex("AA_VI_10_aa");
                        Debug.Log("TLC_SMOKE cast face " + CastIds[i] + " aa=" + (vi >= 0 ? b.smr.GetBlendShapeWeight(vi).ToString("0") : "-"));
                    }
                    Vector3 eye = hd.position + Vector3.up * 0.07f;
                    var cf = TempCam(eye + b.transform.forward * 0.62f + b.transform.right * 0.12f + Vector3.up * 0.02f, eye - Vector3.up * 0.02f);
                    cf.fieldOfView = 30f; cf.nearClipPlane = 0.05f;
                    if (shots && (e < 6 || i < 3)) Render(cf, F("20_rosto_" + CastIds[i] + "_" + (e + 1) + "_" + fx[e]));
                    Destroy(cf.gameObject);
                }
            }
            // night faces (street lights, Harper's flashlight off)
            DayNight.I?.SetHour(22.5f);
            for (int i = 0; i < faces.Count; i++) { faces[i].lidOverride = -1f; ff[i].level = 0.7f; ff[i].shape = i % 4; faces[i].mood = Mood.Neutral; }
            yield return Wait(1.5f);
            for (int i = 0; i < faces.Count; i++)
            {
                var b = faces[i].body; if (b.head == null) continue;
                Vector3 eye = b.head.position + Vector3.up * 0.07f;
                var cf = TempCam(eye + b.transform.forward * 0.9f + b.transform.right * 0.25f, eye - Vector3.up * 0.08f);
                cf.fieldOfView = 34f; cf.nearClipPlane = 0.05f;
                if (shots) Render(cf, F("21_rosto_noite_" + CastIds[i]));
                Destroy(cf.gameObject);
            }
            foreach (Transform c in root) Destroy(c.gameObject);
            yield return null;

            // ---------------------------------------------------------------- 4. Harper, first and third person
            DayNight.I?.SetHour(11f);
            var hub = P.Weapons;
            P.Teleport(G(-40f, 0.5f), 90f);
            yield return Wait(1f);
            if (hub != null) { hub.Equip(0); yield return Wait(1.5f); }
            if (shots) Capture(F("30_harper_1p_pistola"));
            P.SetPitch(62f); yield return Wait(0.8f);
            if (shots) Capture(F("31_harper_1p_olhando_corpo"));
            P.SetPitch(0f);
            PlayerView.I?.Toggle();      // third person
            yield return Wait(1.2f);
            if (shots) Capture(F("32_harper_3p_pistola"));
            var pb = PlayerView.I != null && PlayerView.I.Anim != null ? PlayerView.I.Anim.body : null;
            if (pb != null)
            {
                var c2 = TempCam(pb.transform.position + pb.transform.forward * 2.6f + pb.transform.right * 1.2f + Vector3.up * 1.4f, pb.transform.position + Vector3.up * 1.0f);
                c2.fieldOfView = 45f;
                if (shots) Render(c2, F("33_harper_3p_frente"));
                Destroy(c2.gameObject);
                Debug.Log("TLC_SMOKE cast harper body=" + pb.id + " rocketbox=" + pb.def.rocketbox + " third=" + PlayerView.Third);
                // third person with each gun: low ready, then raised (a shot raises it), seen over the shoulder and from the side
                string[] gunName = { "pistola", "escopeta", "rifle" };
                for (int g = 0; g < 3 && hub != null; g++)
                {
                    if (!hub.Owns(g)) hub.Give(g, false);
                    hub.Equip(g); yield return Wait(1.6f);
                    var hold = PlayerView.I.Hold;
                    if (shots) Capture(F("34_harper_3p_" + gunName[g] + "_baixa"));
                    WeaponHub.NotifyFired(g); yield return Wait(0.45f);
                    WeaponHub.NotifyFired(g); yield return Wait(0.5f);
                    if (shots) Capture(F("35_harper_3p_" + gunName[g] + "_mirando"));
                    var c3 = TempCam(pb.transform.position + pb.transform.right * 2.3f + pb.transform.forward * 0.9f + Vector3.up * 1.45f, pb.transform.position + pb.transform.forward * 0.3f + Vector3.up * 1.35f);
                    c3.fieldOfView = 38f;
                    if (shots) Render(c3, F("36_harper_3p_" + gunName[g] + "_lado"));
                    Destroy(c3.gameObject);
                    Debug.Log("TLC_SMOKE cast harper3p gun=" + gunName[g] + " hold=" + (hold != null ? hold.kind.ToString() : "none") +
                              (hold != null ? " handR=" + hold.HandErrorR.ToString("0.000") + " handL=" + hold.HandErrorL.ToString("0.000") + " aimErr=" + hold.AimError.ToString("0.0") + " aimBlend=" + hold.AimBlend.ToString("0.00") : ""));
                    if (hold == null) Debug.LogError("TLC_SMOKE cast: terceira pessoa sem a arma nas mãos (" + gunName[g] + ")");
                    else if (hold.HandErrorR > 0.06f) Debug.LogError("TLC_SMOKE cast: mão direita longe da arma em terceira pessoa (" + gunName[g] + ")");
                }
            }
            if (hub != null) { hub.Equip(0); yield return Wait(0.3f); }
            // crouched in third person: pistol at low ready, standing still, then crouch-walking (the squat on the walk cycle)
            if (pb != null)
            {
                P.SetCrouch(true); yield return Wait(1.4f);
                if (shots) Capture(F("37_harper_3p_agachado"));
                var c4 = TempCam(pb.transform.position + pb.transform.right * 2.4f + pb.transform.forward * 0.6f + Vector3.up * 0.9f, pb.transform.position + Vector3.up * 0.7f);
                c4.fieldOfView = 42f;
                if (shots) Render(c4, F("38_harper_3p_agachado_lado"));
                var an = PlayerView.I.Anim; an.speedOverride = 1.3f; yield return Wait(0.9f);
                if (shots) Render(c4, F("39_harper_3p_agachado_andando"));
                an.speedOverride = -1f; Destroy(c4.gameObject);
                var hipB = pb.B("root"); var headB = pb.B("head");
                Debug.Log("TLC_SMOKE cast harper crouch hip=" + (hipB != null ? (hipB.position.y - pb.transform.position.y).ToString("0.00") : "?") + " head=" + (headB != null ? (headB.position.y - pb.transform.position.y).ToString("0.00") : "?"));
                P.SetCrouch(false); yield return Wait(0.8f);
            }
            PlayerView.I?.Toggle();      // back to first person
            // crouched in first person: nothing of the body in front of the eyes, the knees and boots when looking down
            P.SetCrouch(true); yield return Wait(1.4f);
            if (shots) Capture(F("40_harper_1p_agachado_frente"));
            P.SetPitch(60f); yield return Wait(0.8f);
            if (shots) Capture(F("41_harper_1p_agachado_olhando_baixo"));
            P.SetPitch(0f); P.SetCrouch(false); yield return Wait(0.6f);
            // the truck's three cameras
            var truck = Vehicle.PlayerTruck;
            if (truck != null && truck.CanEnter(P))
            {
                truck.Enter(P); yield return Wait(1.5f);
                string[] camName = { "dentro", "distante", "proxima" };
                foreach (int m in new[] { 1, 2, 0 })
                {
                    truck.SetCameraMode(m); yield return Wait(1.3f);
                    if (shots) Capture(F("42_veiculo_camera_" + camName[m]));
                }
                Debug.Log("TLC_SMOKE cast vehicle cameras ok mode=" + truck.CameraMode);
                truck.SetCameraMode(1); truck.Exit(); yield return Wait(0.8f);
            }
            else Debug.LogWarning("TLC_SMOKE cast: caminhonete indisponível para as câmeras");
            // night, flashlight on, pistol out: the beam, the lit ground and the hands (no white blotches on arm and gun)
            {
                float hourWas = DayNight.I != null ? DayNight.I.hour : 12f;
                DayNight.I?.SetHour(23.5f);
                if (hub != null) hub.Equip(0);
                if (!P.FlashlightOn) P.ToggleFlashlight();
                P.SetPitch(14f); yield return Wait(1.2f);
                if (shots) Capture(F("43_noite_lanterna"));
                P.SetPitch(0f); if (P.FlashlightOn) P.ToggleFlashlight();
                DayNight.I?.SetHour(hourWas); yield return Wait(0.5f);
            }

            // ---------------------------------------------------------------- 4b. every car of the county has the pack's look
            {
                int oldCars = 0, shelled = 0; var sb = new System.Text.StringBuilder();
                foreach (var t in FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
                {
                    if (t.name != "Car" && t.name != "Pickup" && t.name != "PoliceCar") continue;
                    if (t.parent != null && t.parent.name == "ExternalCarTemplates") continue;
                    if (t.Find("ExternalShell") != null) { shelled++; continue; }
                    oldCars++; if (oldCars <= 12) sb.Append(" " + t.name + "@" + (t.parent != null ? t.parent.name : "-") + t.position.ToString("0"));
                }
                Debug.Log("TLC_SMOKE cast vehicles shelled=" + shelled + " old=" + oldCars + sb);
                if (oldCars > 0) Debug.LogError("TLC_SMOKE cast: ainda há carros com o modelo antigo:" + sb);
            }

            // ---------------------------------------------------------------- 5. the world's own people
            DayNight.I?.SetHour(10f);
            NpcCharacter worldRuth = null;
            foreach (var n in NpcCharacter.All) if (n != null && n.human != null && n.human.body != null && n.human.body.id == "ruth") { worldRuth = n; break; }
            if (worldRuth == null) Debug.LogWarning("TLC_SMOKE cast: Ruth do mundo não encontrada");
            else
            {
                var rt = worldRuth.transform;
                P.Teleport(rt.position + rt.forward * 2.2f, rt.eulerAngles.y + 180f);
                yield return Wait(1.5f);
                Debug.Log("TLC_SMOKE cast world ruth name='" + worldRuth.npcName + "' at " + rt.position.ToString("0.0") + " rocketbox=" + worldRuth.human.body.def.rocketbox);
                // a Ruth line with its ElevenLabs take (lines without one stay as subtitles)
                const string ruthVoiced = "A gente, Harper? Eu sou xerife de Blackwood. Você é que é do estado. ...Mas eu levo o café.";
                VoiceDirector.DialogueLine(StoryContent.Sheriff, ruthVoiced);
                DialogueState.Line(StoryContent.Sheriff, ruthVoiced);
                float maxV = 0f; var smr = worldRuth.human.body.smr;
                float endV = Time.realtimeSinceStartup + 1.2f;
                while (Time.realtimeSinceStartup < endV)
                {
                    if (smr != null) for (int k = 0; k < smr.sharedMesh.blendShapeCount; k++) if (smr.sharedMesh.GetBlendShapeName(k).StartsWith("AA_VI")) maxV = Mathf.Max(maxV, smr.GetBlendShapeWeight(k));
                    yield return null;
                }
                Debug.Log("TLC_SMOKE cast world ruth voice playing=" + VoiceDirector.DialogueVoiced + " level=" + VoiceDirector.DialogueLevel.ToString("0.00") + " maxViseme=" + maxV.ToString("0"));
                Vector3 eye = worldRuth.human.body.head != null ? worldRuth.human.body.head.position + Vector3.up * 0.06f : rt.position + Vector3.up * 1.6f;
                var cr = TempCam(eye + rt.forward * 0.85f + rt.right * 0.2f, eye - Vector3.up * 0.05f);
                cr.fieldOfView = 34f; cr.nearClipPlane = 0.05f;
                if (shots) Render(cr, F("40_ruth_mundo_falando"));
                cr.transform.position = rt.position + rt.forward * 3.2f + rt.right * 1.3f + Vector3.up * 1.5f; cr.transform.rotation = Quaternion.LookRotation(rt.position + Vector3.up * 1.0f - cr.transform.position);
                cr.fieldOfView = 50f;
                if (shots) Render(cr, F("41_ruth_mundo_corpo"));
                Destroy(cr.gameObject);
                VoiceDirector.DialogueClosed(); DialogueState.Close();
            }
            // residents with routines (LifeDirector): Hal Hutchins (ash_m0) and Darlene Fisk (ash_f1)
            var ld = LifeDirector.I;
            foreach (var pid in new[] { "hal_hutchins", "darlene_fisk" })
            {
                var ac = ld != null ? ld.ActorOf(pid) : null;
                if (ac == null || ac.npc == null) { Debug.LogWarning("TLC_SMOKE cast: morador " + pid + " sem NPC"); continue; }
                var t = ac.npc.transform;
                P.Teleport(t.position - t.forward * 5f + Vector3.up * 0.2f, t.eulerAngles.y);
                yield return Wait(2.5f);
                var body = ac.npc.human != null ? ac.npc.human.body : null;
                Debug.Log("TLC_SMOKE cast routine " + pid + " act=" + ac.act + " visible=" + ac.Visible + " model=" + (body != null ? body.id + " rocketbox=" + body.def.rocketbox : "-") + " at " + t.position.ToString("0.0"));
                if (!ac.Visible) continue;
                var cq = TempCam(t.position + t.forward * 3f + t.right * 1.2f + Vector3.up * 1.6f, t.position + Vector3.up * 1.1f);
                cq.fieldOfView = 46f;
                if (shots) Render(cq, F("50_rotina_" + pid));
                // threat: something startles them (the same reaction a shot nearby triggers)
                ac.npc.Frighten(6f);
                yield return Wait(1.2f);
                cq.transform.position = t.position + t.forward * 2.4f + t.right * 0.6f + Vector3.up * 1.6f; cq.transform.rotation = Quaternion.LookRotation(t.position + Vector3.up * 1.3f - cq.transform.position);
                if (shots) Render(cq, F("51_reacao_medo_" + pid));
                Destroy(cq.gameObject);
            }

            Destroy(root.gameObject);
            Time.timeScale = ts;
            Debug.Log("TLC_SMOKE cast lab done");
        }
    }
}
