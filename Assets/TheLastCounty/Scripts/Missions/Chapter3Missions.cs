using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>Chapter 3 missions, interrogations, deductions, the siege waves and Brandt's escape (see Chapter3.cs).</summary>
    public partial class MissionManager
    {
        StorySpot truckSpot, backGateSpot;
        int siegeWave;
        GameObject chaseCar; int chaseIdx; float chaseHonkT;
        static readonly Vector2[] ChasePath =
        {
            new Vector2(856f, 18f), new Vector2(930f, 18f), new Vector2(962f, 16f), new Vector2(964f, -30f), new Vector2(975f, -62f),
            new Vector2(1000f, -76f), new Vector2(1036f, -128f), new Vector2(1046f, -146f), new Vector2(1047f, -151f),
        };

        Vector3 AshDoor => In(R.ashStation, 0f, -8.5f, WorldMap.AshStation + new Vector2(0f, -10f), 0.1f);
        Vector3 AshMarker(Transform t, Vector2 fb) => (t != null ? t.position : WorldMap.Ground(fb)) + Vector3.up * 3f;

        /// <summary>How strong the case against Voss is when Harper faces him (0..10).</summary>
        int CaseStrength()
        {
            int s = 0;
            foreach (var id in new[] { "voss_cargo", "voss_reed", "voss_blake" }) if (Cases.Contradicted(id)) s++;
            s += F("ledger_legal") ? 2 : F("ledger_illegal") ? 1 : 0;
            if (F("rosa_full")) s++;
            if (F("brandt_captured")) s++;
            if (F("mercer_turned")) s++;
            if (F("reed_freed")) s++;
            if (F("q17_followed")) s++;
            return s;
        }

        void BuildChapter3Missions()
        {
            if (!c3Ready) return;
            Vector3 town = WorldMap.Ground(WorldMap.AshTown);
            Vector3 bridge = WorldMap.Ground(WorldMap.Bridge);
            Vector3 depot = R.warehouse3 != null ? R.warehouse3.position : WorldMap.Ground(WorldMap.AshWarehouse3);
            Vector3 depotDoor = In(R.warehouse3, 7f, -11f, WorldMap.AshWarehouse3, 0.1f);
            Vector3 sawmill = R.sawmill != null ? R.sawmill.position : WorldMap.Ground(WorldMap.Sawmill);
            Vector3 hollow = WorldMap.Ground(WorldMap.HollowCreek);
            Vector3 estate = WorldMap.Ground(WorldMap.VossEstate);
            Vector3 mansion = R.vossMansion != null ? R.vossMansion.position : estate;
            Vector3 ashStation = R.ashStation != null ? R.ashStation.position : WorldMap.Ground(WorldMap.AshStation);
            Vector3 pass = WorldMap.Ground(WorldMap.CrowPass);

            // the box truck Q-17: sabotage it or plant a radio beacon (mission 5)
            Vector3 truck = R.smuggleTruck != Vector3.zero ? R.smuggleTruck : WorldMap.Ground(WorldMap.AshWarehouse3 + new Vector2(12f, 18f));
            truckSpot = StorySpot.Create(transform, truck + new Vector3(-1.6f, 1.0f, 2.6f), "Mexer no caminhão Q-17", 1.8f,
                () => F("c3s_deduced") && !F("q17_decided"), null);
            truckSpot.act = () => UIManager.I?.ShowDeduction(new[]
            {
                new Deduction
                {
                    title = "DECISÃO — O CAMINHÃO Q-17", caseId = "c3_route", anyAnswer = true,
                    question = "O que fazer com o Q-17 antes de ir a Hollow Creek?",
                    options = new[] { "Sabotar: cortar a mangueira do freio e esvaziar o tanque. Ele não sai mais daqui.",
                        "Esconder o rádio-farol do Ortega na carroceria e deixar o caminhão rodar. Vamos ver aonde ele vai depois." },
                    onChoice = i =>
                    {
                        GameEvents.SetFlag("q17_decided");
                        if (i == 0) { GameEvents.SetFlag("q17_sabotaged"); Cases.Note("c3_route", "O Q-17 foi sabotado no pátio: Voss perdeu o caminhão — e os reforços que ele traria."); }
                        else { GameEvents.SetFlag("q17_followed"); Cases.Note("c3_route", "Um rádio-farol foi escondido no Q-17. Ortega vai seguir o sinal até o comprador."); }
                    },
                },
            }, null);
            // the back gate of Voss's estate (mission 6, night entry)
            Vector3 bgate = R.vossBackGate != Vector3.zero ? R.vossBackGate : WorldMap.Ground(WorldMap.VossEstate + new Vector2(-34f, 26f));
            backGateSpot = StorySpot.Create(transform, bgate + Vector3.up * 1.2f, "Forçar o portão dos fundos", 2f,
                () => F("estate_illegal") && !F("c3e_backgate"), () =>
                {
                    GameEvents.SetFlag("c3e_backgate"); WorldBuilder.I?.OpenVossGate(false);
                    UIManager.I?.Thought("A fechadura enferrujada cede no terceiro tranco do pé de cabra. Silêncio. Ninguém ouviu... espero.", 5f);
                });

            // ---------------- c3_arrive: the town next door
            var m = new Mission
            {
                id = "c3_arrive", title = "A Cidade Vizinha",
                summary = "Capítulo 3 — Território de Ninguém. Um contador de Ashford, a cidade do outro lado do Passo do Corvo, ligou para a xerife Ruth. Depois, sumiu.",
                rewardText = "+12 munições, +1 kit médico",
                reward = () => Give(12, 1),
            };
            m.steps.Add(new MissionStep
            {
                text = "Fale com a xerife Ruth na delegacia de Blackwood",
                marker = () => SheriffMarker,
                enter = () => R.sheriff.SetLines(() => new[]
                {
                    L(Ruth, "Harper. Lembra do livro-caixa do Blake? O promotor achou uma coluna que a gente não viu. \"M.V. — capital — 40%\". Alguém financiava o Blake."),
                    L(Ruth, F("debts_returned") ? "E não, a cidade ainda não esqueceu que você devolveu as notas promissórias. Tem gente pagando o seu café no Cervo Negro até hoje."
                        : "As notas promissórias estão com o promotor. Vai levar um ano, mas vai ser do jeito certo."),
                    L(Ruth, "Anteontem um homem me ligou de Ashford, do outro lado do Passo do Corvo. Thomas Reed, contador da Voss Transportes. Disse que sabia quem era o \"M.V.\"."),
                    L(Ruth, "Marcou de vir aqui na sexta. Não veio. A mulher dele diz que ele não voltou pra casa desde quinta."),
                    L(H, "E a polícia de Ashford?"),
                    L(Ruth, "O chefe Mercer diz que é \"assunto de família\". Mercer e eu não somos amigos, Harper. Ashford não é minha jurisdição... mas um investigador do estado vai aonde quiser."),
                    L(Ruth, "O estado liberou a barreira das obras da Rota 9 no passo. Atravesse a ponte do rio Ash. E procure a Grace Okafor, da promotoria: é a única pessoa lá em quem eu confio."),
                    L(Ruth, F("bud_selfdefense") ? "Ah, e o Bud mandou dizer: cuidado com estrada de serra à noite. Ele agora fala com todo mundo." : "Leve o rádio. Lá do outro lado do passo, você está sozinho."),
                }, () =>
                {
                    if (F("c3_brief")) return;
                    GameEvents.SetFlag("c3_brief");
                    Cases.Open("c3_reed");
                    Cases.Note("c3_reed", "Reed ligou para Ruth dizendo que sabia quem era o \"M.V.\" do livro-caixa de Vernon Blake. Sumiu na quinta à noite.");
                    PlaceChapter3Cast();
                }),
                done = () => F("c3_brief"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Siga pela Rota 9 a leste: Passo do Corvo, ponte do rio Ash e Ashford",
                marker = () => P != null && P.transform.position.x < WorldMap.Bridge.x - 6f ? bridge + Vector3.up * 4f : town + Vector3.up * 4f,
                checkpoint = StationDoor, checkpointYaw = StationYaw + 180f,
                enter = () => { GameEvents.SetFlag("c3_brief"); PlaceChapter3Cast(); },
                done = () => Near(town, 75f),
            });
            m.steps.Add(new MissionStep
            {
                text = "Apresente-se ao chefe Dale Mercer na delegacia de Ashford",
                marker = () => Above(mercerNpc),
                checkpoint = WorldMap.Ground(WorldMap.Bridge + new Vector2(24f, -2f)), checkpointYaw = 90f,
                enter = () => mercerNpc.SetLines(() => new[]
                {
                    L(Mercer, "Você deve ser o investigador da Ruth Calloway. Ela ligou. Duas vezes."),
                    L(H, "Harper, polícia estadual. Thomas Reed está desaparecido há quatro dias."),
                    L(Mercer, "Thomas Reed é um homem adulto com uma esposa que fala demais. Homem some, às vezes. Volta com o rabo entre as pernas."),
                    L(Mercer, "Ashford tem polícia, investigador. A minha. Fique à vontade para tomar um café no Sal... e depois volte pra Blackwood."),
                }, () => { if (!F("c3_mercer_met")) { GameEvents.SetFlag("c3_mercer_met"); Cases.Hear("mercer_first", "c3_reed", Mercer, "Reed \"é adulto e some às vezes\". Não abriu investigação."); } }),
                done = () => F("c3_mercer_met") && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Encontre Grace Okafor, da promotoria, no Copper Kettle",
                marker = () => Above(okaforNpc),
                enter = () => okaforNpc.SetLines(() => new[]
                {
                    L(Okafor, "Harper? A Ruth disse que você ia aparecer com cara de quem não dormiu. Sente. Grace Okafor, promotoria do condado."),
                    L(Okafor, "Há um ano eu tento abrir um processo contra Malcolm Voss. Transportadora, armazéns, metade dos empregos da cidade. Doa para a igreja, paga a festa do 4 de Julho."),
                    L(Okafor, "E toda vez que eu chego perto, a testemunha muda de ideia, o documento some ou o chefe Mercer \"não encontra irregularidade\"."),
                    L(Okafor, "Thomas Reed era o contador do Voss. Se ele achou alguma coisa nos livros... comece pela esposa, Ellen. Rua Elm, casa azul do lado leste."),
                    L(H, "E você? Por que confia em mim?"),
                    L(Okafor, "Porque você é de fora, Harper. Aqui, todo mundo deve alguma coisa a alguém."),
                }, () => GameEvents.SetFlag("c3_okafor_met")),
                done = () => F("c3_okafor_met") && !DialogueBusy,
            });
            missions.Add(m);

            // ---------------- c3_reed: the missing man
            m = new Mission
            {
                id = "c3_reed", title = "O Homem Desaparecido",
                summary = "Thomas Reed, contador da Voss Transportes, saiu de casa na quinta à noite e não voltou. A polícia de Ashford não procura.",
                rewardText = "+15 munições, +1 kit médico, chave do Depósito 3",
                reward = () => Give(15, 1),
            };
            m.steps.Add(new MissionStep
            {
                text = "Fale com Ellen Reed na Rua Elm",
                marker = () => Above(ellenNpc),
                checkpoint = AshDoor, checkpointYaw = AshStationYaw,
                enter = () => ellenNpc.SetLines(() => new[]
                {
                    L(Ellen, "O senhor é da polícia do estado? Graças a Deus. O Mercer nem entrou em casa."),
                    L(Ellen, "Quinta-feira, oito da noite. O Thomas jantou calado, pegou a câmera e disse que ia \"conferir uma coisa no depósito\". Que voltava antes da meia-noite."),
                    L(Ellen, "Ele andava estranho há um mês. Trancava o escritório, trazia papel da firma pra casa. Disse que tinha um \"buraco\" nos fretes do Sr. Voss."),
                    L(Ellen, "Sexta de manhã, alguém tinha revirado o escritório dele. A porta dos fundos estava aberta. Eu não mexi em nada... o senhor pode olhar."),
                    L(H, "Como são os óculos dele?"),
                    L(Ellen, "Aro de tartaruga, bem grosso. Ele não enxerga um palmo sem eles."),
                }, () =>
                {
                    if (F("c3r_started")) return;
                    GameEvents.SetFlag("c3r_started");
                    Cases.Collect("r_ellen");
                    Cases.Hear("ellen_night", "c3_reed", Ellen, "Thomas saiu na quinta às 20h com a câmera para \"conferir uma coisa no depósito\". Usava óculos de aro de tartaruga.");
                }),
                done = () => F("c3r_started"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Examine o escritório de Thomas Reed",
                progress = () => "(" + CountEv("r_study", "r_photos", "r_pad") + "/3)",
                marker = () => First3("r_study", "r_photos", "r_pad"),
                enter = () => ellenNpc.SetLines(() => new[] { L(Ellen, "O escritório é ali, no fundo. Se precisar de qualquer coisa, eu estou aqui. Não consigo sair de casa.") }),
                done = () => CountEv("r_study", "r_photos", "r_pad") >= 3,
            });
            m.steps.Add(new MissionStep
            {
                text = "Refaça o caminho do Reed: Sal no Copper Kettle e o carro dele na Oficina do Gus",
                progress = () => "(" + CountEv("r_sal", "r_car") + "/2)",
                marker = () => !Cases.Has("r_sal") ? Above(salNpc) : !F("c3r_gus") ? Above(gusNpc) : Spot3("r_car"),
                enter = () => UIManager.I?.Thought("Depósito 3, onze da noite, caminhão Q-17. E fotos. Alguém em Ashford deve ter visto o Reed na quinta — o café do Sal fica no caminho da ferrovia."),
                done = () => CountEv("r_sal", "r_car") >= 2,
            });
            m.steps.Add(new MissionStep
            {
                text = "Confira o quadro de ponto no escritório do pátio industrial",
                marker = () => Spot3("r_timecard") ?? (Vector3?)(WorldMap.Ground(new Vector2(1012f, -82f)) + Vector3.up * 3f),
                enter = () => UIManager.I?.Thought("O Doyle, encarregado do pátio, foi o último a ser visto com o Reed. E o Mercer mandou rebocar o carro antes de alguém dar falta dele."),
                done = () => Cases.Has("r_timecard"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Interrogue Frank Doyle no pátio e exponha as mentiras",
                progress = () => "(" + ((Cases.Contradicted("doyle_reed") ? 1 : 0) + (Cases.Contradicted("doyle_home") ? 1 : 0)) + "/2" + (Cases.Contradicted("doyle_reed") && Cases.Contradicted("doyle_home") ? " — encerre a conversa)" : ")"),
                marker = () => Above(doyleNpc),
                checkpoint = WorldMap.Ground(new Vector2(1000f, -70f)), checkpointYaw = 160f,
                enter = () =>
                {
                    doyleNpc.baseMood = Mood.Doubt; doyleNpc.baseMoodAmount = 0.4f;
                    var it = DoyleInterrogation();
                    doyleNpc.SetLines(() => new[] { L(Doyle, F("doyle_confessed") ? "Eu já falei tudo. Agora me deixa trabalhar antes que alguém veja a gente." : "Polícia do estado no meu pátio. Que honra.") },
                        () => { if (!F("doyle_confessed")) UIManager.I?.ShowInterrogation(it); });
                },
                done = () => F("doyle_confessed") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Leve as suas conclusões a Grace Okafor",
                marker = () => Above(okaforNpc),
                enter = () => okaforNpc.SetLines(() => new[] { L(Okafor, "O Doyle abriu a boca? Então me conta do começo. E sem palpite: o juiz Pike come palpite no café da manhã.") }, () =>
                {
                    if (F("c3r_deduced")) return;
                    UIManager.I?.ShowDeduction(ReedDeduction(), () =>
                    {
                        GameEvents.SetFlag("c3r_deduced");
                        GameEvents.SetFlag("voss_at_diner");
                        PlaceChapter3Cast();
                        UIManager.I?.ShowDialogue(new[]
                        {
                            L(Okafor, "Depósito 3, sangue que ninguém viu e um chefe de polícia que reboca carro de desaparecido às seis da manhã."),
                            L(Okafor, "Não olha agora. Quem acabou de entrar é o próprio Malcolm Voss. Ele nunca vem aqui a essa hora."),
                        }, null);
                    });
                }),
                done = () => F("c3r_deduced") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Malcolm Voss quer falar com você no Copper Kettle",
                marker = () => Above(vossNpc),
                enter = () =>
                {
                    GameEvents.SetFlag("voss_at_diner");
                    PlaceChapter3Cast();
                    vossNpc.SetLines(() => new[]
                    {
                        L(Voss, "Investigador Harper. Malcolm Voss. Ouvi falar muito de você... Blackwood deve muito ao senhor. O Lyle, o Blake. Gente ruim."),
                        L(Voss, "Fiquei sabendo que está procurando o Thomas. Eu também. O Thomas é como um filho para mim."),
                        L(Voss, "Infelizmente, tenho motivos para crer que ele desviou dinheiro da empresa. Quarenta mil dólares. Achou que eu não ia perceber... e fugiu."),
                        L(Voss, "Não prestei queixa por causa da Ellen. Uma boa moça. Se precisar de qualquer coisa — um carro, um escritório, uma palavra com o juiz — é só pedir."),
                        L(H, "Vou lembrar disso, Sr. Voss."),
                        L(Voss, "Lembre. Ashford é uma cidade pequena. A gente cuida uns dos outros."),
                    }, () =>
                    {
                        if (F("voss_met")) return;
                        GameEvents.SetFlag("voss_met");
                        Cases.Open("c3_voss");
                        Cases.Hear("voss_reed", "c3_voss", Voss, "Thomas Reed desviou 40 mil dólares da empresa e fugiu.");
                        Cases.Solve("c3_reed", "Thomas Reed descobriu viagens fantasmas do caminhão Q-17 e foi ao Depósito 3 na quinta à noite, levado por Frank Doyle. Os homens de Karl Brandt o pegaram lá. O chefe Mercer mandou sumir com o carro.");
                        Reputation.Change(1, "Ashford comenta a sua chegada");
                    });
                },
                done = () => F("voss_met") && !DialogueBusy,
            });
            missions.Add(m);

            // ---------------- c3_depot: blood in the warehouse
            m = new Mission
            {
                id = "c3_depot", title = "Sangue no Armazém",
                summary = "O Depósito 3 da Voss Transportes, onde Thomas Reed foi visto pela última vez. Os homens de Brandt vigiam o pátio dia e noite.",
                rewardText = "+20 munições",
                reward = () => Give(20, 0),
            };
            m.steps.Add(new MissionStep
            {
                text = "Entre no Depósito 3 — de noite há menos vigias; quem não vê você não atira",
                marker = () => depotDoor + Vector3.up * 2f,
                checkpoint = WorldMap.Ground(new Vector2(1000f, -68f)), checkpointYaw = 180f,
                enter = () =>
                {
                    if (doyleNpc != null) doyleNpc.SetLines(() => new[] { L(Doyle, "A chave abre o portão de carga. A porta lateral fica aberta pra ronda. Não diz pra ninguém que fui eu.") });
                    bool night = DayNight.I != null && DayNight.I.IsNight;
                    Vector2 c = WorldMap.AshWarehouse3;
                    Tac(EnemyType.Guard, c + new Vector2(14f, -14f), "c3_depot", false, c, 30f, 10f);
                    Tac(EnemyType.Thug, c + new Vector2(-14f, -12f), "c3_depot", false, c, 30f, 12f);
                    if (!night)
                    {
                        Tac(EnemyType.Gunman, c + new Vector2(0f, 16f), "c3_depot", false, c, 30f, 10f);
                        Tac(EnemyType.Thug, c + new Vector2(16f, 10f), "c3_depot", false, c, 30f, 6f);
                    }
                    UIManager.I?.Thought(night ? "Dois vigias, lanternas e sono. Se eu for pela sombra da cerca, ninguém precisa se machucar."
                        : "De dia o pátio tem quatro homens armados. À noite seriam dois. Esperar escurecer, ou entrar agora?", 6f);
                },
                done = () => Ext.FlatDistance(P.transform.position, depot) < 11f,
            });
            m.steps.Add(new MissionStep
            {
                text = "Examine o Depósito 3",
                progress = () => "(" + CountEv("w_blood", "w_glasses", "w_crates", "w_tracks", "w_logbook") + "/5)",
                marker = () => First3("w_blood", "w_glasses", "w_crates", "w_tracks", "w_logbook"),
                enter = () =>
                {
                    if (!F("c3d_inside")) { GameEvents.SetFlag("c3d_inside"); Cases.Open("c3_depot"); }
                    UIManager.I?.Thought("Cheiro de água sanitária. Alguém lavou este chão com muita pressa.");
                },
                done = () => CountEv("w_blood", "w_glasses", "w_crates", "w_tracks", "w_logbook") >= 5,
            });
            m.steps.Add(new MissionStep
            {
                text = "Descubra quem é \"R.D.\" e interrogue essa pessoa",
                progress = () => "(" + ((Cases.Contradicted("rosa_night") ? 1 : 0) + (Cases.Contradicted("rosa_cargo") ? 1 : 0)) + "/2)",
                marker = () => Above(rosaNpc),
                checkpoint = depotDoor, checkpointYaw = 0f,
                enter = () =>
                {
                    UIManager.I?.Thought("\"R.D.\" assina a saída do Q-17 de madrugada. O Ortega deve saber quem é — ou qualquer um na rua principal.", 5f);
                    ortegaNpc.SetLines(() => new[] { L(Ortega, "R.D.? Só pode ser a Rosa Delgado. De dia ela cuida da Lavanderia Estrela Azul. De noite faz o portão do pátio pra pagar o tratamento da mãe."),
                        L(Ortega, "Boa moça. Só que morre de medo do Brandt.") });
                    var it = RosaInterrogation();
                    rosaNpc.SetLines(() => new[] { L(Rosa, F("rosa_cracked") ? "Aqui não. Eles vigiam a lavanderia." : "Lavagem, secagem e passadoria. A máquina 3 está quebrada.") },
                        () => { if (!F("rosa_cracked")) UIManager.I?.ShowInterrogation(it); });
                },
                done = () => F("rosa_cracked") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Discuta o que você achou com Grace Okafor",
                marker = () => Above(okaforNpc),
                enter = () =>
                {
                    ortegaNpc.SetLines(() => new[] { L(Ortega, "O chefe saiu cedo. Disse que ia pescar. O chefe odeia pescar.") });
                    okaforNpc.SetLines(() => new[] { L(Okafor, "Você entrou no Depósito 3. Eu não quero saber como. Me diga o que viu.") }, () =>
                    {
                        if (F("c3d_deduced")) return;
                        UIManager.I?.ShowDeduction(DepotDeduction(), () =>
                        {
                            GameEvents.SetFlag("c3d_deduced");
                            Cases.Solve("c3_depot", "Thomas Reed foi espancado no Depósito 3 na quinta à noite e levado no caminhão Q-17. Sob os sacos de semente, a Voss Transportes leva fuzis sem número de série para um comprador na capital.");
                            UIManager.I?.ShowDialogue(new[]
                            {
                                L(Okafor, "Fuzis. Debaixo de semente de milho. Um ano eu procurei isso, Harper."),
                                L(Okafor, "A Rosa é a única testemunha que viu o Reed ser levado. E o Voss já sabe que você esteve na lavanderia. Ela não passa desta noite sozinha."),
                            }, null);
                        });
                    });
                },
                done = () => F("c3d_deduced") && !InquiryBusy && !DialogueBusy,
            });
            missions.Add(m);

            // ---------------- c3_witness: the protected witness
            m = new Mission
            {
                id = "c3_witness", title = "Testemunha Protegida",
                summary = "Rosa Delgado viu Thomas Reed ser arrastado para o Q-17. Os homens de Brandt sabem disso. Mantenha-a viva até ela falar.",
                rewardText = "+18 munições, +1 kit médico",
                reward = () => Give(18, 1),
            };
            m.steps.Add(new MissionStep
            {
                text = "Decida com Rosa Delgado onde ela vai ficar protegida",
                marker = () => Above(rosaNpc),
                checkpoint = AshDoor, checkpointYaw = AshStationYaw,
                enter = () =>
                {
                    GameEvents.SetFlag("c3w_started");
                    rosaNpc.SetLines(() => new[]
                    {
                        L(Rosa, "O Brandt passou aqui faz uma hora. Ficou olhando as máquinas girarem. Não disse nada. Não precisou."),
                        L(H, "Você não vai ficar sozinha, Rosa. Mas preciso que confie em mim para onde vamos."),
                        L(Rosa, "Na delegacia daqui o Mercer manda. Em Blackwood eu não conheço ninguém... mas o Ortega disse que a xerife de lá é dura na queda."),
                    }, () =>
                    {
                        if (F("c3w_decided")) return;
                        UIManager.I?.ShowDeduction(new[]
                        {
                            new Deduction
                            {
                                title = "DECISÃO — ROSA DELGADO", caseId = "c3_depot", anyAnswer = true,
                                question = "Onde Rosa fica até depor?",
                                options = new[] { "Na delegacia de Ashford, com o Ortega — você a leva a pé agora mesmo.", "Em Blackwood, com a xerife Ruth — o Ortega a leva de viatura pelo Passo do Corvo." },
                                onChoice = i =>
                                {
                                    GameEvents.SetFlag("c3w_decided");
                                    if (i == 0) { GameEvents.SetFlag("rosa_ashford"); GameEvents.SetFlag("rosa_escort"); }
                                    else GameEvents.SetFlag("rosa_blackwood");
                                },
                            },
                        }, null);
                    });
                },
                done = () => F("c3w_decided") && !InquiryBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Leve Rosa em segurança (a pé até a delegacia de Ashford, ou acompanhe a viatura do Ortega)",
                marker = () => F("rosa_ashford") ? ashStation + Vector3.up * 4f : pass + Vector3.up * 4f,
                enter = () =>
                {
                    if (F("rosa_ashford"))
                    {
                        GameEvents.SetFlag("rosa_escort");
                        rosaNpc.SetLines(() => new[] { L(Rosa, "Estou logo atrás de você. Não anda rápido demais.") });
                        UIManager.I?.Thought("Duzentos metros até a delegacia. Rua principal, janelas, telhados. Fique perto dela.", 5f);
                    }
                    else
                    {
                        rosaNpc.gameObject.SetActive(false);
                        UIManager.I?.Thought("O Ortega saiu com a Rosa pela Rota 9. Eu vou atrás — o passo é o único caminho para Blackwood.", 5f);
                    }
                },
                done = () =>
                {
                    if (F("rosa_blackwood")) return Near(pass, 120f) || F("c3w_ambush");
                    bool there = Ext.FlatDistance(rosaNpc.transform.position, ashStation) < 14f && Near(ashStation, 16f);
                    if (there) GameEvents.SetFlag("rosa_at_station");
                    return there || F("rosa_at_station");
                },
            });
            m.steps.Add(new MissionStep
            {
                text = "Emboscada! Proteja Rosa Delgado",
                progress = () => Alive("c3_amb") > 0 ? "(restantes: " + Alive("c3_amb") + ")" : "",
                marker = () => NearestInGroup("c3_amb") ?? Above(rosaNpc),
                enter = () =>
                {
                    GameEvents.SetFlag("c3w_ambush");
                    if (F("rosa_ashford")) GameEvents.SetFlag("rosa_at_station");
                    rosaNpc.gameObject.SetActive(true);
                    PlaceChapter3Cast();
                    if (F("rosa_ashford"))
                    {
                        mercerNpc.gameObject.SetActive(false);
                        UIManager.I?.Thought("A delegacia está vazia. O Mercer saiu... e mandou o Ortega para a rodovia. Carros parando na rua. Abaixa, Rosa!", 5f);
                        Vector2 s = WorldMap.AshStation;
                        Tac(EnemyType.Gunman, s + new Vector2(18f, -22f), "c3_amb", true);
                        Tac(EnemyType.Thug, s + new Vector2(-14f, -20f), "c3_amb", true);
                        Tac(EnemyType.Gunman, s + new Vector2(6f, -26f), "c3_amb", true);
                        Tac(EnemyType.Guard, s + new Vector2(26f, -18f), "c3_amb", true);
                    }
                    else
                    {
                        UIManager.I?.Thought("A viatura do Ortega atravessada na pista, vidro estourado. Ele e a Rosa estão atrás do carro. Três... quatro atiradores nas pedras.", 5f);
                        Vector2 p = WorldMap.CrowPass;
                        Tac(EnemyType.Gunman, p + new Vector2(18f, 16f), "c3_amb", true);
                        Tac(EnemyType.Gunman, p + new Vector2(24f, -12f), "c3_amb", true);
                        Tac(EnemyType.Thug, p + new Vector2(10f, 22f), "c3_amb", true);
                        Tac(EnemyType.Guard, p + new Vector2(34f, 4f), "c3_amb", true);
                    }
                },
                done = () => Alive("c3_amb") == 0 && Near(rosaNpc.transform.position, 70f),
            });
            m.steps.Add(new MissionStep
            {
                text = "Tome o depoimento de Rosa Delgado",
                marker = () => Above(rosaNpc),
                enter = () =>
                {
                    GameEvents.SetFlag("c3w_safe");
                    GameEvents.SetFlag("rosa_at_station");
                    mercerNpc.gameObject.SetActive(true);
                    PlaceChapter3Cast();
                    if (F("rosa_blackwood")) R.sheriff.SetLines(() => new[] { L(Ruth, "A moça está segura aqui, Harper. Ninguém entra na minha delegacia sem bater.") });
                    rosaNpc.SetLines(() => new[]
                    {
                        L(Rosa, "Eles... eles iam me matar. Na frente de todo mundo."),
                        L(H, "Ninguém vai encostar em você. Mas agora eu preciso saber tudo da quinta-feira."),
                    }, () =>
                    {
                        if (F("c3w_statement")) return;
                        UIManager.I?.ShowDeduction(new[]
                        {
                            new Deduction
                            {
                                title = "DECISÃO — O DEPOIMENTO", caseId = "c3_depot", anyAnswer = true,
                                question = "Rosa está em choque. Como conduzir o depoimento?",
                                options = new[] { "Com calma: um café, tempo, e deixar ela contar do jeito dela.", "Sob pressão: ela assinou as saídas do Q-17 por um ano. Lembrar que pode ser cúmplice." },
                                onChoice = i =>
                                {
                                    GameEvents.SetFlag("c3w_statement");
                                    if (i == 0) { GameEvents.SetFlag("rosa_full"); Reputation.Change(2, "você tratou a testemunha com respeito"); }
                                    else { GameEvents.SetFlag("rosa_pressed"); Reputation.Change(-2, "Ashford comenta como você pressionou a Rosa"); }
                                },
                            },
                        }, () => UIManager.I?.ShowDialogue(F("rosa_full") ? new[]
                        {
                            L(Rosa, "Quinta, umas onze e meia. O Reed entrou pela porta lateral com o Doyle. O Brandt já estava lá dentro, com dois homens."),
                            L(Rosa, "Gritaram. O Reed caiu. O Brandt mandou o Doyle embora. Depois carregaram o Reed para o Q-17, enrolado numa lona. Ele ainda se mexia."),
                            L(Rosa, "O Q-17 sempre vai para o sul. Hollow Creek. O sítio do velho Abner, que morreu faz seis anos. E depois para a capital."),
                            L(Rosa, "E o Reed falava de um \"segundo livro\". Que o Sr. Voss guarda em casa. Eu assino a saída do caminhão faz um ano, investigador. Eu juro que não sabia das armas."),
                        } : new[]
                        {
                            L(Rosa, "Tá bom! Tá bom... O Brandt e dois homens pegaram o Reed no depósito. Bateram nele. Puseram no Q-17."),
                            L(Rosa, "Eu só assino o papel do portão! Não sei pra onde vai, não sei de arma nenhuma. Me deixa em paz."),
                        }, () =>
                        {
                            Cases.Collect("w_rosa");
                            Cases.Hear("rosa_statement", "c3_depot", Rosa, F("rosa_full") ? "Brandt e dois homens espancaram Reed no Depósito 3 e o levaram no Q-17 para Hollow Creek. Reed falava de um \"segundo livro\" na casa de Voss."
                                : "Brandt e dois homens espancaram Reed no Depósito 3 e o puseram no Q-17.");
                            GameEvents.SetFlag("c3w_done");
                        }));
                    });
                },
                done = () => F("c3w_done") && !InquiryBusy && !DialogueBusy,
            });
            missions.Add(m);

            // ---------------- c3_smuggle: the smuggling line
            m = new Mission
            {
                id = "c3_smuggle", title = "Linha de Contrabando",
                summary = "Para onde vai o Q-17 depois que sai do Depósito 3? Descubra a rota — e onde Thomas Reed está preso.",
                rewardText = "+20 munições, +1 kit médico",
                reward = () => { Give(20, 1); Reputation.Change(4, "você trouxe Thomas Reed de volta"); },
            };
            m.steps.Add(new MissionStep
            {
                text = "Reconstrua a rota do Q-17: Posto Ashford, Oficina do Gus e Ashford Agro",
                progress = () => "(" + CountEv("s_service", "s_receipts", "s_map") + "/3)",
                marker = () => First3("s_service", "s_receipts", "s_map"),
                checkpoint = AshDoor, checkpointYaw = AshStationYaw,
                enter = () =>
                {
                    if (!F("c3s_started")) { GameEvents.SetFlag("c3s_started"); Cases.Open("c3_route"); }
                    if (F("nina_photos")) Cases.Collect("s_photo");
                    UIManager.I?.Thought(F("rosa_full") ? "A Rosa falou em Hollow Creek. Mas juiz nenhum assina com a palavra de uma testemunha só: preciso do caminho do caminhão no papel."
                        : "Um caminhão que roda quarenta vezes e aparece doze. Ele abastece, suja, quebra. Alguém em Ashford viu para onde ele vai.", 6f);
                },
                done = () => CountEv("s_service", "s_receipts", "s_map") >= 3,
            });
            m.steps.Add(new MissionStep
            {
                text = "Siga a estrada da serraria e vasculhe a serraria abandonada",
                progress = () => Alive("c3_saw") > 0 ? "(vigias: " + Alive("c3_saw") + ")" : "",
                marker = () => Spot3("s_sawmill") ?? sawmill + Vector3.up * 3f,
                enter = () =>
                {
                    GameEvents.SetFlag("c3s_sawmill");
                    Vector2 s = WorldMap.Sawmill;
                    Tac(EnemyType.Thug, s + new Vector2(8f, -10f), "c3_saw", false, s, 22f, 6f);
                    Tac(EnemyType.Gunman, s + new Vector2(-10f, 6f), "c3_saw", false, s, 22f, 6f);
                },
                done = () => Cases.Has("s_sawmill"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Leve a rota do Q-17 a Grace Okafor e deduza o destino do caminhão",
                marker = () => Above(okaforNpc),
                enter = () => okaforNpc.SetLines(() => new[] { L(Okafor, "Posto, oficina, pedidos de semente e um posto de vigia na serraria. Para onde vai esse caminhão, Harper?") }, () =>
                {
                    if (F("c3s_deduced")) return;
                    UIManager.I?.ShowDeduction(RouteDeduction(), () =>
                    {
                        GameEvents.SetFlag("c3s_deduced");
                        UIManager.I?.ShowDialogue(new[]
                        {
                            L(Okafor, "Hollow Creek. Se o Reed ainda está vivo, está lá."),
                            L(Okafor, "E o Q-17 está no pátio do Depósito 3, de motor frio. Se você quiser fazer alguma coisa com ele, a hora é agora."),
                        }, null);
                    });
                }),
                done = () => F("c3s_deduced") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Antes de Hollow Creek: sabote o Q-17 ou esconda um rádio-farol nele (pátio do Depósito 3)",
                marker = () => truckSpot != null && truckSpot.CanInteract ? truckSpot.transform.position + Vector3.up * 1.5f : (Vector3?)null,
                done = () => F("q17_decided") && !InquiryBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Entre em Hollow Creek e liberte Thomas Reed",
                progress = () => Alive("c3_hc") > 0 ? "(guardas: " + Alive("c3_hc") + ")" : "",
                marker = () => Above(reedNpc) ?? hollow + Vector3.up * 3f,
                checkpoint = WorldMap.Ground(new Vector2(1060f, -176f)), checkpointYaw = 150f,
                enter = () =>
                {
                    GameEvents.SetFlag("c3hc_started");
                    PlaceChapter3Cast();
                    Vector2 h = WorldMap.HollowCreek;
                    Tac(EnemyType.Guard, h + new Vector2(14f, -22f), "c3_hc", false, h, 32f, 8f);
                    Tac(EnemyType.Guard, h + new Vector2(-10f, 16f), "c3_hc", false, h, 32f, 8f);
                    Tac(EnemyType.Thug, h + new Vector2(-18f, -6f), "c3_hc", false, h, 32f, 10f);
                    Tac(EnemyType.Gunman, h + new Vector2(22f, 4f), "c3_hc", false, h, 32f, 6f);
                    reedNpc.SetLines(() => new[]
                    {
                        L(Reed, "Quem...? Polícia? Você não é do Mercer... Ai, graças a Deus. As cordas, rápido."),
                        L(H, "Thomas Reed? Sua mulher está esperando você. Consegue andar?"),
                        L(Reed, "Consigo. Consigo. Escuta, antes que eles voltem: o Brandt me trouxe pra cá na quinta, no Q-17. O Mercer veio aqui duas vezes ver se eu ainda estava vivo."),
                        L(Reed, "Eu achei as viagens fantasmas nos fretes. O Voss tem um segundo livro-caixa, o verdadeiro, no cofre do escritório da casa dele."),
                        L(Reed, "A combinação... ele vive dizendo que é \"onde ele mais se orgulha\". A placa da fundação, no escritório da cidade. A data do avô."),
                        L(Reed, "E o \"M.V.\" do livro do Blake... sou eu que fazia as transferências. Malcolm Voss financiava o Vernon Blake."),
                    }, () =>
                    {
                        if (F("reed_freed")) return;
                        GameEvents.SetFlag("reed_freed");
                        Cases.Collect("r_testimony");
                        Cases.Hear("reed_testimony", "c3_voss", Reed, "Brandt o levou para Hollow Creek no Q-17; Mercer o visitou duas vezes. Voss guarda o livro-caixa verdadeiro no cofre de casa e financiava Vernon Blake.");
                        UIManager.I?.Thought("O Ortega vem buscar o Reed pela estrada de baixo. Eu fico de olho até eles saírem.", 5f);
                        PlaceChapter3Cast();
                    });
                },
                done = () => F("reed_freed") && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Volte à Rua Elm: os Reed querem falar com você",
                marker = () => Above(ellenNpc),
                enter = () =>
                {
                    PlaceChapter3Cast();
                    ellenNpc.SetLines(() => new[]
                    {
                        L(Ellen, "Ele está vivo. Está vivo! Eu não sei como agradecer, investigador..."),
                        L(Reed, "Eu sei. Você precisa do livro, Harper. Sem o livro, o Voss compra advogado, juiz, jornal. Com o livro, ninguém compra mais nada."),
                    }, () => GameEvents.SetFlag("c3s_reunion"));
                    reedNpc.SetLines(() => new[] { L(Reed, "Dezenove, cinco, cinquenta e oito. Mas olhe a placa com os seus olhos — não confie na minha cabeça, levei muita pancada.") });
                },
                done = () => F("c3s_reunion") && !DialogueBusy,
            });
            missions.Add(m);

            // ---------------- c3_estate: Voss's house
            m = new Mission
            {
                id = "c3_estate", title = "A Casa de Voss",
                summary = "O livro-caixa verdadeiro de Malcolm Voss está no cofre da casa no morro. Consiga-o sem pôr o caso a perder.",
                rewardText = "+20 munições, +1 kit médico",
                reward = () => Give(20, 1),
            };
            m.steps.Add(new MissionStep
            {
                text = "Examine a placa de fundação no escritório da Voss Transportes",
                marker = () => Spot3("v_plaque"),
                checkpoint = AshDoor, checkpointYaw = AshStationYaw,
                enter = () => vossNpc.SetLines(() => new[] { L(Voss, "Investigador. Soube que o Thomas apareceu. Que alívio. A Ellen deve estar radiante."),
                    L(Voss, "Fique à vontade. Essa placa é do meu avô. Cinquenta anos de trabalho honesto, Harper. Não se constrói isso da noite para o dia.") }),
                done = () => Cases.Has("v_plaque"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Confronte o chefe Dale Mercer",
                progress = () => "(" + ((Cases.Contradicted("mercer_car") ? 1 : 0) + (Cases.Contradicted("mercer_hollow") ? 1 : 0)) + "/2" + (Cases.Contradicted("mercer_car") && Cases.Contradicted("mercer_hollow") ? " — encerre a conversa)" : ")"),
                marker = () => Above(mercerNpc),
                enter = () =>
                {
                    var it = MercerInterrogation();
                    mercerNpc.SetLines(() => new[] { L(Mercer, F("mercer_cracked") ? "Faça o que tiver que fazer, Harper." : "Harper. Já falei pra voltar pra Blackwood.") },
                        () => { if (!F("mercer_cracked")) UIManager.I?.ShowInterrogation(it); else if (!F("mercer_decided")) MercerDecision(); });
                },
                done = () => F("mercer_decided") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Combine com Grace Okafor como entrar na casa de Voss",
                marker = () => Above(okaforNpc),
                enter = () => okaforNpc.SetLines(() => new[]
                {
                    L(Okafor, "O livro está no cofre de um homem que almoça com o juiz todo domingo. Temos duas saídas, Harper."),
                    L(Okafor, "Pedimos o mandado ao Pike. É lento, o Pike é desconfiado, e o Voss vai saber até o fim do dia. Mas o que acharmos vale no tribunal."),
                    L(Okafor, "Ou você entra à noite pelo portão dos fundos, que dá pro mato. Rápido, sem aviso... e o advogado do Voss vai dizer que a prova foi roubada. Pode até colar."),
                }, () =>
                {
                    if (F("estate_decided")) return;
                    UIManager.I?.ShowDeduction(new[]
                    {
                        new Deduction
                        {
                            title = "DECISÃO — A CASA DE VOSS", caseId = "c3_voss", anyAnswer = true,
                            question = "Como entrar na casa de Malcolm Voss?",
                            options = new[] { "Do jeito certo: convencer o juiz Pike a assinar um mandado de busca.", "Do jeito rápido: entrar à noite pelo portão dos fundos, sem mandado." },
                            onChoice = i => { GameEvents.SetFlag("estate_decided"); GameEvents.SetFlag(i == 0 ? "estate_legal" : "estate_illegal"); },
                        },
                    }, null);
                }),
                done = () => F("estate_decided") && !InquiryBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Peça o mandado ao juiz Harlan Pike no Fórum (se escolheu o caminho legal)",
                marker = () => F("estate_legal") ? Above(pikeNpc) : null,
                enter = () =>
                {
                    if (!F("estate_legal")) return;
                    pikeNpc.SetLines(() => new[]
                    {
                        L(Pike, "Harper. Eu assinei o mandado contra o Vernon Blake por causa de você. Agora quer a casa do Malcolm Voss."),
                        L(Pike, "Malcolm Voss pagou o telhado deste fórum. Se eu assinar isso e você voltar de mãos vazias, nós dois estamos acabados. Convença-me."),
                    }, () =>
                    {
                        if (F("c3_estate_warrant")) return;
                        UIManager.I?.ShowDeduction(PikeDeduction(), () =>
                        {
                            GameEvents.SetFlag("c3_estate_warrant");
                            WorldBuilder.I?.OpenVossGate(true);
                            PlaceChapter3Cast();
                            UIManager.I?.ShowDialogue(new[] { L(Pike, "Mandado de busca. Casa e escritório. O cofre está incluído."), L(Pike, "E Harper: tudo pela porta da frente. Se eu souber de uma janela quebrada, eu mesmo rasgo isto.") }, null);
                        });
                    });
                },
                done = () => F("estate_illegal") || (F("c3_estate_warrant") && !InquiryBusy && !DialogueBusy),
            });
            m.steps.Add(new MissionStep
            {
                text = "Entre na casa de Voss (pelo portão principal com o mandado, ou à noite pelos fundos)",
                progress = () => Alive("c3_estate") > 0 ? "(seguranças: " + Alive("c3_estate") + ")" : "",
                marker = () => F("estate_illegal") && !F("c3e_backgate") ? bgate + Vector3.up * 2.5f : mansion + Vector3.up * 4f,
                checkpoint = WorldMap.Ground(new Vector2(1086f, 100f)), checkpointYaw = 20f,
                enter = () =>
                {
                    PlaceChapter3Cast();
                    if (F("estate_illegal"))
                    {
                        Vector2 c = WorldMap.VossEstate;
                        Tac(EnemyType.Guard, c + new Vector2(-14f, -6f), "c3_estate", false, c, 34f, 8f);
                        Tac(EnemyType.Guard, c + new Vector2(14f, 22f), "c3_estate", false, c, 34f, 8f);
                        Tac(EnemyType.Thug, c + new Vector2(8f, -22f), "c3_estate", false, c, 34f, 6f);
                        UIManager.I?.Thought(DayNight.I != null && DayNight.I.IsNight ? "Noite sem lua. Três seguranças fazendo ronda. Se ninguém me vir, ninguém precisa saber que estive aqui."
                            : "Entrar de dia, sem mandado, numa casa vigiada? Melhor esperar escurecer.", 6f);
                    }
                    else UIManager.I?.Thought("Os seguranças leem o mandado duas vezes e abrem o portão. Ninguém sorri.", 5f);
                },
                done = () =>
                {
                    bool inside = Ext.FlatDistance(P.transform.position, mansion) < 10f;
                    if (inside && !F("c3e_inside")) { GameEvents.SetFlag("c3e_inside"); GameEvents.SetFlag(F("estate_legal") ? "ledger_legal" : "ledger_illegal"); }
                    return F("c3e_inside");
                },
            });
            m.steps.Add(new MissionStep
            {
                text = "Reviste o escritório de Voss",
                progress = () => "(" + CountEv("v_ledger2", "v_photos", "v_letters") + "/3)",
                marker = () => First3("v_ledger2", "v_photos", "v_letters"),
                enter = () => { GameEvents.SetFlag("c3e_inside"); PlaceChapter3Cast(); },
                done = () => CountEv("v_ledger2", "v_photos", "v_letters") >= 3,
            });
            missions.Add(m);

            // ---------------- c3_siege: siege in Ashford
            m = new Mission
            {
                id = "c3_siege", title = "Cerco em Ashford",
                summary = "Malcolm Voss sabe que o livro sumiu. Karl Brandt e seus homens vêm buscá-lo — e às testemunhas.",
                rewardText = "+25 munições, +2 kits médicos",
                reward = () => Give(25, 2),
            };
            m.steps.Add(new MissionStep
            {
                text = "Ortega no rádio: homens armados cercando a delegacia de Ashford. Volte já!",
                marker = () => ashStation + Vector3.up * 4f,
                checkpoint = WorldMap.Ground(WorldMap.VossEstate + new Vector2(0f, -44f)), checkpointYaw = 200f,
                enter = () =>
                {
                    GameEvents.SetFlag("c3_siege_started");
                    PlaceChapter3Cast();
                    UIManager.I?.Thought(F("mercer_turned") ? "O Mercer está lá dentro com o Ortega. Pela primeira vez, do lado certo do balcão." : "O Ortega está sozinho na delegacia. Rápido.", 5f);
                },
                done = () => Near(ashStation, 45f),
            });
            m.steps.Add(new MissionStep
            {
                text = "Defenda a delegacia de Ashford",
                progress = () => "(onda " + Mathf.Max(1, siegeWave) + "/" + SiegeWaves + " — restantes: " + Alive("c3_siege") + ")",
                marker = () => NearestInGroup("c3_siege") ?? ashStation + Vector3.up * 4f,
                checkpoint = AshDoor, checkpointYaw = AshStationYaw,
                enter = () => { siegeWave = 0; if (!suppressSpawns) NextSiegeWave(); },
                done = () => siegeWave >= SiegeWaves && Alive("c3_siege") == 0,
            });
            m.steps.Add(new MissionStep
            {
                text = "Karl Brandt está fugindo de carro! Persiga-o",
                marker = () => chaseCar != null ? chaseCar.transform.position + Vector3.up * 2.5f : sawmill + Vector3.up * 3f,
                enter = () =>
                {
                    UIManager.I?.Thought("Um sedã preto arranca da esquina — é o Brandt, para leste. Vou atrás com a caminhonete!", 5f);
                    StartChase();
                },
                done = () => (chaseCar == null || chaseIdx >= ChasePath.Length) && Near(sawmill, 50f),
            });
            m.steps.Add(new MissionStep
            {
                text = "Detenha Karl Brandt na serraria",
                progress = () => Alive("c3_brandt") > 0 ? "(restantes: " + Alive("c3_brandt") + ")" : "",
                marker = () => NearestInGroup("c3_brandt") ?? Above(brandtNpc),
                checkpoint = WorldMap.Ground(new Vector2(1036f, -128f)), checkpointYaw = 150f,
                enter = () =>
                {
                    if (chaseCar != null) { chaseIdx = ChasePath.Length; }
                    if (F("brandt_surrendering")) return;
                    Vector2 s = WorldMap.Sawmill;
                    if (!suppressSpawns)
                    {
                        brandtEnemy = TacAt(EnemyType.Guard, In(R.sawmill, 0f, -7f, s, 0.1f), "c3_brandt", true, 26f);
                        if (brandtEnemy != null) { brandtEnemy.maxHealth = brandtEnemy.health = 420f; brandtEnemy.name = "KarlBrandt"; }
                    }
                    Tac(EnemyType.Guard, s + new Vector2(10f, -6f), "c3_brandt", true, s, 26f);
                    Tac(EnemyType.Gunman, s + new Vector2(-8f, -10f), "c3_brandt", true, s, 26f);
                    UIManager.I?.Thought("O Brandt quer o caixote de munição da serraria. Ele é soldado, não capanga: vai procurar cobertura e me cercar.", 5f);
                },
                done = () => Alive("c3_brandt") == 0,
            });
            m.steps.Add(new MissionStep
            {
                text = "Fale com Karl Brandt (ou reviste a serraria)",
                marker = () => Above(brandtNpc),
                enter = () =>
                {
                    if (!F("brandt_surrendering")) { GameEvents.SetFlag("brandt_dead"); UIManager.I?.Thought("O Brandt não se rendeu. Levou para o túmulo o que sabia. O livro vai ter que falar por ele.", 5f); return; }
                    brandtNpc.SetLines(() => new[]
                    {
                        L(Brandt, "Bom tiro. Faz vinte anos que ninguém me acerta."),
                        L(H, "Quem mandou sumir com o Thomas Reed?"),
                        L(Brandt, "Quem paga. O Sr. Voss disse \"tire o contador de circulação\". Eu tirei. Não matei, porque ele ainda precisava saber o que o Reed tinha copiado."),
                        L(Brandt, "E agora você vai me oferecer um acordo, e eu vou aceitar. Eu não vou pra cadeia por causa de um homem que nunca sujou o sapato."),
                    }, () =>
                    {
                        if (F("brandt_captured")) return;
                        GameEvents.SetFlag("brandt_captured");
                        Cases.Collect("b_brandt");
                        Cases.Hear("brandt_conf", "c3_voss", Brandt, "\"O Sr. Voss mandou tirar o contador de circulação.\" Aceita depor em troca de acordo.");
                        UIManager.I?.Thought("O Ortega leva o Brandt algemado para Ashford.", 4f);
                        PlaceChapter3Cast();
                    });
                },
                done = () => F("brandt_dead") || (F("brandt_captured") && !DialogueBusy),
            });
            missions.Add(m);

            // ---------------- c3_voss: the man behind it all
            m = new Mission
            {
                id = "c3_voss", title = "O Homem por Trás de Tudo",
                summary = "Malcolm Voss espera na casa do morro. É hora de pôr na mesa tudo o que você juntou.",
                rewardText = "+30 munições, +2 kits médicos",
                reward = () => Give(30, 2),
            };
            m.steps.Add(new MissionStep
            {
                text = "Encontre Grace Okafor no portão da propriedade de Voss",
                marker = () => Above(okaforNpc),
                checkpoint = AshDoor, checkpointYaw = AshStationYaw,
                enter = () =>
                {
                    GameEvents.SetFlag("c3v_started");
                    PlaceChapter3Cast();
                    okaforNpc.SetLines(() =>
                    {
                        int s = CaseStrength();
                        return new[]
                        {
                            L(Okafor, "Ele está lá dentro. Sem advogado, sem seguranças. Diz que quer \"conversar entre cavalheiros\"."),
                            L(Okafor, s >= 6 ? "O que temos é sólido, Harper: livro, testemunhas, o que o Brandt contou. Se ele se contradisser na nossa frente, não tem advogado que salve."
                                : "Vou ser honesta: o caso tem buracos. Faça ele se contradizer. Cada mentira dele que você desmontar é um prego no caixão."),
                            L(Okafor, F("ledger_illegal") ? "E lembre: o livro saiu de um cofre arrombado sem mandado. O advogado dele vai chorar no tribunal." : "O livro veio com mandado do Pike. Isso pesa."),
                        };
                    }, () => GameEvents.SetFlag("c3v_okafor"));
                },
                done = () => F("c3v_okafor") && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Interrogue Malcolm Voss",
                progress = () => "(mentiras expostas: " + ((Cases.Contradicted("voss_cargo") ? 1 : 0) + (Cases.Contradicted("voss_reed") ? 1 : 0) + (Cases.Contradicted("voss_blake") ? 1 : 0)) + "/3)",
                marker = () => Above(vossNpc),
                enter = () =>
                {
                    vossNpc.baseMood = Mood.Doubt; vossNpc.baseMoodAmount = 0.3f;
                    var it = VossInterrogation();
                    vossNpc.SetLines(() => new[] { L(Voss, "Investigador. Sente-se. Uísque? É escocês, presente de um amigo da capital.") }, () => { if (!F("voss_talked")) UIManager.I?.ShowInterrogation(it); });
                },
                done = () => F("voss_talked") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Decida o destino de Malcolm Voss",
                marker = () => Above(vossNpc),
                enter = () =>
                {
                    vossNpc.SetLines(() => new[]
                    {
                        L(Voss, CaseStrength() >= 6 ? "Muito bem. Muito bem, Harper. Você é melhor do que me disseram." : "Papéis, uma lavadeira assustada e um contador com a cabeça quebrada. Isso não é um caso, investigador. É uma fofoca."),
                        L(Voss, "Vou fazer uma oferta, uma vez só. Duzentos mil dólares, e a Voss Transportes financia uma delegacia nova para Blackwood. A Ruth merece."),
                        L(Voss, "Ou você me prende, e o meu advogado da capital passa o próximo ano desmontando você peça por peça. Pense na Ruth. Pense em Blackwood."),
                    }, () =>
                    {
                        if (F("c3v_decided")) return;
                        UIManager.I?.ShowDeduction(new[]
                        {
                            new Deduction
                            {
                                title = "DECISÃO FINAL — MALCOLM VOSS", caseId = "c3_voss", anyAnswer = true,
                                question = "O que fazer com Malcolm Voss?",
                                options = new[]
                                {
                                    "Prendê-lo agora, com o que você tem.",
                                    "Aceitar a oferta. Ninguém precisa saber.",
                                    "Deixar ele acreditar que venceu — e entregar uma cópia do livro à promotoria estadual para seguir o dinheiro até \"D. Hollister\", na capital.",
                                },
                                onChoice = i =>
                                {
                                    GameEvents.SetFlag("c3v_decided");
                                    int s = CaseStrength();
                                    if (i == 0)
                                    {
                                        GameEvents.SetFlag("voss_arrest");
                                        if (s >= 6) { GameEvents.SetFlag("voss_convicted"); Reputation.Change(6, "você prendeu Malcolm Voss"); }
                                        else { GameEvents.SetFlag("voss_released"); GameEvents.SetFlag("voss_left"); Reputation.Change(1, "você tentou prender Malcolm Voss"); }
                                    }
                                    else if (i == 1) { GameEvents.SetFlag("voss_bribed"); Reputation.Change(-20, "corre o boato de que você aceitou dinheiro do Voss"); Give(60, 2); }
                                    else { GameEvents.SetFlag("voss_followed"); Reputation.Change(2, "você e a promotoria seguem o dinheiro do Voss"); }
                                },
                            },
                        }, () =>
                        {
                            Cases.Solve("c3_route", "O Q-17 levava fuzis do Depósito 3 para Hollow Creek e de lá para \"D. Hollister\", na capital. A serraria era o posto de vigia da rota.");
                            Cases.Solve("c3_voss", VossResolution());
                            PlaceChapter3Cast();
                            UIManager.I?.ShowDialogue(VossOutcomeLines(), null);
                        });
                    });
                },
                done = () => F("c3v_decided") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Volte a Blackwood e conte tudo à xerife Ruth",
                marker = () => SheriffMarker,
                enter = () =>
                {
                    PlaceChapter3Cast();
                    R.sheriff.SetLines(() => RuthEpilogue(), () =>
                    {
                        if (F("c3_finished")) return;
                        GameEvents.SetFlag("c3_finished");
                        PlaceChapter3Cast();
                        UIManager.I?.Banner("CAPÍTULO 3 CONCLUÍDO", "Território de Ninguém", "Reputação no condado: " + Reputation.Standing);
                    });
                },
                done = () => F("c3_finished") && !DialogueBusy,
            });
            missions.Add(m);
        }

        // ------------------------------------------------------------------ the ending

        string VossResolution()
        {
            if (F("voss_convicted")) return "Malcolm Voss foi preso por tráfico de armas, sequestro e corrupção de autoridade. O caso é sólido: o livro-caixa, Rosa, Reed" + (F("brandt_captured") ? ", Brandt" : "") + ". Mas o comprador da capital, \"D. Hollister\", segue sem rosto.";
            if (F("voss_released")) return "Malcolm Voss foi preso, mas o caso tinha buracos demais: o advogado da capital o soltou em 48 horas. Voss deixou Ashford rumo à capital — e a \"D. Hollister\".";
            if (F("voss_bribed")) return "Harper aceitou o dinheiro de Malcolm Voss. Oficialmente, Thomas Reed \"se perdeu na mata\" e os fuzis nunca existiram.";
            return "Malcolm Voss acredita que venceu. Uma cópia do livro-caixa está com a promotoria estadual, e o rádio-farol, o dinheiro e as cartas apontam para \"D. Hollister\", na capital.";
        }

        DialogueLine[] VossOutcomeLines()
        {
            if (F("voss_convicted")) return new[]
            {
                L(H, "Malcolm Voss, você está preso por tráfico de armas, sequestro de Thomas Reed e corrupção de autoridade policial."),
                L(Voss, "O Hollister não vai gostar disso, Harper. E ele não é um homem de cidade pequena."),
                L(Okafor, "Que venha. A gente tem tempo e tem papel."),
            };
            if (F("voss_released")) return new[]
            {
                L(H, "Malcolm Voss, você está preso."),
                L(Voss, "Até quinta-feira, investigador. Meu advogado já está na estrada."),
                L(Okafor, "Ele tem razão, Harper. Com esse caso, ele sai em dois dias. Mas sai com o nome sujo — e a gente sabe para onde ele vai."),
            };
            if (F("voss_bribed")) return new[]
            {
                L(Voss, "Sábia decisão. O envelope estará no porta-luvas da sua caminhonete amanhã cedo."),
                L(Okafor, "...Eu devia ter imaginado. Saia da minha frente, Harper."),
            };
            return new[]
            {
                L(H, "Você venceu, Voss. Sem testemunha de peso, não tenho como segurar você."),
                L(Voss, "Fico feliz que tenha entendido. Ashford agradece."),
                L(Okafor, "(mais tarde, no carro) Cópia do livro, as cartas e o sinal do rádio-farol. A promotoria estadual vai ter um ano de trabalho. E o Voss vai nos levar direto até o Hollister."),
            };
        }

        DialogueLine[] RuthEpilogue()
        {
            var l = new List<DialogueLine>();
            if (F("voss_bribed"))
            {
                l.Add(L(Ruth, "A Grace Okafor me ligou, Harper. Não quis acreditar."));
                l.Add(L(Ruth, "Eu não vou perguntar. Mas o investigador que pegou o Lyle e o Blake não era um homem que tinha preço."));
                l.Add(L(H, "..."));
                l.Add(L(Ruth, "Some daqui por uns dias. Eu preciso pensar no que fazer com você."));
                return l.ToArray();
            }
            l.Add(L(Ruth, "Ashford inteira no rádio. Um tiroteio na delegacia, perseguição na estrada da serraria, o Voss em pessoa..."));
            l.Add(L(H, "Thomas Reed está vivo, em casa com a Ellen. A Rosa Delgado depôs. E o \"M.V.\" do livro do Blake era Malcolm Voss: ele financiava a agiotagem e as armas."));
            if (F("voss_convicted")) l.Add(L(Ruth, "E o Voss numa cela de Ashford, trancado pelo próprio Ortega. Isso eu queria ter visto."));
            else if (F("voss_released")) l.Add(L(Ruth, "E o Voss solto em dois dias, a caminho da capital. Às vezes a gente perde uma rodada, Harper. Não perde a partida."));
            else l.Add(L(Ruth, "E deixou o Voss achar que venceu. Arriscado. Mas se ele levar a gente até o tal Hollister, vale cada noite sem dormir."));
            l.Add(L(Ruth, F("mercer_arrested") ? "Ashford ficou sem chefe de polícia. O Pike quer o Ortega no lugar. O garoto vai precisar de ajuda."
                : F("mercer_turned") ? "O Mercer vai depor e vai entregar o distintivo. Melhor do que ele merecia. O Ortega assume a delegacia."
                : "O Ortega vai assumir a delegacia de Ashford. Garoto bom."));
            l.Add(L(Ruth, "\"D. Hollister\", capital. Alguém, lá no alto, comprava fuzis de um caminhoneiro do interior e emprestava dinheiro para o Blake afogar o condado."));
            l.Add(L(H, "Então a gente vai até lá."));
            l.Add(L(Ruth, "A gente, Harper? Eu sou xerife de Blackwood. Você é que é do estado. ...Mas eu levo o café."));
            return l.ToArray();
        }

        // ------------------------------------------------------------------ the siege and the chase

        int SiegeWaves => F("q17_sabotaged") ? 2 : 3;

        void NextSiegeWave()
        {
            siegeWave++;
            Vector2 s = WorldMap.AshStation;
            if (siegeWave == 1)
            {
                UIManager.I?.Thought("Três homens descendo a rua principal, pela frente. Os amadores vêm primeiro.", 4f);
                Tac(EnemyType.Thug, s + new Vector2(40f, -16f), "c3_siege", true);
                Tac(EnemyType.Gunman, s + new Vector2(46f, -20f), "c3_siege", true);
                Tac(EnemyType.Gunman, s + new Vector2(-34f, -18f), "c3_siege", true);
            }
            else if (siegeWave == 2)
            {
                UIManager.I?.Thought(F("mercer_turned") ? "Os profissionais do Brandt pelo beco de trás. O Mercer cobre a janela dos fundos — menos um flanco para mim."
                    : "Os profissionais do Brandt pelo beco de trás, tentando me pegar de lado!", 5f);
                Tac(EnemyType.Guard, s + new Vector2(-22f, 26f), "c3_siege", true);
                Tac(EnemyType.Gunman, s + new Vector2(24f, 28f), "c3_siege", true);
                if (!F("mercer_turned")) { Tac(EnemyType.Guard, s + new Vector2(30f, 22f), "c3_siege", true); Tac(EnemyType.Thug, s + new Vector2(-30f, 20f), "c3_siege", true); }
            }
            else
            {
                UIManager.I?.Thought("Um motor de caminhão... É o Q-17, trazendo mais homens. Eu devia ter cuidado dele quando pude.", 5f);
                Tac(EnemyType.Guard, s + new Vector2(60f, -14f), "c3_siege", true);
                Tac(EnemyType.Guard, s + new Vector2(64f, -8f), "c3_siege", true);
                Tac(EnemyType.Gunman, s + new Vector2(58f, -22f), "c3_siege", true);
            }
            AudioManager.I?.Sting(SoundBank.I.StingAction, 0.6f);
        }

        void SiegeUpdate()
        {
            var cur = Current;
            if (cur == null || cur.id != "c3_siege") { if (chaseCar != null && (cur == null || cur.id != "c3_siege")) { Destroy(chaseCar); chaseCar = null; } return; }
            if (stepIndex == 1 && siegeWave > 0 && siegeWave < SiegeWaves && Alive("c3_siege") == 0) NextSiegeWave();
            if (stepIndex >= 2 && chaseCar != null) ChaseUpdate();
        }

        void StartChase()
        {
            if (suppressSpawns) return;
            if (chaseCar != null) Destroy(chaseCar);
            chaseCar = Props.Car(transform, WorldMap.Ground(ChasePath[0], 0f), 90f, WM.Black, false, false, false, false);
            chaseIdx = 1;
            if (chaseCar != null) { ExternalWorldDressing.DressTraffic(chaseCar.transform); foreach (var c in chaseCar.GetComponentsInChildren<Collider>()) c.enabled = false; }
        }

        void ChaseUpdate()
        {
            if (chaseIdx >= ChasePath.Length || P == null) return;
            Vector3 cp = chaseCar.transform.position;
            float dPlayer = Ext.FlatDistance(cp, P.transform.position);
            // Brandt drives fast when Harper is close, waits for him when he falls far behind (it is a chase, not a race)
            float speed = dPlayer > 110f ? 0f : dPlayer < 30f ? 19f : 14f;
            Vector2 tgt = ChasePath[chaseIdx];
            Vector2 cur = new Vector2(cp.x, cp.z);
            Vector2 dir = tgt - cur; float dist = dir.magnitude;
            float step = speed * Time.deltaTime;
            if (dist <= step + 0.05f) { chaseIdx++; cur = tgt; }
            else cur += dir / dist * step;
            float yaw = dist > 0.1f ? Mathf.Atan2(dir.x, dir.y) * Mathf.Rad2Deg : chaseCar.transform.eulerAngles.y;
            chaseCar.transform.position = new Vector3(cur.x, WorldMap.Height(cur.x, cur.y), cur.y);
            chaseCar.transform.rotation = Quaternion.Slerp(chaseCar.transform.rotation, Quaternion.Euler(AshfordLife.Pitch(chaseCar.transform.position, yaw), yaw, 0f), Time.deltaTime * 4f);
            chaseHonkT -= Time.deltaTime;
            if (speed > 0f && chaseHonkT <= 0f) { chaseHonkT = 1.2f; GameEvents.MakeNoise(chaseCar.transform.position, 30f); }
            if (chaseIdx >= ChasePath.Length) UIManager.I?.Thought("O sedã do Brandt derrapa e para na serraria. Ele corre para dentro, atrás das toras.", 4f);
        }

        // ------------------------------------------------------------------ interrogations

        Interrogation DoyleInterrogation()
        {
            var it = new Interrogation { caseId = "c3_reed", npc = Doyle, title = "Interrogatório — " + Doyle };
            it.opening = new[] { L(Doyle, "Tenho dez minutos. O caminhão das seis não carrega sozinho.") };
            it.wrongEvidence = new[] { L(Doyle, "E daí?"), L(H, "(Isso não desmente o que ele disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Quando você viu Thomas Reed pela última vez?",
                answer = new[] { L(Doyle, "Quarta-feira, no escritório. Ele foi buscar umas notas de frete. Não falei com ele desde então.") },
                statementId = "doyle_reed", statementText = "Não vê Thomas Reed desde quarta-feira.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Onde você estava quinta à noite?",
                answer = new[] { L(Doyle, "Em casa. Saí do pátio às seis, jantei, vi o jogo, dormi. Pergunta pra minha mulher.") },
                statementId = "doyle_home", statementText = "Saiu do pátio às 18h e passou a noite em casa.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "O que o caminhão Q-17 transporta?",
                available = () => Cases.Has("r_study") || Cases.Has("r_photos"),
                answer = new[] { L(Doyle, "Semente. Ração. Adubo. O que a Voss Agro manda. Eu só confiro a placa.") },
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Quem é Karl Brandt?",
                answer = new[] { L(Doyle, "O chefe da segurança do Sr. Voss. Ex-Exército. Se você tem juízo, não pergunta mais nada sobre ele.") },
            });
            Action check = () =>
            {
                if (!(Cases.Contradicted("doyle_reed") && Cases.Contradicted("doyle_home")) || F("doyle_confessed")) return;
                GameEvents.SetFlag("doyle_confessed");
                doyleNpc.Express(Mood.Afraid, 0.9f, 12f);
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Doyle, "...Tá bom. O Reed me procurou na quinta. Queria ver o Q-17 sendo carregado, disse que tinha algo errado nos fretes. Eu achei que era bobagem de contador."),
                    L(Doyle, "Levei ele pela porta lateral do Depósito 3, umas onze e meia. O Brandt estava lá dentro. Com dois homens. Esperando."),
                    L(Doyle, "O Brandt me mandou embora. Eu fui. Quando voltei, à meia-noite e meia, tinha sangue no chão e o Reed não estava. Eles me fizeram lavar."),
                    L(Doyle, "Eu tenho três filhos, investigador. Toma. A chave do portão de carga. Eu nunca te dei isso."),
                }, () =>
                {
                    GameEvents.SetFlag("doyle_key");
                    P.Inv.AddKey("wh3_key", "Chave do Depósito 3", "Chave do portão de carga do Depósito 3 da Voss Transportes, entregue por Frank Doyle.");
                    UIManager.I?.Notify("Chave do Depósito 3 adicionada ao inventário");
                    PlaceChapter3Cast();
                });
                Cases.Hear("doyle_conf", "c3_reed", Doyle, "Levou Reed ao Depósito 3 na quinta, 23h30. Brandt e dois homens esperavam. Na volta, sangue no chão; foi obrigado a lavar.");
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "doyle_reed", evidenceId = "r_sal",
                explanation = "Sal viu Reed e Doyle juntos na calçada do Copper Kettle na quinta às 22h.",
                reaction = new[] { L(H, "O Sal viu você e o Reed na calçada do Copper Kettle na quinta, às dez da noite. Saíram juntos para a ferrovia. E você voltou sozinho, quase uma da manhã."), L(Doyle, "O Sal enxerga mal.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "doyle_home", evidenceId = "r_timecard",
                explanation = "O cartão de ponto mostra Doyle no Depósito 3 das 22h05 às 0h50 da quinta.",
                reaction = new[] { L(H, "Seu cartão de ponto. Quinta, entrada noturna no Depósito 3, dez e cinco. Saída, meia-noite e cinquenta. Que jogo você viu lá dentro?"), L(Doyle, "...") },
            });
            it.onClose = check;
            return it;
        }

        Interrogation RosaInterrogation()
        {
            var it = new Interrogation { caseId = "c3_depot", extraCases = new[] { "c3_reed" }, npc = Rosa, title = "Interrogatório — " + Rosa };
            it.opening = new[] { L(Rosa, "Polícia de fora. Na minha lavanderia. Por favor, fala baixo.") };
            it.wrongEvidence = new[] { L(Rosa, "Eu não sei o que é isso."), L(H, "(Isso não desmente o que ela disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Você trabalhou no portão do pátio na quinta à noite?",
                answer = new[] { L(Rosa, "Quinta? Não. Quinta é minha folga. Fiquei em casa com a minha mãe.") },
                statementId = "rosa_night", statementText = "Não trabalhou no portão do pátio na quinta à noite.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "O que o Q-17 leva quando sai de madrugada?",
                answer = new[] { L(Rosa, "Semente. Está escrito no manifesto. Eu só confiro o lacre e assino.") },
                statementId = "rosa_cargo", statementText = "O Q-17 só leva sementes.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Você conhece Thomas Reed?",
                answer = new[] { L(Rosa, "O contador? De vista. Ele trazia as camisas aqui. Sempre deixava gorjeta... exata.") },
            });
            Action check = () =>
            {
                if (!(Cases.Contradicted("rosa_night") && Cases.Contradicted("rosa_cargo")) || F("rosa_cracked")) return;
                GameEvents.SetFlag("rosa_cracked");
                rosaNpc.Express(Mood.Afraid, 1f, 14f);
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Rosa, "...Eu estava lá. Eu vi. Mas eu não posso falar aqui, investigador. O Brandt manda um homem passar na frente da lavanderia toda hora."),
                    L(Rosa, "Se eu falar, eu morro. E a minha mãe fica sozinha."),
                    L(H, "Então você vai falar num lugar onde ninguém encosta em você."),
                }, null);
                Cases.Hear("rosa_fear", "c3_depot", Rosa, "Estava no portão do pátio na quinta e viu o que aconteceu. Só fala sob proteção.");
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "rosa_night", evidenceId = "w_logbook",
                explanation = "O livro do portão registra \"Q-17 — saída 0h30 — R.D.\" na madrugada de quinta para sexta.",
                reaction = new[] { L(H, "\"Q-17, saída meia-noite e meia, R.D.\" Escrito no livro do portão, Rosa. Na sua letra."), L(Rosa, "Tem muita gente com essas iniciais.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "rosa_cargo", evidenceId = "w_crates",
                explanation = "Sob os sacos de semente do Depósito 3 há fuzis sem número de série.",
                reaction = new[] { L(H, "Eu abri uma das caixas. Embaixo do milho tem fuzil, Rosa. Embrulhado em lona, sem número."), L(Rosa, "Meu Deus... Eu só assinava o papel.") },
            });
            it.onClose = check;
            return it;
        }

        Interrogation MercerInterrogation()
        {
            var it = new Interrogation { caseId = "c3_voss", extraCases = new[] { "c3_reed", "c3_depot" }, npc = Mercer, title = "Interrogatório — " + Mercer };
            it.opening = new[] { L(Mercer, "Você entra na minha delegacia, mexe no meu pátio, invade o sítio de um morto. E agora quer me interrogar.") };
            it.wrongEvidence = new[] { L(Mercer, "Isso não prova nada contra mim."), L(H, "(Não é isso que derruba a história dele.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Onde estava o carro do Reed na sexta de manhã?",
                answer = new[] { L(Mercer, "Como eu ia saber? Ninguém me falou de carro nenhum até você aparecer.") },
                statementId = "mercer_car", statementText = "Não sabia nada do carro de Reed.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Você já esteve em Hollow Creek?",
                answer = new[] { L(Mercer, "Aquele sítio está abandonado desde que o Abner morreu. Nunca pus os pés lá.") },
                statementId = "mercer_hollow", statementText = "Nunca esteve em Hollow Creek.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Por que você saiu na noite da emboscada?",
                available = () => F("c3w_ambush"),
                answer = new[] { L(Mercer, "Pescaria. Um homem tem direito a uma folga.") },
            });
            Action check = () =>
            {
                if (!(Cases.Contradicted("mercer_car") && Cases.Contradicted("mercer_hollow")) || F("mercer_cracked")) return;
                GameEvents.SetFlag("mercer_cracked");
                mercerNpc.Express(Mood.Sad, 0.7f, 12f);
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Mercer, "Dezoito anos de polícia, Harper. Salário de polícia de cidade pequena. Uma filha na faculdade."),
                    L(Mercer, "Começou com um envelope pra não ver um caminhão. Depois pra não ver dois. Quando o Brandt pegou o contador... eu já não tinha como sair."),
                    L(Mercer, "Eu fui a Hollow Creek ver se o rapaz estava vivo. Juro que fui pra isso."),
                }, MercerDecision);
                Cases.Hear("mercer_conf", "c3_voss", Mercer, "Recebia envelopes de Voss para não ver os caminhões; visitou Reed em Hollow Creek.");
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "mercer_car", evidenceId = "r_car",
                explanation = "A ficha de reboque do carro de Reed, na sexta às 6h, foi assinada por \"Chefe D. Mercer\".",
                reaction = new[] { L(H, "Ficha de reboque da Oficina do Gus. Sexta, seis da manhã, carro do Reed na Rua da Ferrovia. Assinado: \"Chefe D. Mercer\"."), L(Mercer, "Rotina. Carro mal estacionado.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "mercer_hollow", evidenceId = "r_testimony",
                explanation = "Thomas Reed viu Mercer em Hollow Creek duas vezes enquanto estava preso no celeiro.",
                reaction = new[] { L(H, "O Thomas Reed viu você no celeiro de Hollow Creek. Duas vezes. Ele estava amarrado numa cadeira, Mercer."), L(Mercer, "...") },
            });
            it.onClose = check;
            return it;
        }

        void MercerDecision()
        {
            if (F("mercer_decided")) return;
            UIManager.I?.ShowDeduction(new[]
                {
                    new Deduction
                    {
                        title = "DECISÃO — CHEFE DALE MERCER", caseId = "c3_voss", anyAnswer = true,
                        question = "O que fazer com Dale Mercer?",
                        options = new[] { "Virá-lo: ele depõe contra o Voss e entrega o distintivo depois.", "Prendê-lo agora. O Ortega tranca a cela." },
                        onChoice = i =>
                        {
                            GameEvents.SetFlag("mercer_decided");
                            if (i == 0) { GameEvents.SetFlag("mercer_turned"); Cases.Note("c3_voss", "Dale Mercer aceitou depor contra Voss: recebia 1.500 por mês para não ver os caminhões."); }
                            else { GameEvents.SetFlag("mercer_arrested"); Reputation.Change(3, "Ashford viu o chefe Mercer ser preso"); Cases.Note("c3_voss", "Dale Mercer foi preso por corrupção e obstrução."); }
                            PlaceChapter3Cast();
                        },
                    },
                }, null);
        }

        Interrogation VossInterrogation()
        {
            var it = new Interrogation { caseId = "c3_voss", extraCases = new[] { "c3_reed", "c3_depot", "c3_route", "dividas" }, npc = Voss, title = "Interrogatório — " + Voss };
            it.opening = new[] { L(Voss, "Pergunte o que quiser, Harper. Eu não tenho nada a esconder. Nunca tive.") };
            it.wrongEvidence = new[] { L(Voss, "Isso é tudo? Meu avô ficaria decepcionado com a polícia do estado."), L(H, "(Isso não derruba o que ele disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "O que a Voss Transportes leva no Q-17?",
                answer = new[] { L(Voss, "Semente, investigador. Milho, soja, sorgo. Alimento. A Voss Transportes alimenta três condados.") },
                statementId = "voss_cargo", statementText = "O Q-17 leva apenas sementes.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "O que aconteceu com Thomas Reed?",
                answer = new[] { L(Voss, "Já lhe disse. O Thomas roubou quarenta mil dólares e fugiu. Se apareceu machucado, deve ter se metido com gente ruim.") },
                statementId = "voss_reed", statementText = "Reed desviou 40 mil dólares e fugiu.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Você conhecia Vernon Blake?",
                answer = new[] { L(Voss, "Um agiota de Blackwood? Nunca troquei duas palavras com esse homem. Não ando com esse tipo de gente.") },
                statementId = "voss_blake", statementText = "Nunca fez negócios com Vernon Blake.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Quem é D. Hollister?",
                available = () => Cases.Has("v_letters"),
                answer = new[] { L(Voss, "Um cliente. Na capital. E um conselho de amigo, Harper: há nomes que um homem do interior não deve repetir em voz alta.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "voss_cargo", evidenceId = "w_crates",
                explanation = "Sob os sacos de semente do Depósito 3 havia fuzis sem número de série, com manifesto para Hollister & Filhos.",
                reaction = new[] { L(H, "Milho em cima, fuzil embaixo. No seu depósito, com manifesto para \"Hollister & Filhos\". Alimento, Voss?"), L(Voss, "Qualquer um pode pôr qualquer coisa numa caixa.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "voss_reed", evidenceId = "r_testimony",
                explanation = "Reed foi levado por Brandt, homem de Voss, e mantido amarrado em Hollow Creek, propriedade abastecida pela Voss Agro.",
                reaction = new[] { L(H, "\"Fugiu\"? Eu tirei o Reed de uma cadeira em Hollow Creek, amarrado, com dois dentes a menos. Quem levou ele foi o seu chefe de segurança."), L(Voss, "O Brandt tem... iniciativas próprias.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "voss_blake", evidenceId = "v_photos",
                explanation = "Fotos de Voss e Blake brindando, com a anotação: \"M.V. entra com o capital, V.B. com as dívidas\".",
                reaction = new[] { L(H, "Você e o Blake brindando no Copper Kettle. No verso: \"M.V. entra com o capital, V.B. com as dívidas\". O \"M.V.\" do livro do Blake é você."), L(Voss, "Um homem pode tomar um drinque com quem quiser.") },
            });
            it.onClose = () =>
            {
                if (F("voss_talked")) return;
                GameEvents.SetFlag("voss_talked");
                int n = (Cases.Contradicted("voss_cargo") ? 1 : 0) + (Cases.Contradicted("voss_reed") ? 1 : 0) + (Cases.Contradicted("voss_blake") ? 1 : 0);
                if (n >= 2) vossNpc.Express(Mood.Angry, 0.6f, 10f);
                Cases.Note("c3_voss", n == 3 ? "Voss foi desmentido nas três versões que contou." : n > 0 ? "Voss foi desmentido em parte do que disse." : "Voss não foi desmentido em nada.");
            };
            return it;
        }

        // ------------------------------------------------------------------ deductions

        static Deduction[] ReedDeduction() => new[]
        {
            new Deduction
            {
                title = "CONCLUSÃO — O CONTADOR DESAPARECIDO", caseId = "c3_reed", question = "Onde Thomas Reed foi visto pela última vez?",
                options = new[] { "No Copper Kettle", "No Depósito 3 da Voss Transportes", "Em casa, na Rua Elm", "Na delegacia de Ashford" }, correct = 1,
                wrongReplies = new[]
                {
                    "Okafor: O Sal viu o Reed sair dali às dez. Ele seguiu para outro lugar.",
                    "",
                    "Okafor: A Ellen diz que ele saiu às oito e não voltou.",
                    "Okafor: Se o Reed tivesse ido à delegacia, o Mercer teria um álibi. Pense no que o Doyle contou.",
                },
            },
            new Deduction
            {
                title = "CONCLUSÃO — O CONTADOR DESAPARECIDO", caseId = "c3_reed", question = "Quem mandou sumir com o carro do Reed?",
                options = new[] { "Frank Doyle", "O chefe Dale Mercer", "Gus Pell, o mecânico" }, correct = 1,
                wrongReplies = new[]
                {
                    "Okafor: O Doyle lavou o chão. Mas quem assinou o reboque?",
                    "",
                    "Okafor: O Gus só rebocou. Leia a ficha de novo.",
                },
            },
        };

        static Deduction[] DepotDeduction() => new[]
        {
            new Deduction
            {
                title = "CONCLUSÃO — O DEPÓSITO 3", caseId = "c3_depot", question = "O que a Voss Transportes leva nas viagens que não existem?",
                options = new[] { "Fuzis escondidos sob sacos de semente", "Dinheiro vivo para lavar", "Sementes contrabandeadas sem imposto" }, correct = 0,
                wrongReplies = new[] { "", "Okafor: Dinheiro não precisa de caminhão-baú, Harper. O que você viu nas caixas?", "Okafor: Ninguém espanca um contador por causa de imposto de milho." },
            },
            new Deduction
            {
                title = "CONCLUSÃO — O DEPÓSITO 3", caseId = "c3_depot", question = "Quem pode testemunhar sobre a noite de quinta?",
                options = new[] { "Sal Romano", "Rosa Delgado", "Frank Doyle" }, correct = 1,
                wrongReplies = new[] { "Okafor: O Sal viu a calçada. Não viu o depósito.", "", "Okafor: O Doyle saiu antes. E ele não vai depor contra o Brandt nem amarrado." },
            },
        };

        static Deduction[] RouteDeduction() => new[]
        {
            new Deduction
            {
                title = "CONCLUSÃO — A LINHA DE CONTRABANDO", caseId = "c3_route", question = "Onde o Q-17 descarrega a carga?",
                options = new[] { "Na serraria abandonada", "Em Hollow Creek", "No Sítio Brennan" }, correct = 1,
                wrongReplies = new[] { "A serraria é um posto de vigia: rádio e munição, não fuzis. A estrada continua.", "", "A Mae Brennan mal tem água no poço. Caminhão nenhum para lá." },
            },
            new Deduction
            {
                title = "CONCLUSÃO — A LINHA DE CONTRABANDO", caseId = "c3_route", question = "O que liga o caminhão a Hollow Creek?",
                options = new[] { "O barro vermelho no chassi e no portão, e as notas de diesel", "O rádio da serraria", "As fotos do pátio do Reed" }, correct = 0,
                wrongReplies = new[] { "", "O rádio prova que vigiam a estrada. Não onde o caminhão para.", "As fotos mostram o carregamento. Não o destino." },
            },
        };

        static Deduction[] PikeDeduction() => new[]
        {
            new Deduction
            {
                title = "MANDADO — CASA DE MALCOLM VOSS", caseId = "c3_voss", question = "Que crime justifica a busca?",
                options = new[] { "Sonegação de impostos da transportadora", "Sequestro de Thomas Reed e tráfico de armas", "Desacato à autoridade" }, correct = 1,
                wrongReplies = new[] { "Pike: Imposto é com a receita, Harper. Não me faça perder tempo.", "", "Pike: Desacato a quem? Ao Mercer? Não me faça rir." },
            },
            new Deduction
            {
                title = "MANDADO — CASA DE MALCOLM VOSS", caseId = "c3_voss", question = "Quem liga Voss ao sequestro?",
                options = new[] { "Thomas Reed, que viu Brandt e Mercer em Hollow Creek", "Sal Romano, que serve café ao Voss", "Danny Tan" }, correct = 0,
                wrongReplies = new[] { "", "Pike: O Sal sabe fazer torta. Não é testemunha de sequestro.", "Pike: O filho do Henry? Ele mal sabe que dia é hoje." },
            },
            new Deduction
            {
                title = "MANDADO — CASA DE MALCOLM VOSS", caseId = "c3_voss", question = "O que exatamente a busca deve procurar?",
                options = new[] { "Fuzis na garagem", "O segundo livro-caixa, no cofre do escritório", "O carro preto do Brandt" }, correct = 1,
                wrongReplies = new[] { "Pike: Ninguém guarda fuzil em casa com um depósito inteiro na cidade.", "", "Pike: Carro não é prova de nada. O que o Reed disse que estava lá?" },
            },
        };
    }
}
