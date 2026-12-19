using UnityEngine;

namespace TheLastCounty
{
    public enum Activity { Asleep, AtHome, ToWork, Working, ToHome }

    /// <summary>What a person is doing at a given time, and since when (hours).</summary>
    public struct RoutineState
    {
        public Activity activity;
        public float since;
        public override string ToString() => activity + "@" + since.ToString("0.00");
    }

    /// <summary>
    /// Routines are a pure function of the clock: where someone should be is always computed from the day and the
    /// hour, never simulated off-screen and never saved. Loading a save, sleeping or arriving from far away gives the
    /// same answer as watching the whole day.
    /// </summary>
    public static class Routines
    {
        /// <summary>A work day: wake, leave home, the shift (the workplace's opening hours), back home, bed.</summary>
        public struct Shift { public float wake, leave, start, end, homeBy, bed; }

        /// <summary>The shift of a person, from the opening hours of the workplace. False if the person has no routine.</summary>
        public static bool ShiftOf(PersonDef p, out Shift s)
        {
            s = default;
            if (p == null || p.storyProtected || string.IsNullOrEmpty(p.routine)) return false;
            var work = Places.Get(p.work);
            if (work == null) return false;
            switch (p.routine)
            {
                case "turno_lanchonete":
                    // the cook opens the diner: leaves home in time to walk there with a quarter of an hour to spare
                    // (the walk is measured on the real route), out at closing time
                    float lead = Mathf.Max(0.75f, p.commuteHours) + 0.25f;
                    s.start = work.opens; s.end = work.closes;
                    s.leave = s.start - lead; s.wake = s.leave - 0.5f;
                    s.homeBy = s.end + lead; s.bed = 21.5f;
                    return true;
            }
            return false;
        }

        public static RoutineState Resolve(PersonDef p, int day, float hour)
        {
            var st = new RoutineState { activity = Activity.AtHome, since = 0f };
            if (!ShiftOf(p, out var s)) return st;
            hour = Mathf.Repeat(hour, 24f);
            if (hour < s.wake) { st.activity = Activity.Asleep; st.since = s.bed - 24f; }
            else if (hour >= s.bed) { st.activity = Activity.Asleep; st.since = s.bed; }
            else if (hour < s.leave) { st.activity = Activity.AtHome; st.since = s.wake; }
            else if (hour < s.start) { st.activity = Activity.ToWork; st.since = s.leave; }
            else if (hour < s.end) { st.activity = Activity.Working; st.since = s.start; }
            else if (hour < s.homeBy) { st.activity = Activity.ToHome; st.since = s.end; }
            else { st.activity = Activity.AtHome; st.since = s.homeBy; }
            return st;
        }

        /// <summary>Real seconds one game hour lasts at this hour (nights pass faster, see DayNight).</summary>
        public static float SecondsPerHourAt(float hour)
        {
            var dn = DayNight.I;
            if (dn == null) return 75f;
            bool night = hour < 5.5f || hour >= 20.5f;
            return night ? dn.NightSecondsPerHour : dn.SecondsPerHour;
        }
    }
}
