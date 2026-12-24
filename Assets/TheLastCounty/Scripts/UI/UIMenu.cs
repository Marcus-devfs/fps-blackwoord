using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>
    /// 1.0: the player's menu (Tab). Six pages over one frame: Campanha (the main story, apart from everything else), Atividades (only what
    /// exists and is open to the player), Mapa, Mochila (condition, food, arms, things), Investigação (cases and documents) and Dicas (what has
    /// been come across so far). It reads the systems that already existed; nothing here keeps state of its own but the open page.
    /// </summary>
    public partial class UIManager
    {
        static readonly string[] MenuTabs = { "Campanha", "Atividades", "Mapa", "Mochila", "Investigação", "Dicas" };
        const float MenuW = 1600f, MenuH = 880f, PageW = 1600f, PageH = 690f;
        RectTransform menuFrame, menuPage; readonly List<(Button b, Text t, Image line)> menuTabs = new List<(Button, Text, Image)>(); Text menuFoot, menuWhere; int menuTab, caseSel;
        public int MenuTab => menuTab;

        static readonly Color MText = new Color(0.93f, 0.91f, 0.86f), MSoft = new Color(0.72f, 0.69f, 0.62f), MBlue = new Color(0.52f, 0.74f, 0.9f), MGreen = new Color(0.62f, 0.76f, 0.5f), MRed = new Color(0.9f, 0.47f, 0.36f), MCard = new Color(1f, 1f, 1f, 0.045f);

        // ------------------------------------------------------------------ frame

        void BuildMenu()
        {
            journal = FullPanel("Journal", new Color(0.03f, 0.03f, 0.028f, 0.94f));
            menuFrame = UIB.Place(UIB.Rect(journal, "Quadro"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(MenuW, MenuH));
            float tw = 196f; for (int i = 0; i < MenuTabs.Length; i++)
            {
                int k = i; var b = MBtn(menuFrame, MenuTabs[i], new Vector2(i * (tw + 6f), 0f), new Vector2(tw, 56f), () => ShowTab(k), 24, true);
                var line = UIB.Img(b.transform, "Linha", UIB.Gold); UIB.Place(line.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), Vector2.zero, new Vector2(tw, 4f)); menuTabs.Add((b, b.GetComponentInChildren<Text>(), line));
            }
            menuWhere = UIB.Txt(menuFrame, "Onde", "", 20, MSoft, TextAnchor.MiddleRight, FontStyle.Normal, false); UIB.Place(menuWhere.rectTransform, new Vector2(1, 1), new Vector2(1, 1), new Vector2(0, 0), new Vector2(380, 56));
            var rule = UIB.Img(menuFrame, "Regua", new Color(1f, 1f, 1f, 0.12f)); UIB.Place(rule.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -58), new Vector2(MenuW, 1f));
            menuPage = UIB.Place(UIB.Rect(menuFrame, "Pagina"), new Vector2(0, 1), new Vector2(0, 1), new Vector2(0, -84), new Vector2(PageW, PageH));
            var bar = UIB.Img(menuFrame, "Rodape", MCard, UIB.Panel); UIB.Place(bar.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(0, 0), new Vector2(MenuW, 64));
            menuFoot = UIB.Txt(bar.rectTransform, "Estado", "", 21, MText, TextAnchor.MiddleLeft, FontStyle.Normal, false); UIB.Stretch(menuFoot.rectTransform, 24, 0, 360, 0);
            MBtn(bar.rectTransform, "Fechar  [Tab]", new Vector2(MenuW - 236f, -9f), new Vector2(224, 46), () => ToggleJournal(false), 20);
            journal.gameObject.SetActive(false);
        }

        /// <summary>Opens the menu on one page (the lab, and buttons that lead there).</summary>
        public void OpenMenu(int tab) { menuTab = Mathf.Clamp(tab, 0, MenuTabs.Length - 1); if (journalOpen) ShowTab(menuTab); else ToggleJournal(true); }

        void ShowTab(int i)
        {
            menuTab = (i + MenuTabs.Length) % MenuTabs.Length; Minimap.I?.Undock();
            for (int k = 0; k < menuTabs.Count; k++) { bool on = k == menuTab; menuTabs[k].t.color = on ? UIB.Gold : MSoft; menuTabs[k].line.enabled = on; }
            for (int k = menuPage.childCount - 1; k >= 0; k--) { var c = menuPage.GetChild(k).gameObject; c.SetActive(false); Destroy(c); }
            try { switch (menuTab) { case 0: PageCampaign(); break; case 1: PageActivities(); break; case 2: PageMap(); break; case 3: PageBag(); break; case 4: PageCases(); break; default: PageTips(); break; } }
            catch (Exception e) { Debug.LogError("[Menu] página " + MenuTabs[menuTab] + ": " + e); }
            MenuStatus();
        }

        void MenuStatus()
        {
            var p = PlayerController.I; if (p == null) { menuFoot.text = ""; return; }
            string C(string label, string v, string col) => "<color=#a39c8d>" + label + "</color>  <color=" + col + ">" + v + "</color>";
            float hp = p.health / Mathf.Max(1f, p.maxHealth);
            menuFoot.text = C("Saúde", Mathf.CeilToInt(hp * 100f) + "%", hp < 0.35f ? "#e6785c" : "#eee9dc") + "        " + C("Fome", Needs.Mode == HungerMode.Off ? "desligada" : Needs.StateName.ToLowerInvariant() + " (" + Mathf.RoundToInt(Needs.Satiety) + "%)", Needs.State > 0 ? "#e6a45c" : "#eee9dc") +
                "        " + C("Dinheiro", Economy.Fmt(Economy.Money), "#dcb873") + "        " + C("Reputação", Reputation.Standing.ToLowerInvariant(), "#eee9dc");
            var loc = WorldMap.LocationAt(p.transform.position); menuWhere.text = (loc != null ? loc.display : LC.AreaName(LC.AreaOf(p.transform.position))) + (DayNight.I != null ? "\n<size=17>Dia " + DayNight.I.day + ", " + DayNight.I.ClockText() + "</size>" : "");
        }

        void UpdateMenu()
        {
            if (Time.frameCount <= journalOpenFrame) return;
            if (GameInput.InventoryPressed || GameInput.PausePressed) { ToggleJournal(false); return; }
            if (mapWaits && menuTab == 2 && Minimap.I != null && Minimap.I.Ready) { ShowTab(2); return; }
            int d = GameInput.MenuTabPressed; if (d > 0 && d <= MenuTabs.Length) { MenuClick(); ShowTab(d - 1); }
            else if (GameInput.PageNextPressed) { MenuClick(); ShowTab(menuTab + 1); } else if (GameInput.PagePrevPressed) { MenuClick(); ShowTab(menuTab - 1); }
            else if (menuTab == 3 && GameInput.MedkitPressed) { PlayerController.I?.HealFromMenu(); ShowTab(3); }
            else if (menuTab == 3 && GameInput.EatPressed) { Needs.Eat(); ShowTab(3); }
        }
        static void MenuClick() => AudioManager.UI(SoundBank.I?.UIClick, 0.5f);

        // ------------------------------------------------------------------ building blocks

        Button MBtn(Transform parent, string label, Vector2 at, Vector2 size, Action act, int font = 20, bool tab = false)
        {
            var b = UIB.Btn(parent, label, new Vector2(0, 1), at + new Vector2(size.x * 0.5f, -size.y * 0.5f), size, act, font); var img = b.GetComponent<Image>(); img.sprite = UIB.Panel; img.type = Image.Type.Sliced;
            var cb = b.colors; cb.normalColor = tab ? new Color(1f, 1f, 1f, 0f) : new Color(1f, 1f, 1f, 0.09f); cb.selectedColor = cb.normalColor; cb.highlightedColor = tab ? new Color(1f, 1f, 1f, 0.07f) : new Color(0.86f, 0.72f, 0.45f, 0.36f); cb.pressedColor = new Color(0.86f, 0.72f, 0.45f, 0.55f); cb.disabledColor = new Color(1f, 1f, 1f, 0.03f); b.colors = cb;
            var t = b.GetComponentInChildren<Text>(); var sh = t.GetComponent<Shadow>(); if (sh != null) sh.enabled = false; return b;
        }

        /// <summary>A column that fills downwards: each piece takes the height its text needs. Longer than its window, it scrolls.</summary>
        class Flow
        {
            public RectTransform c; public float w, y, x; float viewH; UIManager ui;
            public static Flow In(UIManager ui, RectTransform page, float x, float w, float h, float top = 0f, bool card = true, float pad = 26f)
            {
                var view = UIB.Place(UIB.Rect(page, "Coluna"), new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -top), new Vector2(w, h)); var bg = view.gameObject.AddComponent<Image>(); bg.sprite = UIB.Panel; bg.type = Image.Type.Sliced; bg.color = card ? MCard : new Color(0, 0, 0, 0f); bg.raycastTarget = true; view.gameObject.AddComponent<RectMask2D>();
                var c = UIB.Place(UIB.Rect(view, "Conteudo"), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(w, h)); var sr = view.gameObject.AddComponent<ScrollRect>(); sr.content = c; sr.viewport = view; sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 42f;
                return new Flow { c = c, w = w - pad * 2f, x = pad, y = pad, viewH = h, ui = ui };
            }
            public Text T(string s, int size, Color col, FontStyle st = FontStyle.Normal, float gap = 8f, float dx = 0f, float width = 0f)
            {
                var t = UIB.Txt(c, "T", s, size, col, TextAnchor.UpperLeft, st, false); t.lineSpacing = 1.08f; float ww = width > 0f ? width : w - dx; var r = UIB.Place(t.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + dx, -y), new Vector2(ww, 20f)); float h = t.preferredHeight; r.sizeDelta = new Vector2(ww, h); y += h + gap; End(); return t;
            }
            public void Head(string s, Color? col = null) { if (y > 40f) y += 14f; T(s, 25, col ?? UIB.Gold, FontStyle.Bold, 10f); }
            public void Rule(float gap = 14f) { y += 4f; var i = UIB.Img(c, "R", new Color(1f, 1f, 1f, 0.1f)); UIB.Place(i.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, 1f)); y += gap; End(); }
            public Button B(string s, float width, Action a, bool on = true, float h = 42f, float dx = 0f, bool stay = false) { var b = ui.MBtn(c, s, new Vector2(x + dx, -y), new Vector2(width, h), a, 19); b.interactable = on; if (!on) b.GetComponentInChildren<Text>().color = new Color(0.6f, 0.57f, 0.52f); if (!stay) y += h + 10f; End(); return b; }
            public void Bar(string label, string value, float v, Color col)
            {
                var a = UIB.Txt(c, "B", label, 20, MText, TextAnchor.UpperLeft, FontStyle.Normal, false); UIB.Place(a.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w * 0.5f, 26f)); var b = UIB.Txt(c, "V", value, 20, MSoft, TextAnchor.UpperRight, FontStyle.Normal, false); UIB.Place(b.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x + w * 0.4f, -y), new Vector2(w * 0.6f, 26f)); y += 30f;
                var bg = UIB.Img(c, "F", new Color(0f, 0f, 0f, 0.5f)); UIB.Place(bg.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w, 9f)); var f = UIB.Img(c, "G", col); UIB.Place(f.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(x, -y), new Vector2(w * Mathf.Clamp01(v), 9f)); y += 25f; End();
            }
            public void End() { c.sizeDelta = new Vector2(c.sizeDelta.x, Mathf.Max(viewH, y + 20f)); }
        }

        public static string Metres(float m) => m < 950f ? Mathf.RoundToInt(m / 10f) * 10 + " m" : (m / 1000f).ToString("0.0").Replace('.', ',') + " km";
        static readonly string[] Winds = { "ao norte", "a nordeste", "a leste", "a sudeste", "ao sul", "a sudoeste", "a oeste", "a noroeste" };
        /// <summary>"1,2 km a leste, Fazenda Miller".</summary>
        static string Where(Vector3 at)
        {
            var p = LC.PPos; float d = LC.Flat(p, at); if (d < 12f) return "aqui"; float b = Mathf.Repeat(Mathf.Atan2(at.x - p.x, at.z - p.z) * Mathf.Rad2Deg + 22.5f, 360f); var l = WorldMap.LocationAt(at); return Metres(d) + " " + Winds[(int)(b / 45f) % 8] + (l != null ? ", " + l.display : "");
        }

        void Mark(Vector3 at, string name) { Waypoint.Set(at, name); ShowTab(menuTab); }

        // ------------------------------------------------------------------ 1. campaign

        static int ChapterOf(Mission m) => m == null ? 0 : m.id.StartsWith("c3_") ? 3 : m.id.StartsWith("c2_") ? 2 : 1;
        static readonly string[] ChapterNames = { "", "Blackwood", "A Rota 9", "Território de Ninguém" };

        void PageCampaign()
        {
            var mm = MissionManager.I; var f = Flow.In(this, menuPage, 0f, 980f, PageH); if (mm == null) return; var m = mm.Current;
            if (m != null)
            {
                int ch = ChapterOf(m); f.T("Missão principal   ·   Capítulo " + ch + ": " + ChapterNames[ch], 20, UIB.Gold, FontStyle.Normal, 4f);
                f.T(m.title, 42, MText, FontStyle.Bold, 10f); f.T(m.summary, 22, MSoft, FontStyle.Normal, 18f); f.Rule();
                f.T("Objetivo agora", 20, UIB.Gold, FontStyle.Normal, 4f); f.T(mm.ObjectiveText, 29, MText, FontStyle.Normal, 10f);
                var mk = mm.MarkerPos; if (mk.HasValue) f.T("Onde: " + Where(mk.Value), 21, MText, FontStyle.Normal, 6f);
                f.Bar("Andamento da missão", "etapa " + (mm.stepIndex + 1) + " de " + m.steps.Count, (mm.stepIndex + 0.5f) / Mathf.Max(1, m.steps.Count), UIB.Gold);
                f.T(mk.HasValue ? "Siga o losango dourado na bússola e no mapa." : "Esta etapa não tem um ponto fixo: siga o que o objetivo pede.", 19, MSoft, FontStyle.Normal, 6f);
                if (!string.IsNullOrEmpty(m.rewardText)) f.T("Recompensa: " + m.rewardText, 19, MSoft, FontStyle.Normal, 6f);
            }
            else { f.T("Campanha concluída", 42, MText, FontStyle.Bold, 10f); f.T("O condado continua vivo: há serviços, pesca, caça, estradas e gente para ajudar na página Atividades.", 22, MSoft); }
            f.Rule();
            var j = JobDirector.Active; f.T("Serviço em andamento (opcional)", 20, MBlue, FontStyle.Normal, 4f);
            if (j == null) f.T("Nenhum. Os quadros de avisos de Blackwood, Ashford e do Posto Cedro têm serviços pagos. Você pode ignorá-los sem prejuízo para a história.", 20, MSoft);
            else { f.T(j.title, 26, MText, FontStyle.Bold, 4f); f.T(JobDirector.Objective, 21, MText, FontStyle.Normal, 4f); var w = JobDirector.Marker; if (w.HasValue) f.T("Onde: " + Where(w.Value) + "   ·   paga " + Economy.Fmt(j.pay), 20, MSoft); }

            var g = Flow.In(this, menuPage, 1000f, 600f, PageH); g.T("A história", 25, UIB.Gold, FontStyle.Bold, 10f);
            for (int c = 1; c <= 3; c++)
            {
                int n = 0, done = 0; bool now = false; foreach (var x in mm.missions) if (ChapterOf(x) == c) { n++; if (Done(mm, x)) done++; if (x == m) now = true; } if (n == 0) continue; bool open = done > 0 || now;
                g.T("Capítulo " + c + (open ? ": " + ChapterNames[c] : "") + "   <size=19><color=#a39c8d>" + done + " de " + n + "</color></size>", 23, open ? MText : new Color(0.5f, 0.48f, 0.44f), FontStyle.Bold, 6f);
                if (!open) { g.T("Começa quando o capítulo anterior terminar.", 19, new Color(0.5f, 0.48f, 0.44f), FontStyle.Normal, 14f, 20f); continue; }
                foreach (var x in mm.missions) { if (ChapterOf(x) != c) continue; if (Done(mm, x)) g.T("Concluída   " + x.title, 20, MGreen, FontStyle.Normal, 5f, 20f); else if (x == m) g.T("Em curso   " + x.title, 20, UIB.Gold, FontStyle.Bold, 5f, 20f); }
                if (done + (now ? 1 : 0) < n) g.T((n - done - (now ? 1 : 0)) + (n - done - (now ? 1 : 0) == 1 ? " missão ainda por vir" : " missões ainda por vir"), 19, new Color(0.55f, 0.53f, 0.48f), FontStyle.Normal, 5f, 20f); g.y += 10f;
            }
        }
        static bool Done(MissionManager mm, Mission x) => GameEvents.Has("mission_done_" + x.id) || mm.missions.IndexOf(x) < mm.missionIndex;

        // ------------------------------------------------------------------ 2. activities

        void PageActivities()
        {
            var f = Flow.In(this, menuPage, 0f, 980f, PageH); f.T("Nada aqui é obrigatório. Faça quando quiser; a história espera.", 21, MSoft, FontStyle.Normal, 6f);
            void Card(string name, string text, Vector3? at, string mark, string note = null)
            {
                f.Rule(16f); float y0 = f.y; f.T(name + (note != null ? "   <size=19><color=#a39c8d>" + note + "</color></size>" : ""), 25, MText, FontStyle.Bold, 4f, 0f, 700f); f.T(text, 20, MSoft, FontStyle.Normal, 4f, 0f, 700f);
                if (at.HasValue) { f.T(mark + ": " + Where(at.Value), 20, MText, FontStyle.Normal, 6f, 0f, 700f); float y1 = f.y; f.y = y0 + 4f; var v = at.Value; f.B("Marcar no mapa", 190f, () => Mark(v, mark), true, 42f, f.w - 190f); f.y = Mathf.Max(y1, f.y); }
            }
            var P = LC.PPos; var job = JobDirector.Active;
            if (job != null)
            {
                f.Rule(16f); f.T("Serviço aceito: " + job.title, 25, MBlue, FontStyle.Bold, 4f); f.T(job.text, 20, MSoft, FontStyle.Normal, 6f); f.T(JobDirector.Objective, 22, MText, FontStyle.Normal, 6f); var w = JobDirector.Marker; if (w.HasValue) f.T("Onde: " + Where(w.Value), 20, MText, FontStyle.Normal, 8f); f.B("Desistir do serviço", 230f, () => { JobDirector.I?.GiveUp(); ShowTab(1); });
            }
            else if (JobDirector.I != null && JobDirector.I.Boards.Count > 0) { var b = Near(JobDirector.I.Boards, x => x.pos); int n = JobDirector.Offers(b.id).Count; Card("Serviços pagos", "Entregas, trabalho em fazendas, encomendas dos comerciantes e animais perdidos. Leia o quadro de avisos e aceite um por vez.", b.pos, b.name, n + (n == 1 ? " serviço hoje" : " serviços hoje") + (JobDirector.DoneCount > 0 ? ", " + JobDirector.DoneCount + " já feitos" : "")); }
            var fd = FishingDirector.I;
            if (fd != null && fd.Spots.Count > 0) { var s = Near(fd.Spots, x => x.stand); bool rod = Needs.Count(FishingDirector.RodId) > 0; int n = GameEvents.Count("pesca_total"); Card("Pescar", rod ? "Você tem vara. Chegue na margem, escolha a isca e segure o botão do mouse para arremessar." : "Falta uma vara: há uma velha no píer do Lago Silencioso, e os mercados vendem.", s.stand, "Pesqueiro mais perto", n > 0 ? n + (n == 1 ? " peixe na conta" : " peixes na conta") : null); }
            var fa = FaunaDirector.I; if (fa != null) { FaunaZone z = null; foreach (var x in fa.Zones) if (x.species == Species.Deer && (z == null || LC.Flat(P, LC.G(x.c)) < LC.Flat(P, LC.G(z.c)))) z = x; if (z != null) Card("Caçar", "Agachado e contra o vento, o cervo demora a notar. Carne e couro têm preço nos mercados. À noite há lobos.", LC.G(z.c), "Mata com cervos", GameEvents.Count("caca_aproveitadas") > 0 ? GameEvents.Count("caca_aproveitadas") + " animais aproveitados" : null); }
            var hd = HorseDirector.I; if (hd != null && hd.Rig != null) Card(hd.Owned ? "Cavalgar com a " + HorseDirector.Name : "Um cavalo na Fazenda Miller", hd.Owned ? "Assobie com B e ela vem, até 250 metros. Montada: W anda, Shift galopa, Espaço salta, B desmonta." : "O velho Miller quer se desfazer da égua. Vende por $250, ou dá de presente a quem ajuda o condado.", hd.Rig.transform.position, hd.Owned ? HorseDirector.Name : "Fazenda Miller");
            if (Discoveries.Sites.Count > 0) Card("Explorar", "Lugares sem placa, longe da estrada. Quem anda a pé ou a cavalo encontra mais.", null, null, Discoveries.FoundCount + " de " + Discoveries.Sites.Count + " descobertas");
            var fm = FarmDirector.I; if (fm != null) { var hens = fm.Yards.FindAll(x => x.kind == CritterKind.Hen); if (hens.Count > 0) { var y = Near(hens, x => LC.G(x.c)); Card("Ajudar nas fazendas", "Trate das galinhas com milho e recolha os ovos do dia: os mercados e a lanchonete compram.", LC.G(y.c), "Galinheiro dos " + y.owner); } }
            { PlaceDef sh = null; foreach (var x in Places.All) if (x.HasCounter && x.resolved && x.IsOpenAt(LC.Hour) && (sh == null || LC.Flat(P, x.counter) < LC.Flat(P, sh.counter))) sh = x; if (sh != null) Card("Comprar e vender", "Comida para a bolsa e dinheiro pela caça, pela pesca e pelos ovos.", sh.counter, sh.displayName, "aberto agora, " + sh.HoursText); }
            { bool night = LC.Hour >= 20f || LC.Hour < 5f; Card("Noite no Cervo Negro", "Sinuca com o Earl a qualquer hora do expediente. Tarde da noite, nos fundos, há lutas com aposta. A polícia não gosta.", WorldMap.Ground(WorldMap.Bar), "Bar Cervo Negro", night ? "movimento agora" : null); }
            { HomeDef h = null; foreach (var x in LcHomes.Defs) if (!x.Owned && (h == null || LC.Flat(P, x.anchor) < LC.Flat(P, h.anchor))) h = x; if (h != null) Card("Ter um lugar seu", "Cama, baú e uma mesa para salvar.", h.anchor, h.name, Economy.Fmt(h.price)); }
            if (Org.Rank >= 1) { var h = Hideouts.NearestOpen(P); if (h != null) Card("Enfrentar a organização", "Um esconderijo ainda de pé. Vá armado e com kits: eles revidam, e depois vêm atrás.", LC.G(h.pos), h.name, Org.Cleared + " de " + Hideouts.Defs.Count + " derrubados"); }

            var g = Flow.In(this, menuPage, 1000f, 600f, PageH); g.T("Rádio da delegacia", 25, UIB.Gold, FontStyle.Bold, 6f); g.T("O que acontece no condado, com ou sem você.", 19, MSoft, FontStyle.Normal, 12f);
            var known = CountyLog.Known(7); if (known.Count == 0) g.T("Nenhuma ocorrência nas últimas horas.", 20, MText);
            foreach (var (c, st) in known) { g.T((c.day == LC.Day ? "Hoje" : c.day == LC.Day - 1 ? "Ontem" : "Dia " + c.day) + "   " + (st >= 3 ? c.caught ? "Resolvido" : "Em aberto" : st == 2 ? "Polícia no local" : "Denúncia"), 18, st >= 3 ? c.caught ? MGreen : MRed : UIB.Gold, FontStyle.Normal, 2f); g.T(c.Text(st), 20, MText, FontStyle.Normal, 14f); }
            g.Rule(); g.T("Você e o condado", 25, UIB.Gold, FontStyle.Bold, 8f); g.T("Reputação: " + Reputation.Standing.ToLowerInvariant() + " (" + Reputation.Value + ")\nPessoas ajudadas: " + (GameEvents.Count("lc_ajudas") + GameEvents.Count("ocorrencias_ajudadas") + GameEvents.Count("rua_resolvidas")) + "\nServiços feitos: " + JobDirector.DoneCount, 20, MText);
        }

        static T Near<T>(List<T> l, Func<T, Vector3> at) { T best = l[0]; float d = float.MaxValue; foreach (var x in l) { float q = LC.Flat(LC.PPos, at(x)); if (q < d) { d = q; best = x; } } return best; }

        // ------------------------------------------------------------------ 3. map

        bool mapWaits;   // opened while the map was still being painted
        void PageMap()
        {
            mapWaits = Minimap.I == null || !Minimap.I.Ready;
            var view = UIB.Place(UIB.Rect(menuPage, "Mapa"), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(980f, PageH)); var bg = view.gameObject.AddComponent<Image>(); bg.color = new Color(0.08f, 0.085f, 0.07f, 1f); bg.raycastTarget = true; view.gameObject.AddComponent<RectMask2D>();
            if (Minimap.I == null || !Minimap.I.Ready) { var t = UIB.Txt(view, "Espera", "O mapa ainda está sendo desenhado.", 22, MSoft, TextAnchor.MiddleCenter, FontStyle.Normal, false); UIB.Stretch(t.rectTransform); }
            else { Minimap.I.Dock(view); view.gameObject.AddComponent<MapDrag>().onPick = (at, name) => { if (Waypoint.Pos.HasValue && LC.Flat(Waypoint.Pos.Value, at) < 30f) Waypoint.Clear(); else Waypoint.Set(at, name); MapSide(); }; }
            MapSide();
        }

        RectTransform mapSide;
        void MapSide()
        {
            if (mapSide != null) { mapSide.gameObject.SetActive(false); Destroy(mapSide.gameObject); } mapSide = UIB.Place(UIB.Rect(menuPage, "Lado"), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(PageW, PageH)); var g = Flow.In(this, mapSide, 1000f, 600f, PageH);
            var p = LC.PPos; var loc = WorldMap.LocationAt(p); WorldMap.NearestRoad(LC.V2(p), out var road);
            g.T("Você está em", 20, UIB.Gold, FontStyle.Normal, 2f); g.T(loc != null ? loc.display : road != null ? road.name : "Mata fechada", 30, MText, FontStyle.Bold, 4f); g.T("Região: " + LC.AreaName(LC.AreaOf(p)) + (road != null && loc != null ? "   ·   estrada mais perto: " + road.name : ""), 19, MSoft, FontStyle.Normal, 10f); g.Rule();
            var mm = MissionManager.I; var mk = mm != null ? mm.MarkerPos : null; g.T("Missão principal", 20, UIB.Gold, FontStyle.Normal, 2f); g.T(mk.HasValue ? mm.ObjectiveText + "\n<color=#a39c8d>" + Where(mk.Value) + "</color>" : "Sem ponto marcado nesta etapa.", 21, MText, FontStyle.Normal, 10f);
            var j = JobDirector.Active; var jm = JobDirector.Marker; if (j != null && jm.HasValue) { g.T("Serviço", 20, MBlue, FontStyle.Normal, 2f); g.T(JobDirector.Objective + "\n<color=#a39c8d>" + Where(jm.Value) + "</color>", 21, MText, FontStyle.Normal, 10f); }
            if (Waypoint.Pos.HasValue) { g.T("Sua marca", 20, MBlue, FontStyle.Normal, 2f); g.T(Waypoint.Name + "\n<color=#a39c8d>" + Where(Waypoint.Pos.Value) + "</color>", 21, MText, FontStyle.Normal, 8f); g.B("Apagar a marca", 200f, () => { Waypoint.Clear(); MapSide(); }); }
            g.Rule(); g.T("Legenda", 20, UIB.Gold, FontStyle.Normal, 8f);
            void Key(Color c, string s, bool arrow = false) { var i = UIB.Img(g.c, "K", c, arrow ? null : UIB.Round); UIB.Place(i.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(g.x + 2f, -g.y - 6f), new Vector2(13f, 13f)); if (arrow) i.rectTransform.localRotation = Quaternion.Euler(0, 0, 0); g.T(s, 19, MText, FontStyle.Normal, 6f, 30f); }
            Key(new Color(1f, 0.95f, 0.85f), "Você (a ponta mostra para onde olha)"); Key(UIB.Gold, "Objetivo da missão principal"); Key(MBlue, "Serviço em andamento ou a sua marca"); Key(new Color(0.95f, 0.78f, 0.4f), "Comércio e oficinas"); Key(new Color(0.55f, 0.85f, 0.5f), "Descobertas que você já fez");
            g.T("Arraste para mover, use a roda do mouse para aproximar e clique para marcar um lugar.", 19, MSoft, FontStyle.Normal, 6f);
        }

        // ------------------------------------------------------------------ 4. bag and condition

        void PageBag()
        {
            var p = PlayerController.I; if (p == null) return;
            // ---- condition
            var a = Flow.In(this, menuPage, 0f, 470f, PageH); a.T("Condição", 25, UIB.Gold, FontStyle.Bold, 12f); float hp = p.health / Mathf.Max(1f, p.maxHealth);
            a.Bar("Saúde", hp > 0.85f ? "bem" : hp > 0.5f ? "machucado" : hp > 0.25f ? "ferido" : "muito ferido", hp, new Color(0.76f, 0.24f, 0.18f));
            if (Needs.Mode != HungerMode.Off) { a.Bar("Saciedade", Needs.StateName.ToLowerInvariant() + " (" + Mathf.RoundToInt(Needs.Satiety) + "%)", Needs.Satiety / 100f, Needs.State > 0 ? new Color(0.88f, 0.6f, 0.25f) : new Color(0.62f, 0.72f, 0.45f)); a.T(Needs.State == 2 ? "Faminto: o fôlego volta bem mais devagar." : Needs.State == 1 ? "Com fome: o fôlego volta mais devagar." : "Bem alimentado: fôlego normal.", 19, MSoft, FontStyle.Normal, 10f); }
            else a.T("A fome está desligada nas opções da pausa.", 19, MSoft, FontStyle.Normal, 10f);
            bool heal = p.Inv.Medkits > 0 && hp < 0.99f; a.T("Kits médicos: " + p.Inv.Medkits, 21, MText, FontStyle.Normal, 8f); a.B(hp >= 0.99f ? "Saúde cheia" : p.Inv.Medkits == 0 ? "Sem kits médicos" : "Usar um kit  [H]", 260f, () => { p.HealFromMenu(); ShowTab(3); }, heal); a.Rule();
            a.T("Dinheiro: <color=#dcb873>" + Economy.Fmt(Economy.Money) + "</color>", 23, MText, FontStyle.Normal, 6f); a.T("Reputação: " + Reputation.Standing.ToLowerInvariant() + " (" + Reputation.Value + ")", 20, MText, FontStyle.Normal, 6f);
            var tr = Vehicle.PlayerTruck; if (tr != null) { a.Rule(); a.T("Caminhonete", 21, MText, FontStyle.Bold, 8f); a.Bar("Combustível", Mathf.CeilToInt(tr.Fuel) + "%", tr.Fuel / 100f, tr.Fuel < 20f ? MRed : UIB.Gold); a.Bar("Estado", Mathf.CeilToInt(tr.Condition) + "%", tr.Condition / 100f, tr.Condition < 35f ? MRed : new Color(0.6f, 0.66f, 0.72f)); a.T("Está " + Where(tr.transform.position) + ".", 19, MSoft, FontStyle.Normal, 6f); }

            // ---- food
            var b = Flow.In(this, menuPage, 490f, 590f, PageH); b.T("Comida", 25, UIB.Gold, FontStyle.Bold, 6f); int food = Needs.TotalEdible; bool full = Needs.Mode == HungerMode.Off || Needs.Satiety >= 95f;
            b.T(food == 0 ? "A bolsa está vazia. Lanchonetes, mercados e o Posto Cedro vendem comida." : full ? "Sem fome agora: guarde para depois." : "Coma daqui mesmo, um item por clique.", 19, MSoft, FontStyle.Normal, 10f);
            if (food > 0) b.B("Comer o que cai melhor  [G]", 320f, () => { Needs.Eat(); ShowTab(3); }, !full);
            foreach (var f in Food.All)
            {
                int n = Needs.Count(f.id); if (n <= 0 || !f.edible) continue; var it = f; b.Rule(12f); float y0 = b.y; b.T(f.name + "   <color=#dcb873>" + n + "</color><size=17><color=#a39c8d> de " + f.max + "</color></size>", 21, MText, FontStyle.Bold, 2f, 0f, 390f);
                int gain = Mathf.RoundToInt(Mathf.Min(f.satiety, 100f - Needs.Satiety)); b.T("Sacia " + f.satiety + (Needs.Mode == HungerMode.Off || full ? "" : gain < f.satiety ? ", agora aproveita " + gain : ", vai a " + Mathf.RoundToInt(Needs.Satiety + gain) + "%") + ". " + f.desc, 18, MSoft, FontStyle.Normal, 4f, 0f, 390f);
                float y1 = b.y; b.y = y0 + 2f; b.B("Comer", 120f, () => { Needs.Eat(it.id); ShowTab(3); }, !full, 40f, b.w - 120f); b.y = Mathf.Max(y1, b.y);
            }

            // ---- arms and things
            var c = Flow.In(this, menuPage, 1100f, 500f, PageH); c.T("Armas", 25, UIB.Gold, FontStyle.Bold, 8f); int guns = 0;
            if (p.Weapons != null) for (int w = 0; w < WeaponCatalog.Count; w++) { if (!p.Weapons.Owns(w)) continue; guns++; var g = p.Weapons.Slot(w); c.T(g.DisplayName + "   <size=18><color=#a39c8d>tecla " + (w + 1) + "</color></size>", 21, MText, FontStyle.Bold, 2f); c.T(g.Mag + " de " + g.MagSize + " no pente, " + g.Reserve + " na reserva (" + g.AmmoName + ")", 19, g.Mag + g.Reserve == 0 ? MRed : MSoft, FontStyle.Normal, 8f); }
            if (guns == 0) c.T("Nenhuma arma.", 20, MSoft);
            c.Rule(); c.T("Itens da investigação", 25, UIB.Gold, FontStyle.Bold, 8f); if (p.Inv.Items.Count == 0) c.T("Nada especial na mochila.", 20, MSoft);
            foreach (var it in p.Inv.Items) { c.T(it.name, 21, MText, FontStyle.Bold, 2f); c.T(it.description, 18, MSoft, FontStyle.Normal, 10f); }
            bool any = false; foreach (var f in Food.All) { int n = Needs.Count(f.id); if (n <= 0 || f.edible) continue; if (!any) { any = true; c.Rule(); c.T("Pesca, caça e venda", 25, UIB.Gold, FontStyle.Bold, 8f); } c.T(f.name + "   <color=#dcb873>" + n + "</color>" + (f.sell > 0 ? "   <size=18><color=#a39c8d>vende a " + Economy.Fmt(f.sell) + "</color></size>" : ""), 20, MText, FontStyle.Normal, 6f); }
        }

        // ------------------------------------------------------------------ 5. cases and documents

        void PageCases()
        {
            var a = Flow.In(this, menuPage, 0f, 520f, PageH); a.T("Casos", 25, UIB.Gold, FontStyle.Bold, 8f); var seen = new List<CaseInfo>(); foreach (var c in Cases.All) if (c.status != CaseStatus.Hidden) seen.Add(c); caseSel = Mathf.Clamp(caseSel, 0, Mathf.Max(0, seen.Count - 1));
            if (seen.Count == 0) a.T("Nenhum caso aberto ainda. Leia documentos, examine cenas e converse com os moradores.", 20, MSoft);
            for (int i = 0; i < seen.Count; i++) { int k = i; var b = a.B(seen[i].title, a.w, () => { caseSel = k; ShowTab(4); }, true, 44f); var t = b.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; t.rectTransform.offsetMin = new Vector2(16, 0); t.color = i == caseSel ? UIB.Gold : seen[i].status == CaseStatus.Solved ? MGreen : MText; }
            var p = PlayerController.I; int count = p != null ? p.Inv.CollectibleCount() : 0; a.Rule(); a.T("Documentos   <size=19><color=#a39c8d>" + count + " de " + StoryContent.CollectibleTotal + " colecionáveis</color></size>", 25, UIB.Gold, FontStyle.Bold, 8f);
            if (p == null || p.Inv.Docs.Count == 0) a.T("Nenhum documento lido ainda.", 20, MSoft);
            else for (int i = p.Inv.Docs.Count - 1; i >= 0; i--)   // the last one read comes first
                {
                    var d = StoryContent.Doc(p.Inv.Docs[i]); if (d == null) continue; var b = a.B(d.title, a.w, () => { journal.gameObject.SetActive(false); ShowDocument(d, () => { journal.gameObject.SetActive(true); journalOpenFrame = Time.frameCount; }); }, true, 42f); var t = b.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; t.rectTransform.offsetMin = new Vector2(16, 0);
                }
            var g = Flow.In(this, menuPage, 540f, 1060f, PageH); if (seen.Count > 0) g.T(Cases.Describe(seen[caseSel]), 21, MText); else g.T("Escolha um caso ou um documento à esquerda.", 21, MSoft);
        }

        // ------------------------------------------------------------------ 6. tips

        void PageTips()
        {
            var l = Tip.Known(); int half = (l.Count + 1) / 2;
            for (int c = 0; c < 2; c++)
            {
                var f = Flow.In(this, menuPage, c * 810f, 790f, PageH); if (c == 0) f.T("As dicas aparecem conforme você encontra cada coisa.", 20, MSoft, FontStyle.Normal, 8f);
                for (int i = c * half; i < Mathf.Min(l.Count, (c + 1) * half); i++) { if (f.y > 40f) f.Rule(12f); f.T(l[i].title, 23, UIB.Gold, FontStyle.Bold, 4f); f.T(l[i].text, 20, MText, FontStyle.Normal, 8f); }
                if (c == 1 && l.Count < Tip.All.Length) { f.Rule(12f); f.T("Ainda há " + (Tip.All.Length - l.Count) + " por descobrir.", 20, MSoft); }
            }
        }

        // ------------------------------------------------------------------ the job on the screen and the blue marker

        Text jobText; RectTransform mark2, compass2; Text mark2Dist; CanvasGroup mark2Group;
        void BuildSecondary(RectTransform objective)
        {
            jobText = UIB.Txt(objective, "Servico", "", 19, MBlue, TextAnchor.UpperLeft); UIB.Place(jobText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(14, -90), new Vector2(600, 60));
            mark2 = UIB.Place(UIB.Rect(hud, "Marca"), new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(30, 30)); mark2Group = mark2.gameObject.AddComponent<CanvasGroup>(); var d = UIB.Img(mark2, "Ponto", MBlue, UIB.Round); d.type = Image.Type.Simple; UIB.Place(d.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(13, 13));
            mark2Dist = UIB.Txt(mark2, "Dist", "", 16, MBlue, TextAnchor.UpperCenter); UIB.Place(mark2Dist.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 1), new Vector2(0, 2), new Vector2(120, 22)); mark2.gameObject.SetActive(false);
            var c = UIB.Img(compassStrip, "Marca", MBlue, UIB.Round); c.type = Image.Type.Simple; compass2 = UIB.Place(c.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -10), new Vector2(9, 9)); compass2.gameObject.SetActive(false);
        }

        void UpdateSecondary(PlayerController p, float yaw, bool overlay)
        {
            if (jobText == null) return; if (Time.frameCount % 10 == 0) { Waypoint.Tick(p.transform.position); string s = JobDirector.Active != null ? "Serviço: " + JobDirector.Objective : ""; if (jobText.text != s) jobText.text = s; jobText.rectTransform.anchoredPosition = new Vector2(14, -34f - objText.preferredHeight); }
            var w = Waypoint.Shown; bool on = w.HasValue; if (on) w = RoadGuide.Next(p.transform.position, w.Value); compass2.gameObject.SetActive(on); mark2.gameObject.SetActive(on && !overlay); if (!on) return; Vector3 to = w.Value - p.transform.position; float d = Mathf.Clamp(Mathf.DeltaAngle(yaw, Mathf.Atan2(to.x, to.z) * Mathf.Rad2Deg), -98f, 98f); compass2.anchoredPosition = new Vector2(d / 90f * 300f, -10f); UpdateMarker(mark2, mark2Dist, mark2Group, p, w.Value);
        }
    }

    /// <summary>Drag, wheel and click over the map of the menu.</summary>
    public class MapDrag : MonoBehaviour, IDragHandler, IScrollHandler, IPointerClickHandler
    {
        public Action<Vector3, string> onPick; float dragged = -1f;
        public void OnDrag(PointerEventData e) { dragged = Time.unscaledTime; float k = GetComponentInParent<Canvas>().rootCanvas.scaleFactor; Minimap.I?.Pan(e.delta / Mathf.Max(0.01f, k)); }
        public void OnScroll(PointerEventData e) => Minimap.I?.Zoom(e.scrollDelta.y > 0f ? 1.18f : 1f / 1.18f, e.position);
        public void OnPointerClick(PointerEventData e) { if (Time.unscaledTime - dragged < 0.2f || Minimap.I == null) return; if (!Minimap.I.Pick(e.position, out Vector3 at, out string n)) return; onPick?.Invoke(at, n); }
    }

    /// <summary>1.0: one tip of the menu, shown from the moment the player meets what it is about (a flag of the story remembers it).</summary>
    public class Tip
    {
        public string id, title, text; public Func<bool> met;
        static bool Close(Vector3 at, float r) => LC.Flat(LC.PPos, at) < r;

        public static readonly Tip[] All =
        {
            new Tip { id = "menu", title = "Este menu", text = "Tab abre e fecha. As setas ou os números de 1 a 6 trocam de página. Dourado é a história; azul é opcional ou foi você quem marcou.", met = () => true },
            new Tip { id = "missao", title = "Seguir a investigação", text = "O objetivo fica no alto da tela e o losango dourado aponta o lugar. Perdeu o fio? A página Campanha diz a etapa, a distância e o motivo. Sair da região não cancela a missão.", met = () => true },
            new Tip { id = "casos", title = "Casos e depoimentos", text = "Leia papéis, examine cenas e converse. Quando um depoimento não bate com uma prova, apresente a prova certa no interrogatório.", met = () => PlayerController.I.Inv.Docs.Count > 1 || Cases.All.Count > 0 && GameEvents.Has("mission_done_intro") },
            new Tip { id = "arma", title = "Armas e munição", text = "Q saca e guarda; 1, 2 e 3 escolhem. Mire com o botão direito e recarregue com R antes de entrar. Arma na mão assusta moradores e chama a polícia.", met = () => PlayerController.I.Weapons != null && PlayerController.I.Weapons.Current != null },
            new Tip { id = "cura", title = "Ferimentos", text = "H usa um kit médico. Balcões de armas vendem kits, e há alguns em casas e esconderijos.", met = () => PlayerController.I.health < PlayerController.I.maxHealth * 0.7f },
            new Tip { id = "fome", title = "Comer", text = "A fome não mata, mas deixa o fôlego voltar mais devagar. Coma pela Mochila ou com G. Uma refeição quente vale mais do que três salgadinhos. O ritmo da fome muda nas opções da pausa.", met = () => Needs.Mode != HungerMode.Off && (Needs.Satiety < 75f || Needs.TotalEdible > 0) },
            new Tip { id = "comercio", title = "Comprar e vender", text = "Fale no balcão enquanto houver alguém atendendo; cada lugar tem horário. O Mercado Lane e o Mercadinho Cedro compram carne, couro, peixe e ovos.", met = () => { foreach (var kv in Shops.Counters) if (kv.Value != null && Close(kv.Value.transform.position, 14f)) return true; return false; } },
            new Tip { id = "caminhonete", title = "A caminhonete", text = "Espaço é o freio de mão, F acende os faróis e V muda a câmera. Batidas gastam o motor. Postos vendem combustível; oficinas consertam e buscam a caminhonete onde ela estiver.", met = () => PlayerController.I.InVehicle },
            new Tip { id = "estrada", title = "Tanque na reserva", text = "O Posto Ashford e o Posto Cedro têm bombas. Um galão na mochila tira você do aperto longe da cidade.", met = () => Vehicle.PlayerTruck != null && Vehicle.PlayerTruck.Fuel < 35f },
            new Tip { id = "pesca", title = "Pescar", text = "Segure o botão do mouse para arremessar mais longe. Fisgue só quando a boia afundar de vez. Na briga, recolha quando o peixe cansar e solte quando a linha apertar. Amanhecer e fim de tarde rendem mais.", met = () => { if (Needs.Count(FishingDirector.RodId) > 0) return true; if (FishingDirector.I != null) foreach (var s in FishingDirector.I.Spots) if (Close(s.stand, 30f)) return true; return false; } },
            new Tip { id = "cavalo", title = "O cavalo", text = "Chegue devagar e use E. Montado: W trota e depois galopa curto, Shift galopa, C mantém o passo, Espaço salta cercas, B desmonta. A pé, B assobia.", met = () => HorseDirector.I != null && (HorseDirector.I.Owned || HorseDirector.I.Rig != null && Close(HorseDirector.I.Rig.transform.position, 30f)) },
            new Tip { id = "caca", title = "Caçar", text = "Cervos ouvem passos e correm de tiros. Aproxime-se agachado e atire uma vez só, com o rifle. Use E no animal para tirar carne e couro. Lobos atacam em grupo: não corra em campo aberto.", met = () => { if (Needs.Count(Food.Venison.id) + Needs.Count(Food.DeerHide.id) > 0) return true; if (FaunaDirector.I != null) foreach (var a in FaunaDirector.I.Animals) if (a != null && Close(a.transform.position, 60f)) return true; return false; } },
            new Tip { id = "fazenda", title = "Fazendas", text = "Milho no chão junta as galinhas; os ovos do dia são de quem trata delas. Atirar nos animais custa caro na reputação.", met = () => { if (FarmDirector.I != null) foreach (var y in FarmDirector.I.Yards) if (Close(LC.G(y.c), 40f)) return true; return false; } },
            new Tip { id = "servicos", title = "Quadros de avisos", text = "Um serviço por vez, sem prazo. O andamento aparece em azul, debaixo do objetivo da história, e dá para desistir pela página Atividades.", met = () => { if (JobDirector.Active != null || GameEvents.Has("viu_quadro")) return true; if (JobDirector.I != null) foreach (var b in JobDirector.I.Boards) if (Close(b.pos, 16f)) return true; return false; } },
            new Tip { id = "noite", title = "A noite", text = "Escurece por volta das oito. F acende a lanterna. Z dorme até de manhã na caminhonete ou numa cama sua, com o jogo salvo.", met = () => LC.Hour >= 20f || LC.Hour < 5f },
            new Tip { id = "reputacao", title = "Reputação", text = "Ajudar abre portas e pode até render presentes; crimes e omissão fecham balcões. O que dizem de você muda o jeito como os moradores cumprimentam.", met = () => Reputation.Value != 0 },
            new Tip { id = "policia", title = "Procurado", text = "Alguém viu e telefonou. Guarde a arma, saia da vista e espere: sem ver você por um tempo, a polícia desiste. Resistir piora tudo.", met = () => LawDirector.I != null && LawDirector.I.Wanted > 0 },
            new Tip { id = "crimes", title = "Crimes na estrada", text = "Assaltos acontecem com ou sem você. Dá para intervir, chamar a polícia, conversar ou passar reto. Quem foge de carro costuma ir longe.", met = () => GameEvents.Count("lc_eventos") > 0 },
            new Tip { id = "organizacao", title = "A organização", text = "Quanto mais você atrapalha, mais ela procura você, primeiro na região onde o viu pela última vez. Papéis nos esconderijos revelam quem manda.", met = () => Org.Heat > 0 || Org.Know > 0 },
            new Tip { id = "descobertas", title = "Lugares escondidos", text = "O que você encontra fica verde no mapa. Procure trilhas sem placa, fumaça e telhados no meio da mata.", met = () => Discoveries.FoundCount > 0 },
        };

        public static List<Tip> Known() { var l = new List<Tip>(); foreach (var t in All) if (t.id == "menu" || t.id == "missao" || GameEvents.Has("dica_" + t.id)) l.Add(t); return l; }

        /// <summary>Looks at a couple of tips a second and unlocks at most one, never in the middle of a fight.</summary>
        static int next; static float wait;
        public static void Tick(float dt)
        {
            wait -= dt; if (wait > 0f || !LC.Playing || PlayerController.I == null || SaveSystem.Restoring) return; wait = 0.5f; var mm = MissionManager.I; if (mm == null || !mm.Started) return;
            for (int i = 0; i < 2; i++)
            {
                next = (next + 1) % All.Length; var t = All[next]; string flag = "dica_" + t.id; if (GameEvents.Has(flag)) continue; bool ok; try { ok = t.met(); } catch { ok = false; } if (!ok) continue;
                GameEvents.SetFlag(flag); if (t.id != "menu" && t.id != "missao" && !SmokeTest.Requested) { UIManager.I?.Notify("Dica nova no menu (Tab): " + t.title); wait = 12f; } return;
            }
        }
    }
}
