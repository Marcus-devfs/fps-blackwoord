using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    public enum PlaceKind { Home, Diner }

    /// <summary>
    /// A place people live or work in, with a stable id. Opening hours drive the staff; the player-side services of a
    /// place (what the counter sells) live in its shop. Built on top of the existing buildings: nothing is rebuilt.
    /// </summary>
    public class PlaceDef
    {
        public string id, displayName, poi;
        public PlaceKind kind;
        /// <summary>Opening hours (0-24). A home has none.</summary>
        public float opens, closes;

        // ---- resolved on the built world (world positions)
        public bool resolved;
        /// <summary>Walk from deep inside (index 0) out to the road shoulder (last index).</summary>
        public readonly List<Vector3> pathOut = new List<Vector3>();
        /// <summary>Where the staff stands to serve, its yaw, and a second work spot (stove) for idle moves.</summary>
        public Vector3 staffSpot, altSpot; public float staffYaw, altYaw;
        /// <summary>Interaction point on the counter (player side).</summary>
        public Vector3 counter;
        /// <summary>Middle of the room: "inside" checks.</summary>
        public Vector3 center; public float innerRadius = 6f;
        /// <summary>Position along the valley road and side of the road (+1 left, -1 right of the J1 to J2 direction).</summary>
        public float roadS; public int side;

        public bool IsOpenAt(float hour) => kind != PlaceKind.Home && hour >= opens && hour < closes;
        public string HoursText => opens.ToString("00") + ":00 às " + closes.ToString("00") + ":00";
    }

    /// <summary>Registry of places (Fase 3). Filled by <see cref="PlacesContent.Register"/>, resolved once the world is built.</summary>
    public static class Places
    {
        static readonly Dictionary<string, PlaceDef> byId = new Dictionary<string, PlaceDef>();
        static readonly List<PlaceDef> all = new List<PlaceDef>();
        public static IReadOnlyList<PlaceDef> All => all;

        public static void Reset() { byId.Clear(); all.Clear(); }
        public static PlaceDef Get(string id) => id != null && byId.TryGetValue(id, out var p) ? p : null;

        public static PlaceDef Add(PlaceDef p)
        {
            if (p == null || string.IsNullOrEmpty(p.id)) { Debug.LogError("[Places] local sem id"); return null; }
            if (byId.ContainsKey(p.id)) { Debug.LogError("[Places] id repetido: " + p.id); return byId[p.id]; }
            byId[p.id] = p; all.Add(p);
            return p;
        }

        /// <summary>
        /// The walk between two places of the valley: out of the first, along the road shoulder (crossing once, at the
        /// start, when the places face each other across the road), into the second. Both must be resolved.
        /// </summary>
        public static List<Vector3> Route(PlaceDef from, PlaceDef to)
        {
            var r = new List<Vector3>();
            if (from == null || to == null || !from.resolved || !to.resolved) return r;
            r.AddRange(from.pathOut);
            float off = WorldMap.ValleyRoadWidth * 0.5f + 1.3f;
            Vector3 Shoulder(float s, int side)
            {
                Vector2 c = WorldMap.ValleyPoint(s, out Vector2 dir);
                Vector2 left = new Vector2(-dir.y, dir.x);
                return WorldMap.Ground(c + left * side * off);
            }
            if (from.side != to.side) r.Add(Shoulder(from.roadS, to.side));   // cross straight over
            float span = to.roadS - from.roadS;
            int steps = Mathf.Max(0, Mathf.FloorToInt(Mathf.Abs(span) / 8f));
            for (int i = 1; i < steps; i++) r.Add(Shoulder(from.roadS + span * i / steps, to.side));
            for (int i = to.pathOut.Count - 1; i >= 0; i--) r.Add(to.pathOut[i]);
            return r;
        }

        public static float Length(List<Vector3> pts)
        {
            float d = 0f;
            for (int i = 1; i < pts.Count; i++) d += Ext.FlatDistance(pts[i - 1], pts[i]);
            return d;
        }
    }
}
