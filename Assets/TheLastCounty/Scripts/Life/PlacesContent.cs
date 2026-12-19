using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The places of the M1 demonstration (Vila da Encruzilhada, Vale do Cedro): Irene Haskell's house and the
    /// Lanchonete Encruzilhada. Positions come from the valley places as RuralRegion.cs builds them (same local
    /// coordinates), so nothing in the world is moved or rebuilt.
    /// </summary>
    public static class PlacesContent
    {
        public static void Register()
        {
            Places.Reset();
            Places.Add(new PlaceDef { id = "casa_haskell", displayName = "Casa Haskell", poi = "casa_sul", kind = PlaceKind.Home });
            Places.Add(new PlaceDef { id = "lanchonete_encruzilhada", displayName = "Lanchonete Encruzilhada", poi = "diner", kind = PlaceKind.Diner, opens = 6f, closes = 15f });
        }

        /// <summary>Fills the world positions of every place (call once the valley is built). Returns how many resolved.</summary>
        public static int Resolve(WorldRefs refs)
        {
            int n = 0;
            foreach (var pl in Places.All)
            {
                var poi = WorldMap.PoiById(pl.poi);
                if (poi == null) { Debug.LogWarning("[Places] " + pl.id + ": local do vale '" + pl.poi + "' não existe"); continue; }
                pl.pathOut.Clear();
                pl.roadS = poi.s; pl.side = poi.side;
                Vector3 G(Vector2 p) => WorldMap.Ground(p);
                Vector2 toPlace = (poi.pos - poi.roadPt).normalized;
                Vector3 roadside = G(poi.roadPt + toPlace * (WorldMap.ValleyRoadWidth * 0.5f + 1.3f));
                switch (pl.kind)
                {
                    case PlaceKind.Home:
                    {
                        // House() in RuralRegion.cs: 10 x 9 m at the place's origin, front door at local (0, -4.5),
                        // the free floor just inside it; the drive ends at local (0, -8)
                        pl.pathOut.Add(G(poi.Local(0f, -3.4f)));
                        pl.pathOut.Add(G(poi.Local(0f, -6.4f)));
                        pl.pathOut.Add(G(poi.Local(0f, -9f)));
                        pl.pathOut.Add(G(Vector2.Lerp(poi.roadPt, poi.pos, 0.5f) + new Vector2(6f, 0f)));
                        pl.pathOut.Add(roadside);
                        pl.center = G(poi.Local(0f, 0f)); pl.innerRadius = 4.5f;
                        pl.staffSpot = pl.pathOut[0]; pl.staffYaw = poi.yaw;
                        break;
                    }
                    case PlaceKind.Diner:
                    {
                        // the diner building sits at local (0, 5): building (x, z) = place (x, z + 5). Counter along
                        // building z = 2.4 (x -5.5..2.5), stools in front, stove and fridge behind, tables at z = -3.2.
                        Vector3 balcao = Vector3.zero; float byaw = poi.yaw + 180f; bool found = false;
                        foreach (var s in refs.valleySpots)
                            if (s.poi == pl.poi && s.kind == "balcao") { balcao = s.pos; byaw = s.yaw; found = true; break; }
                        if (!found) balcao = G(poi.Local(-1.5f, 8.4f));
                        float floorY = balcao.y;
                        Vector3 F(float x, float z) { var q = poi.Local(x, z); return new Vector3(q.x, floorY, q.y); }
                        pl.staffSpot = balcao; pl.staffYaw = byaw;
                        pl.altSpot = F(-4.2f, 8.5f); pl.altYaw = poi.yaw;          // at the stove, back to the room
                        pl.counter = F(-0.4f, 7.4f) + Vector3.up * 1.05f;          // counter top, between two stools
                        pl.center = F(0f, 5f); pl.innerRadius = 7f;
                        pl.pathOut.Add(balcao);
                        pl.pathOut.Add(F(4f, 8.6f));       // round the open end of the counter
                        pl.pathOut.Add(F(4f, 4.2f));
                        pl.pathOut.Add(F(0f, 4.2f));       // aisle between the tables
                        pl.pathOut.Add(F(0f, 0.9f));       // just inside the front door
                        pl.pathOut.Add(G(poi.Local(0f, -1.4f)));
                        pl.pathOut.Add(G(poi.Local(0f, -8f)));   // across the lot
                        pl.pathOut.Add(roadside);
                        break;
                    }
                }
                pl.resolved = true; n++;
            }
            return n;
        }
    }
}
