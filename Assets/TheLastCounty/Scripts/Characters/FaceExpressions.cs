using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// MakeHuman facial pose units (CC0, FACS-like: MouthLeftPullUp, LeftBrowDown, LipsKiss…) baked offline into
    /// Resources/Characters/Face/units.bytes as local rotations of the face bones. Expressions are weighted mixes of units.
    /// </summary>
    public static class FaceUnits
    {
        public class Unit { public string name; public string[] bones; public Quaternion[] rot; }
        static Dictionary<string, Unit> units;

        public static Dictionary<string, Unit> All
        {
            get
            {
                if (units != null) return units;
                units = new Dictionary<string, Unit>();
                try
                {
                    var ta = Resources.Load<TextAsset>("Characters/Face/units");
                    if (ta == null) { Debug.LogWarning("[Face] units ausentes"); return units; }
                    using (var r = new BinaryReader(new MemoryStream(ta.bytes)))
                    {
                        if (new string(r.ReadChars(4)) != "TLFU") throw new Exception("formato inválido");
                        int n = r.ReadInt32();
                        for (int i = 0; i < n; i++)
                        {
                            var u = new Unit { name = Str(r) };
                            int k = r.ReadInt32(); u.bones = new string[k]; u.rot = new Quaternion[k];
                            for (int j = 0; j < k; j++) { u.bones[j] = Str(r); u.rot[j] = new Quaternion(r.ReadSingle(), r.ReadSingle(), r.ReadSingle(), r.ReadSingle()); }
                            units[u.name] = u;
                        }
                    }
                    Resources.UnloadAsset(ta);
                }
                catch (Exception e) { Debug.LogError("[Face] " + e.Message); }
                return units;
            }
        }

        static string Str(BinaryReader r) { int n = r.ReadByte(); return n == 0 ? "" : System.Text.Encoding.ASCII.GetString(r.ReadBytes(n)); }
    }

    public enum Mood { Neutral, Smile, Angry, Sad, Surprised, Afraid, Doubt, Pain }

    /// <summary>What the dialogue box is showing right now (so only the speaker moves the lips).</summary>
    public static class DialogueState
    {
        public static bool open; public static string speaker = "", text = ""; public static int serial;
        public static void Line(string s, string t) { open = true; speaker = s ?? ""; text = t ?? ""; serial++; }
        public static void Close() { open = false; speaker = ""; text = ""; serial++; }

        /// <summary>Rough emotional read of a line, used for the speaker's face.</summary>
        public static Mood Read(string t, out float intensity)
        {
            intensity = 0.55f;
            if (string.IsNullOrEmpty(t)) { intensity = 0f; return Mood.Neutral; }
            string l = t.ToLowerInvariant();
            if (Has(l, "socorro", "pelo amor", "medo", "assust", "corre", "fuja", "não atire")) { intensity = 0.8f; return Mood.Afraid; }
            if (Has(l, "desgraç", "maldit", "saia", "cale a boca", "mentiros", "idiota", "vagabund", "inferno", "não se meta")) { intensity = 0.75f; return Mood.Angry; }
            if (Has(l, "morreu", "morto", "morta", "sinto muito", "saudade", "perdi", "enterr", "luto", "chorar")) { intensity = 0.65f; return Mood.Sad; }
            if (Has(l, "obrigad", "haha", "bem-vind", "que bom", "ótimo", "graças", "prazer", "sorte")) { intensity = 0.6f; return Mood.Smile; }
            if (Has(l, "o quê", "sério?", "como assim", "não acredito", "meu deus")) { intensity = 0.7f; return Mood.Surprised; }
            if (Has(l, "duvido", "será", "talvez", "não sei", "hum", "estranho", "desconfi")) { intensity = 0.5f; return Mood.Doubt; }
            if (l.Contains("?")) { intensity = 0.25f; return Mood.Doubt; }
            if (l.Contains("!")) { intensity = 0.3f; return Mood.Angry; }
            intensity = 0f; return Mood.Neutral;
        }

        static bool Has(string l, params string[] k) { foreach (var s in k) if (l.Contains(s)) return true; return false; }
    }

    /// <summary>Drives the face bones of a HumanBody: mood expressions, talking visemes, pain flashes.</summary>
    public class FaceDriver
    {
        struct Mix { public string unit; public float w; public Mix(string u, float w) { unit = u; this.w = w; } }
        static readonly Dictionary<Mood, Mix[]> presets = new Dictionary<Mood, Mix[]>
        {
            { Mood.Smile, new[] { new Mix("MouthLeftPullUp", 0.75f), new Mix("MouthRightPullUp", 0.75f), new Mix("LeftCheekUp", 0.45f), new Mix("RightCheekUp", 0.45f), new Mix("NasolabialDeepener", 0.2f) } },
            { Mood.Angry, new[] { new Mix("LeftBrowDown", 1f), new Mix("RightBrowDown", 1f), new Mix("NoseWrinkler", 0.35f), new Mix("MouthLeftPullDown", 0.4f), new Mix("MouthRightPullDown", 0.4f), new Mix("lowerLipUp", 0.3f) } },
            { Mood.Sad, new[] { new Mix("LeftInnerBrowUp", 0.85f), new Mix("RightInnerBrowUp", 0.85f), new Mix("MouthLeftPullDown", 0.6f), new Mix("MouthRightPullDown", 0.6f), new Mix("lowerLipUp", 0.25f) } },
            { Mood.Surprised, new[] { new Mix("LeftOuterBrowUp", 0.8f), new Mix("RightOuterBrowUp", 0.8f), new Mix("LeftInnerBrowUp", 0.6f), new Mix("RightInnerBrowUp", 0.6f), new Mix("JawDrop", 0.25f) } },
            { Mood.Afraid, new[] { new Mix("LeftInnerBrowUp", 0.9f), new Mix("RightInnerBrowUp", 0.9f), new Mix("MouthLeftPullSide", 0.5f), new Mix("MouthRightPullSide", 0.5f), new Mix("JawDrop", 0.15f), new Mix("MouthLeftPlatysma", 0.4f), new Mix("MouthRightPlatysma", 0.4f) } },
            { Mood.Doubt, new[] { new Mix("LeftBrowDown", 0.6f), new Mix("RightOuterBrowUp", 0.7f), new Mix("MouthLeftPullSide", 0.3f), new Mix("lowerLipUp", 0.35f) } },
            { Mood.Pain, new[] { new Mix("LeftBrowDown", 0.8f), new Mix("RightBrowDown", 0.8f), new Mix("NoseWrinkler", 0.7f), new Mix("MouthLeftPullSide", 0.6f), new Mix("MouthRightPullSide", 0.6f), new Mix("LeftCheekUp", 0.5f), new Mix("RightCheekUp", 0.5f) } },
        };
        static readonly string[] visemes = { "LipsKiss", "MouthLeftPullSide", "UpperLipUp", "lowerLipDown", "UpperLipForward" };

        class U { public int[] idx; public Quaternion[] rot; public float w, target; }
        readonly Dictionary<string, U> units = new Dictionary<string, U>();
        readonly List<int> faceBones = new List<int>();
        readonly int jawI;
        public Quaternion jawExtra = Quaternion.identity;

        public Mood mood; public float moodAmount;          // target expression
        public float lipLevel = -1f; public int lipShape = -1;  // audio-driven mouth (>= 0 while a voice clip plays)
        public float pain;                                   // decays: hits flash a wince
        float visemeClock; int viseme = -1;

        public FaceDriver(HumanBody body)
        {
            jawI = body.Index("jaw");
            var seen = new HashSet<int>();
            foreach (var kv in FaceUnits.All)
            {
                var src = kv.Value; var u = new U { idx = new int[src.bones.Length], rot = src.rot };
                for (int i = 0; i < src.bones.Length; i++)
                {
                    u.idx[i] = body.Index(src.bones[i]);
                    if (u.idx[i] >= 0 && u.idx[i] != jawI && seen.Add(u.idx[i])) faceBones.Add(u.idx[i]);
                }
                units[kv.Key] = u;
            }
        }

        public bool Valid => faceBones.Count > 0;

        /// <summary>Writes the face bones into pose (call after sampling the body clips, before applying).</summary>
        public void Evaluate(Quaternion[] pose, float dt, bool talking, bool dead)
        {
            foreach (var u in units.Values) u.target = 0f;
            if (!dead)
            {
                if (mood != Mood.Neutral && presets.TryGetValue(mood, out var mix))
                    foreach (var m in mix) Add(m.unit, m.w * moodAmount);
                if (pain > 0.01f) foreach (var m in presets[Mood.Pain]) Add(m.unit, m.w * pain);
                if (talking && lipLevel >= 0f)
                {
                    // shape picked from the voice's spectrum, opened as loud as the voice
                    if (lipShape >= 0 && lipShape < visemes.Length) Add(visemes[lipShape], 0.25f + lipLevel * 0.55f);
                    if (lipShape == 1) Add("MouthRightPullSide", 0.25f + lipLevel * 0.5f);
                    if (lipLevel > 0.5f) Add("JawDrop", (lipLevel - 0.5f) * 0.4f);
                }
                else if (talking)
                {
                    visemeClock -= dt;
                    if (visemeClock <= 0f) { visemeClock = UnityEngine.Random.Range(0.09f, 0.22f); viseme = UnityEngine.Random.value < 0.3f ? -1 : UnityEngine.Random.Range(0, visemes.Length); }
                    if (viseme >= 0) Add(visemes[viseme], 0.45f);
                }
            }
            pain = Mathf.MoveTowards(pain, 0f, dt * 1.2f);
            foreach (int i in faceBones) pose[i] = Quaternion.identity;
            jawExtra = Quaternion.identity;
            float k = dt > 0f ? 1f - Mathf.Exp(-dt * (talking ? 16f : 7f)) : 1f;
            foreach (var u in units.Values)
            {
                u.w = Mathf.Lerp(u.w, u.target, k);
                if (u.w < 0.003f) continue;
                for (int j = 0; j < u.idx.Length; j++)
                {
                    int b = u.idx[j]; if (b < 0) continue;
                    var q = Quaternion.SlerpUnclamped(Quaternion.identity, u.rot[j], u.w);
                    if (b == jawI) jawExtra = jawExtra * q; else pose[b] = pose[b] * q;
                }
            }
        }

        void Add(string unit, float w) { if (units.TryGetValue(unit, out var u)) u.target = Mathf.Clamp(u.target + w, 0f, 1.2f); }
    }
}
