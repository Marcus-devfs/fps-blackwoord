using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public enum CaseStatus { Hidden, Open, Solved }

    public class CaseInfo
    {
        public string id, title, summary, resolution;
        public CaseStatus status = CaseStatus.Hidden;
        public readonly List<string> notes = new List<string>();
    }

    public class EvidenceInfo { public string id, caseId, name, desc; }

    public class Testimony
    {
        public string id, caseId, speaker, text, contradiction;
        public bool contradicted;
    }

    /// <summary>
    /// Case file of the investigation: cases, evidence collected, testimonies heard and contradictions
    /// found. Evidence is registered either directly or automatically from story flags (documents read,
    /// clues examined, items picked up).
    /// </summary>
    public static class Cases
    {
        static readonly List<CaseInfo> cases = new List<CaseInfo>();
        static readonly Dictionary<string, EvidenceInfo> evDefs = new Dictionary<string, EvidenceInfo>();
        static readonly List<string> collected = new List<string>();
        static readonly Dictionary<string, Testimony> heard = new Dictionary<string, Testimony>();
        static readonly List<string> heardOrder = new List<string>();
        static readonly Dictionary<string, string> flagToEvidence = new Dictionary<string, string>();
        public static int Version { get; private set; }

        public static IReadOnlyList<CaseInfo> All => cases;

        public static void Init()
        {
            cases.Clear(); evDefs.Clear(); collected.Clear(); heard.Clear(); heardOrder.Clear(); flagToEvidence.Clear();
            CaseContent.Define();
            MissionManager.DefineChapter2Cases(); MissionManager.DefineChapter3Cases();
            GameEvents.FlagSet -= OnFlag;
            GameEvents.FlagSet += OnFlag;
            Version++;
        }

        public static CaseInfo DefineCase(string id, string title, string summary)
        {
            var c = new CaseInfo { id = id, title = title, summary = summary };
            cases.Add(c);
            return c;
        }

        public static void DefineEvidence(string id, string caseId, string name, string desc, string autoFlag = null)
        {
            evDefs[id] = new EvidenceInfo { id = id, caseId = caseId, name = name, desc = desc };
            if (!string.IsNullOrEmpty(autoFlag)) flagToEvidence[autoFlag] = id;
        }

        static void OnFlag(string f)
        {
            if (flagToEvidence.TryGetValue(f, out var ev)) Collect(ev);
        }

        public static void Export(List<SaveCase> outCases, List<string> outEvidence, List<SaveTestimony> outTestimonies)
        {
            foreach (var c in cases) { var sc = new SaveCase { id = c.id, status = (int)c.status, resolution = c.resolution }; sc.notes.AddRange(c.notes); outCases.Add(sc); }
            outEvidence.AddRange(collected);
            foreach (var id in heardOrder) { var t = heard[id]; outTestimonies.Add(new SaveTestimony { id = t.id, caseId = t.caseId, speaker = t.speaker, text = t.text, contradicted = t.contradicted, contradiction = t.contradiction }); }
        }

        public static void Import(List<SaveCase> inCases, List<string> inEvidence, List<SaveTestimony> inTestimonies)
        {
            foreach (var sc in inCases)
            {
                var c = Get(sc.id); if (c == null) continue;
                c.status = (CaseStatus)sc.status; c.resolution = sc.resolution;
                c.notes.Clear(); c.notes.AddRange(sc.notes);
            }
            collected.Clear();
            foreach (var e in inEvidence) if (evDefs.ContainsKey(e) && !collected.Contains(e)) collected.Add(e);
            heard.Clear(); heardOrder.Clear();
            foreach (var t in inTestimonies)
            {
                if (string.IsNullOrEmpty(t.id) || heard.ContainsKey(t.id)) continue;
                heard[t.id] = new Testimony { id = t.id, caseId = t.caseId, speaker = t.speaker, text = t.text, contradicted = t.contradicted, contradiction = t.contradiction };
                heardOrder.Add(t.id);
            }
            Version++;
        }

        public static CaseInfo Get(string id) { foreach (var c in cases) if (c.id == id) return c; return null; }
        public static EvidenceInfo Evidence(string id) => evDefs.TryGetValue(id, out var e) ? e : null;
        public static bool Has(string evidenceId) => collected.Contains(evidenceId);

        public static void Open(string caseId)
        {
            var c = Get(caseId);
            if (c == null || c.status != CaseStatus.Hidden) return;
            c.status = CaseStatus.Open;
            Version++;
            UIManager.I?.Notify("Novo caso no diário: " + c.title);
        }

        public static void Solve(string caseId, string resolution)
        {
            var c = Get(caseId);
            if (c == null) return;
            c.status = CaseStatus.Solved; c.resolution = resolution;
            Version++;
            UIManager.I?.Notify("Caso encerrado: " + c.title);
            Economy.Reward("case_" + c.id, Economy.CaseReward(c), "caso encerrado");
        }

        public static void Note(string caseId, string note)
        {
            var c = Get(caseId);
            if (c == null || c.notes.Contains(note)) return;
            c.notes.Add(note); Version++;
        }

        public static bool Collect(string evidenceId)
        {
            var e = Evidence(evidenceId);
            if (e == null || collected.Contains(evidenceId)) return false;
            collected.Add(evidenceId);
            Open(e.caseId);
            Version++;
            UIManager.I?.Notify("Evidência registrada: " + e.name);
            GameEvents.SetFlag("ev_" + evidenceId);
            return true;
        }

        public static List<EvidenceInfo> EvidenceFor(string caseId)
        {
            var l = new List<EvidenceInfo>();
            foreach (var id in collected) { var e = evDefs[id]; if (caseId == null || e.caseId == caseId) l.Add(e); }
            return l;
        }

        public static List<Testimony> TestimoniesFor(string caseId)
        {
            var l = new List<Testimony>();
            foreach (var id in heardOrder) { var t = heard[id]; if (caseId == null || t.caseId == caseId) l.Add(t); }
            return l;
        }

        public static void Hear(string id, string caseId, string speaker, string text)
        {
            if (heard.ContainsKey(id)) return;
            heard[id] = new Testimony { id = id, caseId = caseId, speaker = speaker, text = text };
            heardOrder.Add(id);
            Open(caseId);
            Version++;
        }

        public static bool Heard(string id) => heard.ContainsKey(id);
        public static bool Contradicted(string id) => heard.TryGetValue(id, out var t) && t.contradicted;

        public static void Contradict(string id, string explanation)
        {
            if (!heard.TryGetValue(id, out var t) || t.contradicted) return;
            t.contradicted = true; t.contradiction = explanation;
            Version++;
            GameEvents.SetFlag("contra_" + id);
            GameEvents.Add("contradictions_" + t.caseId);
        }

        /// <summary>Journal text for one case.</summary>
        public static string Describe(CaseInfo c)
        {
            var sb = new System.Text.StringBuilder();
            sb.Append("<b><color=#dcb873>").Append(c.title).Append("</color></b>   ");
            sb.Append(c.status == CaseStatus.Solved ? "<color=#8fae7a>[RESOLVIDO]</color>" : "<color=#d08a5a>[EM ABERTO]</color>").Append("\n");
            sb.Append("<i>").Append(c.summary).Append("</i>\n");
            if (c.status == CaseStatus.Solved && !string.IsNullOrEmpty(c.resolution)) sb.Append("<color=#8fae7a>Conclusão: ").Append(c.resolution).Append("</color>\n");
            var ev = EvidenceFor(c.id);
            if (ev.Count > 0)
            {
                sb.Append("\n<b>Evidências</b>\n");
                foreach (var e in ev) sb.Append("• <b>").Append(e.name).Append("</b> — <size=17>").Append(e.desc).Append("</size>\n");
            }
            var ts = TestimoniesFor(c.id);
            if (ts.Count > 0)
            {
                sb.Append("\n<b>Depoimentos</b>\n");
                foreach (var t in ts)
                {
                    sb.Append("• ").Append(t.speaker).Append(": <i>\"").Append(t.text).Append("\"</i>");
                    if (t.contradicted) sb.Append("\n   <color=#e07050>CONTRADIÇÃO: ").Append(t.contradiction).Append("</color>");
                    sb.Append("\n");
                }
            }
            if (c.notes.Count > 0)
            {
                sb.Append("\n<b>Deduções</b>\n");
                foreach (var n in c.notes) sb.Append("→ ").Append(n).Append("\n");
            }
            return sb.ToString();
        }
    }

    // ====================================================================== interrogation model

    public class InterrogationTopic
    {
        public string label;
        public DialogueLine[] answer;
        public string statementId, statementText;   // registers a testimony when asked
        public Func<bool> available;                // null = always
        public Action onAsked;
        public bool asked;
    }

    public class InterrogationContradiction
    {
        public string statementId, evidenceId;
        public DialogueLine[] reaction;
        public string explanation;
        public Action onFound;
    }

    public class Interrogation
    {
        public string caseId, npc, title;
        /// <summary>Other cases whose evidence can also be presented (e.g. a witness from another investigation).</summary>
        public string[] extraCases;
        public DialogueLine[] opening;
        public readonly List<InterrogationTopic> topics = new List<InterrogationTopic>();
        public readonly List<InterrogationContradiction> contradictions = new List<InterrogationContradiction>();
        public DialogueLine[] wrongEvidence;
        public Action onClose;
        public bool openedOnce;
    }

    /// <summary>Choice question (deduction / accusation).</summary>
    public class Deduction
    {
        public string title, question;
        public string[] options;
        public int correct;
        public string[] wrongReplies;   // per option (optional)
        public Action onCorrect;
        /// <summary>Decision instead of a quiz: every option is accepted and reported to onChoice.</summary>
        public bool anyAnswer; public Action<int> onChoice;
        /// <summary>Case whose file is shown under the question (default: the Moore murder).</summary>
        public string caseId;
    }

    /// <summary>Examinable scene detail that registers evidence (no combat needed).</summary>
    public class ExamineSpot : Interactable
    {
        public string evidenceId, thought;
        public Func<bool> available;
        public Action onExamined;

        public override bool CanInteract => base.CanInteract && !used && (available == null || available());
        public override string Prompt => prompt;

        public override void Interact(PlayerController p)
        {
            if (used) return;
            used = true;
            AudioManager.UI(SoundBank.I?.StingDiscover, 0.45f);
            if (!string.IsNullOrEmpty(thought)) UIManager.I?.Thought(thought, 6f);
            if (!string.IsNullOrEmpty(evidenceId)) Cases.Collect(evidenceId);
            onExamined?.Invoke();
            var g = GetComponentInChildren<Glint>();
            if (g != null) Destroy(g.gameObject);
        }

        public static ExamineSpot Create(Transform parent, Vector3 pos, string prompt, string evidenceId, string thought, float size = 1.2f, Func<bool> available = null)
        {
            var go = new GameObject("Examine_" + evidenceId);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var s = go.AddComponent<ExamineSpot>();
            s.prompt = prompt; s.evidenceId = evidenceId; s.thought = thought; s.available = available;
            s.EnsureTrigger(Vector3.one * size);
            Glint.Attach(go.transform, Vector3.up * 0.15f);
            return s;
        }

        void Update()
        {
            // the glint only shows while the detail is relevant
            var g = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (g != null) g.gameObject.SetActive(!used && (available == null || available()));
        }
    }
}
