using System.Collections;
using System.Text.RegularExpressions;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Fase 3, M1 (Vila da Encruzilhada): the registries, Irene Haskell's routine walked in full (out of the house,
    /// along the valley road, into the diner, and back home), the diner counter (closed / open), buying food, eating
    /// it, and saving / loading, including a save from before hunger existed. Saves go to the smoke test's scratch
    /// folder only. Everything the check changes (clock, money, hunger, bag) is put back at the end.
    /// </summary>
    public partial class SmokeTest
    {
        static void LifeFail(string msg) => Debug.LogError("TLC_SMOKE life " + msg);

        static IEnumerator LifeCheck(string shots)
        {
            var P = PlayerController.I; var dn = DayNight.I; var ld = LifeDirector.I;
            if (P == null || dn == null) yield break;
            if (ld == null) { LifeFail("LifeDirector não foi criado no boot"); yield break; }
            if (SaveSystem.Folder == Application.persistentDataPath) { LifeFail("pasta de saves não é a de rascunho; teste não executado"); yield break; }
            float h0 = dn.hour; int day0 = dn.day; int money0 = Economy.Money;

            // ---- 1. registries
            var irene = People.Get("irene_haskell");
            int prot = 0, protWithRoutine = 0;
            foreach (var p in People.All) if (p.storyProtected) { prot++; if (!string.IsNullOrEmpty(p.routine)) protWithRoutine++; }
            if (irene == null || irene.model != "vale_cook" || irene.storyProtected || irene.home != "casa_haskell" || irene.work != Shops.DinerId)
                LifeFail("cadastro da Irene Haskell incorreto");
            if (!CharacterModels.Has("vale_cook")) LifeFail("modelo vale_cook não encontrado em Resources");
            if (prot < 20 || protWithRoutine > 0) LifeFail("personagens protegidos: " + prot + " (com rotina: " + protWithRoutine + ")");
            var diner = Places.Get(Shops.DinerId); var home = Places.Get("casa_haskell");
            if (diner == null || home == null || !diner.resolved || !home.resolved) { LifeFail("locais não resolvidos no mapa"); yield break; }
            var a = ld.ActorOf("irene_haskell");
            if (a == null) { LifeFail("Irene sem ator no LifeDirector"); yield break; }
            if (a.npc.human == null) LifeFail("Irene sem corpo MakeHuman (modelo não carregou)");
            float len = Places.Length(a.toWork), back = Places.Length(a.toHome);
            Debug.Log("TLC_SMOKE life people=" + People.Count + " protected=" + prot + " actors=" + ld.Actors.Count + " route=" + len.ToString("0") + "m/" + a.toWork.Count
                + " back=" + back.ToString("0") + "m walk=" + a.walkSeconds.ToString("0") + "s home=" + home.pathOut[0].ToString("0.0") + " counter=" + diner.counter.ToString("0.0"));
            if (len < 40f || len > 260f || Mathf.Abs(len - back) > 1f) LifeFail("rota casa↔lanchonete fora do esperado: " + len.ToString("0") + " / " + back.ToString("0") + " m");

            // ---- 2. the routine is a function of the clock
            if (!Routines.ShiftOf(irene, out var sh)) { LifeFail("Irene sem turno"); yield break; }
            Debug.Log("TLC_SMOKE life shift wake=" + sh.wake.ToString("0.00") + " leave=" + sh.leave.ToString("0.00") + " start=" + sh.start + " end=" + sh.end + " homeBy=" + sh.homeBy.ToString("0.00") + " bed=" + sh.bed);
            if (sh.start != diner.opens || sh.end != diner.closes || sh.leave < 3f || sh.homeBy > 18f) LifeFail("turno incoerente com o horário da lanchonete");
            var table = new (float h, Activity act)[] { (sh.wake - 0.1f, Activity.Asleep), ((sh.wake + sh.leave) * 0.5f, Activity.AtHome), ((sh.leave + sh.start) * 0.5f, Activity.ToWork), (9f, Activity.Working),
                ((sh.end + sh.homeBy) * 0.5f, Activity.ToHome), (sh.homeBy + 0.5f, Activity.AtHome), (sh.bed + 0.2f, Activity.Asleep) };
            foreach (var t in table)
            {
                var st = Routines.Resolve(irene, 3, t.h);
                if (st.activity != t.act) LifeFail("rotina às " + t.h + "h: " + st.activity + " (esperado " + t.act + ")");
            }
            if (diner.IsOpenAt(5.9f) || !diner.IsOpenAt(6f) || !diner.IsOpenAt(14.9f) || diner.IsOpenAt(15f)) LifeFail("horário da lanchonete diferente de 06:00–15:00");

            // ---- 3. the morning: out of the house, along the road, into the diner, behind the counter (all walked)
            var poi = WorldMap.PoiById(diner.poi);
            // the player waits on the house's side of the road, a few metres past where she crosses (both places in range)
            float toward = Mathf.Sign(diner.roadS - home.roadS);
            Vector2 rc = WorldMap.ValleyPoint(home.roadS - toward * 9f, out Vector2 rdir);
            Vector3 view = WorldMap.Ground(rc + new Vector2(-rdir.y, rdir.x) * home.side * (WorldMap.ValleyRoadWidth * 0.5f + 2.5f), 0.2f);
            float viewYaw = Mathf.Atan2(home.center.x - view.x, home.center.z - view.z) * Mathf.Rad2Deg;
            Debug.Log("TLC_SMOKE life view=" + view.ToString("0.0") + " house=" + Ext.FlatDistance(view, home.center).ToString("0") + "m diner=" + Ext.FlatDistance(view, diner.center).ToString("0") + "m");
            dn.SetHour(sh.leave - 0.1f);
            P.Teleport(view, viewYaw);
            yield return Wait(1.5f);
            if (!a.inBubble) LifeFail("jogador a " + Ext.FlatDistance(view, home.center).ToString("0") + " m da casa e a Irene fora da área ativa");
            if (a.npc.gameObject.activeSelf) LifeFail("Irene visível às " + dn.ClockText() + " (devia estar em casa)");
            yield return WalkRun(a, "ida", () => a.atWork && a.path == null);
            if (!a.atWork || Ext.FlatDistance(a.npc.transform.position, diner.staffSpot) > 1.2f)
                LifeFail("Irene não chegou ao balcão (" + a.act + " em " + a.npc.transform.position.ToString("0.0") + ", balcão " + diner.staffSpot.ToString("0.0") + ")");

            // ---- 4. the counter: closed before 6, open with the cook behind it
            if (dn.hour < 6f)
            {
                var early = Shops.TryOpen(Shops.DinerId);
                if (early != Shops.Answer.Closed) LifeFail("balcão às " + dn.ClockText() + ": " + early + " (esperado fechado)");
            }
            dn.SetHour(9f);
            yield return Wait(0.6f);
            var pf = poi.Local(-0.4f, 6.0f);
            P.Teleport(new Vector3(pf.x, diner.staffSpot.y + 0.05f, pf.y), poi.yaw);
            yield return Wait(1f);
            if (!string.IsNullOrEmpty(shots)) Capture(System.IO.Path.Combine(shots, "40_vida_balcao_irene.png"));
            var ans = Shops.TryOpen(Shops.DinerId);
            bool overlay = GameManager.I != null && GameManager.I.OverlayOpen;
            UIManager.I?.CloseInquiry();
            yield return Wait(0.3f);
            if (ans != Shops.Answer.Open || !overlay) LifeFail("balcão às 09:00 com a Irene: " + ans + " overlay=" + overlay);
            int m1 = Economy.Money;
            bool bought = Shops.Buy(Food.Sandwich);
            if (!bought || Economy.Money != m1 - Food.Sandwich.price || Needs.Count(Food.Sandwich.id) != 1)
                LifeFail("compra do sanduíche: ok=" + bought + " saldo " + m1 + "→" + Economy.Money + " bolsa=" + Needs.Count(Food.Sandwich.id));

            // ---- 5. eating and the hunger rules
            Needs.Mode = HungerMode.Light; Needs.Satiety = 50f;
            bool ate = Needs.Eat();
            if (!ate || Mathf.Abs(Needs.Satiety - 85f) > 0.01f || Needs.Count(Food.Sandwich.id) != 0) LifeFail("comer: ok=" + ate + " saciedade=" + Needs.Satiety + " bolsa=" + Needs.TotalFood);
            if (Needs.Eat()) LifeFail("comeu com a bolsa vazia");
            Needs.Satiety = 100f; Needs.Drain(0.5f);
            float light = Needs.Satiety;
            Needs.Mode = HungerMode.Normal; Needs.Satiety = 100f; Needs.Drain(0.5f);
            float normal = Needs.Satiety;
            Needs.Satiety = 40f; Needs.Drain(8f);
            float slept = Needs.Satiety;
            Needs.Satiety = 30f; float f30 = Needs.StaminaRegenFactor; Needs.Satiety = 10f; float f10 = Needs.StaminaRegenFactor;
            Needs.Mode = HungerMode.Off; float fOff = Needs.StaminaRegenFactor;
            Debug.Log("TLC_SMOKE life needs light=" + light + " normal=" + normal + " sleep=" + slept + " regen30=" + f30 + " regen10=" + f10 + " off=" + fOff);
            if (Mathf.Abs(light - 98f) > 0.01f || Mathf.Abs(normal - 96f) > 0.01f || Mathf.Abs(slept - 25f) > 0.01f || f30 != 0.8f || f10 != 0.6f || fOff != 1f)
                LifeFail("regras da fome fora do combinado");
            Needs.Mode = HungerMode.Light; Needs.Satiety = 100f;

            // ---- 6. closing time: counter closed, and the walk back home
            dn.SetHour(sh.end - 0.1f);
            P.Teleport(view, viewYaw);
            yield return Wait(1f);
            yield return WalkRun(a, "volta", () => !a.npc.gameObject.activeSelf && a.path == null && (a.act == Activity.ToHome || a.act == Activity.AtHome));
            if (a.npc.gameObject.activeSelf || a.act == Activity.Working) LifeFail("Irene não voltou para casa (" + a.act + ")");
            var late = Shops.TryOpen(Shops.DinerId);
            UIManager.I?.CloseInquiry();
            if (late != Shops.Answer.Closed) LifeFail("balcão às " + dn.ClockText() + ": " + late + " (esperado fechado)");

            // ---- 7. save and load (version 4), and a story saved before hunger existed
            Needs.Mode = HungerMode.Normal; Needs.Satiety = 63f; Needs.Add(Food.Pie.id, 2);
            yield return Wait(0.3f);
            // hunger keeps draining while the clock runs (Normal: 8 per game hour), so compare with the value at the
            // moment of saving, not with the 63 set a few frames ago
            float savedSat = Needs.Satiety;
            SaveSystem.SaveNow(true);
            var d = SaveSystem.ReadFile();
            if (d == null) { LifeFail("save não escrito"); }
            else
            {
                bool fields = d.version == 4 && d.needsMode == 2 && Mathf.Abs(d.satiety - savedSat) < 0.01f && d.foodIds.Count == 1 && d.foodIds[0] == Food.Pie.id && d.foodCounts[0] == 2;
                if (!fields) LifeFail("save v4: version=" + d.version + " modo=" + d.needsMode + " saciedade=" + d.satiety + "/" + savedSat + " comida=" + string.Join(",", d.foodIds));
                Needs.ResetNewGame();
                SaveSystem.Apply(d);
                if (Needs.Mode != HungerMode.Normal || Mathf.Abs(Needs.Satiety - savedSat) > 0.01f || Needs.Count(Food.Pie.id) != 2)
                    LifeFail("carregar v4: modo=" + Needs.Mode + " saciedade=" + Needs.Satiety + " torta=" + Needs.Count(Food.Pie.id));
                // the same story as an older build wrote it: no needs fields, version 3
                string json = JsonUtility.ToJson(d);
                string old = Regex.Replace(json, ",\"needsMode\":[^,]*,\"satiety\":[^,]*,\"foodIds\":\\[[^\\]]*\\],\"foodCounts\":\\[[^\\]]*\\]", "");
                old = old.Replace("\"version\":4", "\"version\":3");
                var v3 = JsonUtility.FromJson<SaveData>(old);
                bool stripped = !old.Contains("needsMode") && !old.Contains("foodIds") && v3 != null && v3.version == 3;
                int notices = SaveSystem.OldSaveNotices; int moneyBefore = v3 != null ? v3.money : -1;
                if (v3 != null) SaveSystem.Apply(v3);
                Debug.Log("TLC_SMOKE life save v4 ok=" + fields + " v3 stripped=" + stripped + " mode=" + Needs.Mode + " satiety=" + Needs.Satiety + " bag=" + Needs.TotalFood + " notice=" + (SaveSystem.OldSaveNotices - notices) + " money=" + Economy.Money);
                if (!stripped) LifeFail("não consegui montar o save antigo (sem os campos novos)");
                else if (Needs.Mode != HungerMode.Light || Needs.Satiety != 100f || Needs.TotalFood != 0 || SaveSystem.OldSaveNotices != notices + 1 || Economy.Money != moneyBefore)
                    LifeFail("save antigo: modo=" + Needs.Mode + " saciedade=" + Needs.Satiety + " bolsa=" + Needs.TotalFood + " aviso=" + (SaveSystem.OldSaveNotices - notices) + " saldo=" + Economy.Money + "/" + moneyBefore);
                SaveSystem.Apply(d);   // back to the story as it was saved
            }

            // ---- put everything back
            Time.timeScale = 1f;
            Needs.ResetNewGame();
            Economy.Money = money0;
            dn.SetDay(day0); dn.SetHour(h0);
            P.Teleport(P.SpawnPoint, P.SpawnYaw);
            SaveSystem.SaveNow(true);
            yield return Wait(1f);
            Debug.Log("TLC_SMOKE life done snaps=" + a.snaps + " jumps=" + a.jumps);
        }

        /// <summary>
        /// Lets the routine run on its own (clock and NPC at the same speed-up) until done() or a time limit, and checks
        /// the person was walked, not teleported. The speed-up is 3 on a normal frame rate and 1 on the software-rendered
        /// Linux preview, where a frame can be a third of a second.
        /// </summary>
        static IEnumerator WalkRun(LifeDirector.Actor a, string label, System.Func<bool> done)
        {
            var dn = DayNight.I;
            int jumps0 = a.jumps, snaps0 = a.snaps;
            a.maxStep = 0f;
            float startHour = dn.hour, leftAt = -1f, end = Time.realtimeSinceStartup + 1500f;   // (the software renderer takes two to three seconds a frame here)
            bool sawWalking = false; int frames = 0;
            float scale = Time.unscaledDeltaTime > 0.1f ? 1f : 3f;
            Time.timeScale = scale;
            while (!done() && Time.realtimeSinceStartup < end)
            {
                if (a.npc.gameObject.activeSelf && a.path != null) { if (!sawWalking) leftAt = dn.hour; sawWalking = true; }
                frames++;
                yield return null;
            }
            Time.timeScale = 1f;
            bool ok = done();
            Debug.Log("TLC_SMOKE life walk " + label + " ok=" + ok + " from=" + startHour.ToString("0.00") + "h left=" + leftAt.ToString("0.00") + "h arrived=" + dn.hour.ToString("0.00")
                + "h speedup=" + scale + " frames=" + frames + " jumps=" + (a.jumps - jumps0) + " snaps=" + (a.snaps - snaps0) + " maxStep=" + a.maxStep.ToString("0.00") + " pos=" + a.npc.transform.position.ToString("0.0"));
            if (!ok) LifeFail("caminhada " + label + " não terminou (" + a.act + ", ponto " + a.idx + "/" + (a.path != null ? a.path.Count : 0) + ")");
            if (!sawWalking) LifeFail("caminhada " + label + ": a Irene não foi vista andando");
            if (a.jumps > jumps0) LifeFail("caminhada " + label + ": " + (a.jumps - jumps0) + " teleporte(s) no caminho (NPC preso)");
            if (a.snaps > snaps0) LifeFail("caminhada " + label + ": reposicionada " + (a.snaps - snaps0) + "x (" + a.lastSnap + ")");
        }
    }
}
