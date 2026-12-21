using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Home: someone lives there. Workplace/Outdoor: a job or a leisure spot without a counter.</summary>
    public enum PlaceKind { Home, Diner, Shop, Kiosk, Garage, Vending, Workplace, Outdoor }

    public enum Region { Valley, Ashford }

    /// <summary>
    /// A place people live or work in, with a stable id. Opening hours drive the staff; the player-side services of a
    /// place (what the counter sells) live in <see cref="Shops"/>. Built on top of the existing buildings: nothing is rebuilt.
    /// </summary>
    public class PlaceDef
    {
        public string id, displayName, poi;
        public PlaceKind kind;
        public Region region;
        /// <summary>Places sharing a cluster are walked between directly (a back room and its shop, a farm and its house).</summary>
        public string cluster;
        /// <summary>Opening hours (0-24; 0 to 24 is always open). A home has none.</summary>
        public float opens, closes;
        /// <summary>Food sold at the counter (ids of <see cref="Food"/>). Null: no food counter.</summary>
        public string[] menu;
        /// <summary>Mundo Livre: what the counter buys from the player (ids of <see cref="Food"/> with a sell price). Null: buys nothing.</summary>
        public string[] buys;
        /// <summary>Story characters who serve here (they are never moved: the counter only checks they are at it).</summary>
        public string[] protectedStaff;
        /// <summary>No staff needed (a vending machine).</summary>
        public bool selfService;
        /// <summary>Line of whoever serves, shown on the counter window.</summary>
        public string greeting = "Pra viagem ou pra agora? Leva que eu embrulho.";

        // ---- resolved on the built world (world positions)
        public bool resolved;
        /// <summary>Walk from deep inside (index 0: the staff post, or the bed of a home) out to the street (last index).</summary>
        public readonly List<Vector3> pathOut = new List<Vector3>();
        /// <summary>Index in <see cref="pathOut"/> of the last point inside, just past the door (visitors start there).</summary>
        public int doorIdx;
        /// <summary>Where the staff stands to serve, its yaw, and a second work spot (stove) for idle moves.</summary>
        public Vector3 staffSpot, altSpot; public float staffYaw, altYaw;
        /// <summary>More work spots of the staff (shelves, tables): with the alt spot, the beat at work.</summary>
        public readonly List<BeatPoint> staffBeat = new List<BeatPoint>();
        /// <summary>Where visitors stand or sit (counter stools, tables, aisles, benches).</summary>
        public readonly List<BeatPoint> visitSpots = new List<BeatPoint>();
        /// <summary>Interaction point on the counter (player side).</summary>
        public Vector3 counter;
        /// <summary>Middle of the room: "inside" checks.</summary>
        public Vector3 center; public float innerRadius = 6f;
        /// <summary>The front door (homes close it behind people) and where it is.</summary>
        public DoorInteractable door; public Vector3 doorPos;
        /// <summary>A home in the back of a workplace (same cluster): the walk from its first point to the staff post.</summary>
        public List<Vector3> clusterPath;
        /// <summary>The counter: whoever stands at <see cref="staffSpot"/> serves the player.</summary>
        public bool HasCounter => kind == PlaceKind.Diner || kind == PlaceKind.Shop || kind == PlaceKind.Kiosk || kind == PlaceKind.Vending;
        /// <summary>Position along the valley road and side of the road (+1 left, -1 right of the J1 to J2 direction).</summary>
        public float roadS; public int side;

        public bool AlwaysOpen => opens <= 0f && closes >= 24f;
        public bool IsOpenAt(float hour) => kind != PlaceKind.Home && kind != PlaceKind.Workplace && kind != PlaceKind.Outdoor && (AlwaysOpen || hour >= opens && hour < closes);
        public string HoursText => AlwaysOpen ? "0:00 às 24:00 (24 horas)" : Clock(opens) + " às " + Clock(closes);
        public static string Clock(float h) { int m = Mathf.RoundToInt(h * 60f); return (m / 60).ToString("00") + ":" + (m % 60).ToString("00"); }
        public Vector3 Street => pathOut.Count > 0 ? pathOut[pathOut.Count - 1] : center;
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

        /// <summary>The staff walk between two places (home to work): see the other overload.</summary>
        public static List<Vector3> Route(PlaceDef from, PlaceDef to) => Route(from, null, to, null);

        /// <summary>
        /// The walk between two places. A visitor (spot given) walks from that spot to the door; the staff, or someone
        /// at home, from the start of the place's path (behind the counter, the bedroom). In the valley: along the road
        /// shoulder, crossing once when the places face each other. In Ashford: along the sidewalks
        /// (<see cref="Walkways"/>). A back room and its shop (one cluster): the walk the place gives.
        /// </summary>
        public static List<Vector3> Route(PlaceDef from, Vector3? fromSpot, PlaceDef to, Vector3? toSpot)
        {
            var r = new List<Vector3>();
            if (from == null || to == null || !from.resolved || !to.resolved) return r;
            if (from.cluster != null && from.cluster == to.cluster && (from.clusterPath != null || to.clusterPath != null))
            {
                if (fromSpot.HasValue) r.Add(fromSpot.Value);
                if (from.clusterPath != null) r.AddRange(from.clusterPath);
                else for (int i = to.clusterPath.Count - 1; i >= 0; i--) r.Add(to.clusterPath[i]);
                if (toSpot.HasValue) r.Add(toSpot.Value);
                return Clean(r);
            }
            Out(r, from, fromSpot);
            Between(r, from, to);
            Into(r, to, toSpot);
            return Clean(r);
        }

        /// <summary>From where someone is in the place out to its street end (visitors: from their spot via the door).</summary>
        public static void Out(List<Vector3> r, PlaceDef from, Vector3? fromSpot)
        {
            if (fromSpot.HasValue) r.Add(fromSpot.Value);
            for (int i = fromSpot.HasValue ? from.doorIdx : 0; i < from.pathOut.Count; i++) r.Add(from.pathOut[i]);
        }

        /// <summary>From the street end of a place to the street end of another.</summary>
        public static void Between(List<Vector3> r, PlaceDef from, PlaceDef to)
        {
            if (from.region == Region.Valley && to.region == Region.Valley) ValleyShoulder(r, from, to);
            else r.AddRange(Walkways.Path(from.Street, to.Street));
        }

        /// <summary>From the street end of the place in to its first point (staff, home) or to a visitor's spot.</summary>
        public static void Into(List<Vector3> r, PlaceDef to, Vector3? toSpot)
        {
            for (int i = to.pathOut.Count - 1; i >= (toSpot.HasValue ? to.doorIdx : 0); i--) r.Add(to.pathOut[i]);
            if (toSpot.HasValue) r.Add(toSpot.Value);
        }

        /// <summary>Drops points closer than 0.3 m to the previous one (the joints of the pieces of a route).</summary>
        public static List<Vector3> Clean(List<Vector3> r)
        {
            var o = new List<Vector3>(r.Count);
            foreach (var p in r) if (o.Count == 0 || Ext.FlatDistance(o[o.Count - 1], p) > 0.3f) o.Add(p);
            return o;
        }

        static void ValleyShoulder(List<Vector3> r, PlaceDef from, PlaceDef to)
        {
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
        }

        public static float Length(List<Vector3> pts)
        {
            float d = 0f;
            for (int i = 1; i < pts.Count; i++) d += Ext.FlatDistance(pts[i - 1], pts[i]);
            return d;
        }
    }
}
