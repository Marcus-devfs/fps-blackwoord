using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Chapter 3 — "Território de Ninguém": across the Crow Pass and the Ash river lies Ashford, a busier town ruled in the
    /// open by Malcolm Voss, a respected haulier, and in the dark by the men who move rifles under his seed sacks.
    /// An accountant who asked too many questions is missing; the investigation (documents, testimonies, contradictions,
    /// a protected witness, the smuggling route) climbs slowly up to Voss himself. Placement is derived from flags
    /// (<see cref="PlaceChapter3Cast"/>) so saves load at any point; the chapter's enemies use the tactical AI.
    /// This file: cases, cast, examine spots, placement and the side cases. Missions: Chapter3Missions.cs.
    /// </summary>
    public partial class MissionManager
    {
        const string Voss = "Malcolm Voss", Mercer = "Chefe Dale Mercer", Okafor = "Grace Okafor", Ortega = "Ajudante Luis Ortega",
            Reed = "Thomas Reed", Ellen = "Ellen Reed", Doyle = "Frank Doyle", Rosa = "Rosa Delgado", Brandt = "Karl Brandt",
            Sal = "Sal Romano", Gus = "Gus Pell", Henry = "Henry Tan", Peggy = "Peggy Lane", Danny = "Danny Tan", Paul = "Paul Whitlock",
            Pike = "Juiz Harlan Pike", Walt = "Walt Kowalski", Mae = "Mae Brennan", Nina = "Nina Vasquez";

        NpcCharacter vossNpc, mercerNpc, okaforNpc, ortegaNpc, reedNpc, ellenNpc, doyleNpc, rosaNpc, brandtNpc,
            salNpc, gusNpc, henryNpc, peggyNpc, dannyNpc, paulNpc, pikeNpc, waltNpc, maeNpc, ninaNpc, gateGuardA, gateGuardB;
        readonly List<ExamineSpot> c3Spots = new List<ExamineSpot>();
        bool c3Ready;

        // ------------------------------------------------------------------ cases and evidence

        internal static void DefineChapter3Cases()
        {
            if (Cases.Get("c3_reed") != null) return;
            Cases.DefineCase("c3_reed", "O Contador Desaparecido", "Thomas Reed, contador da Voss Transportes, ligou para a xerife Ruth dizendo que tinha algo sobre \"M.V.\". Na mesma noite, sumiu.");
            Cases.DefineEvidence("r_ellen", "c3_reed", "Depoimento de Ellen Reed", "Thomas saiu de casa na quinta às 20h, dizendo que ia \"conferir uma coisa no depósito\". O carro dele nunca voltou.");
            Cases.DefineEvidence("r_study", "c3_reed", "Bloco de notas marcado", "A caneta marcou a folha de baixo: \"Dep. 3 — 23h — Q-17 — conferir lacres. Levar câmera.\"");
            Cases.DefineEvidence("r_photos", "c3_reed", "Fotos do pátio", "Fotos noturnas, granuladas: caixas de sementes passando de mão em mão até um caminhão-baú com o número Q-17.");
            Cases.DefineEvidence("r_pad", "c3_reed", "Folha de frete adulterada", "Planilha da Voss Transportes: 40 viagens do Q-17 no trimestre, só 12 registradas na contabilidade oficial. A letra é do Reed: \"Para onde vão as outras 28?\"");
            Cases.DefineEvidence("r_car", "c3_reed", "Ficha de reboque", "O carro do Reed foi rebocado da Rua da Ferrovia, ao lado do Depósito 3, na sexta às 6h. Pedido assinado: \"Chefe D. Mercer\".");
            Cases.DefineEvidence("r_sal", "c3_reed", "Depoimento de Sal Romano", "Quinta, 22h: Reed e Frank Doyle conversaram na calçada do Copper Kettle e foram juntos para os lados da ferrovia. Quase 1h, Doyle voltou sozinho, sujo, e pediu café.");
            Cases.DefineEvidence("r_timecard", "c3_reed", "Cartão de ponto do pátio", "Entrada noturna no Depósito 3, quinta-feira: F. Doyle, 22h05. Saída: 0h50.");

            Cases.DefineCase("c3_depot", "Sangue no Depósito 3", "O Depósito 3 da Voss Transportes, onde Thomas Reed foi visto pela última vez.");
            Cases.DefineEvidence("w_blood", "c3_depot", "Mancha lavada", "Alguém lavou o piso com mangueira e água sanitária, mas o sangue entrou nas rachaduras do concreto. Não é pouco.");
            Cases.DefineEvidence("w_glasses", "c3_depot", "Óculos quebrados", "Óculos de aro de tartaruga, uma lente trincada, embaixo de uma estante. Ellen descreveu os de Thomas exatamente assim.");
            Cases.DefineEvidence("w_crates", "c3_depot", "Caixas de \"sementes\"", "Por cima, sacos de semente de milho. Por baixo, fuzis embrulhados em lona, sem número de série. Manifesto: \"Sementes — Hollister & Filhos, capital\".");
            Cases.DefineEvidence("w_tracks", "c3_depot", "Marcas de pneu", "Rodado duplo, de caminhão-baú, saindo pelo portão de carga. No sulco, um barro vermelho que não existe no pátio de cascalho.");
            Cases.DefineEvidence("w_logbook", "c3_depot", "Livro do portão", "A página de quinta foi arrancada, mas a de sexta começa com uma linha a mais: \"Q-17 — saída 0h30 — R.D.\"");
            Cases.DefineEvidence("w_rosa", "c3_depot", "Depoimento de Rosa Delgado", "Rosa assina as saídas noturnas do Q-17 há um ano. Na quinta, viu homens de Karl Brandt arrastarem Thomas Reed para dentro do caminhão.");

            Cases.DefineCase("c3_route", "A Linha de Contrabando", "Por onde passa o Q-17 depois que sai do Depósito 3 — e onde ele para.");
            Cases.DefineEvidence("s_service", "c3_route", "Notas de diesel", "Posto Ashford: o Q-17 enche o tanque toda quinta às 23h50. Na nota, o frentista anotou o destino que o motorista falou: \"Hollow Creek, e depois capital\".");
            Cases.DefineEvidence("s_receipts", "c3_route", "Ordem de serviço do Q-17", "Oficina do Gus: lavagem do chassi do Q-17 toda sexta. \"Barro vermelho até o eixo — estrada da serraria.\"");
            Cases.DefineEvidence("s_map", "c3_route", "Pedidos da Ashford Agro", "A Voss Agro compra sementes para Hollow Creek, um sítio que não planta nada há seis anos. Quarenta toneladas no ano.");
            Cases.DefineEvidence("s_sawmill", "c3_route", "Esconderijo da serraria", "Caixas de munição e um rádio sintonizado numa frequência privada, na serraria abandonada. Um posto de vigia no meio do caminho para Hollow Creek.");
            Cases.DefineEvidence("s_photo", "c3_route", "Fotos da trilheira", "Fotos de Nina Vasquez, de longe: o Q-17 parado no celeiro de Hollow Creek à meia-noite, homens armados na porta.");

            Cases.DefineCase("c3_voss", "O Homem por Trás de Tudo", "Malcolm Voss: dono da Voss Transportes, benfeitor de Ashford, amigo do prefeito e do chefe de polícia.");
            Cases.DefineEvidence("r_testimony", "c3_voss", "Depoimento de Thomas Reed", "Brandt o levou do Depósito 3 para Hollow Creek. Mercer foi lá duas vezes. Voss guarda o livro-caixa verdadeiro no cofre de casa; a combinação está \"onde ele mais se orgulha\".");
            Cases.DefineEvidence("v_plaque", "c3_voss", "Placa de fundação", "No escritório da Voss Transportes: \"Fundada em 19 de maio de 1958 por Arthur Voss\". 19-05-58.");
            Cases.DefineEvidence("v_ledger2", "c3_voss", "O segundo livro-caixa", "As 28 viagens que não existem na contabilidade: fuzis para \"D. Hollister, capital\". E uma coluna de pagamentos mensais.");
            Cases.DefineEvidence("m_payments", "c3_voss", "Pagamentos a \"D.M.\"", "Na coluna de pagamentos do livro de Voss: \"D.M. — 1.500 — mensal\". Desde 1983.");
            Cases.DefineEvidence("v_photos", "c3_voss", "Fotos com Vernon Blake", "Voss e Vernon Blake brindando no Copper Kettle. No verso: \"Rodovia 41 — M.V. entra com o capital, V.B. com as dívidas\". O \"M.V.\" do livro de Blake.");
            Cases.DefineEvidence("v_letters", "c3_voss", "Cartas de D. Hollister", "Cartas datilografadas, sem endereço de remetente: \"O comprador da capital quer o dobro no inverno. Resolva o contador antes que ele resolva você. — D. Hollister\".");
            Cases.DefineEvidence("b_brandt", "c3_voss", "Confissão de Karl Brandt", "\"O Sr. Voss mandou tirar o contador de circulação. Eu só cumpro ordens. Sempre cumpri.\"");

            // side cases (most have nothing to do with Voss)
            Cases.DefineCase("c3s_theft", "Arrombamento na Ferragens Tan (extra)", "Alguém quebrou a janela dos fundos da loja do velho Henry Tan e levou ferramentas caras. O caixa ficou intacto.");
            Cases.DefineEvidence("t_window", "c3s_theft", "Janela dos fundos", "Os cacos estão do lado de FORA, no beco. A janela foi quebrada de dentro para fora.");
            Cases.DefineEvidence("t_list", "c3s_theft", "Lista do Henry", "Faltam: uma motosserra, um jogo de brocas e uma lixadeira. O caixa, com 300 dólares, nem foi aberto. Quem entrou sabia o que procurar.");
            Cases.DefineEvidence("t_pawn", "c3s_theft", "Recibo do Gus", "Gus Pell comprou uma motosserra usada por 60 dólares no sábado. Vendedor: \"o filho do Henry\".");
            Cases.DefineEvidence("t_cinema", "c3s_theft", "Cinema Rex fechado", "\"FECHADO PARA REFORMA\". A corrente está enferrujada. Não passa filme no Rex há anos.");

            Cases.DefineCase("c3s_water", "A Água do Sítio Brennan (extra)", "O poço da viúva Mae Brennan secou de repente. Ela jura que o vizinho, Walt Kowalski, roubou a água dela.");
            Cases.DefineEvidence("f_well", "c3s_water", "Poço da Brennan", "A corda só está molhada no último metro. O nível baixou seis metros em um mês — e não choveu menos que no ano passado.");
            Cases.DefineEvidence("f_pump", "c3s_water", "Bomba nova dos Kowalski", "Uma bomba submersa novinha, ligada dia e noite, irrigando um milharal que dobrou de tamanho. O poço dos Kowalski é mais fundo que o da Mae.");
            Cases.DefineEvidence("f_invoice", "c3s_water", "Nota da Ashford Agro", "Paul Whitlock vendeu a Walt Kowalski, há cinco semanas, uma bomba submersa de 60 metros e 200 metros de mangueira.");

            Cases.DefineCase("c3s_hiker", "A Trilheira do Rio (extra)", "Um carro vermelho parado há dois dias no fim da Trilha do Rio. Ninguém em Ashford conhece a dona.");
            Cases.DefineEvidence("h_car", "c3s_hiker", "Bilhete no painel", "\"Trilha do Rio até o mirante. Volto às 18h. — Nina\". Datado de dois dias atrás.");
            Cases.DefineEvidence("h_canteen", "c3s_hiker", "Cantil caído", "Um cantil de alumínio com adesivos de parques nacionais, largado na trilha. Pegadas que saem do caminho, para o mato.");
        }

        // ------------------------------------------------------------------ helpers

        static Vector3 In(Transform t, float x, float z, Vector2 fallback, float y = 0.2f) => t != null ? t.TransformPoint(new Vector3(x, y, z)) : WorldMap.Ground(fallback, y);
        static float FrontYaw(Transform t) => (t != null ? t.eulerAngles.y : 0f) + 180f;
        NpcCharacter StoryNpc3(Vector3 pos, float yaw, string name, bool female, string model)
            => NpcCharacter.Create(transform, Floor(pos), yaw, name, new Color(0.4f, 0.4f, 0.38f), new Color(0.25f, 0.25f, 0.28f), new Color(0.85f, 0.68f, 0.56f), false, female, 1f, model);
        static int CountEv(params string[] evs) { int n = 0; foreach (var e in evs) if (Cases.Has(e)) n++; return n; }
        Vector3? Spot3(string ev) { foreach (var sp in c3Spots) if (sp != null && sp.evidenceId == ev && sp.CanInteract) return sp.transform.position + Vector3.up * 0.5f; return null; }
        Vector3? First3(params string[] evs) { foreach (var e in evs) { var p = Spot3(e); if (p.HasValue) return p; } return null; }

        EnemyBase Tac(EnemyType t, Vector2 pos, string group, bool aggressive = false, Vector2? defend = null, float defendR = 25f, float patrolR = 8f)
        {
            if (suppressSpawns) return null;
            Vector3 w = WorldMap.Ground(EnemyBase.Outdoors(pos), 0.1f);
            return EnemyBase.SpawnTactical(t, w, group, PatrolAround(w, patrolR, 4, (int)(pos.x * 5 + pos.y * 3)), aggressive,
                defend.HasValue ? WorldMap.Ground(defend.Value) : (Vector3?)null, defendR);
        }
        EnemyBase TacAt(EnemyType t, Vector3 w, string group, bool aggressive = false, float defendR = 18f)
        {
            if (suppressSpawns) return null;
            return EnemyBase.SpawnTactical(t, Floor(w), group, null, aggressive, w, defendR);
        }

        Vector3 AshStation(float x, float z) => In(R.ashStation, x, z, WorldMap.AshStation);
        float AshStationYaw => FrontYaw(R.ashStation);

        // ------------------------------------------------------------------ cast and examine spots

        void SetupChapter3()
        {
            DefineChapter3Cases();
            if (R.ashStation == null) { Debug.LogWarning("[Capítulo 3] Ashford não foi construída; capítulo 3 desativado."); return; }

            mercerNpc = StoryNpc(AshStation(5.6f, 5.3f), AshStationYaw, Mercer);
            ortegaNpc = StoryNpc(AshStation(-3.4f, -2.3f), AshStationYaw, Ortega);
            okaforNpc = StoryNpc(In(R.ashDiner, 4.6f, -0.6f, WorldMap.AshDiner), (R.ashDiner != null ? R.ashDiner.eulerAngles.y : 0f) + 90f, Okafor, true);
            vossNpc = StoryNpc(In(R.vossOffice, 2f, -1.4f, WorldMap.VossOffice), FrontYaw(R.vossOffice), Voss);
            ellenNpc = StoryNpc(In(R.reedHouse, -1f, -1.2f, WorldMap.ReedHouse), FrontYaw(R.reedHouse), Ellen, true);
            ellenNpc.baseMood = Mood.Sad; ellenNpc.baseMoodAmount = 0.6f;
            reedNpc = StoryNpc(In(R.hollowBarn, -3.5f, 2f, WorldMap.HollowCreek), (R.hollowBarn != null ? R.hollowBarn.eulerAngles.y : 0f) + 210f, Reed);
            reedNpc.baseMood = Mood.Pain; reedNpc.baseMoodAmount = 0.6f;
            doyleNpc = StoryNpc(WorldMap.Ground(new Vector2(1007f, -77f)), 160f, Doyle);
            rosaNpc = StoryNpc(In(R.ashLaundry, 0.5f, 1.2f, WorldMap.AshLaundry), FrontYaw(R.ashLaundry), Rosa, true);
            rosaNpc.baseMood = Mood.Afraid; rosaNpc.baseMoodAmount = 0.4f;
            Vector2 vc = WorldMap.VossEstate;
            brandtNpc = StoryNpc(WorldMap.Ground(vc + new Vector2(-4.5f, -35f)), 180f, Brandt);
            salNpc = StoryNpc(In(R.ashDiner, -2.5f, 4.4f, WorldMap.AshDiner), FrontYaw(R.ashDiner), Sal);
            gusNpc = StoryNpc(In(R.ashGarage, 0f, 0.6f, WorldMap.AshGarage), FrontYaw(R.ashGarage), Gus);
            henryNpc = StoryNpc(In(R.ashHardware, 2.4f, -1.1f, WorldMap.AshHardware), FrontYaw(R.ashHardware), Henry);
            dannyNpc = StoryNpc(In(R.ashHardware, -2.6f, 1.6f, WorldMap.AshHardware), FrontYaw(R.ashHardware) + 30f, Danny);
            peggyNpc = StoryNpc(In(R.ashMarket, 4.8f, -1.6f, WorldMap.AshMarket), FrontYaw(R.ashMarket), Peggy, true);
            paulNpc = StoryNpc(In(R.ashAgro, 2f, 2.8f, WorldMap.AshAgro), FrontYaw(R.ashAgro), Paul);
            pikeNpc = StoryNpc(In(R.ashCourt, 0f, 4.7f, WorldMap.AshTown), FrontYaw(R.ashCourt), Pike);
            waltNpc = StoryNpc3(WorldMap.Ground(WorldMap.AshFarmA + new Vector2(-3f, -7f)), 200f, Walt, false, "ash_m1");
            maeNpc = StoryNpc3(WorldMap.Ground(WorldMap.AshFarmB + new Vector2(2f, -7f)), 160f, Mae, true, "ash_f2");
            ninaNpc = StoryNpc3(WorldMap.Ground(new Vector2(884f, 238f)), 200f, Nina, true, "ash_f0");
            ninaNpc.baseMood = Mood.Pain; ninaNpc.baseMoodAmount = 0.5f;
            gateGuardA = NpcCharacter.Create(transform, Floor(WorldMap.Ground(vc + new Vector2(-4f, -34.5f))), 180f, "Segurança da Voss", new Color(0.1f, 0.1f, 0.1f), new Color(0.1f, 0.1f, 0.12f), new Color(0.8f, 0.64f, 0.52f), false, false, 1f, "guard0");
            gateGuardB = NpcCharacter.Create(transform, Floor(WorldMap.Ground(vc + new Vector2(4f, -34.5f))), 180f, "Segurança da Voss ", new Color(0.1f, 0.1f, 0.1f), new Color(0.1f, 0.1f, 0.12f), new Color(0.8f, 0.64f, 0.52f), false, false, 1f, "guard1");
            gateGuardA.SetLines(() => new[] { L("Segurança", F("c3_estate_warrant") ? "O Sr. Voss mandou abrir. Não toque em nada que não esteja no papel." : "Propriedade particular. O Sr. Voss não recebe sem hora marcada.") });
            gateGuardB.SetLines(() => new[] { L("Segurança", "Circulando, investigador.") });
            foreach (var n in new[] { reedNpc, ninaNpc }) n.gameObject.SetActive(false);
            SetChapter3Lines();

            // ---------------- Thomas Reed's study
            Func<bool> reedCase = () => F("c3r_started");
            Vector3 Rh(float x, float y, float z) => In(R.reedHouse, x, z, WorldMap.ReedHouse, y);
            c3Spots.Add(ExamineSpot.Create(null, Rh(3.2f, 0.95f, 2.4f), "Examinar o bloco de notas na escrivaninha", "r_study",
                "A folha de cima foi arrancada, mas a caneta marcou a de baixo. Passo o lápis de leve: \"Dep. 3 — 23h — Q-17 — conferir lacres. Levar câmera.\"", 1.2f, reedCase));
            c3Spots.Add(ExamineSpot.Create(null, Rh(4.4f, 1.1f, 1.2f), "Examinar o arquivo revirado", "r_photos",
                "Reviraram o arquivo, mas não olharam atrás da gaveta de baixo. Um envelope com fotos noturnas: caixas de sementes indo para um caminhão-baú. Q-17.", 1.2f, reedCase));
            c3Spots.Add(ExamineSpot.Create(null, Rh(2.0f, 0.15f, 1.3f), "Examinar os papéis no chão", "r_pad",
                "Uma planilha de fretes. Quarenta viagens do Q-17 no trimestre; só doze na contabilidade. Na margem, na letra do Reed: \"Para onde vão as outras 28?\"", 1.3f, reedCase));
            // the tow sheet at Gus's garage and the yard timecard
            c3Spots.Add(ExamineSpot.Create(null, In(R.ashGarage, 3.8f, -4.4f, WorldMap.AshGarage, 0.95f), "Examinar as fichas de reboque", "r_car",
                "Ficha de reboque, sexta, 6h: sedã azul, placa do condado, Rua da Ferrovia ao lado do Depósito 3. Pedido assinado: \"Chefe D. Mercer\". O carro do Reed.", 1.2f, () => F("c3r_gus")));
            c3Spots.Add(ExamineSpot.Create(null, In(R.yardOffice, -1f, 1.3f, new Vector2(1013f, -83f), 1.6f), "Examinar o quadro de ponto", "r_timecard",
                "Cartões de ponto. Quinta-feira, entrada noturna no Depósito 3: F. Doyle, 22h05. Saída, 0h50. O Doyle disse que estava em casa às seis.", 1.4f, () => F("c3r_started")));

            // ---------------- Depot 3
            Func<bool> depot = () => F("c3d_inside");
            Vector3 Wh(float x, float y, float z) => In(R.warehouse3, x, z, WorldMap.AshWarehouse3, y);
            c3Spots.Add(ExamineSpot.Create(null, Wh(-2.2f, 0.15f, -3.8f), "Examinar a mancha no piso", "w_blood",
                "Água sanitária e mangueira. Mas o sangue entrou nas rachaduras do concreto, e é muito. Alguém sangrou de verdade aqui.", 1.6f, depot));
            c3Spots.Add(ExamineSpot.Create(null, Wh(-6.5f, 0.15f, 1.0f), "Olhar embaixo da estante", "w_glasses",
                "Óculos de aro de tartaruga, uma lente trincada. Exatamente como a Ellen descreveu os do Thomas.", 1.2f, depot));
            c3Spots.Add(ExamineSpot.Create(null, Wh(-8.8f, 1.0f, 4.4f), "Abrir uma das caixas de sementes", "w_crates",
                "Sacos de milho em cima... e, embaixo, fuzis embrulhados em lona, sem número de série. O manifesto diz: \"Sementes — Hollister & Filhos, capital\".", 1.4f, depot));
            c3Spots.Add(ExamineSpot.Create(null, Wh(-4f, 0.12f, -8.2f), "Examinar as marcas no portão de carga", "w_tracks",
                "Rodado duplo de caminhão-baú, saindo pelo portão. No sulco, barro vermelho. O pátio é de cascalho cinza — esse barro veio de outro lugar.", 1.6f, depot));
            c3Spots.Add(ExamineSpot.Create(null, Wh(10f, 0.95f, -4f), "Examinar o livro do portão", "w_logbook",
                "Arrancaram a página de quinta. Mas a de sexta começa com uma linha que não devia estar ali: \"Q-17 — saída 0h30 — R.D.\"", 1.2f, depot));

            // ---------------- the route
            Func<bool> route = () => F("c3s_started");
            c3Spots.Add(ExamineSpot.Create(null, WorldMap.Ground(new Vector2(801.8f, -7.2f), 1.05f), "Examinar as notas de diesel", "s_service",
                "Notas de diesel do Q-17: toda quinta, 23h50. O frentista anota o destino que o motorista fala. \"Hollow Creek, e depois capital.\"", 1.4f, route));
            c3Spots.Add(ExamineSpot.Create(null, In(R.ashGarage, 4.6f, -4.4f, WorldMap.AshGarage, 0.95f), "Examinar as ordens de serviço", "s_receipts",
                "Ordem de serviço do Q-17, toda sexta: lavagem do chassi. O Gus anotou: \"barro vermelho até o eixo — estrada da serraria\".", 1.2f, route));
            c3Spots.Add(ExamineSpot.Create(null, In(R.ashAgro, 2f, 1.8f, WorldMap.AshAgro, 0.95f), "Examinar o livro de pedidos", "s_map",
                "Pedidos da Voss Agro: quarenta toneladas de semente por ano para Hollow Creek. Um sítio que não planta nada há seis anos.", 1.2f, () => F("c3s_started") || F("c3w_started")));
            c3Spots.Add(ExamineSpot.Create(null, In(R.sawmill, 4.5f, 2.5f, WorldMap.Sawmill, 1.5f), "Examinar as caixas na serraria", "s_sawmill",
                "Munição .30 e um rádio ligado numa frequência privada. Um posto de vigia no caminho do Q-17. A estrada continua para o sul... para Hollow Creek.", 1.5f, () => F("c3s_sawmill")));

            // ---------------- Voss
            c3Spots.Add(ExamineSpot.Create(null, In(R.vossOffice, -6.6f, -3.6f, WorldMap.VossOffice, 1.7f), "Examinar a placa de fundação", "v_plaque",
                "\"Voss Transportes — fundada em 19 de maio de 1958 por Arthur Voss.\" O orgulho da família. Dezenove, cinco, cinquenta e oito.", 1.2f, () => F("reed_freed")));
            Func<bool> study = () => F("c3e_inside");
            Vector3 Mn(float x, float y, float z) => In(R.vossMansion, x, z, WorldMap.VossEstate, y);
            var safe = ExamineSpot.Create(null, Mn(9.8f, 0.8f, 1.0f), "Abrir o cofre (19-05-58)", "v_ledger2",
                "Dezenove... cinco... cinquenta e oito. Clique. O livro-caixa verdadeiro: as 28 viagens que não existem, os fuzis, o comprador na capital. E uma coluna de pagamentos.", 1.2f,
                () => F("c3e_inside") && Cases.Has("v_plaque"));
            safe.onExamined = () => { Cases.Collect("m_payments"); UIManager.I?.Notify("Nova prova: Pagamentos a \"D.M.\""); };
            c3Spots.Add(safe);
            c3Spots.Add(ExamineSpot.Create(null, Mn(7f, 0.95f, -1.5f), "Examinar a gaveta da escrivaninha", "v_photos",
                "Fotos: Voss e Vernon Blake brindando no Copper Kettle. No verso, a lápis: \"Rodovia 41 — M.V. entra com o capital, V.B. com as dívidas\". O \"M.V.\" do livro de Blake.", 1.2f, study));
            c3Spots.Add(ExamineSpot.Create(null, Mn(5.5f, 1.6f, 1.75f), "Examinar o quadro de cortiça", "v_letters",
                "Cartas datilografadas, sem remetente: \"Resolva o contador antes que ele resolva você. — D. Hollister\". Hollister: o mesmo nome do manifesto das caixas.", 1.2f, study));

            // ---------------- side cases
            Vector3 Hw(float x, float y, float z) => In(R.ashHardware, x, z, WorldMap.AshHardware, y);
            c3Spots.Add(ExamineSpot.Create(null, Hw(2.6f, 0.15f, 5.9f), "Examinar os cacos no beco", "t_window",
                "Os cacos estão aqui fora, no beco. A janela foi quebrada de DENTRO para fora. Quem quer que tenha sido, já estava lá dentro.", 1.3f, () => F("theft_started")));
            c3Spots.Add(ExamineSpot.Create(null, In(R.ashCinema, 0f, -6.5f, new Vector2(908f, 0f), 1.4f), "Examinar a porta do cinema", "t_cinema",
                "\"CINEMA REX — FECHADO PARA REFORMA\". A corrente está enferrujada e o cartaz é de 1987. Ninguém assistiu filme nenhum aqui no sábado.", 1.4f, () => F("theft_started")));
            var well = Props.Standalone("PocoBrennan", transform, WorldMap.AshFarmB + new Vector2(-7f, -9f), 0f);
            well.mb.Cylinder(WM.Stone, new Vector3(0, 0.45f, 0), 0.9f, 0.9f, 0.9f, 12, true, Quaternion.identity);
            well.Box(WM.Wood, new Vector3(0, 1.6f, 0), new Vector3(1.9f, 0.12f, 0.12f)); well.Box(WM.Wood, new Vector3(-0.9f, 1f, 0), new Vector3(0.1f, 1.3f, 0.1f)); well.Box(WM.Wood, new Vector3(0.9f, 1f, 0), new Vector3(0.1f, 1.3f, 0.1f));
            well.Finish();
            var pump = Props.Standalone("BombaKowalski", transform, WorldMap.AshFarmA + new Vector2(-9f, -9f), 30f);
            pump.Box(WM.Concrete, new Vector3(0, 0.15f, 0), new Vector3(1.4f, 0.3f, 1.4f)); pump.Box(WM.CarBlue, new Vector3(0, 0.6f, 0), new Vector3(0.6f, 0.7f, 0.5f));
            pump.Box(WM.Black, new Vector3(0.9f, 0.2f, 0), new Vector3(1.6f, 0.12f, 0.12f), false);
            pump.Finish();
            c3Spots.Add(ExamineSpot.Create(null, WorldMap.Ground(WorldMap.AshFarmB + new Vector2(-7f, -9f), 1.1f), "Examinar o poço", "f_well",
                "Puxo a corda: só o último metro está molhado. O nível baixou uns seis metros em um mês. Não foi falta de chuva.", 1.4f, () => F("water_started")));
            c3Spots.Add(ExamineSpot.Create(null, WorldMap.Ground(WorldMap.AshFarmA + new Vector2(-9f, -9f), 0.8f), "Examinar a bomba", "f_pump",
                "Uma bomba submersa novinha, roncando dia e noite. A mangueira vai até um milharal que dobrou de tamanho. O poço do Walt é mais fundo que o da Mae — e puxa do mesmo lençol.", 1.4f, () => F("water_started")));
            c3Spots.Add(ExamineSpot.Create(null, In(R.ashAgro, 3.2f, 1.8f, WorldMap.AshAgro, 0.95f), "Examinar as notas de venda", "f_invoice",
                "Nota da Ashford Agro, cinco semanas atrás: uma bomba submersa de 60 metros e 200 metros de mangueira. Comprador: Walt Kowalski.", 1.2f, () => F("water_paul")));
            Vector3 hc = R.hikerCar != Vector3.zero ? R.hikerCar : WorldMap.Ground(new Vector2(806f, 206f));
            c3Spots.Add(ExamineSpot.Create(null, hc + new Vector3(0f, 1.1f, 0f), "Examinar o carro vermelho", "h_car",
                "Pó de dois dias no para-brisa. No painel, um bilhete: \"Trilha do Rio até o mirante. Volto às 18h. — Nina\". Ela não voltou.", 1.8f, () => F("mission_done_c3_reed")));
            c3Spots.Add(ExamineSpot.Create(null, WorldMap.Ground(new Vector2(862f, 247f), 0.2f), "Examinar o brilho na trilha", "h_canteen",
                "Um cantil de alumínio cheio de adesivos de parques nacionais. As pegadas saem da trilha e entram no mato, mancando.", 1.4f, () => F("hiker_started")));

            c3Ready = true;
            PlaceChapter3Cast();

            // Ashford keeps living without missions; the far town's renderers sleep
            var life = new GameObject("AshfordLife").AddComponent<AshfordLife>();
            life.transform.SetParent(transform, false);
            life.Init(ortegaNpc, OrtegaMayPatrol, PlaceChapter3Cast);
            var rs = new GameObject("RegionStreamer").AddComponent<RegionStreamer>();
            rs.transform.SetParent(transform, false);
            if (WorldBuilder.I != null)
            {
                rs.Add(WorldBuilder.I.AshfordRoot, new Vector2(930f, 0f), 520f, 570f);
                rs.Add(WorldBuilder.I.TownRoot, new Vector2(0f, 0f), 560f, 610f);
            }
        }

        /// <summary>Ortega walks Main Street when no scene of the story needs him at the counter.</summary>
        bool OrtegaMayPatrol()
        {
            if (!F("c3_mercer_met") || F("mercer_arrested") || (F("rosa_blackwood") && !F("c3w_safe"))) return false;
            var id = Current != null ? Current.id : null;
            return id != "c3_arrive" && id != "c3_witness" && id != "c3_siege";
        }

        /// <summary>Default lines of Ashford's people (most change with the story).</summary>
        void SetChapter3Lines()
        {
            salNpc.SetLines(() => new[] { L(Sal, F("c3_finished") ? "Café por conta da casa, investigador. Hoje e sempre." :
                F("mission_done_c3_depot") ? "Dizem que acharam fuzil no depósito do Voss. Eu sirvo café pro Voss há vinte anos... e nunca perguntei nada." :
                Reputation.Value >= 18 ? "O especial é bolo de carne. A Peggy diz que é o melhor do condado, mas ela é minha prima." :
                "Café, torta de maçã e ninguém fazendo pergunta. É assim que o Copper Kettle funciona.") }, SalTalk);
            gusNpc.SetLines(() => new[] { L(Gus, F("c3_finished") ? "Se precisar de pneu, óleo ou um mecânico que não tem medo do Voss, sabe onde me achar." :
                "Oficina do Gus. Se tem motor, eu conserto. Se não tem, eu ponho um.") }, GusTalk);
            henryNpc.SetLines(() => new[] { L(Henry, "Ferragens Tan, desde 1961. Prego, parafuso e conselho de graça.") }, HenryTalk);
            dannyNpc.SetLines(() => new[] { L(Danny, F("theft_done") ? "Eu devo uma pro senhor, investigador. Uma das grandes." : "O pai fica nervoso quando tem gente estranha na loja. Nada pessoal.") }, DannyTalk);
            peggyNpc.SetLines(() => new[] { L(Peggy, F("c3_finished") ? "O povo está diferente, investigador. Fala mais alto, olha nos olhos. Faz tempo que Ashford não era assim."
                : F("mission_done_c3_depot") ? "Metade da cidade trabalha pro Voss. A outra metade deve favor. Toma cuidado, meu filho."
                : "Mercado Lane. Se não tem aqui, não existe em Ashford.") });
            paulNpc.SetLines(() => new[] { L(Paul, "Ashford Agro. Semente, ração, adubo. A Voss Agro é nossa maior cliente, se quer saber.") }, PaulTalk);
            pikeNpc.SetLines(() => new[] { L(Pike, F("mission_done_c3_voss") ? "Assinei mandado contra o Blake e agora isto. Na minha idade, investigador, eu queria um condado mais tedioso."
                : "Fórum do condado. Mandado eu assino com prova, não com palpite. Lembre-se disso.") });
            okaforNpc.SetLines(() => new[] { L(Okafor, "Sente-se quando quiser, investigador. A torta de pêssego do Sal é a única coisa honesta em Ashford.") });
            ortegaNpc.SetLines(() => new[] { L(Ortega, F("mercer_arrested") ? "Sou eu e o rádio, agora. E a cela do chefe. Nunca achei que ia trancar ele." :
                F("mission_done_c3_witness") ? "O que aconteceu com a Rosa... aquilo me abriu os olhos. Conte comigo." : "Ajudante Ortega. O chefe não gosta que eu fale com gente de fora... mas o chefe saiu.") });
            mercerNpc.SetLines(() => new[] { L(Mercer, "Estou ocupado.") });
            vossNpc.SetLines(() => new[] { L(Voss, "Investigador. Ashford é uma cidade de gente trabalhadora. Espero que esteja gostando.") });
            brandtNpc.SetLines(() => new[] { L(Brandt, "O Sr. Voss não está. E se estivesse, não teria tempo pra você.") });
            doyleNpc.SetLines(() => new[] { L(Doyle, "O pátio é da Voss Transportes. Se não tem crachá, não tem o que fazer aqui.") });
            rosaNpc.SetLines(() => new[] { L(Rosa, "Lavagem, secagem e passadoria. A máquina 3 está quebrada.") });
            ellenNpc.SetLines(() => new[] { L(Ellen, "O senhor... tem notícia do Thomas?") });
            waltNpc.SetLines(() => new[] { L(Walt, "Milho bonito, né? Ano bom. Deus ajuda quem trabalha.") }, WaltTalk);
            maeNpc.SetLines(() => new[] { L(Mae, "Se veio vender alguma coisa, não tenho nem água pra oferecer.") }, MaeTalk);
            ninaNpc.SetLines(() => new[] { L(Nina, "Obrigada por me achar. Sério.") });
        }

        /// <summary>Where the chapter 3 cast stands, derived from the flags (new game, mission steps and saves alike).</summary>
        void PlaceChapter3Cast()
        {
            if (!c3Ready) return;
            float stYaw = AshStationYaw;
            // police station: Mercer in his office (or in the cell), Ortega at the counter
            if (F("mercer_arrested")) { mercerNpc.Teleport(Floor(AshStation(-4.6f, 5.2f)), stYaw); mercerNpc.baseMood = Mood.Angry; mercerNpc.baseMoodAmount = 0.4f; }
            else mercerNpc.Teleport(Floor(AshStation(5.6f, 5.3f)), stYaw);
            bool ortegaAtPass = F("rosa_blackwood") && !F("c3w_safe");
            ortegaNpc.SetCrouched(ortegaAtPass);
            if (ortegaAtPass) ortegaNpc.Teleport(Floor(WorldMap.Ground(WorldMap.CrowPass + new Vector2(-6f, 4.5f))), 90f);
            else if (AshfordLife.I == null || !AshfordLife.I.OrtegaOnBeat) ortegaNpc.Teleport(Floor(AshStation(-3.4f, -2.3f)), stYaw);

            // Rosa: laundromat, then wherever Harper decided to protect her
            rosaNpc.SetCrouched(false);
            if (F("rosa_ashford") && F("rosa_escort") && !F("rosa_at_station")) { }   // walking with Harper: stays where she is
            else if (F("rosa_ashford")) rosaNpc.Teleport(Floor(AshStation(4.2f, -2.4f)), stYaw - 60f);
            else if (F("rosa_blackwood") && !F("c3w_safe")) { rosaNpc.Teleport(Floor(WorldMap.Ground(WorldMap.CrowPass + new Vector2(-6.5f, 6.2f))), 90f); rosaNpc.SetCrouched(true); }
            else if (F("rosa_blackwood")) rosaNpc.Teleport(Floor(Station(-1.6f, -4.4f)), StationYaw + 180f);
            else rosaNpc.Teleport(Floor(In(R.ashLaundry, 0.5f, 1.2f, WorldMap.AshLaundry)), FrontYaw(R.ashLaundry));

            // Okafor at the diner, at Voss's gate for the end
            bool okGate = F("c3v_started") && !F("c3_finished");
            if (okGate) okaforNpc.Teleport(Floor(WorldMap.Ground(WorldMap.VossEstate + new Vector2(3f, -38f))), 0f);
            else okaforNpc.Teleport(Floor(In(R.ashDiner, 4.6f, -0.6f, WorldMap.AshDiner)), (R.ashDiner != null ? R.ashDiner.eulerAngles.y : 0f) + 90f);

            // Voss: his office in town until his house is searched; then the mansion; a cell if the case holds
            Show(vossNpc, true);
            if (F("voss_convicted")) vossNpc.Teleport(Floor(AshStation(-6.8f, 5.2f)), stYaw);
            else if (F("mission_done_c3_estate")) vossNpc.Teleport(Floor(In(R.vossMansion, 0f, -3.5f, WorldMap.VossEstate)), FrontYaw(R.vossMansion));
            else if (F("voss_at_diner") && !F("voss_met")) vossNpc.Teleport(Floor(In(R.ashDiner, -5.4f, -2.2f, WorldMap.AshDiner)), FrontYaw(R.ashDiner));
            else vossNpc.Teleport(Floor(In(R.vossOffice, 2f, -1.4f, WorldMap.VossOffice)), FrontYaw(R.vossOffice));
            if (F("voss_left")) Show(vossNpc, false);

            // Reed held in the barn, then home with Ellen
            Show(reedNpc, F("c3hc_started") || F("reed_freed"));
            if (F("reed_freed"))
            {
                reedNpc.SetCrouched(false);
                reedNpc.baseMood = Mood.Sad; reedNpc.baseMoodAmount = 0.3f;
                reedNpc.Teleport(Floor(In(R.reedHouse, 0.4f, -1.2f, WorldMap.ReedHouse)), FrontYaw(R.reedHouse) - 20f);
                ellenNpc.baseMood = Mood.Smile; ellenNpc.baseMoodAmount = 0.35f;
            }
            else reedNpc.SetCrouched(true);

            // Brandt at the gate; gone during the siege; then a cell (captured) or nowhere (dead)
            bool brandtFree = !F("c3_siege_started");
            Show(brandtNpc, brandtFree || F("brandt_captured"));
            if (F("brandt_captured")) { brandtNpc.SetCrouched(false); brandtNpc.Teleport(Floor(AshStation(-2.8f, 5.2f)), stYaw); }
            if (F("brandt_surrendering") && !F("brandt_captured")) { Show(brandtNpc, true); brandtNpc.SetCrouched(true); brandtNpc.Teleport(Floor(In(R.sawmill, 0f, -7f, WorldMap.Sawmill)), FrontYaw(R.sawmill) + 180f); }
            bool guards = !F("c3e_inside") && !F("mission_done_c3_voss") && !F("c3_siege_started");
            Show(gateGuardA, guards); Show(gateGuardB, guards);

            Show(ninaNpc, F("hiker_found"));
            if (F("hiker_rescued")) { ninaNpc.SetCrouched(false); ninaNpc.Teleport(Floor(In(R.ashInn, 0f, 0.5f, WorldMap.AshInn)), FrontYaw(R.ashInn)); }
            else if (F("hiker_found")) ninaNpc.SetCrouched(true);

            // the pass: the state roadblock on Route 9 lifts when Ruth sends Harper east
            if (R.eastRoadblock != null) R.eastRoadblock.SetActive(!F("c3_brief"));
            if (F("c3_estate_warrant") || F("mission_done_c3_estate") || F("c3v_started")) WorldBuilder.I?.OpenVossGate(true);
            if (F("ledger_illegal") || F("c3e_backgate")) WorldBuilder.I?.OpenVossGate(false);
            if (F("doyle_key") && R.wh3Gate != null) { R.wh3Gate.locked = false; if (R.wh3Gate.partner != null) R.wh3Gate.partner.locked = false; }
        }

        void RestoreChapter3()
        {
            if (!c3Ready) return;
            if (F("doyle_key") && P != null && !P.Inv.HasKey("wh3_key")) P.Inv.AddKey("wh3_key", "Chave do Depósito 3", "Chave do portão de carga do Depósito 3 da Voss Transportes, entregue por Frank Doyle.");
            PlaceChapter3Cast();
            RestoreSideCaseLines();
        }

        // ------------------------------------------------------------------ townspeople who know things

        void SalTalk()
        {
            if (F("c3r_started") && !Cases.Has("r_sal"))
            {
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Sal, "O Reed? Bom rapaz. Toma café puro, sem açúcar, e deixa gorjeta de contador: exata."),
                    L(Sal, "Quinta à noite, umas dez horas, ele estava ali na calçada conversando com o Frank Doyle, o encarregado do pátio. Os dois foram pro lado da ferrovia."),
                    L(Sal, "Quase uma da manhã, eu já fechando, o Doyle voltou. Sozinho. Sujo até o cotovelo, pediu café pra viagem e nem esperou o troco."),
                    L(H, "Você contou isso para a polícia?"),
                    L(Sal, "Pro chefe Mercer? Contei. Ele disse que eu devia estar cansado."),
                }, () => { Cases.Collect("r_sal"); Cases.Hear("sal_night", "c3_reed", Sal, "Quinta, 22h: Reed e Doyle saíram juntos para a ferrovia. Quase 1h, Doyle voltou sozinho e sujo."); });
            }
        }

        void GusTalk()
        {
            if (F("c3r_started") && !F("c3r_gus"))
            {
                GameEvents.SetFlag("c3r_gus");
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Gus, "O sedã azul nos fundos? É do Reed, sim. Rebocado sexta de manhã cedo, da Rua da Ferrovia."),
                    L(Gus, "Quem pediu foi a polícia. Ninguém veio buscar, ninguém pagou o reboque. Ficha está na mesa, se quiser ver."),
                    L(Gus, "E vou dizer uma coisa de graça: o banco do motorista estava todo pra trás. O Reed é baixinho. Quem dirigiu aquele carro até a ferrovia tinha um metro e noventa."),
                }, () => Cases.Hear("gus_tow", "c3_reed", Gus, "A polícia de Ashford mandou rebocar o carro do Reed na sexta, às 6h. Quem o dirigiu por último era bem mais alto que Reed."));
                return;
            }
            if (F("theft_started") && !Cases.Has("t_pawn"))
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Gus, "Motosserra? Comprei uma no sábado, usada, sessenta dólares. Quem vendeu foi o Danny, o filho do Henry."),
                    L(Gus, "Achei estranho, mas o garoto disse que era dele. Eu tenho recibo, olha aqui."),
                }, () => Cases.Collect("t_pawn"));
        }

        void PaulTalk()
        {
            if (F("water_started") && !F("water_paul"))
            {
                GameEvents.SetFlag("water_paul");
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Paul, "O Walt Kowalski? Comprou uma bomba submersa aqui faz pouco mais de um mês. Das grandes, sessenta metros."),
                    L(Paul, "As notas ficam na mesa, ao lado do livro de pedidos. Pode olhar, não é segredo nenhum."),
                }, null);
            }
        }

        // ------------------------------------------------------------------ side case: the break-in at Tan's hardware

        void HenryTalk()
        {
            if (!F("mission_done_c3_arrive")) return;
            if (!F("theft_started"))
            {
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Henry, "Investigador... posso tomar um minuto do senhor? O chefe Mercer disse que não tem tempo para \"ferramenta\"."),
                    L(Henry, "Sexta à noite quebraram a janela dos fundos. Levaram uma motosserra, um jogo de brocas, uma lixadeira. Trezentos dólares no caixa e não tocaram em nada."),
                    L(Henry, "Quarenta anos de loja e nunca entraram aqui. Será que é gente do Voss me avisando alguma coisa?"),
                }, () =>
                {
                    GameEvents.SetFlag("theft_started"); Cases.Open("c3s_theft"); Cases.Collect("t_list");
                    Cases.Hear("henry_list", "c3s_theft", Henry, "Levaram só três ferramentas caras; o caixa ficou intacto.");
                });
                return;
            }
            if (F("theft_done")) henryNpc.SetLines(() => new[] { L(Henry, F("theft_told") ? "O Danny vai trabalhar de graça na loja até pagar tudo. É o castigo dele. E o meu, porque ele é péssimo com freguês." : "O Danny me contou tudo. Sozinho. Chorou feito criança. Obrigado por ter deixado ele falar primeiro.") });
        }

        void DannyTalk()
        {
            if (!F("theft_started") || F("theft_done")) return;
            if (F("danny_confessed")) DannyDecision();
            else UIManager.I?.ShowInterrogation(DannyInterrogation());
        }

        void DannyDecision()
        {
            if (F("theft_done")) return;
            UIManager.I?.ShowDeduction(new[]
            {
                new Deduction
                {
                    title = "DECISÃO — DANNY TAN", caseId = "c3s_theft", anyAnswer = true,
                    question = "O que fazer com o que você descobriu?",
                    options = new[] { "Contar ao Henry agora. Ele merece a verdade.", "Dar ao Danny até amanhã para confessar ao pai — e pagar o Gus." },
                    onChoice = i =>
                    {
                        GameEvents.SetFlag("theft_done");
                        if (i == 0) { GameEvents.SetFlag("theft_told"); Reputation.Change(1, "você resolveu o caso da Ferragens Tan"); }
                        else { GameEvents.SetFlag("theft_chance"); Reputation.Change(3, "você deu uma chance ao Danny Tan"); }
                        Cases.Solve("c3s_theft", i == 0 ? "Danny Tan forjou o arrombamento para pagar uma dívida de jogo. Henry soube pelo investigador."
                            : "Danny Tan forjou o arrombamento para pagar uma dívida de jogo — e confessou ao pai por conta própria.");
                    },
                },
            }, () =>
            {
                if (!F("theft_done")) return;
                Give(10, 1);
                UIManager.I?.Banner("CASO EXTRA ENCERRADO", "Arrombamento na Ferragens Tan", "Recompensa: +10 munições, +1 kit médico");
                RestoreSideCaseLines();
            });
        }

        Interrogation DannyInterrogation()
        {
            var it = new Interrogation { caseId = "c3s_theft", npc = Danny, title = "Conversa — " + Danny };
            it.opening = new[] { L(Danny, "O pai pediu pro senhor investigar? Que bom. Tomara que pegue o desgraçado.") };
            it.wrongEvidence = new[] { L(Danny, "Não sei o que isso tem a ver comigo."), L(H, "(Isso não desmente o que ele disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Onde você estava sexta à noite?",
                answer = new[] { L(Danny, "No Cinema Rex, com uns amigos. Sessão das nove. Depois fui direto pra casa.") },
                statementId = "danny_cinema", statementText = "Estava no Cinema Rex na sexta à noite.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Alguém entrou na loja pelos fundos?",
                answer = new[] { L(Danny, "Só pode. Quebraram a janela e entraram, né? É óbvio.") },
                statementId = "danny_window", statementText = "O ladrão quebrou a janela dos fundos para entrar.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Você está com algum problema de dinheiro?",
                answer = new[] { L(Danny, "...Não. Por quê? Quem falou isso?") },
            });
            Action check = () =>
            {
                if (!(Cases.Contradicted("danny_cinema") && Cases.Contradicted("danny_window")) || F("danny_confessed")) return;
                GameEvents.SetFlag("danny_confessed");
                dannyNpc.Express(Mood.Sad, 0.9f, 10f);
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Danny, "...Eu perdi duzentos dólares no carteado dos fundos da oficina. Os caras do Brandt jogam lá e não esquecem dívida."),
                    L(Danny, "Peguei as ferramentas, quebrei a janela por dentro pra parecer arrombamento. Vendi a motosserra pro Gus. O resto está debaixo da minha cama."),
                    L(Danny, "O pai vai morrer de desgosto. Por favor..."),
                }, DannyDecision);
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "danny_cinema", evidenceId = "t_cinema",
                explanation = "O Cinema Rex está fechado para reforma desde 1987.",
                reaction = new[] { L(H, "O Rex está fechado com corrente enferrujada. Não passa filme ali desde antes de você nascer, Danny."), L(Danny, "Eu... confundi o dia.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "danny_window", evidenceId = "t_window",
                explanation = "Os cacos estão do lado de fora: a janela foi quebrada de dentro.",
                reaction = new[] { L(H, "Os cacos estão no beco, do lado de fora. Quem quebrou aquela janela estava dentro da loja. E o Gus comprou uma motosserra de você no sábado."), L(Danny, "...") },
            });
            it.onClose = check;
            return it;
        }

        // ------------------------------------------------------------------ side case: the water of the Brennan farm

        void MaeTalk()
        {
            if (!F("mission_done_c3_arrive") || F("water_started")) return;
            UIManager.I?.ShowDialogue(new[]
            {
                L(Mae, "Polícia do estado? Finalmente alguém. O Mercer riu na minha cara."),
                L(Mae, "Meu poço deu água por quarenta anos. Mês passado, começou a vir lama. Agora a corda volta seca."),
                L(Mae, "E o milho do Walt Kowalski, ali do lado, nunca esteve tão verde. Ele está roubando a minha água, investigador. Não sei como, mas está."),
            }, () =>
            {
                GameEvents.SetFlag("water_started"); Cases.Open("c3s_water");
                Cases.Hear("mae_well", "c3s_water", Mae, "O poço dela secou há um mês, quando o milharal do Walt começou a crescer.");
            });
        }

        void WaltTalk()
        {
            if (!F("water_started") || F("water_done")) return;
            UIManager.I?.ShowInterrogation(WaltInterrogation());
        }

        Interrogation WaltInterrogation()
        {
            var it = new Interrogation { caseId = "c3s_water", npc = Walt, title = "Conversa — " + Walt };
            it.opening = new[] { L(Walt, "A Mae mandou o senhor, né? Aquela mulher briga até com a chuva.") };
            it.wrongEvidence = new[] { L(Walt, "E o que é que isso prova?"), L(H, "(Não é isso que desmente ele.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Você mudou alguma coisa no seu poço?",
                answer = new[] { L(Walt, "Nada. Mesma bomba velha que o meu pai instalou em 1960. Se a Mae não tem água, é castigo de Deus.") },
                statementId = "walt_pump", statementText = "Usa a mesma bomba velha de sempre.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Por que o seu milho cresceu tanto?",
                answer = new[] { L(Walt, "Trabalho. Adubo. Eu acordo às quatro da manhã, investigador.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "walt_pump", evidenceId = "f_invoice",
                explanation = "Walt comprou uma bomba submersa de 60 metros há cinco semanas.",
                reaction = new[] { L(H, "Nota da Ashford Agro, cinco semanas atrás. Bomba submersa de sessenta metros, no seu nome. A \"bomba velha do seu pai\"?"),
                    L(Walt, "...O banco ia tomar o sítio se a safra falhasse de novo. Eu não sabia que ia secar o poço dela. Juro que não sabia.") },
                onFound = () => GameEvents.SetFlag("walt_admitted"),
            });
            it.onClose = () =>
            {
                if (!F("walt_admitted") || F("water_done")) return;
                UIManager.I?.ShowDeduction(new[]
                {
                    new Deduction
                    {
                        title = "DECISÃO — A ÁGUA DO SÍTIO BRENNAN", caseId = "c3s_water", anyAnswer = true,
                        question = "Como resolver a briga pela água?",
                        options = new[] { "Mediar: a bomba do Walt liga só à noite, e ele passa uma mangueira até a casa da Mae.", "Levar o caso ao juiz Pike: o Walt vai responder pelo prejuízo." },
                        onChoice = i =>
                        {
                            GameEvents.SetFlag("water_done");
                            if (i == 0) { GameEvents.SetFlag("water_shared"); Reputation.Change(4, "você reconciliou os Kowalski e a Mae Brennan"); }
                            else { GameEvents.SetFlag("water_court"); Reputation.Change(1, "você levou a briga da água ao juiz"); }
                            Cases.Solve("c3s_water", i == 0 ? "A bomba nova de Walt Kowalski secava o poço da Mae. Os dois agora dividem a água — a contragosto."
                                : "A bomba nova de Walt Kowalski secava o poço da Mae. O juiz Pike vai decidir a indenização.");
                        },
                    },
                }, () =>
                {
                    if (!F("water_done")) return;
                    Give(8, 1);
                    UIManager.I?.Banner("CASO EXTRA ENCERRADO", "A Água do Sítio Brennan", "Recompensa: +8 munições, +1 kit médico");
                    RestoreSideCaseLines();
                });
            };
            return it;
        }

        // ------------------------------------------------------------------ smoke test access

        public bool Chapter3Ready => c3Ready;
        public int DebugCaseStrength() => CaseStrength();
        public Interrogation DebugInterrogation(string who)
        {
            switch (who)
            {
                case "doyle": return DoyleInterrogation();
                case "rosa": return RosaInterrogation();
                case "mercer": return MercerInterrogation();
                case "voss": return VossInterrogation();
                case "danny": return DannyInterrogation();
                case "walt": return WaltInterrogation();
                default: return null;
            }
        }
        public int DebugChapter3MissingEvidence()
        {
            int n = 0;
            foreach (var sp in c3Spots) if (sp == null || (!string.IsNullOrEmpty(sp.evidenceId) && Cases.Evidence(sp.evidenceId) == null)) n++;
            foreach (var who in new[] { "doyle", "rosa", "mercer", "voss", "danny", "walt" })
                foreach (var c in DebugInterrogation(who).contradictions) if (Cases.Evidence(c.evidenceId) == null) n++;
            return n;
        }

        void RestoreSideCaseLines()
        {
            if (!c3Ready) return;
            if (F("water_done"))
            {
                waltNpc.SetLines(() => new[] { L(Walt, F("water_shared") ? "A bomba só liga de noite agora. O milho vai sofrer um pouco. A Mae... me trouxe uma torta. Acredita?" : "O juiz vai me arrancar o couro. Mas eu mereço, investigador.") });
                maeNpc.SetLines(() => new[] { L(Mae, F("water_shared") ? "A mangueira do Walt chega até a minha cozinha. Água boa. Ainda não falo com ele... mas levei uma torta." : "O juiz Pike marcou audiência. Pela primeira vez em anos, alguém me ouviu.") });
            }
            if (F("theft_done"))
            {
                dannyNpc.SetLines(() => new[] { L(Danny, "Eu devo uma pro senhor, investigador. Uma das grandes.") });
                henryNpc.SetLines(() => new[] { L(Henry, F("theft_told") ? "O Danny vai trabalhar de graça na loja até pagar tudo. É o castigo dele. E o meu, porque ele é péssimo com freguês." : "O Danny me contou tudo. Sozinho. Chorou feito criança. Obrigado por ter deixado ele falar primeiro.") });
            }
            if (F("hiker_rescued"))
                ninaNpc.SetLines(() => new[] { L(Nina, "O tornozelo vai sarar. A Pensão Ashford tem a pior torrada do país e a dona mais gentil. Obrigada por me achar.") });
        }

        // ------------------------------------------------------------------ per-frame: side triggers, the hiker, Brandt's surrender

        EnemyBase brandtEnemy;

        void Chapter3Update()
        {
            if (!c3Ready) return;
            if (R.eastRoadblock != null && F("c3_brief") && R.eastRoadblock.activeSelf) R.eastRoadblock.SetActive(false);

            // the hiker: the red car on the river trail
            if (!F("hiker_started") && Cases.Has("h_car"))
            {
                GameEvents.SetFlag("hiker_started"); Cases.Open("c3s_hiker");
                UIManager.I?.Thought("Dois dias. Ninguém em Ashford sabe quem é a Nina. Se ela se machucou na trilha, ninguém vai procurar — só eu.", 6f);
            }
            if (F("hiker_started") && !F("hiker_found") && Cases.Has("h_canteen") && Near(WorldMap.Ground(new Vector2(884f, 238f)), 30f))
            {
                GameEvents.SetFlag("hiker_found");
                PlaceChapter3Cast();
                ninaNpc.SetLines(() => new[]
                {
                    L(Nina, "Ei! Aqui! Graças a Deus... Torci o tornozelo há dois dias, desci o barranco atrás de uma foto e não consegui subir."),
                    L(H, "Investigador Harper. Consegue andar se eu te apoiar?"),
                    L(Nina, "Consigo. Escuta... antes de cair, eu estava fotografando de cima do morro. Vi um caminhão-baú parado num celeiro, lá no sul, à meia-noite. Homens armados na porta."),
                    L(Nina, "Pode ficar com o filme. Eu só quero um banho e uma cama."),
                }, () =>
                {
                    if (F("hiker_rescued")) return;
                    GameEvents.SetFlag("hiker_rescued");
                    GameEvents.SetFlag("nina_photos"); if (F("c3s_started")) Cases.Collect("s_photo");
                    Cases.Solve("c3s_hiker", "Nina Vasquez, fotógrafa de passagem, torceu o tornozelo perto do mirante. Está na Pensão Ashford.");
                    Reputation.Change(3, "você resgatou a trilheira Nina Vasquez");
                    Give(0, 1);
                    UIManager.I?.Banner("CASO EXTRA ENCERRADO", "A Trilheira do Rio", "Recompensa: +1 kit médico, fotos do celeiro de Hollow Creek");
                    PlaceChapter3Cast(); RestoreSideCaseLines();
                });
            }

            // Brandt surrenders when badly hurt
            if (brandtEnemy != null && brandtEnemy.IsAlive && brandtEnemy.health < brandtEnemy.maxHealth * 0.3f && !F("brandt_surrendering"))
            {
                GameEvents.SetFlag("brandt_surrendering");
                Vector3 bp = brandtEnemy.transform.position; float by = brandtEnemy.transform.eulerAngles.y;
                Destroy(brandtEnemy.gameObject); brandtEnemy = null;
                brandtNpc.gameObject.SetActive(true);
                brandtNpc.Teleport(Floor(bp), by);
                brandtNpc.SetCrouched(true);
                brandtNpc.Express(Mood.Pain, 0.8f, 20f);
                UIManager.I?.Thought("O Brandt joga a arma longe e se ajoelha. \"Chega! Chega... eu me rendo.\"", 5f);
                AudioManager.I?.Sting(SoundBank.I.StingDiscover, 0.6f);
            }
            AshfordFollow();
            SiegeUpdate();
            if (F("c3_brief") && !F("c3_ashford_seen") && P != null && P.transform.position.x > WorldMap.Bridge.x + 20f)
            {
                GameEvents.SetFlag("c3_ashford_seen");
                UIManager.I?.Banner("ASHFORD", "Território de Ninguém", "Do outro lado do rio Ash, ninguém conhece você. Ainda.");
            }
        }

        /// <summary>Rosa walks with Harper while being escorted to the Ashford station.</summary>
        void AshfordFollow()
        {
            if (!F("rosa_escort") || F("rosa_at_station") || rosaNpc == null || P == null || rosaNpc.talk.talking) return;
            Vector3 pp = P.transform.position, rp = rosaNpc.transform.position;
            float d = Ext.FlatDistance(pp, rp);
            if (d > 2.6f) rosaNpc.WalkTo(pp - (pp - rp).normalized * 1.8f);
            if (d > 45f) rosaNpc.Teleport(Floor(pp - P.transform.forward * 2f), P.transform.eulerAngles.y);
        }
    }

    /// <summary>A reusable story interaction (not consumed): shown while <see cref="available"/> holds.</summary>
    public class StorySpot : Interactable
    {
        public Func<bool> available;
        public Action act;
        public override bool CanInteract => base.CanInteract && (available == null || available());
        public override string Prompt => prompt;
        public override void Interact(PlayerController p) { if (CanInteract) act?.Invoke(); }

        public static StorySpot Create(Transform parent, Vector3 pos, string prompt, float size, Func<bool> available, Action act)
        {
            var go = new GameObject("Story_" + prompt);
            go.transform.SetParent(parent, true);
            go.transform.position = pos;
            var s = go.AddComponent<StorySpot>();
            s.prompt = prompt; s.available = available; s.act = act;
            s.EnsureTrigger(Vector3.one * size);
            Glint.Attach(go.transform, Vector3.up * 0.15f);
            return s;
        }

        void Update()
        {
            var g = transform.childCount > 0 ? transform.GetChild(0) : null;
            if (g != null) g.gameObject.SetActive(available == null || available());
        }
    }
}
