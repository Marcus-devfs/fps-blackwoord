using System.Collections.Generic;

namespace TheLastCounty
{
    public class DocData
    {
        public string id, title, body; public bool collectible = true;
        public DocData(string id, string title, string body) { this.id = id; this.title = title; this.body = body; }
    }

    public struct DialogueLine
    {
        public string speaker, text;
        public DialogueLine(string s, string t) { speaker = s; text = t; }
    }

    /// <summary>All narrative text of the game (documents, notes and dialogues).</summary>
    public static class StoryContent
    {
        public const string PlayerName = "Harper";
        public const string Sheriff = "Xerife Ruth Calloway";
        public const string Bartender = "Hank (barman)";
        public const string Caleb = "Caleb Hale";

        static Dictionary<string, DocData> docs;

        public static DocData Doc(string id)
        {
            if (docs == null) Build();
            return docs.TryGetValue(id, out var d) ? d : null;
        }

        public static int CollectibleTotal { get { if (docs == null) Build(); int n = 0; foreach (var d in docs.Values) if (d.collectible) n++; return n; } }

        static void Add(string id, string title, string body) => docs[id] = new DocData(id, title, body);

        /// <summary>Mundo Livre: notes found off the story's path. Not collectibles (the collectible count stays as it was).</summary>
        public static void RegisterExtra(string id, string title, string body)
        {
            if (docs == null) Build();
            docs[id] = new DocData(id, title, body) { collectible = false };
        }

        static void Build()
        {
            docs = new Dictionary<string, DocData>();

            // ---------------- mission documents
            Add("notebook_reyes", "Caderno do Ajudante Tom Reyes",
                "02/10 — Terceiro caminhão assaltado na Rota 9 em um mês. Sempre de madrugada, sempre entre o posto Petro 9 e a ponte. E nunca quando estou de ronda.\n\n" +
                "05/10 — Daniel Pruitt sumiu com o caminhão vermelho e uma carga de peças. A transportadora diz que ele nunca atrasou uma entrega na vida.\n\n" +
                "09/10 — Mudei o horário da ronda e só contei à xerife. Dois dias depois, assaltaram no exato trecho que eu deixei descoberto. Alguém sabe onde eu estou. Quem mais vê a escala? A viatura passou a semana na oficina...\n\n" +
                "14/10 — Diesel sumindo das bombas do Petro 9, que está fechado desde agosto. O antigo frentista, Lyle Dawes, foi demitido por desviar combustível. Coincidência demais.\n\n" +
                "17/10, 22h — Luz na oficina do posto e barulho de motor pesado. Vou conferir antes de chamar a Ruth. Se alguém ler isto: a placa do caminhão do Pruitt é BWC-4471. Procurem o Lyle.");

            Add("diary_martha", "Diário de Martha Hale",
                "03/10 — Quatro meses sem chuva e o banco quer a fazenda. O Walter arrumou um \"serviço\": guardar umas caixas no celeiro para um tal de Lyle Dawes. \"Não pergunte\", ele disse.\n\n" +
                "11/10 — Caminhões de madrugada. Homens armados no quintal. As caixas têm etiquetas de transportadoras. Isso é carga roubada, Walter.\n\n" +
                "14/10 — O Walter quer sair. O Lyle respondeu que quem sai não sai inteiro. Então o Walter pegou o caderno de entregas do Lyle — datas, cargas, compradores, quem avisa e quem paga. \"É o nosso seguro\", ele disse.\n\n" +
                "15/10 — Walter foi pela mata até a cabana do Silas Crane. O velho é meu padrinho e é o único nesta cidade que não tem medo do Lyle. Vai esconder o caderno e pensar no que fazer.\n\n" +
                "17/10 — Os carros voltaram, com os faróis apagados. Se vierem até a casa, tranco o Caleb no celeiro e escondo a chave na lata de biscoitos. Ninguém procura ali.\n\n" +
                "Se alguém encontrar isto: o Caleb está no celeiro. Por favor, encontre meu filho.");

            Add("crane_journal", "Diário de Silas Crane",
                "A Ada morreu na primavera. A cidade acha que enlouqueci de luto e me chama de bruxo; deixo que achem. Desde então ninguém sobe a trilha, e o silêncio me faz bem.\n\n" +
                "Estou passando a limpo as anotações da Ada sobre os fundadores e a velha história do Oco. Ela adorava desmontar essas lendas: para cada assombração, achava uma lanterna, um cachorro ou um bêbado.\n\n" +
                "05/10 — Um homem ferido bateu na minha porta de madrugada. Daniel Pruitt, caminhoneiro. Perna quebrada e febre. Foi assaltado na Rota 9 e fugiu pela mata. Pediu que eu não chamasse a polícia: ouviu os bandidos dizerem que \"o amigo da cidade\" avisava onde estava a viatura.\n\n" +
                "15/10 — Walter Hale chegou com um caderno e medo nos olhos. Vou esconder os dois aqui até aparecer alguém de fora. Alguém em quem dê pra confiar.\n\n" +
                "17/10 — A Martha chegou sozinha, de madrugada, pela mata. O Caleb ficou trancado no celeiro. Ela quer voltar; o Walter não deixa. Há lanternas no bosque todas as noites.");

            Add("ritual_pages", "Anotações de Ada Crane sobre o Oco",
                "Lenda recolhida dos diários dos fundadores (1823): naquele inverno a colônia perdeu gado e duas crianças, e alguém escreveu que \"o Oco\" morava debaixo do Bosque dos Corvos. Fui atrás dos registros. O gado morreu de frio e as crianças se perderam na neve. É mais fácil contar um monstro do que contar uma culpa.\n\n" +
                "Os \"olhos de brasa\" que aparecem de tempos em tempos são duas lanternas de vidro vermelho, penduradas lado a lado. Os contrabandistas da Lei Seca faziam isso na clareira ao norte para espantar curioso. A \"risada\" é o vento no gargalo de garrafas vazias. Fiz a experiência numa noite de março, e até eu me arrepiei.\n\n" +
                "(Na margem, com a letra do Silas: \"Voltaram a pendurar as lanternas. Não fui eu. Quem duvidar da Ada, que encha uma com o querosene do galpão e olhe da trilha.\")");

            Add("letter_ada", "Carta de Ada Crane (antiga)",
                "Silas, meu amor,\n\nSe estiver lendo isto, é porque a doença venceu. Não fique preso a esta cabana nem às suas tristezas. " +
                "Plante o jardim, converse com os vizinhos, vá ao bar do Hank às sextas como fazíamos.\n\n" +
                "Prometa que vai me deixar ir. Os mortos precisam descansar, e os vivos precisam viver.\n\nCom todo meu amor,\nAda");

            // ---------------- collectible lore documents
            Add("sheriff_report", "Relatório da Xerife Calloway",
                "Desaparecidos — Condado de Blackwood\n\n1. Daniel Pruitt, 34, caminhoneiro. Visto pela última vez na Rota 9 com o caminhão vermelho (placa BWC-4471).\n2. Família Hale (Walter, Martha, Caleb). Sem contato há 7 dias.\n3. Ajudante Tom Reyes. Último chamado de rádio: posto Petro 9.\n\n" +
                "Observação pessoal: metade da cidade culpa o velho Crane, a outra metade culpa \"o Oco\". Eu culpo quem tem caminhão e arma. Pedi reforço ao estado três vezes. Mandaram um investigador. Um.");
            Add("missing_poster", "Cartaz de Desaparecido",
                "DESAPARECIDO\nDANIEL PRUITT — 34 anos\nVisto pela última vez dirigindo um caminhão vermelho na Rota 9.\nQualquer informação: Delegacia do Condado de Blackwood.\n\n(Alguém escreveu a caneta embaixo: \"o caminhão dele passou pelo Petro 9 DEPOIS que ele sumiu\".)");
            Add("church_note", "Bilhete do Padre Moore",
                "Duas noites seguidas ouvi motor de caminhão atrás da capela, depois da meia-noite. Hoje as lajes do porão estavam fora do lugar e há graxa de motor nos degraus.\n\nAlguém está usando a casa de Deus para esconder coisas. Vou descer lá esta noite e avisar a xerife amanhã cedo.\n\n— Padre E. Moore (não visto desde 9/10)");
            Add("hunter_note", "Bilhete de Caçador",
                "Joe, não volte pra torre de caça. Ontem à noite uma coisa ficou me olhando do meio das árvores, perto da clareira velha. Os olhos brilhavam como brasa. Quando atirei, ela riu. RIU, Joe.\n\nDeixei a munição na caixa debaixo da escada. Pode rir de mim no bar, mas eu não piso mais naquele bosque.");
            Add("lake_note", "Mensagem numa Garrafa",
                "Se o lago está tão quieto é porque os peixes fugiram. Eu também deveria.\n\nMinha avó dizia para não responder se uma voz chamasse na trilha à noite. Ontem chamaram. Era um homem, sotaque de fora, perguntando se eu estava sozinho. Não respondi. Corri.");
            Add("tower_note", "Recado na Caixa d'Água",
                "Escondi suprimentos aqui. Daqui de cima se vê a Rota 9 inteira: anote placa, hora e direção de todo caminhão que passar depois da meia-noite.\n— T.R.");
            Add("house_letter", "Carta Inacabada",
                "Querida mãe,\n\nEstamos saindo de Blackwood. Não dá mais. Assaltaram o caminhão do vizinho na estrada, homens armados rondam de carro com os faróis apagados e, à noite, tem luz de lanterna no bosque.\n\nA casa fica pra trás com tudo dentro. Quando a xerife der jeito nisso, quem sabe a gente volta.");
            Add("bar_ledger", "Caderno de Fiado do Bar",
                "Ray Tolliver (mecânico) — 3 garrafas de uísque. Pagou de novo com moedas antigas, \"de 1800 e pouco\". Disse que herdou do avô.\nSilas Crane — não aparece desde o enterro da Ada. Ela sempre pedia a mesa da janela.\nWalter Hale — 2 cervejas fiado. \"Pago quando o serviço do Lyle acertar.\"\nTom Reyes — café, como sempre. Deixou gorjeta e um bilhete: \"se eu sumir, procure no posto\".");
            Add("gas_log", "Registro do Posto Petro 9",
                "Posto fechado por ordem do condado em agosto, depois que o frentista Lyle Dawes foi flagrado desviando combustível.\n\nNota no verso: o cadeado da oficina foi trocado por alguém. O novo não é nosso.");
        }

        // ---------------- dialogues

        public const string Reyes = "Ajudante Tom Reyes";
        public const string Ray = "Ray Tolliver (mecânico)";
        public const string Crane = "Silas Crane";
        public const string Walter = "Walter Hale";
        public const string Martha = "Martha Hale";
        public const string Pruitt = "Daniel Pruitt";
        public const string Lyle = "Lyle Dawes";

        public static DialogueLine[] SheriffIntro() => new[]
        {
            new DialogueLine(Sheriff, "Você deve ser o Harper, o investigador do estado. Achei que mandariam alguém de terno."),
            new DialogueLine(PlayerName, "Terno não combina com estrada de terra. O que está acontecendo em Blackwood, xerife?"),
            new DialogueLine(Sheriff, "Gente sumindo. O caminhoneiro Daniel Pruitt, há duas semanas, na Rota 9. A família Hale, que não aparece na cidade há uma semana. E ontem à noite, o meu ajudante, Tom Reyes."),
            new DialogueLine(Sheriff, "O último chamado do Tom veio do posto Petro 9, fechado desde agosto. Ele falou de um caminhão... depois ouvi tiros e o rádio morreu."),
            new DialogueLine(PlayerName, "Tiros. Então estamos atrás de gente de carne e osso."),
            new DialogueLine(Sheriff, "Metade da cidade vai te dizer que é o Oco, a lenda do bosque, ou o velho Crane fazendo bruxaria. Eu prefiro procurar gente. Comece pelo posto, a leste pela Rota 9."),
            new DialogueLine(Sheriff, "Leve esta munição. E Harper... quem pegou o Tom sabia exatamente onde ele ia estar."),
        };

        public static DialogueLine[] SheriffWaitingM1() => new[]
        {
            new DialogueLine(Sheriff, "O Petro 9 fica na Rota 9, sentido leste. Se o Tom estiver vivo, cada hora conta."),
        };

        public static DialogueLine[] ReyesRescue() => new[]
        {
            new DialogueLine(Reyes, "Harper? A Ruth mandou você? Graças a Deus... corta essa corda, minhas mãos já nem sentem."),
            new DialogueLine(PlayerName, "Calma, ajudante. Quem fez isso?"),
            new DialogueLine(Reyes, "Lyle Dawes, o ex-frentista. Ele e uns cinco homens usam a oficina pra desmanchar os caminhões que assaltam na Rota 9. O caminhão vermelho do Pruitt passou por aqui."),
            new DialogueLine(Reyes, "Quando me pegaram, o Lyle riu e disse: \"nosso amigo da cidade avisou que você vinha\". Só quem via a escala de ronda sabia, Harper."),
            new DialogueLine(Reyes, "E ouvi mais: estão caçando o Walter Hale. Ele levou alguma coisa do Lyle. E falaram do padre... que o padre \"viu o que não devia\"."),
            new DialogueLine(PlayerName, "Consegue andar? A xerife precisa ouvir isso de você."),
            new DialogueLine(Reyes, "Consigo. Vou pela estrada até a delegacia. Vai na frente."),
        };

        public static DialogueLine[] SheriffAfterM1() => new[]
        {
            new DialogueLine(Sheriff, "Você trouxe o Tom de volta. Vivo. Eu... obrigada, Harper. O médico está com ele lá atrás."),
            new DialogueLine(PlayerName, "Uma quadrilha usa o Petro 9 para desmanchar caminhões roubados. O chefe é Lyle Dawes. E alguém da cidade passou a ronda do Reyes para eles."),
            new DialogueLine(Sheriff, "Alguém de dentro. Quem via a escala era eu, o Tom... e quem fica com as viaturas na oficina para revisão."),
            new DialogueLine(Sheriff, "Antes de sair atrás do Lyle no escuro, preciso de algo sólido. E o Tom disse que eles falaram do padre. O Padre Moore sumiu no dia 9, depois de me deixar um bilhete sobre o porão da capela."),
            new DialogueLine(Sheriff, "A cidade jura que o velho Crane fez bruxaria com ele. Eu quero provas. Fale com o Eli, o coveiro, e com a Dorothy, da mercearia. Sem tiros desta vez, investigador: perguntas."),
            new DialogueLine(Sheriff, "Leve o kit médico e a munição. E Harper — não comente o que o Tom ouviu com ninguém."),
        };

        public static DialogueLine[] SheriffWaitingMoore() => new[]
        {
            new DialogueLine(Sheriff, "Capela ao norte da cidade. O Eli Marsh cuida do cemitério; a Dorothy, da mercearia, sabe de tudo que se compra e se vende aqui."),
            new DialogueLine(Sheriff, "Anote tudo no diário. Se alguém mentir, a mentira aparece quando você compara os depoimentos com as provas."),
        };

        public static DialogueLine[] SheriffMooreReady() => new[]
        {
            new DialogueLine(Sheriff, "O Eli confessou? Então me diga, Harper — com provas. Quem matou o Padre Moore?"),
        };

        public static DialogueLine[] SheriffMooreSolved() => new[]
        {
            new DialogueLine(Sheriff, "Moedas de 1821 no túmulo, na mercearia e no caderno do Hank. E quem paga a bebida com elas é o Ray Tolliver."),
            new DialogueLine(Sheriff, "O Ray cuida das viaturas. Sabia a ronda do Tom. A quadrilha escondia carga no porão da capela — e o padre desceu para ver."),
            new DialogueLine(Sheriff, "O Eli vai responder por ocultação de cadáver. Já o Ray..."),
            new DialogueLine(PlayerName, "Está consertando a sua viatura, a cinquenta metros daqui."),
            new DialogueLine(Sheriff, "Então vá buscá-lo antes que alguém dê com a língua nos dentes. Mandado assinado. Sem tiros, se der: eu quero ele falando."),
        };

        public static DialogueLine[] RayFlees() => new[]
        {
            new DialogueLine(Ray, "Investigador... ah, não. Não, não, não. Eu não vou pra cadeia por causa do Lyle!"),
        };

        public static DialogueLine[] RayCaught() => new[]
        {
            new DialogueLine(Ray, "Tá bom! Tá bom, eu paro! Não atira!"),
            new DialogueLine(PlayerName, "Ray Tolliver, você está preso pela morte do Padre Moore."),
            new DialogueLine(Ray, "Foi ele que veio pra cima de mim no porão! Eu só segurei... segurei demais. Eu não queria, juro."),
            new DialogueLine(PlayerName, "E o Reyes? Foi você que passou a ronda dele ao Lyle."),
            new DialogueLine(Ray, "O Lyle paga melhor que o condado. Mas escuta: ele está atrás do Walter Hale. O Walter guardava carga no celeiro e fugiu com o caderno de entregas do Lyle. Tá tudo lá — até o meu nome."),
            new DialogueLine(Ray, "Ontem à noite o Lyle mandou gente pra fazenda dos Hale. Se ainda tinha alguém lá..."),
            new DialogueLine(PlayerName, "Então reze para eu chegar a tempo. Andando. A cela é por ali."),
        };

        public static DialogueLine[] SheriffWaitingM2() => new[]
        {
            new DialogueLine(Sheriff, "O Ray está na cela. A Fazenda Hale fica a sudoeste — estrada de terra na saída oeste da cidade. Se os homens do Lyle ainda estiverem lá, cuidado."),
        };

        public static DialogueLine[] CalebRescue() => new[]
        {
            new DialogueLine(Caleb, "N-não atira! Você... você não é um dos homens do Lyle?"),
            new DialogueLine(PlayerName, "Sou investigador do estado. Sua mãe deixou um diário. Você está seguro, Caleb."),
            new DialogueLine(Caleb, "Eles chegaram de noite, com lanternas e armas. A mamãe me trancou aqui e disse pra eu não fazer barulho de jeito nenhum."),
            new DialogueLine(Caleb, "Depois ela correu pro milharal gritando, pra eles irem atrás dela. Ela ia pra cabana do Sr. Crane, onde o papai está escondido."),
            new DialogueLine(PlayerName, "Silas Crane? A cidade diz que ele faz bruxaria no bosque."),
            new DialogueLine(Caleb, "O Sr. Crane é padrinho da mamãe! Ele me ensinou a pescar. Só ficou triste depois que a Dona Ada morreu. A cabana fica no fim da trilha atrás da capela."),
            new DialogueLine(Caleb, "Eu vou correr pra delegacia. Por favor... acha eles antes do Lyle."),
        };

        public static DialogueLine[] SheriffAfterM2() => new[]
        {
            new DialogueLine(Sheriff, "O Caleb chegou correndo, cheio de feno no cabelo. Está lá dentro com o Tom e um chocolate quente. Obrigada, Harper."),
            new DialogueLine(PlayerName, "O celeiro dos Hale era depósito da quadrilha: a carga do caminhão do Pruitt e diesel do Petro 9. O Walter fugiu com o caderno de entregas do Lyle para a cabana do Silas Crane. A Martha foi atrás."),
            new DialogueLine(Sheriff, "O Crane... A cidade passou anos chamando aquele homem de bruxo, e ele escondendo uma família."),
            new DialogueLine(Sheriff, "Se o Lyle descobrir onde está o caderno, vai até a cabana com tudo o que tem. Vá agora, pela trilha atrás da capela. Eu fico aqui com as crianças e com o Ray trancado."),
        };

        public static DialogueLine[] SheriffWaitingM3() => new[]
        {
            new DialogueLine(Sheriff, "A trilha começa atrás da capela, ao norte. A cabana do Crane fica no fundo do Bosque dos Corvos."),
            new DialogueLine(Sheriff, "Traga os Hale de volta, Harper. E volte vivo também."),
        };

        public static DialogueLine[] CabinTalk() => new[]
        {
            new DialogueLine(Crane, "Abaixe essa arma, filho. Se fosse um dos homens do Lyle, já teria atirado. Você é o investigador do estado."),
            new DialogueLine(PlayerName, "Harper. O Caleb está seguro na delegacia. Vim buscar os Hale."),
            new DialogueLine(Martha, "O Caleb está bem? Ai, meu Deus... obrigada. Obrigada."),
            new DialogueLine(Crane, "Tem mais gente aqui. Aquele no catre é o Daniel Pruitt. Achei ele na mata há duas semanas, com a perna quebrada. Não levei ninguém à cidade porque alguém lá dentro trabalha pro Lyle."),
            new DialogueLine(PlayerName, "Trabalhava. O Ray Tolliver está preso."),
            new DialogueLine(Walter, "O Ray... claro. Investigador, aqui está o caderno do Lyle. Cada caminhão, cada comprador, cada pagamento. E onde ele guarda tudo: no acampamento junto ao caminhão do Pruitt, na mata a oeste, perto da Rota 9."),
            new DialogueLine(Pruitt, "Foram eles que me tiraram da estrada... Cinco, seis homens. O Lyle anda com um rifle e não erra."),
            new DialogueLine(Crane, "A cidade me chama de bruxo desde que a Ada morreu. Deixei falarem: assim ninguém subia a trilha. Mas lanternas estão vindo pelo bosque, filho. Acho que te seguiram."),
        };

        public static DialogueLine[] CraneAfter() => new[]
        {
            new DialogueLine(Crane, "Vá até o acampamento. Eu cuido desta gente. Já enterrei gente demais pra deixar o Lyle levar mais alguém."),
        };

        public static DialogueLine[] SheriffEnding() => new[]
        {
            new DialogueLine(Sheriff, "Harper! O rádio não para: o Lyle Dawes caiu e o acampamento está vazio. O que aconteceu lá?"),
            new DialogueLine(PlayerName, "A quadrilha da Rota 9 acabou. O caderno de entregas, o manifesto do Pruitt e a escala de ronda com a letra do Ray estão aqui. Tudo pronto para o promotor."),
            new DialogueLine(Sheriff, "E os Hale?"),
            new DialogueLine(PlayerName, "Vivos. O Silas Crane escondeu o Walter, a Martha e o Daniel Pruitt na cabana durante duas semanas. O homem que a cidade chamava de bruxo salvou três vidas."),
            new DialogueLine(Sheriff, "Vou dar a notícia à Lucy Pruitt pessoalmente. E vou pedir desculpas ao Silas — em nome do condado inteiro."),
            new DialogueLine(Sheriff, "O Padre Moore vai ter um enterro de verdade. O Ray e o Eli vão a julgamento. E o Tom já está pedindo café."),
            new DialogueLine(PlayerName, "E o \"Oco\", xerife?"),
            new DialogueLine(Sheriff, "Lenda é lenda, Harper. A gente tinha monstros de verdade para pegar — e eles usavam botas. Blackwood te deve muito."),
        };

        public static DialogueLine[] BartenderTalk(bool first) => first ? new[]
        {
            new DialogueLine(Bartender, "Forasteiro, hein? Não vejo cara nova desde que a Rota 9 ficou perigosa à noite."),
            new DialogueLine(Bartender, "Vão te contar que é o Oco, que é o velho Silas Crane fazendo bruxaria. Eu digo: desde que fecharam o Petro 9, caminhão some e diesel some. Fantasma não bebe diesel."),
            new DialogueLine(Bartender, "Eu anoto tudo no meu caderno de fiado. Quem paga, quem deve, quem paga com o quê. Se precisar, está atrás do balcão."),
            new DialogueLine(Bartender, "Toma, um kit de primeiros socorros. Por conta da casa. Você vai precisar mais do que eu."),
        } : new[]
        {
            new DialogueLine(Bartender, GameEvents.Has("bud_asked") && !Cases.Has("hank_alibi") ? "O Bud? Ficou aqui das duas às sete, gritando com o rádio por causa do jogo. Eu e mais cinco testemunhas. Por quê?"
                : GameEvents.Has("ending_talk") ? "Quem diria: o Silas voltou a sentar na mesa da janela. A cidade está respirando, investigador. A próxima é por minha conta."
                : GameEvents.Has("ray_caught") ? "O Ray, preso? Ele consertava a caminhonete de metade da cidade... e pagava o uísque com moeda de museu. Eu devia ter desconfiado."
                : GameEvents.Has("reyes_freed") ? "O Tom voltou! Vivo! Foi a melhor notícia que esta cidade teve em um mês. O café dele é por minha conta até o Natal."
                : "Volta vivo, tá? Ninguém mais paga a conta nesta cidade."),
        };

        public static DialogueLine[] DeputyRadio() => new[]
        {
            new DialogueLine("Rádio da viatura", "...kssshhh... Ruth... o caminhão vermelho do Pruitt está entrando na oficina do Petro 9... placa BWC-44... kssshhh... tem três homens armados, vou chegar mais perto... kssshhh... *tiros*"),
        };
    }
}
