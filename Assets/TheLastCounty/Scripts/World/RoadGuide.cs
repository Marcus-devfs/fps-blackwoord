using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// 1.0: between Blackwood and Ashford the only way through is the valley road (Rota 9 is closed for works after the pass). A marker
    /// drawn straight at the goal led the player into the barrier, so while the goal is on the other side the marker walks along the
    /// road ahead of the player instead. The maps go on showing the goal itself.
    /// </summary>
    public static class RoadGuide
    {
        const float Step = 25f, Ahead = 170f;
        static Vector2[] pts;

        public static Vector3 Next(Vector3 from, Vector3 goal)
        {
            float L = WorldMap.ValleyLength; if (L < 200f) return goal;
            if (pts == null || pts.Length != Mathf.CeilToInt(L / Step) + 1) { pts = new Vector2[Mathf.CeilToInt(L / Step) + 1]; for (int i = 0; i < pts.Length; i++) pts[i] = WorldMap.ValleyPoint(Mathf.Min(L, i * Step), out _); }
            Vector2 a = pts[0], b = pts[pts.Length - 1], p = new Vector2(from.x, from.z), g = new Vector2(goal.x, goal.z);
            float x = b.x - 12f; if (g.x > x ? p.x > x && p.y > -120f : p.x < a.x + 60f && p.y > -200f) return goal;   // already on that side
            if (g.y < -230f || g.x > a.x + 25f && g.x <= x) return goal;                                               // the goal is down in the valley, or in the closed stretch
            bool east = g.x > x; int best = 0; float bd = float.MaxValue; for (int i = 0; i < pts.Length; i++) { float d = (pts[i] - p).sqrMagnitude; if (d < bd) { bd = d; best = i; } }
            float s = best * Step; int k;
            if (bd > 90f * 90f && (east ? p.x < a.x + 60f && p.y > -200f : p.x > x && p.y > -120f)) k = east ? 0 : pts.Length - 1;   // still to reach the valley road
            else { s += east ? Ahead : -Ahead; if (s >= L || s <= 0f) return goal; k = Mathf.Clamp(Mathf.RoundToInt(s / Step), 0, pts.Length - 1); }
            return WorldMap.Ground(pts[k], 4f);
        }
    }
}
