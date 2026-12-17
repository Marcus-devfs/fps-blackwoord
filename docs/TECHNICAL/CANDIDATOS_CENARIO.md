# Construções, quintal e vegetação — triagem de assets CC0 (2026-12-17)

Pesquisa feita para a Etapa 6. Na Etapa 7, 22 dos 30 aprovados entraram na campanha (veja "Integração no condado" no fim). Os aprovados para avaliação estão em `Assets/Game/Art/Candidates/` (créditos em `Assets/Game/Art/Candidates/CREDITS.md`). A cena de comparação vem do menu The Last County > Galeria de candidatos CC0.

Como foi medido: cada arquivo foi aberto no Blender 4.0 (sem Unity), com contagem de triângulos e tamanho em metros (largura × profundidade × altura), e renderizado sob luz neutra para comparar com o estilo do Bubba (PBR realista, desgaste, sem cartoon). Na galeria da Unity, o relatório repete os números com os materiais e a memória de textura reais do glTFast/URP.

## Fontes

| Fonte | Acesso | Resultado |
| --- | --- | --- |
| Poly Haven (API) | Livre | Melhor qualidade: PBR de foto, escala real, CC0. Árvores inviáveis em tempo real (abaixo). Rochas, arbustos, mato, galhos e objetos de quintal são bons |
| OpenGameArt | Livre | Qualidade muito variável. O filtro de licença da busca não funciona: cada página foi conferida uma a uma. A maioria é low poly de 2010–2015 ou estilo brinquedo |
| ambientCG | Livre | Só materiais (madeira, tábua, telha, chapa ondulada, casca, terra). Nenhum modelo de construção ou árvore. Útil depois para texturizar as casas procedurais do jogo |
| Kenney | HTTP 403 para download automático | Não contornado. É CC0, mas o estilo é cartoon e não serve ao condado |
| Freesound, Sketchfab, Quaternius | Login ou host fora da rede liberada | Não usados. Quaternius é CC0, mas low poly estilizado |

## Aprovados para a galeria (30)

**Construções e estruturas**
- *Water Tower* (kindland, OGA): caixa d'água de madeira sobre torre, 1 796 tris, 16 m. É o melhor achado de construção: rural, ferroviário e americano.
- *Warehouse building* (32kda, OGA): armazém ou estábulo de tijolo com telhado de chapa, 344 tris, 52 m de comprimento. Bom de longe; a textura não aguenta close.
- *Old Wood Barn* (carlosjorgereis, OGA): galpão aberto de tábuas, 7 528 tris, 6,5 m. O telhado de palha tem cara europeia; serve de galpão de lenha ou feno nos fundos.
- *Telephone Pole* (carlosjorgereis, OGA): 280 tris, só 6 m de altura. Fraco; está só para comparação.
- *Modular Chainlink Fence* e *Modular Electricity Poles* (Poly Haven): cerca de alambrado com portão e postes de madeira com cruzetas e isoladores. Qualidade alta. O arquivo traz o kit inteiro (89 mil e 200 mil tris); cada peça sozinha custa bem menos, mas teria de ser separada antes de usar.
- *Utility Box 02* (Poly Haven): armário elétrico verde, 6 268 tris.

**Quintal**
- Poly Haven: duas caixas de madeira, tambor plástico azul, escada de extensão, pá enferrujada, marreta, quadro de força.
- OGA: caixa de feira de Yughues (Nobiax), 260 tris.

**Vegetação**
- Poly Haven: shrub_03 (4 variantes, 8 mil tris no total), shrub_04, weed_plant_02, urtiga, grama bermuda (941 tris, cards), dente-de-leão, galhos secos, rocha musgosa (8 pedras, 57 mil tris), toco, tronco caído (102 mil tris; pesado). rock_07 e rock_09 são pedras de 15 a 30 cm, não rochedos.
- OGA, de Yughues (Nobiax): dois arbustos e um mato alto em cards com alpha (176 a 2 044 tris). Leves e realistas o bastante para preencher margens de estrada.

## Recusados

| Asset | Motivo |
| --- | --- |
| Poly Haven `pine_tree_01`, `fir_tree_01`, `pine_sapling_medium`, `tree_small_02` | 17,4 M, 7,9 M, 9,8 M e 4,7 M tris. São escaneamentos para render offline, sem LOD |
| Poly Haven `fir_sapling`, `pine_sapling_small` | 433 mil e 398 mil tris para 3 mudas. Bonitos, mas caros demais para espalhar. Baixados, ficaram fora da pasta |
| Suburb asset pt1 (OGA) | Casas de brinquedo sobre base de grama (estilo maquete) |
| Family house collection (OGA) | Casas europeias simples, textura "baked" fraca |
| Hay bale (OGA, as duas) | Cartoon |
| Free vegetation asset pack (OGA) | Low poly fantasia, sem textura |
| Bushes de Yughues (`02`, `04`, `05`) e hedges | Cercas vivas de jardim europeu; os arbustos 01 e 03 representam o pacote |
| Construction site (OGA) | Low poly de cores chapadas |
| Nobiax modular building | Fachadas urbanas de tijolo, fora do condado rural |
| Wood kit (OGA, loafbrr) | Estilizado |
| Privacy fence (OGA) | Sem textura (cor chapada) |
| Low poly mailbox (OGA) | Paleta de 4 cores, escala errada (4,25 m) |
| Euro pallet (OGA) | FBX 6.1, antigo demais para importar |
| Barn / Open barn (flavio, OGA) | CC-BY-SA 4.0: exigiria liberar o jogo sob a mesma licença |
| Ruined farmhouse, Textured low poly pine, Pine V2 (OGA) | CC-BY (atribuição obrigatória) e qualidade baixa |
| JKM's tree set, 5 pine shrub variations (OGA) | GPL 2.0 |
| Pine Tree, Low polygon pine tree (OGA) | CC0, mas com 129 tris: de 2010, sem textura útil |

## Lacunas

- **Árvores (pinheiros e temperadas) CC0 prontas para jogo e realistas: não encontrei nenhuma nas fontes acessíveis.** O condado continua com os pinheiros CC-BY já importados (Vegetation Set Pine e Coniferous Forest Assets Pack, linha de referência da galeria). O caminho mais promissor seria gerar pinheiros por código, como o jogo já faz com as casas, usando cascas e folhagens CC0 do ambientCG e do Poly Haven. Isso seria uma etapa própria.
- **Casas rurais americanas, celeiros pintados e oficinas CC0 de qualidade:** também não encontrei. As casas do jogo são procedurais e funcionais. A melhoria mais segura seria trocar os materiais por texturas CC0 do ambientCG (tábua de revestimento, telha asfáltica, chapa ondulada), sem mexer na geometria nem nos interiores.
- **Placas de estrada, portões de fazenda e caixas de correio americanas:** nada aproveitável em CC0. Os pacotes que existem são da Kenney (bloqueada e cartoon) ou CC-BY.

## Integração no condado (Etapa 7, 2026-12-17)

Código: `Assets/TheLastCounty/Scripts/World/CountyScenery.cs`, chamado por `ExternalWorldDressing.Place` depois do restante da decoração e antes do NavMesh. Semente fixa (7177): o mapa é o mesmo em toda partida. Nenhuma construção funcional foi trocada ou coberta. Cada peça só entra num lugar livre: fora da pista e do acostamento, sobre o chão (raio), sem tocar outro colisor e, se for grande, em terreno plano. Peças sem lugar livre são puladas e listadas no relatório.

| Onde | O quê |
| --- | --- |
| Fazendas (Blackwood e Ashford) | caixa d'água de madeira, galpão de lenha, armazém de tijolo perto da área industrial de Ashford |
| Main Street de Ashford | 7 pessoas Mint em frente à delegacia, Copper Kettle, ferragens, mercado, pensão, cinema e fórum; caixotes de feira; caixas de luz |
| Postos, oficina e quintais | tambores, caixotes, escada, pá e marreta deitadas no chão |
| Beira de estrada | arbustos, urtiga, dente-de-leão e mato, fora do acostamento |
| Mata | pedras com musgo, galhos secos, tocos e troncos caídos, só onde a floresta é densa |

As pessoas Mint são figuras paradas, sem rig, sem diálogo e sem missão: ficam no cenário como moradores. O catálogo da Mint avisa que elas não estão em escala; o jogo as redimensiona para 1,78 m (homens) e 1,66 m (mulheres). Um balanço leve de respiração roda só a menos de 40 m.

Ficaram de fora, com o motivo:

- `oga_telephone_pole`: poste de 6 m, baixo demais para os EUA.
- `ph_modular_chainlink_fence` e `ph_modular_electricity_poles`: são kits modulares; precisam de montagem ao longo de cercas e da linha de energia, que fica para uma etapa própria.
- `ph_power_box_01`: é de parede; sem um ponto verificável em fachada.
- `ph_rock_07`, `ph_rock_09`: pedregulhos de 10-30 cm, invisíveis na escala do mapa.
- `ph_grass_bermuda_01`, `ph_shrub_04`: placas de grama rasteira; o jogo já tem grama própria.
- `lilac_evening__seated_portrait` e `office-worker-sitting-at-desk` (Mint/Sketchfab): figuras sentadas que pedem um interior; ficam para quando houver um ponto de interior verificável.

O teste de fumaça confere: nenhum modelo ausente no build, as 9 pessoas no mundo, pelo menos 80 peças colocadas, cada pessoa apoiada no chão (até 10 cm) e com altura adulta real. Ele também tira uma captura de cada pessoa (`20_cenario_NN_*.png`).

## Etapa 8

- As 9 pessoas Mint saíram do mapa (`CountyScenery.PlaceStaticPeople = false`): eram figuras paradas, sem rig. Os moradores de Ashford agora são MakeHuman animados, com rotina de trabalho (ver `CONTINUIDADE-SESSAO.md`, Etapa 8).
- A caixa d'água e o galpão de lenha (`oga_old_wood_barn`) estavam deitados: o código zerava a rotação raiz do glTF, que guarda a correção de eixo do arquivo. Agora a rotação do arquivo é mantida.
