using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// The places of the county (Fase 3, Condado Vivo). Every one sits on a building the world already has: positions
    /// come from the builders' own local coordinates (RuralRegion.cs for the valley, AshfordWorld.cs and
    /// WorldExpansion.cs for Ashford), so nothing is moved or rebuilt. Eight places serve the player (Copper Kettle,
    /// Mercado Lane, Lanchonete Rota 9, Posto Cedro, Oficina do Dutch, Lanchonete Encruzilhada, Mercadinho Cedro and the
    /// truck stop's vending machine); the rest are homes, workplaces without a counter and two outdoor spots.
    /// </summary>
    public static class PlacesContent
    {
        public const string CopperKettle = "copper_kettle", MercadoLane = "mercado_lane", Rota9 = "lanchonete_rota9", Posto = "posto_cedro",
            Oficina = "oficina_dutch", Encruzilhada = "lanchonete_encruzilhada", Mercadinho = "mercadinho_cedro", Parada = "parada_caminhoes", Praca = "praca_harlan";

        // Ashford houses (WorldExpansion.cs): Maple Street north and south rows, Oak Street
        public static readonly float[] MapleNorth = { 872f, 897f, 922f, 947f }, MapleSouth = { 872f, 897f, 922f }, Oak = { 858f, 882f, 906f, 930f, 954f };

        public static void Register()
        {
            Places.Reset();
            // ---- Vale do Cedro (Vila da Encruzilhada)
            Places.Add(new PlaceDef { id = "casa_haskell", displayName = "Casa Haskell", poi = "casa_sul", kind = PlaceKind.Home, region = Region.Valley });
            Places.Add(new PlaceDef
            {
                id = Encruzilhada, displayName = "Lanchonete Encruzilhada", poi = "diner", kind = PlaceKind.Diner, region = Region.Valley, opens = 6f, closes = 15f,
                menu = new[] { Food.Sandwich.id, Food.Pie.id, Food.Coffee.id }, buys = new[] { Food.Bluegill.id, Food.Perch.id, Food.Bass.id, Food.Trout.id, Food.Catfish.id, Food.Pike.id, Food.Egg.id }, greeting = "Pra viagem ou pra agora? Leva que eu embrulho.",
            });
            Places.Add(new PlaceDef
            {
                id = Posto, displayName = "Posto Cedro", poi = "posto", kind = PlaceKind.Kiosk, region = Region.Valley, opens = 6f, closes = 22f,
                menu = new[] { Food.Coffee.id, Food.Chips.id, Food.Wrapped.id }, greeting = "Bomba é self-service, pode encher. Aqui dentro só café, salgadinho e o sanduíche da geladeira.",
            });
            Places.Add(new PlaceDef { id = "fundos_posto", displayName = "Quartinho dos fundos (Posto Cedro)", poi = "posto", kind = PlaceKind.Home, region = Region.Valley, cluster = "posto" });
            Places.Add(new PlaceDef
            {
                id = Mercadinho, displayName = "Mercadinho Cedro", poi = "loja", kind = PlaceKind.Shop, region = Region.Valley, opens = 8f, closes = 20f,
                menu = new[] { Food.Apple.id, Food.Beans.id, Food.Jerky.id, Food.Bar.id, Food.Rod.id, Food.Worm.id, Food.CornBait.id, Food.Lure.id }, buys = new[] { Food.Venison.id, Food.DeerHide.id, Food.WolfPelt.id, Food.Bluegill.id, Food.Perch.id, Food.Bass.id, Food.Trout.id, Food.Catfish.id, Food.Pike.id, Food.Egg.id }, greeting = "Fiado não, investigador. Mas o feijão em lata é o mais barato do vale.",
            });
            Places.Add(new PlaceDef { id = "fundos_mercadinho", displayName = "Casa nos fundos (Mercadinho Cedro)", poi = "loja", kind = PlaceKind.Home, region = Region.Valley, cluster = "loja" });
            Places.Add(new PlaceDef { id = Oficina, displayName = "Oficina Rural do Dutch", poi = "oficina", kind = PlaceKind.Garage, region = Region.Valley, opens = 7f, closes = 18f });
            Places.Add(new PlaceDef { id = "fundos_oficina", displayName = "Quartinho da oficina", poi = "oficina", kind = PlaceKind.Home, region = Region.Valley, cluster = "oficina" });
            Places.Add(new PlaceDef
            {
                id = Parada, displayName = "Parada de Caminhões (máquina de lanches)", poi = "caminhoes", kind = PlaceKind.Vending, region = Region.Valley, opens = 0f, closes = 24f,
                selfService = true, menu = new[] { Food.Bar.id, Food.Chips.id, Food.Coffee.id },
            });

            // ---- Ashford
            Places.Add(new PlaceDef
            {
                id = CopperKettle, displayName = "Copper Kettle", kind = PlaceKind.Diner, region = Region.Ashford, opens = 0f, closes = 24f, protectedStaff = new[] { "Sal Romano" },
                menu = new[] { Food.Coffee.id, Food.PeachPie.id, Food.Meatloaf.id, Food.Sandwich.id }, greeting = "O Sal cuida do bar, eu cuido do resto. A torta de pêssego saiu agora.",
            });
            Places.Add(new PlaceDef
            {
                id = MercadoLane, displayName = "Mercado Lane", kind = PlaceKind.Shop, region = Region.Ashford, opens = 7f, closes = 20f, protectedStaff = new[] { "Peggy Lane" },
                menu = new[] { Food.Apple.id, Food.Bread.id, Food.Beans.id, Food.Jerky.id, Food.Rod.id, Food.Worm.id, Food.CornBait.id, Food.Lure.id }, buys = new[] { Food.Venison.id, Food.WolfMeat.id, Food.DeerHide.id, Food.WolfPelt.id, Food.Bluegill.id, Food.Perch.id, Food.Bass.id, Food.Trout.id, Food.Catfish.id, Food.Pike.id, Food.Egg.id }, greeting = "Pão de ontem sai pela metade. O de hoje, só depois das dez.",
            });
            Places.Add(new PlaceDef
            {
                id = Rota9, displayName = "Lanchonete Rota 9", kind = PlaceKind.Diner, region = Region.Ashford, opens = 6f, closes = 24f,
                menu = new[] { Food.Burger.id, Food.Sandwich.id, Food.Coffee.id }, greeting = "Hambúrguer na chapa, cinco minutos. Mostarda e cebola, a casa não economiza.",
            });
            Places.Add(new PlaceDef { id = "ferragens_tan", displayName = "Ferragens Tan (calçada)", kind = PlaceKind.Workplace, region = Region.Ashford, opens = 8f, closes = 17f });
            Places.Add(new PlaceDef { id = "cinema_rex", displayName = "Cinema Rex (portaria)", kind = PlaceKind.Workplace, region = Region.Ashford, opens = 10f, closes = 22f });
            Places.Add(new PlaceDef { id = "forum", displayName = "Fórum e Prefeitura (portaria)", kind = PlaceKind.Workplace, region = Region.Ashford, opens = 8f, closes = 17f });
            Places.Add(new PlaceDef { id = "rota_correio", displayName = "Entrega do correio", kind = PlaceKind.Workplace, region = Region.Ashford, opens = 8f, closes = 14f });
            Places.Add(new PlaceDef { id = "calcada_pensao", displayName = "Calçada da pensão", kind = PlaceKind.Outdoor, region = Region.Ashford, opens = 9f, closes = 17f });
            Places.Add(new PlaceDef { id = "sitio_kowalski", displayName = "Sítio Kowalski (pátio)", kind = PlaceKind.Workplace, region = Region.Ashford, opens = 7f, closes = 17f });
            Places.Add(new PlaceDef { id = "sitio_brennan", displayName = "Sítio Brennan (pátio)", kind = PlaceKind.Workplace, region = Region.Ashford, opens = 8f, closes = 16f });
            Places.Add(new PlaceDef { id = Praca, displayName = "Praça Harlan", kind = PlaceKind.Outdoor, region = Region.Ashford });
            Places.Add(new PlaceDef { id = "pensao", displayName = "Pensão Ashford", kind = PlaceKind.Home, region = Region.Ashford });
            Places.Add(new PlaceDef { id = "motel_quarto_2", displayName = "Motel Pinheiral, quarto 2", kind = PlaceKind.Home, region = Region.Ashford });
            Places.Add(new PlaceDef { id = "motel_quarto_3", displayName = "Motel Pinheiral, quarto 3", kind = PlaceKind.Home, region = Region.Ashford });
            for (int i = 0; i < MapleNorth.Length; i++) Places.Add(new PlaceDef { id = "casa_maple_n" + (i + 1), displayName = "Casa na Rua Maple", kind = PlaceKind.Home, region = Region.Ashford });
            for (int i = 0; i < MapleSouth.Length; i++) Places.Add(new PlaceDef { id = "casa_maple_s" + (i + 1), displayName = "Casa na Rua Maple", kind = PlaceKind.Home, region = Region.Ashford });
            for (int i = 0; i < Oak.Length; i++) Places.Add(new PlaceDef { id = "casa_oak_" + (i + 1), displayName = "Casa na Rua Oak", kind = PlaceKind.Home, region = Region.Ashford });
        }

        // ------------------------------------------------------------------ resolving on the built world

        static List<DoorInteractable> doors;

        /// <summary>The door nearest to p (within 1.8 m), or null.</summary>
        static DoorInteractable DoorNear(Vector3 p)
        {
            DoorInteractable best = null; float bd = 1.8f;
            foreach (var d in doors)
            {
                if (d == null) continue;
                float dd = Ext.FlatDistance(d.transform.position, p);
                if (dd < bd && Mathf.Abs(d.transform.position.y - p.y) < 2.5f) { bd = dd; best = d; }
            }
            return best;
        }

        static Vector3 Floor(Vector3 p) { p.y = Ext.StandHeight(p, p.y + 0.3f); return p; }

        static BeatPoint Bp(Vector3 pos, float yaw, float waitMin, float waitMax) => new BeatPoint { pos = pos, yaw = yaw, waitMin = waitMin, waitMax = waitMax };

        /// <summary>A building of the world, read in its own local frame (x across, z from back to front: the front is -z).</summary>
        struct Bld
        {
            public Transform t;
            public Vector3 P(float x, float z) => Floor(t.TransformPoint(new Vector3(x, 0.2f, z)));
            public Vector3 Top(float x, float y, float z) => t.TransformPoint(new Vector3(x, y, z));
            public float Yaw(float local) => t.eulerAngles.y + local;
        }

        /// <summary>The expansion building (WorldExpansion.cs) standing at (x, z), or null.</summary>
        static Transform Expansion(WorldRefs refs, float x, float z)
        {
            Transform best = null; float bd = 2f;
            foreach (var t in refs.expansion)
            {
                if (t == null) continue;
                float d = Vector2.Distance(new Vector2(t.position.x, t.position.z), new Vector2(x, z));
                if (d < bd) { bd = d; best = t; }
            }
            return best;
        }

        /// <summary>Fills the world positions of every place (call once the world is built). Returns how many resolved.</summary>
        public static int Resolve(WorldRefs refs)
        {
            Physics.SyncTransforms();
            doors = new List<DoorInteractable>(Object.FindObjectsByType<DoorInteractable>(FindObjectsSortMode.None));
            int n = 0;
            foreach (var pl in Places.All)
            {
                pl.pathOut.Clear(); pl.staffBeat.Clear(); pl.visitSpots.Clear(); pl.clusterPath = null; pl.door = null; pl.resolved = false;
                bool ok;
                try { ok = pl.region == Region.Valley ? ResolveValley(pl, refs) : ResolveAshford(pl, refs); }
                catch (System.Exception e) { Debug.LogWarning("[Places] " + pl.id + ": " + e.Message); ok = false; }
                if (!ok) { Debug.LogWarning("[Places] " + pl.id + ": não encontrado no mapa"); continue; }
                if (pl.staffBeat.Count == 0 && pl.pathOut.Count > 0) pl.staffBeat.Add(Bp(pl.staffSpot, pl.staffYaw, 25f, 45f));
                if (pl.center == Vector3.zero && pl.pathOut.Count > 0) pl.center = pl.pathOut[0];
                pl.resolved = true; n++;
            }
            doors = null;
            return n;
        }

        // ------------------------------------------------------------------ valley

        static bool ResolveValley(PlaceDef pl, WorldRefs refs)
        {
            var poi = WorldMap.PoiById(pl.poi);
            if (poi == null) return false;
            pl.roadS = poi.s; pl.side = poi.side;
            Vector3 G(Vector2 p) => WorldMap.Ground(p);
            Vector2 toPlace = (poi.pos - poi.roadPt).normalized;
            Vector3 roadside = G(poi.roadPt + toPlace * (WorldMap.ValleyRoadWidth * 0.5f + 1.3f));
            Vector3 Spot(string kind, out float yaw)
            {
                foreach (var s in refs.valleySpots) if (s.poi == pl.poi && s.kind == kind) { yaw = s.yaw; return s.pos; }
                yaw = poi.yaw; return Vector3.zero;
            }
            // a building of the place at local (0, bz) of the place, same heading: building (x, z) = place (x, z + bz)
            float floorY = 0f;
            Vector3 B(float bz, float x, float z) { var q = poi.Local(x, z + bz); return Floor(new Vector3(q.x, floorY + 0.05f, q.y)); }
            switch (pl.id)
            {
                case "casa_haskell":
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
                    pl.doorPos = G(poi.Local(0f, -4.5f)); pl.door = DoorNear(pl.doorPos);
                    return true;
                }
                case Encruzilhada:
                {
                    // the diner building sits at local (0, 5): building (x, z) = place (x, z + 5). Counter along
                    // building z = 2.4 (x -5.5..2.5), stools in front, stove and fridge behind, tables at z = -3.2.
                    Vector3 balcao = Spot("balcao", out float byaw);
                    if (balcao == Vector3.zero) balcao = G(poi.Local(-1.5f, 8.4f));
                    floorY = balcao.y;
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
                    pl.doorIdx = 4;
                    pl.staffBeat.Add(Bp(balcao, byaw, 25f, 45f));
                    pl.staffBeat.Add(Bp(pl.altSpot, pl.altYaw, 8f, 14f));
                    // customers: between the stools, and standing between the tables
                    pl.visitSpots.Add(Bp(F(-3.975f, 6.0f), poi.yaw, 0f, 0f));
                    pl.visitSpots.Add(Bp(F(1.025f, 6.0f), poi.yaw, 0f, 0f));
                    pl.visitSpots.Add(Bp(F(-3.1f, 1.8f), poi.yaw + 90f, 0f, 0f));
                    pl.visitSpots.Add(Bp(F(0.7f, 1.8f), poi.yaw - 90f, 0f, 0f));
                    return true;
                }
                case Posto:
                case "fundos_posto":
                {
                    // the cash desk: building 8 x 6 at local (0, 9), door at building x -2; counter at (1, 0.6), the
                    // attendant behind it at (1, 1.4) (spot "caixa")
                    Vector3 caixa = Spot("caixa", out float cyaw);
                    floorY = caixa != Vector3.zero ? caixa.y : G(poi.Local(0f, 9f)).y;
                    if (caixa == Vector3.zero) caixa = B(9f, 1f, 1.4f);
                    var inside = new List<Vector3> { caixa, B(9f, -2.2f, 1.3f), B(9f, -2f, -1.9f) };
                    if (pl.id == Posto)
                    {
                        pl.staffSpot = caixa; pl.staffYaw = cyaw;
                        pl.pathOut.AddRange(inside);
                        pl.pathOut.Add(G(poi.Local(-2f, 4.8f)));
                        pl.pathOut.Add(G(poi.Local(-1f, -5f)));    // between the pumps
                        pl.pathOut.Add(roadside);
                        pl.doorIdx = 2;
                        var q = poi.Local(2f, 9.5f); pl.counter = new Vector3(q.x, floorY + 1.1f, q.y);
                        pl.center = B(9f, 0f, 0f); pl.innerRadius = 4f;
                        pl.staffBeat.Add(Bp(caixa, cyaw, 25f, 45f));
                        pl.staffBeat.Add(Bp(B(9f, -2f, 1.5f), poi.yaw, 6f, 10f));   // the shelf
                        pl.visitSpots.Add(Bp(B(9f, -0.6f, -1.1f), poi.yaw, 0f, 0f));
                    }
                    else
                    {
                        // behind the cash desk building, round its side to the front door
                        var behind = G(poi.Local(2.5f, 13.4f));
                        // out to the road round the far side of the building and the canopy
                        pl.pathOut.Add(behind); pl.pathOut.Add(G(poi.Local(7.5f, 13.4f))); pl.pathOut.Add(G(poi.Local(7.5f, 4.6f)));
                        pl.pathOut.Add(G(poi.Local(7.5f, -9f))); pl.pathOut.Add(roadside);
                        pl.staffSpot = behind; pl.staffYaw = poi.yaw;
                        pl.clusterPath = new List<Vector3> { behind, G(poi.Local(5.6f, 13.4f)), G(poi.Local(5.6f, 4.6f)), G(poi.Local(-2f, 4.6f)), inside[2], inside[1], inside[0] };
                        pl.center = behind; pl.innerRadius = 2f;
                    }
                    return true;
                }
                case Mercadinho:
                case "fundos_mercadinho":
                {
                    // building 14 x 10 at local (0, 4): front door at building x -3.5, back door at x 4; the counter
                    // runs along z at x -4.5, the cashier at (-3.6, 0.5) (spot "caixa"); shelves along z at x 0.5, 2.5, 4.5
                    Vector3 caixa = Spot("caixa", out float cyaw);
                    floorY = caixa != Vector3.zero ? caixa.y : G(poi.Local(0f, 4f)).y;
                    if (caixa == Vector3.zero) caixa = B(4f, -3.6f, 0.5f);
                    if (pl.id == Mercadinho)
                    {
                        pl.staffSpot = caixa; pl.staffYaw = cyaw;
                        pl.pathOut.Add(caixa);
                        pl.pathOut.Add(B(4f, -3.6f, -2.6f));
                        pl.pathOut.Add(B(4f, -3.5f, -4.1f));     // inside the front door
                        pl.pathOut.Add(G(poi.Local(-3.5f, -2.4f)));
                        pl.pathOut.Add(G(poi.Local(-3.5f, -7f)));
                        pl.pathOut.Add(roadside);
                        pl.doorIdx = 2;
                        var q = poi.Local(-4.5f, 4f - 0.7f); pl.counter = new Vector3(q.x, floorY + 1.1f, q.y);
                        pl.center = B(4f, 0f, 0f); pl.innerRadius = 6f;
                        pl.staffBeat.Add(Bp(caixa, cyaw, 25f, 45f));
                        pl.staffBeat.Add(Bp(B(4f, -0.6f, 2.0f), poi.yaw + 90f, 8f, 14f));    // restocking the first shelf
                        pl.staffBeat.Add(Bp(B(4f, -1f, 3.4f), poi.yaw, 6f, 10f));            // the fridge
                        Vector3 cl = Spot("cliente", out float clyaw);
                        pl.visitSpots.Add(Bp(cl != Vector3.zero ? cl : B(4f, 1.5f, -1.5f), clyaw, 0f, 0f));
                        pl.visitSpots.Add(Bp(B(4f, 3.5f, 1.5f), poi.yaw + 90f, 0f, 0f));
                    }
                    else
                    {
                        var behind = B(4f, 4f, 7.4f);
                        pl.pathOut.Add(behind);
                        pl.staffSpot = behind; pl.staffYaw = poi.yaw + 180f;
                        pl.clusterPath = new List<Vector3> { behind, B(4f, 4f, 5.9f), B(4f, 4f, 4.0f), B(4f, 3.5f, 3.5f), B(4f, 3.5f, -2.6f), B(4f, -3.0f, -2.6f), caixa };
                        pl.center = behind; pl.innerRadius = 2f;
                    }
                    return true;
                }
                case Oficina:
                case "fundos_oficina":
                {
                    // building 12 x 11 at local (0, 4.5): the bay (an open front) at building x -2, the mechanic's
                    // spot at (-2, 1); repair and tow are Economy's (always available, staff or not)
                    Vector3 mec = Spot("mecanico", out float myaw);
                    floorY = mec != Vector3.zero ? mec.y : G(poi.Local(0f, 4.5f)).y;
                    if (mec == Vector3.zero) mec = B(4.5f, -2f, 1f);
                    if (pl.id == Oficina)
                    {
                        pl.staffSpot = mec; pl.staffYaw = myaw;
                        pl.pathOut.Add(mec);
                        pl.pathOut.Add(B(4.5f, -2f, -4.4f));      // in the bay
                        pl.pathOut.Add(G(poi.Local(-2f, -2.6f)));
                        pl.pathOut.Add(G(poi.Local(-2f, -8f)));
                        pl.pathOut.Add(roadside);
                        pl.doorIdx = 1;
                        pl.center = B(4.5f, 0f, 0f); pl.innerRadius = 6f;
                        pl.staffBeat.Add(Bp(mec, myaw, 25f, 45f));
                        pl.staffBeat.Add(Bp(B(4.5f, 3.3f, 2.0f), poi.yaw + 90f, 10f, 18f));    // the parts counter
                        pl.staffBeat.Add(Bp(B(4.5f, -3.6f, -2.4f), poi.yaw - 90f, 8f, 12f));   // the tool cabinet
                        pl.staffBeat.Add(Bp(B(4.5f, -2f, -4.0f), poi.yaw + 180f, 6f, 10f));    // looking out of the bay
                    }
                    else
                    {
                        var back = B(4.5f, 1.5f, 4.4f);
                        pl.pathOut.Add(back);
                        pl.staffSpot = back; pl.staffYaw = poi.yaw + 180f;
                        pl.clusterPath = new List<Vector3> { back, mec };
                        pl.center = back; pl.innerRadius = 2f;
                    }
                    return true;
                }
                case Parada:
                {
                    // the vending machine at local (14, -2), its glass front facing the road
                    var front = G(poi.Local(14f, -3.4f));
                    pl.pathOut.Add(front);
                    pl.pathOut.Add(G(poi.Local(14f, -10f)));
                    pl.pathOut.Add(roadside);
                    pl.staffSpot = front; pl.staffYaw = poi.yaw;
                    var q = poi.Local(14f, -2.55f); pl.counter = new Vector3(q.x, front.y + 1.1f, q.y);
                    pl.center = front; pl.innerRadius = 3f;
                    pl.visitSpots.Add(Bp(front, poi.yaw, 0f, 0f));
                    return true;
                }
            }
            return false;
        }

        // ------------------------------------------------------------------ Ashford

        static bool ResolveAshford(PlaceDef pl, WorldRefs refs)
        {
            Vector3 G(float x, float z) => WorldMap.Ground(new Vector2(x, z));
            switch (pl.id)
            {
                case CopperKettle:
                {
                    if (refs.ashDiner == null) return false;
                    var b = new Bld { t = refs.ashDiner };   // 16 x 12, front door at x -4; Sal (story) behind the bar at (-2.5, 4.4)
                    pl.staffSpot = b.P(0.8f, 4.4f); pl.staffYaw = b.Yaw(180f);
                    pl.pathOut.Add(pl.staffSpot); pl.pathOut.Add(b.P(2.6f, 4.4f)); pl.pathOut.Add(b.P(2.6f, 1.0f)); pl.pathOut.Add(b.P(-4f, -1.0f));
                    pl.pathOut.Add(b.P(-4f, -4.8f)); pl.pathOut.Add(b.P(-4f, -7.4f));
                    pl.doorIdx = 4;
                    pl.counter = b.Top(1.0f, 1.1f, 2.95f);   // by the register, clear of Sal
                    pl.center = b.P(0f, 0f); pl.innerRadius = 7.5f;
                    pl.staffBeat.Add(Bp(pl.staffSpot, b.Yaw(180f), 20f, 40f));
                    pl.staffBeat.Add(Bp(b.P(2.6f, 4.4f), 0f, 0f, 0f));
                    pl.staffBeat.Add(Bp(b.P(5.6f, 4.6f), b.Yaw(0f), 8f, 14f));      // the stove
                    pl.staffBeat.Add(Bp(b.P(2.6f, 4.4f), 0f, 0f, 0f));
                    pl.staffBeat.Add(Bp(b.P(2.6f, 1.0f), 0f, 0f, 0f));
                    pl.staffBeat.Add(Bp(b.P(3.3f, -2.2f), b.Yaw(-90f), 6f, 12f));   // serving the tables
                    pl.staffBeat.Add(Bp(b.P(2.6f, 1.0f), 0f, 0f, 0f));
                    pl.staffBeat.Add(Bp(b.P(2.6f, 4.4f), 0f, 0f, 0f));
                    // customers (Grace Okafor's table at (4.6, -0.6) and Voss's at (-5.4, -2.2) stay free)
                    pl.visitSpots.Add(Bp(b.P(-3.725f, 1.5f), b.Yaw(0f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(-1.225f, 1.5f), b.Yaw(0f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(0f, -3.6f), b.Yaw(-90f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(-3.6f, -3.6f), b.Yaw(90f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(-0.4f, -0.9f), b.Yaw(0f), 0f, 0f));
                    return true;
                }
                case MercadoLane:
                {
                    if (refs.ashMarket == null) return false;
                    var b = new Bld { t = refs.ashMarket };   // 14 x 12, double door at x 0; Peggy (story) behind the counter at (4.8, -1.6)
                    pl.staffSpot = b.P(4.0f, 4.4f); pl.staffYaw = b.Yaw(180f);   // the butcher's corner at the back
                    pl.pathOut.Add(pl.staffSpot); pl.pathOut.Add(b.P(2.1f, 3.2f)); pl.pathOut.Add(b.P(2.1f, -0.4f)); pl.pathOut.Add(b.P(0f, -2.6f));
                    pl.pathOut.Add(b.P(0f, -4.8f)); pl.pathOut.Add(b.P(0f, -7.4f));
                    pl.doorIdx = 4;
                    pl.counter = b.Top(5.9f, 1.1f, -3.6f);    // the far end of the counter, clear of Peggy
                    pl.center = b.P(0f, 0f); pl.innerRadius = 7f;
                    pl.staffBeat.Add(Bp(pl.staffSpot, b.Yaw(180f), 20f, 35f));
                    pl.staffBeat.Add(Bp(b.P(0f, 3.1f), b.Yaw(180f), 8f, 14f));      // restocking the middle shelf
                    pl.staffBeat.Add(Bp(b.P(-3.6f, 3.1f), b.Yaw(0f), 6f, 10f));     // the back shelf
                    pl.staffBeat.Add(Bp(b.P(0f, 3.1f), 0f, 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(-4.2f, -0.6f), b.Yaw(0f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(0f, -0.6f), b.Yaw(0f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(4.0f, 0.6f), b.Yaw(0f), 0f, 0f));
                    return true;
                }
                case Rota9:
                {
                    var t = Expansion(refs, 1030f, 41f);
                    if (t == null) return false;
                    var b = new Bld { t = t };   // 14 x 10, door at x 0; the Encruzilhada's layout
                    pl.staffSpot = b.P(-1.5f, 3.4f); pl.staffYaw = b.Yaw(180f);
                    pl.altSpot = b.P(-4.2f, 3.5f); pl.altYaw = b.Yaw(0f);
                    pl.pathOut.Add(pl.staffSpot); pl.pathOut.Add(b.P(3.5f, 3.6f)); pl.pathOut.Add(b.P(3.5f, -0.8f)); pl.pathOut.Add(b.P(0f, -0.8f));
                    pl.pathOut.Add(b.P(0f, -4.1f)); pl.pathOut.Add(b.P(0f, -6.4f));
                    pl.doorIdx = 4;
                    pl.counter = b.Top(1.6f, 1.1f, 2.1f);
                    pl.center = b.P(0f, 0f); pl.innerRadius = 7f;
                    pl.staffBeat.Add(Bp(pl.staffSpot, b.Yaw(180f), 25f, 45f));
                    pl.staffBeat.Add(Bp(pl.altSpot, pl.altYaw, 8f, 14f));
                    pl.visitSpots.Add(Bp(b.P(-3.975f, 0.9f), b.Yaw(0f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(1.025f, 0.9f), b.Yaw(0f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(-3.0f, -3.2f), b.Yaw(90f), 0f, 0f));
                    pl.visitSpots.Add(Bp(b.P(0.6f, -3.2f), b.Yaw(-90f), 0f, 0f));
                    return true;
                }
                // workplaces without a counter: the first point of the worker's beat (the person's own beat does the rest)
                case "ferragens_tan": Outdoor(pl, G(893f, 26.7f)); return true;
                case "cinema_rex": Outdoor(pl, G(911f, 13.3f)); return true;
                case "forum": Outdoor(pl, G(933.5f, 13.3f)); return true;
                case "rota_correio": Outdoor(pl, G(842f, 26.7f)); return true;
                case "calcada_pensao": Outdoor(pl, G(858f, 13.4f)); return true;
                case "sitio_kowalski": { var f = WorldMap.AshFarmA; Outdoor(pl, G(f.x + 9f, f.y + 4f)); return true; }
                case "sitio_brennan": { var f = WorldMap.AshFarmB; Outdoor(pl, G(f.x + 8f, f.y - 10f)); return true; }
                case Praca:
                {
                    Outdoor(pl, G(906f, 58.6f));   // from the Oak Street sidewalk
                    pl.visitSpots.Add(Bp(G(900f, 52.9f), 180f, 0f, 0f));   // in front of the benches
                    pl.visitSpots.Add(Bp(G(912f, 52.9f), 180f, 0f, 0f));
                    pl.visitSpots.Add(Bp(G(906f, 48.7f), 0f, 0f, 0f));
                    pl.visitSpots.Add(Bp(G(896f, 50.3f), 180f, 0f, 0f));   // the picnic table
                    pl.visitSpots.Add(Bp(G(909.2f, 51.2f), -90f, 0f, 0f));  // by the flag pole
                    pl.visitSpots.Add(Bp(G(903.0f, 55.2f), 160f, 0f, 0f));
                    pl.center = G(906f, 51f); pl.innerRadius = 9f;
                    return true;
                }
                case "pensao":
                {
                    if (refs.ashInn == null) return false;
                    var b = new Bld { t = refs.ashInn };   // 14 x 10, door at x -4.5, porch 2 m with the railing gap in the middle
                    Home(pl, b, -4.5f, -5f, new[] { new Vector2(-4.5f, -5.6f), new Vector2(-1.6f, -6.3f), new Vector2(-1.6f, -8.0f) });
                    return true;
                }
                case "motel_quarto_2":
                case "motel_quarto_3":
                {
                    var t = Expansion(refs, 1040f, 6f);
                    if (t == null) return false;
                    var b = new Bld { t = t };   // 23 x 7, room doors at x -10.1 + 4.6 i, porch 2 m (railing gap |x| < 3.4)
                    if (pl.id == "motel_quarto_2") Home(pl, b, -5.5f, -3.5f, new[] { new Vector2(-5.5f, -4.5f), new Vector2(-3.0f, -4.6f), new Vector2(-3.0f, -6.6f) });
                    else Home(pl, b, -0.9f, -3.5f, new[] { new Vector2(-0.9f, -4.5f), new Vector2(-0.9f, -6.6f) });
                    return true;
                }
            }
            if (pl.id.StartsWith("casa_"))
            {
                // the expansion houses: 10 x 9, front door at local (0, -4.5), porch 2.4 m, step in the middle
                float x, z;
                if (pl.id.StartsWith("casa_maple_n")) { x = MapleNorth[int.Parse(pl.id.Substring(12)) - 1]; z = -20f; }
                else if (pl.id.StartsWith("casa_maple_s")) { x = MapleSouth[int.Parse(pl.id.Substring(12)) - 1]; z = -48f; }
                else { x = Oak[int.Parse(pl.id.Substring(9)) - 1]; z = 77f; }
                var t = Expansion(refs, x, z);
                if (t == null) return false;
                var b = new Bld { t = t };
                Home(pl, b, 0f, -4.5f, new[] { new Vector2(0f, -5.4f), new Vector2(0f, -7.9f) });
                return true;
            }
            return false;
        }

        static void Outdoor(PlaceDef pl, Vector3 p)
        {
            pl.pathOut.Add(p); pl.staffSpot = p; pl.staffYaw = 0f; pl.center = p; pl.innerRadius = 8f; pl.doorIdx = 0;
        }

        /// <summary>A home: just inside the front door (the free floor of the hall), then out through the door and the porch.</summary>
        static void Home(PlaceDef pl, Bld b, float doorX, float frontZ, Vector2[] outside)
        {
            Vector3 inside = b.P(doorX, frontZ + 1.4f);
            pl.pathOut.Add(inside);
            foreach (var o in outside) pl.pathOut.Add(b.P(o.x, o.y));
            pl.staffSpot = inside; pl.staffYaw = b.Yaw(0f);
            pl.doorPos = b.P(doorX, frontZ); pl.door = DoorNear(pl.doorPos);
            pl.center = b.P(0f, 0f); pl.innerRadius = 4f; pl.doorIdx = 0;
        }
    }
}
