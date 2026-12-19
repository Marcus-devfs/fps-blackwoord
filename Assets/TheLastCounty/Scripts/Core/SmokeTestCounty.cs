using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Fase 3, Condado Vivo: the whole cast by routine (registries, routes, timelines, models), the eight places with
    /// hours and service (open with staff, closed out of hours, the truck stop machine without staff), the food picker
    /// (G / journal) and the hunger row of the HUD, Irene going in through her front door before she is hidden, and a
    /// stretch of Ashford's day under the visible-people budget. Runs after <see cref="LifeCheck"/>; everything it
    /// changes (clock, money, hunger, bag, player position) is put back. Saves only in the scratch folder.
    /// </summary>
    public partial class SmokeTest
    {
        static void CountyFail(string msg) => Debug.LogError("TLC_SMOKE county " + msg);

        static readonly string[] CountyPlaces = { "copper_kettle", "mercado_lane", "lanchonete_rota9", "posto_cedro", "oficina_dutch", "lanchonete_encruzilhada", "mercadinho_cedro", "parada_caminhoes" };

        static IEnumerator CountyCheck()
        {
            var P = PlayerController.I; var dn = DayNight.I; var ld = LifeDirector.I;
            if (P == null || dn == null) yield break;
            if (ld == null) { CountyFail("LifeDirector ausente"); yield break; }
            if (SaveSystem.Folder == Application.persistentDataPath) { CountyFail("pasta de saves não é a de rascunho; teste não executado"); yield break; }
            float h0 = dn.hour; int day0 = dn.day; int money0 = Economy.Money;

            // ---- 1. Irene went in through her door on the way back (LifeCheck walked it)
            var irene = ld.ActorOf("irene_haskell");
            var home = Places.Get("casa_haskell");
            if (irene != null && home != null)
            {
                Debug.Log("TLC_SMOKE county irene door=" + (home.door != null) + " closed=" + irene.doorsClosed + " entered=" + irene.entered);
                if (irene.entered < 1) CountyFail("Irene não entrou pela porta antes de sumir (entered=" + irene.entered + ")");
                if (home.door != null && irene.doorsClosed < 1) CountyFail("Irene não fechou a porta de casa ao entrar");
            }

            // ---- 2. registries, routes, timelines, models
            int routine = 0, prot = 0, bad = 0, ashford = 0, valley = 0;
            var models = new HashSet<string>();
            foreach (var p in People.All)
            {
                if (p.storyProtected) { prot++; if (Routines.HasRoutine(p) || ld.ActorOf(p.id) != null) CountyFail("personagem protegido com rotina: " + p.id); continue; }
                if (!Routines.HasRoutine(p)) continue;
                routine++;
                var a = ld.ActorOf(p.id);
                if (a == null) { CountyFail("morador sem ator: " + p.id); bad++; continue; }
                if (People.IsProtectedName(p.displayName)) CountyFail("morador com nome de personagem da história: " + p.displayName);
                if (!CharacterModels.Has(p.model)) CountyFail("modelo " + p.model + " de " + p.id + " não está em Resources");
                if (a.npc.human == null) CountyFail(p.id + " sem corpo MakeHuman");
                models.Add(p.model);
                if (a.home.region == Region.Ashford) ashford++; else valley++;
                foreach (var s in p.plan) if (Places.Get(Routines.PlaceOf(p, s)) == null || !Places.Get(Routines.PlaceOf(p, s)).resolved) CountyFail(p.id + ": parada em local não resolvido " + s.place);
                for (int day = 0; day < 2; day++)
                {
                    var tl = Routines.TimelineOf(p, day);
                    if (tl == null || tl.segs.Count == 0) { CountyFail(p.id + " sem linha do tempo no dia " + day); continue; }
                    for (int i = 0; i < tl.segs.Count; i++)
                    {
                        var g = tl.segs[i];
                        if (g.end < g.start - 0.001f) CountyFail(p.id + " dia " + day + ": trecho " + g.act + " termina antes de começar (" + g.start.ToString("0.00") + "–" + g.end.ToString("0.00") + ")");
                        if (i > 0 && Mathf.Abs(tl.segs[i - 1].end - g.start) > 0.01f) CountyFail(p.id + " dia " + day + ": buraco entre " + tl.segs[i - 1].act + " e " + g.act);
                    }
                    for (float h = 0f; h < 24f; h += 0.25f) Routines.Resolve(p, day, h);
                }
                if (a.work != null && (a.toWork == null || a.toWork.Count < 2)) CountyFail(p.id + " sem rota até o trabalho");
            }
            Debug.Log("TLC_SMOKE county people=" + People.Count + " protected=" + prot + " routine=" + routine + " ashford=" + ashford + " valley=" + valley + " models=" + models.Count
                + " walkways nodes=" + Walkways.NodeCount + " components=" + Walkways.Components + " fallbacks=" + Walkways.Fallbacks);
            if (prot < 20) CountyFail("só " + prot + " personagens protegidos");
            if (ashford < 18) CountyFail("Ashford com " + ashford + " moradores de rotina (esperado 18: 16 civis e 2 cozinheiros)");
            if (valley < 5) CountyFail("vale com " + valley + " moradores de rotina (esperado 5)");
            if (models.Count < routine - 2) CountyFail("pouca variedade de modelos: " + models.Count + " para " + routine + " pessoas");
            if (Walkways.NodeCount == 0) CountyFail("malha de calçadas de Ashford vazia");
            int irenes = 0; foreach (var p in People.All) if (p.displayName == "Irene Haskell") irenes++;
            if (irenes != 1) CountyFail("Irene Haskell cadastrada " + irenes + " vezes");

            // ---- 3. the eight places: hours, staff, menus
            foreach (var id in CountyPlaces)
            {
                var pl = Places.Get(id);
                if (pl == null || !pl.resolved) { CountyFail("local " + id + " ausente ou não resolvido"); continue; }
                if (pl.kind != PlaceKind.Garage && (pl.menu == null || pl.menu.Length == 0 || !Shops.Counters.ContainsKey(id))) CountyFail(id + " sem balcão ou cardápio");
                if (pl.menu != null) foreach (var f in pl.menu) if (Food.Get(f) == null) CountyFail(id + ": item desconhecido " + f);
                var staff = ld.StaffOf(pl);
                if (!pl.selfService && staff == null && pl.protectedStaff == null) CountyFail(id + " sem ninguém para atender");
            }
            var parada = Places.Get("parada_caminhoes");
            if (parada != null && (!parada.selfService || !parada.AlwaysOpen)) CountyFail("máquina da Parada de Caminhões devia funcionar 24 h sem atendente");
            var oficina = Places.Get("oficina_dutch");
            if (oficina != null && Economy.GarageNote == null) CountyFail("oficina sem o aviso de quem está lá (Economy.GarageNote)");

            foreach (var id in CountyPlaces)
            {
                var pl = Places.Get(id);
                if (pl == null || !pl.resolved || pl.menu == null) continue;
                float open = pl.AlwaysOpen ? 10.5f : Mathf.Min(10.5f, pl.closes - 1f);
                if (!pl.AlwaysOpen && open < pl.opens) open = (pl.opens + pl.closes) * 0.5f;
                dn.SetHour(open);
                P.Teleport(pl.Street + Vector3.up * 0.1f, 0f);
                yield return Wait(1.2f);
                var ans = Shops.TryOpen(id);
                string who = ld.WhoServes(pl);
                int entries = Shops.Entries(pl).Count;
                UIManager.I?.CloseInquiry();
                yield return Wait(0.2f);
                Debug.Log("TLC_SMOKE county shop " + id + " " + PlaceDef.Clock(open) + " → " + ans + " (" + (who ?? (pl.selfService ? "autoatendimento" : "ninguém")) + ") itens=" + entries + " horário=" + pl.HoursText);
                if (ans != Shops.Answer.Open) CountyFail(id + " às " + PlaceDef.Clock(open) + ": " + ans + " (esperado aberto; quem atende: " + ld.StaffNames(pl) + ")");
                if (entries != pl.menu.Length) CountyFail(id + ": " + entries + " itens à venda, cardápio com " + pl.menu.Length);
                if (!pl.AlwaysOpen)
                {
                    dn.SetHour(3f);
                    yield return Wait(0.3f);
                    var late = Shops.TryOpen(id);
                    UIManager.I?.CloseInquiry();
                    if (late != Shops.Answer.Closed) CountyFail(id + " às 03:00: " + late + " (esperado fechado)");
                }
            }
            // the machine at night, nobody around
            if (parada != null && parada.resolved)
            {
                dn.SetHour(3f);
                P.Teleport(parada.Street + Vector3.up * 0.1f, 0f);
                yield return Wait(0.6f);
                var night = Shops.TryOpen(parada.id);
                UIManager.I?.CloseInquiry();
                if (night != Shops.Answer.Open) CountyFail("máquina da Parada às 03:00: " + night);
                int m = Economy.Money;
                var bar = Food.Get("barra_cereal");
                if (!Shops.Buy(bar) || Economy.Money != m - bar.price || Needs.Count(bar.id) != 1) CountyFail("compra na máquina falhou");
            }

            // ---- 4. the food picker (G and the journal) and the hunger row
            Needs.ResetNewGame();
            Needs.Mode = HungerMode.Light; Needs.Satiety = 50f;
            Needs.Add(Food.Apple.id, 2); Needs.Add(Food.Bar.id, 1);
            yield return null; yield return null;
            string hudOk = UIManager.I != null ? UIManager.I.HungerHud : "";
            bool opened = Needs.OpenPicker();
            bool overlay = GameManager.I != null && GameManager.I.OverlayOpen;
            int rows = Needs.PickerEntries().Count;
            bool ate = Needs.Eat(Food.Bar.id);
            UIManager.I?.CloseInquiry();
            yield return null;
            Debug.Log("TLC_SMOKE county picker opened=" + opened + " overlay=" + overlay + " rows=" + rows + " ate=" + ate + " apples=" + Needs.Count(Food.Apple.id) + " bar=" + Needs.Count(Food.Bar.id) + " satiety=" + Needs.Satiety + " shown=" + Needs.PickerShown);
            if (!opened || !overlay || rows != 2) CountyFail("seletor de comida: aberto=" + opened + " janela=" + overlay + " linhas=" + rows + " (esperado 2)");
            if (!ate || Needs.Count(Food.Bar.id) != 0 || Needs.Count(Food.Apple.id) != 2 || Mathf.Abs(Needs.Satiety - (50f + Food.Bar.satiety)) > 0.5f)
                CountyFail("comer o item escolhido: comeu=" + ate + " barra=" + Needs.Count(Food.Bar.id) + " maçãs=" + Needs.Count(Food.Apple.id) + " saciedade=" + Needs.Satiety);
            if (Needs.PickerShown) CountyFail("seletor continua marcado como aberto depois de fechar");
            Needs.Satiety = 30f; yield return null; yield return null;
            string hudHungry = UIManager.I != null ? UIManager.I.HungerHud : "";
            Needs.Satiety = 10f; yield return null; yield return null;
            string hudStarving = UIManager.I != null ? UIManager.I.HungerHud : "";
            Needs.Satiety = 90f; yield return null; yield return null;
            string hudFed = UIManager.I != null ? UIManager.I.HungerHud : "";
            Needs.Mode = HungerMode.Off; yield return null; yield return null;
            string hudOff = UIManager.I != null ? UIManager.I.HungerHud : "";
            Debug.Log("TLC_SMOKE county hud 50=" + Strip(hudOk) + " 30=" + Strip(hudHungry) + " 10=" + Strip(hudStarving) + " 90=" + Strip(hudFed) + " off='" + Strip(hudOff) + "'");
            if (!hudOk.Contains("ALIMENTADO") || !hudHungry.Contains("COM FOME") || !hudStarving.Contains("FAMINTO") || !hudFed.Contains("ALIMENTADO") || hudOff.Length > 0)
                CountyFail("barra de fome do HUD não mostra os estados certos");
            Needs.ResetNewGame();

            // ---- 5. a stretch of Ashford's day: people at work and about, under the budget
            dn.SetHour(12f);
            var praca = Places.Get("praca_harlan");
            Vector3 at = praca != null ? praca.center : WorldMap.Ground(new Vector2(890f, 20f), 0.1f);
            P.Teleport(at + Vector3.up * 0.1f, 90f);
            var jumps0 = new Dictionary<LifeDirector.Actor, int>();
            foreach (var a in ld.Actors) jumps0[a] = a.jumps;
            int peak = 0, working = 0, walking = 0;
            for (int k = 0; k < 40; k++)
            {
                yield return GameWait(1f, 3f);
                peak = Mathf.Max(peak, ld.VisibleCount);
            }
            int moved = 0, visAsh = 0, jumpsAsh = 0;
            var seen = new HashSet<string>();
            foreach (var a in ld.Actors)
            {
                if (a.home.region != Region.Ashford) continue;
                jumpsAsh += a.jumps - jumps0[a];
                if (!a.Visible) continue;
                visAsh++; seen.Add(a.def.model);
                if (a.atWork) working++;
                if (a.path != null) walking++;
                if (a.maxStep > 0f) moved++;
            }
            Debug.Log("TLC_SMOKE county ashford 12:00 visible=" + visAsh + " working=" + working + " walking=" + walking + " models=" + seen.Count + " peak=" + peak + "/" + LifeDirector.MaxVisible
                + " peakEver=" + ld.PeakVisible + " jumps=" + jumpsAsh + " fallbacks=" + Walkways.Fallbacks);
            if (peak > LifeDirector.MaxVisible || ld.PeakVisible > LifeDirector.MaxVisible) CountyFail("mais pessoas visíveis que o limite: " + Mathf.Max(peak, ld.PeakVisible) + " > " + LifeDirector.MaxVisible);
            if (visAsh < 8) CountyFail("Ashford ao meio-dia com só " + visAsh + " pessoas à vista");
            if (working < 6) CountyFail("Ashford ao meio-dia com só " + working + " pessoas trabalhando");
            if (jumpsAsh > 0) Debug.LogWarning("TLC_SMOKE county aviso: " + jumpsAsh + " resgate(s) de NPC preso em Ashford (teleporte curto do NpcCharacter)");

            // ---- put everything back
            Time.timeScale = 1f;
            Needs.ResetNewGame();
            Economy.Money = money0;
            dn.SetDay(day0); dn.SetHour(h0);
            P.Teleport(P.SpawnPoint, P.SpawnYaw);
            SaveSystem.SaveNow(true);
            yield return Wait(1f);
            Debug.Log("TLC_SMOKE county done");
        }

        static string Strip(string s) => System.Text.RegularExpressions.Regex.Replace(s ?? "", "<[^>]+>", "");
    }
}
