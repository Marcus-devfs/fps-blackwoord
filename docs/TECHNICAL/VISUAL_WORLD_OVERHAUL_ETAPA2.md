# Visual World Overhaul — diagnóstico e proposta (Etapa 2)

> **Situação:** a Etapa 2 foi executada em 22/12/2026 só com recursos gratuitos, sem comprar nada desta lista. O que entrou no jogo está em `CONTINUIDADE-SESSAO.md` (seção "Etapa 2 — Mundo visual e mundo vivo") e em `ASSET_CREDITS.md`.

Data: 2026-12-22. Este documento é só pesquisa e proposta: **nada foi comprado, assinado ou baixado de loja paga**. Preços e compatibilidades vêm das páginas públicas das lojas consultadas nesta data. Antes de qualquer compra, é preciso conferir a página ao vivo: preço, tabela de compatibilidade com a Unity 6000.0 + URP e licença. A decisão de comprar é sua.

## 1. Onde o mundo está hoje

| Área | Situação atual | Problema visível |
|---|---|---|
| Personagens | 75 corpos Rocketbox (MIT), PBR realista, aprovados | São hoje a referência de estilo: **realista PBR**. Tudo que entrar deve combinar com eles |
| Veículos | Pacote *Generic passenger car* (CC-BY 4.0) em todos os carros estacionados desde esta etapa; F-150 externa | Bom. Falta variedade de modelos americanos antigos (sedã anos 90, perua, pickup velha) |
| Construções | Quase todas são **procedurais** (TownBuilder, AshfordWorld, RuralRegion, FarmBuilder), feitas de caixas texturizadas; 4 modelos externos (casa abandonada, sede de fazenda, posto, delegacia) | É o maior salto possível de qualidade: fachadas planas, sem beiral, sem moldura de porta e janela, telhados simples, poucas calçadas com meio-fio |
| Interiores | Mobília procedural e alguns props CC0 (Poly Haven) | Salas vazias e repetidas entre as três cidades |
| Vegetação | Pinheiros externos (Coniferous, PineSet) e mato/arbustos Poly Haven | Faltam árvores de folha larga (carvalho, bordo, choupo) nas cidades, sebes e grama de qualidade nas margens |
| Materiais | Texturas próprias e ambientCG (CC0) em parte | Muita superfície com a mesma madeira e o mesmo reboco |
| Cavalo | Modelo Quaternius (CC0, low poly), andar/trote/galope por velocidade, montar/desmontar, assobio, salvo no save | Funciona, mas o estilo low poly destoa dos personagens novos |

**Conclusão:** personagens e carros já estão no nível realista. O que mais destoa agora são as **construções procedurais**, os **interiores** e o **cavalo**. A proposta é atacar nessa ordem.

## 2. Regra de estilo, para não misturar estilos incompatíveis

- Entra só asset **realista PBR** (metallic/smoothness ou roughness), em escala real e com LOD. Fica de fora tudo que for low poly ou estilizado (Synty POLYGON, Quaternius, Kenney, Pandazole, "Poly - Town"), mesmo que seja barato.
- Época: Meio-Oeste americano contemporâneo com desgaste (anos 1990–2020), sem "velho oeste" de cinema. Pacotes western só servem para peças isoladas: celeiro, cerca de madeira, caixa d'água.
- Um pacote "âncora" por tipo de construção, para que as fachadas de uma cidade venham da mesma família de materiais.

## 3. Fontes pesquisadas

| Fonte | Licença | Uso em Unity comercial | Observação |
|---|---|---|---|
| Unity Asset Store | Standard EULA (por assento) | Sim, dentro do jogo; não pode redistribuir o asset solto | O formato mais fácil de integrar. Exige login e compra na sua conta |
| Fab (Epic) | Fab Standard License ou CC-BY/CC0, conforme o item | Sim: a Epic afirma que a Standard License vale "em qualquer engine" | **Toda a biblioteca Megascans voltou a ser grátis em novembro de 2026**, segundo a Epic e a imprensa. É a melhor fonte de rochas, terreno, vegetação e materiais. Exige conta Epic, e o texto da licença na página precisa ser conferido |
| Sketchfab | Por modelo (CC-BY, CC0, Standard, Editorial) | Só CC-BY/CC0/Standard; "Editorial" não | Bom para peças únicas. Qualidade e topologia variam; exige login |
| Poly Haven / ambientCG | CC0 | Sim | Já usados. Ótimos para materiais, props e HDRI; quase nenhuma construção |
| CGTrader / TurboSquid | Royalty Free (por modelo) | Sim | Têm cavalos e prédios de alta qualidade, mas pagos e quase sempre sem preparo para jogo |

Download automático: daqui só alcanço Poly Haven, ambientCG, OpenGameArt e Kenney. Asset Store, Fab e Sketchfab exigem a sua conta. Por isso, **qualquer item dessas lojas precisa ser obtido por você** e colocado em uma pasta LocalOnly, ou commitado se a licença permitir. Eu não aceito licenças em seu nome.

## 4. Candidatos por área

Preços aproximados, sem impostos, da data da pesquisa. "Conferir" quer dizer que a página não confirmou URP ou Unity 6.

### 4.1 Cidades: fachadas, casas e comércio

| Pacote | Loja | Preço | URP / Unity 6 | Encaixe |
|---|---|---|---|---|
| Residential Buildings Pack (30 casas americanas, 30 garagens, capela, ruas) | Asset Store | conferir | URP e HDRP por conversor | **Âncora para os bairros residenciais** de Blackwood e Ashford |
| Residential Houses – Modular Pack | Asset Store | ~US$ 120 | URP e HDRP | Casas modulares suburbanas; boa variedade de telhados e varandas |
| American Suburb Pack | Asset Store | conferir | Built-in/URP/HDRP, testado em 6000.0.74f1 | Comercial e residencial, com interiores; mais suburbano que rural |
| Town Stores & Streets (lojas com interior, ruas modulares) | Asset Store | conferir | conferir | Bom para a rua principal de Ashford |
| The Wild West – American Western Town | Asset Store | conferir | HDRP com pacote URP | Só peças de madeira (celeiro, alpendre, cerca) para Vale do Cedro |
| Western Town / Village Pack | Asset Store | conferir | HDRP/URP/Built-in (Shader Graph) | Idem: lojas de madeira do vale |

### 4.2 Fazendas e celeiros

| Pacote | Loja | Preço | URP | Encaixe |
|---|---|---|---|---|
| Barn (celeiro, silo com LOD, cata-vento) | Asset Store | conferir | conferir | Modelo clássico americano, ~2 mil tris |
| Farm Barn House | Asset Store | conferir | URP | Conferir o estilo |
| Industrial Silos Pack | Asset Store | conferir | conferir | Silos de grão para a cooperativa do vale |
| Megascans (cercas, feno, madeira velha, chapa) | Fab | grátis (nov/2026) | precisa de material URP | Os detalhes de fazenda |

### 4.3 Interiores

| Pacote | Loja | Preço | URP | Uso no jogo |
|---|---|---|---|---|
| Office and Police Station Pack (Modular), 220+ objetos | Asset Store | ~US$ 69 | URP Lit incluso | **Delegacia de Blackwood** (Ruth) e o escritório estadual |
| HQ Police Station | Asset Store | ~US$ 29 | pacote URP separado | Alternativa mais barata |
| Office, Police Station and Interrogation Room | Asset Store | ~US$ 12 | a descrição diz URP, mas a tabela diverge | Sala de interrogatório; conferir antes |
| Retro Diner 3D Prop Pack | Asset Store | conferir | Built-in/URP/HDRP | Lanchonete de Ashford e o balcão do bar |
| Old School Cafe | Asset Store | conferir | URP já configurado | Café e lanchonete |
| Motel Room Interior (realista) | Asset Store | conferir | conferir | Motel da estrada |
| Poly Haven (props CC0) | grátis | — | já em uso | Completa as casas (louça, ferramentas, caixas) |

Igreja, mercado e casas: não encontrei pacote realista que sirva sozinho. A proposta é montar com o kit residencial (paredes) e props Megascans e Poly Haven.

### 4.4 Vegetação, rochas e terreno

| Pacote | Loja | Preço | URP / Unity 6 | Encaixe |
|---|---|---|---|---|
| **Megascans / Megaplants** | Fab | grátis (nov/2026) | precisa de material URP (há conversores) | **Primeira escolha**: rochas, troncos, mato, árvores escaneadas |
| Toby Foliage Engine – Vegetation Pack | Asset Store | conferir | testado em Unity 6 LTS, SRP 12–17 | Árvores realistas com vento e 5 LODs |
| Trees Package (URP/HDRP), abetos e pinheiros | Asset Store | conferir | URP | Reforça a floresta de coníferas |
| Real Landscapes – Valley Forest | Asset Store | conferir | Unity 6, URP v17 | Cena completa de vale; serve de referência e de fonte de árvores |

### 4.5 Cavalos

| Opção | Preço | O que traz | Avaliação |
|---|---|---|---|
| **Horse Animset Pro (Malbers)** | ~US$ 37–75 (houve 50% de desconto) | Cavalo realista com LOD, sela e rédeas; andar, trote, meio-galope, galope, sprint, salto, nado; montar e desmontar; inclui o Animal Controller | **Recomendado**. É o padrão da Asset Store para montaria. O controle dele **não** substitui o nosso: usaria só o modelo e as animações, ligados ao `HorseDirector` atual, para manter o save (`lc_cavalo`, `cavalo_x/z`) e os comandos |
| Animal Controller (Malbers) sozinho | ~US$ 50 | Só o sistema, sem cavalo | Não comprar: o HAP já o inclui |
| Sketchfab "Horse realistic 3D model demo free" (CC-BY, 100+ animações segundo a página) | grátis com login | Modelo e animações | Pode servir de opção sem custo; é preciso conferir no site a lista de animações, a licença e a topologia |
| CGTrader (cavalos com walk/trot/canter/gallop) | US$ 30–150 | Modelos de alta qualidade | Royalty-free, mas exigem preparo para Unity |

O que o cavalo precisa no jogo, com qualquer modelo:
- blend de andar, trote, meio-galope e galope pela velocidade;
- curva com inclinação do corpo e parada com desaceleração;
- cabeça e pescoço acompanhando o passo;
- câmera montada mais alta, com o mesmo esquema suave da terceira pessoa a pé;
- passos por superfície (terra, asfalto, grama, madeira), relincho e respiração;
- IK das mãos do Harper nas rédeas.

### 4.6 Mundo vivo

Quase tudo aqui é código nosso. Os sistemas já existem: rotinas, estabelecimentos, fauna, eventos de estrada, dia e noite. Os assets que ajudam:
- animações de trabalho para o Rocketbox: varrer, carregar caixa, consertar carro, servir no balcão. O Rocketbox traz poucas, e os pacotes de animação humanoide da Asset Store custam ~US$ 20–60;
- animais de fazenda realistas: vaca, galinha, cachorro. Os da Malbers e o "Farm Animals" são pagos; conferir no Fab;
- sons ambientes: Freesound (CC0/CC-BY), mas não acessível daqui; também há pacotes da Asset Store.

## 5. Identidade proposta para cada cidade

| Cidade | Identidade | Arquitetura | Detalhes |
|---|---|---|---|
| **Blackwood** (sede do condado, da Ruth) | Pequena, envelhecida, de madeira | Casas de tábua (clapboard) com varanda coberta; tijolo só no tribunal e na delegacia; telhados de duas águas com telha asfáltica | Calçadas estreitas com meio-fio, postes de madeira com fios, caixas de correio, bandeira na delegacia, poucas luzes amarelas à noite |
| **Ashford** (comércio da região) | A cidade "maior": rua principal de tijolo | Sobrados de tijolo com vitrine no térreo e letreiro pintado; toldos; motel e posto na entrada | Calçadas largas, semáforo, letreiros de neon (bar, lanchonete), mais tráfego e mais gente de dia |
| **Vale do Cedro** (rural) | Espalhada, de fazenda | Casas de fazenda brancas, celeiros vermelhos, silos, galpões de chapa; cooperativa e mercado de beira de estrada | Cercas de madeira e arame, caixas d'água, estrada de cascalho, poeira, muitas árvores de folha larga |

## 6. Plano em fases (sugestão)

Cada fase termina com CI verde, capturas no laboratório Linux, build Mac e o seu teste.

1. **Fase A, grátis:** Megascans (Fab) + ambientCG + Poly Haven.
   - Materiais novos nas construções procedurais atuais: reboco, tábua, tijolo, telha e concreto, cada cidade com sua paleta.
   - Rochas, troncos e mato escaneados; meio-fio e calçada com material de verdade.
   - Custo zero. Você precisa baixar os itens do Fab com a sua conta, porque eu não alcanço o Fab daqui.
2. **Fase B, construções:** um pacote residencial âncora (~US$ 60–120).
   - Trocar as casas procedurais de Blackwood e Ashford por modelos, mantendo posições, portas que abrem e pontos de missão. As construções de missão mantêm nome e colisão, como foi feito com os carros.
3. **Fase C, interiores:** delegacia (~US$ 30–70), lanchonete e bar (~US$ 20–40), motel.
   - Interiores com objetos interativos: arquivo, telefone, cafeteira, jukebox, cama do motel para dormir e salvar.
4. **Fase D, cavalo:** Horse Animset Pro (~US$ 40–75) ou o modelo CC-BY do Sketchfab.
   - Só modelo e animações; o `HorseDirector` e o save ficam como estão.
5. **Fase E, mundo vivo:** animações de trabalho, animais de fazenda e sons ambientes por cidade e horário.

Estimativa total, se tudo for comprado: **~US$ 200–350**. As fases A e E (parte de código) não custam nada.

## 7. Decisões que dependem de você

1. Se posso contar com uma conta Epic sua para baixar itens Megascans do Fab, e se você mesmo baixa e coloca na pasta LocalOnly. Eu não aceito licença em seu nome.
2. Qual teto de gasto aprovar, se for comprar, e por qual fase começar. Sugiro A, depois B.
3. No cavalo: comprar o HAP ou tentar primeiro o modelo CC-BY gratuito do Sketchfab, que precisa do seu login para baixar.
4. Assets pagos não podem ir para um repositório público como arquivos soltos. Se o repositório for público, eles ficam em LocalOnly, e o build do CI precisa de outro caminho, como um cache privado.

## Fontes consultadas

- Asset Store, cidades: [Residential Buildings Pack](https://unityassetcollection.com/residential-buildings-pack-free-download/) (só a descrição; a compra é na loja oficial), [Residential Houses – Modular](https://www.gameassetdeals.com/asset/277309/residential-houses-modular-pack), [American Suburb](https://assetstore.unity.com/packages/3d/environments/urban/american-suburb-top-down-pack-395606), [Town Stores & Streets](https://assetstore.unity.com/packages/3d/environments/town-stores-streets-shop-interiors-modular-roads-color-variation-383318), [The Wild West](https://assetstore.unity.com/packages/3d/environments/historic/the-wild-west-american-western-town-environment-311832), [Western Town / Village](https://assetstore.unity.com/packages/3d/environments/historic/western-town-village-pack-262862)
- Fazendas: [Barn](https://assetstore.unity.com/packages/3d/environments/urban/barn-54984/reviews), [Farm Barn House](https://assetstore.unity.com/packages/slug/312354), [Industrial Silos](https://assetstore.unity.com/packages/3d/props/industrial/industrial-silos-pack-293195)
- Interiores: [Office and Police Station (Modular)](https://assetstore.unity.com/packages/3d/environments/urban/office-and-police-station-pack-modular-74311), [HQ Police Station](https://marketplace.unity.com/packages/3d/environments/hq-police-station-272577), [Interrogation Room Pack](https://assetstore.unity.com/packages/3d/environments/urban/office-and-police-station-interrogation-room-pack-modular-241928), [Retro Diner](https://discussions.unity.com/t/released-retro-diner-3d-prop-pack/1606082), [Old School Cafe](https://assetstore-fallback.unity.com/packages/3d/environments/old-school-cafe-115963), [Motel Room Interior](https://assetstore.unity.com/packages/3d/environments/motel-room-interior-environment-hotel-level-realistic-357304)
- Vegetação: [Toby Foliage Engine](https://marketplace.unity.com/packages/3d/vegetation/vegetation-pack-toby-foliage-engine-assets-295022), [Trees Package URP/HDRP](https://assetstore.unity.com/packages/3d/vegetation/trees-package-urp-hdrp-192840), [Real Landscapes – Valley Forest](https://assetstore-fallback.unity.com/packages/3d/environments/landscapes/real-landscapes-valley-forest-194338)
- Megascans grátis: [CG Channel](https://cgchannel.com/2026/11/epic-has-made-megascans-free-again-for-good-this-time), [80.lv](https://80.lv/articles/entire-quixel-megascans-library-now-available-for-free/), [lançamento do Fab](https://www.unrealengine.com/blog/fab-epics-new-unified-content-marketplace-launches-today?lang=en-US)
- Cavalos: [Horse Animset Pro](https://assetstore.unity.com/packages/3d/characters/animals/horse-animset-pro-riding-system-79902), [documentação HAP](https://malbersanimations.gitbook.io/animal-controller/riding/hap-riding-system), [Animal Controller](https://assetstore.unity.com/packages/tools/animation/animal-controller-malbers-character-controller-148877/reviews), [Sketchfab: horse realistic demo](https://sketchfab.com/3d-models/horse-realistic-3d-model-demo-free-65d6a70a6721495f938c93e80a5998e4)
