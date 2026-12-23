using System;
using System.Collections;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// The opening trailer (-tlcWorldParts trailer): the real county filmed frame by frame. The game clock is locked to 30 frames a
    /// second however long each one takes to draw, so a slow machine films as smoothly as a fast one. Every take goes to its own
    /// folder of pictures; Tools/trailer/montar.py cuts them, writes the captions and lays the music. "trailer_prova" keeps one
    /// picture a second, to check the framing. Harper's truck stays out of the picture: its model may not be sold.
    /// </summary>
    public partial class SmokeTest
    {
        static int TrFps = 30; const int TrW = 1920, TrH = 1080;
        static string trDir; static bool trDraft; static RenderTexture trRt; static Texture2D trTex;

        struct Look { public Vector3 pos, at; public float fov; public Look(Vector3 p, Vector3 a, float f) { pos = p; at = a; fov = f; } }

        static float Ease(float u) => u * u * (3f - 2f * u);
        static Vector3 At(float x, float z, float up) => WorldMap.Ground(new Vector2(x, z)) + Vector3.up * up;

        /// <summary>Films one take: where the camera stands at each moment (0..1), and what happens meanwhile (seconds).</summary>
        static IEnumerator Take(string name, float secs, Func<float, Look> cam, Action<float> tick = null)
        {
            string d = Path.Combine(trDir, name); Directory.CreateDirectory(d); int n = Mathf.RoundToInt(secs * TrFps); float real = Time.realtimeSinceStartup;
            // what is drawn follows the main camera (districts, grass, interiors, lamps): stand at the first frame until it settles
            void Place(float u) { var l = cam(u); labCam.fieldOfView = l.fov; labCam.transform.position = l.pos; labCam.transform.rotation = Quaternion.LookRotation(l.at - l.pos); }
            labCam.enabled = true; for (int i = 0; i < 24; i++) { Place(0f); yield return null; }
            for (int i = 0; i < n; i++)
            {
                bool keep = !trDraft || i % TrFps == TrFps / 2;
                tick?.Invoke(i / (float)TrFps); Place(n > 1 ? i / (n - 1f) : 0f);
                yield return new WaitForEndOfFrame();
                if (keep)
                {
                    var a = RenderTexture.active; RenderTexture.active = trRt; trTex.ReadPixels(new Rect(0, 0, TrW, TrH), 0, 0); RenderTexture.active = a;
                    File.WriteAllBytes(Path.Combine(d, "f" + i.ToString("0000") + ".jpg"), trTex.EncodeToJPG(96));
                }
                yield return null;
            }
            Debug.Log("TLC_SMOKE trailer " + name + ": " + n + " quadros em " + (Time.realtimeSinceStartup - real).ToString("0") + " s");
        }

        static IEnumerator TrailerLab(PlayerController P, string dir, bool draft)
        {
            if (string.IsNullOrEmpty(dir)) { Debug.LogError("TLC_SMOKE world: trailer sem pasta de saída"); yield break; }
            trDir = Path.Combine(dir, "trailer"); trDraft = draft; TrFps = draft ? 10 : 30; Directory.CreateDirectory(trDir);
            trRt = new RenderTexture(TrW, TrH, 24, RenderTextureFormat.ARGB32); trTex = new Texture2D(TrW, TrH, TextureFormat.RGB24, false);
            GraphicsQuality.Apply(GraphicsQuality.High); int cap = Time.captureFramerate; Time.captureFramerate = TrFps; HumanAnimator.LabLive = true; ActivityDirector.AllowInSmoke = true; FarmDirector.AllowInSmoke = true;
            bool third = PlayerView.Third; P.cam.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true; labCam.targetTexture = trRt; labCam.farClipPlane = P.cam.farClipPlane; labCam.nearClipPlane = 0.08f;
            var data = labCam.GetUniversalAdditionalCameraData(); data.renderPostProcessing = true; data.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing; data.antialiasingQuality = AntialiasingQuality.High;
            var truck = Vehicle.PlayerTruck; if (truck != null) truck.gameObject.SetActive(false);
            void Third(bool on) { if (PlayerView.Third != on) PlayerView.I.Toggle(); }
            void Stand(Vector2 at, float yaw) { P.Teleport(WorldMap.Ground(at) + Vector3.up * 0.1f, yaw); P.SetPitch(0f); }
            P.Weapons?.HolsterNow(); GameInput.DebugMove = Vector2.zero;

            // 1. dawn over Route 9 and the town
            Third(false); DayNight.I?.SetHour(7.1f); Stand(new Vector2(-60f, 14f), 90f); yield return GameWait(3f);
            yield return Take("01_abertura", 7f, u => { float e = Ease(u); return new Look(Vector3.Lerp(At(-175f, -34f, 24f), At(-92f, -12f, 13f), e), Vector3.Lerp(At(-40f, 6f, 6f), At(10f, 2f, 5f), e), 50f); });

            // 2. the main street in the morning
            DayNight.I?.SetHour(9.3f); Stand(new Vector2(-20f, 24f), 90f); yield return GameWait(6f);
            yield return Take("02_rua", 5f, u => new Look(Vector3.Lerp(At(-50f, -1.5f, 1.5f), At(-31f, -1.2f, 1.6f), u), Vector3.Lerp(At(5f, 1f, 2.6f), At(20f, 0f, 2.4f), u), 46f));

            // 3. Harper walks into town
            Third(true); Stand(new Vector2(-34f, 1.5f), 90f); DayNight.I?.SetHour(16.8f); GameInput.DebugMove = new Vector2(0f, 0.42f); yield return GameWait(1.2f);
            yield return Take("03_harper", 5f, u => { Vector3 h = P.transform.position; return new Look(h + new Vector3(3.1f - u * 0.5f, 1.35f, -1.5f + u * 0.7f), h + Vector3.up * 1.42f, 40f); });
            GameInput.DebugMove = Vector2.zero;

            // 4. a word with the sheriff
            var ruth = NpcCharacter.All.FirstOrDefault(n => n != null && n.npcName == StoryContent.Sheriff);
            if (ruth == null) Debug.LogError("TLC_SMOKE world: trailer sem a xerife");
            else
            {
                DayNight.I?.SetHour(10.5f); Vector3 r = ruth.transform.position, f = ruth.transform.forward; Vector3 h = r + f * 1.45f; P.Teleport(h + Vector3.up * 0.05f, Quaternion.LookRotation(-f).eulerAngles.y); ruth.LookAt(P.transform);
                yield return GameWait(1.5f); Vector3 side = Vector3.Cross(Vector3.up, f).normalized;
                yield return Take("04_xerife", 5.5f, u => new Look(h + f * 0.75f + side * Mathf.Lerp(0.95f, 0.6f, Ease(u)) + Vector3.up * 1.62f, r + Vector3.up * 1.5f - side * 0.1f, 42f), t => { ruth.LookAt(P.transform); if (ruth.human != null) ruth.human.talking = t > 0.5f && t < 4.6f; });
                if (ruth.human != null) ruth.human.talking = false;
            }

            // 5. the torch in the woods
            DayNight.I?.SetHour(22.3f); Stand(new Vector2(-75f, 235f), -20f); yield return GameWait(1f); if (!P.FlashlightOn) P.ToggleFlashlight(); GameInput.DebugMove = new Vector2(0f, 0.38f); P.SetPitch(6f); yield return GameWait(0.8f);
            yield return Take("05_lanterna", 5f, u => { var t = P.transform; return new Look(t.position - t.forward * (2.7f - u * 0.3f) + t.right * Mathf.Lerp(1.2f, 0.7f, u) + Vector3.up * 1.75f, t.position + t.forward * 5f + Vector3.up * 1.05f, 48f); }, t => P.SetPitch(6f + Mathf.Sin(t * 1.3f) * 3f));
            GameInput.DebugMove = Vector2.zero; if (P.FlashlightOn) P.ToggleFlashlight(); P.SetPitch(0f);

            // 6. Ashford goes about its business
            Third(false); DayNight.I?.SetHour(11f); Stand(new Vector2(880f, 40f), 90f); yield return GameWait(12f);
            yield return Take("06_ashford", 6f, u => { float e = Ease(u); return new Look(Vector3.Lerp(At(852f, 13.5f, 1.8f), At(858f, 14f, 9.5f), e), Vector3.Lerp(At(900f, 21f, 2.6f), At(930f, 21f, 1f), e), 50f); });

            // 7. a robbery at the diner, and 8. Harper stops it
            var lc = LivingCounty.I; LcScene s = null; DayNight.I?.SetHour(15.5f);
            for (int k = 0; k < 20 && lc != null; k++)
            {
                lc.ClearAll(); Stand(new Vector2(984f, 29f), 85f); yield return GameWait(0.3f);
                if (lc.Stage(LcKind.AssaltoLoja, true)) { s = lc.Scenes[lc.Scenes.Count - 1]; if (s.placeId == "rota9") break; } s = null;
            }
            if (s == null) Debug.LogError("TLC_SMOKE world: trailer sem assalto");
            else
            {
                s.seen = true; yield return GameWait(3f); Vector3 c = s.pos; Vector3 Round(float yaw, float dist, float up) { Vector3 q = c + Quaternion.Euler(0f, yaw, 0f) * Vector3.forward * dist; return WorldMap.Ground(new Vector2(q.x, q.z)) + Vector3.up * up; }
                yield return Take("07_assalto", 5f, u => new Look(Round(Mathf.Lerp(232f, 212f, u), 9.5f, 1.7f), c + Vector3.up * 1.15f, 44f));
                Vector2 to = LC.V2(c), from = LC.V2(Round(222f, 15f, 0f)); float yaw = Mathf.Atan2(to.x - from.x, to.y - from.y) * Mathf.Rad2Deg; Third(true); Stand(from, yaw); P.Weapons?.Give(WeaponCatalog.Rifle, false); P.Weapons?.Equip(WeaponCatalog.Rifle); yield return GameWait(1.4f);
                GameInput.DebugAim = true; GameEvents.MakeNoise(P.transform.position, 70f); yield return GameWait(0.8f); float next = 0.5f; EnemyBase foe = null;
                yield return Take("08_confronto", 5.5f, u => { var t = P.transform; return new Look(t.position - t.forward * 2.5f + t.right * Mathf.Lerp(1.25f, 0.95f, u) + Vector3.up * 1.72f, t.position + t.forward * 9f + Vector3.up * 1.15f, 50f); }, t =>
                {
                    GameInput.DebugFire = false; if (foe == null || !foe.IsAlive) foe = EnemyBase.All.Where(e => e != null && e.group == s.group && e.IsAlive).OrderBy(e => LC.Flat(e.transform.position, P.transform.position)).FirstOrDefault(); if (foe == null) return;
                    Vector3 d = foe.transform.position + Vector3.up * 1.15f - (P.transform.position + Vector3.up * 1.62f); float want = Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, now = Mathf.MoveTowardsAngle(P.transform.eulerAngles.y, want, 3f);
                    P.Teleport(P.transform.position, now); P.SetPitch(-Mathf.Atan2(d.y, new Vector2(d.x, d.z).magnitude) * Mathf.Rad2Deg);
                    if (t >= next && Mathf.Abs(Mathf.DeltaAngle(now, want)) < 2f) { GameInput.DebugFire = true; next = t + 1.25f; }
                });
                GameInput.DebugAim = GameInput.DebugFire = false; P.Weapons?.HolsterNow(); lc.ClearAll(); foreach (var e in EnemyBase.All.ToArray()) if (e != null && e.group == s.group) Destroy(e.gameObject); yield return GameWait(0.5f);
            }

            // 9. on horseback
            var H = HorseDirector.I;
            if (H == null || H.Rig == null || !TestStretch(out Vector2 open, out Vector2 way)) Debug.LogError("TLC_SMOKE world: trailer sem cavalo");
            else
            {
                Third(true); DayNight.I?.SetHour(17.6f); var ht = H.Rig.transform; Vector3 by = ht.position - ht.right * 4f; P.Teleport(WorldMap.Ground(LC.V2(by)) + Vector3.up * 0.1f, 0f); yield return GameWait(1f); H.Mount(); yield return GameWait(2f);
                float yaw = Mathf.Atan2(way.x, way.y) * Mathf.Rad2Deg; H.Face(yaw); P.Teleport(WorldMap.Ground(open) + Vector3.up * 0.1f, yaw); yield return GameWait(0.6f); H.WalkPace = false; GameInput.DebugMove = new Vector2(0f, 1f); yield return GameWait(1.2f);
                yield return Take("09_cavalo", 6.5f, u => { Vector3 b = ht.position, q = b + ht.right * 5.6f + ht.forward * Mathf.Lerp(3.6f, -1.2f, u); q.y = Mathf.Max(WorldMap.GroundHeight(q.x, q.z) + 0.9f, b.y + 0.9f); return new Look(q, b + ht.forward * 0.6f + Vector3.up * 1.35f, 48f); }, t => GameInput.DebugSprint = t > 2.5f);
                GameInput.DebugSprint = false; GameInput.DebugMove = new Vector2(0f, -1f); yield return GameWait(3f); GameInput.DebugMove = Vector2.zero; H.Dismount(); yield return GameWait(2f);
            }

            // 10. an evening on the pier
            var D = FishingDirector.I;
            if (D == null || D.Spots.Count == 0) Debug.LogError("TLC_SMOKE world: trailer sem pesca");
            else
            {
                Third(true); DayNight.I?.SetHour(18f); if (Needs.Count(FishingDirector.RodId) == 0) Needs.Add(FishingDirector.RodId); Needs.Add(FishingDirector.BaitIds[0], 6); var sp = D.Spots[0]; P.Teleport(sp.stand + Vector3.up * 0.1f, sp.yaw); yield return GameWait(1.5f);
                FishingDirector.AutoPlay = true; if (!D.Begin(sp, 0)) Debug.LogError("TLC_SMOKE world: trailer não pescou");
                float lim = Time.time + 120f; while (FishingDirector.Active && D.State != FishingDirector.St.Fight && Time.time < lim) yield return null; DayNight.I?.SetHour(18f);
                yield return Take("10_pesca", 5f, u => { var t = P.transform; return new Look(t.position - t.forward * 2.6f + t.right * Mathf.Lerp(2.6f, 1.7f, Ease(u)) + Vector3.up * 1.7f, t.position + t.forward * 4f + Vector3.up * 1.2f, 50f); });
                D.Release(); FishingDirector.AutoPlay = false; yield return GameWait(0.5f);
            }

            // 11. the herd
            var yd = FarmDirector.I?.Yards.Find(q => q.id == "vacas_miller"); Third(false);
            if (yd == null) Debug.LogError("TLC_SMOKE world: trailer sem fazenda");
            else
            {
                DayNight.I?.SetHour(8.2f); Stand(yd.c + new Vector2(78f, 3f), 270f); for (int i = 0; i < 40 && yd.alive.Count < yd.n; i++) yield return GameWait(0.5f); Stand(yd.c + new Vector2(30f, 3f), 270f); yield return GameWait(4f);
                Vector3 c = yd.alive.Count > 0 ? yd.alive[0].transform.position : WorldMap.Ground(yd.c);
                yield return Take("11_fazenda", 4f, u => new Look(WorldMap.Ground(new Vector2(c.x + 8.5f, c.z + Mathf.Lerp(-4f, 0f, u))) + Vector3.up * 1.4f, c + Vector3.up * 0.9f, 50f));
            }

            // 12. night falls on the main street
            DayNight.I?.SetHour(21.8f); Stand(new Vector2(-20f, 24f), 90f); yield return GameWait(4f);
            yield return Take("12_noite", 5.5f, u => new Look(Vector3.Lerp(At(-46f, 1.5f, 2.2f), At(-54f, 1.5f, 6.5f), Ease(u)), At(12f, -1f, 3f), 48f));

            Time.captureFramerate = cap; labCam.targetTexture = null; GameInput.DebugMove = null; ActivityDirector.AllowInSmoke = FarmDirector.AllowInSmoke = HumanAnimator.LabLive = false; Third(third); if (truck != null) truck.gameObject.SetActive(true); P.cam.enabled = true;
        }
    }
}
