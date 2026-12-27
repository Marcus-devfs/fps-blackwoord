using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace TheLastCounty
{
    /// <summary>
    /// World lab, 1.0 parts: "casas" (no building has the ground above its floor), "cabana" (Silas Crane's cabin photographed and walked
    /// into) and "sombras" (how much a still picture changes from one frame to the next, measured in the pixels).
    /// </summary>
    public partial class SmokeTest
    {
        /// <summary>The terrain under every floor and porch, on a half-metre grid: above the boards it comes up into the room.</summary>
        static void FloorAudit()
        {
            int bad = 0, n = 0;
            foreach (var b in BuildingBuilder.Built)
            {
                var s = b.Key; var r = b.Value.root; float top = -99f, low = 99f; Vector3 at = Vector3.zero; n++;
                for (float x = -s.w * 0.5f; x <= s.w * 0.5f + 0.01f; x += 0.5f) for (float z = -s.d * 0.5f - (s.porch ? s.porchDepth : 0f); z <= s.d * 0.5f + 0.01f; z += 0.5f)
                    {
                        Vector3 p = r.TransformPoint(new Vector3(x, 0f, z)); float dy = WorldMap.GroundHeight(p.x, p.z) - p.y; if (dy > top) { top = dy; at = new Vector3(x, 0f, z); } low = Mathf.Min(low, dy);
                    }
                bool over = top > 0.01f, air = low < -1.9f;   // the closed foundation reaches further down than this
                if (over || air) { bad++; Debug.LogError("TLC_SMOKE piso " + s.name + " " + s.pos + ": terreno de " + low.ToString("0.00") + " a " + top.ToString("0.00") + " m do piso, em " + at); }
            }
            // and nobody can stand on a roof: the mission's men are placed at the nearest walkable spot
            int roofs = 0; if (EnemyBase.NavReady) foreach (var b in BuildingBuilder.Built)
                {
                    var s = b.Key; var r = b.Value.root;
                    foreach (var o in new[] { Vector2.zero, new Vector2(0.35f, 0.3f), new Vector2(-0.35f, 0.3f), new Vector2(0.35f, -0.3f), new Vector2(-0.35f, -0.3f) })
                    {
                        Vector3 p = r.TransformPoint(new Vector3(o.x * s.w, s.h + s.upper + 0.4f, o.y * s.d)); if (!UnityEngine.AI.NavMesh.SamplePosition(p, out var h, 1.2f, UnityEngine.AI.NavMesh.AllAreas)) continue;
                        roofs++; Debug.LogError("TLC_SMOKE telhado " + s.name + " " + s.pos + ": dá para andar em cima, a " + (h.position.y - r.position.y).ToString("0.0") + " m"); break;
                    }
                }
            Vector2 gs = WorldMap.GasStation; int men = 0; foreach (var q in new[] { new Vector2(-17f, 1f), new Vector2(-14f, 8f), new Vector2(22f, -6f), new Vector2(-9f, 10f), new Vector2(8f, 11f) })
                if (EnemyBase.NavReady && EnemyBase.GroundSpot(WorldMap.Ground(gs + q, 0.1f), 8f, out var g)) { float up = g.position.y - WorldMap.GroundHeight(g.position.x, g.position.z); if (up > 1f) Debug.LogError("TLC_SMOKE posto: capanga a " + up.ToString("0.0") + " m do chão"); else men++; }
            Debug.Log("TLC_SMOKE telhado pisáveis=" + roofs + " pontos do posto no chão=" + men + " de 5");
            Debug.Log("TLC_SMOKE piso construções=" + n + " com terreno no piso=" + bad);
        }

        /// <summary>Walks the player's own body from in front of the steps through the door to the middle of the room.</summary>
        static IEnumerator WalkIn(PlayerController P, BuildingSpec s, Transform r, float doorX)
        {
            var cc = P.GetComponent<CharacterController>();
            foreach (var d in FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None)) if ((d.transform.position - r.TransformPoint(new Vector3(doorX, 1f, -s.d * 0.5f))).sqrMagnitude < 4f && !d.isOpen) d.SetOpen(true);
            Vector3 from = r.TransformPoint(new Vector3(doorX, 0f, -s.d * 0.5f - (s.porch ? s.porchDepth : 0f) - 3f)); from.y = WorldMap.GroundHeight(from.x, from.z) + 0.1f;
            P.Teleport(from, r.eulerAngles.y); yield return GameWait(1.2f);
            Vector3[] way = { r.TransformPoint(new Vector3(doorX, 0f, -s.d * 0.5f - 0.6f)), r.TransformPoint(new Vector3(doorX, 0f, -s.d * 0.5f + 1.6f)), r.TransformPoint(new Vector3(0f, 0f, 0.4f)) };
            foreach (var w in way) for (int i = 0; i < 260 && Flat(w - P.transform.position).magnitude > 0.3f; i++) { cc.Move(Flat(w - P.transform.position).normalized * 0.05f + Vector3.down * 0.06f); if (i % 8 == 0) yield return null; }
            Vector3 l = r.InverseTransformPoint(P.transform.position); bool ok = Mathf.Abs(l.y) < 0.2f && l.z > -s.d * 0.5f + 1f;
            if (ok) Debug.Log("TLC_SMOKE entrar " + s.name + " ok em " + l); else Debug.LogError("TLC_SMOKE entrar " + s.name + ": parou em " + l);
        }

        /// <summary>The boards seen from where people read them, then every job done from the first stage to the pay.</summary>
        static IEnumerator JobLab(PlayerController P, string dir)
        {
            var J = JobDirector.I; if (J == null || J.Boards.Count < 3 || JobDirector.All.Count < 10) { Debug.LogError("TLC_SMOKE trabalhos incompletos"); yield break; }
            P.cam.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true;
            foreach (var b in J.Boards) { Vector3 f = b.use.transform.root == null ? Vector3.forward : -b.use.transform.parent.forward; Vector3 at = b.pos + f * 3.2f + b.use.transform.parent.right * 1.1f; at.y = WorldMap.GroundHeight(at.x, at.z) + 1.65f; P.Teleport(WorldMap.Ground(LC.V2(b.pos + f * 12f), 0.1f), 0f); yield return Shot(dir, "v1_quadro_" + b.id, at, b.pos + Vector3.up * 1.2f, 10f); Debug.Log("TLC_SMOKE trabalhos quadro " + b.id + " em " + b.pos.ToString("F0") + " ofertas=" + JobDirector.Offers(b.id).Count); }
            P.cam.enabled = true; labCam.enabled = false; labCam.tag = "Untagged"; int done = 0;
            foreach (var j in JobDirector.All)
            {
                int money = Economy.Money, n0 = JobDirector.DoneCount; if (!J.Accept(j)) { Debug.LogError("TLC_SMOKE trabalhos " + j.id + ": não aceitou"); continue; }
                for (int k = 0; k < j.stages.Length + 1 && JobDirector.Active == j; k++) { yield return null; yield return null; string r = J.LabStep(); if (r.Contains("SEM LUGAR")) Debug.LogError("TLC_SMOKE trabalhos " + j.id + ": " + r); else Debug.Log("TLC_SMOKE trabalhos " + j.id + ": " + r); }
                if (JobDirector.Active != null || JobDirector.DoneCount != n0 + 1 || Economy.Money < money + j.pay || !JobDirector.Resting(j)) { Debug.LogError("TLC_SMOKE trabalhos " + j.id + ": não terminou"); J.GiveUp(); } else done++;
            }
            // the golden marker from Blackwood to Ashford and back: every point of the way leads to the next one
            foreach (bool east in new[] { true, false })
            {
                Vector3 a = WorldMap.Ground(east ? WorldMap.Town : WorldMap.AshTown), g = WorldMap.Ground(east ? WorldMap.AshTown : WorldMap.Town), at = a; float way = 0f; int hops = 0; while (hops < 400 && LC.Flat(at, g) > 30f) { Vector3 n = RoadGuide.Next(at, g); float d = Mathf.Min(60f, LC.Flat(at, n)); if (d < 0.5f) break; at = Vector3.MoveTowards(at, n, d); at.y = WorldMap.GroundHeight(at.x, at.z); way += d; hops++; }
                if (LC.Flat(at, g) > 30f || way < 2500f) Debug.LogError("TLC_SMOKE guia " + (east ? "leste" : "oeste") + ": parou em " + at + " depois de " + way + " m"); else Debug.Log("TLC_SMOKE guia " + (east ? "leste" : "oeste") + " chega em " + way.ToString("0") + " m");
            }
            Debug.Log("TLC_SMOKE trabalhos feitos=" + done + " de " + JobDirector.All.Count);
            int seed0 = 0, caught = 0, all = 0; if (GameEvents.Count("condado_semente") == 0) GameEvents.Add("condado_semente", 4711); for (int d = 1; d <= 30; d++) foreach (var c in CountyLog.Of(d)) { all++; if (c.caught) caught++; if (string.IsNullOrEmpty(c.place) || c.end <= c.police) seed0++; if (d <= 3) Debug.Log("TLC_SMOKE condado dia " + d + ": " + c.Text(3)); }
            if (all < 60 || seed0 > 0) Debug.LogError("TLC_SMOKE condado: ocorrências=" + all + " com defeito=" + seed0); else Debug.Log("TLC_SMOKE condado 30 dias: ocorrências=" + all + " resolvidas=" + caught);
        }

        /// <summary>What is on the screen, interface and all.</summary>
        static IEnumerator Screenshot(string dir, string name)
        {
            for (int i = 0; i < 4; i++) yield return null; yield return new WaitForEndOfFrame(); if (string.IsNullOrEmpty(dir)) yield break;
            var tex = new Texture2D(Screen.width, Screen.height, TextureFormat.RGB24, false); tex.ReadPixels(new Rect(0, 0, Screen.width, Screen.height), 0, 0); tex.Apply(); System.IO.File.WriteAllBytes(System.IO.Path.Combine(dir, "mundo_" + name + ".png"), tex.EncodeToPNG()); Destroy(tex);
        }

        /// <summary>Every page of the menu, early in the story and in the middle of it, with text that does not run out of its box.</summary>
        static IEnumerator MenuLab(PlayerController P, string dir)
        {
            var ui = UIManager.I; var mm = MissionManager.I; P.Teleport(WorldMap.Ground(new Vector2(-46f, 0f), 0.2f), 90f); DayNight.I?.SetHour(16.5f); for (int i = 0; i < 40; i++) yield return null; string[] tabs = { "campanha", "atividades", "mapa", "mochila", "investigacao", "dicas" };
            if (mm != null && !mm.Started) mm.Begin(); yield return GameWait(0.5f); for (int i = 0; i < 200 && ui.DialogueOpen; i++) { ui.DebugAdvanceDialogue(); yield return null; }
            for (int i = 0; i < 900 && Minimap.I != null && !Minimap.I.Ready; i++) yield return null; if (Minimap.I == null || !Minimap.I.Ready) Debug.LogError("TLC_SMOKE menu: o mapa não ficou pronto");
            for (int pass = 0; pass < 2; pass++)
            {
                if (pass == 1)
                {
                    foreach (var f in Food.All) Needs.Add(f.id, Mathf.Min(2, f.max)); P.health = 58f; Needs.Satiety = 46f; Economy.Earn(183, "teste"); P.Inv.Medkits = 2;
                    foreach (var t in Tip.All) GameEvents.SetFlag("dica_" + t.id); JobDirector.I.Accept(JobDirector.All[1]); mm.missionIndex = Mathf.Min(8, mm.missions.Count - 1); mm.stepIndex = 0;
                    foreach (var c in Cases.All.Take(5)) c.status = CaseStatus.Open; foreach (var h in Discoveries.Sites.Take(3)) GameEvents.SetFlag("descoberta_" + h.id); yield return Screenshot(dir, "v1_tela_jogo");
                }
                for (int k = 0; k < tabs.Length; k++)
                {
                    ui.OpenMenu(k); yield return Screenshot(dir, "v1_menu_" + pass + "_" + tabs[k]); int texts = 0, cut = 0;
                    foreach (var t in ui.GetComponentsInChildren<UnityEngine.UI.Text>()) { if (!t.isActiveAndEnabled || t.text.Length == 0 || t.name != "T") continue; texts++; if (t.preferredHeight > t.rectTransform.rect.height + 2f) { cut++; Debug.LogWarning("TLC_SMOKE menu texto cortado: " + t.text); } }
                    if (texts < 3 && k != 2) Debug.LogError("TLC_SMOKE menu " + tabs[k] + " vazio"); else Debug.Log("TLC_SMOKE menu " + pass + " " + tabs[k] + " textos=" + texts + " cortados=" + cut);
                }
                ui.ToggleJournal(false); yield return null; yield return null; if (GameManager.I.State != GameState.Playing) Debug.LogError("TLC_SMOKE menu não devolveu o jogo: " + GameManager.I.State);
            }
            Minimap.I?.SetBig(true); yield return Screenshot(dir, "v1_mapa_m"); Minimap.I?.SetBig(false);
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        /// <summary>The barn step of "A Família Hale" as it is played: the marker stays put on the way in, the cargo answers from every side, whoever talks to Caleb first goes on, and so does a save stuck there.</summary>
        static IEnumerator BarnLab(PlayerController P, string dir)
        {
            var mm = MissionManager.I; var ui = UIManager.I; var R = WorldBuilder.I != null ? WorldBuilder.I.Refs : null;
            if (mm == null || R == null || R.barnCargo == null) { Debug.LogError("TLC_SMOKE celeiro: sem missão ou sem carga"); yield break; }
            // nobody on one side of the works is sent through the valley to a goal on the same side
            int bad = 0, n = 0; Vector3 barn = R.barnCargo.position, creek = WorldMap.Ground(WorldMap.HollowCreek), town = WorldMap.Ground(WorldMap.AshTown);
            for (float z = -390f; z <= 390f; z += 15f) for (float x = -390f; x <= 1190f; x += 15f)
            {
                if (x > 360f && x < 760f) continue; var at = new Vector3(x, 0f, z); var goals = x < 400f ? new[] { barn, WorldMap.Ground(WorldMap.Town) } : new[] { creek, town };
                foreach (var g in goals) { n++; if (LC.Flat(RoadGuide.Next(at, g), g) > 0.5f) { bad++; if (bad < 4) Debug.LogError("TLC_SMOKE celeiro guia: em " + at + " o marcador de " + g + " vai para " + RoadGuide.Next(at, g)); } }
            }
            Debug.Log("TLC_SMOKE celeiro guia: pontos=" + n + " desviados=" + bad);

            if (!mm.Started) mm.Begin(); yield return GameWait(0.5f); for (int i = 0; i < 200 && ui.DialogueOpen; i++) { ui.DebugAdvanceDialogue(); yield return null; }
            int mi = mm.missions.FindIndex(m => m.id == "m2"), si = mm.missions[mi].steps.FindIndex(s => s.text.StartsWith("Examine o que")); string step = mm.missions[mi].steps[si].text;
            GameEvents.SetFlag("unlocked_barn_key"); if (R.barnDoor != null) { R.barnDoor.locked = false; if (!R.barnDoor.isOpen) R.barnDoor.SetOpen(true); if (R.barnDoor.partner != null) { R.barnDoor.partner.locked = false; R.barnDoor.partner.SetOpen(true); } }
            mm.Resume(mi, si, mi); DayNight.I?.SetHour(16.8f); yield return GameWait(1.2f);
            var k = R.barnCargo.parent; float worst = 0f; Vector3 worstAt = Vector3.zero;
            foreach (var from in new[] { WorldMap.Farm + new Vector2(20f, 60f), WorldMap.Farm + new Vector2(-10f, -45f), WorldMap.Barn + new Vector2(-22f, 6f) })
                for (int i = 0; i <= 40; i++) { Vector3 at = Vector3.Lerp(WorldMap.Ground(from), barn, i / 40f); var m = mm.MarkerPos; float d = m.HasValue ? LC.Flat(RoadGuide.Next(at, m.Value), barn) : 999f; if (d > worst) { worst = d; worstAt = at; } }
            if (worst > 1f) Debug.LogError("TLC_SMOKE celeiro: o marcador sai do lugar " + worst + " m com o jogador em " + worstAt); else Debug.Log("TLC_SMOKE celeiro: marcador parado no caminho");

            ExamineSpot Seen() => P.Focus is ExamineSpot e && e.evidenceId == "barn_cargo" ? e : null;
            bool third = PlayerView.Third; Vector3[] stand = { new Vector3(0f, 0.1f, -4.6f), new Vector3(-3.0f, 0.1f, -1.2f), new Vector3(3.6f, 0.1f, -1.2f), new Vector3(0.3f, 0.1f, 2.8f), new Vector3(0.75f, 0.1f, 0.6f) }; int seen = 0, tried = 0;
            foreach (bool tp in new[] { false, true })
            {
                if (PlayerView.Third != tp) PlayerView.I.Toggle();
                for (int i = 0; i < stand.Length; i++)
                {
                    Vector3 at = k.TransformPoint(stand[i]), to = barn + Vector3.up * 0.6f - (at + Vector3.up * 1.65f); if (to.Flat().magnitude < 0.4f) to = -k.forward + Vector3.down * 0.6f;
                    P.Teleport(at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); P.SetPitch(-Mathf.Atan2(to.y, to.Flat().magnitude) * Mathf.Rad2Deg); yield return GameWait(0.7f); tried++;
                    if (Seen() != null) seen++; else Debug.LogError("TLC_SMOKE celeiro: caixas não respondem do ponto " + stand[i] + (tp ? " em terceira pessoa" : "") + ", jogador em " + k.InverseTransformPoint(P.transform.position) + " foco=" + (P.Focus != null ? P.Focus.name : "-"));
                    if (i == 0) yield return Screenshot(dir, tp ? "v1_celeiro_caixas_terceira" : "v1_celeiro_caixas");
                }
            }
            if (PlayerView.Third != third) PlayerView.I.Toggle();
            Debug.Log("TLC_SMOKE celeiro: caixas respondem em " + seen + " de " + tried);

            // Caleb first
            if (mm.CurrentStep == null || mm.CurrentStep.text != step) Debug.LogError("TLC_SMOKE celeiro: a etapa mudou sozinha para " + mm.ObjectiveText);
            R.caleb.talk.Interact(P); yield return null; for (int i = 0; i < 400 && ui.DialogueOpen; i++) { ui.DebugAdvanceDialogue(); yield return null; }
            yield return GameWait(1f); string next = mm.ObjectiveText; if (!next.StartsWith("Volte à delegacia")) Debug.LogError("TLC_SMOKE celeiro: depois do Caleb a missão ficou em " + next); else Debug.Log("TLC_SMOKE celeiro: falar com o Caleb leva a " + next);
            // a save made while stuck
            mm.Resume(mi, si, mi); yield return GameWait(1f); if (!mm.ObjectiveText.StartsWith("Volte à delegacia")) Debug.LogError("TLC_SMOKE celeiro: o save travado continua em " + mm.ObjectiveText); else Debug.Log("TLC_SMOKE celeiro: save travado se solta");
            // the cargo still counts afterwards
            { Vector3 at = k.TransformPoint(stand[0]), to = barn - at; P.Teleport(at, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg); P.SetPitch(15f); yield return GameWait(0.7f); var e = Seen(); if (e != null) e.Interact(P); if (!Cases.Has("barn_cargo")) Debug.LogError("TLC_SMOKE celeiro: a carga não virou evidência"); else Debug.Log("TLC_SMOKE celeiro: carga registrada"); }
            yield return SpotAudit(P);
        }

        /// <summary>Every "examine" of the game can be reached: from somewhere a person fits, the eye meets the spot before a wall does.</summary>
        static IEnumerator SpotAudit(PlayerController P)
        {
            int ok = 0, bad = 0; var hits = new RaycastHit[48]; int mask = Layers.ShootMask;
            foreach (var s in FindObjectsByType<ExamineSpot>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            {
                var bc = s.GetComponent<BoxCollider>(); if (bc == null) continue; Vector3 c = s.transform.TransformPoint(bc.center); if (!s.gameObject.activeInHierarchy) { Debug.Log("TLC_SMOKE examinar " + s.evidenceId + " ainda desligado"); continue; }
                P.Teleport(WorldMap.Ground(LC.V2(c) + new Vector2(6f, 6f), 0.2f), 0f); yield return GameWait(0.3f); Physics.SyncTransforms(); int good = 0, room = 0;
                for (int a = 0; a < 24; a++) foreach (float r in new[] { 0.6f, 0.9f, 1.3f, 1.8f, 2.3f })
                {
                    Vector3 q = c + Quaternion.Euler(0f, a * 15f, 0f) * Vector3.forward * r; if (!Physics.Raycast(q + Vector3.up * 0.9f, Vector3.down, out var f, 3.2f, mask, QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.CheckCapsule(f.point + Vector3.up * 0.45f, f.point + Vector3.up * 1.45f, 0.3f, mask, QueryTriggerInteraction.Ignore)) continue; room++;
                    Vector3 eye = f.point + Vector3.up * 1.65f; if (bc.bounds.Contains(eye)) { good++; continue; }
                    foreach (float up in new[] { 0f, 0.3f, -0.3f })
                    {
                        Vector3 d = (c + Vector3.up * up * bc.size.y - eye).normalized; int n = Physics.RaycastNonAlloc(eye, d, hits, 2.7f, mask, QueryTriggerInteraction.Collide); float wall = float.MaxValue, at = float.MaxValue;
                        for (int i = 0; i < n; i++) { if (hits[i].collider == bc) at = hits[i].distance; else if (!hits[i].collider.isTrigger && hits[i].collider.GetComponentInParent<Interactable>() == null) wall = Mathf.Min(wall, hits[i].distance); }
                        if (at < float.MaxValue && at <= wall + 0.05f) { good++; break; }
                    }
                }
                if (good >= 3) ok++; else { bad++; Debug.LogError("TLC_SMOKE examinar " + s.evidenceId + " quase não se alcança: " + good + " de " + room + " lugares, em " + c); }
            }
            Debug.Log("TLC_SMOKE examinar: alcançáveis=" + ok + " ruins=" + bad);
        }

        static IEnumerator CabinLab(PlayerController P, string dir)
        {
            var f = BuildingNear(WorldMap.Cabin, 6f); if (f == null) { Debug.LogError("TLC_SMOKE cabana ausente"); yield break; } var s = f.Value.Key; var r = f.Value.Value.root;
            yield return WalkIn(P, s, r, -1.5f);
            P.Teleport(WorldMap.Ground(WorldMap.Cabin + new Vector2(30f, -30f)) + Vector3.up * 0.1f, 0f); P.cam.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true;
            Vector3 L(float x, float y, float z) { var p = r.TransformPoint(new Vector3(x, y, z)); return p; }
            Vector3 Out(float x, float z, float up = 1.7f) { var p = L(x, 0f, z); p.y = WorldMap.GroundHeight(p.x, p.z) + up; return p; }
            yield return Shot(dir, "v1_cabana_frente", Out(5f, -14f), L(0f, 1.4f, -2f), 11f);
            yield return Shot(dir, "v1_cabana_lado", Out(-14f, -6f), L(0f, 1.3f, 0f), 15f);
            yield return Shot(dir, "v1_cabana_fundos", Out(9f, 12f), L(0f, 1.3f, 0f), 15f);
            yield return Shot(dir, "v1_cabana_entrada", Out(-1.5f, -9f), L(-1.5f, 1f, -4f), 11f);
            yield return Shot(dir, "v1_cabana_dentro_porta", L(-1.5f, 1.65f, -3.5f), L(0.6f, 0.9f, 3f), 11f, 74f);
            yield return Shot(dir, "v1_cabana_dentro_fundo", L(3.9f, 1.65f, 3.2f), L(-2f, 0.8f, -2.5f), 15f, 74f);
            yield return Shot(dir, "v1_cabana_dentro_noite", L(-3.9f, 1.65f, -3.3f), L(2f, 0.9f, 2.5f), 21.5f, 74f);
            Vector3 c = WorldMap.Ground(WorldMap.ClearingCamp); yield return Shot(dir, "v1_clareira_dia", WorldMap.Ground(WorldMap.ClearingCamp + new Vector2(8f, -9f)) + Vector3.up * 1.7f, c + Vector3.up * 1f, 14f);
            yield return Shot(dir, "v1_clareira_noite", WorldMap.Ground(WorldMap.ClearingCamp + new Vector2(8f, -9f)) + Vector3.up * 1.7f, c + Vector3.up * 1f, 22f);
            P.cam.enabled = true; labCam.enabled = false; labCam.tag = "Untagged";
        }

        /// <summary>Eight pictures in a row of a world that stands still: whatever changes is flicker.</summary>
        static IEnumerator Flicker(string label, float hourStep = 0f)
        {
            const int W = 800, H = 450, N = 8; var rt = new RenderTexture(W, H, 24, RenderTextureFormat.ARGB32); var tex = new Texture2D(W, H, TextureFormat.RGB24, false);
            var min = new float[W * H]; var max = new float[W * H]; var sum = new double[N]; float[] last = null; double step = 0;
            for (int i = 0; i < N; i++)
            {
                if (hourStep > 0f) { DayNight.I.hour += hourStep; DayNight.I.Apply(); }
                yield return null;
                var old = labCam.targetTexture; labCam.targetTexture = rt; labCam.Render(); labCam.targetTexture = old;
                var act = RenderTexture.active; RenderTexture.active = rt; tex.ReadPixels(new Rect(0, 0, W, H), 0, 0); RenderTexture.active = act;
                var px = tex.GetPixels32(); var now = new float[px.Length];
                for (int k = 0; k < px.Length; k++) { float v = px[k].r * 0.3f + px[k].g * 0.59f + px[k].b * 0.11f; now[k] = v; if (i == 0) min[k] = max[k] = v; else { if (v < min[k]) min[k] = v; if (v > max[k]) max[k] = v; } if (last != null) step += Mathf.Abs(v - last[k]); }
                last = now;
            }
            var range = new float[W * H]; int seen = 0, strong = 0; for (int k = 0; k < range.Length; k++) { range[k] = max[k] - min[k]; if (range[k] >= 3f) seen++; if (range[k] >= 8f) strong++; }
            Array.Sort(range);
            Debug.Log("TLC_SMOKE tremor " + label + ": média entre quadros=" + (step / (N - 1) / range.Length).ToString("0.000") + " de 255, pixels que mudam (3 ou mais)=" + (100f * seen / range.Length).ToString("0.00") + "%, fortes (8 ou mais)=" + (100f * strong / range.Length).ToString("0.00") + "%, p99=" + range[(int)(range.Length * 0.99f)].ToString("0.0"));
            Destroy(rt); Destroy(tex);
        }

        static IEnumerator ShadowLab(PlayerController P, string dir)
        {
            P.cam.enabled = false; labCam.tag = "MainCamera"; labCam.enabled = true; int q = GraphicsQuality.Level; GraphicsQuality.Apply(GraphicsQuality.Medium);
            Vector2 house = Vector2.zero; foreach (var b in BuildingBuilder.Built) if (BuildingBuilder.StyleOf(b.Key) == BuildingStyle.House && b.Key.pos.magnitude <= 140f && !b.Key.Abandoned) { house = b.Key.pos; break; }
            Vector3 G(float x, float z, float up = 1.7f) => WorldMap.Ground(new Vector2(x, z)) + Vector3.up * up;
            var views = new (string n, Func<IEnumerator> go, float h)[]
            {
                ("casa", () => Inside(dir, "v1_sombra_casa", house, 15f), 15f), ("mercearia", () => Inside(dir, "v1_sombra_mercado", WorldMap.AshMarket, 12f), 12f),
                ("delegacia", () => Inside(dir, "v1_sombra_delegacia", WorldMap.Sheriff, 10f), 10f), ("rua", () => Shot(dir, "v1_sombra_rua", G(-58f, -1f), G(10f, 1f, 2.5f), 15.5f), 15.5f),
            };
            foreach (var v in views)
            {
                Time.timeScale = 1f; yield return v.go(); for (int i = 0; i < 40; i++) yield return null; Time.timeScale = 0f; yield return null;
                yield return Flicker(v.n + " parado");
                GraphicsQuality.SetAmbientOcclusion(false); yield return Flicker(v.n + " sem oclusão"); GraphicsQuality.SetAmbientOcclusion(true);
                // the sun of 1/60 s per picture, turning on every frame (as it was) and in steps
                float hour = DayNight.I.hour, dt = 1f / 60f / DayNight.I.SecondsPerHour, st = DayNight.SunStep;
                GraphicsQuality.SetAmbientOcclusion(false);
                DayNight.SunStep = 0f; yield return Flicker(v.n + " sol contínuo", dt); DayNight.I.hour = hour;
                DayNight.SunStep = st; DayNight.I.Apply(); yield return Flicker(v.n + " sol em passos", dt); DayNight.I.hour = hour;
                GraphicsQuality.SetAmbientOcclusion(true);
            }
            // film grain as it was until 1.0, over the last interior
            Time.timeScale = 1f; yield return views[0].go(); Time.timeScale = 0f; yield return null;
            var go = new GameObject("GraoAntigo"); var vol = go.AddComponent<Volume>(); vol.isGlobal = true; vol.priority = 50; var prof = ScriptableObject.CreateInstance<VolumeProfile>(); vol.profile = prof;
            var g = prof.Add<FilmGrain>(true); g.type.Override(FilmGrainLookup.Medium1); g.intensity.Override(0.1f); yield return null; GraphicsQuality.SetAmbientOcclusion(false); yield return Flicker("casa com o grão de filme antigo"); GraphicsQuality.SetAmbientOcclusion(true); Destroy(go);
            Time.timeScale = 1f; GraphicsQuality.Apply(q); P.cam.enabled = true; labCam.enabled = false; labCam.tag = "Untagged";
        }
    }
}
