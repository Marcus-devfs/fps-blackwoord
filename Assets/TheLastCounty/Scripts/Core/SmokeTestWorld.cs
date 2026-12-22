using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// World lab (-tlcWorldLab): photographs the real, loaded game world for the Etapa 2 overhaul (streets, buildings, interiors,
    /// light through the day) and checks the new systems (interiors, trees, horse, fishing, living world). Saves are not touched.
    /// </summary>
    public partial class SmokeTest
    {
        static bool WorldLabMode
        {
            get { foreach (var a in Environment.GetCommandLineArgs()) if (string.Equals(a, "-tlcWorldLab", StringComparison.OrdinalIgnoreCase)) return true; return false; }
        }

        static Camera labCam;

        static IEnumerator Shot(string dir, string name, Vector3 pos, Vector3 look, float hour, float fov = 62f, float settle = 0.6f)
        {
            if (DayNight.I != null && Mathf.Abs(DayNight.I.hour - hour) > 0.2f) DayNight.I.SetHour(hour);
            labCam.fieldOfView = fov;
            labCam.transform.position = pos; labCam.transform.rotation = Quaternion.LookRotation(look - pos);
            for (int i = 0; i < 26; i++) yield return null;      // grass cells, interior culling and lamps follow the camera
            yield return Wait(settle);
            if (!string.IsNullOrEmpty(dir)) Render(labCam, Path.Combine(dir, "mundo_" + name + ".png"));
        }

        static KeyValuePair<BuildingSpec, Kit>? BuildingNear(Vector2 p, float max = 25f)
        {
            KeyValuePair<BuildingSpec, Kit>? best = null; float bd = max;
            foreach (var b in BuildingBuilder.Built) { float d = Vector2.Distance(b.Key.pos, p); if (d < bd) { bd = d; best = b; } }
            return best;
        }

        /// <summary>Street view of a building: from the front, off to one side.</summary>
        static IEnumerator Outside(string dir, string name, Vector2 p, float hour, float side = 0.55f, float dist = 1.15f)
        {
            var f = BuildingNear(p); if (f == null) { Debug.LogError("TLC_SMOKE world: sem construção em " + p); yield break; }
            var s = f.Value.Key; var r = f.Value.Value.root; float D = Mathf.Max(s.w, s.d) * dist + 4f;
            Vector3 c = r.TransformPoint(new Vector3(D * side, 0f, -s.d * 0.5f - D * 0.85f)); c.y = Mathf.Max(WorldMap.GroundHeight(c.x, c.z), r.position.y) + 1.75f;
            yield return Shot(dir, name, c, r.TransformPoint(new Vector3(0, s.h * 0.55f, -s.d * 0.3f)), hour, 58f);
        }

        /// <summary>Inside a building: from one corner toward the opposite one.</summary>
        static IEnumerator Inside(string dir, string name, Vector2 p, float hour, float cx = -1f, float cz = -1f, float ty = 1.0f)
        {
            var f = BuildingNear(p); if (f == null) { Debug.LogError("TLC_SMOKE world: sem construção em " + p); yield break; }
            var s = f.Value.Key; var r = f.Value.Value.root;
            Vector3 c = r.TransformPoint(new Vector3(cx * (s.w * 0.5f - 0.5f), 1.7f, cz * (s.d * 0.5f - 0.5f))), t = r.TransformPoint(new Vector3(-cx * s.w * 0.22f, ty, -cz * s.d * 0.25f));
            yield return Shot(dir, name, c, t, hour, 72f);
        }

        static IEnumerator WorldLab(string dir)
        {
            var P = PlayerController.I;
            if (P == null) { Debug.LogError("TLC_SMOKE world lab: sem jogador"); yield break; }
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
            float ts = Time.timeScale; Time.timeScale = 1f;
            foreach (var b in BuildingBuilder.Built) Debug.Log("TLC_SMOKE world building " + b.Key.name + " " + b.Key.pos + " yaw=" + b.Key.yRot + " " + b.Key.w + "x" + b.Key.d + " estilo=" + BuildingBuilder.StyleOf(b.Key));
            labCam = TempCam(P.transform.position + Vector3.up * 2f, P.transform.position + Vector3.forward);
            labCam.tag = "MainCamera"; labCam.GetUniversalAdditionalCameraData().renderPostProcessing = true;
            P.cam.enabled = false; labCam.enabled = true;
            Vector3 G(float x, float z, float up = 1.7f) => WorldMap.Ground(new Vector2(x, z)) + Vector3.up * up;

            // ---- Blackwood
            yield return Shot(dir, "01_blackwood_rua_manha", G(-58f, -1f), G(10f, 1f, 2.5f), 9.5f);
            yield return Shot(dir, "02_blackwood_leste", G(48f, 1f), G(-10f, 0f, 2.5f), 14f);
            yield return Outside(dir, "03_delegacia", WorldMap.Sheriff, 10f);
            yield return Outside(dir, "04_bar", WorldMap.Bar, 16.5f, -0.5f);
            yield return Outside(dir, "05_igreja", WorldMap.Church, 9f, 0.7f, 1.5f);
            int hn = 0; Vector2 firstHouse = Vector2.zero;
            foreach (var b in BuildingBuilder.Built)
            {
                if (hn >= 3 || BuildingBuilder.StyleOf(b.Key) != BuildingStyle.House || b.Key.pos.magnitude > 140f || b.Key.Abandoned) continue;
                if (hn == 0) firstHouse = b.Key.pos;
                hn++; yield return Outside(dir, "06_casa_" + hn, b.Key.pos, 11f + hn * 1.5f, hn % 2 == 0 ? -0.6f : 0.6f);
            }
            yield return Shot(dir, "07_blackwood_entardecer", G(-58f, 2f), G(10f, -1f, 3f), 18.1f);
            yield return Shot(dir, "08_blackwood_noite", G(-50f, 2f), G(10f, -2f, 2f), 22f);
            // ---- Ashford
            yield return Shot(dir, "10_ashford_rua", G(846f, 20.5f), G(930f, 22f, 3.5f), 11f);
            yield return Shot(dir, "11_ashford_leste", G(965f, 21f), G(890f, 22f, 4f), 15.5f);
            yield return Outside(dir, "12_mercado", WorldMap.AshMarket, 10f);
            yield return Outside(dir, "13_copper_kettle", WorldMap.AshDiner, 17.6f, -0.5f);
            yield return Shot(dir, "14_ashford_noite", G(850f, 21f), G(930f, 22f, 3f), 21.5f);
            yield return Outside(dir, "15_casa_ashford", WorldMap.ReedHouse, 13f);
            // ---- country
            yield return Outside(dir, "20_fazenda_casa", WorldMap.Farmhouse, 9.5f);
            yield return Outside(dir, "21_celeiro", WorldMap.Barn, 10.5f, 0.6f, 1.3f);
            yield return Outside(dir, "22_motel", WorldMap.Motel, 17f, 0.4f, 0.8f);
            yield return Outside(dir, "23_posto", WorldMap.GasStation, 15f, -0.7f, 1.6f);
            yield return Shot(dir, "24_lago", G(WorldMap.Lake.x - 2f, WorldMap.Lake.y - 52f, 2.2f), new Vector3(WorldMap.Lake.x, WorldMap.LakeWaterLevel, WorldMap.Lake.y), 8f);
            yield return Shot(dir, "25_floresta", G(-60f, 210f), G(-85f, 260f, 4f), 12f);
            yield return Shot(dir, "26_estrada", G(330f, 8f), G(400f, 12f, 2f), 13f);
            var vale = new List<Vector2>(); foreach (var b in BuildingBuilder.Built) if (b.Key.pos.y < -450f && !b.Key.Abandoned) vale.Add(b.Key.pos);
            for (int i = 0; i < Mathf.Min(4, vale.Count); i++) yield return Outside(dir, "27_vale_" + i, vale[i * vale.Count / 4], 10f + i * 2f, i % 2 == 0 ? 0.6f : -0.6f);

            // ---- interiors
            if (firstHouse != Vector2.zero) { yield return Inside(dir, "30_int_casa_dia", firstHouse, 11f); yield return Inside(dir, "31_int_casa_noite", firstHouse, 21f, 1f, -1f); }
            yield return Inside(dir, "32_int_delegacia", WorldMap.Sheriff, 10f);
            yield return Inside(dir, "33_int_bar", WorldMap.Bar, 19f);
            yield return Inside(dir, "34_int_bar2", WorldMap.Bar, 19f, 1f, 1f);
            yield return Inside(dir, "35_int_mercado", WorldMap.AshMarket, 12f);
            yield return Inside(dir, "36_int_kettle", WorldMap.AshDiner, 12f, 1f, -1f);
            yield return Inside(dir, "37_int_igreja", WorldMap.Church, 10f, 0.1f, -1f, 1.8f);
            yield return Inside(dir, "38_int_motel", WorldMap.Motel, 20f);
            yield return Inside(dir, "39_int_celeiro", WorldMap.Barn, 11f);
            yield return Inside(dir, "40_int_fazenda", WorldMap.Farmhouse, 12f);
            yield return Inside(dir, "41_int_oficina", WorldMap.AshGarage, 12f);
            yield return Inside(dir, "42_int_escritorio", WorldMap.VossOffice, 12f);

            yield return WorldLabSystems(dir);
            P.cam.enabled = true; if (labCam != null) Destroy(labCam.gameObject);
            Time.timeScale = ts;
            Debug.Log("TLC_SMOKE world ok buildings=" + BuildingBuilder.Built.Count);
        }

        /// <summary>Everything seen through the player's own cameras: torch at night, first and third person.</summary>
        static IEnumerator WorldLabSystems(string dir)
        {
            var P = PlayerController.I; labCam.enabled = false; labCam.tag = "Untagged"; P.cam.enabled = true;
            string F(string n) => Path.Combine(dir, "mundo_" + n + ".png"); bool shots = !string.IsNullOrEmpty(dir);
            yield return TorchLab(P, F, shots);
            yield return HorseLab(P, F, shots);
            yield return FishingLab(P, F, shots);
            labCam.tag = "MainCamera"; labCam.enabled = true; P.cam.enabled = false;
        }

        /// <summary>Every fishing place has water in front; then a whole session is played by the rules (cast, bite, fight, catch).</summary>
        static IEnumerator FishingLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var D = FishingDirector.I; if (D == null || D.Spots.Count < 8 || !FishModel.Ready) { Debug.LogError("TLC_SMOKE world: pesca incompleta: " + (D == null ? "sem diretor" : D.Spots.Count + " pesqueiros")); yield break; }
            foreach (var s in D.Spots) { Vector3 f = Quaternion.Euler(0f, s.yaw, 0f) * Vector3.forward; bool ok = false; for (float d = 2.5f; d < 7f; d += 0.5f) if (FishingDirector.WaterAt(LC.V2(s.stand + f * d), out _, out _)) ok = true; Debug.Log("TLC_SMOKE world pesqueiro " + s.name + " " + s.stand.ToString("F0") + " água=" + ok); if (!ok) Debug.LogError("TLC_SMOKE world: pesqueiro sem água: " + s.name); }
            bool third = PlayerView.Third; DayNight.I?.SetHour(18.2f); if (Needs.Count(FishingDirector.RodId) == 0) Needs.Add(FishingDirector.RodId); Needs.Add(FishingDirector.BaitIds[0], 6);
            var spots = new List<FishingDirector.Spot> { D.Spots[0], D.Spots.Find(x => x.kind == WaterKind.River) ?? D.Spots[1], D.Spots.Find(x => x.kind == WaterKind.Creek) ?? D.Spots[2] }; int n = 0;
            foreach (var s in spots)
            {
                bool tp = n == 1; if (PlayerView.Third != tp) PlayerView.I.Toggle(); P.Teleport(s.stand + Vector3.up * 0.1f, s.yaw); yield return GameWait(1.5f);
                if (n == 0) { labCam.fieldOfView = 60f; }
                int had = D.Caught; FishingDirector.AutoPlay = true; if (!D.Begin(s, 0)) { Debug.LogError("TLC_SMOKE world: não deu para pescar em " + s.name); continue; }
                bool wait = false, fight = false; float end = Time.realtimeSinceStartup + 150f;
                while (D.Caught == had && FishingDirector.Active && Time.realtimeSinceStartup < end)
                {
                    if (D.State == FishingDirector.St.Wait && !wait) { wait = true; yield return GameWait(0.8f); if (shots) Capture(F("70_pesca_espera_" + n)); }
                    if (D.State == FishingDirector.St.Fight && !fight) { fight = true; yield return GameWait(1.2f); if (shots) Capture(F("71_pesca_briga_" + n)); }
                    yield return null;
                }
                if (D.Caught == had) Debug.LogError("TLC_SMOKE world: ninguém fisgado em " + s.name + " estado=" + D.State);
                else { yield return GameWait(1.5f); if (shots) Capture(F("72_pesca_peixe_" + n)); Debug.Log("TLC_SMOKE world pesca " + s.name + ": " + D.LastFish.name + " " + D.LastKg.ToString("F2") + " kg"); yield return GameWait(3f); if (Needs.Count(D.LastFish.food.id) == 0) Debug.LogError("TLC_SMOKE world: peixe não foi para a bolsa"); }
                D.Release(); if (!P.InputEnabled) Debug.LogError("TLC_SMOKE world: controle preso depois da pesca"); n++;
            }
            FishingDirector.AutoPlay = false; if (PlayerView.Third != third) PlayerView.I.Toggle();
        }

        /// <summary>The mare at rest, then ridden at every gait along the valley road: real speed, gait and a side view of each.</summary>
        static IEnumerator HorseLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var H = HorseDirector.I; DayNight.I?.SetHour(10.5f); bool third = PlayerView.Third;
            for (int i = 0; i < 60 && (H == null || H.Rig == null); i++) { yield return null; H = HorseDirector.I; }
            if (H == null || H.Rig == null || H.Motion == null) { Debug.LogError("TLC_SMOKE world: cavalo novo ausente"); yield break; }
            var t = H.Rig.transform; labCam.fieldOfView = 40f;
            void Side(string n, float ang, float dist, float up, float ty) { Vector3 c = t.position + Quaternion.Euler(0f, t.eulerAngles.y + ang, 0f) * Vector3.forward * dist; c.y = Mathf.Max(WorldMap.GroundHeight(c.x, c.z), t.position.y - 0.5f) + up; labCam.transform.position = c; labCam.transform.rotation = Quaternion.LookRotation(t.position + Vector3.up * ty - c); if (shots) Render(labCam, F(n)); }
            Vector3 by = t.position + t.right * -4f; P.Teleport(WorldMap.Ground(new Vector2(by.x, by.z)) + Vector3.up * 0.1f, t.eulerAngles.y + 90f); yield return GameWait(2f);
            Side("60_cavalo_parado", 70f, 5.4f, 1.5f, 1.15f); Side("61_cavalo_rosto", 24f, 3.1f, 1.8f, 1.6f);
            // an open stretch: north of the farm, on the grass
            if (!PlayerView.Third) PlayerView.I.Toggle();
            H.Mount(); yield return GameWait(0.5f); Side("62_montando", -110f, 5f, 1.6f, 1.3f); yield return GameWait(1.2f);
            if (!P.Mounted || HorseDirector.MountT < 1f) Debug.LogError("TLC_SMOKE world: montaria não completou t=" + HorseDirector.MountT);
            if (!TestStretch(out Vector2 open, out Vector2 dir)) { Debug.LogError("TLC_SMOKE world: sem trecho de estrada"); yield break; }
            H.Face(Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg); P.Teleport(WorldMap.Ground(open) + Vector3.up * 0.1f, Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg); yield return GameWait(0.6f);
            Side("63_montada", 65f, 5.6f, 1.6f, 1.35f);
            foreach (var g in new (string n, bool walk, bool sprint, float secs, float min, float max, int gait)[] { ("passo", true, false, 3f, 1f, 2f, 1), ("trote", false, false, 1.3f, 2.4f, 6f, 2), ("galope", false, false, 3f, 6f, 9f, 3), ("disparada", false, true, 3f, 10f, 14.5f, 3) })
            {
                H.WalkPace = g.walk; GameInput.DebugSprint = g.sprint; GameInput.DebugMove = new Vector2(0f, 1f); yield return GameWait(g.secs);
                float v = H.Motion.speed; Debug.Log("TLC_SMOKE world cavalo " + g.n + " v=" + v.ToString("F1") + " m/s andadura=" + H.Motion.Gait);
                if (v < g.min || v > g.max) Debug.LogError("TLC_SMOKE world: " + g.n + " com velocidade " + v.ToString("F1"));
                Side("64_" + g.n, 82f, 6.2f, 1.3f, 1.15f);
            }
            if (shots) Capture(F("65_montada_terceira_pessoa"));
            GameInput.DebugMove = new Vector2(1f, 1f); yield return GameWait(0.8f); Side("66_curva", 30f, 6f, 1.6f, 1.2f);
            GameInput.DebugMove = new Vector2(0f, 1f); PlayerView.I.Toggle(); yield return GameWait(0.8f); P.SetPitch(12f); yield return GameWait(0.3f); if (shots) Capture(F("67_montada_primeira_pessoa")); P.SetPitch(0f);
            GameInput.DebugSprint = false; GameInput.DebugMove = new Vector2(0f, -1f); yield return GameWait(2.4f); GameInput.DebugMove = Vector2.zero; yield return GameWait(1f);
            Debug.Log("TLC_SMOKE world cavalo freada v=" + H.Motion.speed.ToString("F1"));
            PlayerView.I.Toggle(); H.Motion.Rear(); yield return GameWait(1.1f); Side("68_empinando", 75f, 7f, 1.4f, 1.6f); yield return GameWait(2f);
            H.Dismount(); yield return GameWait(1.6f); if (P.Mounted) Debug.LogError("TLC_SMOKE world: não desmontou"); Side("69_desmontada", -60f, 6f, 1.6f, 1.2f);
            GameInput.DebugMove = null; if (PlayerView.Third != third) PlayerView.I.Toggle(); yield return GameWait(0.3f);
        }

        static IEnumerator TorchLab(PlayerController P, Func<string, string> F, bool shots)
        {
            DayNight.I?.SetHour(22.5f); bool third = PlayerView.Third; P.Weapons?.HolsterNow();
            var spots = new (string n, Vector2 at, float yaw, float pitch)[] { ("campo", new Vector2(-60f, 205f), 10f, 4f), ("rua", new Vector2(-52f, 0f), 90f, 5f), ("floresta", new Vector2(-75f, 235f), -20f, 0f) };
            foreach (var s in spots)
            {
                P.Teleport(WorldMap.Ground(s.at) + Vector3.up * 0.1f, s.yaw); P.SetPitch(s.pitch);
                if (P.FlashlightOn) P.ToggleFlashlight(); yield return Wait(1f);
                if (shots) Capture(F("50_lanterna_" + s.n + "_apagada"));
                P.ToggleFlashlight(); yield return Wait(1.2f);
                if (FlashBeam.Length <= 0.5f) Debug.LogError("TLC_SMOKE world: lanterna sem feixe em " + s.n); else Debug.Log("TLC_SMOKE world lanterna " + s.n + " feixe=" + FlashBeam.Length.ToString("F1") + " intensidade=" + P.flashlight.intensity.ToString("F0"));
                if (shots) Capture(F("51_lanterna_" + s.n));
            }
            P.Weapons?.Equip(0); yield return Wait(1.6f); if (shots) Capture(F("52_lanterna_pistola")); P.Weapons?.HolsterNow(); yield return Wait(0.3f);
            if (!PlayerView.Third) PlayerView.I.Toggle(); yield return Wait(1.4f); if (shots) Capture(F("53_lanterna_terceira_pessoa"));
            if (PlayerView.Third != third) PlayerView.I.Toggle(); if (P.FlashlightOn) P.ToggleFlashlight(); P.SetPitch(0f); yield return Wait(0.3f);
        }
    }
}
