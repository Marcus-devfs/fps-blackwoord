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
        const float Ahead = 170f;

        /// <summary>
        /// -1 in Blackwood, 1 in Ashford, 0 on the valley road and in the valley. The towns are divided by the works on Rota 9. (It used to
        /// be a line at z -200, which left the Hale barn, at z -214, "in the valley": the marker ran off along the road at the barn door.)
        /// </summary>
        public static int Side(Vector3 p)
        {
            if (p.z < WorldMap.CoreMinZ - 10f) return 0;
            if (p.z < 20f && p.x > 380f && p.x < 740f && WorldMap.ValleyNearest(new Vector2(p.x, p.z), out _) < 70f) return 0;
            return p.x < WorldMap.SlopeWorks.x ? -1 : 1;
        }

        public static Vector3 Next(Vector3 from, Vector3 goal)
        {
            float L = WorldMap.ValleyLength; if (L < 200f) return goal;
            int g = Side(goal), p = Side(from); if (g == 0 || g == p) return goal;   // the goal is down in the valley, or on this side
            bool east = g > 0; float d = WorldMap.ValleyNearest(new Vector2(from.x, from.z), out float s);
            if (p != 0 && d > 90f) s = east ? 0f : L;                                // still to reach the valley road
            else { s += east ? Ahead : -Ahead; if (s >= L || s <= 0f) return goal; }
            return WorldMap.Ground(WorldMap.ValleyPoint(s, out _), 4f);
        }
    }
}
