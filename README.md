# THE LAST COUNTY

FPS de mundo aberto de **investigação, aventura, ação e mistério**, ambientado em **Blackwood County**, um condado rural americano fictício.
O sobrenatural aparece de vez em quando; o resto é cidade viva, testemunhas, provas e deduções.
Projeto **Unity 6 (6000.0 LTS) + URP**, single-player, voltado para Mac com Apple Silicon.

- **Modelos 3D reais:** 66 modelos com materiais PBR (móveis, postes, hidrantes, barris, ferramentas, rochas, troncos, samambaias e a pistola em primeira pessoa). Vêm do [Poly Haven](https://polyhaven.com) e são licenciados em **CC0** (domínio público, uso comercial livre). Créditos em `Assets/TheLastCounty/Resources/PH/CREDITS.md`; o conversor está em `Tools/polyhaven/`.
- **Personagens humanos reais:** 29 modelos com esqueleto (77 ossos) e skinning, um por personagem: Harper, Xerife Ruth, Hank, Caleb, Eli, Dorothy, o ajudante Reyes, Walter e Martha Hale, Silas Crane, Daniel Pruitt, o bandido Lyle Dawes e seus capangas, os demais moradores e as criaturas do caso extra. A base é o corpo do [MakeHuman](http://www.makehumancommunity.org/) (**CC0**). Roupas, pele, olhos, cabelo, chapéus e sapatos são gerados por scripts próprios, com tecidos do Poly Haven (CC0). Créditos em `Assets/TheLastCounty/Resources/Characters/CREDITS.md`.
- **Animações de captura de movimento:** 16 clipes (parado, andar, correr, conversar, mirar, atacar, ajoelhar, assustado, morrer…). Foram retargetados da base de mocap da Carnegie Mellon University, cujos termos permitem uso em produtos comerciais. Sobre eles há camadas procedurais: olhar para o alvo, mandíbula ao falar, respiração e reação a tiros.
- **Primeira pessoa:** os braços e as mãos são os da própria Harper, posicionados por IK de dois ossos na pistola real (Poly Haven). A mão de apoio busca o carregador na recarga.
- **Gerado por código:** terreno, construções, sons e música continuam sendo gerados na inicialização.
- **Sem dependências proprietárias:** nenhum asset pago, e nenhum personagem ou marca protegidos.

---

## ✅ Estado do projeto

- **Download:** [`TheLastCounty-Mac.zip`](https://github.com/Marcus-devfs/fps-blackwoord/releases/download/mac-latest/TheLastCounty-Mac.zip), no Release `mac-latest`. Veja abaixo como abrir no macOS.
- **Build real:** compilado pela Unity 6000.0.79f1 no GitHub Actions. O executável é arm64 (Apple Silicon) e tem assinatura ad-hoc, verificada com `codesign`.
- **Teste automático no Mac:** o app compilado roda num runner macOS Apple Silicon (Metal), num smoke test que:
  - carrega o mundo, com os 66 modelos 3D reais, e inicia um jogo;
  - passa por todas as etapas do prólogo e das 4 missões, inclusive "A Capela Vazia". As etapas são forçadas; inimigos gerados no caminho são eliminados;
  - abre e usa as telas de interrogatório e de dedução, apresenta uma evidência e confirma a contradição;
  - abre o diário e a tela final;
  - termina **sem nenhum erro ou exceção**.
- **Conferência visual:** o workflow manual **Linux preview** compila um player Linux e o executa com renderização por software (Mesa). Ele percorre 15 pontos do mapa em vários horários e publica as capturas no Release [`linux-preview`](https://github.com/Marcus-devfs/fps-blackwoord/releases/tag/linux-preview).
  - A GPU virtual dos runners macOS ("Apple Paravirtual device") desenha distorcidas as malhas criadas em runtime. Um teste de calibração mostrou isso até com um cubo simples, por isso as capturas feitas lá servem só de diagnóstico.
- **O que os testes não cobrem:** o teste não pressiona teclas como um jogador. Também não avalia balanceamento nem desempenho num Mac real. Isso só se confirma jogando.

---

## 📦 Build automático (GitHub Actions) → `TheLastCounty-Mac.zip`

O workflow `.github/workflows/build-macos.yml` roda a cada push e também manualmente, em **Actions → Build macOS (Apple Silicon) → Run workflow**.

1. **build** (runner Linux):
   - usa a Unity **6000.0.79f1**, na imagem oficial do GameCI com o módulo macOS Mono;
   - compila os scripts e gera `TheLastCounty.app` (ARM64) pelo método `BuildScript.BuildMacOS`.
2. **package** (runner macOS mais recente, Apple Silicon):
   - confere com `lipo` que o executável é arm64;
   - aplica a assinatura ad-hoc e verifica com `codesign`;
   - gera `TheLastCounty-Mac.zip` com `ditto`;
   - roda o **smoke test**, ou seja, executa o jogo com `-tlcSmokeTest`;
   - se o teste passar, publica o zip no Release **`mac-latest`**.

O zip também fica disponível como *artifact* da execução, por 30 dias, mesmo se o smoke test falhar.

**Refazer só a etapa do Mac, sem recompilar:**
1. Em **Actions → Build macOS (Apple Silicon) → Run workflow**, preencha `build_run_id` com o ID de uma execução anterior cujo build com a Unity passou. O ID é o número no fim da URL da execução.
2. O workflow reaproveita o `.app` dessa execução e roda só a assinatura, o smoke test e a publicação.
3. O `.app` compilado fica guardado por 7 dias.

### O que você precisa configurar (uma vez)

A Unity exige uma licença ativada também no CI. A conta gratuita (Personal) serve.

1. No seu Mac, abra o **Unity Hub** e entre na sua conta Unity.
2. Vá em **Preferences → Licenses → Add → Get a free personal license**. Clique em *Add* mesmo que já apareça uma licença: é esse passo que gera o arquivo.
3. Copie o conteúdo do arquivo de licença:
   ```bash
   cat "/Library/Application Support/Unity/Unity_lic.ulf" | pbcopy
   ```
4. No GitHub, vá em **repositório → Settings → Secrets and variables → Actions → New repository secret** e crie três secrets:

   | Secret | Valor |
   |---|---|
   | `UNITY_LICENSE` | conteúdo do `Unity_lic.ulf` (o que foi copiado acima) |
   | `UNITY_EMAIL` | e-mail da conta Unity |
   | `UNITY_PASSWORD` | senha da conta Unity |

   - O GameCI recomenda uma senha sem caracteres especiais.
   - Com licença Plus/Pro, crie `UNITY_SERIAL` no lugar de `UNITY_LICENSE`.
5. Depois de copiar o `.ulf`, saia da conta no Unity Hub. Isso libera a vaga da licença Personal para o CI.
6. Em **Actions**, rode o workflow **Build macOS (Apple Silicon)**. Ele também roda sozinho no próximo push.
   - O primeiro build leva cerca de 30 a 60 minutos: o runner baixa a imagem da Unity (cerca de 6 GB) e importa o projeto.
   - Com o cache da pasta `Library`, os builds seguintes ficam mais rápidos.

Sem os secrets, o primeiro passo do workflow para com a mensagem "Faltam secrets do repositório", e nada é compilado.

O repositório é público, então os minutos de Actions (Linux e macOS) são gratuitos.

### Baixar e jogar

1. Abra a página **Releases → mac-latest** e baixe `TheLastCounty-Mac.zip`.
2. Dê dois cliques no zip para extrair `TheLastCounty.app` e mova o app para **Aplicativos**.
3. Na primeira vez, o macOS bloqueia apps baixados que não foram notarizados pela Apple. Libere de um destes jeitos:
   - **Pelo Finder:** clique com o botão direito no app → **Abrir** → **Abrir**. No macOS 15, abra **Ajustes do Sistema → Privacidade e Segurança** e clique em **Abrir Mesmo Assim**.
   - **Pelo Terminal:**
     ```bash
     xattr -dr com.apple.quarantine /Applications/TheLastCounty.app
     ```

Para distribuir sem esse aviso, o app precisa ser assinado com um certificado *Developer ID* e notarizado pela Apple. Isso exige uma conta Apple Developer paga e não faz parte deste workflow.

---

## Requisitos

- macOS 13 ou superior, com Mac Apple Silicon (M1/M2/M3/M4).
- **Unity Hub** com o **Unity 6000.0.x LTS** (qualquer patch da série 6000.0).
- O editor de Mac já inclui o build para macOS (Mono). Não é preciso instalar nenhum módulo extra.

## Como abrir o projeto no Unity (opcional, para editar)

1. Clone o repositório:
   ```bash
   git clone https://github.com/marcus-devfs/fps-blackwoord.git
   ```
2. No Unity Hub, clique em **Add → Add project from disk** e selecione a pasta `fps-blackwoord`.
3. Abra o projeto com o Unity 6000.0.x. Se o Hub avisar que a versão é diferente, escolha a sua 6000.0 instalada e confirme.
4. Na primeira abertura, o Unity importa os pacotes: URP, Input System e uGUI.
   - Se aparecer a pergunta sobre ativar o **novo Input System** e reiniciar, as duas respostas funcionam, porque o jogo aceita os dois sistemas de input.
5. Ao terminar de importar, o script `ProjectSetup` roda sozinho e:
   - cria o URP Asset (Forward+, sombras suaves, HDR) e o atribui ao projeto;
   - cria os materiais-base em `Resources/Generated`, para que os shaders entrem no build;
   - configura o Player (Linear, nome, bundle id) e coloca a cena na lista de build;
   - abre a cena `Assets/TheLastCounty/Scenes/TheLastCounty.unity`.

   Esse passo pode ser repetido a qualquer momento pelo menu **The Last County → Configurar Projeto**.
6. Aperte **Play**. O mundo é gerado durante a tela de carregamento (alguns segundos) e depois aparece o menu principal.

## Como gerar o app localmente no seu Mac (alternativa ao CI)

**Opção A, pelo Editor:** menu **The Last County → Build macOS (Apple Silicon)**.

**Opção B, pelo Terminal, sem abrir o Editor:**
```bash
./build_mac.sh
```
- O script procura o Unity 6 instalado pelo Hub. Se não encontrar, aponte o caminho manualmente:
  ```bash
  UNITY=/Applications/Unity/Hub/Editor/6000.0.XX/Unity.app/Contents/MacOS/Unity ./build_mac.sh
  ```
- O log do processo fica em `build.log`, e o script também gera `Builds/macOS/TheLastCounty-Mac.zip`.
- Para rodar também o smoke test automático (executa o jogo e percorre a história):
  ```bash
  SMOKE=1 ./build_mac.sh
  ```

Nas duas opções:
- O app é gerado em `Builds/macOS/TheLastCounty.app`, com arquitetura ARM64.
- O build recebe uma assinatura ad-hoc automática.

### Rodar o app

```bash
open Builds/macOS/TheLastCounty.app
```
Se o macOS bloquear o app ("não pode ser aberto"), rode os dois comandos abaixo e depois abra de novo:
```bash
xattr -dr com.apple.quarantine Builds/macOS/TheLastCounty.app
```
```bash
codesign --force --deep --sign - Builds/macOS/TheLastCounty.app
```

---

## Controles

| Tecla | Ação |
|---|---|
| WASD | Mover |
| Mouse | Olhar |
| Shift | Correr |
| Ctrl | Agachar |
| Espaço | Pular |
| E | Interagir / avançar diálogo |
| F | Lanterna (na mão, quando desarmado; montada na arma, quando armado) |
| Q | Sacar / guardar a arma (o jogo começa desarmado) |
| 1 / 2 / 3 ou roda do mouse | Escolher arma: pistola .45, escopeta calibre 12, rifle .30-06 (as duas últimas são encontradas no mundo) |
| Botão esquerdo | Atirar |
| Botão direito | Mirar |
| R | Recarregar |
| V | Ataque corpo a corpo |
| H | Usar kit médico |
| E (numa cama da delegacia) | Dormir até o amanhecer (das 18:00 às 05:00) |
| Tab | Diário: missões, inventário, documentos |
| Esc | Pausa / menu (salvar, carregar) |

**Caminhonete** (estacionada ao lado do ponto de chegada; `E` perto dela para entrar):

| Tecla | Ação |
|---|---|
| W / S | Acelerar / frear e dar ré |
| A / D | Direção |
| Espaço | Freio de mão |
| F | Faróis (acendem sozinhos à noite) |
| V | Câmera em 3ª pessoa / 1ª pessoa |
| Mouse | Olhar em volta (a câmera volta ao centro sozinha) |
| E | Sair (abaixo de ~12 km/h) |
| R | Desvirar, se capotar |
| Z | Dormir até o amanhecer (parado, das 18:00 às 05:00) |

No menu de pausa dá para ajustar a sensibilidade, inverter o eixo Y e mudar os volumes. A dificuldade é escolhida no menu principal.

### Salvamento

- **Salvamento automático** ao começar cada etapa de missão, ao concluir a campanha, ao acordar depois de dormir e a cada 4 minutos de jogo (aviso discreto no canto inferior direito).
- **Dormir:** nos catres da delegacia ou dentro da caminhonete parada. O relógio pula para 06:30 do dia seguinte e a vida é restaurada. Não funciona com inimigos por perto.
- **Dias e clima:** cada dia tem o próprio clima (céu limpo, nublado ou neblina pela manhã) e uma fase da lua que muda a claridade da noite. A noite passa mais rápido que o dia.
- **Salvar jogo** e **Carregar último jogo salvo** no menu de pausa; **Salvar e sair** grava antes de fechar.
- **Continuar** no menu principal (aparece quando existe um jogo salvo, com a missão, o tempo de jogo e a data).
- O arquivo fica em `~/Library/Application Support/<empresa>/<produto>/thelastcounty_save.json` no macOS (um único slot).
- Ficam salvos: missão e etapa, dia do calendário, casos/evidências/depoimentos do diário, flags da história, inventário, armas e munição (inclusive a do pente), itens coletados, documentos lidos, pistas examinadas, portas destrancadas, vida, posição do jogador, posição da caminhonete e hora do dia.
- Ao carregar no meio de uma etapa de combate, os inimigos daquela etapa voltam (como num ponto de controle).

## História e missões

A xerife de Blackwood County pede ajuda: um caminhoneiro, uma família inteira e o próprio ajudante dela sumiram. A cidade culpa uma lenda do bosque e o velho viúvo Silas Crane. A investigação mostra outra coisa: uma quadrilha de assaltantes de caminhão na Rota 9, com um informante dentro da cidade.
A história é contada por documentos, bilhetes, diários, interrogatórios e diálogos, que ficam todos salvos no diário (Tab).

0. **Prólogo:** falar com a xerife Ruth Calloway na delegacia.
1. **O Desaparecimento:** o ajudante Tom Reyes sumiu no posto Petro 9, fechado desde agosto.
   - Encontrar 3 pistas (cadeado arrombado e trocado, rastro de arrasto com cartucho calibre 12, rádio da viatura) enquanto dois capangas vigiam o posto.
   - Ler o caderno do Reyes: ele investigava assaltos a caminhões e desconfiava do ex-frentista **Lyle Dawes**.
   - Abrir a oficina (desmanche de caminhões roubados), vencer a emboscada e **libertar o Reyes com vida**.
   - Ele conta que "um amigo da cidade" avisou a quadrilha da ronda dele. A xerife abre o caso da quadrilha.
2. **A Capela Vazia** (assassinato, **investigação sem combate** e uma prisão no fim): o que aconteceu com o Padre Moore?
   - Examinar o porão da capela (onde a quadrilha escondia carga roubada), os óculos quebrados e o túmulo dos fundadores revirado (onde há uma moeda de 1821).
   - Interrogar o coveiro **Eli Marsh**.
   - Conferir a versão dele no galpão de ferramentas, com **Dorothy Hollis** (mercearia) e no caderno de fiado do bar.
   - Expor as 3 mentiras dele com a evidência certa. Ele confessa que enterrou o padre a mando de outra pessoa.
   - Dedução com a xerife em 3 perguntas: quem matou o padre (Eli, Walter, Ray ou o "bruxo" Crane?), qual prova sustenta a acusação e qual foi o motivo.
   - **Perseguição:** o mecânico **Ray Tolliver** foge pela rua principal ao ver o investigador. Alcance-o: ele confessa e entrega o próximo alvo da quadrilha, os Hale.
3. **A Fazenda:** os homens do Lyle chegaram antes.
   - Enfrentar os capangas que reviram a fazenda; ler o diário de Martha (dívidas, carga roubada guardada no celeiro, o caderno de entregas que Walter levou como "seguro").
   - Achar a chave do celeiro, deter os reforços, examinar a carga roubada e resgatar Caleb, que conta para onde os pais fugiram.
4. **O Bosque dos Corvos** (final):
   - Seguir a trilha até a cabana de Silas Crane. O "bruxo" da cidade abrigava os Hale e Daniel Pruitt, ferido.
   - Receber o caderno do Lyle e defender a cabana do ataque da quadrilha.
   - Invadir o acampamento junto ao caminhão do Pruitt e enfrentar **Lyle Dawes** (chefe).
   - Recolher as provas (manifesto de carga, escala de ronda escrita pelo Ray, moedas da capela) e voltar à xerife para o encerramento.
   - Depois do final, **Continuar explorando** mantém o mundo aberto para os casos extras.

**Casos extras (opcionais):**
- **A Lenda do Oco** (o único caso sobrenatural): o bilhete do caçador, as falas do Joe Whitaker e as anotações de Ada Crane levam a um altar de ossos dos fundadores, ao norte da cabana. Achar o altar desperta criaturas no fundo do bosque à noite. Queimá-lo com o querosene do galpão invoca **O Oco**.
- **O Relógio da Sra. Abernathy:** testemunha mentirosa (Tommy), álibi confirmado pelo Hank e um culpado inesperado. A recompensa é munição e um kit médico.

**Investigação:** o diário (Tab) tem a aba **Casos e evidências**, com cada caso, suas provas e os depoimentos.

- Num interrogatório, você faz perguntas, e cada resposta vira um depoimento registrado.
- Quando algo não bate, use **Apresentar evidência**. A prova certa expõe a contradição.
- Uma prova errada não pune: a testemunha só diz que aquilo não prova nada.
- As deduções finais são escolhas: quem é o culpado e qual prova sustenta a acusação.

**Cidade viva:** de dia, moradores andam pelas calçadas e conversam. As falas mudam conforme a história avança (o Reyes de volta, a prisão do Ray, o fim da quadrilha). À noite, recolhem-se. Depois do final, o Silas Crane volta à mesa da janela do bar, e os Hale e o Pruitt aparecem na delegacia.

Entre as missões, a exploração é livre, com segredos e suprimentos espalhados pelo mapa. Alguns exemplos:
- caixa d'água
- mausoléu do cemitério
- torre de caça
- acampamento
- caminhonete abandonada
- casa abandonada
- bar Cervo Negro

O jogo começa de manhã, e o ciclo de dia e noite é contínuo: cada hora do jogo dura 1 minuto. Criaturas só rondam o fundo do bosque à noite depois que você encontra o altar do caso extra, e somem quando ele queima.

### Locais do mapa

- **Cidade:** delegacia, bar, mercado, loja de ferragens, igreja e cemitério, casas exploráveis.
- **Posto de gasolina:** posto abandonado na Rota 9.
- **Fazenda Hale:** casa, celeiro, silos e milharal.
- **Floresta:** trilhas, a cabana de Silas Crane, o acampamento da quadrilha junto ao caminhão vermelho e o altar dos fundadores.

Estradas de terra e asfalto ligam todos os locais, num único mundo contínuo e sem telas de carregamento.

### Inimigos

| Tipo | Comportamento |
|---|---|
| Capanga | Membro da quadrilha com pé de cabra, corpo a corpo |
| Pistoleiro | Membro da quadrilha armado que mantém distância |
| Lyle Dawes | Chefe da quadrilha, atirador resistente (final da história) |
| Criatura | Só no caso extra: rápida, salta sobre o jogador |
| O Oco | Chefe do caso extra sobrenatural |

Todos patrulham, investigam ruídos, perseguem, atacam, sofrem dano (com dano extra na cabeça) e morrem com animação de queda (mocap) e sons (criaturas se desfazem). Todos usam modelos humanos com esqueleto; os hitboxes seguem os ossos.
Os inimigos usam NavMesh gerado em tempo real.

---

## Estrutura do projeto

```
Assets/TheLastCounty/
  Scenes/TheLastCounty.unity     cena única (objeto GameBootstrap)
  Editor/ProjectSetup.cs         configuração automática do URP, materiais e cena
  Editor/BuildScript.cs          build macOS ARM64 (-tlcOutput define a saída)
  Scripts/
    Core/          bootstrap, GameManager, input, utilidades, eventos
    Player/        controlador FPS, inventário
    Weapons/       pistola, corpo a corpo, efeitos
    Enemies/       IA, rigs procedurais, tipos de inimigo
    Missions/      missões, textos da história, spawner noturno
    Interactions/  portas, documentos, itens, NPCs, diálogos
    World/         terreno, vegetação, cidade, posto, fazenda, floresta, dia/noite
    Rendering/     texturas, materiais e malhas procedurais
    Audio/         síntese de sons, música e ambiente
    UI/            HUD, menus, diário, telas
Packages/manifest.json
build_mac.sh                     build local no Mac (Unity instalada pelo Hub)
.github/workflows/build-macos.yml  build automático + smoke test + Release
ci/mac_package.sh                confere arm64, assina (ad-hoc) e gera o .zip
ci/mac_smoke_test.sh             executa o jogo e percorre a história inteira
```

### Notas técnicas

- **Entrada:** `GameBootstrap` gera tudo em sequência:
  1. sons (síntese procedural)
  2. terreno
  3. vegetação
  4. construções
  5. NavMesh
  6. iluminação e pós-processamento
  7. jogador, missões e UI

  Se o objeto sumir da cena, ele é recriado automaticamente.
- **Visual:** URP Forward+, sombras em cascata, fog exponencial e céu procedural com sol e lua.
  - Pós-processamento: ACES, bloom, vinheta, grain e color grading.
  - Reflection probe em tempo real e névoa volumétrica por partículas.
- **Áudio:** o vento, a floresta de dia e de noite, os passos por tipo de terreno, os tiros, as criaturas e a música dinâmica de exploração e combate são todos sintetizados. O projeto não tem nenhum arquivo de áudio.
- **Layers usadas:** 2 = jogador, 29 = inimigos, 30 = arma em primeira pessoa (por índice, sem precisar configurar o TagManager).

## Solução de problemas

- **Tudo rosa (magenta):** rode **The Last County → Configurar Projeto**. Depois confira em *Project Settings → Graphics* se `TLC_URP` está atribuído.
- **Erros no Console ao abrir:** veja a seção "Estado real do projeto" acima. Envie as mensagens para correção.
- **Workflow falhou:**
  - Abra a execução em **Actions**.
  - No job *build*, o log mostra os erros de compilação da Unity (procure `error CS`).
  - No job *package*, o artifact `smoke-test-log` traz o log completo do jogo. A linha `TLC_SMOKE_FIRST_ERROR` mostra o primeiro erro.
- **Mouse preso:** pressione Esc para pausar e liberar o cursor.
