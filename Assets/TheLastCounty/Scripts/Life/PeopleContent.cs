using System.Collections.Generic;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// Who lives in the county (Fase 3, Condado Vivo). The protected story cast is listed first, as data only (the
    /// chapter scripts keep placing and driving them, nothing here changes them). Then the residents with a routine:
    /// Ashford's sixteen people (the seven on the sidewalks and the nine at work that AshfordLife used to walk in loops),
    /// the two cooks of the Lanchonete Rota 9, and the staff of the valley's places. Nobody here is a relative of a story
    /// character beyond what their lines already said before this phase.
    /// </summary>
    public static class PeopleContent
    {
        public static void Register()
        {
            People.Reset();
            // ---- protected story cast (names exactly as the chapter scripts create them)
            People.Protect("dorothy_hollis", CaseContent.Dorothy, "dorothy", true);
            People.Protect("malcolm_voss", "Malcolm Voss", "voss", false);
            People.Protect("dale_mercer", "Chefe Dale Mercer", "mercer", false);
            People.Protect("grace_okafor", "Grace Okafor", "okafor", true);
            People.Protect("luis_ortega", "Ajudante Luis Ortega", "ortega", false);
            People.Protect("thomas_reed", "Thomas Reed", "reed", false);
            People.Protect("ellen_reed", "Ellen Reed", "ellen", true);
            People.Protect("frank_doyle", "Frank Doyle", "doyle", false);
            People.Protect("rosa_delgado", "Rosa Delgado", "rosa", true);
            People.Protect("karl_brandt", "Karl Brandt", "brandt", false);
            People.Protect("sal_romano", "Sal Romano", "sal", false);
            People.Protect("gus_pell", "Gus Pell", "gus", false);
            People.Protect("henry_tan", "Henry Tan", "henry", false);
            People.Protect("peggy_lane", "Peggy Lane", "peggy", true);
            People.Protect("danny_tan", "Danny Tan", "danny", false);
            People.Protect("paul_whitlock", "Paul Whitlock", "paul", false);
            People.Protect("harlan_pike", "Juiz Harlan Pike", "pike", false);
            People.Protect("walt_kowalski", "Walt Kowalski", "ash_m1", false);
            People.Protect("mae_brennan", "Mae Brennan", "ash_f2", true);
            People.Protect("nina_vasquez", "Nina Vasquez", "ash_f0", true);
            People.MarkProtectedDone();

            // ---- Vila da Encruzilhada, Vale do Cedro
            People.Add(new PersonDef
            {
                id = "irene_haskell", displayName = "Irene Haskell", model = "vale_cook", female = true,
                role = "cozinheira da Lanchonete Encruzilhada", home = "casa_haskell", work = PlacesContent.Encruzilhada, routine = "turno_lanchonete",
                plan = { new Stop(PlacesContent.Encruzilhada, -1f, -1f, true) }, bed = 21.5f,
                jobLines = new[] { "O que vai ser? Os pedidos são no balcão.", "Sanduíche de presunto saindo. A torta de nozes é de ontem, mas ainda é a melhor do vale.", "Fecho às três. Depois disso, só amanhã." },
                walkLines = new[] { "Bom dia. A chapa não esquenta sozinha, e às seis tem caminhoneiro batendo na porta.", "Café primeiro, conversa depois. Passa lá na lanchonete." },
                homeLines = new[] { "Turno encerrado. Amanhã às seis tem mais.", "Doze horas em pé. Agora é casa e sofá." },
            });
            People.Add(new PersonDef
            {
                id = "roscoe_pratt", displayName = "Roscoe Pratt", model = "vale_clerk", female = false,
                role = "caixa do Posto Cedro (manhã)", home = "fundos_posto", work = PlacesContent.Posto, routine = "turno_posto_manha",
                plan = { new Stop(PlacesContent.Posto, 6f, 14f, true), new Stop(PlacesContent.Encruzilhada, -1f, 14.8f) }, bed = 21f,
                jobLines = new[] { "Bomba é self-service. Aqui dentro é café, salgadinho e o sanduíche da geladeira.", "Seis da manhã até as duas. Depois é o Gil.", "Caminhoneiro paga em dinheiro e não pede nota. O senhor pede?" },
                walkLines = new[] { "Vou almoçar na Irene antes que ela feche. Depois das três, só bolacha." },
            });
            People.Add(new PersonDef
            {
                id = "gil_navarro", displayName = "Gil Navarro", model = "vale_clerk2", female = false,
                role = "caixa do Posto Cedro (tarde e noite)", home = "fundos_posto", work = PlacesContent.Posto, routine = "turno_posto_tarde",
                plan = { new Stop(PlacesContent.Encruzilhada, 12.6f, 13.4f), new Stop(PlacesContent.Posto, 14f, 22f, true) }, bed = 23f,
                jobLines = new[] { "Fecho às dez. Depois disso, a bomba funciona, mas a geladeira fica trancada.", "À noite só passa caminhão e coruja.", "O Roscoe deixou o café pronto. Está meio velho, mas é de graça pra quem abastece." },
                walkLines = new[] { "Almoço primeiro, turno depois. A Irene faz um sanduíche que segura até meia-noite." },
            });
            People.Add(new PersonDef
            {
                id = "nell_carver", displayName = "Nell Carver", model = "vale_grocer", female = true,
                role = "dona do Mercadinho Cedro", home = "fundos_mercadinho", work = PlacesContent.Mercadinho, routine = "turno_mercadinho",
                plan = { new Stop(PlacesContent.Mercadinho, 8f, 20f, true) }, bed = 22f,
                jobLines = new[] { "Feijão em lata, carne-seca, maçã. Coisa que aguenta estrada.", "Abro às oito, fecho às oito. Doze horas e nenhum dia de folga.", "O caminhão de entrega vem de Millbrook às quintas. Se faltar alguma coisa, é por isso." },
            });
            People.Add(new PersonDef
            {
                id = "dutch_kessler", displayName = "Dutch Kessler", model = "vale_mechanic", female = false,
                role = "mecânico da Oficina Rural", home = "fundos_oficina", work = PlacesContent.Oficina, routine = "turno_oficina",
                plan = { new Stop(PlacesContent.Oficina, 7f, 12f, true), new Stop(PlacesContent.Encruzilhada, -1f, 12.8f), new Stop(PlacesContent.Oficina, -1f, 18f) }, bed = 21.5f,
                jobLines = new[] { "Motor de picape eu conheço pelo barulho. A sua está pedindo óleo.", "Guincho a qualquer hora. Se eu não estiver aqui, o telefone da parede toca lá nos fundos.", "Peça de Ford demora uma semana pra chegar. Melhor não quebrar nada." },
                walkLines = new[] { "Almoço. Meia hora e volto pra oficina — se o senhor precisar, o recado na porta diz onde estou." },
            });

            // ---- Ashford: people on the sidewalks (they used to walk fixed loops; now they live somewhere and go places)
            Resident("hal_hutchins", "Hal Hutchins", "ash_m0", false, "aposentado da Rua Maple", "casa_maple_n1", 22f,
                new List<Stop> { new Stop(PlacesContent.CopperKettle, 7.5f, 9f), new Stop(PlacesContent.Praca, -1f, 11.5f), new Stop(PlacesContent.MercadoLane, -1f, 12.2f) },
                new List<Stop> { new Stop(PlacesContent.Praca, 8.5f, 11f), new Stop(PlacesContent.CopperKettle, -1f, 13.5f), new Stop(PlacesContent.Praca, -1f, 16f) });
            Resident("rudy_okoro", "Rudy Okoro", "ash_m2", false, "hóspede da pensão, coruja do Copper Kettle", "pensao", 25.3f,
                new List<Stop> { new Stop(PlacesContent.MercadoLane, 11.5f, 12.2f), new Stop(PlacesContent.Praca, -1f, 15f), new Stop(Stop.Home, -1f, 20f), new Stop(PlacesContent.CopperKettle, -1f, 24.8f) },
                new List<Stop> { new Stop(PlacesContent.Rota9, 12f, 13.5f), new Stop(Stop.Home, -1f, 20f), new Stop(PlacesContent.CopperKettle, -1f, 24.8f) });
            Resident("darlene_fisk", "Darlene Fisk", "ash_f1", true, "moradora da Rua Maple", "casa_maple_s1", 21.5f,
                new List<Stop> { new Stop(PlacesContent.MercadoLane, 8.5f, 9.4f), new Stop(PlacesContent.CopperKettle, -1f, 10.5f), new Stop(PlacesContent.Praca, -1f, 12.5f) },
                new List<Stop> { new Stop(PlacesContent.Rota9, 9f, 10.5f), new Stop(PlacesContent.MercadoLane, -1f, 11.3f), new Stop(Stop.Home, -1f, 15f), new Stop(PlacesContent.Praca, -1f, 17f) });
            Resident("ned_simms", "Ned Simms", "ash_m3", false, "morador da Rua Maple", "casa_maple_s2", 22f,
                new List<Stop> { new Stop(PlacesContent.Praca, 9.5f, 12f), new Stop(PlacesContent.Rota9, -1f, 13.5f), new Stop(PlacesContent.Praca, -1f, 16f) },
                new List<Stop> { new Stop(PlacesContent.CopperKettle, 10f, 11.5f), new Stop(PlacesContent.Praca, -1f, 15f) });
            Resident("ivy_moreau", "Ivy Moreau", "ash_f3", true, "moradora da Rua Oak, coruja do Copper Kettle", "casa_oak_5", 25f,
                new List<Stop> { new Stop(PlacesContent.MercadoLane, 11f, 11.8f), new Stop(PlacesContent.Praca, -1f, 14.5f), new Stop(Stop.Home, -1f, 19.5f), new Stop(PlacesContent.CopperKettle, -1f, 24.5f) },
                new List<Stop> { new Stop(PlacesContent.Praca, 13f, 16f), new Stop(Stop.Home, -1f, 19.5f), new Stop(PlacesContent.CopperKettle, -1f, 24.5f) });
            Resident("marcus_bell", "Marcus Bell", "ash_m4", false, "morador da Rua Maple", "casa_maple_s3", 22.5f,
                new List<Stop> { new Stop(PlacesContent.MercadoLane, 9f, 9.8f), new Stop(PlacesContent.Rota9, -1f, 12.5f), new Stop(PlacesContent.Praca, -1f, 14f) },
                new List<Stop> { new Stop(PlacesContent.Praca, 10f, 12f), new Stop(PlacesContent.CopperKettle, -1f, 13.2f), new Stop(Stop.Home, -1f, 18.3f), new Stop(PlacesContent.Rota9, -1f, 20f) });
            Resident("betty_lund", "Betty Lund", "ash_f4", true, "hóspede antiga da pensão", "pensao", 21f,
                new List<Stop> { new Stop(PlacesContent.CopperKettle, 8f, 9.5f), new Stop(PlacesContent.MercadoLane, -1f, 10.3f), new Stop(PlacesContent.Praca, -1f, 12f) },
                new List<Stop> { new Stop(PlacesContent.Praca, 9.5f, 11.5f), new Stop(PlacesContent.Rota9, -1f, 13f) });

            // ---- Ashford: people at work (the nine of the WorkersCheck smoke test, same models and lines as before)
            var fa = WorldMap.AshFarmA; var fb = WorldMap.AshFarmB;
            Worker("frank_delaney", "Frank Delaney", "ash_butcher", false, "açougueiro do Mercado Lane", "casa_maple_n2", PlacesContent.MercadoLane, 7f, 19f, null);
            Worker("roy_tanner", "Roy Tanner", "ash_carpenter", false, "carpinteiro da loja de ferragens", "casa_maple_n3", "ferragens_tan", 8f, 17f,
                Beat(6f, 18f, G(893f, 26.7f), G(898.5f, 26.7f), G(896f, 25.4f), G(889f, 26.7f)),
                odd: new List<Stop> { new Stop("ferragens_tan", 8f, 17f, true), new Stop(PlacesContent.CopperKettle, -1f, 18.5f) });
            Worker("owen_park", "Owen Park", "ash_clerk", false, "atendente do Copper Kettle", "casa_oak_2", PlacesContent.CopperKettle, 6.5f, 15f, null);
            Worker("andre_wallace", "Andre Wallace", "ash_guard", false, "segurança do cinema", "casa_oak_3", "cinema_rex", 10f, 22f,
                Beat(10f, 25f, G(911f, 13.3f), G(917f, 13.3f)));
            Worker("loretta_banks", "Loretta Banks", "ash_guardf", true, "segurança do fórum", "casa_maple_n4", "forum", 8f, 17f,
                Beat(10f, 25f, G(933.5f, 13.3f), G(939.5f, 13.3f), G(936.5f, 14.4f)));
            Worker("claire_dunmore", "Claire Dunmore", "ash_traveler", true, "hóspede da pensão", "pensao", "calcada_pensao", 9.5f, 17f,
                Beat(4f, 12f, G(858f, 13.4f), G(845f, 13.4f), G(858f, 13.4f), G(872f, 13.4f)),
                odd: new List<Stop> { new Stop(PlacesContent.CopperKettle, 8f, 9.2f), new Stop("calcada_pensao", -1f, 13f), new Stop(PlacesContent.Praca, -1f, 15.5f) }, arriveBy: false);
            Worker("mel_tucker", "Mel Tucker", "ash_postman", false, "carteiro", "casa_oak_4", "rota_correio", 8f, 14f,
                Beat(3f, 7f, G(842f, 26.7f), G(856f, 26.7f), G(877f, 26.7f), G(896f, 26.7f), G(915f, 26.7f), G(940f, 26.7f), G(940f, 13.3f), G(914f, 13.3f), G(880f, 13.3f), G(858f, 13.3f), G(842f, 13.3f)));
            Worker("hector_ruiz", "Hector Ruiz", "ash_farmer", false, "peão do Sítio Kowalski", "pensao", "sitio_kowalski", 7f, 17f,
                Beat(8f, 20f, G(fa.x + 9f, fa.y + 4f), G(fa.x + 11f, fa.y + 14f), G(fa.x - 6f, fa.y + 11f), G(fa.x + 20f, fa.y - 8f)));
            Worker("carol_brennan", "Carol Brennan", "ash_farmwife", true, "nora da Mae Brennan", "casa_oak_1", "sitio_brennan", 8f, 16f,
                Beat(8f, 20f, G(fb.x + 8f, fb.y - 10f), G(fb.x + 12f, fb.y + 2f), G(fb.x - 8f, fb.y - 9f)));

            // ---- Ashford: the Lanchonete Rota 9 (two shifts), living in the Motel Pinheiral
            People.Add(new PersonDef
            {
                id = "joyce_mabry", displayName = "Joyce Mabry", model = "ash_cook", female = true,
                role = "cozinheira da Lanchonete Rota 9 (manhã)", home = "motel_quarto_2", work = PlacesContent.Rota9, routine = "turno_rota9_manha",
                plan = { new Stop(PlacesContent.Rota9, 6f, 15f, true), new Stop(PlacesContent.MercadoLane, -1f, 15.9f) },
                planOdd = new List<Stop> { new Stop(PlacesContent.Rota9, 6f, 15f, true) }, bed = 21.5f,
                jobLines = new[] { "Hambúrguer, sanduíche, café. Quer torta, atravessa a cidade e pede pro Sal.", "Seis da manhã já tem caminhoneiro na porta. Às três passo a chapa pro Wes.", "Moro no motel aqui do lado. Dois minutos a pé, nenhum minuto de sossego." },
                walkLines = new[] { "Bom dia. A chapa não liga sozinha." },
                homeLines = new[] { "Turno encerrado. Agora é o Wes até meia-noite." },
            });
            People.Add(new PersonDef
            {
                id = "wes_corbin", displayName = "Wes Corbin", model = "ash_cook2", female = false,
                role = "cozinheiro da Lanchonete Rota 9 (noite)", home = "motel_quarto_3", work = PlacesContent.Rota9, routine = "turno_rota9_noite",
                plan = { new Stop(PlacesContent.Rota9, 15f, 24f, true) }, bed = 25f,
                jobLines = new[] { "Fecho à meia-noite. Depois disso, só o Copper Kettle.", "De noite o pessoal do pátio da Voss vem comer quieto. Ninguém fala muito.", "Hambúrguer na chapa, cinco minutos." },
                walkLines = new[] { "Turno da tarde. A Joyce já deve ter deixado a chapa limpa." },
                homeLines = new[] { "Meia-noite. Cama." },
            });
        }

        static Vector3 G(float x, float z) => WorldMap.Ground(new Vector2(x, z));

        static List<BeatPoint> Beat(float waitMin, float waitMax, params Vector3[] pts)
        {
            var l = new List<BeatPoint>();
            for (int i = 0; i < pts.Length; i++)
            {
                Vector3 n = pts[(i + 1) % pts.Length] - pts[i];
                l.Add(new BeatPoint { pos = pts[i], yaw = Mathf.Atan2(n.x, n.z) * Mathf.Rad2Deg, waitMin = waitMin, waitMax = waitMax });
            }
            return l;
        }

        static void Resident(string id, string name, string model, bool female, string role, string home, float bed, List<Stop> even, List<Stop> odd)
        {
            People.Add(new PersonDef { id = id, displayName = name, model = model, female = female, role = role, home = home, routine = "passeios", plan = even, planOdd = odd, bed = bed });
        }

        static void Worker(string id, string name, string model, bool female, string role, string home, string work, float from, float to, List<BeatPoint> beat, List<Stop> odd = null, bool arriveBy = true)
        {
            var p = new PersonDef
            {
                id = id, displayName = name, model = model, female = female, role = role, home = home, work = work, routine = "trabalho",
                plan = new List<Stop> { new Stop(work, from, to, arriveBy) }, planOdd = odd, bed = 22f, ashfordWorker = true,
            };
            if (beat != null) p.beat = beat;
            People.Add(p);
        }
    }
}
