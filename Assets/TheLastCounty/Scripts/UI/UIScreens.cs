using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    public partial class UIManager
    {
        // loading
        RectTransform loading; Image loadFill; Text loadText, loadTip;
        // menu
        RectTransform menu, controlsPanel, storiesPanel, storiesList; Button diffBtn, continueBtn; Text saveInfo;
        // pause
        RectTransform pause; Button invertBtn;
        // journal
        RectTransform journal; Text jMissions, jInventory, jDocsTitle; RectTransform jDocsList; bool journalOpen; int journalOpenFrame;
        // document
        RectTransform docPanel; Text docTitle, docBody; Action docClose; bool docOpen; int docOpenFrame;
        string[] docPages; int docPage; Button docPrev, docNext; Text docPageLabel;
        // dialogue
        public bool DialogueOpen => dlgOpen;
        RectTransform dialog; Text dlgSpeaker, dlgText; DialogueLine[] dlgLines; int dlgIndex; float dlgChars; Action dlgDone; bool dlgOpen; int dlgOpenFrame;
        // death / ending
        RectTransform death, ending; Text endingStats;

        static readonly string[] Tips =
        {
            "Dica: agachar (Ctrl) faz menos barulho e deixa você mais difícil de ver.",
            "Dica: tiros na cabeça causam o dobro de dano.",
            "Dica: a lanterna (F) ajuda à noite, mas também chama atenção.",
            "Dica: use o ataque corpo a corpo (V) para atordoar inimigos próximos.",
            "Dica: o Diário (Tab) guarda os documentos que você leu.",
            "Dica: no diário, a aba Casos e evidências reúne depoimentos — procure o que não bate.",
            "Dica: num interrogatório, apresente a evidência certa para expor uma mentira.",
            "Dica: aperte H para usar um kit médico.",
        };

        RectTransform FullPanel(string name, Color c)
        {
            var rt = UIB.Stretch(UIB.Rect(root, name));
            var bg = rt.gameObject.AddComponent<Image>();
            bg.color = c; bg.raycastTarget = true;
            return rt;
        }

        void BuildScreens()
        {
            // ---------------- dialogue
            dialog = UIB.Place(UIB.Rect(root, "Dialogue"), new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 60), new Vector2(1200, 200));
            var dbg = dialog.gameObject.AddComponent<Image>(); dbg.sprite = UIB.Round; dbg.type = Image.Type.Sliced; dbg.color = new Color(0.04f, 0.035f, 0.03f, 0.88f);
            var dbtn = dialog.gameObject.AddComponent<Button>(); dbtn.transition = Selectable.Transition.None; dbtn.onClick.AddListener(AdvanceDialogue);
            dlgSpeaker = UIB.Txt(dialog, "Speaker", "", 26, UIB.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIB.Place(dlgSpeaker.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -20), new Vector2(1100, 34));
            dlgText = UIB.Txt(dialog, "Text", "", 27, new Color(0.95f, 0.93f, 0.88f), TextAnchor.UpperLeft);
            UIB.Place(dlgText.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(36, -60), new Vector2(1130, 120));
            var dh = UIB.Txt(dialog, "Hint", "[E] / [Espaço] / clique — continuar", 16, new Color(0.7f, 0.67f, 0.6f), TextAnchor.LowerRight);
            UIB.Place(dh.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-24, 12), new Vector2(500, 24));
            dialog.gameObject.SetActive(false);

            // ---------------- document
            docPanel = FullPanel("Document", new Color(0, 0, 0, 0.72f));
            var paper = UIB.Img(docPanel, "Paper", UIB.Paper, UIB.Round);
            UIB.Place(paper.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 10), new Vector2(900, 900));
            docTitle = UIB.Txt(paper.rectTransform, "Title", "", 34, UIB.Ink, TextAnchor.UpperCenter, FontStyle.Bold, false);
            UIB.Place(docTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(800, 50));
            var line = UIB.Img(paper.rectTransform, "Line", new Color(0.3f, 0.22f, 0.15f, 0.6f));
            UIB.Place(line.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -100), new Vector2(760, 2));
            docBody = UIB.Txt(paper.rectTransform, "Body", "", 25, UIB.Ink, TextAnchor.UpperLeft, FontStyle.Normal, false);
            UIB.Place(docBody.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(780, 720));
            docBody.lineSpacing = 1.1f;
            // a long text shrinks a little to stay on the paper instead of running off it
            docBody.resizeTextForBestFit = true; docBody.resizeTextMinSize = 17; docBody.resizeTextMaxSize = 25;
            UIB.Btn(docPanel, "Fechar  [Esc]", new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(260, 54), CloseDocument, 22);
            // pages ('\f' in a document's text): ◀ / ▶ under the paper, E or → turns forward
            docPrev = UIB.Btn(docPanel, "Página anterior", new Vector2(0.5f, 0), new Vector2(-330, 40), new Vector2(260, 54), () => TurnPage(-1), 20);
            docNext = UIB.Btn(docPanel, "Próxima página  [E]", new Vector2(0.5f, 0), new Vector2(330, 40), new Vector2(260, 54), () => TurnPage(1), 20);
            docPageLabel = UIB.Txt(paper.rectTransform, "Page", "", 18, UIB.Ink, TextAnchor.LowerRight, FontStyle.Italic, false);
            UIB.Place(docPageLabel.rectTransform, new Vector2(1, 0), new Vector2(1, 0), new Vector2(-50, 28), new Vector2(300, 26));
            docPanel.gameObject.SetActive(false);

            // ---------------- journal
            journal = FullPanel("Journal", new Color(0.02f, 0.02f, 0.02f, 0.9f));
            var jt = UIB.Txt(journal, "Title", "DIÁRIO DE INVESTIGAÇÃO", 40, UIB.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            UIB.Place(jt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -40), new Vector2(1200, 60));
            var c1 = Column(journal, "MISSÕES", -600); jMissions = ColumnText(c1);
            var c2 = Column(journal, "INVENTÁRIO", 0); jInventory = ColumnText(c2);
            var c3 = Column(journal, "DOCUMENTOS", 600);
            jDocsTitle = c3.Find("Header").GetComponent<Text>();
            jDocsList = UIB.Place(UIB.Rect(c3, "List"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -60), new Vector2(520, 700));
            UIB.Btn(journal, "Voltar  [Tab]", new Vector2(0.5f, 0), new Vector2(0, 50), new Vector2(300, 56), () => ToggleJournal(false), 22);
            // the food in the bag, to pick what to eat (the same window as G)
            UIB.Btn(journal, "Comer…  [G]", new Vector2(0.5f, 0), new Vector2(360, 50), new Vector2(300, 56), () => { ToggleJournal(false); Needs.OpenPicker(); }, 22);
            BuildJournalCases();
            journal.gameObject.SetActive(false);

            // ---------------- pause
            pause = FullPanel("Pause", new Color(0, 0, 0, 0.78f));
            var pt = UIB.Txt(pause, "Title", "PAUSADO", 64, new Color(0.95f, 0.92f, 0.85f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIB.Place(pt.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -120), new Vector2(800, 90));
            float y = 230;
            UIB.Btn(pause, "Continuar", new Vector2(0.5f, 0.5f), new Vector2(-380, y), new Vector2(380, 60), () => GameManager.I.SetPaused(false));
            UIB.Btn(pause, "Diário / Inventário", new Vector2(0.5f, 0.5f), new Vector2(-380, y - 80), new Vector2(380, 60), () => { GameManager.I.SetPaused(false); ToggleJournal(true); });
            UIB.Btn(pause, "Salvar jogo", new Vector2(0.5f, 0.5f), new Vector2(-380, y - 160), new Vector2(380, 60), () => SaveSystem.SaveNow(true));
            UIB.Btn(pause, "Carregar esta história", new Vector2(0.5f, 0.5f), new Vector2(-380, y - 240), new Vector2(380, 60), () => GameManager.I.LoadSaved(), 24);
            UIB.Btn(pause, "Recomeçar do início", new Vector2(0.5f, 0.5f), new Vector2(-380, y - 320), new Vector2(380, 60), () => GameManager.I.Restart());
            UIB.Btn(pause, "Salvar e sair", new Vector2(0.5f, 0.5f), new Vector2(-380, y - 400), new Vector2(380, 60), () => GameManager.I.Quit());
            var ot = UIB.Txt(pause, "OptTitle", "OPÇÕES", 28, UIB.Gold, TextAnchor.MiddleLeft, FontStyle.Bold);
            UIB.Place(ot.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0, 0.5f), new Vector2(0, y + 10), new Vector2(600, 40));
            UIB.MakeSlider(pause, "Sensibilidade do mouse", new Vector2(0.5f, 0.5f), new Vector2(320, y - 50), 0.2f, 3f, GameInput.MouseSensitivity, v => { GameInput.MouseSensitivity = v; PlayerPrefs.SetFloat("sens", v); });
            UIB.MakeSlider(pause, "Volume geral", new Vector2(0.5f, 0.5f), new Vector2(320, y - 110), 0f, 1f, AudioManager.MasterVolume, v => { AudioManager.MasterVolume = v; PlayerPrefs.SetFloat("vol", v); });
            UIB.MakeSlider(pause, "Música", new Vector2(0.5f, 0.5f), new Vector2(320, y - 170), 0f, 1f, AudioManager.MusicVolume, v => { AudioManager.MusicVolume = v; PlayerPrefs.SetFloat("music", v); });
            UIB.MakeSlider(pause, "Efeitos", new Vector2(0.5f, 0.5f), new Vector2(320, y - 230), 0f, 1f, AudioManager.SfxVolume, v => { AudioManager.SfxVolume = v; PlayerPrefs.SetFloat("sfx", v); });
            UIB.MakeSlider(pause, "Vozes (diálogos)", new Vector2(0.5f, 0.5f), new Vector2(-380, y - 480), 0f, 1f, Voice.Volume, v => { Voice.Volume = v; PlayerPrefs.SetFloat("voice", v); });
            invertBtn = UIB.Btn(pause, InvertLabel(), new Vector2(0.5f, 0.5f), new Vector2(320, y - 300), new Vector2(620, 50), () => { GameInput.InvertY = !GameInput.InvertY; PlayerPrefs.SetInt("invert", GameInput.InvertY ? 1 : 0); UIB.SetLabel(invertBtn, InvertLabel()); }, 22);
            gfxBtn = UIB.Btn(pause, GfxLabel(), new Vector2(0.5f, 0.5f), new Vector2(320, y - 370), new Vector2(620, 50), () => { GraphicsQuality.Cycle(); UIB.SetLabel(gfxBtn, GfxLabel()); }, 22);
            capBtn = UIB.Btn(pause, GraphicsQuality.FrameCapLabel, new Vector2(0.5f, 0.5f), new Vector2(320, y - 580), new Vector2(620, 50), () => { GraphicsQuality.CycleFrameCap(); UIB.SetLabel(capBtn, GraphicsQuality.FrameCapLabel); }, 22);
            // hunger belongs to the open story (saved with it): Light by default, Normal or Off on request
            hungerBtn = UIB.Btn(pause, Needs.ModeLabel, new Vector2(0.5f, 0.5f), new Vector2(320, y - 440), new Vector2(620, 50), () => { Needs.CycleMode(); UIB.SetLabel(hungerBtn, Needs.ModeLabel); SaveSystem.RequestAutosave(); }, 22);
            // character bodies: the new Rocketbox cast or the original models (fallback); takes effect when the story is loaded again
            castBtn = UIB.Btn(pause, CastLabel(), new Vector2(0.5f, 0.5f), new Vector2(320, y - 510), new Vector2(620, 50), () =>
            {
                CharacterModels.NewCast = !CharacterModels.NewCast; UIB.SetLabel(castBtn, CastLabel());
                UIManager.I?.Notify("Personagens " + (CharacterModels.NewCast ? "novos" : "clássicos") + ": use \"Carregar esta história\" para aplicar");
            }, 22);
            var ph = UIB.Txt(pause, "Controls", ControlsText(), 19, new Color(0.75f, 0.72f, 0.66f), TextAnchor.UpperCenter);
            UIB.Place(ph.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 40), new Vector2(1500, 110));
            pause.gameObject.SetActive(false);

            // ---------------- death
            death = FullPanel("Death", new Color(0.15f, 0f, 0f, 0.55f));
            var dt = UIB.Txt(death, "Title", "VOCÊ MORREU", 90, new Color(0.85f, 0.1f, 0.05f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIB.Place(dt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 40), new Vector2(1400, 130));
            var ds = UIB.Txt(death, "Sub", "O condado cobra seu preço... voltando ao último ponto de controle.", 26, new Color(0.9f, 0.85f, 0.8f), TextAnchor.MiddleCenter, FontStyle.Italic);
            UIB.Place(ds.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -50), new Vector2(1400, 50));
            death.gameObject.SetActive(false);

            // ---------------- ending
            ending = FullPanel("Ending", new Color(0.01f, 0.01f, 0.012f, 0.96f));
            var et = UIB.Txt(ending, "Title", "THE LAST COUNTY", 72, UIB.Gold, TextAnchor.MiddleCenter, FontStyle.Bold);
            UIB.Place(et.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -110), new Vector2(1400, 100));
            var ep = UIB.Txt(ending, "Epilogue",
                "A quadrilha da Rota 9 caiu. Ray Tolliver e Eli Marsh vão a julgamento; o caderno de Lyle Dawes fechou o caso.\n" +
                "O Padre Moore teve enfim um enterro digno. Tom Reyes voltou à ronda — e ao café do Hank.\n" +
                "Daniel Pruitt chegou em casa de muletas. Caleb Hale dormiu entre os pais pela primeira vez em uma semana.\n" +
                "E numa sexta-feira, Silas Crane voltou a sentar na mesa da janela do bar, como a Ada pediu.",
                26, new Color(0.9f, 0.87f, 0.8f), TextAnchor.UpperCenter, FontStyle.Italic);
            UIB.Place(ep.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -220), new Vector2(1400, 200));
            endingStats = UIB.Txt(ending, "Stats", "", 26, new Color(0.95f, 0.93f, 0.88f), TextAnchor.UpperCenter);
            UIB.Place(endingStats.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 1), new Vector2(0, 40), new Vector2(900, 300));
            UIB.Btn(ending, "Continuar explorando", new Vector2(0.5f, 0), new Vector2(-420, 90), new Vector2(380, 62), () => GameManager.I.ContinueAfterEnding());
            UIB.Btn(ending, "Jogar novamente", new Vector2(0.5f, 0), new Vector2(0, 90), new Vector2(380, 62), () => GameManager.I.Restart());
            UIB.Btn(ending, "Sair", new Vector2(0.5f, 0), new Vector2(420, 90), new Vector2(380, 62), () => GameManager.I.Quit());
            ending.gameObject.SetActive(false);

            // ---------------- main menu
            menu = UIB.Stretch(UIB.Rect(root, "Menu"));
            var shade = UIB.Img(menu, "Shade", new Color(0, 0, 0, 1f), UIB.Vignette(new Color(0, 0, 0)));
            UIB.Stretch(shade.rectTransform); shade.raycastTarget = true;
            var left = UIB.Img(menu, "Left", new Color(0, 0, 0, 0.55f));
            left.rectTransform.anchorMin = new Vector2(0, 0); left.rectTransform.anchorMax = new Vector2(0, 1);
            left.rectTransform.pivot = new Vector2(0, 0.5f); left.rectTransform.sizeDelta = new Vector2(760, 0); left.rectTransform.anchoredPosition = Vector2.zero;
            var mt = UIB.Txt(menu, "Title", "THE LAST\nCOUNTY", 104, new Color(0.93f, 0.9f, 0.82f), TextAnchor.UpperLeft, FontStyle.Bold);
            UIB.Place(mt.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(110, -110), new Vector2(700, 260));
            mt.lineSpacing = 0.85f;
            var ms = UIB.Txt(menu, "Sub", "Condado de Blackwood. Um investigador estadual e uma cidade cheia de segredos.", 26, UIB.Gold, TextAnchor.UpperLeft, FontStyle.Italic);
            UIB.Place(ms.rectTransform, new Vector2(0, 1), new Vector2(0, 1), new Vector2(114, -380), new Vector2(640, 40));
            Vector2 a = new Vector2(0, 0.5f);
            continueBtn = UIB.Btn(menu, "Continuar", a, new Vector2(300, 90), new Vector2(380, 56), () => GameManager.I.ContinueGame(), 28);
            UIB.Btn(menu, "Novo Jogo", a, new Vector2(300, 20), new Vector2(380, 64), () => GameManager.I.StartNewGame(), 30);
            UIB.Btn(menu, "Histórias", a, new Vector2(300, -50), new Vector2(380, 56), ToggleStories, 28);
            saveInfo = UIB.Txt(menu, "SaveInfo", "", 19, new Color(0.78f, 0.74f, 0.66f), TextAnchor.UpperLeft, FontStyle.Italic);
            UIB.Place(saveInfo.rectTransform, a, new Vector2(0, 1), new Vector2(114, IntroTrailer.Available ? -385 : -330), new Vector2(640, 70));
            diffBtn = UIB.Btn(menu, DiffLabel(), a, new Vector2(300, -130), new Vector2(380, 56), () =>
            {
                GameManager.I.SetDifficulty((GameManager.I.Difficulty + 1) % 3);
                UIB.SetLabel(diffBtn, DiffLabel());
            }, 24);
            UIB.Btn(menu, "Controles", a, new Vector2(300, -200), new Vector2(380, 56), () =>
            {
                bool show = !controlsPanel.gameObject.activeSelf;
                controlsPanel.gameObject.SetActive(show);
                if (show && storiesPanel != null) storiesPanel.gameObject.SetActive(false);
            }, 24);
            if (IntroTrailer.Available) UIB.Btn(menu, "Ver abertura", a, new Vector2(300, -270), new Vector2(380, 56), () => { ShowMenu(false); IntroTrailer.Play(() => ShowMenu(true)); }, 24);
            UIB.Btn(menu, "Sair", a, new Vector2(300, IntroTrailer.Available ? -340 : -270), new Vector2(380, 56), () => GameManager.I.Quit(), 24);
            storiesPanel = UIB.Place(UIB.Rect(menu, "Stories"), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-80, 0), new Vector2(700, 820));
            var sbg = storiesPanel.gameObject.AddComponent<Image>();
            sbg.sprite = UIB.Round; sbg.type = Image.Type.Sliced; sbg.color = new Color(0, 0, 0, 0.82f); sbg.raycastTarget = true;
            var st = UIB.Txt(storiesPanel, "Title", "HISTÓRIAS", 32, UIB.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            UIB.Place(st.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -24), new Vector2(640, 44));
            storiesList = UIB.Place(UIB.Rect(storiesPanel, "List"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -78), new Vector2(660, 720));
            storiesPanel.gameObject.SetActive(false);
            controlsPanel = UIB.Place(UIB.Rect(menu, "Controls"), new Vector2(1, 0.5f), new Vector2(1, 0.5f), new Vector2(-120, 0), new Vector2(640, 600));
            var cbg = controlsPanel.gameObject.AddComponent<Image>(); cbg.sprite = UIB.Round; cbg.type = Image.Type.Sliced; cbg.color = new Color(0, 0, 0, 0.75f);
            var ctext = UIB.Txt(controlsPanel, "Text",
                "<b><color=#dcb873>CONTROLES</color></b>\n\n" +
                "WASD — mover · Mouse — olhar\nShift — correr · Ctrl / C — agachar\nEspaço — pular · E — interagir\nF — lanterna · Q — sacar / guardar arma\n1 / 2 / 3 ou roda — escolher arma\n" +
                "Botão esquerdo — atirar · Botão direito — mirar\nR — recarregar · V — corpo a corpo\nH — kit médico · G — comer · Tab / I — diário\nX — 1ª/3ª pessoa · B — cavalo · T — parceiro\nEsc — pausa (salvar / carregar)\n\n" +
                "<b><color=#dcb873>CAMINHONETE</color></b>\nW / S — acelerar, frear e ré · A / D — direção\nEspaço — freio de mão · F — faróis\nV — câmera 1ª/3ª pessoa · E — sair\n\n<b><color=#dcb873>PESCA</color></b>\nBotão esquerdo — segurar, soltar para lançar e recolher\nA / D — segurar o peixe contra a corrida · Q — parar",
                20, new Color(0.92f, 0.9f, 0.84f), TextAnchor.UpperLeft);
            UIB.Stretch(ctext.rectTransform, 40, 30, 30, 30);
            controlsPanel.gameObject.SetActive(false);
            var foot = UIB.Txt(menu, "Footer", "Modelos CC BY 4.0: cavalo \"Bay Horse\", vinish.dev · carros, Comrade1280 · escopeta, ExodeCode · pinheiros, Falk Lochmann e Dari\nPersonagens: Microsoft Rocketbox (MIT) · Objetos, texturas e animais: Poly Haven e OpenGameArt (CC0) · Música da abertura: \"Black Drought\", Zander Noriega (CC BY 3.0, trecho editado) · Lista completa em ASSET_CREDITS.md", 15, new Color(0.6f, 0.58f, 0.52f), TextAnchor.LowerLeft);
            UIB.Place(foot.rectTransform, new Vector2(0, 0), new Vector2(0, 0), new Vector2(110, 22), new Vector2(1700, 46));
            menu.gameObject.SetActive(false);

            // ---------------- loading
            loading = FullPanel("Loading", Color.black);
            var lt = UIB.Txt(loading, "Title", "THE LAST COUNTY", 80, new Color(0.9f, 0.87f, 0.8f), TextAnchor.MiddleCenter, FontStyle.Bold);
            UIB.Place(lt.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, 90), new Vector2(1400, 120));
            var lbg = UIB.Img(loading, "BarBg", new Color(1, 1, 1, 0.12f));
            UIB.Place(lbg.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -20), new Vector2(700, 6));
            loadFill = UIB.Img(lbg.rectTransform, "Fill", UIB.Gold);
            UIB.Stretch(loadFill.rectTransform); loadFill.rectTransform.pivot = new Vector2(0, 0.5f);
            loadText = UIB.Txt(loading, "Status", "", 22, new Color(0.7f, 0.68f, 0.62f), TextAnchor.MiddleCenter);
            UIB.Place(loadText.rectTransform, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0, -110), new Vector2(1500, 140));
            loadTip = UIB.Txt(loading, "Tip", Tips[UnityEngine.Random.Range(0, Tips.Length)], 20, new Color(0.55f, 0.53f, 0.48f), TextAnchor.MiddleCenter, FontStyle.Italic);
            UIB.Place(loadTip.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 80), new Vector2(1400, 40));
            loading.gameObject.SetActive(false);

            // saved options
            GameInput.MouseSensitivity = PlayerPrefs.GetFloat("sens", GameInput.MouseSensitivity);
            AudioManager.MasterVolume = PlayerPrefs.GetFloat("vol", AudioManager.MasterVolume);
            AudioManager.MusicVolume = PlayerPrefs.GetFloat("music", AudioManager.MusicVolume);
            AudioManager.SfxVolume = PlayerPrefs.GetFloat("sfx", AudioManager.SfxVolume);
            Voice.Volume = PlayerPrefs.GetFloat("voice", Voice.Volume);
            GameInput.InvertY = PlayerPrefs.GetInt("invert", 0) == 1;
            GraphicsQuality.Load();
            if (gfxBtn != null) UIB.SetLabel(gfxBtn, GfxLabel());
            foreach (var s in pause.GetComponentsInChildren<Slider>(true))
            {
                string n = s.transform.parent.name;
                if (n.Contains("Sensibilidade")) s.SetValueWithoutNotify(GameInput.MouseSensitivity);
                else if (n.Contains("geral")) s.SetValueWithoutNotify(AudioManager.MasterVolume);
                else if (n.Contains("Música")) s.SetValueWithoutNotify(AudioManager.MusicVolume);
                else if (n.Contains("Efeitos")) s.SetValueWithoutNotify(AudioManager.SfxVolume);
                else if (n.Contains("Vozes")) s.SetValueWithoutNotify(Voice.Volume);
            }
            if (invertBtn != null) UIB.SetLabel(invertBtn, InvertLabel());
        }

        Button gfxBtn, hungerBtn, castBtn, capBtn;

        static string GfxLabel() => "Qualidade gráfica: " + GraphicsQuality.Names[GraphicsQuality.Level] + "  (clique para trocar)";

        static string CastLabel() => "Personagens: " + (CharacterModels.NewCast ? "NOVOS (Rocketbox)" : "CLÁSSICOS") + "  (clique para trocar)";
        static string InvertLabel() => "Inverter eixo Y: " + (GameInput.InvertY ? "SIM" : "NÃO");
        static string DiffLabel()
        {
            int d = GameManager.I != null ? GameManager.I.Difficulty : 1;
            return "Dificuldade: " + (d == 0 ? "Fácil" : d == 1 ? "Normal" : "Difícil");
        }
        static string ControlsText() =>
            "WASD mover · Shift correr · Ctrl agachar · Espaço pular · E interagir · F lanterna · Q sacar/guardar arma · 1/2/3 escolher arma · Botão esq. atirar · Botão dir. mirar\n" +
            "R recarregar · V corpo a corpo · X primeira/terceira pessoa · H kit médico · G comer · Tab diário · Esc pausa · F3 medidor de FPS  —  Na caminhonete: W/S acelerar/frear · A/D direção · Espaço freio de mão · F faróis · V câmera · E sair";

        RectTransform Column(RectTransform parent, string header, float x)
        {
            var c = UIB.Place(UIB.Rect(parent, "Col_" + header), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(x, -140), new Vector2(560, 800));
            var bg = c.gameObject.AddComponent<Image>(); bg.sprite = UIB.Round; bg.type = Image.Type.Sliced; bg.color = new Color(1, 1, 1, 0.04f);
            var h = UIB.Txt(c, "Header", header, 26, UIB.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIB.Place(h.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(520, 36));
            return c;
        }

        Text ColumnText(RectTransform c)
        {
            var t = UIB.Txt(c, "Body", "", 21, new Color(0.9f, 0.88f, 0.82f), TextAnchor.UpperLeft);
            UIB.Place(t.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -64), new Vector2(520, 720));
            return t;
        }

        // ================================================================== screens API

        public void ShowLoading(bool v) { loading.gameObject.SetActive(v); if (v) loading.SetAsLastSibling(); }
        public void SetLoading(float p, string msg)
        {
            loadFill.rectTransform.localScale = new Vector3(Mathf.Clamp01(p), 1, 1);
            loadText.text = msg;
        }

        public void ShowMenu(bool v)
        {
            menu.gameObject.SetActive(v);
            if (v)
            {
                UIB.SetLabel(diffBtn, DiffLabel()); ShowHUD(false);
                bool has = SaveSystem.HasSave;
                if (continueBtn != null) continueBtn.gameObject.SetActive(has);
                if (saveInfo != null) saveInfo.text = has ? "Continuar: " + SaveSystem.Describe() : "Uma história nova não apaga as que já existem.";
                if (storiesPanel != null && storiesPanel.gameObject.activeSelf) RefreshStories();
            }
        }

        /// <summary>Opens the story list on the main menu (used when "Novo Jogo" finds every slot taken).</summary>
        public void ShowStories()
        {
            if (storiesPanel == null || storiesPanel.gameObject.activeSelf) { if (storiesPanel != null) RefreshStories(); return; }
            ToggleStories();
        }

        int confirmDelete = -1;

        void ToggleStories()
        {
            if (storiesPanel == null) return;
            bool show = !storiesPanel.gameObject.activeSelf;
            storiesPanel.gameObject.SetActive(show);
            if (show)
            {
                if (controlsPanel != null) controlsPanel.gameObject.SetActive(false);
                RefreshStories();
            }
        }

        void RefreshStories()
        {
            if (storiesList == null) return;
            for (int i = storiesList.childCount - 1; i >= 0; i--)
            {
                var child = storiesList.GetChild(i);
                child.SetParent(null, false);
                Destroy(child.gameObject);
            }
            var stories = SaveSystem.Stories();
            if (stories.Count == 0)
            {
                var empty = UIB.Txt(storiesList, "Empty", "Nenhuma história salva ainda.", 22, new Color(0.86f, 0.82f, 0.72f), TextAnchor.UpperCenter, FontStyle.Italic);
                UIB.Place(empty.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -20), new Vector2(620, 60));
                return;
            }
            for (int i = 0; i < stories.Count; i++)
            {
                int slot = stories[i].slot;
                var data = stories[i].data;
                float y = -40f - i * 88f;
                var b = UIB.Btn(storiesList, "H" + slot, new Vector2(0.5f, 1f), new Vector2(-62f, y), new Vector2(496, 80), () => { confirmDelete = -1; GameManager.I.ContinueSlot(slot); }, 20);
                UIB.SetLabel(b, SaveSystem.StoryLabel(slot, data));
                bool asking = confirmDelete == slot;
                var del = UIB.Btn(storiesList, "Del" + slot, new Vector2(0.5f, 1f), new Vector2(252f, y), new Vector2(116, 80), () =>
                {
                    if (confirmDelete != slot) { confirmDelete = slot; RefreshStories(); return; }
                    confirmDelete = -1;
                    if (SaveSystem.DeleteStory(slot)) Notify("História " + slot + " apagada. Uma cópia ficou na pasta \"apagadas\".");
                    else Notify("Não foi possível apagar a história " + slot);
                    ShowMenu(true);
                    RefreshStories();
                }, asking ? 17 : 19);
                UIB.SetLabel(del, asking ? "Confirmar?" : "Apagar");
            }
        }

        public void ShowPause(bool v) { pause.gameObject.SetActive(v); if (v && hungerBtn != null) UIB.SetLabel(hungerBtn, Needs.ModeLabel); }

        public void ShowDeath(bool v) { death.gameObject.SetActive(v); }

        public void HideEnding() { ending.gameObject.SetActive(false); }

        public void ShowEnding()
        {
            var p = PlayerController.I;
            var gm = GameManager.I;
            int mins = Mathf.FloorToInt(gm.PlayTime / 60f), secs = Mathf.FloorToInt(gm.PlayTime % 60f);
            endingStats.text =
                "<color=#dcb873><b>CASO ENCERRADO</b></color>\n\n" +
                "Tempo de jogo: " + mins + " min " + secs.ToString("00") + " s\n" +
                "Inimigos eliminados: " + GameEvents.Count("kills") + "   (tiros na cabeça: " + GameEvents.Count("headshots") + ")\n" +
                "Mortes: " + gm.Deaths + "\n" +
                "Documentos encontrados: " + (p != null ? p.Inv.CollectibleCount() : 0) + " / " + StoryContent.CollectibleTotal + "\n" +
                "Dificuldade: " + (gm.Difficulty == 0 ? "Fácil" : gm.Difficulty == 1 ? "Normal" : "Difícil");
            ending.gameObject.SetActive(true);
            ending.SetAsLastSibling();
            fade.transform.SetAsLastSibling();
        }

        public void ToggleJournal(bool open)
        {
            if (open == journalOpen) return;
            if (open && (docOpen || dlgOpen || inqOpen)) return;
            journalOpen = open;
            journal.gameObject.SetActive(open);
            if (open)
            {
                journalOpenFrame = Time.frameCount;
                RefreshJournal();
                SetJournalMode(jCasesMode);
                GameManager.I?.PushOverlay();
                AudioManager.UI(SoundBank.I?.Paper, 0.6f);
            }
            else
            {
                closedFrame = Time.frameCount;
                GameManager.I?.PopOverlay();
            }
        }

        void RefreshJournal()
        {
            var p = PlayerController.I; var mm = MissionManager.I;
            // missions
            var sb = new System.Text.StringBuilder();
            if (mm != null)
            {
                for (int i = 1; i < mm.missions.Count; i++)
                {
                    var m = mm.missions[i];
                    bool done = GameEvents.Has("mission_done_" + m.id);
                    bool current = mm.missionIndex == i;
                    if (done) sb.Append("<color=#8fae7a>✔ ").Append(m.title).Append(" — concluída</color>\n\n");
                    else if (current)
                    {
                        sb.Append("<color=#dcb873><b>► ").Append(m.title).Append("</b></color>\n").Append("<i>").Append(m.summary).Append("</i>\n");
                        sb.Append("Objetivo: ").Append(mm.ObjectiveText).Append("\n\n");
                    }
                    else if (i == mm.missionIndex + 1) sb.Append("<color=#6d675e>??? — próxima missão bloqueada</color>\n\n");
                }
                if (mm.missionIndex == 0) sb.Insert(0, "<color=#dcb873><b>► Prólogo</b></color>\nObjetivo: " + mm.ObjectiveText + "\n\n");
                if (mm.Started) sb.Insert(0, "<size=18>Reputação no condado: <b>" + Reputation.Standing + "</b> (" + Reputation.Value + ")</size>\n\n");
            }
            jMissions.text = sb.ToString().Replace("✔", "+").Replace("►", ">");

            // inventory
            sb.Clear();
            if (p != null)
            {
                if (p.Weapons != null)
                    for (int w = 0; w < WeaponCatalog.Count; w++)
                    {
                        if (!p.Weapons.Owns(w)) continue;
                        var f = p.Weapons.Slot(w);
                        sb.Append("<b>").Append(f.DisplayName).Append("</b>   <color=#9a9284>[").Append(w + 1).Append("]</color>\n  Carregada: ").Append(f.Mag).Append(" / ").Append(f.MagSize)
                          .Append("   ·   Reserva (").Append(f.AmmoName).Append("): ").Append(f.Reserve).Append("\n");
                    }
                sb.Append("<color=#9a9284>Q: sacar / guardar a arma</color>\n\n");
                sb.Append("<b>Dinheiro:</b> <color=#c9b27a>$").Append(Economy.Money).Append("</color>\n");
                if (Vehicle.PlayerTruck != null) sb.Append("<b>Caminhonete:</b> combustível ").Append(Mathf.CeilToInt(Vehicle.PlayerTruck.Fuel)).Append("%   ·   estado ").Append(Mathf.CeilToInt(Vehicle.PlayerTruck.Condition)).Append("%\n");
                sb.Append("<b>Kits médicos:</b> ").Append(p.Inv.Medkits).Append("   <color=#9a9284>(H para usar)</color>\n");
                sb.Append("<b>Comida:</b> ").Append(Needs.BagText()).Append("   <color=#9a9284>(G ou o botão Comer, abaixo)</color>\n");
                sb.Append("<b>").Append(Needs.StatusText()).Append("</b>   <color=#9a9284>(fome: ").Append(Needs.ModeName(Needs.Mode)).Append(")</color>\n");
                sb.Append("<b>Lanterna</b>   <color=#9a9284>(F)</color>\n\n");
                if (p.Inv.Items.Count == 0) sb.Append("<color=#6d675e>Nenhum item especial.</color>");
                foreach (var it in p.Inv.Items)
                    sb.Append("<color=#dcb873><b>").Append(it.name).Append("</b></color>\n<size=18><i>").Append(it.description).Append("</i></size>\n\n");
            }
            jInventory.text = sb.ToString();

            // documents
            for (int i = jDocsList.childCount - 1; i >= 0; i--) Destroy(jDocsList.GetChild(i).gameObject);
            int count = p != null ? p.Inv.CollectibleCount() : 0;
            jDocsTitle.text = "DOCUMENTOS  (" + count + "/" + StoryContent.CollectibleTotal + ")";
            float y = 0;
            if (p != null)
            {
                if (p.Inv.Docs.Count == 0)
                {
                    var none = UIB.Txt(jDocsList, "None", "Nenhum documento lido ainda.", 21, new Color(0.45f, 0.43f, 0.4f), TextAnchor.UpperLeft);
                    UIB.Place(none.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), Vector2.zero, new Vector2(520, 30));
                }
                foreach (var id in p.Inv.Docs)
                {
                    var d = StoryContent.Doc(id); if (d == null) continue;
                    string capture = id;
                    var b = UIB.Btn(jDocsList, d.title, new Vector2(0.5f, 1), new Vector2(0, -24 - y), new Vector2(520, 44), () =>
                    {
                        var doc = StoryContent.Doc(capture);
                        journal.gameObject.SetActive(false);
                        ShowDocument(doc, () => { journal.gameObject.SetActive(true); journalOpenFrame = Time.frameCount; });
                    }, 20);
                    var lbl = b.GetComponentInChildren<Text>(); lbl.alignment = TextAnchor.MiddleLeft; lbl.rectTransform.offsetMin = new Vector2(16, 0);
                    y += 52;
                }
            }
        }

        // a dialogue or document asked for while one is already on screen waits its turn: showing it on top used to
        // drop the first one's callback and leave one overlay pushed for good (time frozen with nothing on screen)
        readonly Queue<KeyValuePair<DialogueLine[], Action>> dlgQueue = new Queue<KeyValuePair<DialogueLine[], Action>>();
        readonly Queue<KeyValuePair<DocData, Action>> docQueue = new Queue<KeyValuePair<DocData, Action>>();
        public bool DocumentOpen => docOpen;
        public bool JournalOpen => journalOpen;
        public int QueuedScreens => dlgQueue.Count + docQueue.Count;

        public void ShowDocument(DocData d, Action onClose)
        {
            if (d == null) { onClose?.Invoke(); return; }
            if (docOpen) { docQueue.Enqueue(new KeyValuePair<DocData, Action>(d, onClose)); return; }
            docTitle.text = d.title;
            docPages = (d.body ?? "").Split('\f');
            docPage = 0;
            ShowPage();
            docClose = onClose;
            docOpen = true;
            docOpenFrame = Time.frameCount;
            docPanel.gameObject.SetActive(true);
            docPanel.SetAsLastSibling();
            fade.transform.SetAsLastSibling();
            GameManager.I?.PushOverlay();
        }

        void ShowPage()
        {
            int n = docPages != null ? docPages.Length : 1;
            docPage = Mathf.Clamp(docPage, 0, n - 1);
            docBody.text = docPages != null ? docPages[docPage].Trim('\n') : "";
            bool many = n > 1;
            docPrev.gameObject.SetActive(many && docPage > 0);
            docNext.gameObject.SetActive(many && docPage < n - 1);
            docPageLabel.text = many ? "página " + (docPage + 1) + " de " + n : "";
        }

        void TurnPage(int dir)
        {
            if (!docOpen || docPages == null) return;
            int to = Mathf.Clamp(docPage + dir, 0, docPages.Length - 1);
            if (to == docPage) return;
            docPage = to;
            AudioManager.UI(SoundBank.I?.Paper, 0.35f, 1.1f);
            ShowPage();
        }

        bool LastPage => docPages == null || docPage >= docPages.Length - 1;

        void CloseDocument()
        {
            if (!docOpen) return;
            docOpen = false;
            closedFrame = Time.frameCount;
            docPanel.gameObject.SetActive(false);
            AudioManager.UI(SoundBank.I?.Paper, 0.4f, 1.2f);
            GameManager.I?.PopOverlay();
            var cb = docClose; docClose = null;
            cb?.Invoke();
            if (!docOpen && docQueue.Count > 0) { var n = docQueue.Dequeue(); ShowDocument(n.Key, n.Value); }
        }

        /// <summary>Smoke test only: the same as pressing the close key on an open document.</summary>
        public void DebugCloseDocument() => CloseDocument();

        public void ShowDialogue(DialogueLine[] lines, Action onDone)
        {
            if (lines == null || lines.Length == 0) { onDone?.Invoke(); return; }
            if (dlgOpen) { dlgQueue.Enqueue(new KeyValuePair<DialogueLine[], Action>(lines, onDone)); return; }
            dlgLines = lines; dlgIndex = 0; dlgChars = 0f; dlgDone = onDone;
            dlgOpen = true; dlgOpenFrame = Time.frameCount;
            dialog.gameObject.SetActive(true);
            dialog.SetAsLastSibling();
            fade.transform.SetAsLastSibling();
            ShowLine();
            GameManager.I?.PushOverlay();
        }

        void ShowLine()
        {
            var l = dlgLines[dlgIndex];
            DialogueState.Line(l.speaker, l.text);
            VoiceDirector.DialogueLine(l.speaker, l.text);
            dlgSpeaker.text = l.speaker;
            dlgSpeaker.color = l.speaker == StoryContent.PlayerName ? new Color(0.65f, 0.78f, 0.9f) : UIB.Gold;
            dlgText.text = "";
            dlgChars = 0f;
            AudioManager.UI(SoundBank.I?.UIClick, 0.25f, 0.8f);
        }

        /// <summary>Smoke test only: the same as pressing the dialogue key once.</summary>
        public void DebugAdvanceDialogue() => AdvanceDialogue();

        void AdvanceDialogue()
        {
            if (!dlgOpen || Time.frameCount <= dlgOpenFrame) return;
            var l = dlgLines[dlgIndex];
            if (dlgChars < l.text.Length) { dlgChars = l.text.Length; dlgText.text = l.text; return; }
            dlgIndex++;
            if (dlgIndex >= dlgLines.Length)
            {
                dlgOpen = false; DialogueState.Close(); VoiceDirector.DialogueClosed();
                closedFrame = Time.frameCount;
                dialog.gameObject.SetActive(false);
                GameManager.I?.PopOverlay();
                var cb = dlgDone; dlgDone = null;
                cb?.Invoke();
                if (!dlgOpen && dlgQueue.Count > 0) { var n = dlgQueue.Dequeue(); ShowDialogue(n.Key, n.Value); }
                return;
            }
            ShowLine();
        }

        void UpdateScreens()
        {
            int f = Time.frameCount;
            if (inqOpen) { UpdateInquiry(); return; }
            if (dlgOpen)
            {
                var l = dlgLines[dlgIndex];
                if (dlgChars < l.text.Length)
                {
                    dlgChars += Time.unscaledDeltaTime * 55f;
                    dlgText.text = l.text.Substring(0, Mathf.Min(l.text.Length, Mathf.FloorToInt(dlgChars)));
                }
                if (f > dlgOpenFrame && GameInput.SubmitPressed) AdvanceDialogue();
            }
            else if (docOpen)
            {
                if (f > docOpenFrame)
                {
                    if (GameInput.PausePressed || GameInput.InventoryPressed) CloseDocument();
                    else if (GameInput.PageNextPressed) TurnPage(1);
                    else if (GameInput.PagePrevPressed) TurnPage(-1);
                    else if (GameInput.SubmitPressed) { if (LastPage) CloseDocument(); else TurnPage(1); }
                }
            }
            else if (journalOpen)
            {
                if (f > journalOpenFrame && (GameInput.InventoryPressed || GameInput.PausePressed)) ToggleJournal(false);
            }
        }
    }
}
