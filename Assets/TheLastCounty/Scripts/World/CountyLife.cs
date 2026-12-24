using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// How Blackwood sees Harper (-100..100), kept in the save as a story counter. Decisions in cases, help given on the
    /// road and the way Harper treats people move it; residents' greetings, tips and gifts follow it.
    /// </summary>
    public static class Reputation
    {
        public static int Value => GameEvents.Count("rep");

        public static void Change(int delta, string reason)
        {
            if (delta == 0) return;
            int v = Mathf.Clamp(Value + delta, -100, 100);
            GameEvents.Add("rep", v - Value);
            UIManager.I?.Notify((delta > 0 ? "Reputação +" : "Reputação ") + delta + " — " + reason);
        }

        public static string Standing
        {
            get
            {
                int v = Value;
                return v >= 45 ? "Querido pelo condado" : v >= 18 ? "Respeitado" : v > -15 ? "Forasteiro" : v > -40 ? "Malvisto" : "Hostilizado";
            }
        }

        /// <summary>What a resident says first, depending on how the town sees Harper (null = nothing special).</summary>
        public static string Greeting(string name)
        {
            int v = Value; int h = Mathf.Abs(name.GetHashCode()) % 3;
            if (v <= -40) return Voice.Pick(name, new[] { "Não tenho nada pra falar com você.", "Vá incomodar outra pessoa, investigador.", "Todo mundo já sabe como você trata a gente." }, h);
            if (v <= -15) return Voice.Pick(name, new[] { "Hm. É você.", "Fala rápido, tenho o que fazer.", "Ouvi umas coisas sobre você... Tanto faz." }, h);
            if (v >= 45) return Voice.Pick(name, new[] { "Investigador! Que bom te ver. A cidade dorme melhor com você aqui.", "Se precisar de qualquer coisa, é só pedir.", "Meu filho quer ser polícia por sua causa, sabia?" }, h);
            if (v >= 18) return Voice.Pick(name, new[] { "Bom dia, investigador.", "Ah, o investigador do estado. Tudo certo?", "O pessoal anda falando bem de você." }, h);
            return null;
        }
    }

    /// <summary>
    /// Things that happen on Blackwood's roads and fields while Harper drives around: a stranded driver, a quarrel over
    /// a fence, a suspicious man at an abandoned truck, an injured hiker. Each one happens once and has consequences.
    /// </summary>
    public class WorldEvents : MonoBehaviour
    {
        public static WorldEvents I;
        class Ev
        {
            public string id, title; public Vector2 pos; public Func<bool> when; public Action<Ev> spawn; public bool live;
            public readonly List<GameObject> objs = new List<GameObject>();
        }
        readonly List<Ev> events = new List<Ev>();
        float checkT;

        public void Init()
        {
            I = this;
            bool Day() => DayNight.I == null || !DayNight.I.IsNight;
            bool Night() => DayNight.I != null && DayNight.I.IsNight;
            Add("ev_tire", "Motorista parado na estrada", new Vector2(-300f, -16.5f), Day, SpawnTire);
            Add("ev_fence", "Discussão por causa de uma cerca", new Vector2(-150f, -62f), () => Day() && GameEvents.Has("mission_done_m1"), SpawnFence);
            Add("ev_siphon", "Alguém mexendo num caminhão abandonado", new Vector2(318f, 30f), Night, SpawnSiphon);
            Add("ev_hiker", "Andarilha machucada na trilha", new Vector2(-40f, 165f), () => Day() && GameEvents.Has("mission_done_m2"), SpawnHiker);
            Add("ev_drunk", "Briga na porta do bar", WorldMap.Bar + new Vector2(0f, -9f), () => Night() && GameEvents.Has("mission_done_m1"), SpawnDrunks);
        }

        void Add(string id, string title, Vector2 pos, Func<bool> when, Action<Ev> spawn) => events.Add(new Ev { id = id, title = title, pos = pos, when = when, spawn = spawn });

        void Update()
        {
            var p = PlayerController.I;
            if (p == null || GameManager.I == null || GameManager.I.State != GameState.Playing) return;
            checkT -= Time.deltaTime;
            if (checkT > 0f) return;
            checkT = 1f;
            Vector2 pp = new Vector2(p.transform.position.x, p.transform.position.z);
            foreach (var e in events)
            {
                if (GameEvents.Has(e.id + "_done")) { if (e.live && (pp - e.pos).sqrMagnitude > 160f * 160f) Clear(e); continue; }
                float d = (pp - e.pos).magnitude;
                if (!e.live && d < 140f && d > 45f && e.when())
                {
                    e.live = true;
                    try { e.spawn(e); } catch (Exception ex) { Debug.LogWarning("[Eventos] " + e.id + ": " + ex.Message); }
                }
                else if (e.live && d > 220f) Clear(e);
                if (e.live && d < 55f && !GameEvents.Has(e.id + "_seen"))
                {
                    GameEvents.SetFlag(e.id + "_seen");
                    UIManager.I?.Notify("Ocorrência: " + e.title);
                }
            }
        }

        void Clear(Ev e)
        {
            foreach (var o in e.objs) if (o != null) Destroy(o);
            e.objs.Clear(); e.live = false;
        }

        NpcCharacter Npc(Ev e, Vector2 at, float yaw, string name, bool female = false)
        {
            Vector3 g = WorldMap.Ground(at);
            var n = NpcCharacter.Create(transform, g, yaw, name, new Color(0.4f, 0.4f, 0.38f), new Color(0.25f, 0.25f, 0.28f), new Color(0.85f, 0.68f, 0.56f), false, female);
            e.objs.Add(n.gameObject);
            return n;
        }

        void Done(Ev e, int rep, string reason)
        {
            GameEvents.SetFlag(e.id + "_done");
            GameEvents.Add("events_resolved");
            Reputation.Change(rep, reason);
        }

        static void Reward(int ammo, int medkits)
        {
            var p = PlayerController.I; if (p == null) return;
            p.Inv.AmmoReserve += ammo; p.Inv.Medkits += medkits;
            AudioManager.UI(SoundBank.I.Pickup, 0.7f);
            var parts = new List<string>();
            if (ammo > 0) parts.Add("+" + ammo + " munições"); if (medkits > 0) parts.Add("+" + medkits + " kit médico");
            if (parts.Count > 0) UIManager.I?.Notify(string.Join(", ", parts));
        }

        // ---------------------------------------------------------------- the events

        /// <summary>A salesman with a flat tyre on Route 9. Changing it costs a few in-game minutes and earns goodwill.</summary>
        void SpawnTire(Ev e)
        {
            var car = Props.Car(transform, WorldMap.Ground(e.pos + new Vector2(0f, -3.2f), 0f), 92f, WM.CarWhite);
            if (car != null) { ExternalWorldDressing.DressTraffic(car.transform); e.objs.Add(car); }
            var n = Npc(e, e.pos + new Vector2(2.6f, -0.5f), 200f, "Walt Simmons (vendedor)");
            n.baseMood = Mood.Sad; n.baseMoodAmount = 0.4f;
            n.SetLines(() => GameEvents.Has("ev_tire_done")
                ? new[] { new DialogueLine("Walt Simmons (vendedor)", "Vou contar pra todo mundo em Millbrook que a polícia de Blackwood ainda presta.") }
                : new[] {
                    new DialogueLine("Walt Simmons (vendedor)", "Graças a Deus, um carro! Furou o pneu e o macaco quebrou. Faz duas horas que estou aqui."),
                    new DialogueLine(StoryContent.PlayerName, "Deixa comigo. Tenho um macaco na caminhonete."),
                    new DialogueLine("Walt Simmons (vendedor)", "Você é um anjo. Olha... uma coisa: vi uma caminhonete branca sem placa saindo da estrada da fazenda de madrugada, com os faróis apagados. Achei estranho.") },
                () =>
                {
                    if (GameEvents.Has("ev_tire_done")) return;
                    UIManager.I?.Fade(1f, 0.4f);
                    DayNight.I?.SetHour(DayNight.I.hour + 0.4f);
                    UIManager.I?.Fade(0f, 0.8f);
                    Done(e, 4, "ajudou um motorista na Rota 9");
                    Reward(0, 1);
                    GameEvents.SetFlag("tip_white_pickup");
                    n.baseMood = Mood.Smile; n.baseMoodAmount = 0.6f;
                });
        }

        /// <summary>Two neighbours quarrel over a fence and a strayed heifer. Harper decides: who is right, or a fair split.</summary>
        void SpawnFence(Ev e)
        {
            var a = Npc(e, e.pos + new Vector2(-1.3f, 0f), 90f, "Clyde Varner (fazendeiro)");
            var b = Npc(e, e.pos + new Vector2(1.3f, 0f), 270f, "Hollis Grady (fazendeiro)");
            a.baseMood = b.baseMood = Mood.Angry; a.baseMoodAmount = b.baseMoodAmount = 0.8f;
            a.ambientTalk = true; b.ambientTalk = true;
            a.LookAt(b.transform); b.LookAt(a.transform);
            var fk = Props.Standalone("Ev_Fence", transform, e.pos + new Vector2(0f, 3f), 0f);
            for (int i = -3; i <= 3; i++) fk.Box(WM.Log, new Vector3(i * 1.6f, 0.6f, 0), new Vector3(0.12f, 1.2f, 0.12f));
            fk.Box(WM.Plank, new Vector3(-2.4f, 0.9f, 0), new Vector3(4.8f, 0.12f, 0.05f));
            fk.Box(WM.Plank, new Vector3(3.2f, 0.25f, 0.4f), new Vector3(3.2f, 0.12f, 0.05f), false);   // the broken rail on the ground
            fk.Finish(); e.objs.Add(fk.root.gameObject);
            Action talk = () =>
            {
                if (GameEvents.Has("ev_fence_done")) return;
                a.ambientTalk = b.ambientTalk = false;
                var d = new Deduction
                {
                    title = "Ocorrência — a cerca dos Varner e dos Grady",
                    question = "Clyde diz que a novilha do Hollis derrubou a cerca e comeu a horta dele. Hollis diz que a cerca já estava podre e que a horta fica no terreno dele, segundo a escritura do avô. A trave caída está podre por dentro — e foi cortada com serrote numa ponta. O que você faz?",
                    options = new[] { "Dar razão ao Clyde: o Hollis paga a horta", "Dar razão ao Hollis: o Clyde conserta a cerca dele", "Acordo: dividem a cerca nova e a novilha fica no curral até lá" },
                    anyAnswer = true,
                    onChoice = i =>
                    {
                        if (i == 2)
                        {
                            Done(e, 5, "resolveu a briga da cerca com um acordo justo");
                            a.baseMood = b.baseMood = Mood.Smile; a.baseMoodAmount = b.baseMoodAmount = 0.35f;
                            GameEvents.SetFlag("fence_fair");
                        }
                        else
                        {
                            Done(e, -1, "tomou partido numa briga de vizinhos");
                            var win = i == 0 ? a : b; var lose = i == 0 ? b : a;
                            win.baseMood = Mood.Smile; win.baseMoodAmount = 0.5f; lose.baseMood = Mood.Angry; lose.baseMoodAmount = 0.6f;
                            GameEvents.SetFlag(i == 0 ? "fence_clyde" : "fence_hollis");
                        }
                        UIManager.I?.Thought(i == 2 ? "Ninguém saiu feliz. Por isso mesmo foi justo." : "A trave foi serrada... um dos dois mentiu, e eu escolhi sem provar.", 4f);
                    }
                };
                UIManager.I?.ShowDeduction(new[] { d }, null);
            };
            a.SetLines(() => GameEvents.Has("ev_fence_done") ? new[] { new DialogueLine("Clyde Varner (fazendeiro)", GameEvents.Has("fence_fair") ? "Cerca nova sábado. O Hollis traz a cerveja." : "Já falei o que tinha pra falar.") }
                : new[] { new DialogueLine("Clyde Varner (fazendeiro)", "Investigador! Esse homem deixa o bicho dele solto e ainda diz que a horta é dele!"), new DialogueLine("Hollis Grady (fazendeiro)", "A escritura do meu avô diz que é! E essa cerca já estava caindo de podre!") }, talk);
            b.SetLines(() => GameEvents.Has("ev_fence_done") ? new[] { new DialogueLine("Hollis Grady (fazendeiro)", GameEvents.Has("fence_fair") ? "Justo é justo. Obrigado, investigador." : "Hm.") }
                : new[] { new DialogueLine("Hollis Grady (fazendeiro)", "Ele mesmo serrou a trave pra dizer que foi a novilha! Eu vi o serrote no quintal dele!"), new DialogueLine("Clyde Varner (fazendeiro)", "Mentira!") }, talk);
        }

        /// <summary>Night: a man siphons diesel from the dead truck near the Petro 9. He bolts; catch him or let him go.</summary>
        void SpawnSiphon(Ev e)
        {
            var n = Npc(e, e.pos, 30f, "Willy Teague");
            n.SetCrouched(true);
            n.baseMood = Mood.Afraid; n.baseMoodAmount = 0.3f;
            var lantern = Props.Standalone("Ev_Can", transform, e.pos + new Vector2(0.7f, 0.5f), 0f);
            lantern.Box(WM.RustMetal, new Vector3(0, 0.25f, 0), new Vector3(0.3f, 0.5f, 0.2f));
            lantern.Finish(); e.objs.Add(lantern.root.gameObject);
            n.SetLines(() => GameEvents.Has("ev_siphon_done")
                ? new[] { new DialogueLine("Willy Teague", GameEvents.Has("willy_spared") ? "Tô procurando serviço na fazenda do Otis. Juro." : "Tá bom, tá bom, eu vou com você.") }
                : new[] {
                    new DialogueLine("Willy Teague", "Não atire! É só diesel... o caminhão tá abandonado faz meses!"),
                    new DialogueLine(StoryContent.PlayerName, "É prova de um processo, Willy. E roubo do mesmo jeito."),
                    new DialogueLine("Willy Teague", "Meus filhos tão sem aquecimento. O Vernon Blake cortou o gás da gente por causa de uma dívida de duzentos dólares...") },
                () =>
                {
                    if (GameEvents.Has("ev_siphon_done")) return;
                    var d = new Deduction
                    {
                        title = "Ocorrência — Willy Teague",
                        question = "Willy roubava diesel de um caminhão que é prova no caso da quadrilha. Diz que é para aquecer a casa, porque Vernon Blake cortou o gás da família. O que você faz?",
                        options = new[] { "Prender o Willy por furto", "Liberar com uma advertência e anotar a queixa contra Blake" },
                        anyAnswer = true,
                        onChoice = i =>
                        {
                            n.SetCrouched(false);
                            if (i == 0) { Done(e, 1, "prendeu um ladrão de diesel"); GameEvents.SetFlag("willy_jailed"); UIManager.I?.Thought("A lei é a lei. Mas a queixa sobre o Blake fica anotada.", 3f); }
                            else { Done(e, 3, "teve compaixão com Willy Teague"); GameEvents.SetFlag("willy_spared"); n.baseMood = Mood.Smile; n.baseMoodAmount = 0.4f; }
                            GameEvents.SetFlag("blake_complaint_willy");
                            Cases.Note("dividas", "Willy Teague: Vernon Blake cortou o gás da família por uma dívida de 200 dólares.");
                        }
                    };
                    UIManager.I?.ShowDeduction(new[] { d }, null);
                });
        }

        /// <summary>An injured hiker on the forest trail. Giving her a medkit costs Harper one.</summary>
        void SpawnHiker(Ev e)
        {
            var n = Npc(e, e.pos, 120f, "Ellie Mae (andarilha)", true);
            n.SetCrouched(true); n.baseMood = Mood.Pain; n.baseMoodAmount = 0.5f;
            n.SetLines(() => GameEvents.Has("ev_hiker_done")
                ? new[] { new DialogueLine("Ellie Mae (andarilha)", "Já dá pra apoiar o pé. Vou devagar até a cidade.") }
                : new[] { new DialogueLine("Ellie Mae (andarilha)", "Torci o tornozelo numa toca de tatu... Você teria alguma coisa pra enfaixar? Eu pago quando chegar à cidade.") },
                () =>
                {
                    if (GameEvents.Has("ev_hiker_done")) return;
                    var p = PlayerController.I;
                    if (p != null && p.Inv.Medkits > 0)
                    {
                        p.Inv.Medkits--;
                        Done(e, 5, "socorreu uma andarilha ferida");
                        n.SetCrouched(false); n.baseMood = Mood.Smile; n.baseMoodAmount = 0.5f;
                        UIManager.I?.Thought("Ellie: \"Vi um homem de barba branca com uma espingarda subindo pro norte do lago, há uns três dias. Parecia o velho caçador da cidade.\"", 6f);
                        GameEvents.SetFlag("tip_amos_north");
                        Reward(12, 0);
                    }
                    else UIManager.I?.Thought("Estou sem kit médico. Preciso voltar com um.", 3f);
                });
        }

        /// <summary>Night outside the bar: two drunks about to fight. Talking them down works better than drawing a gun.</summary>
        void SpawnDrunks(Ev e)
        {
            var a = Npc(e, e.pos + new Vector2(-0.9f, 0f), 90f, "Dale Hutton");
            var b = Npc(e, e.pos + new Vector2(0.9f, 0f), 270f, "Roy Hutton");
            a.baseMood = b.baseMood = Mood.Angry; a.baseMoodAmount = b.baseMoodAmount = 1f;
            a.ambientTalk = b.ambientTalk = true; a.LookAt(b.transform); b.LookAt(a.transform);
            Action calm = () =>
            {
                if (GameEvents.Has("ev_drunk_done")) return;
                a.ambientTalk = b.ambientTalk = false;
                bool threatened = PlayerController.I != null && PlayerController.I.Weapons != null && PlayerController.I.Weapons.Armed;
                Done(e, threatened ? 1 : 3, threatened ? "apartou uma briga de arma na mão" : "acalmou uma briga sem sacar a arma");
                a.baseMood = b.baseMood = Mood.Sad; a.baseMoodAmount = b.baseMoodAmount = 0.4f;
                a.WalkTo(WorldMap.Ground(WorldMap.Bar + new Vector2(-14f, -12f)), () => a.gameObject.SetActive(false));
                b.WalkTo(WorldMap.Ground(WorldMap.Bar + new Vector2(14f, -12f)), () => b.gameObject.SetActive(false));
            };
            DialogueLine[] L() => GameEvents.Has("ev_drunk_done") ? new[] { new DialogueLine("Dale Hutton", "Tá, tá. Já tô indo.") } : new[] {
                new DialogueLine("Dale Hutton", "Ele vendeu o trator do pai pro Vernon Blake por metade do preço! Metade!"),
                new DialogueLine("Roy Hutton", "O banco ia tomar a fazenda inteira, seu idiota! O Blake foi o único que pagou alguma coisa!"),
                new DialogueLine(StoryContent.PlayerName, "Chega. Os dois pra casa. Amanhã, de cabeça fria, vocês conversam."),
                new DialogueLine("Dale Hutton", "... Tá. Mas guarda o nome: Vernon Blake. Metade desta cidade deve pra ele.") };
            a.SetLines(L, () => { calm(); GameEvents.SetFlag("blake_complaint_hutton"); Cases.Note("dividas", "Os irmãos Hutton: Vernon Blake comprou o trator da família por metade do preço quando o banco ameaçou tomar a fazenda."); });
            b.SetLines(L, () => { calm(); GameEvents.SetFlag("blake_complaint_hutton"); });
        }
    }
}
