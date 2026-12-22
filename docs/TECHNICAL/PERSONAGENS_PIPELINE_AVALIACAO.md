# Personagens: avaliação de um novo pipeline (dezembro de 2026)

Nesta etapa nada foi comprado, assinado ou integrado ao jogo. A campanha, os diálogos, as vozes, as missões, os
sistemas e os identificadores dos NPCs não mudaram. Os personagens atuais (MakeHuman/TLCC em
`Resources/Characters/Meshes`) continuam sendo os que o jogo carrega e servem de fallback.

## 1. Por que mudar

Depois de várias passadas sobre a base MakeHuman (rosto, proporções, pesos, pele), o limite é da própria base:

- a malha é genérica, e as roupas são proxies justos que não têm volume próprio;
- os ombros "viram ombreiras" nas poses com os braços abaixados (os pesos do MakeHuman não resolvem; ver
  `Tools/characters/paused/`);
- a pele e o cabelo são de 2014 (HumanGenWeb) e o resultado continua parecendo boneco de plástico.

Conclusão: não vale continuar refinando essa base.

## 2. Alternativas avaliadas

Os preços e licenças foram conferidos em dezembro de 2026, nas fontes listadas no fim. Precisam ser reconfirmados na
loja antes de qualquer compra.

| Opção | Preço | Licença comercial em jogo | Qualidade visual | Unity 6 URP | Rig / ajustes | Integração com nossas animações (TLCA, ossos MakeHuman) | Desempenho M1–M5 |
|---|---|---|---|---|---|---|---|
| **Continuar MakeHuman (atual)** | grátis | CC0 | baixa: "manequim", roupas pintadas, ombros quebram | sim (já roda) | 118 ossos, pesos ruins nos ombros | nativa | ~32 mil vértices / 43 mil triângulos por NPC |
| **Microsoft Rocketbox** (115 avatares, 417 animações) | grátis | **MIT** (desde 12/2020): pode embarcar, modificar e vender, mantendo o aviso de copyright | média-alta para NPC: anatomia, roupas com volume e caimento, pele fotográfica; rosto em baixo polígono e cabelo em "touca" com poucos cards (padrão ~2012–2015) | sim (FBX + TGA; material URP Lit; sem SSS) | Biped de 80 ossos (dedos completos, 30 ossos faciais) + 176 blendshapes (15 visemas, 52 ARKit, FACS); nenhum ajuste de pesos necessário | **comprovada neste protótipo**: retarget por osso dos nossos clipes (walk, run, kneel, aim, attack, talk, idle) | ~3,9 mil vértices / 7,6 mil triângulos (versão "hipoly"), ou seja ~1/6 do atual |
| **Reallusion Character Creator 5** (+ Headshot 3, conteúdo) | CC5 US$ 299 perpétuo (ou CC 365 US$ 99/ano); Headshot 3 cerca de US$ 129–199; roupas e cabelos à parte | permitida; em jan/2026 a Reallusion juntou a licença "Extended" à "Standard" (exportar para Unity). É preciso confirmar por escrito o limite de personagens por licença para jogos | alta (a mais próxima de RDR2/Skyrim "moderno" a um custo indie): pele em camadas, cabelos em cards de qualidade, roupas com física, rugas | sim, com o pacote gratuito *CC Unity Tools* (URP, com shaders de pele/olho/cabelo) | esqueleto CC padrão + ~140 blendshapes faciais; sem ajuste de pesos | mesmo retarget deste protótipo (troca a tabela de nomes) | 20–60 mil triângulos por personagem com LOD; ok para o elenco principal, LOD obrigatório na multidão |
| **MetaHuman (Epic)** | grátis abaixo de US$ 1 milhão de receita anual | desde o UE 5.6 (jun/2025) pode ser usado na Unity sem royalty; proibido usar em treino de IA | **a mais alta** | não nativo: o rosto usa RigLogic/joints, que a Unity não tem; o groom precisa virar cards; shaders refeitos em URP | exige exportar e bakear blendshapes (plugins de terceiros) e reduzir LOD | possível, mas é a integração mais trabalhosa | LOD0 pesado; no Mac só LOD2–LOD4 para NPCs |
| **Daz Genesis 9** | figura base grátis; cada item precisa de *Interactive License* (historicamente ~US$ 50 por produto, e nem todo produto oferece) | só com licença interativa item por item | alta | bridge Daz→Unity (HDRP/URP parcial) | rig próprio pesado (HD) | retarget possível | pesado sem decimação |
| **Personagens prontos da Asset Store/Fab** (ex.: Western Bundle US$ 125, Bandit US$ 39 com 52 blendshapes, Sheriff US$ 79) | US$ 30–80 por personagem | Asset Store EULA (permite jogo) | variável; a maioria é estilizada ou low-poly, poucos realistas e de estilos diferentes entre si | depende do pacote; vários exigem troca de shader | Humanoid/Epic, normalmente ok | retarget possível | ok |
| **IA: Tripo / Meshy** (+ retopologia e rig) | Tripo Pro US$ 20/mês (o plano grátis é CC BY e **não** cobre uso comercial de forma clara); Meshy é parecido | só nos planos pagos | ruim para humanos em close: roupa fundida ao corpo, sem boca, dentes ou olhos separados, mãos deformadas, sem rig facial | malha OBJ/FBX | rig automático só do corpo; retopologia manual obrigatória | possível depois de retopologia e rig | variável |

### Leitura da tabela

- **Comprar três personagens prontos** não resolve: no mercado quase não há realistas no nosso tema (condado rural,
  xerife, investigador). Cada um teria um estilo, as roupas não combinariam com a campanha, e o jogo tem cerca de
  80 personagens, não três.
- **Ferramenta de criação** é o caminho que escala para o elenco inteiro com um estilo único. O
  **Character Creator 5** é o melhor custo-benefício, mas roda **apenas no Windows**: no Mac seria preciso um PC ou
  uma máquina Windows na nuvem. O teste gratuito de 30 dias permite 30 exportações, o que basta para validar Harper e
  Ruth antes de comprar. O **MetaHuman** é grátis e o mais fiel, mas dá a integração mais cara com Unity URP e o maior
  custo de desempenho.
- **IA** não serve para personagens humanos de primeiro plano hoje. Pode servir para objetos ou estátuas.
- **Rocketbox** é a única base profissional gratuita, com licença clara, rig completo, blendshapes e animações. Foi
  por isso que o protótipo a usou (sem compra). Com ela o salto já é grande no corpo, nas roupas e no rig.

## 3. Protótipo (Rocketbox, sem custo)

Escolhas por coerência com a campanha (identidade, idade e corpo):

| Papel | Avatar Rocketbox | Observação |
|---|---|---|
| Harper (homem, cerca de 42 anos) | `Adults/Male_Adult_05` | rosto marcado, barba curta, colete de campo |
| Ruth (xerife) | `Adults/Female_Adult_09` | mulher madura; a farda de xerife exigirá repintar a textura da roupa (a licença MIT permite) |
| Morador genérico | `Adults/Male_Adult_13` | homem de meia-idade, roupa comum |

Validação, toda feita com os **clipes do próprio jogo** (`Resources/Characters/Anim/*.bytes`) e não com as animações do
pacote, para testar a integração real:

- frente, perfil, costas, corpo inteiro e close do rosto;
- idle, caminhada (duas fases), corrida, braços para cima, ajoelhar, mirar, atacar e conversar;
- rosto com os blendshapes: visema "aa", visema "O", sorriso e piscada/sobrancelha franzida.

Imagens: `docs/TECHNICAL/img/personagens/proto_*.jpg` (folhas completas) e `cmp_*.jpg` (antes e depois com os mesmos
clipes e a mesma luz).

### O que o protótipo demonstra

- **Anatomia e proporções** de adulto real: ombros, peito, quadril, mãos e pés proporcionais, sem o aspecto de
  manequim.
- **Roupas** com volume, gola, bolsos, costuras e caimento, que se deformam junto com o corpo. Não há mais
  "ombreiras" na caminhada nem na corrida.
- **Rig**: cotovelos, joelhos, ombros com os braços erguidos e o agachamento deformam limpo com os pesos originais do
  pacote. Os dedos têm 3 falanges.
- **Pele** fotográfica, com variação de cor, poros e rugas na textura. Rosto e pescoço pertencem à mesma pessoa.
- **Expressões e lip sync**: os 15 visemas e os 52 shapes ARKit funcionam. O nosso lip sync atual (FaceExpressions /
  VoiceDirector) passaria a acionar visemas em vez de só a mandíbula.

### Limites honestos (o que o Rocketbox não alcança)

- Não é RDR2 nem GTA V. É o nível de NPC de jogos de cerca de 2012–2015: silhueta do rosto em baixo polígono (visível
  na orelha e no perfil), cabelo em "touca" com poucos cards e olhos sem malha de umidade.
- Não há roupas de faroeste nem de xerife: será preciso repintar texturas.
- Há rostos repetidos no catálogo (o Gardener_Male_01 usa a mesma cabeça do Male_Adult_05), então a variedade exige
  trocar texturas e cabelos.
- O URP não tem SSS nativo; a pele usa o Lit padrão, como hoje.

## 4. Desempenho (estimativa para Mac M1–M5)

| | atual (MakeHuman) | Rocketbox |
|---|---|---|
| vértices / triângulos por personagem | ~32 mil / ~43 mil | ~3,9 mil / ~7,6 mil |
| ossos | 118 | 80 |
| texturas | 2048 base + mapas 1024 | 7 mapas de 2048 (podem cair para 1024 em NPCs comuns) |
| blendshapes | nenhum (rosto por ossos) | 176 no arquivo; manter ~30 (visemas, piscada, sobrancelhas, sorriso), cerca de 4 MB por modelo |

Resultado esperado: menos custo de GPU e CPU por NPC do que hoje. A memória de blendshapes fica controlada se só os
~30 shapes usados forem importados.

## 5. Recomendação

1. **Abandonar o refinamento do MakeHuman.** A base não chega ao nível pedido.
2. **Agora, sem custo:** adotar o Rocketbox (MIT) como nova camada visual. A sugestão é começar pelos NPCs genéricos e,
   provisoriamente, pelo elenco principal, mantendo os identificadores, as rotinas, as falas e os saves. O trabalho de
   integração:
   - conversor offline FBX → TLCC que rebinda a malha em T-pose com nomes de ossos MakeHuman, para o `HumanAnimator`, o
     `FpsArms` e os clipes atuais funcionarem sem mudança;
   - bloco de blendshapes no formato TLCC e mapeamento dos visemas no lip sync;
   - repintura de roupas (farda de xerife, roupas rurais);
   - troca personagem a personagem, com fallback para o modelo atual.
3. **Para Harper, Ruth e mais 3 a 5 personagens principais (precisa da sua aprovação):** testar o **Character Creator 5
   no período gratuito**, em uma máquina Windows. Se o resultado for aprovado, a compra estimada fica em cerca de
   US$ 430–500 (CC5 + Headshot 3), mais roupas e cabelos. Sem acesso a Windows, a alternativa é o **MetaHuman** (grátis,
   Unreal no Mac), aceitando uma integração bem maior.

Nenhuma dessas etapas foi iniciada no jogo. Elas dependem da sua decisão.

## 6. Ferramentas desta etapa (não entram no build)

- `Tools/characters/rb_view.py`: importa um avatar Rocketbox no Blender, retarget dos clipes TLCA do jogo por osso
  (delta de rotação no mundo, T-pose de referência), aplica blendshapes e renderiza em Cycles. Só para revisão.
- `Tools/characters/blender_view.py` e `pose.py`: renders dos personagens TLCC atuais com os mesmos clipes (as imagens
  de "antes").
- `Tools/characters/shape.py`, `skin_maps.py` e as mudanças em `build_characters.py`/`outfits.py`: o experimento
  MakeHuman da etapa anterior, pausado. Os `.bytes` do jogo **não** foram regerados.
  `Tools/characters/paused/makehuman_body_pass_runtime.patch` guarda as duas pequenas mudanças de runtime/importador
  daquele experimento, que foram retiradas do código para não alterar o jogo.

Os assets Rocketbox **não** foram adicionados ao repositório. Quando houver integração, entram com o aviso MIT em
`ASSET_CREDITS.md`.

## Fontes

- Rocketbox (licença MIT, blendshapes, animações): https://github.com/microsoft/Microsoft-Rocketbox
- Character Creator 5, preço e teste: https://www.reallusion.com/plan-and-pricing/individual/perpetual?product=cc e
  https://reallusion.com/character-creator/download.html
- Reallusion, requisitos (Windows 10/11): https://kb.reallusion.com/Product/53240/System-Requirements
- Reallusion, licenças 2026: https://www.cgchannel.com/2026/01/reallusion-switches-up-iclone-and-character-creator-licensing/
- Headshot 3: https://www.reallusion.com/character-creator/headshot
- CC Unity Tools (URP): https://github.com/soupday/cc_unity_tools_URP/releases
- MetaHuman em outras engines: https://www.cgchannel.com/2025/06/you-can-now-sell-metahumans-or-use-them-in-unity-or-godot/ e
  https://www.metahuman.com/license
- Daz Interactive License: https://www.daz3d.com/interactive-license-info
- Asset Store (exemplos de faroeste): https://assetstore.unity.com/packages/3d/characters/humanoids/humans/sheriff-western-character-wild-west-adventure-survival-survivor--226042
- Tripo, licença e preço: https://www.tripo3d.ai/help/privacy-policy/how-to-use-tripo-models-commercially e https://tripo3d.ai/pricing
