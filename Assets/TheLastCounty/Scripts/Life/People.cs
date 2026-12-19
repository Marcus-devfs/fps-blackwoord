using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// One stop of a day: be at a place until an hour (hours may run past 24 for the night owls). With
    /// <see cref="arriveBy"/> the person leaves early enough to be there at <see cref="from"/> (work); otherwise they set off
    /// at <see cref="from"/> (or when the previous stop ends) and arrive when the walk is done. Negative hours mean "the
    /// place's opening hours".
    /// </summary>
    public class Stop
    {
        public string place; public float from = -1f, to = -1f; public bool arriveBy;
        /// <summary>A stop at home in the middle of the day (the person's home id is filled in by the plan).</summary>
        public const string Home = "@casa";
        public Stop(string place, float from = -1f, float to = -1f, bool arriveBy = false) { this.place = place; this.from = from; this.to = to; this.arriveBy = arriveBy; }
    }

    /// <summary>A point of a work beat (world position), the heading there and how long to stay (real seconds).</summary>
    public struct BeatPoint { public Vector3 pos; public float yaw, waitMin, waitMax; }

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

        // ---- Fase 3, Condado Vivo: the day as a list of stops (even days; <see cref="planOdd"/> on odd days if set)
        public List<Stop> plan = new List<Stop>(), planOdd;
        /// <summary>Bed time (may be past 24: 25.5 is half past one at night).</summary>
        public float bed = 22f;
        /// <summary>At work, walk these points in a loop (outdoor jobs). Empty: the workplace's own beat (counter, stove).</summary>
        public List<BeatPoint> beat = new List<BeatPoint>();
        /// <summary>One of the nine people at work that Ashford had before the cadastro (smoke test WorkersCheck).</summary>
        public bool ashfordWorker;
        /// <summary>Own lines at work, on the way and on the way home; null = the generic lines of the director.</summary>
        public string[] jobLines, walkLines, homeLines;
        /// <summary>Real seconds each leg of the even and odd plans takes on foot: leg i leads to stop i; the last leg goes
        /// home. Filled by the director once the routes are known (until then a guess of one minute).</summary>
        public List<float> legSeconds = new List<float>(), legSecondsOdd = new List<float>();

        public List<Stop> PlanFor(int day) => planOdd != null && (day & 1) == 1 ? planOdd : plan;
        public List<float> LegsFor(int day) => planOdd != null && (day & 1) == 1 ? legSecondsOdd : legSeconds;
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
            if (p == null || string.IsNullOrEmpty(p.id)) { Debug.LogError("[People] pessoa sem id"); return null; }
            if (byId.ContainsKey(p.id)) { Debug.LogError("[People] id repetido: " + p.id); return byId[p.id]; }
            if (!p.storyProtected && string.IsNullOrEmpty(p.model)) Debug.LogError("[People] " + p.id + " sem modelo explícito");
            if (!p.storyProtected && IsProtectedName(p.displayName)) Debug.LogError("[People] " + p.id + " usa o nome de um personagem da história");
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
