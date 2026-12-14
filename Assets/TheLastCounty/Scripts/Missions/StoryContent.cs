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

        static void Build()
        {
            docs = new Dictionary<string, DocData>();

            // ---------------- mission documents
            Add("notebook_reyes", "Caderno do Ajudante Tom Reyes",
                "12/10 — Terceira ligação esta semana sobre luzes no Bosque dos Corvos. A xerife acha que são adolescentes. Eu não acho.\n\n" +
                "14/10 — Encontrei um cervo na Rota 9. Não foi atropelado. Estava... oco. Sem órgãos, sem sangue, só a pele esticada sobre os ossos.\n\n" +
                "16/10 — O velho Walter Hale passou pela cidade dirigindo de madrugada. Não piscava. Quando falei com ele, respondeu com a voz da mulher dele.\n\n" +
                "17/10 — Vi de novo. Alto demais pra ser um homem, andava de quatro quando achava que ninguém via. Segui as pegadas até o posto Petro 9.\n\n" +
                "17/10, 23h — Tem alguma coisa na oficina. Ouço ela respirando atrás da porta de metal. Vou chamar a Ruth no rádio e conferir. Se alguém ler isso: NÃO ABRA A OFICINA SOZINHO.");

            Add("diary_martha", "Diário de Martha Hale",
                "Walter voltou da cabana do velho Crane diferente. Diz que Silas prometeu trazer a chuva de volta para as plantações. Não chove há quatro meses.\n\n" +
                "As galinhas morreram todas na mesma noite. Nenhuma marca. Só... vazias.\n\n" +
                "Walter não dorme. Fica parado no quintal olhando para o bosque, sussurrando numa língua que eu não conheço. Os olhos dele estão escuros demais.\n\n" +
                "Ontem ele tentou levar o Caleb para o celeiro à noite. Eu tranquei o celeiro e escondi a chave na lata de biscoitos da cozinha. Walter odeia biscoitos, nunca vai procurar ali.\n\n" +
                "Se alguém encontrar isto: o Caleb está escondido. Por favor, encontre meu filho.");

            Add("crane_journal", "Diário de Silas Crane",
                "Ada morreu na primavera. O médico de Blackwood disse que não havia nada a fazer. Ele mentiu. Sempre há algo a fazer.\n\n" +
                "Encontrei o livro no porão da capela, atrás das pedras soltas. Os primeiros colonos sabiam. Debaixo do bosque dorme algo antigo. Eles o chamavam de O Oco. Ele tem fome, e quem o alimenta recebe o que deseja.\n\n" +
                "Fiz o primeiro altar. Ofereci o cervo. À noite ouvi a voz de Ada me chamando do meio das árvores.\n\n" +
                "O Oco quer mais. Quer a terra e quem vive nela. Walter Hale aceitou me ajudar em troca de chuva. Pobre tolo.\n\n" +
                "Ada está quase de volta. Só mais alguns. Só mais alguns.");

            Add("ritual_pages", "Páginas Arrancadas do Rito",
                "...o pacto vive no altar de ossos e no fogo que nunca foi aceso. Enquanto o altar estiver de pé, O Oco caminhará entre nós, vestindo a pele dos que tomou.\n\n" +
                "Para desfazer o pacto: derrame o óleo sobre o altar e acenda. O fogo devolve à terra o que foi prometido.\n\n" +
                "AVISO: quando o altar queimar, O Oco virá em sua forma verdadeira para defender o que é seu. Que Deus tenha piedade de quem estiver diante dele.");

            Add("letter_ada", "Carta de Ada Crane (antiga)",
                "Silas, meu amor,\n\nSe estiver lendo isto, é porque a doença venceu. Não fique preso a esta cabana nem às suas tristezas. " +
                "Plante o jardim, converse com os vizinhos, vá ao bar do Hank às sextas como fazíamos.\n\n" +
                "Prometa que vai me deixar ir. Os mortos precisam descansar, e os vivos precisam viver.\n\nCom todo meu amor,\nAda");

            // ---------------- collectible lore documents
            Add("sheriff_report", "Relatório da Xerife Calloway",
                "Desaparecidos — Condado de Blackwood\n\n1. Daniel Pruitt, 34, caminhoneiro. Visto pela última vez na Rota 9.\n2. Família Hale (Walter, Martha, Caleb). Sem contato há 7 dias.\n3. Ajudante Tom Reyes. Último chamado de rádio: posto Petro 9.\n\n" +
                "Observação pessoal: pedi reforço ao estado três vezes. Mandaram um investigador. Um.");
            Add("missing_poster", "Cartaz de Desaparecido",
                "DESAPARECIDO\nDANIEL PRUITT — 34 anos\nVisto pela última vez dirigindo um caminhão vermelho na Rota 9.\nQualquer informação: Delegacia do Condado de Blackwood.\n\n(Alguém escreveu a caneta embaixo: \"ELE ESTÁ NO BOSQUE. TODOS ESTÃO.\")");
            Add("church_note", "Bilhete do Padre Moore",
                "As pedras do porão foram mexidas. O livro dos fundadores sumiu.\n\nOs fundadores selaram aquilo com fogo e sal há duzentos anos. Se alguém reabrir o pacto, que o Senhor proteja Blackwood. Vou avisar a xerife amanhã cedo.\n\n— Padre E. Moore (não visto desde 9/10)");
            Add("hunter_note", "Bilhete de Caçador",
                "Joe, não volte pra torre de caça. Ontem à noite uma coisa ficou me olhando do meio das árvores por uma hora. Os olhos brilhavam como brasa. Quando atirei, ela riu. RIU, Joe.\n\nDeixei a munição na caixa debaixo da escada. Eu vou embora do condado.");
            Add("lake_note", "Mensagem numa Garrafa",
                "Se o lago está tão quieto é porque os peixes fugiram. Eu também deveria.\n\nQuem desce a trilha do bosque à noite ouve a voz de alguém que ama. Não responda. Nunca responda.");
            Add("tower_note", "Recado na Caixa d'Água",
                "Escondi suprimentos aqui caso a coisa chegue na cidade. Lanterna não espanta ela, mas a deixa lenta. Mire na cabeça.\n— T.R.");
            Add("house_letter", "Carta Inacabada",
                "Querida mãe,\n\nEstamos saindo de Blackwood. Não dá mais. O cachorro do vizinho sumiu, depois o vizinho. À noite alguém bate na janela do segundo andar.\n\nA casa fica pra trás com tudo dentro. Por favor, não venha nos visitar aqui. Nunca.");
            Add("bar_ledger", "Caderno de Fiado do Bar",
                "Silas Crane — 3 garrafas de uísque. Pagou com moedas antigas, de 1800 e pouco.\nWalter Hale — 1 cerveja. Não bebeu. Ficou olhando pro bosque pela janela.\nTom Reyes — café, como sempre. Deixou gorjeta e um bilhete: \"se eu sumir, procure no posto\".");
            Add("gas_log", "Registro do Posto Petro 9",
                "Posto fechado por ordem do condado após o \"incidente\" de agosto. Funcionário Lyle Dawes não compareceu mais.\n\nNota no verso: as bombas ainda têm combustível. A oficina, NÃO ENTRAR.");
        }

        // ---------------- dialogues

        public static DialogueLine[] SheriffIntro() => new[]
        {
            new DialogueLine(Sheriff, "Você deve ser o Harper, o investigador do estado. Achei que mandariam alguém de terno."),
            new DialogueLine(PlayerName, "Terno não combina com estrada de terra. O que está acontecendo em Blackwood, xerife?"),
            new DialogueLine(Sheriff, "Três desaparecimentos em duas semanas. Ontem foi o meu ajudante, Tom Reyes. O último chamado dele veio do posto abandonado na Rota 9, a leste da cidade."),
            new DialogueLine(Sheriff, "O rádio ficou mudo no meio da frase. Antes disso eu ouvi... alguma coisa. Não era um homem."),
            new DialogueLine(PlayerName, "Vou até lá."),
            new DialogueLine(Sheriff, "Leve esta munição. E Harper... não fique na estrada depois que escurecer. As coisas mudam aqui à noite."),
        };

        public static DialogueLine[] SheriffWaitingM1() => new[]
        {
            new DialogueLine(Sheriff, "O posto Petro 9 fica na Rota 9, sentido leste. Siga a estrada, não tem erro. Traga o Tom de volta... ou ao menos respostas."),
        };

        public static DialogueLine[] SheriffAfterM1() => new[]
        {
            new DialogueLine(PlayerName, "Encontrei o distintivo do Reyes no posto. E uma criatura que nenhum livro de biologia descreve. Ela não vai mais incomodar ninguém."),
            new DialogueLine(Sheriff, "Tom... droga. Ele tinha dois filhos."),
            new DialogueLine(Sheriff, "O caderno dele fala do Walter Hale. A família Hale não aparece há uma semana. A fazenda fica a sudoeste, pela estrada de terra que sai da Rota 9, na saída oeste da cidade."),
            new DialogueLine(Sheriff, "Pegue isto: kit médico e mais munição. Se os Hale estiverem vivos, encontre-os."),
        };

        public static DialogueLine[] SheriffWaitingM2() => new[]
        {
            new DialogueLine(Sheriff, "A Fazenda Hale fica a sudoeste. Pegue a estrada de terra na saída oeste da cidade. Cuidado com o Walter."),
        };

        public static DialogueLine[] SheriffWaitingM3() => new[]
        {
            new DialogueLine(Sheriff, "O mandado está assinado. Siga a trilha atrás da capela, ao norte — a cabana do Crane fica no fundo do Bosque dos Corvos."),
            new DialogueLine(Sheriff, "Traga ele vivo se puder, Harper. Mas volte vivo de qualquer jeito."),
        };

        public static DialogueLine[] SheriffAfterM2() => new[]
        {
            new DialogueLine(Sheriff, "Caleb chegou correndo, sujo de terra e tremendo. Está lá dentro, com um cobertor e um chocolate quente. Obrigada, Harper."),
            new DialogueLine(PlayerName, "O Walter não era mais o Walter. Não tive escolha. A Martha foi atrás dele no bosque e não voltou — o Caleb viu."),
            new DialogueLine(Sheriff, "Meu Deus... E o garoto jura que foi o Silas Crane que trouxe aquilo."),
            new DialogueLine(Sheriff, "Acredito nele. Mas não posso invadir a casa de um homem com base no pesadelo de uma criança. Preciso de algo que pare de pé num tribunal."),
            new DialogueLine(Sheriff, "Tem mais uma coisa: o Padre Moore. Sumiu no dia 9, logo depois de me deixar um bilhete sobre o porão da capela. Ninguém procurou direito — todo mundo achou que ele tinha ido embora com medo."),
            new DialogueLine(Sheriff, "Descubra o que aconteceu com o padre. Fale com o Eli, o coveiro, e com a Dorothy, da mercearia. Sem tiros desta vez, investigador: perguntas."),
        };

        public static DialogueLine[] SheriffWaitingMoore() => new[]
        {
            new DialogueLine(Sheriff, "Capela ao norte da cidade. O Eli Marsh cuida do cemitério; a Dorothy, da mercearia, sabe de tudo que se compra e se vende aqui."),
            new DialogueLine(Sheriff, "Anote tudo no diário. Se alguém mentir, a mentira vai aparecer quando você comparar os depoimentos com as provas."),
        };

        public static DialogueLine[] SheriffMooreReady() => new[]
        {
            new DialogueLine(Sheriff, "O Eli confessou? Então me diga, Harper — com provas. Quem matou o Padre Moore?"),
        };

        public static DialogueLine[] SheriffMooreSolved() => new[]
        {
            new DialogueLine(Sheriff, "Moedas de 1821 na cova, na mercearia e no caderno do Hank. Só um homem em Blackwood paga com elas."),
            new DialogueLine(Sheriff, "Silas Crane matou o padre quando foi pego roubando o livro dos fundadores. O Eli vai responder por ocultação de cadáver."),
            new DialogueLine(Sheriff, "Isso é suficiente para um mandado. O padre vai ter um enterro de verdade — e o Crane, um julgamento."),
            new DialogueLine(PlayerName, "Se ainda sobrar um Crane para julgar. O Caleb disse que ele faz altares de ossos no bosque."),
            new DialogueLine(Sheriff, "Então vá preparado. A trilha começa atrás da capela, ao norte. Leve esta munição."),
        };

        public static DialogueLine[] CalebRescue() => new[]
        {
            new DialogueLine(Caleb, "N-não atire! Você... você é de verdade? Não é ele?"),
            new DialogueLine(PlayerName, "Sou investigador. Sua mãe deixou um diário. Você está seguro agora, Caleb."),
            new DialogueLine(Caleb, "Meu pai não é mais meu pai. Ele foi até a cabana do velho Crane e voltou com os olhos pretos. A coisa fala pela boca dele."),
            new DialogueLine(Caleb, "O Crane chamou aquilo. Ele faz altares de ossos no bosque. A cabana fica no fim da trilha que começa atrás da capela, ao norte da cidade."),
            new DialogueLine(PlayerName, "E a sua mãe, Caleb?"),
            new DialogueLine(Caleb, "Ela me trancou aqui pra me proteger. Depois pegou a lanterna e foi atrás do papai no bosque... disse que ia trazer ele de volta. Ela não voltou."),
            new DialogueLine(Caleb, "Se você quer acabar com isso... tem que ser lá. Eu vou correr pra cidade, pra delegacia."),
        };

        public static DialogueLine[] SheriffEnding() => new[]
        {
            new DialogueLine(Sheriff, "Harper! Os cachorros pararam de uivar. As luzes da cidade estão estáveis pela primeira vez em semanas. O que aconteceu lá?"),
            new DialogueLine(PlayerName, "Silas Crane tentou trazer a esposa de volta. Fez um pacto com algo que vivia debaixo do bosque. Eu queimei o altar... e matei o que veio defendê-lo."),
            new DialogueLine(Sheriff, "E o Crane?"),
            new DialogueLine(PlayerName, "Ele deu ao Oco tudo o que tinha. No fim, isso incluiu ele mesmo. Achei a aliança dele no altar — com o nome da Ada."),
            new DialogueLine(PlayerName, "A carteira do Daniel Pruitt também estava lá. E o lenço da Martha Hale. Ela foi atrás do marido até o fim."),
            new DialogueLine(Sheriff, "Pruitt tinha uma filha de seis anos. Vou eu mesma dar a notícia. E o Caleb... vai precisar de alguém."),
            new DialogueLine(Sheriff, "Blackwood te deve muito, investigador. O relatório vai dizer \"homicídio e desaparecimentos solucionados\". O resto, a gente guarda."),
            new DialogueLine(PlayerName, "Deixe as luzes da capela acesas por um tempo, xerife. Só por garantia."),
        };

        public static DialogueLine[] BartenderTalk(bool first) => first ? new[]
        {
            new DialogueLine(Bartender, "Forasteiro, hein? Não vejo cara nova desde que a Rota 9 ficou perigosa à noite."),
            new DialogueLine(Bartender, "Se está atrás dos desaparecidos, pergunte sobre o velho Silas Crane. Viúvo. Mora numa cabana no fundo do Bosque dos Corvos desde que a Ada morreu."),
            new DialogueLine(Bartender, "Ultimamente pagava a bebida com moedas de duzentos anos. Coisa boa não é."),
            new DialogueLine(Bartender, "Toma, um kit de primeiros socorros. Por conta da casa. Você vai precisar mais do que eu."),
        } : new[]
        {
            new DialogueLine(Bartender, "Volta vivo, tá? Ninguém mais paga a conta nesta cidade."),
        };

        public static DialogueLine[] DeputyRadio() => new[]
        {
            new DialogueLine("Rádio da viatura", "...kssshhh... Ruth... a coisa está na oficina... é alta, alta demais... kssshhh... não é um animal..."),
        };
    }
}
