using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// 1.0: what happens in the county while Harper is somewhere else. Every day has its own robberies, thefts and errands of the
    /// organisation; somebody sees them, the police goes there, and hours later there is an arrest or an escape. The day is worked out
    /// from a seed of the story (one counter), so nothing else is saved: the same story always tells the same days, and what Harper
    /// has done (reputation, hideouts brought down) changes how they end. The scenes he runs into are still staged by
    /// <see cref="LivingCounty"/>; here is the rest of the county, heard over the station's radio and read in the menu.
    /// </summary>
    public class CountyLog : MonoBehaviour
    {
        public enum Kind { Assalto, FurtoCarro, Cobranca, Carga, Briga, Invasao }
        public class Case
        {
            public Kind kind; public int day; public float hour, seen, police, end; public string place, placeId, witness, title; public Vector3 pos; public bool caught, org;
            /// <summary>Harper was standing there at the time, so nobody dared: it never happened (saved).</summary>
            public string OffFlag => "condado_nada_" + day + "_" + (int)kind + "_" + Mathf.RoundToInt(hour * 10f);
            /// <summary>0 nobody knows yet, 1 a witness called, 2 the police is on it, 3 closed.</summary>
            public int StageAt(int d, float h) { float t = (d - day) * 24f + h; return t < hour || GameEvents.Has(OffFlag) ? 0 : t < seen ? 0 : t < police ? 1 : t < end ? 2 : 3; }
            public string Text(int stage)
            {
                string what = title + " — " + place + ", " + PlaceDef.Clock(hour) + ".";
                if (stage <= 1) return what + " " + witness;
                if (stage == 2) return what + " A viatura foi ao local e procura os suspeitos.";
                return what + (kind == Kind.Carga ? (caught ? " Barreira na estrada: carga apreendida, dois presos." : " A carga passou. Ninguém viu a placa.") : kind == Kind.Briga ? (caught ? " Dois feridos, os dois presos no hospital." : " Quando a polícia chegou, não havia mais ninguém.") : caught ? " Suspeitos presos." : " Os suspeitos fugiram. Caso em aberto.");
            }
        }

        public static CountyLog I;
        const string SeedKey = "condado_semente";
        static int cacheSeed; static readonly Dictionary<int, List<Case>> days = new Dictionary<int, List<Case>>();
        float tick = 4f; int toldDay = -1; readonly Dictionary<Case, int> told = new Dictionary<Case, int>();

        void Awake() { I = this; days.Clear(); Waypoint.Clear(); }
        void OnDestroy() { if (I == this) I = null; }

        static readonly string[] Shops = { PlacesContent.MercadoLane, PlacesContent.CopperKettle, PlacesContent.Posto, PlacesContent.Mercadinho, PlacesContent.Rota9, PlacesContent.Encruzilhada };
        static readonly (string name, string poi, Vector2 at)[] Farms =
        {
            ("Fazenda Miller", "miller", default), ("Fazenda Dawson", "dawson", default), ("Sítio Kowalski", null, WorldMap.AshFarmA), ("Sítio Brennan", null, WorldMap.AshFarmB),
        };
        static readonly string[] Witnesses =
        {
            "Um cliente que saía ligou para a delegacia.", "A vizinha viu tudo da janela e telefonou.", "Um caminhoneiro avisou pelo rádio.", "Quem trabalhava lá deu o alarme assim que eles saíram.", "Um rapaz de bicicleta foi correndo avisar.",
        };

        /// <summary>The cases of one day, in the order they happen.</summary>
        public static List<Case> Of(int day)
        {
            int seed = GameEvents.Count(SeedKey); if (seed != cacheSeed) { days.Clear(); cacheSeed = seed; }
            if (days.TryGetValue(day, out var l)) return l; l = new List<Case>(); days[day] = l; if (day < 1) return l;
            var r = new Rng(seed * 7919 + day * 104729); int n = r.Range(2, 5); int open = 0; foreach (var h in Hideouts.Defs) if (!Hideouts.IsCleared(h)) open++;
            float help = Mathf.Clamp01(0.45f + Reputation.Value * 0.004f + Org.Cleared * 0.06f);
            for (int i = 0; i < n; i++)
            {
                var c = new Case { day = day }; float x = r.Value, roll = r.Value; int a = r.Range(0, 1000), b = r.Range(0, 1000);
                // the organisation's own business dries up as its places fall
                c.kind = x < 0.3f ? Kind.Assalto : x < 0.52f ? Kind.FurtoCarro : x < 0.66f ? Kind.Invasao : x < 0.8f ? Kind.Cobranca : x < 0.92f ? Kind.Carga : Kind.Briga;
                c.org = c.kind == Kind.Cobranca || c.kind == Kind.Carga || c.kind == Kind.Briga; if (c.org && open == 0) { c.kind = Kind.FurtoCarro; c.org = false; }
                switch (c.kind)
                {
                    case Kind.Assalto: { var p = Places.Get(Shops[a % Shops.Length]); if (p == null || !p.resolved) continue; c.place = p.displayName; c.placeId = p.id; c.pos = p.counter; c.title = "Assalto"; c.hour = p.AlwaysOpen ? r.Range(1f, 23f) : r.Range(p.opens + 0.5f, p.closes - 0.3f); break; }
                    case Kind.FurtoCarro: { bool ash = a % 2 == 0; c.place = ash ? "centro de Ashford" : "centro de Blackwood"; c.pos = WorldMap.Ground(ash ? WorldMap.AshTown : WorldMap.Town); c.title = "Furto de carro"; c.hour = r.Range(0.5f, 23.5f); break; }
                    case Kind.Invasao: case Kind.Cobranca: { var f = Farms[a % Farms.Length]; var poi = f.poi != null ? WorldMap.PoiById(f.poi) : null; c.place = f.name; c.pos = WorldMap.Ground(poi != null ? poi.pos : f.at); c.title = c.kind == Kind.Invasao ? "Invasão de propriedade" : "Cobrança da organização"; c.hour = c.kind == Kind.Invasao ? r.Range(0f, 5f) : r.Range(9f, 19f); break; }
                    default: { HideoutDef h = null; for (int k = 0; k < Hideouts.Defs.Count; k++) { var o = Hideouts.Defs[(a + k) % Hideouts.Defs.Count]; if (!Hideouts.IsCleared(o)) { h = o; break; } } if (h == null) continue; var road = LC.AreaOf(WorldMap.Ground(h.pos)); c.place = c.kind == Kind.Carga ? road == CountyArea.Wild ? "estrada de terra do interior" : "estrada perto de " + LC.AreaName(road) : LC.AreaName(road); c.pos = WorldMap.Ground(h.pos); c.title = c.kind == Kind.Carga ? "Carga suspeita" : "Briga entre homens da organização"; c.hour = c.kind == Kind.Carga ? r.Range(20f, 23.8f) : r.Range(18f, 23.5f); break; }
                }
                c.witness = Witnesses[b % Witnesses.Length]; c.seen = c.hour + r.Range(0.1f, 0.5f); c.police = c.seen + r.Range(0.4f, 1.2f); c.end = c.police + r.Range(2f, 9f); c.caught = roll < help; l.Add(c);
            }
            l.Sort((p, q) => p.hour.CompareTo(q.hour)); return l;
        }

        /// <summary>What the station knows by now, newest first.</summary>
        public static List<(Case c, int stage)> Known(int most = 6)
        {
            var l = new List<(Case, int)>(); int d = LC.Day; float h = LC.Hour;
            for (int k = 0; k < 3 && l.Count < most; k++) { var day = Of(d - k); for (int i = day.Count - 1; i >= 0 && l.Count < most; i--) { int st = day[i].StageAt(d, h); if (st > 0) l.Add((day[i], st)); } }
            return l;
        }

        /// <summary>A shop held up within the last day talks about it at the counter.</summary>
        public static string ShopNote(string placeId)
        {
            foreach (var (c, st) in Known(8)) if (c.placeId == placeId && (LC.Day - c.day) * 24f + LC.Hour - c.hour < 24f) return st >= 3 && c.caught ? "Pegaram os homens do assalto. Dizem que metade do dinheiro ainda estava no carro." : "Levaram o caixa inteiro, e a polícia ainda procura os homens.";
            return null;
        }

        void Update()
        {
            tick -= Time.deltaTime; if (tick > 0f) return; tick = 5f;
            var mm = MissionManager.I; if (!LC.Playing || mm == null || !mm.Started || SaveSystem.Restoring) return;
            if (GameEvents.Count(SeedKey) == 0) GameEvents.Add(SeedKey, Random.Range(1, 200000));
            foreach (var c in Of(LC.Day)) { float ahead = c.hour - LC.Hour; if (ahead > -0.05f && ahead < 0.25f && LC.Flat(LC.PPos, c.pos) < 90f && !GameEvents.Has(c.OffFlag)) GameEvents.SetFlag(c.OffFlag); }
            if (LC.Smoke) return; int d = LC.Day; float h = LC.Hour; bool first = toldDay < 0; toldDay = d;
            foreach (int k in new[] { d - 1, d })
                foreach (var c in Of(k))
                {
                    int st = c.StageAt(d, h); told.TryGetValue(c, out int was); if (st <= was) continue; told[c] = st; if (first || mm.CompletedMissions < 1 || LC.CampaignBusy(LC.PPos)) continue;
                    // Harper is right there: the patrol car really comes
                    if (st <= 2 && LC.Flat(LC.PPos, c.pos) < 160f) LawDirector.I?.Dispatch(c.pos, false, "chamado: " + c.title);
                    // the radio tells of the start and of the end, not of every step
                    if (st == 1 || st == 3) LC.Note("Rádio: " + (st == 1 ? c.title.ToLowerInvariant() + ", " + c.place : c.title.ToLowerInvariant() + ", " + c.place + (c.caught ? ": resolvido" : ": suspeitos fugiram")));
                    return;   // one line at a time
                }
        }
    }

    /// <summary>1.0: a place the player marked on the map (or the job at hand): the blue marker, apart from the campaign's golden one.</summary>
    public static class Waypoint
    {
        public static Vector3? Pos { get; private set; } public static string Name { get; private set; } = "";
        public static void Set(Vector3 at, string name) { Pos = at; Name = name; UIManager.I?.Notify("Marcado no mapa: " + name); }
        public static void Clear() { Pos = null; Name = ""; }
        /// <summary>What the blue marker shows: the player's own mark first, then the job.</summary>
        public static Vector3? Shown => Pos ?? JobDirector.Marker;

        /// <summary>Reached: the mark has done its work.</summary>
        public static void Tick(Vector3 player) { if (Pos.HasValue && LC.Flat(player, Pos.Value) < 9f) { UIManager.I?.Notify("Você chegou: " + Name); Clear(); } }
    }
}
