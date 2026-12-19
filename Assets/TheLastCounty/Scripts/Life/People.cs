using System.Collections.Generic;

namespace TheLastCounty
{
    /// <summary>
    /// One person of the county with a stable id. The id never changes once released: saves and future per-person
    /// flags ("p.&lt;id&gt;.*") are keyed on it. The model is always explicit (never guessed from the name).
    /// </summary>
    public class PersonDef
    {
        public string id, displayName, model, role;
        public bool female;
        /// <summary>Story character: placed and driven by its chapter script. Routines never move it.</summary>
        public bool storyProtected;
        /// <summary>Place ids (see <see cref="Places"/>) and the routine that links them. Empty for protected people.</summary>
        public string home, work, routine;
        /// <summary>Game hours the walk between home and work takes at night pace (set from the route at boot).</summary>
        public float commuteHours;
    }

    /// <summary>
    /// Registry of people (Fase 3). Holds the protected story cast (data only, so routines can refuse them) and the
    /// residents that live by a routine. Filled once per boot by <see cref="PeopleContent.Register"/>.
    /// </summary>
    public static class People
    {
        static readonly Dictionary<string, PersonDef> byId = new Dictionary<string, PersonDef>();
        static readonly List<PersonDef> all = new List<PersonDef>();

        public static IReadOnlyList<PersonDef> All => all;
        public static int Count => all.Count;
        public static bool ProtectedRegistered { get; private set; }

        public static void Reset() { byId.Clear(); all.Clear(); ProtectedRegistered = false; }

        public static PersonDef Get(string id) => id != null && byId.TryGetValue(id, out var p) ? p : null;

        /// <summary>Adds a person. A repeated id is a content error: logged and the first definition kept.</summary>
        public static PersonDef Add(PersonDef p)
        {
            if (p == null || string.IsNullOrEmpty(p.id)) { UnityEngine.Debug.LogError("[People] pessoa sem id"); return null; }
            if (byId.ContainsKey(p.id)) { UnityEngine.Debug.LogError("[People] id repetido: " + p.id); return byId[p.id]; }
            if (!p.storyProtected && string.IsNullOrEmpty(p.model)) UnityEngine.Debug.LogError("[People] " + p.id + " sem modelo explícito");
            byId[p.id] = p; all.Add(p);
            return p;
        }

        public static void Protect(string id, string displayName, string model, bool female)
            => Add(new PersonDef { id = id, displayName = displayName, model = model, female = female, storyProtected = true });

        public static void MarkProtectedDone() { ProtectedRegistered = true; }

        /// <summary>True when the name belongs to a protected story character (exact display name).</summary>
        public static bool IsProtectedName(string name)
        {
            foreach (var p in all) if (p.storyProtected && p.displayName == name) return true;
            return false;
        }
    }
}
