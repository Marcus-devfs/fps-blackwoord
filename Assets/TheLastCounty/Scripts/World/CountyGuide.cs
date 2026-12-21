using System.Text;
using UnityEngine;

namespace TheLastCounty
{
    /// <summary>
    /// "Caderno da xerife": a notebook Ruth Calloway left in the truck's glove box for the state investigator, with
    /// directions to the county's towns, the valley, the hunting grounds and a few forgotten places. Pages are split by
    /// '\f' (the document viewer turns them). Distances and directions are worked out from the map itself, so they
    /// stay true if a place moves. Given once per story (also to stories saved before it existed); not a collectible.
    /// </summary>
    public static class CountyGuide
    {
        public const string DocId = "caderno_xerife";
        public const string Title = "Caderno da xerife: o condado";

        static Vector3 V(Vector2 p) => new Vector3(p.x, 0f, p.y);
        static string B(Vector2 from, Vector2 to) => Discoveries.Bearing(V(from), V(to));
        static Vector2 Poi(string id, Vector2 fallback) { var p = WorldMap.PoiById(id); return p != null ? p.pos : fallback; }
        static Vector2 Site(string id, Vector2 fallback) { var s = Discoveries.Get(id); return s != null ? new Vector2(s.pos.x, s.pos.z) : fallback; }

        public static void Register() => StoryContent.RegisterExtra(DocId, Title, Body());

        public static string Body()
        {
            var town = WorldMap.Town;
            Vector2 posto = Poi("posto", new Vector2(390, -1033)), caminhoes = Poi("caminhoes", new Vector2(790, -760)),
                miller = Poi("miller", new Vector2(120, -830)), oeste = Poi("casa_oeste", new Vector2(-30, -985)),
                dawson = Poi("dawson", new Vector2(860, -1030)), hollis = Poi("cabana", new Vector2(1030, -920)),
                mirante = Poi("mirante", new Vector2(300, -735)), lagoa = WorldMap.Ponds[0].c, diner = Poi("diner", new Vector2(540, -1067)),
                oficina = Poi("oficina", new Vector2(655, -1087));
            Vector2 j = Vector2.Lerp(WorldMap.ValleyJ1, WorldMap.ValleyJ2, 0.5f);
            Vector2 rota9Diner = new Vector2(1030f, 41f);
            Vector2 hadley = Site("posto_hadley", new Vector2(-110, -820)), camp = Site("acampamento_lenhadores", new Vector2(110, 255)),
                ranger = Site("cabana_guarda", new Vector2(420, 290)), cache = Site("esconderijo_vale", new Vector2(1050, -640));

            var sb = new StringBuilder();
            // ---- 1. Blackwood
            sb.Append("Investigador,\n\nO condado é maior do que parece no mapa da secretaria. Anotei o caminho das coisas do jeito que a gente fala aqui: a partir de um lugar que todo mundo conhece. A bússola no alto da tela não mente. — R. Calloway\n\n");
            sb.Append("BLACKWOOD\n");
            sb.Append("· Delegacia e Bar Cervo Negro: no centro, um de cada lado da Rota 9.\n");
            sb.Append("· Capela de São Judas: ").Append(B(town, WorldMap.Church)).Append(" do centro, subindo a Rua da Igreja.\n");
            sb.Append("· Motel Estrela da Rota 9: ").Append(B(town, WorldMap.Motel)).Append(" do centro.\n");
            sb.Append("· Posto Petro 9 (fechado): ").Append(B(town, WorldMap.GasStation)).Append(", na Rota 9.\n");
            sb.Append("· Fazenda Hale: ").Append(B(town, WorldMap.Farm)).Append(", pela Estrada da Fazenda.\n");
            sb.Append("· Fazenda Whitaker: ").Append(B(town, WorldMap.Whitaker)).Append(", pela estrada de terra que sai da Rota 9.\n");
            sb.Append("· Lago Silencioso: ").Append(B(town, WorldMap.Lake)).Append(", pela Trilha do Lago. Dali a Trilha do Caçador segue até a cabana do Amos Kerr, ").Append(B(WorldMap.Lake, WorldMap.HunterCabin)).Append(" do lago.\n");
            sb.Append("· Bosque dos Corvos: ao norte da capela, pela Trilha do Bosque.\n");
            sb.Append("· Passo do Corvo: a Rota 9 sobe a serra a leste, ").Append(B(town, WorldMap.CrowPass)).Append(" do centro.");

            // ---- 2. Ashford
            sb.Append('\f');
            sb.Append("ASHFORD (do outro lado do Passo)\n");
            sb.Append("Depois do Passo a Rota 9 cruza a Ponte do Rio Ash; Ashford fica ").Append(B(WorldMap.Bridge, WorldMap.AshTown)).Append(" da ponte.\n\n");
            sb.Append("· Posto Ashford e Oficina do Gus: na entrada oeste da cidade.\n");
            sb.Append("· Delegacia de Ashford, Copper Kettle (aberto dia e noite), Ferragens Tan e Mercado Lane: na rua principal, lado norte da Rota 9.\n");
            sb.Append("· Mercado Lane (7h às 20h): o Frank compra carne de caça, couro de cervo e pele de lobo. Paga melhor que o vale.\n");
            sb.Append("· Lanchonete Rota 9 (6h à meia-noite) e Motel Pinheiral: na saída leste, ").Append(B(WorldMap.AshTown, rota9Diner)).Append(" do centro.\n");
            sb.Append("· Estrada do Moinho: sai da Rota 9 para o norte, até os sítios da Estrada do Moinho.\n");
            sb.Append("· Rua Elm sobe para o norte; a Estrada Voss vai até a Propriedade Voss, ").Append(B(WorldMap.AshTown, WorldMap.VossEstate)).Append(" do centro.\n");
            sb.Append("· Serraria abandonada: ").Append(B(WorldMap.AshTown, WorldMap.Sawmill)).Append(", pela Estrada da Serraria. A Fazenda Hollow Creek fica logo depois.");

            // ---- 3. Vale do Cedro
            sb.Append('\f');
            sb.Append("VALE DO CEDRO\n");
            sb.Append("A estrada do vale sai da Rota 9 entre o Passo do Corvo e a ponte e desce a serra para o sul. Lá embaixo é outro mundo: pouca gente, muito mato.\n\n");
            sb.Append("· Mirante do Vale: na descida, ").Append(B(j, mirante)).Append(" do entroncamento.\n");
            sb.Append("· Parada de Caminhões: ").Append(B(j, caminhoes)).Append(" do entroncamento. Máquina de lanches 24h.\n");
            sb.Append("· Posto Cedro (6h às 22h) e Mercadinho Cedro (8h às 20h), lado a lado no meio do vale. O mercadinho compra carne de cervo, couro e pele.\n");
            sb.Append("· Lanchonete Encruzilhada (6h às 15h): ").Append(B(posto, diner)).Append(" do posto. Oficina do Dutch (7h às 18h): ").Append(B(posto, oficina)).Append(".\n");
            sb.Append("· Fazenda Miller: ").Append(B(posto, miller)).Append(" do posto. Casa Oeste: ").Append(B(posto, oeste)).Append(".\n");
            sb.Append("· Lagoa do Cedro: ").Append(B(posto, lagoa)).Append(" do posto.\n");
            sb.Append("· Fazenda Dawson: ").Append(B(posto, dawson)).Append(" do posto.\n");
            sb.Append("· Cabana do Hollis Velho: ").Append(B(caminhoes, hollis)).Append(" da parada de caminhões, pela trilha da mata.");

            // ---- 4. Caça
            sb.Append('\f');
            sb.Append("MATO E CAÇA\n");
            sb.Append("Caçar é livre no condado. Cervo sai no começo e no fim do dia; vá agachado, sem correr, e ele não te ouve. Lobo de dia some; à noite anda em bando e, se ficar perto, ataca.\n\n");
            sb.Append("Cervos:\n");
            sb.Append("· Ao norte, entre o Bosque dos Corvos e o lago, ").Append(B(WorldMap.Lake, new Vector2(60, 300))).Append(" do Lago Silencioso.\n");
            sb.Append("· Mata a leste do lago, ").Append(B(WorldMap.Lake, new Vector2(390, 215))).Append(" dele.\n");
            sb.Append("· Mata do Rio Ash, ").Append(B(WorldMap.AshTown, new Vector2(900, 300))).Append(" de Ashford.\n");
            sb.Append("· Mata oeste do vale, ").Append(B(miller, new Vector2(-170, -860))).Append(" da Fazenda Miller.\n");
            sb.Append("· Mato leste do vale, ").Append(B(caminhoes, new Vector2(1100, -700))).Append(" da parada de caminhões.\n");
            sb.Append("Lobos (cuidado):\n");
            sb.Append("· Serra ao norte do Passo, ").Append(B(WorldMap.CrowPass, new Vector2(460, 330))).Append(" dele.\n");
            sb.Append("· Atrás da Propriedade Voss, ").Append(B(WorldMap.VossEstate, new Vector2(1120, 330))).Append(" dela.\n");
            sb.Append("· Fundo do vale: ").Append(B(oeste, new Vector2(-250, -1080))).Append(" da Casa Oeste, e ").Append(B(dawson, new Vector2(1110, -1080))).Append(" da Fazenda Dawson.\n\n");
            sb.Append("Carne e couro: Mercado Lane, em Ashford, ou Mercadinho Cedro, no vale.");

            // ---- 5. Lugares esquecidos
            sb.Append('\f');
            sb.Append("LUGARES ESQUECIDOS\n");
            sb.Append("Coisas que o pessoal me conta e que eu nunca tive tempo de ir ver.\n\n");
            sb.Append("· O velho Hadley tinha um posto de caça na mata oeste do vale, ").Append(B(miller, hadley)).Append(" da Fazenda Miller. O filho, Wes, ainda caça por lá e às vezes para na estrada.\n\n");
            sb.Append("· Uns lenhadores acamparam entre o Bosque dos Corvos e o lago e foram embora às pressas. Fica ").Append(B(WorldMap.Lake, camp)).Append(" do Lago Silencioso.\n\n");
            sb.Append("· O guarda-florestal tinha uma cabana na encosta, ").Append(B(WorldMap.HunterCabin, ranger)).Append(" da cabana do Amos Kerr. Faz tempo que ninguém sobe.\n\n");
            sb.Append("· Os caminhoneiros falam de um barraco no mato ").Append(B(caminhoes, cache)).Append(" da parada. Pode ser conversa. Pode não ser.\n\n");
            // ---- 6. Living County 2.0: what changed on the roads (and what Harper can make hers)
            sb.Append("\fO CONDADO ANDA ESTRANHO\n");
            sb.Append("· Tem assalto em loja de estrada, gente cercada na beira do caminho, carro roubado, \"pedágio\" no meio da estrada. Você pode intervir, conversar, ou seguir viagem — mas o povo comenta, nos dois casos.\n\n");
            sb.Append("· Essa gente não age sozinha. Há uma organização por trás do Vernon e do Lyle: comandantes, chefes de bando, e alguém em cima de todos. Se você mexer com eles, vão procurar você — por onde você anda, não onde você está. Uma picape atrás de você por muito tempo não é coincidência.\n\n");
            sb.Append("· Dizem que usam um galpão da pedreira ").Append(B(town, new Vector2(346, -154))).Append(" de Blackwood e um sítio no fim de uma estrada de terra a oeste. Em Ashford, falam de barracas no mato perto do rio e de uma casa no fundo da mata, ao sul da serraria.\n\n");
            sb.Append("· Polícia do condado: atirar na cidade, ameaçar ou machucar morador, arrombar carro, assaltar balcão — se alguém vir, chama a viatura. Dá para pagar multa, explicar-se, se entregar ou fugir. Apontar arma para policial é outra história. Quem é procurado não é atendido nos balcões.\n\n");
            sb.Append("· Wes Hadley, o filho do velho Hadley, aparece de dia no posto de caça do pai. Se você já resolveu o seu primeiro caso, ele topa andar com você (T: seguir/esperar).\n\n");
            sb.Append("· O Miller vende a égua dele, a Canela, na fazenda do vale (E no cavalo: montar, seguir, ficar; B: desmontar ou assobiar).\n\n");
            sb.Append("· À venda: a casa Nº 41 no vale, a cabana do guarda-florestal e o quarto 5 do Motel Pinheiral. Cama, baú e uma mesa para salvar.\n\n");
            sb.Append("· No Cervo Negro tem sinuca (o Earl aposta) e, de noite, atrás do bar, uma luta que eu finjo não saber que existe.\n\n");
            sb.Append("Tecla M abre o mapa do condado. Boa sorte, investigador.");
            return sb.ToString();
        }
    }

    /// <summary>
    /// Puts the notebook in the investigator's journal a few seconds into play (a new story, or a story saved before
    /// the notebook existed). Adds one document id: nothing else in the save changes.
    /// </summary>
    public class CountyGuideGiver : MonoBehaviour
    {
        float t, calm;

        void Update()
        {
            t -= Time.unscaledDeltaTime;
            if (t > 0f) return;
            t = 1f;
            var p = PlayerController.I; var gm = GameManager.I;
            if (p == null || gm == null || SaveSystem.Restoring || p.Inv.Docs.Contains(CountyGuide.DocId)) { calm = 0f; return; }
            if (gm.State != GameState.Playing || gm.OverlayOpen || MissionManager.I == null || !MissionManager.I.Started) { calm = 0f; return; }
            calm += 1f;
            if (calm < 8f) return;   // after the arrival, not on top of it
            if (StoryContent.Doc(CountyGuide.DocId) == null) CountyGuide.Register();
            p.Inv.Docs.Add(CountyGuide.DocId);
            AudioManager.UI(SoundBank.I?.Paper, 0.7f);
            UIManager.I?.Notify("Novo no diário: " + CountyGuide.Title + "  [Tab]");
            UIManager.I?.Thought("Um caderno no porta-luvas, com um bilhete: \"Para o investigador do estado. — Ruth.\" Ela anotou o caminho de tudo no condado.", 6f);
            SaveSystem.RequestAutosave();
        }
    }
}
