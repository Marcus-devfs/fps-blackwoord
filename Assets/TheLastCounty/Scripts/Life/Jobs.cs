using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>One thing to do in a job: go somewhere and use it, hand goods over, or walk a cow home.</summary>
    public class JobStage
    {
        public string text, prompt, done, item; public int count;
        /// <summary>Where (feet on the ground); worked out when the stage begins, after the world is resolved.</summary>
        public Func<Vector3> at;
        /// <summary>The cow found here follows Harper; the next stage is where she belongs.</summary>
        public bool cow;
    }

    public class JobDef
    {
        public string id, title, giver, text, board; public int pay, rep; public JobStage[] stages;
        /// <summary>What kind of work it is, for the menu.</summary>
        public string kind;
    }

    /// <summary>
    /// 1.0: paid odd jobs, pinned to the notice boards of Blackwood, Ashford and the Posto Cedro (deliveries, farm work, a cow that got out,
    /// orders of the shops). One at a time, its own line on the screen and its own blue marker, never mixed with the campaign's. Kept
    /// in the event counters of the story, so the save format did not change.
    /// </summary>
    public class JobDirector : MonoBehaviour
    {
        public static JobDirector I;
        public class Board { public string id, name; public Vector3 pos; public StorySpot use; }
        public readonly List<Board> Boards = new List<Board>();
        public static readonly List<JobDef> All = new List<JobDef>();
        const int RestDays = 3;

        StorySpot spot; string spotKey; Critter cow; float leadT;

        void Awake() { I = this; Define(); }
        void OnDestroy() { if (I == this) I = null; }

        // ------------------------------------------------------------------ state (counters of the story)

        static string On(string id) => "job_on_" + id;
        static string Day(string id) => "job_dia_" + id;
        public static JobDef Active { get { foreach (var j in All) if (GameEvents.Count(On(j.id)) > 0) return j; return null; } }
        public static int StageOf(JobDef j) => j == null ? 0 : Mathf.Clamp(GameEvents.Count(On(j.id)) - 1, 0, j.stages.Length - 1);
        public static JobStage Stage { get { var j = Active; return j == null ? null : j.stages[StageOf(j)]; } }
        public static int DoneCount => GameEvents.Count("trabalhos_feitos");
        public static bool Resting(JobDef j) { int d = GameEvents.Count(Day(j.id)); return d > 0 && LC.Day - d < RestDays; }

        public static string Objective
        {
            get
            {
                var s = Stage; if (s == null) return "";
                return s.text + (s.item != null ? "  (" + Mathf.Min(s.count, Have(s.item)) + "/" + s.count + ")" : "");
            }
        }

        public static Vector3? Marker { get { var s = Stage; if (s == null) return null; if (s.cow && I != null && I.cow != null) return I.cow.transform.position + Vector3.up * 1.2f; try { return s.at() + Vector3.up; } catch { return null; } } }

        /// <summary>How many the bag holds; "peixe" is any fish.</summary>
        static int Have(string item) { if (item != "peixe") return Needs.Count(item); int n = 0; foreach (var f in Food.FishIds) n += Needs.Count(f); return n; }

        static void Take(string item, int n)
        {
            if (item != "peixe") { Needs.Remove(item, n); return; }
            // the small ones first: the big catch stays with the angler
            foreach (var f in Food.FishIds) { int k = Mathf.Min(n, Needs.Count(f)); if (k > 0) { Needs.Remove(f, k); n -= k; } if (n <= 0) return; }
        }

        // ------------------------------------------------------------------ the jobs

        static Vector3 Door(string place)
        {
            var p = Places.Get(place); if (p == null || !p.resolved) throw new InvalidOperationException("local " + place);
            return p.HasCounter ? p.counter : p.doorPos.sqrMagnitude > 1f ? p.doorPos : p.pathOut.Count > 0 ? p.Street : p.center;
        }
        static Vector3 Poi(string id, float x, float z) => LC.G(WorldMap.PoiById(id).Local(x, z));
        static Vector3 In(string board) { foreach (var b in I.Boards) if (b.id == board) return b.pos; return LC.PPos; }
        static JobStage Go(string text, string prompt, Func<Vector3> at, string done = null) => new JobStage { text = text, prompt = prompt, at = at, done = done };
        static JobStage Hand(string text, string item, int n, Func<Vector3> at, string done = null) => new JobStage { text = text, prompt = "Entregar", item = item, count = n, at = at, done = done };

        static void Define()
        {
            All.Clear();
            void J(string board, string id, string kind, string title, string giver, int pay, int rep, string text, params JobStage[] st) =>
                All.Add(new JobDef { board = board, id = id, kind = kind, title = title, giver = giver, pay = pay, rep = rep, text = text, stages = st });

            // ---- Blackwood
            J("blackwood", "racao_miller", "Entrega", "Ração para os Miller", "Armazém de Blackwood", 45, 2, "Uma caixa de vacinas e sal mineral para o gado. O caminhão da cooperativa não desce ao Vale do Cedro esta semana.",
                Go("Leve a caixa à Fazenda Miller, no Vale do Cedro", "Deixar a caixa no celeiro", () => Poi("miller", -6f, -8f), "Caixa entregue. O velho Miller acena da varanda."));
            J("blackwood", "correio_vale", "Entrega", "Malote do vale", "Correio do condado", 50, 2, "Dois malotes atrasados: um para os Haskell, outro para o Posto Cedro. O carteiro está de cama.",
                Go("Entregue o primeiro malote na Casa Haskell", "Deixar o malote", () => Door("casa_haskell"), "Um a menos. Falta o do posto."),
                Go("Entregue o segundo malote no Posto Cedro", "Entregar o malote", () => Door(PlacesContent.Posto), "Malotes em dia."));
            J("blackwood", "peixe_sexta", "Encomenda", "Peixe para a sexta-feira", "Bar Cervo Negro", 55, 2, "A cozinha promete peixe fresco toda sexta e o fornecedor sumiu. Três peixes de qualquer tipo resolvem.",
                Hand("Pesque três peixes e entregue no quadro de Blackwood", "peixe", 3, () => In("blackwood"), "O pessoal do bar vem buscar ainda hoje."));

            // ---- Ashford
            J("ashford", "cartas_oak", "Entrega", "Cartas da Rua Oak", "Agência de Ashford", 35, 2, "Três envelopes registrados. Tem que ser em mãos, porta por porta.",
                Go("Entregue a carta na primeira casa da Rua Oak", "Entregar a carta", () => Door("casa_oak_1"), "Primeira entregue."),
                Go("Entregue a carta na terceira casa da Rua Oak", "Entregar a carta", () => Door("casa_oak_3"), "Falta uma."),
                Go("Entregue a carta na última casa da Rua Oak", "Entregar a carta", () => Door("casa_oak_5"), "Todas entregues."));
            J("ashford", "ovos_lane", "Encomenda", "Ovos para o Mercado Lane", "Mercado Lane", 30, 2, "Seis ovos caipiras. Quem trata das galinhas dos sítios costuma poder levar os do dia.",
                Hand("Leve seis ovos caipiras ao Mercado Lane", Food.Egg.id, 6, () => Door(PlacesContent.MercadoLane), "A prateleira de ovos volta a ter ovos."));
            J("ashford", "cervo_kettle", "Caça", "O ensopado do Copper Kettle", "Copper Kettle", 70, 2, "O ensopado de cervo do Sal só sai com carne de cervo. Duas porções bastam para o fim de semana.",
                Hand("Cace um cervo e leve duas porções de carne ao Copper Kettle", Food.Venison.id, 2, () => Door(PlacesContent.CopperKettle), "Hoje tem ensopado."));
            J("ashford", "lenha_kowalski", "Fazenda", "Lenha para o Kowalski", "Sítio Kowalski", 40, 2, "O velho machucou as costas. É pegar a lenha cortada no Sítio Brennan e empilhar no pátio do Kowalski.",
                Go("Pegue a lenha no Sítio Brennan", "Pegar a lenha", () => LC.G(WorldMap.AshFarmB + new Vector2(-9f, -10f)), "Lenha no ombro."),
                Go("Empilhe a lenha no Sítio Kowalski", "Empilhar a lenha", () => LC.G(WorldMap.AshFarmA + new Vector2(-9f, -10f)), "Dá para duas semanas de frio."));

            // ---- Vale do Cedro
            J("vale", "vaca_dawson", "Animal perdido", "A vaca dos Dawson", "Fazenda Dawson", 60, 3, "A Mimosa atravessou a cerca de novo. Da última vez apareceu perto da estrada, ao norte da fazenda. Ela segue quem anda devagar.",
                new JobStage { text = "Encontre a vaca dos Dawson", prompt = "Chamar a vaca", at = () => LC.G(LostSpot()), cow = true, done = "Ela vem atrás. Sem correr." },
                Go("Leve a vaca de volta ao pasto dos Dawson", "Fechar a porteira", () => Poi("dawson", 2f, 19f), "Mimosa em casa."));
            J("vale", "cerca_miller", "Fazenda", "Cerca caída", "Fazenda Miller", 45, 2, "O vento derrubou três moirões do pasto. O martelo e os grampos estão ao lado do primeiro.",
                Go("Conserte o primeiro moirão do pasto dos Miller", "Pregar o arame", () => Poi("miller", -24f, 18.6f), "Firme. O próximo fica mais adiante."),
                Go("Conserte o segundo moirão", "Pregar o arame", () => Poi("miller", -4f, 18.6f), "Mais um."),
                Go("Conserte o terceiro moirão", "Pregar o arame", () => Poi("miller", 17f, 18.6f), "O gado não passa mais."));
            J("vale", "gerador_haskell", "Pequeno serviço", "O gerador dos Haskell", "Casa Haskell", 50, 2, "O gerador morreu e a peça está paga na oficina do Dutch. Falta alguém que vá buscar e troque.",
                Go("Pegue a peça na Oficina Rural do Dutch", "Pegar a peça", () => Door(PlacesContent.Oficina), "Uma correia e duas velas. Fácil."),
                Go("Troque a peça na Casa Haskell", "Consertar o gerador", () => Door("casa_haskell"), "Na segunda puxada, pega."));
            J("vale", "couro_cedro", "Caça", "Couro para as selas", "Mercadinho Cedro", 65, 2, "Um seleiro de fora paga bem por dois couros de cervo inteiros.",
                Hand("Entregue dois couros de cervo no quadro do Posto Cedro", Food.DeerHide.id, 2, () => In("vale"), "O seleiro busca na segunda."));
        }

        /// <summary>By the road north of the Dawson farm, on open ground.</summary>
        static Vector2 LostSpot()
        {
            var p = WorldMap.PoiById("dawson"); foreach (var o in new[] { new Vector2(-58f, -34f), new Vector2(52f, -36f), new Vector2(-70f, 10f), new Vector2(64f, 12f), new Vector2(-46f, -46f) }) { var q = p.Local(o.x, o.y); if (LC.GoodGround(q, 0.8f) && ToRoad(q) > 9f && !LC.WaterNear(q)) return q; }
            return p.Local(-40f, -20f);
        }

        /// <summary>Metres to the edge of the nearest road (negative on it).</summary>
        static float ToRoad(Vector2 q) { float m = 999f; foreach (var r in WorldMap.Roads) m = Mathf.Min(m, WorldMap.DistanceToRoad(q, r, out _) - r.width * 0.5f); return m; }
        static bool Steep(Vector2 q) { float h = WorldMap.GroundHeight(q.x, q.y); foreach (var o in new[] { Vector2.up, Vector2.down, Vector2.left, Vector2.right }) if (Mathf.Abs(WorldMap.GroundHeight(q.x + o.x * 1.5f, q.y + o.y * 1.5f) - h) > 0.3f) return true; return false; }

        // ------------------------------------------------------------------ boards

        void Start()
        {
            Put("blackwood", "Quadro de avisos de Blackwood", WorldMap.Sheriff + new Vector2(0f, 0f), WorldMap.Town);
            Put("ashford", "Quadro de avisos de Ashford", WorldMap.AshMarket, WorldMap.AshTown);
            var ced = WorldMap.PoiById("posto"); if (ced != null) Put("vale", "Quadro do Posto Cedro", ced.pos, ced.roadPt);
            Debug.Log("[Trabalhos] " + Boards.Count + " quadros, " + All.Count + " trabalhos");
        }

        /// <summary>A free spot on the way from the building to the street: nothing solid, no road, open ground on the side it faces.</summary>
        void Put(string id, string name, Vector2 near, Vector2 street)
        {
            Vector2 d = (street - near).normalized; if (d.sqrMagnitude < 0.1f) d = Vector2.right; Vector2 at = near + d * 12f; bool found = false;
            for (float r = 7f; r < 30f && !found; r += 1.5f)
                for (int i = 0; i < 9 && !found; i++)
                {
                    float a = ((i + 1) / 2) * (i % 2 == 0 ? 16f : -16f); Vector2 q = near + (Vector2)(Quaternion.Euler(0f, 0f, a) * d) * r;
                    if (ToRoad(q) < 1.2f || Steep(q)) continue;
                    if (Physics.CheckBox(WorldMap.Ground(q, 1.2f), new Vector3(1.3f, 0.9f, 1.3f), Quaternion.identity, ~(1 << Layers.Player), QueryTriggerInteraction.Ignore)) continue;
                    if (Physics.Raycast(WorldMap.Ground(q, 1f), Vector3.up, 8f, ~0, QueryTriggerInteraction.Ignore)) continue;   // under a roof
                    at = q; found = true;
                }
            if (!found) Debug.LogWarning("[Trabalhos] sem lugar livre para " + name);
            float yaw = LC.Yaw(d) + 180f; var k = Props.Standalone("QuadroDeAvisos_" + id, transform, at, yaw);   // -z is the side people read
            foreach (float x in new[] { -0.72f, 0.72f }) k.Box(WM.Wood, new Vector3(x, 1.05f, 0f), new Vector3(0.09f, 2.1f, 0.09f));
            k.Box(WM.Plank, new Vector3(0f, 1.42f, 0f), new Vector3(1.4f, 0.95f, 0.05f)); k.Box(WM.Wood, new Vector3(0f, 1.92f, -0.02f), new Vector3(1.56f, 0.08f, 0.1f), false); k.Box(WM.Wood, new Vector3(0f, 0.93f, -0.02f), new Vector3(1.4f, 0.06f, 0.09f), false);
            k.Box(WM.Shingles, new Vector3(0f, 2.14f, -0.04f), new Vector3(1.8f, 0.05f, 0.5f), true, 0f, -12f);
            var rng = new Rng(id.Length * 97 + 5); for (int i = 0; i < 7; i++) k.mb.Box(WM.Paper, new Vector3(-0.52f + (i % 4) * 0.35f + rng.Range(-0.03f, 0.03f), 1.62f - (i / 4) * 0.38f + rng.Range(-0.04f, 0.04f), -0.031f - 0.001f * i), new Vector3(rng.Range(0.17f, 0.24f), rng.Range(0.22f, 0.3f), 0.004f), Quaternion.Euler(0f, 0f, rng.Range(-6f, 6f)));
            k.Finish(); try { Props.SignText(k.root, k.World(new Vector3(0f, 2.02f, -0.075f)), k.root.rotation, "AVISOS", 4f, 0.7f, 60, new Color(0.95f, 0.9f, 0.75f), null).transform.localScale = Vector3.one * 0.2f; } catch (Exception e) { Debug.LogWarning("[Trabalhos] letreiro: " + e.Message); }
            var b = new Board { id = id, name = name, pos = k.World(new Vector3(0f, 0f, -0.6f)) };
            b.use = StorySpot.Create(k.root, k.World(new Vector3(0f, 1.35f, -0.1f)), name, 1.4f, () => !LC.CampaignBusy(LC.PPos, 12f), () => Read(b)); Boards.Add(b);
        }

        /// <summary>What hangs on a board: every job of the region but the ones done lately.</summary>
        public static List<JobDef> Offers(string board) { var l = new List<JobDef>(); foreach (var j in All) if (j.board == board && !Resting(j)) l.Add(j); return l; }

        void Read(Board b)
        {
            var act = Active; if (act != null && Stage.item != null && In(act.board) == b.pos && act.board == b.id && Stage.at() == b.pos && Have(Stage.item) >= Stage.count) { Use(); return; }
            var o = Offers(b.id); string body = act != null ? "Você já está fazendo: <b>" + act.title + "</b>.\n<i>" + Objective + "</i>\n\nTermine ou desista dele no menu (Tab) antes de aceitar outro." :
                o.Count == 0 ? "Nada de novo pregado hoje. Volte em um ou dois dias." : "Papéis presos com tachinhas, alguns já amarelados. Escolha um para ler.";
            var opts = new List<(string, Action)>(); if (act == null) foreach (var j in o) { var c = j; opts.Add((c.title + "  —  " + Economy.Fmt(c.pay), () => Show(c))); }
            opts.Add(("Deixar para depois", () => { })); GameEvents.SetFlag("viu_quadro"); LC.Choose(b.name, body, opts.ToArray());
        }

        void Show(JobDef j) => LC.Choose(j.title, "<color=#9a9284>" + j.kind + " · " + j.giver + "</color>\n\n" + j.text + "\n\n<b>Pagamento:</b> " + Economy.Fmt(j.pay) + "   ·   <b>Reputação:</b> +" + j.rep, ("Aceitar o serviço", () => Accept(j)), ("Devolver o papel", () => { }));

        // ------------------------------------------------------------------ doing one

        public bool Accept(JobDef j)
        {
            if (j == null || Active != null) return false; LC.SetCount(On(j.id), 1); GameEvents.SetFlag("aceitou_trabalho");
            LC.Note("Serviço aceito: " + j.title); AudioManager.UI(SoundBank.I?.Paper, 0.6f); Begin(); SaveSystem.RequestAutosave(); return true;
        }

        public void GiveUp() { var j = Active; if (j == null) return; LC.SetCount(On(j.id), 0); Clear(); LC.Note("Serviço abandonado: " + j.title); SaveSystem.RequestAutosave(); }

        void Clear() { if (spot != null) Destroy(spot.gameObject); spot = null; spotKey = null; if (cow != null) Destroy(cow.gameObject); cow = null; }

        static string Key(JobDef j) => j == null ? null : j.id + ":" + StageOf(j);

        void Begin()
        {
            var j = Active; var s = Stage; if (spot != null) Destroy(spot.gameObject); spot = null; spotKey = Key(j); if (s == null) { Clear(); return; }
            Vector3 at = s.at();
            if (s.item != null && at == In(j.board)) return;   // the board itself takes it
            bool leading = StageOf(j) > 0 && j.stages[StageOf(j) - 1].cow;
            if ((s.cow || leading) && cow == null && FaunaModel.Get("cow") != null) cow = Critter.Create(transform, CritterKind.Cow, s.cow ? at : LC.G(LC.V2(LC.PPos) + new Vector2(4f, 3f)), 40f, null);
            if (s.cow && cow != null) { spot = StorySpot.Create(cow.transform, cow.transform.position + Vector3.up * 1.1f, s.prompt, 2.4f, null, Use); return; }
            spot = StorySpot.Create(transform, at + Vector3.up * 1.1f, s.prompt, 1.5f, null, Use);
        }

        void Use()
        {
            var j = Active; var s = Stage; if (j == null) return; int k = StageOf(j);
            if (s.item != null) { if (Have(s.item) < s.count) { LC.Note("Ainda faltam " + (s.count - Have(s.item)) + "."); return; } Take(s.item, s.count); }
            if (k > 0 && j.stages[k - 1].cow && (cow == null || LC.Flat(cow.transform.position, LC.PPos) > 22f)) { LC.Note("A vaca ficou para trás."); return; }
            AudioManager.UI(SoundBank.I?.Pickup, 0.6f); if (s.done != null) LC.Note(s.done);
            if (k + 1 < j.stages.Length) { LC.SetCount(On(j.id), k + 2); Begin(); SaveSystem.RequestAutosave(); return; }
            LC.SetCount(On(j.id), 0); LC.SetCount(Day(j.id), Mathf.Max(1, LC.Day)); GameEvents.Add("trabalhos_feitos");
            if (cow != null) { var c = cow; cow = null; c.lead = null; Destroy(c.gameObject, 90f); }
            Clear(); Economy.Earn(j.pay, j.title.ToLowerInvariant()); Reputation.Change(j.rep, "fez um serviço: " + j.title.ToLowerInvariant()); SaveSystem.RequestAutosave();
        }

        /// <summary>For the lab: brings what the stage asks for, stands there and does it.</summary>
        internal string LabStep()
        {
            var j = Active; var s = Stage; if (j == null) return "sem serviço"; Vector3 at = Marker.Value - Vector3.up; if (s.item != null) Needs.Add(s.item == "peixe" ? Food.FishIds[0] : s.item, s.count);
            bool free = false; float g = 0f; for (int i = 0; i < 12 && !free; i++) { Vector3 q = at + Quaternion.Euler(0f, i * 30f, 0f) * Vector3.forward * (i % 2 == 0 ? 0.9f : 1.4f); g = Ext.StandHeight(q, at.y + 0.6f); q.y = g; free = Mathf.Abs(g - at.y) < 0.9f && !Physics.CheckCapsule(q + Vector3.up * 0.45f, q + Vector3.up * 1.5f, 0.3f, ~(1 << Layers.Player), QueryTriggerInteraction.Ignore); }
            LC.P.Teleport(at + Vector3.up * 0.1f, 0f); if (cow != null) cow.transform.position = LC.G(LC.V2(at) + new Vector2(2f, 0f)); int k = StageOf(j); Use(); return (free ? "ok" : "SEM LUGAR PARA FICAR") + " em " + at.ToString("F0") + " etapa " + (k + 1) + "/" + j.stages.Length;
        }

        void Update()
        {
            if (GameManager.I == null || GameManager.I.State != GameState.Playing || SaveSystem.Restoring || LC.P == null) return;
            var j = Active; if (Key(j) != spotKey) { try { if (j == null) Clear(); else Begin(); } catch (Exception e) { Debug.LogWarning("[Trabalhos] " + (j != null ? j.id : "?") + ": " + e.Message); spotKey = Key(j); } }
            if (j == null || cow == null) return; int k = StageOf(j); leadT -= Time.deltaTime;
            if (cow.Dead) { string t = j.title; LC.SetCount(On(j.id), 0); LC.SetCount(Day(j.id), Mathf.Max(1, LC.Day)); var c = cow; cow = null; Destroy(c.gameObject, 60f); Clear(); LC.Note("O animal morreu. Serviço perdido: " + t); return; }
            if (k > 0 && j.stages[k - 1].cow && leadT <= 0f)
            {
                leadT = 0.4f; Vector3 d = LC.PPos - cow.transform.position; d.y = 0f; float m = d.magnitude;
                cow.lead = m > 4.5f && m < 45f ? WorldMap.Ground(LC.V2(LC.PPos - d.normalized * 3f)) : (Vector3?)null;
            }
        }
    }
}
