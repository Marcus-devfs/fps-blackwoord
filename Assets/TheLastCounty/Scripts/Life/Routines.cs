using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Going = walking to a place that is not work nor home; Visiting = there as a customer or for leisure.</summary>
    public enum Activity { Asleep, AtHome, ToWork, Working, ToHome, Going, Visiting }

    /// <summary>What a person is doing at a given time, and since when (hours).</summary>
    public struct RoutineState
    {
        public Activity activity;
        public float since;
        /// <summary>Game hours since <see cref="since"/> (also right across midnight).</summary>
        public float elapsed;
        /// <summary>The place the person is at, or walking to; and where the walk started (walks only).</summary>
        public string place, origin;
        /// <summary>Stop of the day plan (-1: home).</summary>
        public int stop;
        public bool Walking => activity == Activity.ToWork || activity == Activity.ToHome || activity == Activity.Going;
        public override string ToString() => activity + "@" + since.ToString("0.00") + (place != null ? ">" + place : "");
    }

    /// <summary>
    /// Routines are a pure function of the clock: where someone should be is always computed from the day and the
    /// hour, never simulated off-screen and never saved. Loading a save, sleeping or arriving from far away gives the
    /// same answer as watching the whole day. A day is the person's list of stops (<see cref="PersonDef.plan"/>), with
    /// the walks between them timed from the real routes.
    /// </summary>
    public static class Routines
    {
        /// <summary>A work day: wake, leave home, the shift, back home, bed (the work stop of the plan).</summary>
        public struct Shift { public float wake, leave, start, end, homeBy, bed; }

        public struct Seg { public Activity act; public float start, end; public string place, origin; public int stop; }

        public class Timeline { public float wake, bed; public readonly List<Seg> segs = new List<Seg>(); }

        static readonly Dictionary<PersonDef, Timeline> even = new Dictionary<PersonDef, Timeline>(), odd = new Dictionary<PersonDef, Timeline>();

        /// <summary>After the walk durations of a person change (the director measures the routes at boot).</summary>
        public static void Invalidate(PersonDef p) { if (p != null) { even.Remove(p); odd.Remove(p); } }
        public static void InvalidateAll() { even.Clear(); odd.Clear(); }

        /// <summary>Lead time to be somewhere on time: the walk (at night pace, the longest), at least 3/4 h, plus 1/4 h.</summary>
        public static float Lead(float walkHours) => Mathf.Max(0.75f, walkHours) + 0.25f;

        public static bool HasRoutine(PersonDef p) => p != null && !p.storyProtected && !string.IsNullOrEmpty(p.routine) && p.plan != null && p.plan.Count > 0;

        /// <summary>The place of a stop (a stop "at home" is the person's own home).</summary>
        public static string PlaceOf(PersonDef p, Stop s) => s.place == Stop.Home ? p.home : s.place;

        static float From(PersonDef p, Stop s) { var pl = Places.Get(PlaceOf(p, s)); return s.from >= 0f ? s.from : pl != null ? pl.opens : 8f; }
        static float To(PersonDef p, Stop s) { var pl = Places.Get(PlaceOf(p, s)); return s.to >= 0f ? s.to : pl != null ? pl.closes : 17f; }

        // ---- the clock runs at two paces (DayNight): game hours and real seconds
        static float Pace(float h)
        {
            var dn = DayNight.I;
            h = Mathf.Repeat(h, 24f);
            bool night = h < 5.5f || h >= 20.5f;
            return night ? (dn != null ? dn.NightSecondsPerHour : 42f) : (dn != null ? dn.SecondsPerHour : 75f);
        }
        static float NextChange(float h)
        {
            float b = Mathf.Floor(h / 24f) * 24f;
            foreach (float x in new[] { 5.5f, 20.5f, 29.5f, 44.5f }) if (b + x > h + 1e-4f) return b + x;
            return b + 53.5f;
        }
        static float PrevChange(float h)
        {
            float b = Mathf.Floor(h / 24f) * 24f;
            foreach (float x in new[] { 20.5f, 5.5f, -3.5f, -18.5f }) if (b + x < h - 1e-4f) return b + x;
            return b - 27.5f;
        }
        /// <summary>The game hour after <paramref name="secs"/> real seconds from <paramref name="h"/>.</summary>
        public static float HourAfter(float h, float secs)
        {
            for (int guard = 0; guard < 16 && secs > 0f; guard++)
            {
                float nb = NextChange(h), p = Pace(h + 1e-3f), cap = (nb - h) * p;
                if (secs <= cap) return h + secs / p;
                secs -= cap; h = nb;
            }
            return h;
        }
        /// <summary>The game hour <paramref name="secs"/> real seconds before <paramref name="h"/>.</summary>
        public static float HourBefore(float h, float secs)
        {
            for (int guard = 0; guard < 16 && secs > 0f; guard++)
            {
                float pb = PrevChange(h), p = Pace(h - 1e-3f), cap = (h - pb) * p;
                if (secs <= cap) return h - secs / p;
                secs -= cap; h = pb;
            }
            return h;
        }
        /// <summary>Real seconds between two game hours of the same day (h1 may run past 24).</summary>
        public static float SecondsBetween(float h0, float h1)
        {
            float s = 0f;
            for (int guard = 0; guard < 16 && h0 < h1; guard++)
            {
                float nb = Mathf.Min(NextChange(h0), h1);
                s += (nb - h0) * Pace(h0 + 1e-3f);
                h0 = nb;
            }
            return s;
        }

        /// <summary>Walks are timed with some slack: steering round people and furniture costs a little.</summary>
        static float Slack(float secs) => secs * 1.15f + 20f;

        public static Timeline TimelineOf(PersonDef p, int day)
        {
            if (!HasRoutine(p)) return null;
            bool isOdd = p.planOdd != null && (day & 1) == 1;
            var cache = isOdd ? odd : even;
            if (cache.TryGetValue(p, out var tl)) return tl;
            tl = new Timeline();
            var plan = p.PlanFor(day); var legs = p.LegsFor(day);
            float Leg(int i) => i < legs.Count ? legs[i] : 60f;
            string at = p.home; float prevEnd = -1f; float firstDep = 0f; bool lastWork = false;
            for (int i = 0; i < plan.Count; i++)
            {
                var s = plan[i];
                string place = PlaceOf(p, s);
                float from = From(p, s), to = To(p, s), secs = Leg(i);
                bool work = place == p.work, home = place == p.home;
                float dep, arr;
                if (s.arriveBy)
                {
                    arr = from;
                    dep = HourBefore(from - 0.1f, Slack(secs));
                    if (i > 0 && dep < prevEnd) { dep = prevEnd; arr = Mathf.Max(from, HourAfter(dep, secs)); }
                }
                else
                {
                    dep = i == 0 ? from : (s.from >= 0f ? Mathf.Max(prevEnd, s.from) : prevEnd);
                    arr = HourAfter(dep, secs);
                }
                // waiting a while longer where they were before setting off
                if (i > 0 && dep > prevEnd && tl.segs.Count > 0) { var last = tl.segs[tl.segs.Count - 1]; last.end = dep; tl.segs[tl.segs.Count - 1] = last; }
                if (to < arr + 0.05f) to = arr + 0.05f;   // a content slip: at least a moment there
                if (i == 0) firstDep = dep;
                tl.segs.Add(new Seg { act = home ? Activity.ToHome : work ? Activity.ToWork : Activity.Going, start = dep, end = arr, place = place, origin = at, stop = i });
                tl.segs.Add(new Seg { act = home ? Activity.AtHome : work ? Activity.Working : Activity.Visiting, start = arr, end = to, place = place, stop = i });
                prevEnd = to; at = place; lastWork = work && s.arriveBy;
            }
            float homeBy = prevEnd;
            if (at != p.home)
            {
                float legHome = Leg(plan.Count);
                homeBy = HourAfter(prevEnd, lastWork ? Slack(legHome) : legHome + 10f);
                tl.segs.Add(new Seg { act = Activity.ToHome, start = prevEnd, end = homeBy, place = p.home, origin = at, stop = -1 });
            }
            tl.wake = firstDep - 0.5f;
            tl.bed = Mathf.Max(p.bed, homeBy + 0.25f);
            tl.segs.Insert(0, new Seg { act = Activity.AtHome, start = tl.wake, end = firstDep, place = p.home, stop = -1 });
            tl.segs.Add(new Seg { act = Activity.AtHome, start = homeBy, end = tl.bed, place = p.home, stop = -1 });
            cache[p] = tl;
            return tl;
        }

        /// <summary>The shift of a person (the work stop of the plan). False if the person has no work.</summary>
        public static bool ShiftOf(PersonDef p, out Shift s) => ShiftOf(p, 0, out s);

        public static bool ShiftOf(PersonDef p, int day, out Shift s)
        {
            s = default;
            var tl = TimelineOf(p, day);
            if (tl == null) return false;
            bool found = false;
            foreach (var g in tl.segs)
            {
                if (g.act == Activity.ToWork && !found) s.leave = g.start;
                if (g.act == Activity.Working && !found) { s.start = g.start; s.end = g.end; found = true; }
                if (g.act == Activity.ToHome) s.homeBy = g.end;
            }
            if (!found) return false;
            // a worker who arrives early waits on the job: the shift starts at the opening hour of the plan's stop
            foreach (var st in p.PlanFor(day)) if (PlaceOf(p, st) == p.work) { s.start = From(p, st); break; }
            s.wake = tl.wake; s.bed = tl.bed;
            return true;
        }

        static bool Find(Timeline tl, float h, out RoutineState st)
        {
            st = default;
            foreach (var g in tl.segs)
                if (h >= g.start && h < g.end)
                {
                    st = new RoutineState { activity = g.act, since = g.start, elapsed = h - g.start, place = g.place, origin = g.origin, stop = g.stop };
                    return true;
                }
            return false;
        }

        public static RoutineState Resolve(PersonDef p, int day, float hour)
        {
            var st = new RoutineState { activity = Activity.AtHome, since = 0f, place = p != null ? p.home : null, stop = -1 };
            var tl = TimelineOf(p, day);
            if (tl == null) return st;
            hour = Mathf.Repeat(hour, 24f);
            if (hour < tl.wake)
            {
                // still last night's evening (night owls), or asleep since last night's bed time
                var prev = TimelineOf(p, day - 1);
                if (prev != null && Find(prev, hour + 24f, out var late)) return late;
                float bedPrev = prev != null ? prev.bed : 22f;
                return new RoutineState { activity = Activity.Asleep, since = bedPrev - 24f, elapsed = hour - (bedPrev - 24f), place = p.home, stop = -1 };
            }
            if (Find(tl, hour, out var now)) return now;
            return new RoutineState { activity = Activity.Asleep, since = tl.bed, elapsed = hour - tl.bed, place = p.home, stop = -1 };
        }

        /// <summary>Real seconds one game hour lasts at this hour (nights pass faster, see DayNight).</summary>
        public static float SecondsPerHourAt(float hour)
        {
            var dn = DayNight.I;
            if (dn == null) return 75f;
            hour = Mathf.Repeat(hour, 24f);
            bool night = hour < 5.5f || hour >= 20.5f;
            return night ? dn.NightSecondsPerHour : dn.SecondsPerHour;
        }
    }
}
