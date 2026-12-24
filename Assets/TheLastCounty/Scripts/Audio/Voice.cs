using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Realism &amp; Immersion 1.0: the spoken voice of the county. Clips are made offline by Tools/voice (dub.py, ElevenLabs, pt-BR)
    /// into Resources/Voice/&lt;preset&gt;/&lt;fnv(text)&gt;.ogg; a line is voiced whatever code shows it, because the key is
    /// the text itself. A missing clip is never an error: the line simply stays text-only.
    /// </summary>
    public static class Voice
    {
        public static float Volume = 1f;
        static bool loaded;
        static readonly Dictionary<uint, string[]> lines = new Dictionary<uint, string[]>();   // the voices each line was recorded with
        static readonly Dictionary<string, string> speakers = new Dictionary<string, string>();
        static readonly Dictionary<string, string[]> pools = new Dictionary<string, string[]>();
        public static readonly Dictionary<string, List<string>> Barks = new Dictionary<string, List<string>>();
        public static readonly List<KeyValuePair<string, string[]>> Convs = new List<KeyValuePair<string, string[]>>();
        static readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
        static readonly HashSet<string> missing = new HashSet<string>();

        public static uint Hash(string s)
        {
            uint h = 2166136261;
            if (s == null) return h;
            for (int i = 0; i < s.Length; i++) { h ^= s[i]; h *= 16777619; }
            return h;
        }

        public static void Load()
        {
            if (loaded) return;
            loaded = true;
            Volume = PlayerPrefs.GetFloat("voice", 1f);
            try
            {
                var ta = Resources.Load<TextAsset>("Voice/manifest");
                if (ta == null) { Debug.LogWarning("[Voice] manifest ausente: jogo só com legendas"); return; }
                foreach (var raw in ta.text.Split('\n'))
                {
                    var f = raw.TrimEnd('\r').Split('\t');
                    if (f.Length < 3) continue;
                    switch (f[0])
                    {
                        case "L": lines[Convert.ToUInt32(f[1], 16)] = f[2].Split(','); break;
                        case "S": speakers[f[1]] = f[2]; break;
                        case "P": pools[f[1]] = f[2].Split(','); break;
                        case "B" when f.Length >= 4:
                            string k = f[1] + "/" + f[2];
                            if (!Barks.TryGetValue(k, out var l)) Barks[k] = l = new List<string>();
                            l.Add(f[3]); break;
                        case "C": Convs.Add(new KeyValuePair<string, string[]>(f[1], f[2].Split('|'))); break;
                    }
                }
                Resources.UnloadAsset(ta);
                Debug.Log("[Voice] " + lines.Count + " falas da história, " + Barks.Count + " grupos de falas ambientes, " + Convs.Count + " conversas");
            }
            catch (Exception e) { Debug.LogWarning("[Voice] manifest: " + e.Message); }
        }

        public static int StoryCount { get { Load(); return lines.Count; } }

        public static string[] Pool(string k) { Load(); return pools.TryGetValue(k, out var p) ? p : new string[0]; }

        static readonly string[] femaleNames = { "Ruth", "Dorothy", "Grace", "Rosa", "Ellen", "June", "Nina", "Mae", "Martha", "Lucy", "Nora", "Irene", "Joyce", "Nell",
            "Ellie", "Sra.", "Dona", "Ada", "Abernathy", "Clara", "Betty", "Peggy", "Ruby", "Hazel", "Edna", "Lou ", "Marge", "Agnes", "Iris", "Vera", "Della" };
        public static bool FemaleName(string n)
        {
            if (string.IsNullOrEmpty(n)) return false;
            foreach (var f in femaleNames) if (n.StartsWith(f) || n.Contains(" " + f)) return true;
            return false;
        }

        /// <summary>The voice of a named character: the cast table first, else the civilian palette by name (same rule as gen_voice.py).</summary>
        public static string PresetFor(string name, bool? female = null)
        {
            Load();
            if (!string.IsNullOrEmpty(name) && speakers.TryGetValue(name, out var p)) return p;
            var pool = Pool((female ?? FemaleName(name)) ? "civ_f" : "civ_m");
            if (pool.Length == 0) return null;
            return pool[Hash(name ?? "") % (uint)pool.Length];
        }

        public static AudioClip Clip(string preset, string text)
        {
            if (string.IsNullOrEmpty(preset) || string.IsNullOrEmpty(text)) return null;
            string path = "Voice/" + preset + "/" + Hash(text).ToString("x8");
            if (cache.TryGetValue(path, out var c)) return c;
            if (missing.Contains(path)) return null;
            c = Resources.Load<AudioClip>(path);
            if (c == null) { missing.Add(path); return null; }
            if (cache.Count > 160) cache.Clear();   // short clips: keep a small working set
            cache[path] = c;
            return c;
        }

        /// <summary>The clip of a story line (dialogue, thought, interrogation), or null if it was not voiced.</summary>
        public static AudioClip Story(string speaker, string text)
        {
            Load();
            if (string.IsNullOrEmpty(text)) return null;
            if (!lines.TryGetValue(Hash(text), out var ps)) return null;
            if (ps.Length == 1) return Clip(ps[0], text);
            // a line many people can say: in this person's own voice, else (for the voices of the crowd) someone of the same sex
            string own = PresetFor(speaker);
            if (Array.IndexOf(ps, own) >= 0) return Clip(own, text);
            return Stand(own, ps) is string s ? Clip(s, text) : null;
        }

        static bool InPool(string k, string preset) => pools.TryGetValue(k, out var p) && Array.IndexOf(p, preset) >= 0;
        public static bool Woman(string preset) => InPool("women", preset);

        /// <summary>Another crowd voice of the same sex that has this line; null for a character with a voice of their own.</summary>
        static string Stand(string own, string[] ps)
        {
            if (own == null || !(InPool("civ_m", own) || InPool("civ_f", own))) return null;
            foreach (var p in ps) if (Woman(p) == Woman(own)) return p;
            return null;
        }

        /// <summary>May this person say this line? False only when it was recorded in other people's voices (then pick another line).</summary>
        public static bool Fits(string speaker, string text)
        {
            Load();
            return string.IsNullOrEmpty(text) || !lines.TryGetValue(Hash(text), out var ps) || ps.Length == 1 || Array.IndexOf(ps, PresetFor(speaker)) >= 0;
        }

        /// <summary>The first of these lines, from `start` on, that fits this person's voice (or simply lines[start]).</summary>
        public static string Pick(string speaker, string[] options, int start)
        {
            int n = options.Length; start = ((start % n) + n) % n;
            for (int i = 0; i < n; i++) if (Fits(speaker, options[(start + i) % n])) return options[(start + i) % n];
            return options[start];
        }

        /// <summary>A crowd line in `preset`, or in another crowd voice of the same sex (short talks between strangers).</summary>
        public static AudioClip Crowd(string preset, string text)
        {
            var c = Clip(preset, text);
            if (c != null || !(InPool("civ_m", preset) || InPool("civ_f", preset))) return c;
            foreach (var p in Pool(Woman(preset) ? "civ_f" : "civ_m")) if (p != preset && (c = Clip(p, text)) != null) return c;
            return null;
        }
    }

    /// <summary>
    /// Plays the voices: the dialogue box and Harper's thoughts (2D), and 3D barks from people in the world, with a small
    /// pool of sources, priorities, cooldowns and no repetition. Measures each voice's loudness and spectrum for lip sync.
    /// </summary>
    public class VoiceDirector : MonoBehaviour
    {
        public static VoiceDirector I;
        AudioSource dlg;                       // dialogue box, interrogations, Harper
        string dlgSpeaker = ""; HumanAnimator dlgAnim;
        readonly Queue<DialogueLine> seq = new Queue<DialogueLine>(); DialogueLine[] seqOf;
        class Src { public AudioSource a; public Transform at; public HumanAnimator anim; public string who; public int prio; public float level; public int shape; public bool held; public AudioLowPassFilter air; public bool wall; public float lookT; }
        readonly List<Src> srcs = new List<Src>();
        readonly float[] buf = new float[256], spec = new float[64];
        public static float DialogueLevel; public static int DialogueShape = -1;
        public static bool DialogueVoiced => I != null && I.dlg != null && I.dlg.isPlaying && I.dlgIsDialogue;
        bool dlgIsDialogue;
        readonly Dictionary<string, float> lastSaid = new Dictionary<string, float>();
        readonly Dictionary<string, float> whoCool = new Dictionary<string, float>();
        public static int Played;              // smoke/debug counter

        public static void Create(Transform hostT)
        {
            if (I != null) return;
            Voice.Load();
            var host = hostT.gameObject;
            I = host.AddComponent<VoiceDirector>();
            I.dlg = host.AddComponent<AudioSource>();
            I.dlg.playOnAwake = false; I.dlg.spatialBlend = 0f; I.dlg.ignoreListenerPause = true; I.dlg.priority = 8;
            for (int i = 0; i < 5; i++)
            {
                var go = new GameObject("Voz3D_" + i); go.transform.SetParent(hostT, false);
                var a = go.AddComponent<AudioSource>();
                a.playOnAwake = false; a.spatialBlend = 1f; a.rolloffMode = AudioRolloffMode.Linear; a.minDistance = 2.5f; a.maxDistance = 28f;
                a.dopplerLevel = 0f; a.priority = 40; a.spread = 30f;
                var air = go.AddComponent<AudioLowPassFilter>(); air.cutoffFrequency = 22000f; air.lowpassResonanceQ = 1f;
                I.srcs.Add(new Src { a = a, air = air });
            }
            host.AddComponent<VoiceLife>();
        }

        // ------------------------------------------------------------------ 2D: dialogue, interrogation, thoughts

        /// <summary>A dialogue-box line was shown: play its voice (or stop the previous one if this line has none).</summary>
        public static void DialogueLine(string speaker, string text)
        {
            if (I == null) return;
            I.seq.Clear(); I.seqOf = null;
            I.Play2D(speaker, text, true);
        }

        public static void DialogueClosed() { if (I != null && I.dlgIsDialogue) { I.dlg.Stop(); I.seq.Clear(); I.seqOf = null; } }

        /// <summary>An interrogation shows several lines at once: they are spoken one after another.</summary>
        public static void Sequence(DialogueLine[] lines)
        {
            if (I == null || lines == null || lines.Length == 0 || ReferenceEquals(lines, I.seqOf)) return;
            I.seq.Clear(); I.seqOf = lines;
            foreach (var l in lines) I.seq.Enqueue(l);
            I.NextInSequence();
        }

        void NextInSequence()
        {
            while (seq.Count > 0)
            {
                var l = seq.Dequeue();
                if (Play2D(l.speaker, l.text, true)) return;
            }
        }

        /// <summary>Harper's thought / a subtitle on screen. Never interrupts a dialogue.</summary>
        public static void Thought(string text)
        {
            if (I == null || string.IsNullOrEmpty(text)) return;
            if (I.dlg.isPlaying && I.dlgIsDialogue) return;
            I.Play2D(StoryContent.PlayerName, text, false);
        }

        /// <summary>LC.Say: someone in the world speaks a short line, shown as a subtitle.</summary>
        public static void Said(string who, string text)
        {
            if (I == null || string.IsNullOrEmpty(text)) return;
            var c = Voice.Story(who, text);
            if (c == null) return;
            var anim = FindAnim(who, out var at);
            if (at != null) I.Bark3D(at, anim, who, c, 3, true);
            else if (!(I.dlg.isPlaying && I.dlgIsDialogue)) I.Play2D(who, text, false);
        }

        bool Play2D(string speaker, string text, bool dialogue)
        {
            var c = Voice.Story(speaker, text);
            if (c == null)
            {
                if (dialogue) { dlg.Stop(); dlgIsDialogue = true; }
                return false;
            }
            dlg.Stop();
            dlg.clip = c; dlg.volume = Voice.Volume * AudioManager.MasterVolume; dlg.Play();
            dlgIsDialogue = dialogue; dlgSpeaker = speaker ?? "";
            dlgAnim = speaker == StoryContent.PlayerName ? (PlayerView.I != null ? PlayerView.I.Anim : null) : FindAnim(speaker, out _);
            Played++;
            return true;
        }

        /// <summary>The character a line belongs to (for its lips), found by name among NPCs, actors and the partner.</summary>
        static HumanAnimator FindAnim(string who, out Transform at)
        {
            at = null;
            if (string.IsNullOrEmpty(who)) return null;
            foreach (var n in NpcCharacter.All)
            {
                if (n == null || n.human == null || string.IsNullOrEmpty(n.npcName)) continue;
                if (n.npcName == who || who.Contains(n.npcName) || n.npcName.Contains(who)) { at = n.transform; return n.human; }
            }
            foreach (var a in LcActor.All)
            {
                if (a == null || a.rig == null || string.IsNullOrEmpty(a.label)) continue;
                if (a.label == who || who.StartsWith(a.label)) { at = a.transform; return a.rig.human; }
            }
            return null;
        }

        // ------------------------------------------------------------------ 3D barks

        /// <summary>A line from a pooled category ("civ/greet", "crim/alert"…), spoken by `who` with `preset`, avoiding recent repeats.</summary>
        public bool Bark(Transform at, HumanAnimator anim, string who, string preset, string category, int prio = 1, float whoCooldown = 6f)
        {
            if (at == null || string.IsNullOrEmpty(preset) || !Voice.Barks.TryGetValue(category, out var list) || list.Count == 0) return false;
            if (whoCool.TryGetValue(who ?? "", out var wc) && Time.unscaledTime < wc) return false;
            string best = null; float bestT = float.MaxValue;
            int start = UnityEngine.Random.Range(0, list.Count);
            for (int i = 0; i < list.Count; i++)
            {
                var t = list[(start + i) % list.Count];
                if (Voice.Clip(preset, t) == null) continue;   // only lines that have a recorded take (the rest stay unsaid)
                float last = lastSaid.TryGetValue(preset + t, out var lt) ? lt : -9999f;
                if (last < bestT) { bestT = last; best = t; }
            }
            if (best == null || Time.unscaledTime - bestT < 45f) return false;
            var c = Voice.Clip(preset, best);
            if (c == null) return false;
            if (!Bark3D(at, anim, who, c, prio, false)) return false;
            Subtitle(at, who, best, prio);
            lastSaid[preset + best] = Time.unscaledTime;
            whoCool[who ?? ""] = Time.unscaledTime + whoCooldown + c.length;
            return true;
        }

        /// <summary>A specific line (conversations), in the speaker's preset.</summary>
        public float Line(Transform at, HumanAnimator anim, string who, string preset, string text, int prio = 1)
        {
            var c = Voice.Crowd(preset, text);
            if (c == null || !Bark3D(at, anim, who, c, prio, false)) return -1f;
            Subtitle(at, who, text, prio);
            return c.length;
        }

        bool Bark3D(Transform at, HumanAnimator anim, string who, AudioClip c, int prio, bool force)
        {
            if (at == null || c == null) return false;
            var l = Listener;
            float maxD = srcs[0].a.maxDistance;
            if (l != null && (at.position - l.position).sqrMagnitude > maxD * maxD) return false;
            if (!force && dlg.isPlaying && dlgIsDialogue) return false;     // the story has the floor
            Src free = null;
            foreach (var s in srcs)
            {
                if (s.a.isPlaying && s.who == who) { if (prio > s.prio) { free = s; break; } return false; }   // one voice per person
                if (!s.a.isPlaying && free == null) free = s;
            }
            if (free == null)
                foreach (var s in srcs) if (s.prio < prio && (free == null || s.prio < free.prio)) free = s;
            if (free == null) return false;
            free.a.Stop();
            free.at = at; free.anim = anim; free.who = who; free.prio = prio;
            free.a.transform.position = at.position + Vector3.up * 1.6f;
            free.a.clip = c; free.lookT = 0f; Space(free, true); free.a.Play();
            Played++;
            return true;
        }

        /// <summary>The air between two people: far voices lose their edge, a wall between them takes more of it (and some of the volume).</summary>
        static void Space(Src s, bool now)
        {
            var l = Listener; float gain = 1f, cut = 22000f; s.lookT -= Time.unscaledDeltaTime;
            if (l != null)
            {
                Vector3 at = s.a.transform.position; float d = Vector3.Distance(at, l.position);
                if (s.lookT <= 0f) { s.lookT = 0.4f; s.wall = d > 1.5f && Physics.Linecast(l.position, at, out var h, Layers.ShootMask, QueryTriggerInteraction.Ignore) && !(h.collider is CapsuleCollider) && !(h.collider is CharacterController) && h.collider.attachedRigidbody == null; }
                cut = Mathf.Lerp(20000f, 5200f, Mathf.InverseLerp(4f, 28f, d)); if (s.wall) { cut = Mathf.Min(cut, 1900f); gain = 0.72f; }
            }
            float v = Voice.Volume * AudioManager.MasterVolume * gain, k = now ? 1f : 1f - Mathf.Exp(-Time.unscaledDeltaTime * 7f); s.a.volume = Mathf.Lerp(s.a.volume, v, k); if (s.air != null) s.air.cutoffFrequency = Mathf.Lerp(s.air.cutoffFrequency, cut, k);
        }

        /// <summary>Subtitles for what is said close by (reactions, fights, conversations, Harper); greetings go unsubtitled.</summary>
        static void Subtitle(Transform at, string who, string text, int prio)
        {
            if (prio < 2 || UIManager.I == null) return;
            var l = Listener;
            if (l != null && (at.position - l.position).sqrMagnitude > 15f * 15f) return;
            if (who == StoryContent.PlayerName) UIManager.I.Thought(text, 2.5f);
            else UIManager.I.Thought((who != null && who.StartsWith("e") && who.Length > 1 && char.IsDigit(who[who.Length - 1]) ? "" : who + ": ") + "\"" + text + "\"", 2.5f);
        }

        public bool Speaking(string who)
        {
            foreach (var s in srcs) if (s.a.isPlaying && s.who == who) return true;
            return false;
        }

        public bool AnyBarkPlaying { get { foreach (var s in srcs) if (s.a.isPlaying) return true; return false; } }

        static Transform listener;
        static Transform Listener
        {
            get
            {
                if (listener == null) { var l = FindAnyObjectByType<AudioListener>(); if (l != null) listener = l.transform; }
                return listener;
            }
        }

        // ------------------------------------------------------------------ lip sync

        /// <summary>Loudness (0..1) and a mouth shape from the spectrum of what the source is playing right now.</summary>
        void Measure(AudioSource a, out float level, out int shape)
        {
            level = 0f; shape = -1;
            if (a == null || !a.isPlaying) return;
            a.GetOutputData(buf, 0);
            float sum = 0f;
            for (int i = 0; i < buf.Length; i++) sum += buf[i] * buf[i];
            float rms = Mathf.Sqrt(sum / buf.Length);
            level = Mathf.Clamp01((rms - 0.012f) * 7f);
            if (level < 0.05f) return;
            a.GetSpectrumData(spec, 0, FFTWindow.BlackmanHarris);
            // bins of ~187 Hz (24 kHz output / 128): low = rounded vowels, mid = open vowels, high = fricatives / smile
            float lo = 0f, mid = 0f, hi = 0f;
            for (int i = 1; i < 5; i++) lo += spec[i];
            for (int i = 5; i < 14; i++) mid += spec[i];
            for (int i = 14; i < 40; i++) hi += spec[i];
            float tot = lo + mid + hi + 1e-6f;
            if (hi / tot > 0.42f) shape = 1;          // s, f, x: lips pulled, teeth close
            else if (lo / tot > 0.55f) shape = 0;     // o, u: rounded
            else if (mid / tot > 0.5f) shape = 3;     // a, e: open, lower lip down
            else shape = 2;                           // i, e: upper lip up
        }

        void Update()
        {
            // dialogue / interrogation
            Measure(dlg, out DialogueLevel, out DialogueShape);
            if (!dlg.isPlaying && seq.Count > 0) NextInSequence();
            if (dlgAnim != null && dlg.isPlaying) dlgAnim.Lip(DialogueLevel, DialogueShape);
            // a paused game (menu) holds the world's voices, not the dialogue
            bool paused = GameManager.I != null && GameManager.I.State == GameState.Paused;
            foreach (var s in srcs)
            {
                if (paused) { if (s.a.isPlaying) { s.a.Pause(); s.held = true; } continue; }
                if (s.held) { s.held = false; s.a.UnPause(); }
            }
            if (paused) return;
            // barks: follow the speaker, feed their lips
            foreach (var s in srcs)
            {
                if (!s.a.isPlaying) { s.anim = null; s.at = null; continue; }
                if (s.at == null) { s.a.Stop(); continue; }
                s.a.transform.position = s.at.position + Vector3.up * 1.6f;
                Space(s, false);
                Measure(s.a, out s.level, out s.shape);
                if (s.anim != null) s.anim.Lip(s.level, s.shape);
            }
        }
    }
}
