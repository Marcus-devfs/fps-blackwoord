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
            Cases.DefineCase("reyes", "O Desaparecimento do Ajudante Reyes", "Tom Reyes sumiu no posto Petro 9 durante a ronda. Último chamado de rádio: \"não é um animal\".");
            Cases.DefineEvidence("claws", "reyes", "Marcas de garra na oficina", "Riscos a mais de dois metros de altura, amassando a porta de metal de dentro pra fora.", "clue_claws");
            Cases.DefineEvidence("blood", "reyes", "Rastro de sangue", "Algo foi arrastado da viatura até a oficina. Pegadas largas, com garras.", "clue_blood");
            Cases.DefineEvidence("radio", "reyes", "Rádio da viatura", "A última transmissão do Reyes descreve algo \"alto demais\" dentro da oficina.", "clue_radio");
            Cases.DefineEvidence("reyes_notebook", "reyes", "Caderno do Reyes", "Reyes seguia rastros até o posto e suspeitava de Walter Hale.", "doc_notebook_reyes");
            Cases.DefineEvidence("gas_log", "reyes", "Registro do Petro 9", "O posto foi fechado pelo condado depois de um \"incidente\" em agosto.", "doc_gas_log");
            Cases.DefineEvidence("badge", "reyes", "Distintivo do Reyes", "Encontrado no chão da oficina, manchado de sangue.", "got_badge");

            Cases.DefineCase("hale", "A Família Hale", "Walter, Martha e o pequeno Caleb não são vistos há uma semana.");
            Cases.DefineEvidence("diary", "hale", "Diário de Martha Hale", "Walter voltou da cabana do Crane \"diferente\" e com a voz de outra pessoa.", "doc_diary_martha");
            Cases.DefineEvidence("barn_key", "hale", "Chave do celeiro", "Escondida na lata de biscoitos da cozinha — Martha trancou alguém lá dentro.", "got_barn_key");
            Cases.DefineEvidence("barn_ritual", "hale", "Círculo de sangue no celeiro", "Velas, sal e ossos. O mesmo símbolo dos papéis do Crane.");
            Cases.DefineEvidence("scarf", "hale", "Lenço bordado \"M.H.\"", "Encontrado junto ao altar de ossos. Martha seguiu Walter até o bosque.");

            Cases.DefineCase("pruitt", "Daniel Pruitt, caminhoneiro", "Visto pela última vez dirigindo um caminhão vermelho na Rota 9.");
            Cases.DefineEvidence("poster", "pruitt", "Cartaz de desaparecido", "Alguém escreveu embaixo: \"ele está no bosque\".", "doc_missing_poster");
            Cases.DefineEvidence("truck", "pruitt", "Caminhão vermelho no bosque", "A porta foi arrancada pra fora. As marcas de garra seguem para dentro da mata.", "found_truck");
            Cases.DefineEvidence("wallet", "pruitt", "Carteira de Daniel Pruitt", "Entre os ossos do altar, com a habilitação dele e uma foto da filha.");

            Cases.DefineCase("moore", "A Capela Vazia", "O Padre Moore sumiu em 9/10, um dia depois de escrever que alguém mexeu no porão da capela.");
            Cases.DefineEvidence("church_note", "moore", "Bilhete do Padre Moore", "\"As pedras do porão foram mexidas. O livro dos fundadores sumiu.\"", "doc_church_note");
            Cases.DefineEvidence("basement", "moore", "Lajes do porão arrancadas", "Alguém abriu o porão selado pelos fundadores. Há terra vermelha do cemitério nos degraus.");
            Cases.DefineEvidence("glasses", "moore", "Óculos quebrados do padre", "Caídos atrás do altar, com a lente trincada. Houve luta aqui.");
            Cases.DefineEvidence("grave", "moore", "Túmulo dos fundadores revirado", "Terra fresca sobre a sepultura de Josiah Blackwood (1823). Cavaram e fecharam há poucos dias.");
            Cases.DefineEvidence("coin", "moore", "Moeda de 1821", "Moeda antiga encontrada na terra do túmulo revirado.");
            Cases.DefineEvidence("boots", "moore", "Pá nova e botas do coveiro", "Pá com etiqueta da Mercearia Hollis e botas sujas da mesma terra vermelha do túmulo.");
            Cases.DefineEvidence("receipt", "moore", "Caderno da Mercearia Hollis", "10/10 — Eli Marsh comprou uma pá e pagou com uma moeda de 1821.");
            Cases.DefineEvidence("truck_keys", "moore", "Chaves da caminhonete dos Hale", "A caminhonete de Walter Hale está quebrada no pátio da mercearia desde 8/10.");
            Cases.DefineEvidence("ledger", "moore", "Caderno de fiado do bar", "Silas Crane paga a bebida com moedas antigas, \"de 1800 e pouco\".", "doc_bar_ledger");

            Cases.DefineCase("crane", "Silas Crane e o Oco", "O viúvo da cabana no Bosque dos Corvos. Cada pista da cidade leva até ele.");
            Cases.DefineEvidence("crane_journal", "crane", "Diário de Silas Crane", "Crane fez um pacto para trazer Ada, a esposa morta, de volta.", "doc_crane_journal");
            Cases.DefineEvidence("ritual_pages", "crane", "Páginas do ritual", "O pacto só se rompe queimando o altar com fogo.", "doc_ritual_pages");
            Cases.DefineEvidence("letter_ada", "crane", "Carta de Ada Crane", "Ada pedia que Silas a deixasse partir.", "doc_letter_ada");
            Cases.DefineEvidence("ring", "crane", "Aliança com o nome \"Ada\"", "No que restou de um homem junto ao altar. O Oco cobrou o preço do próprio Crane.");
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
                    "As lajes do porão foram arrancadas por dentro. Nos degraus, terra avermelhada — igual à do cemitério. O porão que os fundadores selaram está aberto.", 1.4f, Active));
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
                    new DialogueLine(Dorothy, "E se ele disser que viu a caminhonete dos Hale por aí, é mentira: está quebrada no meu pátio desde o dia 8. As chaves estão comigo. Pode levar, pra mostrar a quem precisar."),
                    new DialogueLine(H, "Obrigado, Dorothy. Isso ajuda mais do que você imagina."),
                };
            if (GameEvents.Has("moore_solved"))
                return new[] { new DialogueLine(Dorothy, "Dizem que você resolveu o caso do padre. Leva um café por conta da casa, investigador. A cidade está respirando de novo.") };
            return new[]
            {
                new DialogueLine(Dorothy, "Bem-vindo à Mercearia Hollis! Café fresco, munição .45 no balcão e fofoca de graça."),
                new DialogueLine(Dorothy, "Desde que começaram os sumiços quase ninguém sai depois do anoitecer. De dia, até que a cidade ainda tem vida."),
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
                answer = new[] { new DialogueLine(Eli, "Porão? Aquele porão está lacrado desde antes do meu avô. O padre vivia falando dos fundadores, do sal, do fogo... besteira de livro velho.") },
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
                explanation = "Só uma pessoa em Blackwood paga com moedas de 1800: Silas Crane.",
                reaction = new[]
                {
                    new DialogueLine(H, "O Hank anota tudo no caderno do bar. Só um homem nesta cidade paga com moedas de 1800 e pouco. Silas Crane."),
                    new DialogueLine(Eli, "...Ele me pagou. O velho Silas. Um saco de moedas pra cavar e pra esquecer."),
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
                        Cases.Hear("eli_confession", "moore", Eli, "Crane trouxe o corpo do padre na madrugada de 9/10 e pagou em moedas para enterrá-lo no túmulo dos fundadores e culpar Walter Hale.");
                        Cases.Note("moore", "Eli Marsh ocultou o corpo do Padre Moore a mando de Silas Crane, em troca de moedas antigas.");
                        Cases.Note("moore", "A acusação contra Walter Hale foi plantada: a caminhonete dele estava quebrada na mercearia.");
                    });
                }
            };
            EliInterrogation = it;
        }

        static DialogueLine[] EliConfession() => new[]
        {
            new DialogueLine(Eli, "Tá bom. Tá bom, eu conto tudo. Na madrugada do dia 9, o Silas Crane bateu na minha porta. Estava coberto de terra e de sangue."),
            new DialogueLine(Eli, "Disse que o padre tinha pego ele no porão, com o livro dos fundadores na mão. Que o padre caiu da escada... que foi acidente."),
            new DialogueLine(Eli, "Me deu um saco de moedas pra enterrar o padre no túmulo do velho Josiah, onde ninguém ia procurar. E pra dizer que vi o Walter Hale."),
            new DialogueLine(H, "E você acreditou que foi acidente?"),
            new DialogueLine(Eli, "O padre tinha marca de dedo no pescoço, investigador. Eu sei o que eu enterrei. Eu só... eu só tive medo."),
        };

        // ------------------------------------------------------------------ final deduction at the sheriff's office

        public static Deduction[] MooreDeduction() => new[]
        {
            new Deduction
            {
                title = "CONCLUSÃO — A CAPELA VAZIA", question = "Quem matou o Padre Moore?",
                options = new[] { "Eli Marsh, o coveiro", "Walter Hale", "Silas Crane", "Dorothy Hollis" },
                correct = 2,
                wrongReplies = new[]
                {
                    "Ruth: O Eli cavou a cova, Harper. Mas ninguém paga um homem para enterrar o morto que ele mesmo matou. Quem pagou?",
                    "Ruth: A caminhonete do Walter estava quebrada no pátio da Dorothy. Alguém quis que a gente pensasse nele.",
                    "",
                    "Ruth: A Dorothy? Foi ela que te deu as provas. Pense de novo.",
                },
            },
            new Deduction
            {
                title = "CONCLUSÃO — A CAPELA VAZIA", question = "Qual prova liga Silas Crane à morte do padre?",
                options = new[] { "As moedas de 1821 (túmulo, mercearia e caderno do bar)", "Os óculos quebrados do padre", "As chaves da caminhonete dos Hale" },
                correct = 0,
                wrongReplies = new[]
                {
                    "",
                    "Ruth: Os óculos provam que houve luta. Não dizem com quem.",
                    "Ruth: As chaves inocentam o Walter. Não acusam ninguém.",
                },
            },
        };
    }
}
