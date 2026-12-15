using System;
using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Chapter 2 — "As contas de Vernon Blake": after the Route 9 gang falls, a loan shark who buys the county's debts
    /// is squeezing Blackwood. Five investigation missions (a missing family, a death behind the bar, a missing hunter,
    /// arson at a farm, the raid on the warehouse) plus the optional, ambiguous legend of the lights on the lake.
    /// Every NPC placement is derived from flags (<see cref="RestoreChapter2"/>), so saves load at any point.
    /// </summary>
    public partial class MissionManager
    {
        const string H = StoryContent.PlayerName, Ruth = StoryContent.Sheriff, Hank = StoryContent.Bartender;
        const string Earl = "Earl Parrish", June = "June Parrish", Amos = "Amos Kerr", Vernon = "Vernon Blake",
            Otis = "Otis Whitaker", Wade = "Wade Colter", Cody = "Cody Briggs", Bud = "Bud Carter", Joe = "Joe Whitaker";

        NpcCharacter earlNpc, juneNpc, amosNpc, vernonNpc, otisNpc, wadeNpc, codyBody, budNpc, joeNpc;
        readonly List<ExamineSpot> c2Spots = new List<ExamineSpot>();
        static DialogueLine L(string s, string t) => new DialogueLine(s, t);
        static bool F(string f) => GameEvents.Has(f);
        bool InquiryBusy => UIManager.I != null && UIManager.I.InquiryOpen;
        bool DialogueBusy => UIManager.I != null && UIManager.I.DialogueOpen;

        // ------------------------------------------------------------------ cases and evidence

        internal static void DefineChapter2Cases()
        {
            if (Cases.Get("parrish") != null) return;
            Cases.DefineCase("parrish", "A Família da Rota 9", "Uma perua branca abandonada no acostamento oeste da Rota 9. Earl e June Parrish, de passagem por Blackwood, sumiram.");
            Cases.DefineEvidence("p_tire", "parrish", "Pneu cortado", "O pneu dianteiro da perua foi cortado a faca, de lado. Não foi furo: alguém quis que os Parrish não saíssem do condado.");
            Cases.DefineEvidence("p_keytag", "parrish", "Chaveiro do Motel Estrela", "Chaveiro de plástico com o número 4, esquecido no porta-luvas da perua.");
            Cases.DefineEvidence("p_note", "parrish", "Nota promissória", "Earl Parrish deve 3.000 dólares à Blake & Crédito. Juros de 20% ao mês. Assinada por Vernon Blake.");
            Cases.DefineEvidence("p_register", "parrish", "Livro de hóspedes do motel", "A página do dia 14 foi arrancada, mas a caneta marcou a folha de baixo: \"E. Parrish e esposa — quarto 4\".");

            Cases.DefineCase("bar", "Morte Atrás do Cervo Negro", "Cody Briggs, cobrador de Vernon Blake, foi encontrado morto no beco atrás do bar.");
            Cases.DefineEvidence("b_bottle", "bar", "Garrafa quebrada", "Garrafa de Old Crow quebrada, com sangue no gargalo. No caderno de fiado do Hank, um único freguês pede Old Crow: Bud Carter.");
            Cases.DefineEvidence("b_flannel", "bar", "Retalho de flanela", "Preso num prego da cerca do beco: xadrez vermelho e preto, gasto, de manga de camisa.");
            Cases.DefineEvidence("b_page", "bar", "Página do caderno de cobrança", "No bolso do Cody: \"Parrish — 3.000 (pneu feito). Carter — 800, ÚLTIMO AVISO, falar da filha. Whitaker — 5.200, V.B. resolve.\"");
            Cases.DefineEvidence("b_knife", "bar", "Canivete do Cody", "Canivete aberto embaixo da caçamba, a meio metro da mão do morto. Lâmina limpa: ele sacou, mas não chegou a usar.");
            Cases.DefineEvidence("b_hank", "bar", "Depoimento do Hank", "Cody e Bud discutiram no balcão às 23h20. Cody saiu pelos fundos às 23h30; Bud foi atrás. Earl Parrish tinha ido embora às 22h30.");

            Cases.DefineCase("amos", "O Caçador que Não Voltou", "Amos Kerr, caçador do norte do lago, saiu há três dias e não voltou. Ele tinha algo para contar à xerife.");
            Cases.DefineEvidence("a_journal", "amos", "Diário de Amos Kerr", "\"Noite do dia 11. Caminhonete branca na estrada dos Whitaker, sem farol. Dois homens com galões. Fumaça no galpão meia hora depois. Contar pra xerife amanhã.\"");
            Cases.DefineEvidence("a_lock", "amos", "Fechadura arrombada", "A porta da cabana foi forçada com pé de cabra. Procuraram alguma coisa — e não acharam o diário, escondido no colchão.");
            Cases.DefineEvidence("a_casing", "amos", "Cápsula calibre .38", "Cápsula de revólver na trilha da grota. Amos caça com um rifle .30-06: não era dele.");
            Cases.DefineEvidence("a_testimony", "amos", "Depoimento de Amos Kerr", "Wade Colter dirigia a caminhonete branca na noite do incêndio. Dois dias depois, Wade e Cody o empurraram na Grota do Corvo.");

            Cases.DefineCase("whitaker", "Fogo na Fazenda Whitaker", "O galpão de Otis Whitaker queimou e três bezerros morreram envenenados. Otis está pronto para fazer justiça com as próprias mãos.");
            Cases.DefineEvidence("o_shed", "whitaker", "Galpão incendiado", "Cheiro de querosene. O fogo começou na porta, de fora para dentro: incêndio criminoso.");
            Cases.DefineEvidence("o_trough", "whitaker", "Caixa de estricnina", "Caixa vazia de veneno de rato atrás do bebedouro, com a etiqueta de preço da Mercearia Hollis.");
            Cases.DefineEvidence("o_can", "whitaker", "Lata de querosene", "Lata de 20 litros jogada na vala, com o carimbo \"PROPRIEDADE BLAKE & CRÉDITO\".");
            Cases.DefineEvidence("o_ledger", "whitaker", "Caderno de vendas da Dorothy", "Dia 12: duas caixas de estricnina para Wade Colter, \"pros ratos do motel\".");

            Cases.DefineCase("dividas", "As Contas de Vernon Blake", "Vernon Blake compra as dívidas do condado inteiro. Quem não paga perde mais do que dinheiro.");
            Cases.DefineEvidence("v_ledger", "dividas", "Livro-caixa de Blake", "Todas as dívidas do condado, com anotações a lápis: \"W.C. — galpão, 200\"; \"C.B. e W.C. — grota, 300\".");
            Cases.DefineEvidence("v_map", "dividas", "Mapa da Rodovia 41", "Projeto estadual da nova rodovia, passando pela Fazenda Whitaker. A lápis: \"Comprar até março. O estado paga dez vezes.\"");
            Cases.DefineEvidence("v_cash", "dividas", "Cofre de notas promissórias", "Dinheiro vivo e notas promissórias de metade da cidade, presas com elástico, por família.");

            Cases.DefineCase("luzes", "As Luzes do Lago Silencioso (extra)", "Há quem jure ver luzes andando sobre a água do lago nas noites sem lua.");
            Cases.DefineEvidence("l_lantern", "luzes", "Lanterna nos juncos", "Uma lanterna a querosene amarrada num poste no meio dos juncos, apagada. Quem pendurou queria ser vista de longe.");
            Cases.DefineEvidence("l_still", "luzes", "Alambique escondido", "Um alambique de cobre e garrafas sem rótulo. Alguém destila uísque aqui à noite, longe dos olhos da xerife.");
            Cases.DefineEvidence("l_track", "luzes", "Pegadas na lama", "Pegadas que saem da água e somem depois de três passos. Pés descalços, compridos demais. Deve ser o barro... deve ser.");
        }

        // ------------------------------------------------------------------ cast and examine spots

        void SetupChapter2()
        {
            DefineChapter2Cases();
            Vector3 Motel(float x, float y, float z) => R.motelOffice != null ? R.motelOffice.TransformPoint(new Vector3(x, y, z)) : WorldMap.Ground(WorldMap.Motel, y);
            Vector3 Wh(float x, float z, float y = 0.4f) => WorldMap.Ground(WorldMap.Whitaker + new Vector2(x, z), y);

            wadeNpc = StoryNpc(Motel(1.8f, 0f, 0.5f), (R.motelOffice != null ? R.motelOffice.eulerAngles.y : 0f) + 180f, Wade);
            juneNpc = StoryNpc(RoomPos(), 0f, June, true); juneNpc.baseMood = Mood.Afraid; juneNpc.baseMoodAmount = 0.5f;
            earlNpc = StoryNpc(R.parrishCar + new Vector3(0f, 0f, 2.6f), 180f, Earl); earlNpc.baseMood = Mood.Sad; earlNpc.baseMoodAmount = 0.6f;
            codyBody = StoryNpc(BarAlley(2.5f, 8.6f), 0f, Cody); codyBody.civilian = false;
            amosNpc = StoryNpc(R.ravine, 40f, Amos); amosNpc.baseMood = Mood.Pain; amosNpc.baseMoodAmount = 0.6f;
            otisNpc = StoryNpc(Wh(6f, -4f, 0f), 200f, Otis); otisNpc.baseMood = Mood.Angry; otisNpc.baseMoodAmount = 0.7f;
            vernonNpc = StoryNpc(R.warehouse != null ? R.warehouse.TransformPoint(new Vector3(2.2f, 0.2f, -2.6f)) : WorldMap.Ground(WorldMap.Warehouse), 0f, Vernon);
            foreach (var n in new[] { wadeNpc, juneNpc, earlNpc, codyBody, amosNpc, otisNpc, vernonNpc }) n.gameObject.SetActive(false);

            // the Parrish station wagon
            Vector3 Car(float x, float y, float z) => R.parrishCar + Quaternion.Euler(0f, 92.6f, 0f) * new Vector3(x, y, z);
            Func<bool> onCase = () => F("c2p_brief");
            c2Spots.Add(ExamineSpot.Create(null, Car(-0.95f, 0.4f, 1.5f), "Examinar o pneu dianteiro", "p_tire",
                "Um corte limpo, de lado, na banda do pneu. Faca. Ninguém fura um pneu assim numa estrada de terra.", 1.3f, onCase));
            c2Spots.Add(ExamineSpot.Create(null, Car(0.45f, 1.05f, 0.5f), "Abrir o porta-luvas", "p_keytag",
                "Mapas rodoviários do Tennessee, uma foto de casamento... e um chaveiro de motel. \"Motel Estrela — 4\".", 1.3f, onCase));
            c2Spots.Add(ExamineSpot.Create(null, Car(0.4f, 1.05f, -0.8f), "Examinar a pasta no banco de trás", "p_note",
                "Uma nota promissória: três mil dólares para a Blake & Crédito, juros de vinte por cento ao mês. Isso não é empréstimo, é corda no pescoço.", 1.3f, onCase));
            c2Spots.Add(ExamineSpot.Create(null, Motel(0.5f, 1.05f, -0.6f), "Examinar o livro de hóspedes", "p_register",
                "Arrancaram a página do dia 14. Mas a caneta marcou a folha de baixo: \"E. Parrish e esposa — quarto 4\".", 1.2f, () => F("c2p_motel")));

            // the alley behind the bar
            Func<bool> barCase = () => F("c2b_started") && !F("mission_done_c2_bar");
            c2Spots.Add(ExamineSpot.Create(null, BarAlley(1.0f, 9.4f, 0.2f), "Examinar a garrafa quebrada", "b_bottle",
                "Old Crow. Gargalo sujo de sangue. O Hank vive reclamando que só um freguês bebe essa porcaria.", 1.2f, barCase));
            c2Spots.Add(ExamineSpot.Create(null, BarAlley(-3f, 10.2f, 1.0f), "Examinar o prego da cerca", "b_flannel",
                "Um retalho de flanela xadrez, vermelho e preto, preso no prego. Alguém passou rasgando por aqui com pressa.", 1.2f, barCase));
            c2Spots.Add(ExamineSpot.Create(null, BarAlley(2.5f, 8.6f, 0.4f), "Revistar o corpo", "b_page",
                "Cody Briggs. Golpe na têmpora, nuca aberta na quina da caçamba. No bolso, uma página arrancada de um caderno de cobrança.", 1.4f, barCase));
            c2Spots.Add(ExamineSpot.Create(null, BarAlley(3.8f, 9.6f, 0.15f), "Olhar embaixo da caçamba", "b_knife",
                "Um canivete aberto, lâmina limpa. O Cody sacou a faca... e não teve tempo de usar.", 1.2f, barCase));

            // Amos's cabin and the trail to the ravine
            Func<bool> amosCase = () => F("c2a_started");
            Vector3 Cab(float x, float y, float z) => R.hunterCabin != null ? R.hunterCabin.TransformPoint(new Vector3(x, y, z)) : WorldMap.Ground(WorldMap.HunterCabin, y);
            c2Spots.Add(ExamineSpot.Create(null, Cab(0.8f, 1.0f, -3.4f), "Examinar a porta", "a_lock",
                "Marcas de pé de cabra no batente. Arrombaram a porta e reviraram tudo.", 1.3f, amosCase));
            c2Spots.Add(ExamineSpot.Create(null, Cab(-2.3f, 0.6f, 1.6f), "Examinar o colchão", "a_journal",
                "Um diário costurado dentro do colchão. A última anotação é do dia 11: caminhonete branca, galões, fumaça no galpão dos Whitaker.", 1.3f, amosCase));
            Vector2 tr = Vector2.Lerp(WorldMap.HunterCabin, WorldMap.Ravine, 0.45f);
            c2Spots.Add(ExamineSpot.Create(null, WorldMap.Ground(tr, 0.2f), "Examinar o brilho na trilha", "a_casing",
                "Uma cápsula de .38 entre as folhas. O Amos caça com um .30-06. Alguém atirou nele — ou para assustá-lo.", 1.3f, amosCase));

            // the Whitaker farm and Dorothy's sales book
            Func<bool> farmCase = () => F("c2o_started");
            c2Spots.Add(ExamineSpot.Create(null, Wh(-16f, -6f, 0.5f), "Examinar o galpão queimado", "o_shed",
                "Querosene. O fogo começou na porta e correu para dentro. Isso não foi lampião esquecido.", 2.2f, farmCase));
            c2Spots.Add(ExamineSpot.Create(null, Wh(12.6f, -11.3f, 0.3f), "Examinar atrás do bebedouro", "o_trough",
                "Uma caixa vazia de estricnina, com a etiqueta de preço da Mercearia Hollis. Envenenaram a água dos bezerros.", 1.3f, farmCase));
            c2Spots.Add(ExamineSpot.Create(null, Wh(2f, -23f, 0.3f), "Examinar a lata na vala", "o_can",
                "Uma lata de querosene de vinte litros. Carimbo na lateral: \"PROPRIEDADE BLAKE & CRÉDITO\". Nem se deram ao trabalho de raspar.", 1.3f, farmCase));
            if (R.store != null)
                c2Spots.Add(ExamineSpot.Create(null, R.store.TransformPoint(new Vector3(1.5f, 1.0f, -5f)), "Examinar o caderno de vendas", "o_ledger",
                    "Dia 12: duas caixas de estricnina. Comprador: Wade Colter. \"Pros ratos do motel\", anotou a Dorothy.", 1.2f, () => F("c2o_store")));

            // Blake's office
            Func<bool> whCase = () => F("warehouse_cleared");
            Vector3 Wa(float x, float y, float z) => R.warehouse != null ? R.warehouse.TransformPoint(new Vector3(x, y, z)) : WorldMap.Ground(WorldMap.Warehouse, y);
            c2Spots.Add(ExamineSpot.Create(null, Wa(3.6f, 0.9f, -1.2f), "Examinar o livro-caixa", "v_ledger",
                "Todas as dívidas do condado. E, a lápis, na letra do Blake: \"W.C. — galpão, 200\". \"C.B. e W.C. — grota, 300\".", 1.3f, whCase));
            c2Spots.Add(ExamineSpot.Create(null, Wa(5.5f, 1.3f, -3.2f), "Examinar o arquivo", "v_map",
                "O projeto da Rodovia 41, com a Fazenda Whitaker circulada. \"Comprar até março. O estado paga dez vezes.\" Aí está o motivo.", 1.3f, whCase));
            c2Spots.Add(ExamineSpot.Create(null, Wa(-2.6f, 1.0f, 2.6f), "Examinar o cofre atrás das caixas", "v_cash",
                "Dinheiro vivo e as notas promissórias de metade de Blackwood, presas com elástico. Parrish, Carter, Whitaker, Dunn...", 1.3f, whCase));

            // the lights on the lake (optional)
            if (R.lakeLights != Vector3.zero)
            {
                Func<bool> lights = () => F("luzes_started");
                Vector3 Lk(float x, float z, float y) => WorldMap.Ground(new Vector2(R.lakeLights.x + x, R.lakeLights.z + z), y);
                c2Spots.Add(ExamineSpot.Create(null, Lk(-3f, -2f, 1.4f), "Examinar o poste nos juncos", "l_lantern",
                    "Uma lanterna a querosene amarrada num poste. Apagada, mas o vidro ainda está morno.", 1.4f, lights));
                c2Spots.Add(ExamineSpot.Create(null, Lk(6f, 4f, 0.8f), "Examinar a lona escondida", "l_still",
                    "Debaixo da lona, um alambique de cobre e duas caixas de garrafas sem rótulo. Uísque clandestino.", 1.6f, lights));
                c2Spots.Add(ExamineSpot.Create(null, Lk(0f, -6f, 0.2f), "Examinar as pegadas na margem", "l_track",
                    "Pegadas descalças que saem da água... e somem depois de três passos. Compridas demais para um pé de gente.", 1.4f, lights));
            }
        }

        Vector3 RoomPos(float dx = 0f)
            => R.motelRooms != null ? R.motelRooms.TransformPoint(new Vector3(6.2f + dx, 0.2f, 0.2f)) : WorldMap.Ground(WorldMap.Motel);
        Vector3 BarAlley(float x, float z, float y = 0f)
            => R.bar != null ? R.bar.TransformPoint(new Vector3(x, y, z)) : WorldMap.Ground(WorldMap.Bar, y);
        float MotelYaw => R.motelRooms != null ? R.motelRooms.eulerAngles.y : 0f;

        static void Show(NpcCharacter n, bool on) { if (n != null && n.gameObject.activeSelf != on) n.gameObject.SetActive(on); }

        /// <summary>Where the chapter 2 cast stands, derived from the flags (new game, mission steps and saves alike).</summary>
        void PlaceChapter2Cast()
        {
            if (wadeNpc == null || juneNpc == null || earlNpc == null) return;
            bool parrishAtStation = F("parrish_station");
            Show(wadeNpc, F("c2p_brief") && !F("wade_arrested"));
            if (F("wade_arrested") && wadeNpc != null)
            {
                Show(wadeNpc, true);
                wadeNpc.Teleport(Floor(Station(-1.0f, 4.6f)), StationYaw);
                wadeNpc.SetLines(() => new[] { L(Wade, "Já falei tudo, investigador. Só espero que o Sr. Blake não saiba que fui eu.") });
            }
            Show(juneNpc, F("c2p_brief"));
            Show(earlNpc, F("june_talked"));
            if (F("parrish_decided"))
            {
                if (parrishAtStation)
                {
                    juneNpc.Teleport(Floor(Station(-1.4f, -4.4f)), StationYaw + 180f);
                    earlNpc.Teleport(Floor(Station(0.4f, -4.4f)), StationYaw + 180f);
                }
                else
                {
                    juneNpc.Teleport(Floor(RoomPos()), MotelYaw + 180f);
                    earlNpc.Teleport(Floor(RoomPos(-1.2f)), MotelYaw + 160f);
                }
            }
            if (F("mission_done_c2_blake"))
            {
                juneNpc.baseMood = earlNpc.baseMood = Mood.Smile; juneNpc.baseMoodAmount = earlNpc.baseMoodAmount = 0.4f;
                juneNpc.SetLines(() => new[] { L(June, "O Earl quer ficar. Diz que um condado com uma xerife como a Ruth e um investigador como você é lugar pra criar filho.") });
                earlNpc.SetLines(() => new[] { L(Earl, "A serraria do Otis está contratando. Acho que a gente fica, investigador. Obrigado por tudo.") });
            }

            Show(codyBody, F("c2b_started") && !F("mission_done_c2_bar"));
            if (codyBody != null && codyBody.gameObject.activeSelf && codyBody.human != null && !codyBody.human.Dead) codyBody.human.Die();
            if (codyBody != null && codyBody.talk != null) codyBody.talk.enabled = false;

            Show(amosNpc, F("c2a_ravine"));
            if (amosNpc != null)
            {
                if (F("amos_rescued")) { amosNpc.SetCrouched(false); amosNpc.Teleport(Floor(R.hunterCabin != null ? R.hunterCabin.TransformPoint(new Vector3(-0.6f, 0.2f, -4.6f)) : WorldMap.Ground(WorldMap.HunterCabin)), 200f); }
                else amosNpc.SetCrouched(true);
                if (F("amos_rescued")) amosNpc.SetLines(() => new[] { L(Amos, F("mission_done_c2_blake")
                    ? "O Blake atrás das grades e eu com a perna inteira. Passa aqui no outono que eu te ensino a caçar alce."
                    : "A perna vai sarar. O que não sara é saber que o Blake manda gente empurrar velho em grota. Pega ele, investigador.") });
            }

            Show(otisNpc, F("c2o_started"));
            if (otisNpc != null && F("otis_jailed")) otisNpc.Teleport(Floor(Station(1.8f, 4.6f)), StationYaw);
            if (otisNpc != null && F("otis_decided") && !F("otis_jailed"))
                otisNpc.SetLines(() => new[] { L(Otis, F("mission_done_c2_blake")
                    ? "A rodovia vai passar aqui de qualquer jeito. Mas quem vai vender a terra pro estado sou eu, não aquele abutre."
                    : F("otis_calm") ? "Eu guardei a espingarda. Mas se a lei falhar, investigador, eu desenterro ela." : "Eu vou junto. Quero ver a cara dele quando a porta cair.") });

            Show(vernonNpc, F("warehouse_cleared"));
            if (vernonNpc != null && F("blake_confessed"))
            {
                vernonNpc.Teleport(Floor(Station(3.6f, 4.6f)), StationYaw);
                vernonNpc.SetLines(() => new[] { L(Vernon, "Meu advogado chega de Tulsa amanhã. Aproveite enquanto pode, investigador.") });
            }

            if (F("parrish_decided") && !F("mission_done_c2_blake"))
            {
                earlNpc.SetLines(() => new[] { L(Earl, F("mission_done_c2_bar") ? "Eu fui ao bar pedir prazo, não pra matar ninguém. Obrigado por acreditar em mim."
                    : F("c2b_started") ? "O Cody morto? Eu juro: saí do bar às dez e meia e ele estava vivo, rindo da minha cara. A June viu eu chegar às onze."
                    : "A gente fica quieto até isso acabar, investigador. Obrigado.") }, AskEarl);
                juneNpc.SetLines(() => new[] { L(June, F("c2b_started") && !F("mission_done_c2_bar") ? "O Earl voltou às onze e não saiu mais. Eu fiquei acordada a noite inteira, olhando pela janela."
                    : "O Earl está comigo. É a primeira noite que a gente dorme em semanas.") });
            }

            if (F("warehouse_open") && R.warehouseGate != null)
            {
                R.warehouseGate.locked = false;
                if (R.warehouseGate.partner != null) R.warehouseGate.partner.locked = false;
            }
        }

        void AskEarl()
        {
            if (!F("c2b_started") || F("mission_done_c2_bar") || Cases.Heard("earl_bar")) return;
            Cases.Hear("earl_bar", "bar", Earl, "Foi ao bar às 22h pedir mais prazo ao Cody. Saiu às 22h30; o Cody ficou rindo no balcão.");
            Cases.Hear("june_earl", "bar", June, "Earl voltou ao quarto às 23h e não saiu mais. Ela ficou acordada a noite toda.");
            GameEvents.SetFlag("earl_heard");
        }

        void RestoreChapter2()
        {
            if (F("bud_charged") || F("bud_selfdefense"))
            {
                budNpc = TownLife.I != null ? TownLife.I.Claim("Bud") : null;
                PlaceBud();
            }
            PlaceChapter2Cast();
        }

        void PlaceBud()
        {
            if (budNpc == null) return;
            if (F("bud_charged"))
            {
                budNpc.Teleport(Floor(Station(-3.6f, 2.4f)), StationYaw);
                budNpc.SetLines(() => new[] { L(Bud, "Eu sei o que eu fiz. Só cuida pra que ninguém cobre nada da minha filha.") });
            }
            else if (F("bud_selfdefense"))
            {
                budNpc.Teleport(Floor(BarAlley(-4f, -8.5f)), 0f);
                budNpc.SetLines(() => new[] { L(Bud, "A juíza aceitou legítima defesa. Eu vou carregar aquela noite pro resto da vida, investigador... mas carrego em casa, com a minha filha.") });
            }
        }

        // ------------------------------------------------------------------ the lights on the lake (optional, ambiguous)

        void Chapter2Update()
        {
            if (!F("luzes_started") && R.lakeLights != Vector3.zero && DayNight.I != null && DayNight.I.IsNight && Near(R.lakeLights, 40f))
            {
                GameEvents.SetFlag("luzes_started");
                Cases.Open("luzes");
                AudioManager.I?.Sting(SoundBank.I.StingDiscover, 0.6f);
                UIManager.I?.Thought("Uma luz amarela balançando sobre os juncos... e depois outra, mais longe, em cima da água. A lenda das luzes do lago. Vamos ver de perto.", 6f);
            }
            if (F("luzes_started") && !F("luzes_done") && Cases.Has("l_lantern") && Cases.Has("l_still") && Cases.Has("l_track") && !InquiryBusy)
            {
                GameEvents.SetFlag("luzes_done");
                UIManager.I?.ShowDeduction(new[]
                {
                    new Deduction
                    {
                        title = "CASO EXTRA — AS LUZES DO LAGO", caseId = "luzes", anyAnswer = true,
                        question = "O que são, afinal, as luzes sobre o lago?",
                        options = new[] { "Contrabandistas de uísque sinalizando com lanternas", "Gás do pântano pegando fogo sozinho (fogo-fátuo)", "Não sei. E talvez seja melhor não saber." },
                        onChoice = i =>
                        {
                            string[] res =
                            {
                                "As luzes eram lanternas de quem destila uísque nos juncos e sinaliza para os barcos. As pegadas... ficam sem explicação.",
                                "Gás do pântano, aceso pelas lanternas do alambique. Uma explicação razoável — menos para as pegadas.",
                                "Lanterna, alambique e pegadas que ninguém explica. Algumas perguntas o condado guarda para si.",
                            };
                            Cases.Solve("luzes", res[Mathf.Clamp(i, 0, 2)]);
                            if (i == 0) GameEvents.SetFlag("luzes_moonshine");
                        },
                    },
                }, () =>
                {
                    Give(10, 1);
                    UIManager.I?.Banner("CASO EXTRA ENCERRADO", "As Luzes do Lago Silencioso", "Recompensa: +10 munições, +1 kit médico");
                });
            }
        }

        // ------------------------------------------------------------------ missions

        void BuildChapter2Missions()
        {
            Vector3 car = R.parrishCar != Vector3.zero ? R.parrishCar : WorldMap.Ground(WorldMap.ParrishCar);
            Vector3 motel = WorldMap.Ground(WorldMap.Motel);
            Vector3 alley = BarAlley(2.5f, 8.6f);
            Vector3 farm = WorldMap.Ground(WorldMap.Whitaker);
            Vector3 wh = WorldMap.Ground(WorldMap.Warehouse);
            Vector3? Spot(string ev) { foreach (var sp in c2Spots) if (sp != null && sp.evidenceId == ev && sp.CanInteract) return sp.transform.position + Vector3.up * 0.5f; return null; }
            Vector3? First(params string[] evs) { foreach (var e in evs) { var p = Spot(e); if (p.HasValue) return p; } return null; }
            int Count(params string[] evs) { int n = 0; foreach (var e in evs) if (Cases.Has(e)) n++; return n; }

            // ---------------- c2_parrish: the family of Route 9
            var m = new Mission
            {
                id = "c2_parrish", title = "A Família da Rota 9",
                summary = "Capítulo 2. Uma perua de placa do Tennessee foi achada abandonada no acostamento oeste da Rota 9. O casal Parrish sumiu.",
                rewardText = "+15 munições, +1 kit médico",
                reward = () => Give(15, 1),
            };
            m.steps.Add(new MissionStep
            {
                text = "Fale com a xerife Ruth na delegacia",
                marker = () => SheriffMarker,
                enter = () => R.sheriff.SetLines(() => new[]
                {
                    L(Ruth, "Harper. Achei que a gente ia ter uma semana de paz... Um caminhoneiro achou uma perua branca abandonada no acostamento da Rota 9, lá no oeste."),
                    L(Ruth, "Placa do Tennessee. Registrada no nome de Earl Parrish. Portas abertas, malas no banco. Nem sinal do casal."),
                    L(H, "Depois de duas semanas com a quadrilha do Lyle, você acha que é coincidência?"),
                    L(Ruth, "Eu acho que nesta cidade ninguém some sem motivo. Vá até a perua. Eu cuido do rádio."),
                }, () => { if (!F("c2p_brief")) { GameEvents.SetFlag("c2p_brief"); Cases.Open("parrish"); PlaceChapter2Cast(); } }),
                done = () => F("c2p_brief"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Examine a perua abandonada na Rota 9 (oeste)",
                progress = () => "(" + Count("p_tire", "p_keytag", "p_note") + "/3)",
                marker = () => First("p_tire", "p_keytag", "p_note") ?? car + Vector3.up * 2f,
                checkpoint = StationDoor, checkpointYaw = StationYaw + 180f,
                enter = () => { GameEvents.SetFlag("c2p_brief"); PlaceChapter2Cast(); },
                done = () => Count("p_tire", "p_keytag", "p_note") >= 3,
            });
            m.steps.Add(new MissionStep
            {
                text = "Vá ao Motel Estrela: examine o livro de hóspedes e interrogue o recepcionista",
                progress = () => Cases.Contradicted("wade_guests") ? "(mentira exposta)" : Cases.Has("p_register") ? "(livro examinado)" : "",
                marker = () => Spot("p_register") ?? Above(wadeNpc),
                checkpoint = WorldMap.Ground(WorldMap.ParrishCar + new Vector2(6f, 4f)), checkpointYaw = 90f,
                enter = () =>
                {
                    GameEvents.SetFlag("c2p_motel");
                    PlaceChapter2Cast();
                    UIManager.I?.Thought("Um pneu cortado, uma dívida de agiota e um chaveiro de motel. Alguém quis prender os Parrish em Blackwood.");
                    if (wadeNpc != null) wadeNpc.SetLines(() => new[] { L(Wade, "Boa noite. Quarto? Temos vagas. Sempre temos vagas.") }, () => UIManager.I?.ShowInterrogation(WadeParrishInterrogation()));
                },
                done = () => Cases.Contradicted("wade_guests") && !InquiryBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Fale com June Parrish no quarto 4",
                marker = () => Above(juneNpc),
                enter = () =>
                {
                    if (wadeNpc != null) wadeNpc.SetLines(() => new[] { L(Wade, "Eu falei o que sabia. Agora me deixa trabalhar.") });
                    if (juneNpc != null) juneNpc.SetLines(() => new[]
                    {
                        L(June, "Não chega perto! Quem... quem mandou você? Foi o Blake?"),
                        L(H, "Investigador Harper, polícia estadual. Ninguém me mandou além da xerife. Vocês estão bem?"),
                        L(June, "Bem? Cortaram o pneu do carro no meio da estrada. Um homem de chapéu cinza disse que a gente só sai do condado quando o Earl pagar."),
                        L(June, "O Earl trabalhou na serraria daqui dois anos atrás. Pegou dinheiro com o Blake quando o pai dele adoeceu. A dívida dobrou, triplicou..."),
                        L(June, "Ontem à noite ele foi até o bar pedir mais prazo pro cobrador, um tal de Cody. Voltou às onze, branco. Disse que o Cody riu da cara dele."),
                        L(June, "Hoje de manhã ele foi a pé até a perua, tentar trocar o pneu. Já devia ter voltado..."),
                    }, () => { GameEvents.SetFlag("june_talked"); Cases.Hear("june_story", "parrish", June, "Earl foi ao bar pedir prazo ao cobrador Cody Briggs; voltou às 23h. Hoje cedo foi trocar o pneu da perua."); PlaceChapter2Cast(); });
                },
                done = () => F("june_talked"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Encontre Earl Parrish na perua e decida como proteger o casal",
                marker = () => Above(earlNpc),
                checkpoint = WorldMap.Ground(WorldMap.Motel + new Vector2(0f, 14f)), checkpointYaw = 0f,
                enter = () =>
                {
                    PlaceChapter2Cast();
                    if (earlNpc != null && !F("parrish_decided")) earlNpc.SetLines(() => new[]
                    {
                        L(Earl, "Polícia? Graças a Deus. Ou não... depende de quem paga você."),
                        L(H, "A June está no motel, assustada. Me conte sobre o Blake."),
                        L(Earl, "Três mil viraram nove em dois anos. Os homens dele vieram em casa, no Tennessee. A gente estava indo embora pra Califórnia... aí cortaram o pneu."),
                        L(Earl, "Ontem eu implorei pro Cody. Ele só riu e disse que o Blake \"resolve\" quem não paga. Igual resolveu o velho Whitaker."),
                        L(H, "Vocês não vão ficar sozinhos nessa. Mas preciso saber onde vão estar."),
                    }, () =>
                    {
                        if (F("parrish_decided")) return;
                        UIManager.I?.ShowDeduction(new[]
                        {
                            new Deduction
                            {
                                title = "DECISÃO — OS PARRISH", caseId = "parrish", anyAnswer = true,
                                question = "Onde Earl e June Parrish ficam até tudo se resolver?",
                                options = new[] { "Na delegacia, sob a proteção da xerife", "No motel — vigiado, mas longe dos olhos de todos" },
                                onChoice = i =>
                                {
                                    GameEvents.SetFlag("parrish_decided");
                                    if (i == 0) { GameEvents.SetFlag("parrish_station"); Reputation.Change(2, "você protegeu os Parrish"); }
                                    else Reputation.Change(1, "você respeitou a escolha dos Parrish");
                                    PlaceChapter2Cast();
                                },
                            },
                        }, null);
                    });
                },
                done = () => F("parrish_decided") && !InquiryBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Relate o caso à xerife",
                marker = () => SheriffMarker,
                enter = () => R.sheriff.SetLines(() => new[]
                {
                    L(H, "Os Parrish estão vivos. Devem três mil — que viraram nove — a um tal de Vernon Blake. Os homens dele cortaram o pneu para o casal não fugir."),
                    L(Ruth, "Vernon Blake. A \"Blake & Crédito\". Compra a dívida de quem está afogado e cobra com juros de usura. Metade do condado deve pra ele."),
                    L(Ruth, "Nunca ninguém prestou queixa. Ninguém tem coragem. Anote tudo, Harper: com o Blake, a gente só tem uma chance."),
                }, () =>
                {
                    if (F("c2p_reported")) return;
                    GameEvents.SetFlag("c2p_reported");
                    Cases.Solve("parrish", "Earl e June Parrish estão vivos. A perua foi sabotada pelos cobradores de Vernon Blake para que o casal não deixasse o condado com a dívida.");
                    Cases.Open("dividas");
                    Cases.Note("dividas", "Os cobradores de Blake cortaram o pneu dos Parrish. Wade Colter, do motel, escondia o casal a mando dele.");
                }),
                done = () => F("c2p_reported"),
            });
            missions.Add(m);

            // ---------------- c2_bar: death behind the Black Stag
            m = new Mission
            {
                id = "c2_bar", title = "Morte Atrás do Cervo Negro",
                summary = "Cody Briggs, o cobrador de Vernon Blake, amanheceu morto no beco atrás do bar. Earl Parrish foi o último a ser visto discutindo com ele.",
                rewardText = "+20 munições",
                reward = () => Give(20, 0),
            };
            m.steps.Add(new MissionStep
            {
                text = "Vá ao beco atrás do Bar Cervo Negro",
                marker = () => alley + Vector3.up * 1.5f,
                enter = () =>
                {
                    GameEvents.SetFlag("c2b_started");
                    PlaceChapter2Cast();
                    UIManager.I?.Thought("A Ruth no rádio: o cobrador do Blake está morto atrás do bar. E todo mundo já está apontando para o Earl Parrish.");
                },
                done = () => Near(alley, 12f),
            });
            m.steps.Add(new MissionStep
            {
                text = "Examine a cena do crime",
                progress = () => "(" + Count("b_bottle", "b_flannel", "b_page", "b_knife") + "/4)",
                marker = () => First("b_page", "b_bottle", "b_knife", "b_flannel"),
                checkpoint = BarAlley(-4f, -9f), checkpointYaw = 0f,
                done = () => Count("b_bottle", "b_flannel", "b_page", "b_knife") >= 4,
            });
            m.steps.Add(new MissionStep
            {
                text = "Ouça o Hank e o casal Parrish",
                progress = () => "(" + ((Cases.Has("b_hank") ? 1 : 0) + (F("earl_heard") ? 1 : 0)) + "/2)",
                marker = () => !Cases.Has("b_hank") ? Above(R.bartender) : Above(earlNpc),
                enter = () =>
                {
                    PlaceChapter2Cast();
                    R.bartender.SetLines(() => new[]
                    {
                        L(Hank, "O Cody? Bebia de graça porque ninguém tinha coragem de cobrar dele. Ontem ele chegou às nove."),
                        L(Hank, "O tal Parrish veio às dez, falou baixinho com ele, o Cody riu alto. O Parrish saiu às dez e meia, de cabeça baixa."),
                        L(Hank, "Lá pelas onze e vinte o Cody e o Bud Carter bateram boca no balcão. O Cody falou alguma coisa da filha do Bud... o Bud ficou vermelho."),
                        L(Hank, "Onze e meia o Cody saiu pelos fundos. E o Bud... saiu logo atrás. Pela mesma porta."),
                    }, () =>
                    {
                        if (Cases.Collect("b_hank")) Cases.Hear("hank_cody", "bar", Hank, "Cody saiu pelos fundos às 23h30, depois de discutir com Bud Carter. Bud saiu logo atrás. Earl Parrish já tinha ido embora às 22h30.");
                    });
                },
                done = () => Cases.Has("b_hank") && F("earl_heard"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Interrogue Bud Carter e exponha as mentiras",
                progress = () => Cases.Contradicted("bud_home") && Cases.Contradicted("bud_cody") ? "(2/2 — encerre a conversa)" : "(" + ((Cases.Contradicted("bud_home") ? 1 : 0) + (Cases.Contradicted("bud_cody") ? 1 : 0)) + "/2)",
                marker = () => Above(budNpc),
                enter = () =>
                {
                    BartenderDefault();
                    budNpc = TownLife.I != null ? TownLife.I.Claim("Bud") : null;
                    if (budNpc == null) { GameEvents.SetFlag("bud_confessed"); return; }
                    budNpc.Teleport(Floor(BarAlley(-4f, -8.5f)), 0f);
                    budNpc.baseMood = Mood.Afraid; budNpc.baseMoodAmount = 0.4f;
                    var it = BudInterrogation();
                    budNpc.SetLines(() => new[] { L(Bud, "Investigador. Veio por causa do Cody, né? Todo mundo tá falando.") }, () => UIManager.I?.ShowInterrogation(it));
                },
                done = () => F("bud_confessed") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Apresente sua conclusão à xerife",
                marker = () => SheriffMarker,
                enter = () =>
                {
                    if (budNpc != null) budNpc.SetLines(() => new[] { L(Bud, "Eu vou esperar aqui. Não vou fugir de novo.") });
                    R.sheriff.SetLines(() => new[] { L(Ruth, "A cidade inteira jura que foi o forasteiro. O que você tem, Harper?") }, () =>
                    {
                        if (F("bar_solved")) return;
                        UIManager.I?.ShowDeduction(BarDeduction(), () =>
                        {
                            GameEvents.SetFlag("bar_solved");
                            Cases.Solve("bar", F("bud_charged")
                                ? "Bud Carter matou Cody Briggs com uma garrafada no beco e fugiu. Responderá por homicídio. Earl Parrish era inocente."
                                : "Bud Carter golpeou Cody Briggs, que o ameaçava com um canivete e havia ameaçado sua filha. Registrado como legítima defesa. Earl Parrish era inocente.");
                            Cases.Note("dividas", "A página de cobrança do Cody: \"Whitaker — 5.200, V.B. resolve\". O que o Blake \"resolve\" na Fazenda Whitaker?");
                            PlaceBud();
                            PlaceChapter2Cast();
                        });
                    });
                },
                done = () => F("bar_solved") && !InquiryBusy,
            });
            missions.Add(m);

            // ---------------- c2_amos: the hunter who did not come back
            m = new Mission
            {
                id = "c2_amos", title = "O Caçador que Não Voltou",
                summary = "Joe Whitaker está preocupado: o amigo Amos Kerr, caçador do norte do lago, sumiu há três dias. Amos queria contar algo à xerife.",
                rewardText = "+1 kit médico, +12 munições",
                reward = () => Give(12, 1),
            };
            m.steps.Add(new MissionStep
            {
                text = "Fale com Joe Whitaker no centro",
                marker = () => Above(joeNpc),
                enter = () =>
                {
                    joeNpc = TownLife.I != null ? TownLife.I.Claim("Joe") : null;
                    if (joeNpc == null) { GameEvents.SetFlag("c2a_started"); return; }
                    joeNpc.baseMood = Mood.Sad; joeNpc.baseMoodAmount = 0.5f;
                    joeNpc.SetLines(() => new[]
                    {
                        L(Joe, "Investigador! Ainda bem. O Amos Kerr, o caçador que mora na cabana ao norte do lago... saiu pra checar as armadilhas há três dias e não voltou."),
                        L(Joe, "Na véspera ele passou na fazenda do meu irmão, o Otis. Disse que tinha visto uma coisa na noite do incêndio e que ia contar pra xerife."),
                        L(Joe, "Nunca chegou na delegacia. O Amos conhece aquela mata como a palma da mão. Ele não se perde."),
                    }, () => { if (!F("c2a_started")) { GameEvents.SetFlag("c2a_started"); Cases.Open("amos"); } });
                },
                done = () => F("c2a_started"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Investigue a cabana de Amos Kerr (norte do lago)",
                progress = () => "(" + Count("a_lock", "a_journal") + "/2)",
                marker = () => First("a_lock", "a_journal") ?? WorldMap.Ground(WorldMap.HunterCabin, 3f),
                enter = () => { if (joeNpc != null) joeNpc.SetLines(() => new[] { L(Joe, "Acha o Amos, investigador. Ele é teimoso, mas é o melhor homem que eu conheço.") }); },
                done = () => Count("a_lock", "a_journal") >= 2,
            });
            m.steps.Add(new MissionStep
            {
                text = "Siga a trilha até a Grota do Corvo",
                marker = () => Spot("a_casing") ?? R.ravine + Vector3.up * 2f,
                checkpoint = WorldMap.Ground(WorldMap.HunterCabin + new Vector2(0f, -10f)), checkpointYaw = 20f,
                enter = () => UIManager.I?.Thought("O diário fala de uma caminhonete branca e de fumaça no galpão dos Whitaker. Quem arrombou a porta queria este caderno. E o Amos."),
                done = () => Near(R.ravine, 16f),
            });
            m.steps.Add(new MissionStep
            {
                text = "Fale com Amos Kerr no fundo da grota",
                marker = () => Above(amosNpc, 1.4f),
                enter = () =>
                {
                    GameEvents.SetFlag("c2a_ravine");
                    PlaceChapter2Cast();
                    if (amosNpc != null) amosNpc.SetLines(() => new[]
                    {
                        L(Amos, "Água... Quem é você? Se for do Blake, acaba logo com isso."),
                        L(H, "Polícia. O Joe Whitaker mandou procurar você. Consegue se mexer?"),
                        L(Amos, "Perna quebrada. Três dias comendo amora e bebendo do riacho. Dois homens me pegaram na trilha: o Cody Briggs e o rapaz do motel, o Wade Colter."),
                        L(Amos, "O Wade dirigia a caminhonete branca na noite do incêndio dos Whitaker. Eu vi. Eles me empurraram aqui embaixo e deram um tiro pra garantir. Erraram."),
                        L(Amos, "Escuta... Ouviu o motor? Eles voltam toda tarde, pra ver se eu já morri."),
                    }, () =>
                    {
                        if (F("amos_found")) return;
                        GameEvents.SetFlag("amos_found");
                        Cases.Collect("a_testimony");
                        Cases.Hear("amos_wade", "amos", Amos, "Wade Colter dirigia a caminhonete branca na noite do incêndio. Wade e Cody o empurraram na grota.");
                    });
                },
                done = () => F("amos_found") && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Defenda Amos dos homens de Blake",
                progress = () => "(restantes: " + Alive("c2_ravine") + ")",
                marker = () => NearestInGroup("c2_ravine"),
                checkpoint = WorldMap.Ground(WorldMap.Ravine + new Vector2(-8f, -10f)), checkpointYaw = 40f,
                enter = () =>
                {
                    AudioManager.I?.Sting(SoundBank.I.StingAction, 0.7f);
                    UIManager.I?.Thought("Passos na borda da grota. Eles voltaram!");
                    Spawn(EnemyType.Gunman, WorldMap.Ravine + new Vector2(22f, 14f), "c2_ravine", 6f, true);
                    Spawn(EnemyType.Thug, WorldMap.Ravine + new Vector2(-20f, 18f), "c2_ravine", 6f, true);
                    Spawn(EnemyType.Gunman, WorldMap.Ravine + new Vector2(4f, 28f), "c2_ravine", 6f, true);
                },
                done = () => Alive("c2_ravine") == 0,
            });
            m.steps.Add(new MissionStep
            {
                text = "Leve Amos de volta para a cabana",
                marker = () => Above(amosNpc, 1.4f),
                enter = () =>
                {
                    if (amosNpc != null) amosNpc.SetLines(() => new[]
                    {
                        L(Amos, "Ainda atira bem pra um homem da cidade. Me ajuda a levantar... devagar."),
                        L(H, "Vou te levar pra cabana e chamar o médico da xerife. E o Wade Colter vai ter que explicar muita coisa."),
                    }, () =>
                    {
                        if (F("amos_rescued")) return;
                        GameEvents.SetFlag("amos_rescued");
                        Reputation.Change(4, "você salvou Amos Kerr");
                        PlaceChapter2Cast();
                        UIManager.I?.Thought("Levei o Amos até a cabana. O Joe vai ficar com ele. Agora, a Fazenda Whitaker.", 4f);
                        if (joeNpc != null) joeNpc.SetLines(() => new[] { L(Joe, "Você achou o Amos! Vivo! Meu irmão Otis vai querer te agradecer... se ele não fizer uma besteira antes.") });
                    });
                },
                done = () => F("amos_rescued"),
            });
            missions.Add(m);

            // ---------------- c2_otis: fire at the Whitaker farm
            m = new Mission
            {
                id = "c2_otis", title = "Fogo na Fazenda Whitaker",
                summary = "O galpão de Otis Whitaker queimou e três bezerros morreram envenenados. Otis carregou a espingarda e quer ir atrás de Vernon Blake.",
                rewardText = "+15 munições, +1 kit médico",
                reward = () => Give(15, 1),
            };
            m.steps.Add(new MissionStep
            {
                text = "Vá até a Fazenda Whitaker e fale com Otis",
                marker = () => Above(otisNpc) ?? farm + Vector3.up * 3f,
                enter = () =>
                {
                    GameEvents.SetFlag("c2o_started");
                    Cases.Open("whitaker");
                    PlaceChapter2Cast();
                    if (otisNpc != null) otisNpc.SetLines(() => new[]
                    {
                        L(Otis, "Se veio me dizer pra ter calma, pode dar meia-volta. Queimaram meu galpão. Envenenaram meus bezerros. Três!"),
                        L(Otis, "Eu devo cinco mil pro Blake. Ele me ofereceu perdoar a dívida se eu vendesse a fazenda por um terço do preço. Eu disse não. Uma semana depois, isso."),
                        L(H, "Me dê um dia, Otis. Se o Blake mandou fazer isso, eu provo. E aí ele não sai mais da cadeia."),
                        L(Otis, "Um dia. Depois eu resolvo do meu jeito."),
                    }, () => GameEvents.SetFlag("otis_talked"));
                },
                done = () => F("otis_talked"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Examine a fazenda: o galpão, o bebedouro e a vala da estrada",
                progress = () => "(" + Count("o_shed", "o_trough", "o_can") + "/3)",
                marker = () => First("o_shed", "o_trough", "o_can"),
                checkpoint = WorldMap.Ground(WorldMap.Whitaker + new Vector2(0f, -26f)), checkpointYaw = 0f,
                enter = () => { if (otisNpc != null) otisNpc.SetLines(() => new[] { L(Otis, "O relógio está correndo, investigador.") }); },
                done = () => Count("o_shed", "o_trough", "o_can") >= 3,
            });
            m.steps.Add(new MissionStep
            {
                text = "Descubra na Mercearia Hollis quem comprou a estricnina",
                marker = () => Spot("o_ledger") ?? (R.store != null ? R.store.position + Vector3.up * 3f : (Vector3?)null),
                enter = () => GameEvents.SetFlag("c2o_store"),
                done = () => Cases.Has("o_ledger"),
            });
            m.steps.Add(new MissionStep
            {
                text = "Confronte Wade Colter no motel",
                progress = () => Cases.Contradicted("wade_night") && Cases.Contradicted("wade_poison") ? "(2/2 — encerre a conversa)" : "(" + ((Cases.Contradicted("wade_night") ? 1 : 0) + (Cases.Contradicted("wade_poison") ? 1 : 0)) + "/2)",
                marker = () => Above(wadeNpc),
                checkpoint = WorldMap.Ground(WorldMap.Motel + new Vector2(0f, 14f)), checkpointYaw = 180f,
                enter = () =>
                {
                    PlaceChapter2Cast();
                    if (wadeNpc == null) { GameEvents.SetFlag("wade_confessed"); return; }
                    var it = WadeFireInterrogation();
                    wadeNpc.SetLines(() => new[] { L(Wade, "Você de novo? O que foi agora, investigador?") }, () => UIManager.I?.ShowInterrogation(it));
                },
                done = () => F("wade_confessed") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Volte à fazenda e impeça Otis de fazer justiça com as próprias mãos",
                marker = () => Above(otisNpc),
                enter = () =>
                {
                    if (!F("wade_arrested")) { GameEvents.SetFlag("wade_arrested"); PlaceChapter2Cast(); }
                    if (otisNpc != null) otisNpc.SetLines(() => new[]
                    {
                        L(Otis, "E então? Eu tô com a espingarda carregada e a caminhonete ligada."),
                        L(H, "O Wade Colter confessou. Envenenou a água e pôs fogo no galpão a mando do Blake. Duzentos dólares, Otis. Foi isso que valeu a sua colheita pra eles."),
                        L(H, "E tem mais: a rodovia nova do estado vai passar pela sua terra. O Blake queria comprar barato pra vender caro."),
                        L(Otis, "Aquele... Então é a minha terra. Era isso o tempo todo. Ele tem que pagar, investigador!"),
                    }, () =>
                    {
                        if (F("otis_decided")) return;
                        UIManager.I?.ShowDeduction(new[]
                        {
                            new Deduction
                            {
                                title = "DECISÃO — OTIS WHITAKER", caseId = "whitaker", anyAnswer = true,
                                question = "Otis está armado e furioso. O que você diz?",
                                options = new[]
                                {
                                    "\"Guarde a espingarda. Com a confissão do Wade, o Blake cai pela lei.\"",
                                    "\"Venha comigo, mas a arma fica na caminhonete. Você vai ver o Blake ser preso.\"",
                                    "\"Você está preso por ameaça, Otis. Não posso arriscar.\"",
                                },
                                onChoice = i =>
                                {
                                    GameEvents.SetFlag("otis_decided");
                                    if (i == 0) { GameEvents.SetFlag("otis_calm"); Reputation.Change(3, "você acalmou Otis Whitaker"); }
                                    else if (i == 1) { GameEvents.SetFlag("otis_joins"); Reputation.Change(2, "Otis confia em você"); }
                                    else { GameEvents.SetFlag("otis_jailed"); Reputation.Change(-4, "você prendeu a vítima"); }
                                    PlaceChapter2Cast();
                                },
                            },
                        }, () =>
                        {
                            Cases.Solve("whitaker", "Wade Colter envenenou o gado e incendiou o galpão dos Whitaker por 200 dólares de Vernon Blake, que queria a terra por onde vai passar a Rodovia 41.");
                            Cases.Note("dividas", "Wade Colter confessou: o Blake pagou o incêndio. A Rodovia 41 vai passar pela Fazenda Whitaker.");
                        });
                    });
                },
                done = () => F("otis_decided") && !InquiryBusy,
            });
            missions.Add(m);

            // ---------------- c2_blake: Vernon Blake's accounts
            m = new Mission
            {
                id = "c2_blake", title = "As Contas de Vernon Blake",
                summary = "Um pneu cortado, um cobrador morto, um caçador empurrado na grota e uma fazenda em chamas. Todas as linhas levam à Blake & Crédito.",
                rewardText = "+25 munições, +2 kits médicos",
                reward = () => Give(25, 2),
            };
            m.steps.Add(new MissionStep
            {
                text = "Apresente o caso contra Blake à xerife e peça um mandado",
                marker = () => SheriffMarker,
                enter = () => R.sheriff.SetLines(() => new[] { L(Ruth, "O juiz Harlan só assina um mandado contra o Blake se for à prova de bala. Convença a mim primeiro.") }, () =>
                {
                    if (F("blake_warrant")) return;
                    UIManager.I?.ShowDeduction(BlakeWarrantDeduction(), () =>
                    {
                        GameEvents.SetFlag("blake_warrant");
                        GameEvents.SetFlag("warehouse_open");
                        PlaceChapter2Cast();
                        UIManager.I?.ShowDialogue(new[]
                        {
                            L(Ruth, "Mandado assinado. Busca e apreensão no armazém e prisão de Vernon Blake."),
                            L(Ruth, "O Blake não anda sem os capangas dele, Harper. Eles não vão abrir a porta e oferecer café."),
                        }, null);
                    });
                }),
                done = () => F("blake_warrant") && !InquiryBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Cumpra o mandado no armazém da Blake & Crédito",
                progress = () => Alive("c2_wh") > 0 ? "(restantes: " + Alive("c2_wh") + ")" : "",
                marker = () => NearestInGroup("c2_wh") ?? wh + Vector3.up * 3f,
                checkpoint = StationDoor, checkpointYaw = StationYaw + 180f,
                enter = () =>
                {
                    GameEvents.SetFlag("warehouse_open");
                    PlaceChapter2Cast();
                    if (suppressSpawns) return;
                    Spawn(EnemyType.Gunman, WorldMap.Warehouse + new Vector2(-12f, -6f), "c2_wh", 5f);
                    Spawn(EnemyType.Thug, WorldMap.Warehouse + new Vector2(8f, -10f), "c2_wh", 6f);
                    Spawn(EnemyType.Gunman, WorldMap.Warehouse + new Vector2(-14f, 9f), "c2_wh", 5f);
                    if (R.warehouse != null)
                    {
                        EnemyBase.Spawn(EnemyType.Thug, Floor(R.warehouse.TransformPoint(new Vector3(-3f, 0.3f, 1.5f))), "c2_wh", null, false);
                        EnemyBase.Spawn(EnemyType.Gunman, Floor(R.warehouse.TransformPoint(new Vector3(1.5f, 0.3f, 2.5f))), "c2_wh", null, false);
                    }
                },
                done = () => Near(wh, 30f) && Alive("c2_wh") == 0,
            });
            m.steps.Add(new MissionStep
            {
                text = "Reviste o escritório de Blake",
                progress = () => "(" + Count("v_ledger", "v_map", "v_cash") + "/3)",
                marker = () => First("v_ledger", "v_map", "v_cash"),
                checkpoint = WorldMap.Ground(WorldMap.Warehouse + new Vector2(-16f, 0f)), checkpointYaw = 90f,
                enter = () =>
                {
                    GameEvents.SetFlag("warehouse_cleared");
                    PlaceChapter2Cast();
                    UIManager.I?.Thought("Os capangas caíram. Agora os papéis — e o próprio Blake, escondido no escritório.");
                },
                done = () => Count("v_ledger", "v_map", "v_cash") >= 3,
            });
            m.steps.Add(new MissionStep
            {
                text = "Interrogue Vernon Blake",
                progress = () => Cases.Contradicted("vb_land") && Cases.Contradicted("vb_men") ? "(2/2 — encerre a conversa)" : "(" + ((Cases.Contradicted("vb_land") ? 1 : 0) + (Cases.Contradicted("vb_men") ? 1 : 0)) + "/2)",
                marker = () => Above(vernonNpc),
                enter = () =>
                {
                    PlaceChapter2Cast();
                    if (vernonNpc == null) { GameEvents.SetFlag("blake_confessed"); return; }
                    vernonNpc.baseMood = Mood.Doubt; vernonNpc.baseMoodAmount = 0.5f;
                    var it = BlakeInterrogation();
                    vernonNpc.SetLines(() => new[] { L(Vernon, "Investigador. Arrombar a porta de um comerciante honesto... Espero que o seu mandado seja bom.") }, () => UIManager.I?.ShowInterrogation(it));
                },
                done = () => F("blake_confessed") && !InquiryBusy && !DialogueBusy,
            });
            m.steps.Add(new MissionStep
            {
                text = "Leve o caso à xerife e decida o destino das notas promissórias",
                marker = () => SheriffMarker,
                enter = () =>
                {
                    PlaceChapter2Cast();
                    R.sheriff.SetLines(() => new[]
                    {
                        L(Ruth, "Vernon Blake numa cela da minha delegacia. Eu esperei dez anos por isso."),
                        L(H, "O livro-caixa, o mapa da rodovia, as confissões do Wade e do próprio Blake. O promotor vai ter trabalho para um ano."),
                        L(Ruth, "Resta o cofre. Notas promissórias de metade da cidade. Os Parrish, os Carter, os Whitaker, os Dunn..."),
                    }, () =>
                    {
                        if (F("c2_finished")) return;
                        UIManager.I?.ShowDeduction(new[]
                        {
                            new Deduction
                            {
                                title = "DECISÃO FINAL — AS CONTAS DE VERNON BLAKE", caseId = "dividas", anyAnswer = true,
                                question = "O que fazer com as notas promissórias do cofre?",
                                options = new[]
                                {
                                    "Entregar tudo ao promotor. São provas — a justiça decide o que é dívida e o que é usura.",
                                    "Devolver as notas às famílias. Contrato de agiota com juros de 20% ao mês não vale o papel.",
                                },
                                onChoice = i =>
                                {
                                    if (i == 0) { GameEvents.SetFlag("debts_court"); Reputation.Change(2, "você seguiu a lei à risca"); }
                                    else { GameEvents.SetFlag("debts_returned"); Reputation.Change(6, "você devolveu as dívidas às famílias"); }
                                },
                            },
                        }, () =>
                        {
                            GameEvents.SetFlag("c2_finished");
                            Cases.Solve("dividas", (F("debts_returned")
                                ? "Vernon Blake foi preso por incêndio criminoso, tentativa de homicídio e usura. As notas promissórias voltaram às famílias."
                                : "Vernon Blake foi preso por incêndio criminoso, tentativa de homicídio e usura. As notas promissórias foram ao promotor como prova.")
                                + " A Rodovia 41 vai passar pela terra dos Whitaker — e quem vai negociar com o estado é o Otis.");
                            UIManager.I?.ShowDialogue(new[]
                            {
                                L(Ruth, F("debts_returned") ? "O juiz vai reclamar. A cidade vai fazer um churrasco. Eu vou fingir que não vi." : "Do jeito certo. Vai demorar, mas ninguém vai poder dizer que a gente fez igual ao Blake."),
                                L(Ruth, "Primeiro o Lyle, agora o Blake. Você está ficando caro pro condado, Harper. Fica mais um pouco?"),
                                L(H, "Alguém tem que pagar o café do Tom."),
                            }, () => UIManager.I?.Banner("CAPÍTULO 2 CONCLUÍDO", "As Contas de Vernon Blake", "Reputação no condado: " + Reputation.Standing));
                        });
                    });
                },
                done = () => F("c2_finished") && !InquiryBusy && !DialogueBusy,
            });
            missions.Add(m);
        }

        // ------------------------------------------------------------------ interrogations and deductions

        Interrogation WadeParrishInterrogation()
        {
            var it = new Interrogation { caseId = "parrish", npc = Wade, title = "Interrogatório — " + Wade };
            it.opening = new[] { L(Wade, "Polícia, a esta hora? Pergunta o que quiser. Eu só cuido do balcão.") };
            it.wrongEvidence = new[] { L(Wade, "E o que isso tem a ver comigo?"), L(H, "(Isso não contradiz o que ele disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Um casal chamado Parrish se hospedou aqui?",
                answer = new[] { L(Wade, "Parrish? Nunca ouvi esse nome. O motel está vazio faz semanas, investigador. Olha o estacionamento.") },
                statementId = "wade_guests", statementText = "Nenhum casal Parrish se hospedou no motel; está vazio há semanas.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Quem mais trabalha no motel?",
                answer = new[] { L(Wade, "Só eu, à noite. O dono mora em Tulsa e não aparece desde o Natal.") },
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Você conhece Vernon Blake?",
                answer = new[] { L(Wade, "Todo mundo conhece o Sr. Blake. Ele... empresta dinheiro. Às vezes eu faço uns bicos pra ele. Nada de mais."), L(H, "(Ele desviou o olhar para o telefone.)") },
                statementId = "wade_blake", statementText = "Faz \"uns bicos\" para Vernon Blake.",
            });
            Action cracked = () => GameEvents.SetFlag("wade_cracked");
            var react = new[]
            {
                L(Wade, "...Tá bom. Eles estão no quatro. Quer dizer, ela está. O marido saiu cedo."),
                L(Wade, "O Sr. Blake mandou eu ficar de olho neles e não deixar ninguém saber que estavam aqui. Eu preciso desse emprego, cara. Eu devo pra ele também."),
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "wade_guests", evidenceId = "p_register",
                explanation = "O livro de hóspedes marcou \"E. Parrish e esposa — quarto 4\" na folha de baixo.",
                reaction = new[] { L(H, "Você arrancou a página, Wade. Mas a caneta marcou a folha de baixo: \"E. Parrish e esposa, quarto 4\".") }.Concat(react),
                onFound = cracked,
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "wade_guests", evidenceId = "p_keytag",
                explanation = "O chaveiro do quarto 4 do Motel Estrela estava no porta-luvas da perua dos Parrish.",
                reaction = new[] { L(H, "Então explica por que o chaveiro do seu quarto 4 estava no porta-luvas da perua deles.") }.Concat(react),
                onFound = cracked,
            });
            return it;
        }

        Interrogation WadeFireInterrogation()
        {
            var it = new Interrogation { caseId = "whitaker", extraCases = new[] { "amos" }, npc = Wade, title = "Interrogatório — " + Wade + " (o incêndio)" };
            it.opening = new[] { L(Wade, "Eu já ajudei com os Parrish, não ajudei? O que é agora?") };
            it.wrongEvidence = new[] { L(Wade, "Isso não prova nada."), L(H, "(Preciso de algo que contradiga exatamente o que ele disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Onde você estava na noite do dia 11?",
                answer = new[] { L(Wade, "Aqui, no balcão. Como toda noite. Pode perguntar pra qualquer um.") },
                statementId = "wade_night", statementText = "Na noite do dia 11 estava no balcão do motel.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Para que você comprou estricnina na Dorothy?",
                available = () => Cases.Has("o_ledger"),
                answer = new[] { L(Wade, "Ratos. O motel está cheio de ratos. As caixas estão no depósito, fechadas.") },
                statementId = "wade_poison", statementText = "Comprou estricnina para os ratos do motel; as caixas estão fechadas no depósito.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Quem dirige a caminhonete branca do Blake?",
                answer = new[] { L(Wade, "É da firma. Qualquer um pega. O Cody pegava muito... Deus o tenha.") },
            });
            Action check = () =>
            {
                if (!(Cases.Contradicted("wade_night") && Cases.Contradicted("wade_poison")) || F("wade_confessed")) return;
                GameEvents.SetFlag("wade_confessed");
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Wade, "Chega! Chega... Foi o Blake. Duzentos dólares pra \"assustar\" o velho Whitaker até ele vender."),
                    L(Wade, "O Cody pôs fogo no galpão. Eu... eu joguei o veneno na água. Eu não sabia que ia matar os bezerros, juro."),
                    L(Wade, "E o Amos viu a gente. O Blake disse que velho caçador cai em grota todo ano. Eu não queria, investigador. Eu devo pra ele também..."),
                    L(H, "Wade Colter, você está preso. E vai repetir tudo isso pro promotor."),
                }, null);
                Cases.Hear("wade_confession", "whitaker", Wade, "Blake pagou 200 dólares: Cody incendiou o galpão e Wade envenenou a água. Os dois empurraram Amos Kerr na grota.");
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "wade_night", evidenceId = "a_testimony",
                explanation = "Amos Kerr viu Wade dirigindo a caminhonete branca na estrada dos Whitaker naquela noite.",
                reaction = new[] { L(H, "O Amos Kerr está vivo, Wade. Ele viu você ao volante da caminhonete branca, na estrada dos Whitaker, na noite do fogo."), L(Wade, "O... o Amos? Vivo?") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "wade_poison", evidenceId = "o_trough",
                explanation = "Uma caixa vazia de estricnina da Mercearia Hollis estava atrás do bebedouro dos Whitaker.",
                reaction = new[] { L(H, "Uma das suas caixas \"fechadas\" estava vazia, atrás do bebedouro dos Whitaker. Com a etiqueta da Dorothy."), L(Wade, "Isso... qualquer um compra veneno na Dorothy.") },
            });
            it.onClose = check;
            return it;
        }

        Interrogation BudInterrogation()
        {
            var it = new Interrogation { caseId = "bar", npc = Bud, title = "Interrogatório — " + Bud };
            it.opening = new[] { L(Bud, "Eu não fiz nada. Pergunta logo.") };
            it.wrongEvidence = new[] { L(Bud, "E daí?"), L(H, "(Isso não desmente nada do que ele disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "Onde você estava ontem à noite?",
                answer = new[] { L(Bud, "No bar até as onze, depois fui direto pra casa. Dormi feito pedra.") },
                statementId = "bud_home", statementText = "Saiu do bar às 23h e foi direto para casa.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Você falou com o Cody Briggs?",
                answer = new[] { L(Bud, "Com aquele urubu? Nem olhei pra cara dele.") },
                statementId = "bud_cody", statementText = "Não falou com Cody Briggs na noite do crime.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Quanto você deve ao Blake?",
                answer = new[] { L(Bud, "Oitocentos. Peguei quando a serraria fechou. Metade da cidade deve pra ele, investigador.") },
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Você bebe Old Crow?",
                available = () => Cases.Has("b_bottle"),
                answer = new[] { L(Bud, "Bebo. É barato. Isso agora é crime?") },
            });
            Action check = () =>
            {
                if (!(Cases.Contradicted("bud_home") && Cases.Contradicted("bud_cody")) || F("bud_confessed")) return;
                GameEvents.SetFlag("bud_confessed");
                budNpc?.Express(Mood.Sad, 0.9f, 12f);
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Bud, "...Ele falou da minha filha. Da Lucy. Disse que se eu não pagasse até sexta, ia \"cobrar dela\". Rindo."),
                    L(Bud, "Fui atrás dele no beco. Ele virou e puxou o canivete. Eu tava com a garrafa na mão... bati. Uma vez só."),
                    L(Bud, "Ele caiu de costas na caçamba. Fez um barulho... Eu saí correndo. Rasguei a camisa na cerca. Eu fugi, investigador. Deixei ele lá."),
                }, null);
                Cases.Hear("bud_confession", "bar", Bud, "Cody ameaçou sua filha e puxou um canivete no beco. Bud o golpeou com a garrafa; Cody bateu a cabeça na caçamba. Bud fugiu.");
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "bud_home", evidenceId = "b_flannel",
                explanation = "A camisa xadrez de Bud está rasgada no cotovelo; o retalho ficou no prego da cerca do beco.",
                reaction = new[] { L(H, "Sua camisa está rasgada no cotovelo, Bud. O pedaço que falta ficou num prego da cerca do beco onde o Cody morreu."), L(Bud, "Eu... rasguei no trabalho.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "bud_cody", evidenceId = "b_hank",
                explanation = "Hank viu Bud discutir com Cody no balcão às 23h20 e sair atrás dele pelos fundos.",
                reaction = new[] { L(H, "O Hank viu vocês dois batendo boca às onze e vinte. E viu você sair atrás dele, pela porta dos fundos."), L(Bud, "O Hank fala demais.") },
            });
            it.onClose = check;
            return it;
        }

        Interrogation BlakeInterrogation()
        {
            var it = new Interrogation { caseId = "dividas", extraCases = new[] { "whitaker", "amos" }, npc = Vernon, title = "Interrogatório — " + Vernon };
            it.opening = new[] { L(Vernon, "Sente-se, investigador. Vamos conversar como dois homens de negócios.") };
            it.wrongEvidence = new[] { L(Vernon, "Papéis. Eu também tenho muitos papéis."), L(H, "(Não é isso que vai derrubar o que ele disse.)") };
            it.topics.Add(new InterrogationTopic
            {
                label = "O que você queria com a Fazenda Whitaker?",
                answer = new[] { L(Vernon, "Nada. Terra ruim, cheia de pedra. Eu só cobro o que o Otis me deve. É o meu direito.") },
                statementId = "vb_land", statementText = "Não tinha interesse na terra dos Whitaker; só cobrava a dívida.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Quem pagou Wade e Cody pelo incêndio e pela grota?",
                answer = new[] { L(Vernon, "Cody e Wade cobravam para mim. O que faziam fora do expediente é problema deles. Eu sou um homem de contratos, não de fósforos.") },
                statementId = "vb_men", statementText = "Wade e Cody agiam por conta própria fora do expediente.",
            });
            it.topics.Add(new InterrogationTopic
            {
                label = "Por que cortaram o pneu dos Parrish?",
                answer = new[] { L(Vernon, "Pneus furam, investigador. Estradas de terra são cruéis. Mas um homem que foge de uma dívida... isso, sim, é crime.") },
            });
            Action check = () =>
            {
                if (!(Cases.Contradicted("vb_land") && Cases.Contradicted("vb_men")) || F("blake_confessed")) return;
                GameEvents.SetFlag("blake_confessed");
                vernonNpc?.Express(Mood.Angry, 0.8f, 10f);
                UIManager.I?.ShowDialogue(new[]
                {
                    L(Vernon, "Você não entende. Aquela rodovia vai valer milhões. Os Whitaker iam vender de qualquer jeito: eu só apressei o inevitável."),
                    L(Vernon, "Este condado sobrevive de dívida, investigador. Eu só cobrava o que todo mundo assinou."),
                    L(H, "Ninguém assinou veneno na água nem velho empurrado em grota. Vernon Blake, você está preso."),
                }, null);
                Cases.Hear("vb_confession", "dividas", Vernon, "\"Eu só apressei o inevitável.\" Admitiu ter pressionado os Whitaker por causa da Rodovia 41.");
            };
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "vb_land", evidenceId = "v_map",
                explanation = "O mapa da Rodovia 41 no arquivo de Blake circula a Fazenda Whitaker: \"Comprar até março. O estado paga dez vezes.\"",
                reaction = new[] { L(H, "\"Terra ruim\"? Este mapa estava no seu arquivo. Rodovia 41, Fazenda Whitaker circulada. \"Comprar até março. O estado paga dez vezes.\""), L(Vernon, "Especulação imobiliária não é crime.") },
            });
            it.contradictions.Add(new InterrogationContradiction
            {
                statementId = "vb_men", evidenceId = "v_ledger",
                explanation = "No livro-caixa, na letra de Blake: \"W.C. — galpão, 200\"; \"C.B. e W.C. — grota, 300\".",
                reaction = new[] { L(H, "\"W.C. — galpão, duzentos\". \"C.B. e W.C. — grota, trezentos\". Sua letra, Blake. Você pagava por fora do expediente também."), L(Vernon, "...") },
            });
            it.onClose = check;
            return it;
        }

        static Deduction[] BarDeduction() => new[]
        {
            new Deduction
            {
                title = "CONCLUSÃO — O BECO DO CERVO NEGRO", caseId = "bar", question = "Quem matou Cody Briggs?",
                options = new[] { "Earl Parrish", "Bud Carter", "Wade Colter", "Vernon Blake" }, correct = 1,
                wrongReplies = new[]
                {
                    "Ruth: O Hank viu o Parrish sair às dez e meia, e a June jura que ele voltou às onze. O Cody saiu pelos fundos às onze e meia.",
                    "",
                    "Ruth: O Wade estava no balcão do motel com os Parrish no quarto ao lado. Ele é muita coisa, mas não estava no beco.",
                    "Ruth: Por que o Blake mataria o próprio cobrador? Ele perde dinheiro com isso.",
                },
            },
            new Deduction
            {
                title = "CONCLUSÃO — O BECO DO CERVO NEGRO", caseId = "bar", question = "O que liga Bud Carter ao beco?",
                options = new[] { "A garrafa de Old Crow e o retalho da camisa dele na cerca", "A página de cobrança no bolso do Cody", "O canivete embaixo da caçamba" }, correct = 0,
                wrongReplies = new[]
                {
                    "",
                    "Ruth: A página mostra que o Bud devia. Metade da cidade devia. Isso é motivo, não presença.",
                    "Ruth: O canivete é do Cody. Ele explica muita coisa, mas não põe o Bud no beco.",
                },
            },
            new Deduction
            {
                title = "DECISÃO — BUD CARTER", caseId = "bar", anyAnswer = true,
                question = "Cody ameaçou a filha de Bud e puxou um canivete. Como você registra a morte?",
                options = new[] { "Homicídio. Bud matou um homem e fugiu, deixando-o no beco.", "Legítima defesa. Cody estava armado e ameaçou a família dele." },
                onChoice = i =>
                {
                    if (i == 0) { GameEvents.SetFlag("bud_charged"); Reputation.Change(-1, "a cidade acha que você foi duro com o Bud"); }
                    else { GameEvents.SetFlag("bud_selfdefense"); Reputation.Change(3, "a cidade aprova sua decisão sobre o Bud"); }
                },
            },
        };

        static Deduction[] BlakeWarrantDeduction() => new[]
        {
            new Deduction
            {
                title = "MANDADO — VERNON BLAKE", caseId = "dividas", question = "Quem pagou o incêndio na Fazenda Whitaker?",
                options = new[] { "Vernon Blake", "Wade Colter, por conta própria", "O próprio Otis, para receber o seguro" }, correct = 0,
                wrongReplies = new[]
                {
                    "",
                    "Ruth: O Wade não tem um centavo. Alguém pagou os duzentos dólares dele.",
                    "Ruth: Otis não tem seguro nem para a caminhonete, Harper.",
                },
            },
            new Deduction
            {
                title = "MANDADO — VERNON BLAKE", caseId = "dividas", question = "Que prova física liga o incêndio à Blake & Crédito?",
                options = new[] { "A caixa de estricnina da Mercearia Hollis", "A lata de querosene com o carimbo da Blake & Crédito", "O pneu cortado da perua dos Parrish" }, correct = 1,
                wrongReplies = new[]
                {
                    "Ruth: A caixa liga o veneno ao Wade. Não ao patrão dele.",
                    "",
                    "Ruth: O pneu é outro caso. O juiz vai querer o galpão.",
                },
            },
            new Deduction
            {
                title = "MANDADO — VERNON BLAKE", caseId = "dividas", question = "Que testemunha põe os homens de Blake na cena?",
                options = new[] { "Hank, o barman", "Amos Kerr, o caçador", "June Parrish" }, correct = 1,
                wrongReplies = new[]
                {
                    "Ruth: O Hank viu uma briga de bar. Não viu fogo nenhum.",
                    "",
                    "Ruth: A June viu um homem de chapéu cinza cortando um pneu. Não a fazenda.",
                },
            },
        };
    }

    static class DialogueLineExt
    {
        public static DialogueLine[] Concat(this DialogueLine[] a, DialogueLine[] b)
        {
            var r = new DialogueLine[a.Length + b.Length];
            a.CopyTo(r, 0); b.CopyTo(r, a.Length);
            return r;
        }
    }
}
