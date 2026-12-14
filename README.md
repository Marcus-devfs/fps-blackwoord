# THE LAST COUNTY

FPS de mundo aberto com terror sobrenatural, ambientado em **Blackwood County**, um condado rural americano fictício.
Projeto **Unity 6 (6000.0 LTS) + URP**, single-player, voltado para Mac com Apple Silicon.

O mundo, os modelos, as texturas, os sons, a música e a interface são **gerados por código na inicialização**.
Por isso o projeto não depende de nenhum asset externo, pago ou de terceiros, e não usa personagens ou marcas protegidos.

---

## ⚠️ Estado real do projeto (leia antes)

- O código foi escrito num ambiente **sem Unity instalado**.
- O projeto **não foi aberto, compilado nem executado no Unity**, e **nenhum build foi gerado ou testado**.
- O código C# passou por uma verificação de sintaxe e de consistência interna com o compilador Roslyn (.NET). Esse compilador **não conhece a API real da Unity**.
- É provável que a primeira abertura no Unity mostre alguns erros de compilação pontuais: nomes de API, assinaturas ou avisos de obsoleto. Esses erros devem ser simples de corrigir. Se aparecerem, copie as mensagens do Console e me envie.
- Balanceamento (dano, quantidade de inimigos e munição), desempenho e posicionamento fino de objetos ainda **não foram validados jogando**.

---

## Requisitos

- macOS 13 ou superior, com Mac Apple Silicon (M1/M2/M3/M4).
- **Unity Hub** com o **Unity 6000.0.x LTS** (qualquer patch da série 6000.0).
- O editor de Mac já inclui o build para macOS (Mono). Não é preciso instalar nenhum módulo extra.

## Como abrir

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

## Como gerar o app (.app) para Mac

**Opção A, pelo Editor:** menu **The Last County → Build macOS (Apple Silicon)**.

**Opção B, pelo Terminal, sem abrir o Editor:**
```bash
./build_mac.sh
```
- O script procura o Unity 6 instalado pelo Hub. Se não encontrar, aponte o caminho manualmente:
  ```bash
  UNITY=/Applications/Unity/Hub/Editor/6000.0.XX/Unity.app/Contents/MacOS/Unity ./build_mac.sh
  ```
- O log do processo fica em `build.log`.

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
| F | Lanterna |
| Botão esquerdo | Atirar |
| Botão direito | Mirar |
| R | Recarregar |
| V | Ataque corpo a corpo |
| H | Usar kit médico |
| Tab | Diário: missões, inventário, documentos |
| Esc | Pausa / menu |

No menu de pausa dá para ajustar a sensibilidade, inverter o eixo Y e mudar os volumes. A dificuldade é escolhida no menu principal.

## História e missões

O xerife de Blackwood County pede ajuda: pessoas estão desaparecendo e algo anda pela floresta à noite.
A história é contada por documentos, bilhetes, diários e diálogos, que ficam todos salvos no diário (Tab).

0. **Prólogo:** falar com o xerife na delegacia.
1. **O Desaparecimento:** investigar o posto de gasolina abandonado na Rota 9.
   - Encontrar 3 pistas (rastro de sangue, marcas de garra, rádio da viatura) e o caderno do frentista.
   - Abrir a oficina e enfrentar a primeira criatura.
   - Recuperar o distintivo e voltar ao xerife.
2. **A Fazenda:** procurar a família Hale.
   - Ler o diário da casa e encontrar a chave do celeiro.
   - Sobreviver à emboscada de possuídos.
   - Abrir o celeiro e resgatar o menino Caleb.
3. **A Cabana:** seguir a trilha da floresta até a cabana isolada.
   - Ler o diário e as páginas do ritual.
   - Achar o querosene e queimar o altar.
   - Derrotar **O Oco** e voltar à cidade ao amanhecer.
   - Tela final com estatísticas.

Entre as missões, a exploração é livre, com segredos e suprimentos espalhados pelo mapa. Alguns exemplos:
- caixa d'água
- mausoléu do cemitério
- torre de caça
- acampamento
- caminhonete abandonada
- casa abandonada
- bar Cervo Negro

O ciclo de dia e noite é contínuo. À noite, criaturas extras rondam fora da cidade.

### Locais do mapa

- **Cidade:** delegacia, bar, mercado, loja de ferragens, igreja e cemitério, casas exploráveis.
- **Posto de gasolina:** posto abandonado na Rota 9.
- **Fazenda Hale:** casa, celeiro, silos e milharal.
- **Floresta:** trilhas, cabana isolada e um círculo de pedras.

Estradas de terra e asfalto ligam todos os locais, num único mundo contínuo e sem telas de carregamento.

### Inimigos

| Tipo | Comportamento |
|---|---|
| Possuído | Humano corrompido, ataque corpo a corpo |
| Atirador | Possuído armado que mantém distância |
| Criatura | Rápida, salta sobre o jogador |
| O Oco | Chefe final |

Todos patrulham, investigam ruídos, perseguem, atacam, sofrem dano (com dano extra na cabeça) e morrem com animação de queda procedural, sons e efeitos (criaturas se desfazem).
Os inimigos usam NavMesh gerado em tempo real.

---

## Estrutura do projeto

```
Assets/TheLastCounty/
  Scenes/TheLastCounty.unity     cena única (objeto GameBootstrap)
  Editor/ProjectSetup.cs         configuração automática do URP, materiais e cena
  Editor/BuildScript.cs          build macOS ARM64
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
build_mac.sh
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
- **Mouse preso:** pressione Esc para pausar e liberar o cursor.
