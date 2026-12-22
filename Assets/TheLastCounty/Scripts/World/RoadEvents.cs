using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Kinds of things that happen on the valley road.</summary>
    public enum RoadEventKind { CarroQuebrado, AcidenteLeve, MotoristaPedeAjuda, CaminhaoParado, VeiculoAbandonado, Caroneiro, AtividadeSuspeita, Patrulha, EventoFazenda,
        // Mundo Livre (appended: the old values keep their numbers)
        Cacador, AcampamentoAbandonado, PessoaPrecisaAjuda, CervosNaPista,
        // Etapa 2 (appended)
        VacaNaPista, PneuFurado, Discussao, CargaCaida, AbordagemPolicial }

    /// <summary>
    /// One occurrence the road can stage. Fixed ones have their own place (<see cref="fixedS"/>) and come back whenever
    /// their hours allow; random ones are drawn by weight, away from the places, ahead of the player and out of sight.
    /// The hooks (<see cref="missionId"/>, <see cref="dialogueId"/>, <see cref="rewardId"/>) are free for side missions:
    /// nothing in the campaign uses them, and <see cref="RoadEvents.Interacted"/> tells listeners when the player stops by.
    /// </summary>
    public class RoadEventDef
    {
        public string id; public RoadEventKind kind;
        public float weight = 1f, cooldown = 420f;
        public bool nightOnly, dayOnly;
        public bool isFixed; public float fixedS; public int fixedSide = 1;
        public string thought;            // what Harper notices when checking it
        public string[] lines;            // what the person there says (if anyone)
        public string missionId, dialogueId, rewardId;   // hooks for future side missions
        // Mundo Livre: small variations and what stopping by gives
        public string[] thoughts;         // one is drawn per occurrence (instead of thought)
        public Func<RoadEventInstance, string[]> dynamicLines;   // lines made when the player talks (instead of lines)
        public Action<RoadEventInstance> onInteract;              // every time the player checks it or talks
        public string spotPrompt;         // the look-around spot's prompt ("Verificar" if null)
        public float fromHour = -1f, toHour = -1f;   // hours it can happen (wraps past midnight); -1: any
    }

    /// <summary>A staged occurrence: where, what was put there, whether the player has seen to it.</summary>
    public class RoadEventInstance
    {
        public RoadEventDef def; public float s; public int side; public Vector3 pos; public float yaw;
        public readonly List<GameObject> objects = new List<GameObject>();
        public readonly List<GameObject> borrowed = new List<GameObject>();
        public NpcCharacter npc, npc2; public bool interacted; public float age;
        /// <summary>Kept on the road whatever the distance (tests staging it, or a side mission that owns it).</summary>
        public bool hold;
        // Etapa 2
        public Critter cow; public Vector3 leadTo; public int count;
        // Mundo Livre
        public string thought; public int variant; public bool resolved, populated;
        public readonly List<Animal> animals = new List<Animal>();
    }

    /// <summary>
    /// Director of the valley road's occurrences. Repetition control: a cooldown per occurrence, no kind repeated
    /// among the last three drawn, never two of the same kind at once, at most two random occurrences alive, a spot
    /// at least 120 m from any place, bridge or other occurrence. Vehicles and people come from small pools made once.
    /// All of it lives in this session only: the save files are not touched.
    /// </summary>
    public class RoadEvents
    {
        public static event Action<RoadEventInstance> Started, Interacted, Ended;
        public readonly List<RoadEventDef> Defs = new List<RoadEventDef>();
        public readonly List<RoadEventInstance> Active = new List<RoadEventInstance>();
        readonly Dictionary<string, float> lastAt = new Dictionary<string, float>();
        readonly List<RoadEventKind> recent = new List<RoadEventKind>();
        public int StartedCount { get; private set; }
        public int RefusedRepeat { get; private set; }
        readonly RuralLife life; readonly Transform root;
        readonly Rng rng = new Rng(7733);
        float timer = 6f, clock;

        // pools
        readonly List<GameObject> carPool = new List<GameObject>(), truckPool = new List<GameObject>(), policePool = new List<GameObject>(), wreckPool = new List<GameObject>();
        readonly List<NpcCharacter> npcPool = new List<NpcCharacter>();

        public RoadEvents(RuralLife life, Transform parent)
        {
            this.life = life;
            root = parent.NewChild("Ocorrencias");
            Vector3 park = new Vector3(0f, -300f, -1200f);
            void Pool(List<GameObject> list, GameObject go) { if (go == null) return; go.SetActive(false); list.Add(go); }
            Pool(carPool, Props.Car(root, park, 0f, WM.CarWhite, false, false, false, false));
            Pool(carPool, Props.Car(root, park, 0f, WM.CarBlue, false, false, true, false));
            Pool(carPool, Props.Car(root, park, 0f, WM.CarRed, false, false, false, false));
            Pool(wreckPool, Props.Car(root, park, 0f, WM.CarRed, false, true, false, false));
            Pool(wreckPool, Props.Car(root, park, 0f, WM.CarBlue, false, true, true, false));
            Pool(policePool, Props.Car(root, park, 0f, WM.CarPolice, true, false, false, false));
            Pool(truckPool, RuralVehicles.Build(root, park, 0f, RuralVehicles.Kind.Semi, WM.CarWhite, false));
            Pool(truckPool, RuralVehicles.Build(root, park, 0f, RuralVehicles.Kind.Van, WM.SidingGrey, false));
            foreach (var g in carPool) g.SetActive(true);
            foreach (var g in wreckPool) g.SetActive(true);
            foreach (var g in policePool) g.SetActive(true);
            ExternalWorldDressing.DressTraffic(root);
            foreach (var g in carPool) g.SetActive(false);
            foreach (var g in wreckPool) g.SetActive(false);
            foreach (var g in policePool) g.SetActive(false);
            DefaultDefs();
        }

        void DefaultDefs()
        {
            float S(string poi, float off) { var p = WorldMap.PoiById(poi); return p != null ? p.s + off : 0f; }
            Add(new RoadEventDef { id = "quebrado", kind = RoadEventKind.CarroQuebrado, weight = 1.4f, cooldown = 360f,
                thought = "Um carro no acostamento, pisca-alerta ligado e capô aberto. Ninguém por perto — o motorista deve ter ido a pé até a encruzilhada." });
            Add(new RoadEventDef { id = "acidente", kind = RoadEventKind.AcidenteLeve, weight = 0.8f, cooldown = 600f, dayOnly = true,
                thought = "Um carro bateu de leve na traseira do outro. Para-choque amassado, ninguém ferido.",
                lines = new[] { "Tudo bem, policial. Foi só um susto — ele freou para um cervo e eu não vi a tempo.", "O Dutch já mandou o guincho. Pode seguir." } });
            Add(new RoadEventDef { id = "ajuda", kind = RoadEventKind.MotoristaPedeAjuda, weight = 1f, cooldown = 480f,
                thought = "Alguém acena ao lado de um carro parado.",
                lines = new[] { "Graças a Deus alguém parou! O motor morreu do nada.", "Se passar pela oficina do Dutch, pede pra ele mandar o guincho? Fico aqui esperando." } });
            Add(new RoadEventDef { id = "caminhao", kind = RoadEventKind.CaminhaoParado, weight = 1.2f, cooldown = 300f,
                thought = "Um caminhão encostado, motorista dormindo na cabine. Turno longo." });
            Add(new RoadEventDef { id = "abandonado", kind = RoadEventKind.VeiculoAbandonado, weight = 0.7f, cooldown = 900f,
                thought = "Carro velho largado no mato, sem placa. A porta está aberta e o porta-luvas, vazio." });
            Add(new RoadEventDef { id = "caroneiro", kind = RoadEventKind.Caroneiro, weight = 0.9f, cooldown = 600f, dayOnly = true,
                thought = "Um caroneiro com mochila, polegar para cima.",
                lines = new[] { "Vou para Ashford. Mas tudo bem, já me acostumei a andar.", "Dizem que esse vale era só fazenda antes da serraria fechar." } });
            Add(new RoadEventDef { id = "suspeito", kind = RoadEventKind.AtividadeSuspeita, weight = 0.8f, cooldown = 900f, nightOnly = true,
                thought = "Uma van apagada na entrada da mata e lanternas se mexendo entre as árvores. Melhor anotar a placa." });
            Add(new RoadEventDef { id = "patrulha", kind = RoadEventKind.Patrulha, weight = 0.9f, cooldown = 420f,
                thought = "Uma viatura do condado parada no acostamento, giroflex ligado. Fiscalização de rotina." });
            // fixed: the farmers at the Miller drive in the morning, the patrol at the crossroads at night, the old wreck in the west woods
            Add(new RoadEventDef { id = "fazenda_miller", kind = RoadEventKind.EventoFazenda, isFixed = true, fixedS = S("miller", 22f), fixedSide = -1, dayOnly = true, cooldown = 0f,
                thought = "Fardos de feno caídos do reboque na beira da estrada. O pessoal da fazenda está juntando.",
                lines = new[] { "Desculpa a bagunça! O reboque abriu na curva.", "Se for passar, vai devagar que tem feno até no meio da pista." } });
            Add(new RoadEventDef { id = "patrulha_encruzilhada", kind = RoadEventKind.Patrulha, isFixed = true, fixedS = S("posto", -70f), fixedSide = 1, nightOnly = true, cooldown = 0f,
                thought = "A viatura de sempre, de olho em quem passa pela encruzilhada à noite." });
            Add(new RoadEventDef { id = "carcaca_oeste", kind = RoadEventKind.VeiculoAbandonado, isFixed = true, fixedS = S("casa_oeste", -90f), fixedSide = -1, cooldown = 0f,
                thought = "A carcaça de uma picape enferrujando no capim há anos." });
            MundoLivreDefs();
        }

        // ------------------------------------------------------------------ Mundo Livre: what stopping by gives

        void MundoLivreDefs()
        {
            Add(new RoadEventDef { id = "cacador", kind = RoadEventKind.Cacador, weight = 1.1f, cooldown = 600f, dayOnly = true,
                thoughts = new[] { "Uma picape encostada e um homem de colete laranja, espingarda quebrada no braço.", "Um caçador conferindo o mapa no capô da picape." },
                dynamicLines = HunterLines, onInteract = i => { GameEvents.SetFlag("fauna_dica_cacador"); } });
            Add(new RoadEventDef { id = "acampamento", kind = RoadEventKind.AcampamentoAbandonado, weight = 0.8f, cooldown = 900f, spotPrompt = "Revirar o acampamento",
                thoughts = new[] { "Uma barraca armada a poucos metros da estrada. Cinzas frias, ninguém à vista.", "Um acampamento largado na beira do mato. Quem dormiu aqui saiu cedo — ou não voltou." },
                onInteract = LootCamp });
            Add(new RoadEventDef { id = "pessoa_ajuda", kind = RoadEventKind.PessoaPrecisaAjuda, weight = 0.9f, cooldown = 700f, dayOnly = true,
                thought = "Alguém sentado na beira da estrada, a pé, longe de tudo.", dynamicLines = PersonLines });
            Add(new RoadEventDef { id = "abandonado_saque", kind = RoadEventKind.VeiculoAbandonado, weight = 0.6f, cooldown = 900f, spotPrompt = "Revirar o porta-luvas",
                thoughts = new[] { "Um carro largado no mato, vidro de trás quebrado. O porta-luvas está fechado.", "Um sedã atolado no barro, chave ainda no contato. Ninguém por perto." },
                onInteract = LootCar });
            // Etapa 2: more of what happens on a county road
            Add(new RoadEventDef { id = "vaca_pista", kind = RoadEventKind.VacaNaPista, weight = 1.1f, cooldown = 700f, dayOnly = true, spotPrompt = "Tocar a vaca para fora da pista",
                thoughts = new[] { "Uma vaca parada no meio da pista, dona da estrada.", "Cerca caída em algum lugar: há uma vaca atravessada no asfalto." }, onInteract = HerdCow });
            Add(new RoadEventDef { id = "pneu_furado", kind = RoadEventKind.PneuFurado, weight = 1.1f, cooldown = 600f, thought = "Pneu no chão e um macaco que ninguém sabe usar.",
                lines = new[] { "O estepe está bom, mas a roda não solta de jeito nenhum.", "Se tiver força no braço, eu agradeço. Meu marido vai rir de mim até o Natal." } });
            Add(new RoadEventDef { id = "discussao_estrada", kind = RoadEventKind.Discussao, weight = 0.9f, cooldown = 800f, dayOnly = true, thought = "Dois motoristas, dois carros encostados e nenhuma razão.",
                lines = new[] { "Ele freou do nada! Do nada!", "Fala para ele que seta existe, investigador." } });
            Add(new RoadEventDef { id = "carga_caida", kind = RoadEventKind.CargaCaida, weight = 0.9f, cooldown = 800f, thought = "Caixas espalhadas pela pista e uma van com a porta aberta.",
                lines = new[] { "A trava da porta abriu na curva. Se alguém passar por cima, meu patrão desconta de mim.", "Já tirei metade. A outra metade está rindo de mim no asfalto." } });
            Add(new RoadEventDef { id = "abordagem", kind = RoadEventKind.AbordagemPolicial, weight = 0.8f, cooldown = 700f, thought = "O delegado do vale parou um carro. O motorista gesticula mais do que explica.",
                lines = new[] { "Farol queimado e documento vencido. Nada que precise de um investigador do estado.", "Se vir uma van sem placa, me avise. É a terceira reclamação desta semana." } });
            Add(new RoadEventDef { id = "cervos_pista", kind = RoadEventKind.CervosNaPista, weight = 0.9f, cooldown = 600f, fromHour = 16.5f, toHour = 9f,
                thought = "Cervos na beira da pista. Devagar — um cervo atravessa sem olhar." });
        }

        void HerdCow(RoadEventInstance inst)
        {
            if (inst.resolved || inst.cow == null || inst.cow.Dead) return; inst.resolved = true; FarmSounds.Play(FarmSounds.Moo, inst.cow.transform.position, 0.9f, 1f, 130f); inst.cow.lead = inst.leadTo;
            inst.cow.onLed = () => { Reputation.Change(2, "tirou uma vaca da pista"); Economy.Earn(15, "a fazenda agradece pela vaca"); GameEvents.Add("ocorrencias_ajudadas"); UIManager.I?.Thought("De volta ao capim. Alguém vai consertar essa cerca. Algum dia.", 4f); SaveSystem.RequestAutosave(); };
        }

        void ChangeTyre(RoadEventInstance inst, Transform spare, Vector3 on)
        {
            if (inst.resolved) return; Interact(inst);
            LC.Choose("Pneu furado", "O macaco já está no lugar. Faltam quatro porcas enferrujadas e um pouco de paciência.", ("Trocar o pneu (meia hora)", () =>
            {
                inst.resolved = true; if (DayNight.I != null) DayNight.I.SetHour(Mathf.Repeat(DayNight.I.hour + 0.5f, 24f)); if (spare != null) spare.position = on; AudioManager.UI(SoundBank.I?.SlideClick, 0.6f); Reputation.Change(2, "trocou o pneu de Diane Kessler"); Economy.Earn(25, "Diane Kessler agradece"); GameEvents.Add("ocorrencias_ajudadas"); UIManager.I?.Thought("Porcas apertadas em cruz, como o meu pai ensinou. Pode seguir.", 4f); SaveSystem.RequestAutosave();
            }), ("Emprestar só a força para soltar as porcas", () => { inst.resolved = true; Reputation.Change(1, "ajudou Diane Kessler com o pneu"); GameEvents.Add("ocorrencias_ajudadas"); }), ("Agora não", () => { }));
        }

        void Settle(RoadEventInstance inst)
        {
            if (inst.resolved) return; Interact(inst); void Done(int rep, string why, string t) { inst.resolved = true; Reputation.Change(rep, why); GameEvents.Add("ocorrencias_ajudadas"); UIManager.I?.Thought(t, 4f); foreach (var n in new[] { inst.npc, inst.npc2 }) if (n != null) { n.ambientTalk = false; n.baseMood = Mood.Neutral; } SaveSystem.RequestAutosave(); }
            LC.Choose("Discussão na estrada", "Um freou, o outro buzinou, os dois pararam. Ninguém se machucou — ainda.", ("Mandar cada um para o seu carro", () => Done(2, "acalmou dois motoristas", "Resmungaram, mas foram. Às vezes o distintivo ainda serve para alguma coisa.")), ("Anotar as placas e esperar o silêncio", () => Done(1, "registrou uma discussão na estrada", "Nada como um bloquinho aberto para as pessoas se lembrarem das boas maneiras.")), ("Deixar que se entendam", () => { }));
        }

        void Crate(RoadEventInstance inst, GameObject g, GameObject spot)
        {
            Interact(inst); UnityEngine.Object.Destroy(g); UnityEngine.Object.Destroy(spot); AudioManager.UI(SoundBank.I?.Pickup, 0.5f); inst.count--; if (inst.count > 0) { UIManager.I?.Notify("Faltam " + inst.count + " caixas"); return; }
            inst.resolved = true; Reputation.Change(2, "limpou a pista de uma carga caída"); Economy.Earn(20, "Arlo Finn agradece pela carga"); GameEvents.Add("ocorrencias_ajudadas"); UIManager.I?.Thought("Pista livre. Ele jurou que vai trocar a trava. Eles sempre juram.", 4f); SaveSystem.RequestAutosave();
        }

        string[] HunterLines(RoadEventInstance inst)
        {
            var l = new List<string> { inst.variant == 1 ? "Boa tarde. Está caçando também, ou só passando?" : "Fala, investigador. Dia bom para cervo." };
            var fd = FaunaDirector.I; Vector3 me = inst.pos;
            FaunaZone deer = null, wolf = null; float bd = float.MaxValue, bw = float.MaxValue;
            if (fd != null)
                foreach (var z in fd.Zones)
                {
                    float d = Vector2.Distance(z.c, new Vector2(me.x, me.z));
                    if (z.species == Species.Deer && d < bd) { bd = d; deer = z; }
                    if (z.species == Species.Wolf && d < bw) { bw = d; wolf = z; }
                }
            if (deer != null)
            {
                GameEvents.SetFlag("fauna_dica_" + deer.id);
                l.Add("Cervo você acha n" + deer.name + ", " + Discoveries.Bearing(me, new Vector3(deer.c.x, 0f, deer.c.y)) + " daqui. Saem no começo e no fim do dia. Vá agachado e contra o vento, que eles ouvem tudo.");
            }
            if (wolf != null)
            {
                GameEvents.SetFlag("fauna_dica_" + wolf.id);
                l.Add("Lobo tem n" + wolf.name + ", " + Discoveries.Bearing(me, new Vector3(wolf.c.x, 0f, wolf.c.y)) + ". De dia eles somem. À noite, não fique por lá — e não corra atrás de lobo dentro do mato dele.");
            }
            var stand = Discoveries.Get("posto_hadley");
            if (stand != null && !Discoveries.Found(stand.id))
                l.Add("Meu pai tinha um posto de caça na mata oeste do vale, " + Discoveries.Bearing(me, stand.pos) + ". Se achar o caderno dele, pode ficar. Ele anotava tudo.");
            else
            {
                Discoveries.Site next = null;
                foreach (var st in Discoveries.Sites) if (!Discoveries.Found(st.id)) { next = st; break; }
                if (next != null) l.Add("Já que anda pelo mato: tem " + next.name.ToLowerInvariant() + ", " + Discoveries.Bearing(me, next.pos) + ". Pouca gente vai lá.");
            }
            l.Add("Carne e couro, o Frank do Mercado Lane compra. O Mercadinho Cedro também, mas chora no preço.");
            return l.ToArray();
        }

        string[] PersonLines(RoadEventInstance inst)
        {
            if (inst.resolved) return new[] { "Obrigado de novo. Não esqueço." };
            switch (inst.variant)
            {
                case 0: return new[] { "Torci o pé descendo o barranco. Ia a pé até o Posto Cedro.", "Se tiver alguma coisa para enfaixar isso, eu agradeço." };
                case 1: return new[] { "Estou andando desde a Casa Oeste. Acabou a comida ontem.", "Você não teria alguma coisa para comer? Eu pago quando der." };
                default: return new[] { "Meu cachorro correu para o mato atrás de um cervo e não voltou.", "Se vir um vira-lata caramelo, ele atende por Biscoito. Mas fico sem comer desde cedo procurando..." };
            }
        }

        void HelpPerson(RoadEventInstance inst)
        {
            if (inst.resolved || UIManager.I == null) return;
            Interact(inst);
            string who = inst.variant == 2 ? "Nora Pike" : "Tom Becker";
            var p = PlayerController.I;
            UIManager.I.ShowShop("Ajudar " + who, () => inst.variant == 0
                    ? "O tornozelo está inchado. Um kit médico resolveria."
                    : "Parece cansado e com fome. Qualquer coisa de comer ajuda.",
                () =>
                {
                    var l = new List<ShopEntry>();
                    if (inst.resolved) return l;
                    bool med = p != null && p.Inv.Medkits > 0;
                    l.Add(new ShopEntry { label = "Dar um kit médico" + (med ? "" : "  (não tenho)"), enabled = med, buy = () =>
                    {
                        if (inst.resolved || p == null || p.Inv.Medkits <= 0) return;
                        p.Inv.Medkits--; Thank(inst, who, 2, inst.variant == 0 ? 30 : 15);
                    } });
                    var food = CheapestEdible();
                    l.Add(new ShopEntry { label = food != null ? "Dar " + food.name.ToLowerInvariant() : "Dar algo de comer  (bolsa sem comida)", enabled = food != null, buy = () =>
                    {
                        var f = CheapestEdible();
                        if (inst.resolved || f == null || !Needs.Remove(f.id)) return;
                        Thank(inst, who, 1, inst.variant == 0 ? 5 : 12);
                    } });
                    return l;
                });
        }

        static FoodDef CheapestEdible()
        {
            FoodDef best = null;
            foreach (var f in Food.All) if (f.edible && Needs.Count(f.id) > 0 && (best == null || f.satiety < best.satiety)) best = f;
            return best;
        }

        void Thank(RoadEventInstance inst, string who, int rep, int money)
        {
            inst.resolved = true;
            UIManager.I?.CloseInquiry();
            Reputation.Change(rep, "ajudou " + who + " na estrada do vale");
            if (money > 0) Economy.Earn(money, who + " insistiu em pagar");
            GameEvents.Add("ocorrencias_ajudadas");
            UIManager.I?.Thought(inst.variant == 2 ? "\"Se eu achar o Biscoito, conto pra todo mundo que o investigador parou.\"" : "\"Deus lhe pague. Já consigo seguir até o posto.\"", 4f);
            SaveSystem.RequestAutosave();
        }

        void HelpDriver(RoadEventInstance inst)
        {
            if (inst.resolved || UIManager.I == null) return;
            Interact(inst);
            UIManager.I.ShowShop("Carro parado", () => "O motor está frio. Cheiro de borracha queimada — " + (inst.variant == 2 ? "a correia arrebentou." : "pode ser só um cabo solto da bateria."),
                () =>
                {
                    var l = new List<ShopEntry>();
                    if (inst.resolved) return l;
                    l.Add(new ShopEntry { label = "Tentar consertar", enabled = true, buy = () =>
                    {
                        if (inst.resolved) return;
                        inst.resolved = true; UIManager.I?.CloseInquiry();
                        if (inst.variant != 2)
                        {
                            Reputation.Change(2, "consertou o carro de Marla Jensen");
                            Economy.Earn(40, "Marla Jensen agradece o conserto");
                            UIManager.I?.Thought("Cabo da bateria apertado. O motor pegou na segunda. Ela quase chorou.", 4f);
                        }
                        else
                        {
                            Reputation.Change(1, "tentou ajudar Marla Jensen");
                            UIManager.I?.Thought("Correia arrebentada. Sem peça não tem jeito — ao menos ela sabe o que pedir ao Dutch.", 4f);
                        }
                        GameEvents.Add("ocorrencias_ajudadas");
                        SaveSystem.RequestAutosave();
                    } });
                    l.Add(new ShopEntry { label = "Prometer avisar a oficina do Dutch", enabled = true, buy = () =>
                    {
                        if (inst.resolved) return;
                        inst.resolved = true; UIManager.I?.CloseInquiry();
                        GameEvents.SetFlag("avisar_dutch_guincho");
                        Reputation.Change(1, "prometeu chamar o guincho para Marla Jensen");
                        UIManager.I?.Thought("Passo na oficina do Dutch e peço o guincho.", 3f);
                    } });
                    return l;
                });
        }

        void LootCamp(RoadEventInstance inst)
        {
            if (inst.resolved) return;
            inst.resolved = true;
            var p = PlayerController.I;
            switch (inst.variant)
            {
                case 0:
                {
                    int cash = rng.Range(12, 31);
                    Economy.Earn(cash, "dinheiro esquecido no acampamento");
                    if (Needs.Add(Food.Beans.id)) UIManager.I?.Notify("+1 lata de feijão com salsicha");
                    break;
                }
                case 1:
                    if (p != null) { p.Inv.Shells = Mathf.Min(Economy.MaxShells, p.Inv.Shells + 4); UIManager.I?.Notify("+4 cartuchos calibre 12"); }
                    if (Needs.Add(Food.Jerky.id)) UIManager.I?.Notify("+1 carne-seca");
                    break;
                default:
                {
                    var cache = Discoveries.Get("esconderijo_vale");
                    if (cache != null && !Discoveries.Found(cache.id))
                    {
                        GameEvents.SetFlag("dica_esconderijo_vale");
                        UIManager.I?.Thought("Um mapa rabiscado na lona: um X na mata leste do vale, " + Discoveries.Bearing(inst.pos, cache.pos) + " daqui, e a palavra \"SÁBADO\".", 6f);
                    }
                    else Economy.Earn(rng.Range(8, 20), "moedas num pote de café");
                    break;
                }
            }
            AudioManager.UI(SoundBank.I?.UIClick, 0.5f);
            SaveSystem.RequestAutosave();
        }

        void LootCar(RoadEventInstance inst)
        {
            if (inst.resolved) return;
            inst.resolved = true;
            var p = PlayerController.I;
            switch (inst.variant)
            {
                case 0: Economy.Earn(rng.Range(15, 41), "notas amassadas no porta-luvas"); break;
                case 1:
                    if (p != null) { p.Inv.AmmoReserve = Mathf.Min(Economy.MaxPistol, p.Inv.AmmoReserve + 8); UIManager.I?.Notify("+8 balas .45"); }
                    break;
                default:
                {
                    var cabin = Discoveries.Get("cabana_guarda");
                    UIManager.I?.Thought("Um recibo da parada de caminhões do vale, carimbado às 23h40, e um mapa do condado com um círculo acima do Passo do Corvo" +
                        (cabin != null ? ", " + Discoveries.Bearing(inst.pos, cabin.pos) + " daqui." : "."), 6f);
                    GameEvents.SetFlag("dica_cabana_guarda");
                    break;
                }
            }
            AudioManager.UI(SoundBank.I?.UIClick, 0.5f);
            SaveSystem.RequestAutosave();
        }

        /// <summary>Deer standing on the road's edge: put when the player comes near (and taken away by the FaunaDirector).</summary>
        void Populate(RoadEventInstance inst)
        {
            inst.populated = true;
            var fd = FaunaDirector.I;
            if (fd == null || !FaunaDirector.Running) return;
            int n = 2 + inst.variant % 2;
            var list = fd.SpawnGroup(null, inst.pos, n, false);
            inst.animals.AddRange(list);
        }

        /// <summary>Tests: forget the cooldowns and the recent kinds (the next draws start fresh).</summary>
        public void ResetHistory() { lastAt.Clear(); recent.Clear(); }

        /// <summary>Registers an occurrence (side missions can add their own).</summary>
        public void Add(RoadEventDef d) { if (d != null && !Defs.Exists(x => x.id == d.id)) Defs.Add(d); }

        bool TimeOk(RoadEventDef d)
        {
            bool night = DayNight.I != null && DayNight.I.IsNight;
            if (d.fromHour >= 0f && d.toHour >= 0f && DayNight.I != null)
            {
                float h = DayNight.I.hour;
                bool inside = d.fromHour <= d.toHour ? h >= d.fromHour && h < d.toHour : h >= d.fromHour || h < d.toHour;
                if (!inside) return false;
            }
            return !(d.nightOnly && !night) && !(d.dayOnly && night);
        }

        public void Update(float dt, Vector3 player, Vector3 cam)
        {
            clock += dt;
            foreach (var a in Active) a.age += dt;
            // end what is far behind and out of sight
            for (int i = Active.Count - 1; i >= 0; i--)
            {
                var a = Active[i];
                if (a.hold) continue;
                float d = Vector3.Distance(a.pos, cam);
                bool gone = d > 750f || (!TimeOk(a.def) && d > 250f) || (a.interacted && a.age > 240f && d > 250f);
                if (gone) End(a);
            }
            foreach (var a in Active) if (!a.populated && a.def.kind == RoadEventKind.CervosNaPista && Vector3.Distance(a.pos, cam) < 210f) Populate(a);
            timer -= dt;
            if (timer > 0f) return;
            timer = 5f;
            if (!WorldMap.InValley(player)) return;
            WorldMap.ValleyNearest(new Vector2(player.x, player.z), out float ps);
            // fixed occurrences: whenever their hours allow and the player is within 700 m
            foreach (var d in Defs)
            {
                if (!d.isFixed || !TimeOk(d) || Active.Exists(a => a.def == d)) continue;
                float dist = Mathf.Abs(d.fixedS - ps);
                if (dist < 700f && dist > 220f) Spawn(d, d.fixedS, d.fixedSide);
            }
            // random ones: at most two, ahead of the player
            int randoms = 0; foreach (var a in Active) if (!a.def.isFixed) randoms++;
            if (randoms >= 2 || !rng.Chance(0.5f)) return;
            int dir = TravelDir(player, ps);
            float s = ps + dir * rng.Range(300f, 560f);
            if (s < 150f || s > WorldMap.ValleyLength - 150f) return;
            var def = Draw();
            if (def != null) Spawn(def, s, rng.Chance(0.5f) ? 1 : -1);
        }

        float lastPs = -1f; int lastDir = 1;
        int TravelDir(Vector3 player, float ps)
        {
            if (lastPs >= 0f && Mathf.Abs(ps - lastPs) > 2f) lastDir = ps > lastPs ? 1 : -1;
            lastPs = ps;
            return lastDir;
        }

        /// <summary>Weighted draw with the repetition rules (cooldown, not among the last three kinds, not already on the road).</summary>
        public RoadEventDef Draw()
        {
            float total = 0f;
            var ok = new List<RoadEventDef>();
            foreach (var d in Defs)
            {
                if (d.isFixed || !TimeOk(d)) continue;
                if (lastAt.TryGetValue(d.id, out float t) && clock - t < d.cooldown) continue;
                if (recent.Contains(d.kind) || Active.Exists(a => a.def.kind == d.kind)) { RefusedRepeat++; continue; }
                ok.Add(d); total += d.weight;
            }
            if (ok.Count == 0) return null;
            float r = rng.Range(0f, total);
            foreach (var d in ok) { r -= d.weight; if (r <= 0f) return d; }
            return ok[ok.Count - 1];
        }

        /// <summary>True if a spot at arc length s is free: away from places, bridges, junctions and the other occurrences.</summary>
        public bool SpotFree(float s)
        {
            if (s < 120f || s > WorldMap.ValleyLength - 120f) return false;
            foreach (var p in WorldMap.Pois) if (p.side != 0 && Mathf.Abs(p.s - s) < 70f) return false;
            foreach (var b in WorldMap.CreekBridges) if (Mathf.Abs(b.s - s) < 45f) return false;
            foreach (var a in Active) if (Mathf.Abs(a.s - s) < 120f) return false;
            return true;
        }

        /// <summary>Stages an occurrence at arc length s on one side of the road (tests call it directly).</summary>
        public RoadEventInstance Spawn(RoadEventDef def, float s, int side)
        {
            if (def == null) return null;
            if (!def.isFixed && !SpotFree(s))
            {
                // slide along the road to the nearest free stretch
                bool found = false;
                for (float k = 30f; k < 400f && !found; k += 30f)
                    foreach (float c in new[] { s + k, s - k }) if (SpotFree(c)) { s = c; found = true; break; }
                if (!found) return null;
            }
            Vector2 p = WorldMap.ValleyPoint(s, out Vector2 dir);
            // along the Ash the river side has the guard rail: stage on the hill side there
            if (p.y > -345f && p.x > 600f && new Vector2(dir.y, -dir.x).x * side > 0f) side = -side;
            Vector2 right = new Vector2(dir.y, -dir.x) * side;
            // the shoulder: just off the asphalt, cars facing the way that side's traffic goes
            float travelYaw = side > 0 ? Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg : Mathf.Atan2(-dir.x, -dir.y) * Mathf.Rad2Deg;
            Vector2 shoulder = p + right * (WorldMap.ValleyRoadWidth * 0.5f + 1.6f);
            var inst = new RoadEventInstance { def = def, s = s, side = side, yaw = travelYaw, pos = WorldMap.Ground(shoulder), variant = rng.Range(0, 3) };
            inst.thought = def.thoughts != null && def.thoughts.Length > 0 ? def.thoughts[rng.Range(0, def.thoughts.Length)] : def.thought;
            Vector2 along = new Vector2(Mathf.Sin(travelYaw * Mathf.Deg2Rad), Mathf.Cos(travelYaw * Mathf.Deg2Rad));
            Vector2 outward = right.normalized;
            try
            {
                switch (def.kind)
                {
                    case RoadEventKind.CarroQuebrado:
                    {
                        var car = Borrow(carPool, inst, shoulder, travelYaw);
                        Hazards(inst, car, true); Triangle(inst, shoulder - along * 14f);
                        break;
                    }
                    case RoadEventKind.AcidenteLeve:
                    {
                        Borrow(carPool, inst, shoulder + along * 4f, travelYaw + 8f);
                        var b = Borrow(wreckPool, inst, shoulder - along * 3f, travelYaw - 14f);
                        Hazards(inst, b, false); Triangle(inst, shoulder - along * 20f);
                        Person(inst, shoulder + outward * 2.5f + along * 1f, travelYaw + 90f, "Wade Pruitt", "ash_m0");
                        break;
                    }
                    case RoadEventKind.MotoristaPedeAjuda:
                    {
                        var car = Borrow(carPool, inst, shoulder, travelYaw);
                        Hazards(inst, car, true);
                        Person(inst, shoulder + outward * 2.4f - along * 3.5f, travelYaw + 180f, "Marla Jensen", "ash_f1");
                        // Mundo Livre: the hood is open; the player may try to help
                        var hood = StorySpot.Create(root, WorldMap.Ground(shoulder + along * 2.6f, 1f), "Dar uma olhada no motor", 1.4f, () => !inst.resolved, () => HelpDriver(inst));
                        inst.objects.Add(hood.gameObject);
                        break;
                    }
                    case RoadEventKind.CaminhaoParado:
                    {
                        var t = Borrow(truckPool, inst, shoulder + outward * 0.8f, travelYaw);
                        if (t != null) Hazards(inst, t, false);
                        break;
                    }
                    case RoadEventKind.VeiculoAbandonado:
                    {
                        Vector2 q = shoulder + outward * 9f;
                        Borrow(wreckPool, inst, q, travelYaw + 35f, -0.15f);
                        break;
                    }
                    case RoadEventKind.Caroneiro:
                        Person(inst, shoulder + outward * 0.6f, travelYaw + 180f, "Eli Sato", "ash_traveler");
                        break;
                    case RoadEventKind.AtividadeSuspeita:
                    {
                        Vector2 q = shoulder + outward * 7f;
                        Borrow(truckPool, inst, q, travelYaw + 70f);
                        for (int i = 0; i < 2; i++)
                        {
                            var lgo = new GameObject("Lanterna");
                            lgo.transform.SetParent(root, false);
                            lgo.transform.position = WorldMap.Ground(q + outward * (22f + i * 9f) + along * (i * 6f - 3f), 1.3f);
                            var l = lgo.AddComponent<Light>(); l.type = LightType.Spot; l.range = 18f; l.spotAngle = 35f; l.intensity = 25f; l.color = new Color(1f, 0.95f, 0.8f); l.shadows = LightShadows.None;
                            lgo.AddComponent<FlashlightSweep>().phase = i * 1.7f;
                            inst.objects.Add(lgo);
                        }
                        break;
                    }
                    case RoadEventKind.Patrulha:
                    {
                        Borrow(policePool, inst, shoulder + along * 6f, travelYaw);
                        if (!def.isFixed) Borrow(carPool, inst, shoulder - along * 3f, travelYaw);
                        break;
                    }
                    case RoadEventKind.EventoFazenda:
                    {
                        var k = new Kit("FenoNaEstrada", root, WorldMap.Ground(shoulder), travelYaw);
                        for (int i = 0; i < 5; i++) Props.HayBale(k, new Vector3(rng.Range(-1.5f, 0.5f), 0f, i * 2.2f - 4f), rng.Range(0f, 90f));
                        k.Finish();
                        inst.objects.Add(k.root.gameObject);
                        var tr = Props.Standalone("Trator", root, shoulder + outward * 4f + along * 10f, travelYaw);
                        tr.Finish(); inst.objects.Add(tr.root.gameObject);
                        Props.Tractor(tr.root, shoulder + outward * 4f + along * 10f, travelYaw);
                        Person(inst, shoulder + outward * 2f, travelYaw + 120f, "Jodie Miller", "ash_farmwife");
                        break;
                    }
                    case RoadEventKind.Cacador:
                    {
                        Borrow(carPool, inst, shoulder + outward * 0.6f, travelYaw);
                        Person(inst, shoulder + outward * 3.2f - along * 2.5f, travelYaw + 200f, "Wes Hadley", "ash_m2");
                        break;
                    }
                    case RoadEventKind.AcampamentoAbandonado:
                    {
                        Vector2 q = shoulder + outward * 20f + along * 4f;
                        var k = new Kit("AcampamentoNaBeira", root, WorldMap.Ground(q), travelYaw + 30f);
                        k.surface = Surface.Wood;
                        foreach (var sd in new[] { -1f, 1f }) k.Box(WM.Fabric, new Vector3(sd * 0.55f, 0.62f, 0f), new Vector3(0.03f, 1.45f, 2.3f), false, 0f, 0f, sd * -38f);
                        foreach (var z in new[] { -1.15f, 1.15f }) k.Box(WM.Wood, new Vector3(0f, 0.6f, z), new Vector3(0.04f, 1.2f, 0.04f), false);
                        k.Collider(new Vector3(0f, 0.5f, 0f), new Vector3(1.6f, 1f, 2.3f), Quaternion.identity, Surface.Wood);
                        Props.Real(k.root, "firepit", new Vector3(0.4f, 0f, -2.6f), 0f, 1f);
                        Props.Crate(k, new Vector3(-1.6f, 0f, -1.4f), 15f, 0.6f);
                        Props.Real(k.root, inst.variant == 1 ? "lantern" : "bucket", new Vector3(1.4f, 0f, -1.2f), 0f, 1f, null, false);
                        k.Finish();
                        inst.objects.Add(k.root.gameObject);
                        inst.pos = WorldMap.Ground(q + outward * -1.5f);
                        break;
                    }
                    case RoadEventKind.PessoaPrecisaAjuda:
                    {
                        string who = inst.variant == 2 ? "Nora Pike" : "Tom Becker";
                        Vector2 at = shoulder + outward * 1.6f;
                        Person(inst, at, travelYaw + 180f, who, inst.variant == 2 ? "ash_f2" : "ash_m3");
                        var spot = StorySpot.Create(root, WorldMap.Ground(at + along * 1.1f, 1f), "Oferecer ajuda", 1.2f, () => !inst.resolved, () => HelpPerson(inst));
                        inst.objects.Add(spot.gameObject);
                        break;
                    }
                    case RoadEventKind.VacaNaPista:
                    {
                        Vector2 mid = p + right.normalized * 1.2f; inst.pos = WorldMap.Ground(mid); inst.leadTo = WorldMap.Ground(shoulder + outward * 17f);
                        inst.cow = Critter.Create(root, CritterKind.Cow, inst.pos, travelYaw + 80f, new FarmDirector.Yard { id = "pista", kind = CritterKind.Cow, c = mid, r = 2.2f, owner = "Miller", spot = g => mid + g.InsideCircle(1.6f) }); if (inst.cow != null) inst.objects.Add(inst.cow.gameObject); break;
                    }
                    case RoadEventKind.PneuFurado:
                    {
                        var car = Borrow(carPool, inst, shoulder, travelYaw); Hazards(inst, car, false); Triangle(inst, shoulder - along * 14f); Person(inst, shoulder + outward * 2.5f - along * 1.2f, travelYaw - 60f, "Diane Kessler", "ash_f3");
                        var mb = new MeshBuilder(); mb.Cylinder(WM.Black, new Vector3(0f, -0.1f, 0f), 0.2f, 0.32f, 0.32f, 24); mb.Cylinder(WM.Metal, new Vector3(0f, 0.095f, 0f), 0.012f, 0.17f, 0.17f, 20); var spare = mb.BuildObject("Estepe", root); Vector3 sp = WorldMap.Ground(shoulder + outward * 1.7f + along * 1.6f, 0.11f); spare.transform.position = sp; inst.objects.Add(spare);
                        var sj = StorySpot.Create(root, WorldMap.Ground(shoulder + outward * 1.3f + along * 1.2f, 0.7f), "Trocar o pneu", 1.5f, () => !inst.resolved, () => ChangeTyre(inst, spare.transform, sp - Vector3.up * 5f)); inst.objects.Add(sj.gameObject); break;
                    }
                    case RoadEventKind.Discussao:
                    {
                        Borrow(carPool, inst, shoulder + along * 5f, travelYaw); Borrow(carPool, inst, shoulder - along * 4.5f, travelYaw + 4f); Vector2 q = shoulder + outward * 2.6f; Person(inst, q - along * 0.75f, travelYaw, "Glen Marsh", "ash_m1"); Second(inst, q + along * 0.75f, travelYaw + 180f, "Doug Fenner", "ash_m4");
                        foreach (var n in new[] { inst.npc, inst.npc2 }) { n.baseMood = Mood.Angry; n.baseMoodAmount = 0.8f; n.ambientTalk = true; } var sj = StorySpot.Create(root, WorldMap.Ground(q, 1f), "Separar a discussão", 1.4f, () => !inst.resolved, () => Settle(inst)); inst.objects.Add(sj.gameObject); break;
                    }
                    case RoadEventKind.CargaCaida:
                    {
                        Borrow(truckPool, inst, shoulder + outward * 0.8f + along * 9f, travelYaw); Person(inst, shoulder + outward * 1.5f + along * 2f, travelYaw + 200f, "Arlo Finn", "vale_clerk2"); Triangle(inst, shoulder - along * 16f); inst.count = 4;
                        for (int i = 0; i < 4; i++) { Vector2 q = p + right.normalized * rng.Range(-0.6f, 3.4f) - along * (i * 2.4f - 2f); var mb = new MeshBuilder(); mb.Box(WM.Plank, new Vector3(0f, 0.2f, 0f), new Vector3(0.55f, 0.4f, 0.42f)); var g = mb.BuildObject("CaixaCaida", root); g.transform.SetPositionAndRotation(WorldMap.Ground(q), Quaternion.Euler(0f, rng.Range(0f, 360f), 0f)); inst.objects.Add(g); StorySpot sj = null; sj = StorySpot.Create(root, WorldMap.Ground(q, 0.4f), "Tirar a caixa da pista", 1f, () => g != null, () => Crate(inst, g, sj.gameObject)); inst.objects.Add(sj.gameObject); }
                        break;
                    }
                    case RoadEventKind.AbordagemPolicial:
                    {
                        Borrow(policePool, inst, shoulder - along * 6f, travelYaw); Borrow(carPool, inst, shoulder + along * 2f, travelYaw); Person(inst, shoulder + outward * 2.3f + along * 0.4f, travelYaw, "Agente Colby", "ash_guard"); Second(inst, shoulder + outward * 2.3f + along * 1.9f, travelYaw + 180f, "Vic Tremont", "ash_m2"); inst.npc.ambientTalk = true; inst.npc2.baseMood = Mood.Doubt; inst.npc2.baseMoodAmount = 0.6f; break;
                    }
                    case RoadEventKind.CervosNaPista:
                        // the deer come when the player is close enough to see them (FaunaDirector takes them away)
                        break;
                }
            }
            catch (Exception e) { Debug.LogError("[Vale] ocorrência " + def.id + ": " + e); End(inst); return null; }
            // a look-around spot for occurrences without a person to talk to
            if (inst.npc == null)
            {
                var spot = StorySpot.Create(root, inst.pos + Vector3.up * 1f, def.spotPrompt ?? "Verificar", 4f, null, () => Interact(inst));
                inst.objects.Add(spot.gameObject);
            }
            Active.Add(inst);
            if (!def.isFixed)
            {
                lastAt[def.id] = clock;
                recent.Add(def.kind); if (recent.Count > 3) recent.RemoveAt(0);
            }
            StartedCount++;
            Started?.Invoke(inst);
            return inst;
        }

        public void Interact(RoadEventInstance inst)
        {
            if (inst == null) return;
            string thought = inst.thought ?? inst.def.thought;
            if (!inst.interacted && !string.IsNullOrEmpty(thought)) UIManager.I?.Thought(thought, 5f);
            inst.interacted = true;
            try { inst.def.onInteract?.Invoke(inst); } catch (Exception e) { Debug.LogError("[Vale] ocorrência " + inst.def.id + ": " + e); }
            Interacted?.Invoke(inst);
        }

        public void End(RoadEventInstance inst)
        {
            foreach (var g in inst.borrowed) if (g != null) { g.SetActive(false); foreach (var b in g.GetComponentsInChildren<WorksBeacon>(true)) UnityEngine.Object.Destroy(b.gameObject); }
            foreach (var g in inst.objects) if (g != null) UnityEngine.Object.Destroy(g);
            if (inst.npc != null) { inst.npc.ambientTalk = false; inst.npc.baseMood = Mood.Neutral; inst.npc.gameObject.SetActive(false); npcPool.Add(inst.npc); inst.npc = null; }
            if (inst.npc2 != null) { inst.npc2.ambientTalk = false; inst.npc2.gameObject.SetActive(false); npcPool.Add(inst.npc2); inst.npc2 = null; }
            inst.animals.Clear();   // the deer are the FaunaDirector's: they leave when the player is far
            Active.Remove(inst);
            Ended?.Invoke(inst);
        }

        // ------------------------------------------------------------------ pieces

        GameObject Borrow(List<GameObject> pool, RoadEventInstance inst, Vector2 at, float yaw, float sink = 0f)
        {
            GameObject g = null;
            foreach (var c in pool) if (c != null && !c.activeSelf) { g = c; break; }
            if (g == null) return null;
            float y = WorldMap.GroundHeight(at.x, at.y) + sink;
            var rot = Quaternion.Euler(0f, yaw, 0f);
            if (g.name == "Car" || g.name == "Pickup" || g.name == "PoliceCar")
            {
                // on its four wheels: the shoulder slopes, and half the car may stand on the raised asphalt
                Props.CarSize(g.name, out float hl, out float ht);
                Props.CarPose(new Vector3(at.x, y, at.y), yaw, hl, ht, g.transform, out float cy, out rot);
                y = cy + sink;
            }
            g.transform.SetPositionAndRotation(new Vector3(at.x, y, at.y), rot);
            g.SetActive(true);
            inst.borrowed.Add(g);
            return g;
        }

        void Hazards(RoadEventInstance inst, GameObject car, bool hoodUp)
        {
            if (car == null) return;
            foreach (float sx in new[] { -0.8f, 0.8f })
                foreach (float z in new[] { -2.1f, 2.1f })
                {
                    var lamp = Prim.Part(car.transform, PrimitiveType.Cube, new Vector3(sx, 0.85f, z), new Vector3(0.14f, 0.1f, 0.06f), WM.Neon, null, "pisca", false);
                    var lgo = new GameObject("PiscaAlerta"); lgo.transform.SetParent(lamp.transform, false);
                    var l = lgo.AddComponent<Light>(); l.type = LightType.Point; l.range = 5f; l.intensity = 6f; l.color = new Color(1f, 0.6f, 0.1f); l.shadows = LightShadows.None;
                    var b = lgo.AddComponent<WorksBeacon>(); b.glow = lamp.GetComponent<Renderer>();
                    inst.objects.Add(lamp);
                }
            if (hoodUp)
            {
                var hood = Prim.Part(car.transform, PrimitiveType.Cube, new Vector3(0f, 1.45f, 1.55f), new Vector3(1.5f, 0.04f, 1.1f), WM.Black, Quaternion.Euler(-55f, 0f, 0f), "capo", false);
                inst.objects.Add(hood);
            }
        }

        void Triangle(RoadEventInstance inst, Vector2 at)
        {
            var k = new Kit("Triangulo", root, WorldMap.Ground(at), inst.yaw);
            k.mb.Cylinder(WM.Neon, Vector3.zero, 0.55f, 0.3f, 0.02f, 3, true);
            k.Finish(false);
            inst.objects.Add(k.root.gameObject);
        }

        void Second(RoadEventInstance inst, Vector2 at, float yaw, string name, string model)
        {
            var first = inst.npc; Person(inst, at, yaw, name, model); inst.npc2 = inst.npc; inst.npc = first; inst.npc2.baseMood = Mood.Neutral; var l = inst.def.lines; if (l != null && l.Length > 1 && inst.def.kind == RoadEventKind.Discussao) inst.npc2.SetLines(() => { Interact(inst); return new[] { new DialogueLine(name, l[1]) }; }); else inst.npc2.SetLines(() => new[] { new DialogueLine(name, "Era só um farol. Um farol!") });
        }

        void Person(RoadEventInstance inst, Vector2 at, float yaw, string name, string model)
        {
            NpcCharacter n = null;
            for (int i = 0; i < npcPool.Count; i++) if (npcPool[i] != null && npcPool[i].npcName == name) { n = npcPool[i]; npcPool.RemoveAt(i); break; }
            Vector3 p = WorldMap.Ground(at);
            if (n == null) n = NpcCharacter.Create(root, p, yaw, name, new Color(0.4f, 0.35f, 0.3f), new Color(0.2f, 0.22f, 0.28f), new Color(0.82f, 0.66f, 0.54f), false, model.Contains("f"), 1f, model);
            n.gameObject.SetActive(true);
            n.Teleport(p, yaw);
            var lines = inst.def.lines;
            n.SetLines(() =>
            {
                Interact(inst);
                if (inst.def.dynamicLines != null) lines = inst.def.dynamicLines(inst) ?? inst.def.lines;
                var l = new List<DialogueLine>();
                if (lines != null) foreach (var t in lines) l.Add(new DialogueLine(name, t));
                else l.Add(new DialogueLine(name, "Boa tarde."));
                return l.ToArray();
            });
            inst.npc = n;
        }
    }

    /// <summary>A flashlight in someone's hand: sweeps slowly left and right, bobbing as they walk.</summary>
    public class FlashlightSweep : MonoBehaviour
    {
        public float phase; Quaternion baseRot; Vector3 basePos;
        void Start() { baseRot = transform.rotation; basePos = transform.position; }
        void Update()
        {
            float t = Time.time * 0.7f + phase;
            transform.rotation = baseRot * Quaternion.Euler(10f + Mathf.Sin(t * 1.7f) * 6f, Mathf.Sin(t) * 50f, 0f);
            transform.position = basePos + new Vector3(Mathf.Sin(t * 0.4f) * 3f, Mathf.Sin(t * 5f) * 0.05f, Mathf.Cos(t * 0.3f) * 3f);
        }
    }
}
