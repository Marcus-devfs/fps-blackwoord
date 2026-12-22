using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastCounty
{
    /// <summary>Interrogation (questions, testimonies, contradictions) and deduction screens.</summary>
    public partial class UIManager
    {
        RectTransform inq, inqButtons; Text inqTitle, inqBody, inqHint;
        bool inqOpen; int inqOpenFrame;
        Interrogation inqCur; Deduction[] dedSteps; int dedIndex; Action dedDone;
        bool inqEvidenceMode;
        public bool InquiryOpen => inqOpen;

        void BuildInquiry()
        {
            inq = FullPanel("Inquiry", new Color(0.02f, 0.018f, 0.015f, 0.93f));
            inqTitle = UIB.Txt(inq, "Title", "", 34, UIB.Gold, TextAnchor.UpperCenter, FontStyle.Bold);
            UIB.Place(inqTitle.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -50), new Vector2(1500, 50));
            var bodyBg = UIB.Img(inq, "BodyBg", new Color(1, 1, 1, 0.05f), UIB.Round);
            bodyBg.type = Image.Type.Sliced;
            UIB.Place(bodyBg.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(330, -130), new Vector2(900, 700));
            inqBody = UIB.Txt(bodyBg.rectTransform, "Body", "", 25, new Color(0.94f, 0.92f, 0.87f), TextAnchor.UpperLeft);
            UIB.Stretch(inqBody.rectTransform, 30, 30, 30, 26);
            inqBody.lineSpacing = 1.08f;
            inqButtons = UIB.Place(UIB.Rect(inq, "Buttons"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(-470, -130), new Vector2(560, 760));
            inqHint = UIB.Txt(inq, "Hint", "", 18, new Color(0.7f, 0.67f, 0.6f), TextAnchor.LowerCenter, FontStyle.Italic);
            UIB.Place(inqHint.rectTransform, new Vector2(0.5f, 0), new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(1500, 30));
            inq.gameObject.SetActive(false);
        }

        void OpenInquiryPanel()
        {
            if (inq == null) BuildInquiry();
            if (!inqOpen) GameManager.I?.PushOverlay();
            inqOpen = true; inqOpenFrame = Time.frameCount;
            inq.gameObject.SetActive(true);
            inq.SetAsLastSibling();
            fade.transform.SetAsLastSibling();
        }

        public void CloseInquiry()
        {
            if (!inqOpen) return;
            inqOpen = false;
            closedFrame = Time.frameCount;
            inq.gameObject.SetActive(false);
            GameManager.I?.PopOverlay();
            var it = inqCur; inqCur = null; dedSteps = null; shopBody = null; shopEntries = null;
            Needs.PickerClosed();
            it?.onClose?.Invoke();
        }

        static string Lines(DialogueLine[] lines)
        {
            var sb = new System.Text.StringBuilder();
            if (lines == null) return "";
            VoiceDirector.Sequence(lines);
            foreach (var l in lines)
            {
                string col = l.speaker == StoryContent.PlayerName ? "#a6c7e6" : "#dcb873";
                sb.Append("<b><color=").Append(col).Append(">").Append(l.speaker).Append("</color></b>\n").Append(l.text).Append("\n\n");
            }
            return sb.ToString();
        }

        void ClearButtons() { for (int i = inqButtons.childCount - 1; i >= 0; i--) Destroy(inqButtons.GetChild(i).gameObject); }

        Button InqBtn(string label, float y, Action a, bool dim = false, float h = 58f)
        {
            var b = UIB.Btn(inqButtons, label, new Vector2(0.5f, 1), new Vector2(0, -y - h * 0.5f), new Vector2(540, h), a, 20);
            var t = b.GetComponentInChildren<Text>();
            t.alignment = TextAnchor.MiddleLeft; t.rectTransform.offsetMin = new Vector2(18, 0); t.rectTransform.offsetMax = new Vector2(-12, 0);
            t.horizontalOverflow = HorizontalWrapMode.Wrap;
            if (dim) t.color = new Color(0.62f, 0.6f, 0.55f);
            return b;
        }

        // ------------------------------------------------------------------ interrogation

        public void ShowInterrogation(Interrogation it)
        {
            if (it == null) return;
            inqCur = it; dedSteps = null; inqEvidenceMode = false; shopBody = null; shopEntries = null;
            OpenInquiryPanel();
            inqTitle.text = it.title;
            inqBody.text = Lines(it.opening);
            inqHint.text = "Faça perguntas para registrar depoimentos. Use \"Apresentar evidência\" quando algo não bater.";
            RefreshInterrogation();
        }

        void RefreshInterrogation()
        {
            ClearButtons();
            var it = inqCur; if (it == null) return;
            float y = 0f;
            if (!inqEvidenceMode)
            {
                foreach (var t in it.topics)
                {
                    if (t.available != null && !t.available()) continue;
                    var topic = t;
                    InqBtn((t.asked ? "✓ " : "? ").Replace("✓", "+") + t.label, y, () => Ask(topic), t.asked);
                    y += 66f;
                }
                y += 14f;
                InqBtn("▶ Apresentar evidência".Replace("▶", ">"), y, () => { inqEvidenceMode = true; RefreshInterrogation(); }); y += 66f;
                InqBtn("Encerrar conversa  [Esc]", y, CloseInquiry);
            }
            else
            {
                var ev = Cases.EvidenceFor(it.caseId);
                if (it.extraCases != null) foreach (var xc in it.extraCases) ev.AddRange(Cases.EvidenceFor(xc));
                if (ev.Count == 0) inqBody.text = "<i>Nenhuma evidência deste caso ainda. Examine a cena e converse com outras testemunhas.</i>";
                foreach (var e in ev)
                {
                    var cap = e;
                    InqBtn(e.name, y, () => Present(cap), false, 50f);
                    y += 56f;
                    if (y > 640f) break;
                }
                y += 10f;
                InqBtn("< Voltar às perguntas", y, () => { inqEvidenceMode = false; RefreshInterrogation(); });
            }
        }

        public void Ask(InterrogationTopic t)
        {
            t.asked = true;
            inqBody.text = "<b><color=#a6c7e6>" + StoryContent.PlayerName + "</color></b>\n" + t.label + "\n\n" + Lines(t.answer);
            if (!string.IsNullOrEmpty(t.statementId)) Cases.Hear(t.statementId, inqCur.caseId, inqCur.npc, t.statementText);
            t.onAsked?.Invoke();
            AudioManager.UI(SoundBank.I?.Paper, 0.25f, 1.3f);
            RefreshInterrogation();
        }

        public void Present(EvidenceInfo e)
        {
            var it = inqCur;
            foreach (var c in it.contradictions)
            {
                if (c.evidenceId != e.id || !Cases.Heard(c.statementId) || Cases.Contradicted(c.statementId)) continue;
                Cases.Contradict(c.statementId, c.explanation);
                inqBody.text = "<color=#e07050><b>CONTRADIÇÃO ENCONTRADA</b></color>\n<size=19><i>" + c.explanation + "</i></size>\n\n" + Lines(c.reaction);
                AudioManager.UI(SoundBank.I?.StingDiscover, 0.6f);
                Notify("Contradição registrada no diário");
                c.onFound?.Invoke();
                inqEvidenceMode = false;
                RefreshInterrogation();
                return;
            }
            bool already = false;
            foreach (var c in it.contradictions) if (c.evidenceId == e.id && Cases.Contradicted(c.statementId)) already = true;
            inqBody.text = "<b><color=#a6c7e6>" + StoryContent.PlayerName + "</color></b>\n(mostra: " + e.name + ")\n\n" +
                (already ? "<i>Ele já foi confrontado com isso.</i>" : Lines(it.wrongEvidence));
        }

        // ------------------------------------------------------------------ deduction

        public void ShowDeduction(Deduction[] steps, Action onDone)
        {
            if (steps == null || steps.Length == 0) { onDone?.Invoke(); return; }
            inqCur = null; dedSteps = steps; dedIndex = 0; dedDone = onDone; shopBody = null; shopEntries = null;
            OpenInquiryPanel();
            inqHint.text = "Escolha com base nas evidências e depoimentos do diário (Tab fecha sem decidir).";
            RefreshDeduction("");
        }

        void RefreshDeduction(string feedback)
        {
            ClearButtons();
            var d = dedSteps[dedIndex];
            inqTitle.text = d.title;
            var sb = new System.Text.StringBuilder();
            sb.Append("<size=30><b>").Append(d.question).Append("</b></size>\n\n");
            if (!string.IsNullOrEmpty(feedback)) sb.Append("<color=#e0a060>").Append(feedback).Append("</color>\n\n");
            var c = d.anyAnswer && string.IsNullOrEmpty(d.caseId) ? null : Cases.Get(string.IsNullOrEmpty(d.caseId) ? "moore" : d.caseId);
            if (c != null) sb.Append("<size=19>").Append(Cases.Describe(c)).Append("</size>");
            inqBody.text = sb.ToString();
            float y = 0f;
            for (int i = 0; i < d.options.Length; i++)
            {
                int idx = i;
                InqBtn(d.options[i], y, () => Choose(idx), false, 64f);
                y += 72f;
            }
            y += 14f;
            InqBtn(d.anyAnswer ? "Pensar mais um pouco" : "Ainda não tenho certeza", y, () => { dedSteps = null; CloseInquiry(); });
        }

        void Choose(int i)
        {
            var d = dedSteps[dedIndex];
            if (d.anyAnswer) { d.onChoice?.Invoke(i); }
            else if (i != d.correct)
            {
                AudioManager.UI(SoundBank.I?.UIClick, 0.5f, 0.6f);
                string fb = d.wrongReplies != null && i < d.wrongReplies.Length ? d.wrongReplies[i] : "Isso não se sustenta.";
                RefreshDeduction(fb);
                return;
            }
            d.onCorrect?.Invoke();
            AudioManager.UI(SoundBank.I?.StingDiscover, 0.6f);
            dedIndex++;
            if (dedIndex >= dedSteps.Length)
            {
                var done = dedDone; dedDone = null; dedSteps = null;
                CloseInquiry();
                done?.Invoke();
                return;
            }
            RefreshDeduction("");
        }

        void UpdateInquiry()
        {
            if (!inqOpen) return;
            if (Time.frameCount > inqOpenFrame + 1 && (GameInput.PausePressed || GameInput.InventoryPressed))
            {
                if (inqEvidenceMode) { inqEvidenceMode = false; RefreshInterrogation(); }
                else CloseInquiry();
            }
        }

        // ------------------------------------------------------------------ shops / services

        Func<string> shopBody; Func<List<ShopEntry>> shopEntries; string shopTitle;
        public bool ShopOpen => inqOpen && shopBody != null;

        /// <summary>Generic buy menu (gun counter, pumps, mechanic): body text + one button per entry; refreshes after each buy.</summary>
        public void ShowShop(string title, Func<string> body, Func<List<ShopEntry>> entries)
        {
            inqCur = null; dedSteps = null; inqEvidenceMode = false;
            shopTitle = title; shopBody = body; shopEntries = entries;
            OpenInquiryPanel();
            RefreshShop();
        }

        public void RefreshShop()
        {
            if (shopBody == null || inq == null) return;
            inqTitle.text = shopTitle;
            inqBody.text = shopBody();
            inqHint.text = "Saldo: $" + Economy.Money + "   ·   [Esc] sair";
            ClearButtons();
            float y = 0f;
            var list = shopEntries != null ? shopEntries() : null;
            if (list != null)
                foreach (var e in list)
                {
                    var cap = e;
                    var b = InqBtn(e.label, y, () => { cap.buy?.Invoke(); if (shopBody != null) RefreshShop(); }, !e.enabled, 52f);
                    b.interactable = e.enabled; y += 58f;
                }
            InqBtn("Sair  [Esc]", y + 8f, CloseInquiry, false, 52f);
        }

        // ------------------------------------------------------------------ journal: cases tab

        RectTransform jCasesPanel; Text jCaseList, jCaseDetail; readonly List<RectTransform> jMainCols = new List<RectTransform>();
        int jCaseSel; bool jCasesMode; Button jTabMain, jTabCases;

        void BuildJournalCases()
        {
            foreach (Transform t in journal) if (t.name.StartsWith("Col_")) jMainCols.Add((RectTransform)t);
            jTabMain = UIB.Btn(journal, "Missões e inventário", new Vector2(0.5f, 1), new Vector2(-170, -110), new Vector2(320, 44), () => SetJournalMode(false), 20);
            jTabCases = UIB.Btn(journal, "Casos e evidências", new Vector2(0.5f, 1), new Vector2(170, -110), new Vector2(320, 44), () => SetJournalMode(true), 20);
            foreach (var c in jMainCols) { var p = c.anchoredPosition; c.anchoredPosition = new Vector2(p.x, p.y - 30f); c.sizeDelta = new Vector2(c.sizeDelta.x, 740f); }
            jCasesPanel = UIB.Place(UIB.Rect(journal, "Cases"), new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -170), new Vector2(1760, 760));
            var left = UIB.Place(UIB.Rect(jCasesPanel, "List"), new Vector2(0, 1), new Vector2(0, 1), Vector2.zero, new Vector2(520, 760));
            var lbg = left.gameObject.AddComponent<Image>(); lbg.sprite = UIB.Round; lbg.type = Image.Type.Sliced; lbg.color = new Color(1, 1, 1, 0.04f);
            jCaseList = UIB.Txt(left, "Header", "CASOS", 26, UIB.Gold, TextAnchor.UpperLeft, FontStyle.Bold);
            UIB.Place(jCaseList.rectTransform, new Vector2(0.5f, 1), new Vector2(0.5f, 1), new Vector2(0, -16), new Vector2(480, 36));
            var right = UIB.Place(UIB.Rect(jCasesPanel, "Detail"), new Vector2(1, 1), new Vector2(1, 1), Vector2.zero, new Vector2(1210, 760));
            var rbg = right.gameObject.AddComponent<Image>(); rbg.sprite = UIB.Round; rbg.type = Image.Type.Sliced; rbg.color = new Color(1, 1, 1, 0.04f);
            jCaseDetail = UIB.Txt(right, "Body", "", 20, new Color(0.92f, 0.9f, 0.84f), TextAnchor.UpperLeft);
            UIB.Stretch(jCaseDetail.rectTransform, 28, 20, 28, 20);
            jCaseDetail.verticalOverflow = VerticalWrapMode.Truncate;
            jCasesPanel.gameObject.SetActive(false);
        }

        void SetJournalMode(bool cases)
        {
            jCasesMode = cases;
            foreach (var c in jMainCols) c.gameObject.SetActive(!cases);
            jCasesPanel.gameObject.SetActive(cases);
            if (cases) RefreshCases();
        }

        void RefreshCases()
        {
            var left = (RectTransform)jCaseList.transform.parent;
            for (int i = left.childCount - 1; i >= 0; i--) if (left.GetChild(i).name.StartsWith("Btn_")) Destroy(left.GetChild(i).gameObject);
            var visible = new List<CaseInfo>();
            foreach (var c in Cases.All) if (c.status != CaseStatus.Hidden) visible.Add(c);
            if (visible.Count == 0) { jCaseDetail.text = "<i>Nenhum caso aberto ainda. Leia documentos, examine cenas e converse com os moradores.</i>"; return; }
            jCaseSel = Mathf.Clamp(jCaseSel, 0, visible.Count - 1);
            float y = 64f;
            for (int i = 0; i < visible.Count; i++)
            {
                int idx = i;
                var c = visible[i];
                string label = (c.status == CaseStatus.Solved ? "[OK] " : "[...] ") + c.title;
                var b = UIB.Btn(left, label, new Vector2(0.5f, 1), new Vector2(0, -y - 25f), new Vector2(490, 50), () => { jCaseSel = idx; RefreshCases(); }, 19);
                var t = b.GetComponentInChildren<Text>(); t.alignment = TextAnchor.MiddleLeft; t.rectTransform.offsetMin = new Vector2(14, 0);
                if (i == jCaseSel) t.color = UIB.Gold;
                y += 58f;
            }
            jCaseDetail.text = Cases.Describe(visible[jCaseSel]);
        }
    }
}
