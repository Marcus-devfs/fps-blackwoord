using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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

        /// <summary>-tlcWorldParts "lanterna,interiores": only those parts of the lab (all of them without it).</summary>
        static bool Part(string name)
        {
            var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-tlcWorldParts"); if (i < 0 || i + 1 >= a.Length || a[i + 1].Length == 0) return true;
            foreach (var p in a[i + 1].Split(',')) if (string.Equals(p.Trim(), name, StringComparison.OrdinalIgnoreCase)) return true; return false;
        }

        /// <summary>Only when it was asked for by name (the trailer takes hours: never part of "all of them").</summary>
        static bool AskedPart(string name) { var a = Environment.GetCommandLineArgs(); int i = Array.IndexOf(a, "-tlcWorldParts"); return i >= 0 && i + 1 < a.Length && a[i + 1].Length > 0 && Part(name); }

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
            int hn = 0; Vector2 firstHouse = Vector2.zero;
            if (Part("blackwood"))
            {
            yield return Shot(dir, "01_blackwood_rua_manha", G(-58f, -1f), G(10f, 1f, 2.5f), 9.5f);
            yield return Shot(dir, "02_blackwood_leste", G(48f, 1f), G(-10f, 0f, 2.5f), 14f);
            yield return Outside(dir, "03_delegacia", WorldMap.Sheriff, 10f);
            yield return Outside(dir, "04_bar", WorldMap.Bar, 16.5f, -0.5f);
            yield return Outside(dir, "05_igreja", WorldMap.Church, 9f, 0.7f, 1.5f);
            foreach (var b in BuildingBuilder.Built)
            {
                if (hn >= 3 || BuildingBuilder.StyleOf(b.Key) != BuildingStyle.House || b.Key.pos.magnitude > 140f || b.Key.Abandoned) continue;
                if (hn == 0) firstHouse = b.Key.pos;
                hn++; yield return Outside(dir, "06_casa_" + hn, b.Key.pos, 11f + hn * 1.5f, hn % 2 == 0 ? -0.6f : 0.6f);
            }
            yield return Shot(dir, "07_blackwood_entardecer", G(-58f, 2f), G(10f, -1f, 3f), 18.1f);
            yield return Shot(dir, "08_blackwood_noite", G(-50f, 2f), G(10f, -2f, 2f), 22f);
            }
            else foreach (var b in BuildingBuilder.Built) if (firstHouse == Vector2.zero && BuildingBuilder.StyleOf(b.Key) == BuildingStyle.House && b.Key.pos.magnitude <= 140f && !b.Key.Abandoned) firstHouse = b.Key.pos;
            // ---- Ashford
            if (Part("ashford"))
            {
            yield return Shot(dir, "10_ashford_rua", G(846f, 20.5f), G(930f, 22f, 3.5f), 11f);
            yield return Shot(dir, "11_ashford_leste", G(965f, 21f), G(890f, 22f, 4f), 15.5f);
            yield return Outside(dir, "12_mercado", WorldMap.AshMarket, 10f);
            yield return Outside(dir, "13_copper_kettle", WorldMap.AshDiner, 17.6f, -0.5f);
            yield return Shot(dir, "14_ashford_noite", G(850f, 21f), G(930f, 22f, 3f), 21.5f);
            yield return Outside(dir, "15_casa_ashford", WorldMap.ReedHouse, 13f);
            }
            // ---- country
            if (Part("campo"))
            {
            yield return Outside(dir, "20_fazenda_casa", WorldMap.Farmhouse, 9.5f);
            yield return Outside(dir, "21_celeiro", WorldMap.Barn, 10.5f, 0.6f, 1.3f);
            yield return Outside(dir, "22_motel", WorldMap.Motel, 17f, 0.4f, 0.8f);
            yield return Outside(dir, "23_posto", WorldMap.GasStation, 15f, -0.7f, 1.6f);
            yield return Shot(dir, "24_lago", G(WorldMap.Lake.x - 2f, WorldMap.Lake.y - 52f, 2.2f), new Vector3(WorldMap.Lake.x, WorldMap.LakeWaterLevel, WorldMap.Lake.y), 8f);
            yield return Shot(dir, "25_floresta", G(-75f, 235f), G(-95f, 290f, 4f), 12f);
            yield return Shot(dir, "26_estrada", G(300f, 21f), G(360f, 24f, 2f), 13f);
            var vale = new List<Vector2>(); foreach (var b in BuildingBuilder.Built) if (b.Key.pos.y < -450f && !b.Key.Abandoned) vale.Add(b.Key.pos);
            for (int i = 0; i < Mathf.Min(4, vale.Count); i++) yield return Outside(dir, "27_vale_" + i, vale[i * vale.Count / 4], 10f + i * 2f, i % 2 == 0 ? 0.6f : -0.6f);

            }
            // ---- interiors
            if (Part("interiores"))
            {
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

            }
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
            if (Part("casas")) FloorAudit();
            if (Part("cabana")) yield return CabinLab(P, dir);
            if (Part("sombras")) yield return ShadowLab(P, dir);
            if (Part("trabalhos")) yield return JobLab(P, dir);
            if (Part("celeiro")) yield return BarnLab(P, dir);
            if (Part("combate")) yield return CombatLab(P, dir);
            if (Part("menu")) yield return MenuLab(P, dir);
            if (Part("lanterna")) yield return TorchLab(P, F, shots);
            if (Part("cavalo")) yield return HorseLab(P, F, shots);
            if (Part("pesca")) yield return FishingLab(P, F, shots);
            if (Part("fazenda")) yield return FarmLab(P, F, shots);
            if (Part("atividades")) yield return ActivityLab(P, F, shots);
            if (Part("ocorrencias")) yield return IncidentLab(P, F, shots);
            if (Part("estrada")) yield return EastEndLab(P, F, shots);
            if (Part("transito")) yield return TrafficLab(P, F, shots);
            if (Part("assaltos")) yield return HoldupLab(P, F, shots);
            if (Part("desempenho")) yield return PerfLab(P, F, shots);
            if (new[] { "trailer", "trailer_rostos", "trailer_noite", "trailer_ashford", "trailer_campo" }.Any(AskedPart)) yield return TrailerLab(P, dir, AskedPart("prova"));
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
                DayNight.I?.SetHour(n == 2 ? 9f : 17f); bool tp = n == 1; if (PlayerView.Third != tp) PlayerView.I.Toggle(); P.Teleport(s.stand + Vector3.up * 0.1f, s.yaw); yield return GameWait(1.5f);
                if (n == 0) { labCam.fieldOfView = 60f; }
                int had = D.Caught; FishingDirector.AutoPlay = true; if (!D.Begin(s, 0)) { Debug.LogError("TLC_SMOKE world: não deu para pescar em " + s.name); continue; }
                { var ln = GameObject.Find("LinhaDePesca")?.GetComponent<LineRenderer>(); if (ln == null || ln.enabled) Debug.LogError("TLC_SMOKE world: linha de pesca aparece antes do arremesso em " + s.name); yield return null; if (shots) Capture(F("69_pesca_pronta_" + n)); }
                bool wait = false, fight = false; float end = Time.realtimeSinceStartup + 420f, until = Time.time + 150f;
                while (D.Caught == had && FishingDirector.Active && Time.time < until && Time.realtimeSinceStartup < end)
                {
                    if (D.State == FishingDirector.St.Wait && !wait) { wait = true; yield return GameWait(0.8f); DayNight.I?.SetHour(n == 2 ? 9f : 17f); yield return null; if (shots) Capture(F("70_pesca_espera_" + n)); }
                    if (D.State == FishingDirector.St.Fight && !fight) { fight = true; yield return GameWait(1.2f); DayNight.I?.SetHour(n == 2 ? 9f : 17f); yield return null; if (shots) Capture(F("71_pesca_briga_" + n)); }
                    yield return null;
                }
                if (D.Caught == had) Debug.LogError("TLC_SMOKE world: ninguém fisgado em " + s.name + " estado=" + D.State + " depois de " + (150f - until + Time.time).ToString("0") + " s de jogo, peixe a " + D.Distance.ToString("0") + " m");
                else { yield return GameWait(1.5f); DayNight.I?.SetHour(n == 2 ? 9f : 17f); yield return null; if (shots) Capture(F("72_pesca_peixe_" + n)); Debug.Log("TLC_SMOKE world pesca " + s.name + ": " + D.LastFish.name + " " + D.LastKg.ToString("F2") + " kg"); yield return GameWait(3f); if (Needs.Count(D.LastFish.food.id) == 0) Debug.LogError("TLC_SMOKE world: peixe não foi para a bolsa"); }
                D.Release(); if (!P.InputEnabled) Debug.LogError("TLC_SMOKE world: controle preso depois da pesca"); n++;
            }
            FishingDirector.AutoPlay = false; if (PlayerView.Third != third) PlayerView.I.Toggle();
        }

        /// <summary>Photograph from a point around a subject, from the lab camera.</summary>
        static void Around(string file, bool shots, Vector3 at, float yaw, float dist, float up, float ty, float fov = 45f)
        {
            if (!shots) return; Vector3 dir = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward, eye = at + Vector3.up * ty; for (int i = 0; i < 12; i++) { Vector3 d = Quaternion.Euler(0f, yaw + ((i + 1) / 2) * (i % 2 == 0 ? 28f : -28f), 0f) * Vector3.forward; if (!Physics.SphereCast(eye, 0.15f, d, out _, dist, LC.SightMask, QueryTriggerInteraction.Ignore)) { dir = d; break; } }
            Vector3 c = at + dir * dist; c.y = Mathf.Max(WorldMap.GroundHeight(c.x, c.z), at.y - 0.4f) + up; labCam.fieldOfView = fov; labCam.transform.position = c; labCam.transform.rotation = Quaternion.LookRotation(eye - c); Render(labCam, file);
        }

        /// <summary>Etapa 2 fauna: the herd and the yard of a farm, hens that come for corn, a flock of crows put to flight.</summary>
        static IEnumerator FarmLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var D = FarmDirector.I; if (D == null) { Debug.LogError("TLC_SMOKE world: vida das fazendas ausente"); yield break; } FarmDirector.AllowInSmoke = true; HumanAnimator.LabLive = true; DayNight.I?.SetHour(9f);
            foreach (var id in new[] { "vacas_miller", "galinhas_dawson" })
            {
                var y = D.Yards.Find(q => q.id == id); if (y == null) { Debug.LogError("TLC_SMOKE world: sem " + id); continue; } bool cows = y.kind == CritterKind.Cow; P.Teleport(WorldMap.Ground(y.c + new Vector2(78f, 3f)) + Vector3.up * 0.1f, 90f);   // they appear out of sight, as in the game
                for (int i = 0; i < 40 && y.alive.Count < y.n; i++) yield return GameWait(0.5f); int n = y.alive.Count; Debug.Log("TLC_SMOKE world fazenda " + id + ": " + n + "/" + y.n); if (n < y.n - 1) { Debug.LogError("TLC_SMOKE world: " + id + " só com " + n + " de " + y.n); if (n == 0) continue; }
                P.Teleport(WorldMap.Ground(y.c + new Vector2(cows ? 20f : 10f, 3f)) + Vector3.up * 0.1f, 270f); yield return GameWait(4f); foreach (var c in y.alive) { float dy = c.transform.position.y - WorldMap.GroundHeight(c.transform.position.x, c.transform.position.z); if (Mathf.Abs(dy) > 0.15f) Debug.LogError("TLC_SMOKE world: animal fora do chão " + dy); }
                var a = y.alive[0]; if (cows) { Around(F("80_vacas_pasto"), shots, a.transform.position, a.transform.eulerAngles.y + 75f, 7.5f, 1.7f, 0.9f, 60f); Around(F("81_vaca_perto"), shots, a.transform.position, a.transform.eulerAngles.y + 40f, 3.8f, 1.5f, 0.95f); }
                else { D.feed = a.transform.position; D.feedUntil = Time.time + 12f; yield return GameWait(4f); Around(F("82_galinhas"), shots, a.transform.position, 200f, 3.2f, 1.2f, 0.2f, 50f); }
            }
            if (!D.Flock(P.transform.position, 14f, 30f, 6, true)) Debug.LogError("TLC_SMOKE world: bando de corvos não pôde pousar");
            else
            {
                yield return GameWait(1.5f); var c = D.Crows[0]; Around(F("83_corvos_chao"), shots, c.transform.position, 120f, 4f, 1.1f, 0.2f, 50f); c.TakeOff(P.transform.position); foreach (var o in D.Crows) if (!o.Flying) o.TakeOff(P.transform.position); yield return GameWait(0.9f); Around(F("84_corvos_voo"), shots, c.transform.position, 120f, 6f, -1.2f, 0f, 60f);
                yield return GameWait(6f); int up = 0; foreach (var o in D.Crows) if (o != null && o.transform.position.y - WorldMap.GroundHeight(o.transform.position.x, o.transform.position.z) > 4f) up++; Debug.Log("TLC_SMOKE world corvos no ar: " + up + "/" + D.Crows.Count); if (up < D.Crows.Count / 2) Debug.LogError("TLC_SMOKE world: corvos não levantaram voo");
            }
            FarmDirector.AllowInSmoke = false; HumanAnimator.LabLive = false;
        }

        /// <summary>Etapa 2 activities: each daily scene set up at its hour and photographed; then the residents at their work.</summary>
        static IEnumerator ActivityLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var D = ActivityDirector.I; if (D == null || D.Scenes.Count < 20) { Debug.LogError("TLC_SMOKE world: atividades ausentes"); yield break; } ActivityDirector.AllowInSmoke = true; HumanAnimator.LabLive = true; int ok = 0, n = 0; var missing = new List<string>();
            foreach (var s in D.Scenes)
            {
                DayNight.I?.SetHour((s.from + Mathf.Min(s.until, 23.8f)) * 0.5f); Vector2 off = s.face.HasValue ? (s.face.Value - s.at).normalized * 11f : new Vector2(9f, 5f); P.Teleport(WorldMap.Ground(s.at + off, 0.2f), 0f); for (int i = 0; i < 40 && !s.On && !s.bad; i++) yield return GameWait(0.25f);
                // eleven metres towards the window or the garage is inside the building, and nobody starts a street scene for someone indoors
                if (!s.On && !s.bad) { Debug.Log("TLC_SMOKE world atividade " + s.id + " dentro=" + P.IsIndoors + " ativas=" + D.Active); P.Teleport(WorldMap.Ground(s.at - off, 0.2f), 0f); for (int i = 0; i < 40 && !s.On && !s.bad; i++) yield return GameWait(0.25f); }
                if (!s.On) { missing.Add(s.id + (s.bad ? "(sem lugar)" : LC.CampaignBusy(P.transform.position, 14f) ? "(campanha)" : "(não apareceu)")); n++; continue; }
                yield return GameWait(s.kind == WorkKind.Carry ? 3.2f : s.kind == WorkKind.Drink ? 1.4f : 2.6f); ok++; float dy = s.a.transform.position.y - WorldMap.GroundHeight(s.a.transform.position.x, s.a.transform.position.z); Debug.Log("TLC_SMOKE world atividade " + s.id + " " + s.kind + " em " + s.a.transform.position.ToString("F1") + " dy=" + dy.ToString("F2") + (s.a.human != null && s.a.human.scared ? " assustado" : ""));
                yield return new WaitForEndOfFrame();   // bodies are skinned once a frame, after LateUpdate: earlier than that the photograph shows last frame's body with this frame's tool
                Around(F("85_ativ_" + n.ToString("00") + "_" + s.id), shots, s.chat ? s.pos : s.a.transform.position, s.a.transform.eulerAngles.y + (s.chat ? 90f : s.kind == WorkKind.Wash ? 125f : s.kind == WorkKind.Wrench ? 70f : 42f), 3.4f, 1.55f, 1.0f, 48f); n++; D.End(s);
            }
            Debug.Log("TLC_SMOKE world atividades montadas=" + ok + "/" + D.Scenes.Count + (missing.Count > 0 ? " faltam: " + string.Join(", ", missing) : "")); if (ok < D.Scenes.Count - 4) Debug.LogError("TLC_SMOKE world: só " + ok + " atividades montadas de " + D.Scenes.Count);
            ActivityDirector.AllowInSmoke = false; DayNight.I?.SetHour(12.5f); yield return GameWait(2f); int busy = 0;
            foreach (var id in new[] { "hector_ruiz", "carol_brennan", "roy_tanner" })
            {
                var a = LifeDirector.I?.ActorOf(id); if (a == null) continue; P.Teleport(WorldMap.Ground(LC.V2(a.npc.transform.position) + new Vector2(6f, 4f), 0.2f), 0f); yield return GameWait(4f); var m = a.npc.GetComponent<WorkMotion>(); Debug.Log("TLC_SMOKE world morador " + id + " " + a.st.activity + " " + (m != null ? m.kind.ToString() : "-")); if (m != null && m.kind != WorkKind.None) busy++; if (a.Visible) Around(F("86_morador_" + id), shots, a.npc.transform.position, a.npc.transform.eulerAngles.y + 40f, 3.4f, 1.55f, 1f, 48f);
            }
            Debug.Log("TLC_SMOKE world moradores ocupados=" + busy); HumanAnimator.LabLive = false;
        }

        /// <summary>A semi waiting at the east end of the valley route leaves the right lane free: the truck drives past it without a scratch.</summary>
        static IEnumerator EastEndLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var rl = RuralLife.I; var truck = Vehicle.PlayerTruck; var r9 = WorldMap.Roads[0];
            if (rl == null || truck == null) { Debug.LogError("TLC_SMOKE world: estrada sem tráfego ou sem caminhonete"); yield break; }
            DayNight.I?.SetHour(11f);
            Vector2 Lane(float x) { WorldMap.DistanceToRoad(new Vector2(x, 28f), r9, out Vector2 a); WorldMap.DistanceToRoad(new Vector2(x + 3f, 28f), r9, out Vector2 b); Vector2 d = (b - a).normalized; return a + new Vector2(d.y, -d.x) * 2f; }
            foreach (var type in new[] { "Semi", "BoxTruck", "Car" })
            {
                truck.SetState(100f, 100f); Vector2 s = Lane(694f), s2 = Lane(702f); truck.PlaceAt(new Vector3(s.x, WorldMap.RoadSurface(s.x, s.y) + 0.6f, s.y), Mathf.Atan2(s2.x - s.x, s2.y - s.y) * Mathf.Rad2Deg);
                Physics.SyncTransforms(); yield return Wait(0.6f); truck.Enter(P); yield return null; Vehicle.DebugDrive = Vector2.zero;
                labCam.fieldOfView = 60f; labCam.transform.position = WorldMap.Ground(new Vector2(726f, 31f), 3.2f); labCam.transform.LookAt(WorldMap.Ground(new Vector2(750f, 21f), 1.2f));
                var r = rl.SendToEastEnd(type); if (r == null) { Debug.Log("TLC_SMOKE world estrada " + type + " fora da rua agora"); truck.Exit(); continue; }
                float t = 0f; while (t < 40f && !rl.WaitsAtEastEnd(r)) { t += Time.deltaTime; yield return null; }
                bool parked = rl.WaitsAtEastEnd(r); yield return GameWait(1.5f);
                // the nearest its body comes to the middle of the truck's lane
                float gap = float.MaxValue;
                foreach (var c in r.go.GetComponentsInChildren<Collider>()) if (!c.isTrigger && c.enabled) for (float x = 730f; x < 764f; x += 0.5f) { Vector2 l = Lane(x); Vector3 q = new Vector3(l.x, WorldMap.RoadSurface(l.x, l.y) + 1.3f, l.y), n = c.bounds.Contains(q) || !(c is MeshCollider m) || m.convex ? c.ClosestPoint(q) : c.bounds.ClosestPoint(q); gap = Mathf.Min(gap, new Vector2(n.x - q.x, n.z - q.z).magnitude); }
                if (shots) Render(labCam, F("88_acostamento_" + type.ToLowerInvariant()));
                float td = 0f; bool past = false;
                while (td < 40f && !past)
                {
                    td += Time.deltaTime; Vector3 tp = truck.transform.position; Vector2 aim = Lane(tp.x + 9f);
                    float err = Vector3.SignedAngle(Vector3.ProjectOnPlane(truck.transform.forward, Vector3.up), new Vector3(aim.x - tp.x, 0f, aim.y - tp.z), Vector3.up);
                    Vehicle.DebugDrive = new Vector2(Mathf.Clamp(err / 25f, -1f, 1f), truck.SpeedKmh > 34f ? -0.3f : truck.SpeedKmh > 30f ? 0f : 1f); past = tp.x > 768f; yield return null;
                }
                Debug.Log("TLC_SMOKE world estrada " + type + " no acostamento=" + parked + " folga=" + gap.ToString("0.00") + "m passou=" + past + " em " + td.ToString("0.0") + "s dano=" + (100f - truck.Condition).ToString("0.0") + "% yaw=" + r.yaw.ToString("0") + " pos=" + r.go.transform.position.ToString("0.0"));
                if (!parked) Debug.LogError("TLC_SMOKE world: " + type + " não chegou ao acostamento do fim leste");
                if (!past || truck.Condition < 99.5f) Debug.LogError("TLC_SMOKE world: " + type + " no fim leste atrapalha a pista (passou=" + past + ")");
                Vehicle.DebugDrive = new Vector2(0f, -0.6f); for (float b = 0f; b < 6f && truck.SpeedKmh > 3f; b += Time.deltaTime) yield return null;
                Vehicle.DebugDrive = null; truck.Exit(); yield return Wait(0.5f);
            }
        }

        /// <summary>Etapa 2 street incidents: each kind staged in Blackwood, photographed and cleaned up.</summary>
        static IEnumerator IncidentLab(PlayerController P, Func<string, string> F, bool shots)
        {
            var D = StreetIncidents.I; if (D == null) { Debug.LogError("TLC_SMOKE world: ocorrências de rua ausentes"); yield break; } int n = 0; HumanAnimator.LabLive = true;
            foreach (StreetIncidents.Kind k in Enum.GetValues(typeof(StreetIncidents.Kind)))
            {
                DayNight.I?.SetHour(k == StreetIncidents.Kind.MexendoEmCarro ? 21.5f : 14f); P.Teleport(WorldMap.Ground(new Vector2(0f, 0f), 0.2f), 90f); yield return GameWait(0.4f); if (D.Current != null) D.End(); if (!D.Stage(k)) { Debug.LogError("TLC_SMOKE world: ocorrência de rua não montada: " + k); continue; }
                yield return GameWait(1.6f); var r = D.Current; if (r == null) { Debug.LogError("TLC_SMOKE world: ocorrência de rua sumiu: " + k); continue; } Vector3 at = r.a != null ? r.a.transform.position : r.cow != null ? r.cow.transform.position : r.pos; Around(F("87_rua_" + k), shots, at, r.a != null ? r.a.transform.eulerAngles.y + 50f : 160f, k == StreetIncidents.Kind.Carteira ? 1.6f : 5f, 1.6f, k == StreetIncidents.Kind.Carteira ? 0.05f : 1f, 52f); D.End(); n++; if (D.Current != null) Debug.LogError("TLC_SMOKE world: ocorrência de rua não terminou");
            }
            Debug.Log("TLC_SMOKE world ocorrências de rua=" + n); HumanAnimator.LabLive = false;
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
                for (int i = 0; i < 12; i++) yield return null; FlashBeam.Refresh(); if (shots) Capture(F("51_lanterna_" + s.n));
            }
            P.Weapons?.Equip(0); yield return Wait(1.6f); for (int i = 0; i < 12; i++) yield return null; FlashBeam.Refresh(); if (shots) Capture(F("52_lanterna_pistola")); P.Weapons?.HolsterNow(); yield return Wait(0.3f);
            if (!PlayerView.Third) PlayerView.I.Toggle(); yield return Wait(1.4f); for (int i = 0; i < 12; i++) yield return null; FlashBeam.Refresh(); if (shots) Capture(F("53_lanterna_terceira_pessoa"));
            if (PlayerView.Third != third) PlayerView.I.Toggle(); if (P.FlashlightOn) P.ToggleFlashlight(); P.SetPitch(0f); yield return Wait(0.3f);
        }
    }
}
