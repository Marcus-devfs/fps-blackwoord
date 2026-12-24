using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Investigation content: case definitions, evidence, the witnesses of "A Capela Vazia"
    /// (Eli Marsh, Dorothy Hollis), their testimonies, contradictions and the final deduction.
    /// </summary>
    public static class CaseContent
    {
        public const string Eli = "Eli Marsh (coveiro)";
        public const string Dorothy = "Dorothy Hollis (mercearia)";
        const string H = StoryContent.PlayerName, S = StoryContent.Sheriff;

        public static NpcCharacter EliNpc, DorothyNpc;
        public static readonly List<ExamineSpot> MooreSpots = new List<ExamineSpot>();
        public static ExamineSpot ShedSpot;
        public static Interrogation EliInterrogation;

        // ------------------------------------------------------------------ definitions

        public static void Define()
        {
            Cases.DefineCase("reyes", "O Desaparecimento do Ajudante Reyes", "Tom Reyes sumiu no posto Petro 9 durante a ronda. Último chamado de rádio: um caminhão vermelho, homens armados e tiros.");
            Cases.DefineEvidence("lock", "reyes", "Cadeado trocado na oficina", "O cadeado do condado foi arrombado e trocado por um novo, por dentro. Alguém usa a oficina como se fosse dona dela.", "clue_lock");
            Cases.DefineEvidence("blood", "reyes", "Rastro de arrasto e cartucho calibre 12", "Alguém foi arrastado da viatura até a oficina. Dois pares de botas diferentes.", "clue_blood");
            Cases.DefineEvidence("radio", "reyes", "Rádio da viatura", "Reyes viu o caminhão vermelho do Pruitt entrar na oficina com três homens armados.", "clue_radio");
            Cases.DefineEvidence("reyes_notebook", "reyes", "Caderno do Reyes", "Reyes investigava os assaltos na Rota 9, desconfiava do ex-frentista Lyle Dawes e de alguém que conhecia a escala de ronda.", "doc_notebook_reyes");
            Cases.DefineEvidence("gas_log", "reyes", "Registro do Petro 9", "O posto fechou em agosto, depois que o frentista Lyle Dawes foi pego desviando combustível.", "doc_gas_log");
            Cases.DefineEvidence("reyes_alive", "reyes", "Depoimento do Reyes", "Lyle Dawes comanda a quadrilha. \"Nosso amigo da cidade avisou que você vinha.\"");

            Cases.DefineCase("quadrilha", "A Quadrilha da Rota 9", "Caminhões assaltados, diesel desviado do Petro 9 e um informante dentro da cidade. Chefe: Lyle Dawes.");
            Cases.DefineEvidence("ledger_lyle", "quadrilha", "Caderno de entregas de Lyle Dawes", "Cada carga roubada, cada comprador e cada pagamento — inclusive ao \"mecânico\". Indica o acampamento junto ao caminhão do Pruitt.");
            Cases.DefineEvidence("schedule", "quadrilha", "Escala de ronda copiada", "Horários da viatura do Reyes, escritos com a letra do Ray Tolliver. Achada no acampamento.");
            Cases.DefineEvidence("coin_box", "quadrilha", "Caixa de moedas dos fundadores", "Moedas de 1821 levadas do porão da capela. O mesmo lote com que o Ray pagava o Eli e o bar.");

            Cases.DefineCase("hale", "A Família Hale", "Walter, Martha e o pequeno Caleb não são vistos na cidade há uma semana.");
            Cases.DefineEvidence("diary", "hale", "Diário de Martha Hale", "Walter guardava carga roubada para Lyle Dawes no celeiro e fugiu com o caderno de entregas da quadrilha.", "doc_diary_martha");
            Cases.DefineEvidence("barn_key", "hale", "Chave do celeiro", "Escondida na lata de biscoitos da cozinha — Martha trancou o filho lá dentro.", "got_barn_key");
            Cases.DefineEvidence("barn_cargo", "hale", "Carga roubada no celeiro", "Caixas da carga do caminhão do Pruitt e galões de diesel do Petro 9.");

            Cases.DefineCase("pruitt", "Daniel Pruitt, caminhoneiro", "Visto pela última vez dirigindo um caminhão vermelho na Rota 9.");
            Cases.DefineEvidence("poster", "pruitt", "Cartaz de desaparecido", "Alguém escreveu embaixo: o caminhão passou pelo Petro 9 depois que ele sumiu.", "doc_missing_poster");
            Cases.DefineEvidence("truck", "pruitt", "Caminhão vermelho na mata", "Depenado e escondido na beira oeste da Rota 9. Marcas de pé de cabra e muitas pegadas de bota.", "found_truck");
            Cases.DefineEvidence("manifest", "pruitt", "Manifesto de carga do Pruitt", "No acampamento de Lyle: a carga do caminhão vermelho, já separada para venda.");

            Cases.DefineCase("moore", "A Capela Vazia", "O Padre Moore sumiu em 9/10, um dia depois de escrever que alguém mexeu no porão da capela.");
            Cases.DefineEvidence("church_note", "moore", "Bilhete do Padre Moore", "\"Motor de caminhão atrás da capela, lajes do porão mexidas, graxa nos degraus.\"", "doc_church_note");
            Cases.DefineEvidence("basement", "moore", "Carga escondida no porão", "Caixas de peças de caminhão e galões de diesel no porão selado. Graxa de motor nos degraus.");
            Cases.DefineEvidence("glasses", "moore", "Óculos quebrados do padre", "Caídos atrás do altar, com a lente trincada. Houve luta aqui.");
            Cases.DefineEvidence("grave", "moore", "Túmulo dos fundadores revirado", "Terra fresca sobre a sepultura de Josiah Blackwood (1823). Cavaram e fecharam há poucos dias.");
            Cases.DefineEvidence("coin", "moore", "Moeda de 1821", "Moeda antiga encontrada na terra do túmulo revirado.");
            Cases.DefineEvidence("boots", "moore", "Pá nova e botas do coveiro", "Pá com etiqueta da Mercearia Hollis e botas sujas da mesma terra vermelha do túmulo.");
            Cases.DefineEvidence("receipt", "moore", "Caderno da Mercearia Hollis", "10/10 — Eli Marsh comprou uma pá e pagou com uma moeda de 1821.");
            Cases.DefineEvidence("truck_keys", "moore", "Chaves da caminhonete dos Hale", "A caminhonete de Walter Hale está quebrada no pátio da mercearia desde 8/10 — rebocada pelo Ray.");
            Cases.DefineEvidence("ledger", "moore", "Caderno de fiado do bar", "Ray Tolliver, o mecânico, paga a bebida com moedas antigas, \"de 1800 e pouco\".", "doc_bar_ledger");

            Cases.DefineCase("crane", "Silas Crane, o \"bruxo\" do bosque", "O viúvo da cabana no Bosque dos Corvos. A cidade culpa ele por tudo — sem nenhuma prova.");
            Cases.DefineEvidence("crane_journal", "crane", "Diário de Silas Crane", "Crane abrigou Daniel Pruitt e os Hale, fugidos da quadrilha.", "doc_crane_journal");
            Cases.DefineEvidence("letter_ada", "crane", "Carta de Ada Crane", "Ada pedia que Silas a deixasse partir e voltasse a viver.", "doc_letter_ada");

            Cases.DefineCase("oco", "A Lenda do Oco", "Caso extra. Caçadores falam de olhos de brasa e de uma risada na clareira ao norte da cabana de Crane. Alguém quer aquela mata vazia.");
            Cases.DefineEvidence("hunter_note", "oco", "Bilhete de caçador", "Dois pontos de brasa no escuro e uma \"risada\" perto da clareira. Ele atirou e correu sem conferir.", "doc_hunter_note");
            Cases.DefineEvidence("ritual_pages", "oco", "Anotações de Ada sobre o Oco", "Ada desmontou a lenda: lanternas de vidro vermelho e vento no gargalo de garrafas, truque de contrabandista.", "doc_ritual_pages");
            Cases.DefineEvidence("altar_seen", "oco", "Acampamento na clareira", "Lona, fogueira, garrafas no arame e duas lanternas vermelhas viradas para a trilha.", "oco_started");

            Cases.DefineCase("relogio", "O Relógio da Sra. Abernathy", "Caso extra. O relógio de bolso do falecido marido da Sra. Abernathy sumiu da varanda.");
            Cases.DefineEvidence("tommy_story", "relogio", "Versão do Tommy", "Tommy diz ter visto Bud Carter mexendo na varanda.");
            Cases.DefineEvidence("hank_alibi", "relogio", "Álibi de Bud Carter", "Hank confirma: Bud passou a tarde inteira no bar.");
            Cases.DefineEvidence("watch", "relogio", "Relógio de bolso", "Num ninho de corvo, junto com tampinhas e um anel de lata.");
        }

        // ------------------------------------------------------------------ world setup for "A Capela Vazia"

        public static void SetupWorld(WorldRefs R)
        {
            MooreSpots.Clear();
            Transform parent = R.church != null ? R.church.parent : null;
            bool Active() => GameEvents.Has("moore_started") && !GameEvents.Has("moore_solved");

            // church interior: basement hatch + glasses (church kit local space, floor at y=0)
            if (R.church != null)
            {
                var c = R.church;
                var hatch = Prim.Part(c, PrimitiveType.Cube, new Vector3(2.9f, 0.012f, 5.0f), new Vector3(1.2f, 0.02f, 0.9f), WM.Black, null, "BasementHatch", false);
                Prim.Part(c, PrimitiveType.Cube, new Vector3(2.2f, 0.06f, 4.3f), new Vector3(0.5f, 0.1f, 0.35f), WM.Stone, Quaternion.Euler(0, 20, 6), "Slab", false);
                Prim.Part(c, PrimitiveType.Cube, new Vector3(3.6f, 0.06f, 4.2f), new Vector3(0.45f, 0.1f, 0.4f), WM.Stone, Quaternion.Euler(4, -30, 0), "Slab", false);
                MooreSpots.Add(ExamineSpot.Create(parent, hatch.transform.position + Vector3.up * 0.3f, "Examinar o alçapão do porão", "basement",
                    "O porão que os fundadores selaram está aberto. Lá embaixo: caixas de peças de caminhão, galões de diesel... e graxa de motor nos degraus. Isto é depósito de carga roubada.", 1.4f, Active));
                MooreSpots.Add(ExamineSpot.Create(parent, c.TransformPoint(new Vector3(-1.3f, 0.15f, 7.1f)), "Examinar atrás do altar", "glasses",
                    "Óculos de aro de metal, lente trincada. O Padre Moore não sairia sem eles. Houve luta aqui, atrás do altar.", 1.0f, Active));
            }

            // founders' grave with fresh earth + old coin
            Vector2 gp = WorldMap.Church + new Vector2(-12.5f, 12f);
            var gk = Props.Standalone("FoundersGrave", parent, gp, 0f);
            Props.Tombstone(gk, new Vector3(0, 0, 1.1f), 0f, 3);
            gk.Box(WM.Ground, new Vector3(0, 0.08f, 0), new Vector3(1.1f, 0.22f, 2f), false, 0f, 3f, 2f);
            gk.Finish();
            Props.SignText(parent, gk.World(new Vector3(0, 0.62f, 0.98f)), gk.root.rotation * Quaternion.Euler(0, 180, 0), "JOSIAH BLACKWOOD\n1771 – 1823", 0.55f, 0.3f, 24, new Color(0.2f, 0.18f, 0.15f), null);
            MooreSpots.Add(ExamineSpot.Create(parent, gk.World(new Vector3(0, 0.35f, 0)), "Examinar a terra revirada", "grave",
                "Terra fresca sobre um túmulo de 1823. Alguém cavou e fechou de novo há poucos dias... e deixou cair uma moeda antiga.", 1.6f, Active)
                .Also(s => s.onExamined = () => Cases.Collect("coin")));

            // gravedigger's lean-to shed with the new shovel and muddy boots
            Vector2 sp = WorldMap.Church + new Vector2(-15.5f, -11f);
            var sk = Props.Standalone("GravediggerShed", parent, sp, 90f);
            sk.Box(WM.Plank, new Vector3(0, 1.1f, 1f), new Vector3(2.6f, 2.2f, 0.1f));
            sk.Box(WM.Plank, new Vector3(-1.25f, 1.1f, 0), new Vector3(0.1f, 2.2f, 2f));
            sk.Box(WM.Plank, new Vector3(1.25f, 1.1f, 0), new Vector3(0.1f, 2.2f, 2f));
            sk.Box(WM.MetalRoof, new Vector3(0, 2.25f, 0.1f), new Vector3(2.9f, 0.06f, 2.4f), false, 0f, -8f);
            sk.Box(WM.Wood, new Vector3(-0.2f, 1.05f, 0.85f), new Vector3(0.05f, 1.3f, 0.05f), false, 0f, 0f, 12f); // shovel handle
            sk.Box(WM.Metal, new Vector3(-0.32f, 0.35f, 0.85f), new Vector3(0.24f, 0.32f, 0.03f), false, 0f, 0f, 12f);
            sk.Box(WM.Leather, new Vector3(0.5f, 0.12f, 0.6f), new Vector3(0.14f, 0.24f, 0.3f), false);
            sk.Box(WM.Leather, new Vector3(0.68f, 0.12f, 0.6f), new Vector3(0.14f, 0.24f, 0.3f), false);
            sk.Finish();
            Props.Real(sk.root, "lantern", new Vector3(0.9f, 0, 0.7f), 30f, 1f, null, false);
            Props.Real(sk.root, "bucket", new Vector3(-0.8f, 0, 0.5f), 0f, 1f, null, false);
            ShedSpot = ExamineSpot.Create(parent, sk.World(new Vector3(0.1f, 0.6f, 0.6f)), "Examinar as ferramentas do coveiro", "boots",
                "Uma pá nova, ainda com a etiqueta da Mercearia Hollis, suja de terra vermelha. As botas do Eli estão cobertas da mesma argila.", 1.6f,
                () => GameEvents.Has("met_eli") && !GameEvents.Has("moore_solved"));

            // Eli Marsh — gravedigger and chapel caretaker
            EliNpc = NpcCharacter.Create(parent, WorldMap.Ground(WorldMap.Church + new Vector2(-10.5f, -9f), 0f), 70f, Eli,
                new Color(0.32f, 0.3f, 0.26f), new Color(0.2f, 0.18f, 0.15f), new Color(0.82f, 0.66f, 0.55f), true, false);
            EliNpc.SetLines(EliLines, () =>
            {
                if (Active()) { GameEvents.SetFlag("met_eli"); UIManager.I?.ShowInterrogation(EliInterrogation); }
            });
            BuildEliInterrogation();

            // Dorothy Hollis — owner of the general store
            if (R.store != null)
            {
                DorothyNpc = NpcCharacter.Create(parent, R.store.TransformPoint(new Vector3(3.5f, 0, -2.3f)), R.store.eulerAngles.y + 180f, Dorothy,
                    new Color(0.55f, 0.32f, 0.36f), new Color(0.25f, 0.22f, 0.3f), new Color(0.9f, 0.74f, 0.62f), false, true);
                DorothyNpc.SetLines(DorothyLines, () =>
                {
                    if (!Active() || GameEvents.Has("talked_dorothy")) return;
                    GameEvents.SetFlag("talked_dorothy");
                    Cases.Hear("dorothy_shovel", "moore", Dorothy, "No dia 10 o Eli comprou uma pá nova e pagou com uma moeda de 1821.");
                    Cases.Hear("dorothy_truck", "moore", Dorothy, "A caminhonete do Walter Hale está quebrada no meu pátio desde o dia 8. As chaves estão comigo.");
                    Cases.Collect("receipt");
                    Cases.Collect("truck_keys");
                });
            }
        }

        static DialogueLine[] EliLines()
        {
            if (GameEvents.Has("moore_solved")) return new[] { new DialogueLine(Eli, "Vou responder pelo que fiz, investigador. Mas o padre... o padre merecia uma cova de verdade. Vou cavar a melhor que eu souber.") };
            if (GameEvents.Has("moore_started"))
                return GameEvents.Has("met_eli")
                    ? new[] { new DialogueLine(Eli, "De novo o senhor? Fala logo, tenho cova pra cuidar.") }
                    : new[]
                    {
                        new DialogueLine(Eli, "Investigador do estado, né? A cidade inteira já sabe. Eu cuido da capela e do cemitério faz trinta anos."),
                        new DialogueLine(H, "Então deve saber onde está o Padre Moore."),
                        new DialogueLine(Eli, "Sei tanto quanto o senhor. Pergunta o que quiser, não tenho nada a esconder."),
                    };
            return new[] { new DialogueLine(Eli, "Bom dia. A capela abre cedo, mas o padre anda sumido... Se quiser rezar, as velas estão acesas.") };
        }

        static DialogueLine[] DorothyLines()
        {
            if (GameEvents.Has("moore_started") && !GameEvents.Has("talked_dorothy"))
                return new[]
                {
                    new DialogueLine(Dorothy, "Investigador! Ruth disse que você está procurando o Padre Moore. Pobre homem, ele vinha aqui todo sábado comprar velas."),
                    new DialogueLine(H, "Alguém comprou algo fora do comum nos últimos dias?"),
                    new DialogueLine(Dorothy, "Engraçado o senhor perguntar. No dia 10 o Eli Marsh comprou uma pá nova e uma lanterna. Pagou com isto aqui — uma moeda de 1821. Guardei porque achei bonita."),
                    new DialogueLine(Dorothy, "E se alguém disser que viu a caminhonete dos Hale por aí, é mentira: o Ray rebocou ela pro meu pátio no dia 8, esperando peça. As chaves estão comigo. Pode levar, pra mostrar a quem precisar."),
                    new DialogueLine(H, "Obrigado, Dorothy. Isso ajuda mais do que você imagina."),
                };
            if (GameEvents.Has("moore_solved"))
                return new[] { new DialogueLine(Dorothy, "Dizem que você resolveu o caso do padre. Leva um café por conta da casa, investigador. A cidade está respirando de novo.") };
            return new[]
            {
                new DialogueLine(Dorothy, "Bem-vindo à Mercearia Hollis! Café fresco, munição .45 no balcão e fofoca de graça."),
                new DialogueLine(Dorothy, GameEvents.Has("ending_talk") ? "O Silas Crane passou aqui hoje cedo e comprou sementes. Sementes! Faz um ano que aquele homem não planta nada."
                    : "Desde que começaram os assaltos na Rota 9 quase ninguém pega a estrada depois do anoitecer. De dia, até que a cidade ainda tem vida."),
            };
        }

        static void BuildEliInterrogation()
        {
            var it = new Interrogation { caseId = "moore", npc = Eli, title = "Interrogatório — " + Eli };
            it.opening = new[] { new DialogueLine(Eli, "Pergunta logo. E sem me olhar desse jeito.") };
            it.wrongEvidence = new[] { new DialogueLine(Eli, "E daí? Isso não prova nada contra mim."), new DialogueLine(H, "(Isso não contradiz nada do que ele disse... ainda.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Onde você estava na noite de 9/10?",
                answer = new[] { new DialogueLine(Eli, "Em casa, dormindo. Ninguém com juízo sai depois que escurece nesta cidade.") },
                statementId = "eli_night", statementText = "Na noite de 9/10 estava em casa, dormindo.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Quando cavou uma cova pela última vez?",
                answer = new[] { new DialogueLine(Eli, "Faz umas três semanas. A velha Mabel. Depois disso, nada. Ninguém morre em Blackwood... só some."), new DialogueLine(H, "(Ele respondeu rápido demais.)") },
                statementId = "eli_dig", statementText = "Não cava uma cova há três semanas.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Viu alguém na capela naquela noite?",
                answer = new[] { new DialogueLine(Eli, "Vi, sim. O Walter Hale. Chegou de caminhonete perto da meia-noite e entrou na capela. Aquele homem não anda bem."), new DialogueLine(H, "(Ele disse que estava dormindo em casa... e mesmo assim viu o Walter?)") },
                statementId = "eli_walter", statementText = "Viu Walter Hale chegar de caminhonete à capela perto da meia-noite.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "De onde vem esta moeda de 1821?",
                available = () => Cases.Has("coin"),
                answer = new[] { new DialogueLine(Eli, "Essa aí? Achei no chão do cemitério, ué. Terra velha cospe moeda velha.") },
                statementId = "eli_coin", statementText = "Achou a moeda de 1821 no chão do cemitério.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "O que o Padre Moore achou no porão?",
                available = () => Cases.Has("basement") || Cases.Has("church_note"),
                answer = new[] { new DialogueLine(Eli, "Porão? Aquele porão está lacrado desde antes do meu avô. Só quem mexe lá é o pessoal que conserta o gerador da capela... e eu não sei de nada.") },
            });

            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "eli_dig", evidenceId = "boots",
                explanation = "A pá nova e as botas dele estão sujas da terra vermelha do túmulo revirado.",
                reaction = new[]
                {
                    new DialogueLine(H, "Pá nova, botas sujas de argila vermelha. A mesma terra do túmulo dos fundadores, revirado há poucos dias."),
                    new DialogueLine(Eli, "...Tá. Tá bom! Eu cavei. Mas eu não matei ninguém, eu juro por Deus!"),
                },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "eli_dig", evidenceId = "receipt",
                explanation = "A Mercearia Hollis registrou a compra de uma pá nova no dia 10.",
                reaction = new[]
                {
                    new DialogueLine(H, "Dorothy anotou: dia 10, uma pá nova. Pra quem não cava há três semanas, você gasta muita pá."),
                    new DialogueLine(Eli, "...A minha quebrou, tá? Tá bom! Eu cavei. Mas eu não matei ninguém!"),
                },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "eli_walter", evidenceId = "truck_keys",
                explanation = "A caminhonete dos Hale está quebrada no pátio da mercearia desde 8/10.",
                reaction = new[]
                {
                    new DialogueLine(H, "A caminhonete do Walter está quebrada no pátio da Dorothy desde o dia 8. As chaves estão comigo. Ninguém chegou de caminhonete nenhuma."),
                    new DialogueLine(Eli, "Eu... me mandaram dizer isso. Que se alguém perguntasse, era pra culpar o Hale. Todo mundo já acha que ele enlouqueceu."),
                },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "eli_coin", evidenceId = "ledger",
                explanation = "Só uma pessoa em Blackwood paga com moedas de 1800: Ray Tolliver, o mecânico.",
                reaction = new[]
                {
                    new DialogueLine(H, "O Hank anota tudo no caderno do bar. Só um homem nesta cidade paga com moedas de 1800 e pouco. Ray Tolliver, o mecânico."),
                    new DialogueLine(Eli, "...Foi o Ray que me pagou. Um saco de moedas pra cavar e pra esquecer."),
                },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "eli_night", evidenceId = "grave",
                explanation = "Alguém trabalhou a noite toda no túmulo dos fundadores — o coveiro não estava dormindo.",
                reaction = new[]
                {
                    new DialogueLine(H, "O túmulo dos fundadores foi aberto e fechado numa noite só. Isso é trabalho de quem sabe cavar. Você não estava dormindo."),
                    new DialogueLine(Eli, "...Eu não durmo direito faz semanas, investigador."),
                },
            });
            it.onClose = () =>
            {
                bool ready = Cases.Contradicted("eli_dig") && Cases.Contradicted("eli_walter") && Cases.Contradicted("eli_coin");
                if (ready && !GameEvents.Has("eli_confessed"))
                {
                    GameEvents.SetFlag("eli_confessed");
                    UIManager.I?.ShowDialogue(EliConfession(), () =>
                    {
                        Cases.Hear("eli_confession", "moore", Eli, "Ray Tolliver trouxe o corpo do padre na madrugada de 9/10 e pagou em moedas para enterrá-lo no túmulo dos fundadores e culpar Walter Hale.");
                        Cases.Note("moore", "Eli Marsh ocultou o corpo do Padre Moore a mando de Ray Tolliver, em troca de moedas antigas.");
                        Cases.Note("moore", "A acusação contra Walter Hale foi plantada: a caminhonete dele estava quebrada na mercearia.");
                    });
                }
            };
            EliInterrogation = it;
        }

        static DialogueLine[] EliConfession() => new[]
        {
            new DialogueLine(Eli, "Tá bom. Tá bom, eu conto tudo. Na madrugada do dia 9, o Ray Tolliver bateu na minha porta. Estava coberto de graxa e de sangue."),
            new DialogueLine(Eli, "Disse que o padre pegou ele no porão da capela, mexendo nas caixas do Lyle. Que o padre caiu da escada... que foi acidente."),
            new DialogueLine(Eli, "Me deu um saco de moedas velhas, achadas no porão, pra enterrar o padre no túmulo do velho Josiah, onde ninguém ia procurar. E pra dizer que vi o Walter Hale."),
            new DialogueLine(H, "E você acreditou que foi acidente?"),
            new DialogueLine(Eli, "O padre tinha marca de dedo no pescoço, investigador. Eu sei o que eu enterrei. Eu só... eu só tive medo do Lyle."),
        };

        // ------------------------------------------------------------------ final deduction at the sheriff's office

        public static Deduction[] MooreDeduction() => new[]
        {
            new Deduction
            {
                title = "CONCLUSÃO — A CAPELA VAZIA", question = "Quem matou o Padre Moore?",
                options = new[] { "Eli Marsh, o coveiro", "Walter Hale", "Ray Tolliver, o mecânico", "Silas Crane" },
                correct = 2,
                wrongReplies = new[]
                {
                    "Ruth: O Eli cavou a cova, Harper. Mas ninguém paga um homem para enterrar o morto que ele mesmo matou. Quem pagou?",
                    "Ruth: A caminhonete do Walter estava quebrada no pátio da Dorothy. Alguém quis que a gente pensasse nele.",
                    "",
                    "Ruth: A cidade culpa o velho Crane há um ano. Mas nenhuma prova sua aponta pra ele. Fofoca não é evidência.",
                },
            },
            new Deduction
            {
                title = "CONCLUSÃO — A CAPELA VAZIA", question = "Qual prova liga Ray Tolliver à morte do padre?",
                options = new[] { "As moedas de 1821 (túmulo, mercearia e caderno do bar)", "Os óculos quebrados do padre", "As chaves da caminhonete dos Hale" },
                correct = 0,
                wrongReplies = new[]
                {
                    "",
                    "Ruth: Os óculos provam que houve luta. Não dizem com quem.",
                    "Ruth: As chaves inocentam o Walter. Não acusam ninguém.",
                },
            },
            new Deduction
            {
                title = "CONCLUSÃO — A CAPELA VAZIA", question = "Por que o Padre Moore foi morto?",
                options = new[] { "Descobriu a carga roubada da quadrilha escondida no porão", "Devia dinheiro ao Ray", "Ia denunciar o Eli por roubar túmulos" },
                correct = 0,
                wrongReplies = new[]
                {
                    "",
                    "Ruth: Nada nas provas fala de dívida. O que tinha no porão, Harper?",
                    "Ruth: O Eli só cavou depois que o padre já estava morto. Pense no porão.",
                },
            },
        };
    }
}
