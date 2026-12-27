# THE LAST COUNTY — Continuidade de sessão

## Etapa 1 — Modernização visual (primeira pessoa, armas, NPCs) — 2026-12-14

Branch: `claude/laughing-cerf-g59c5z` (contém `claude/cool-edison-cokrr5` + 1 commit). Alterações **não commitadas**.

### Arquitetura encontrada (resumo)
- Tudo é montado por código: não há Animator Controllers nem prefabs. Câmera principal + câmera overlay de viewmodel (layer 30, sem sombras) em `PlayerController`.
- Personagens: MakeHuman (CC0) em `Resources/Characters/Meshes/*.bytes` (formato TLCC), mocap CMU em `Resources/Characters/Anim`, misturados por `HumanAnimator` (`Characters/Humans.cs`).
- Braços FPS: malha da própria Harper recortada nos braços + IK de dois ossos (`Characters/FpsArms.cs`). Não existe corpo completo da Harper em uso no jogo (só o modelo `harper` reaproveitado nos braços).
- Armas: pistola e rifle com modelos reais Poly Haven (CC0); escopeta procedural (não há escopeta CC0 no Poly Haven).

### 1. O que foi implementado
**Mãos/braços em primeira pessoa (`FpsArms.cs`)**
- Perfis de dedos por empunhadura (`Grip`: Pistol, ForeEnd, Fist, Shell, Bolt) com transição suave; antes todas as armas e a lanterna usavam a pose fixa da pistola.
- Dedo do gatilho anima a cada disparo (`trigger`).
- Alvos secundários de IK (`altR/altL` + pesos) para manipulação de peças.
- `ViewmodelShade`: o viewmodel não recebe sombras (câmera overlay), então mãos e arma ficavam iluminadas pelo sol mesmo dentro de casa. Agora sondas em direção ao sol escurecem as cores-base até o nível só-ambiente quando à sombra (property blocks, removidos ao sol).

**Armas**
- Pistola: mão esquerda puxa o ferrolho quando a recarga é com arma vazia (slide travado); gatilho; inércia de movimento (strafe inclina, pulo/aterrissagem levantam/abaixam).
- Rifle: mão direita vai ao manete do ferrolho a cada ciclo; na recarga o ferrolho fica aberto, a mão alimenta cartuchos (cartucho visível na mão) e fecha o ferrolho no fim. Atirar durante a recarga primeiro fecha o ferrolho.
- Rifle: **correção** — a luneta/cano ficavam ~1,7 cm fora do eixo da câmera na mira (o centro do modelo real não é x=0). Mira e cano agora no eixo real.
- Escopeta: mão esquerda sai da telha, busca cartucho, volta à janela de carga e empurra cada cartucho (cartucho visível). Geometria refeita com seções arredondadas (`MeshBuilder.Loft`): receptor, coronha inteiriça com punho fino, telha com sulcos, boca do cano e tampa do tubo.
- Lanterna na mão: punho fechado em volta do corpo.
- Balanceamento (dano, munição, tempos de recarga, inventário) **inalterado**.

**NPCs (`Humans.cs`, `NpcCharacter.cs`)**
- `FaceRig`: o esqueleto MakeHuman de jogo não tinha pálpebras/sobrancelhas. Na carga do modelo são criados 4 ossos (pálpebra e sobrancelha por olho) e a pele/cílios ao redor são re-pesados. Ângulo de fechamento medido por personagem. Validado offline nos rostos de Ruth, Hank e Harper.
- Piscadas naturais (intervalos variáveis, piscada dupla ocasional), pálpebra levemente relaxada, pálpebra acompanha olhar para baixo, olhos semicerrados ao morrer, olhos arregalados quando assustado.
- Sobrancelhas sobem em ênfases da fala, ao prestar atenção e no susto (`browBias` disponível para scripts).
- Giro no lugar com passos (em vez de girar com os pés plantados) e giro um pouco mais pesado; cadência de caminhada levemente diferente por NPC.
- Diálogos, identificadores, missões: sem alteração.

### 2. Assets adicionados
- Nenhum asset externo novo. Os modelos reais já usados (pistola `service_pistol`, rifle `bolt_action_rifle_7_62`, Poly Haven, CC0) seguem creditados em `Resources/PH/CREDITS.md`.
- Pesquisado: Poly Haven não tem escopeta nem lanterna de mão cilíndrica adequada (`vintage_flashlight` é uma lanterna-caixa de 30 cm). Mixamo exige login Adobe e Sketchfab não está acessível neste ambiente; os rigs atuais (MakeHuman 77 ossos + mocap CMU) não precisam deles.

### 3. Sistemas modificados
`Characters/FpsArms.cs`, `Characters/Humans.cs`, `Weapons/Pistol.cs`, `Weapons/LongGun.cs`, `Weapons/WeaponSystem.cs`, `Interactions/NpcCharacter.cs`, `Rendering/MeshBuilder.cs`, `Core/SmokeTest.cs`.

### 4. Testes
- Sem Unity neste container. Verificação de compilação local: `dotnet` + assemblies de referência `UnityEngine.Modules` (NuGet) + stubs de UGUI/URP. **Nenhum erro novo** (restam só os erros conhecidos de APIs exclusivas da Unity 6, idênticos antes/depois).
- Pesos das pálpebras validados offline (render de malha em Python).
- Smoke test do CI estendido: cada arma agora é esvaziada e recarregada (falha se a recarga não completar ou lançar exceção).
- **Não executados**: jogo rodando, build macOS — dependem do CI (push) ou da Unity no Mac.

### 5. Pendências / riscos
- Poses de mão novas (ferrolho, janela da escopeta, cartucho na mão, punho na lanterna) foram posicionadas por geometria, sem visualização: podem precisar de ajuste fino de alguns centímetros/graus no Mac.
- Corpo completo da Harper não é usado no jogo (sem sombra/reflexo do jogador) — não priorizado.
- NPCs sem bocas/visemas além da mandíbula; sem expressões de sorriso.

### 6. Próximos passos recomendados
1. Commit + push para o CI gerar e validar o build macOS (o release só é publicado se o smoke test passar).
2. Conferir no Mac: recarga das 3 armas, puxar o ferrolho da pistola vazia, mira do rifle, piscadas em close de conversa; ajustar offsets em `LongGun.BuildRifle/BuildShotgun` e `Pistol.BuildModel` se algo atravessar.
3. Depois: expansão do mundo e novas missões (próxima etapa).

## Etapa 2 — Personagens, rosto, mundo vivo e Capítulo 2 — 2026-12-14

Branch: `claude/great-mendel-ivlm62` (fast-forward de `claude/laughing-cerf-g59c5z`). Alterações **não commitadas** (aguardando autorização).

### Personagens (pipeline offline em `Tools/characters/`)
- `build_characters.py` (+ `mhbase.py`, `outfits.py`): veste cada corpo MakeHuman com roupas/sapatos/cabelos/sobrancelhas proxy (CC0, via espelho HumanGenWeb), pele fotográfica com tom ajustado, couro cabeludo tingido, barba procedural, recolor por peça. Rig facial MakeHuman (41 ossos) + 37 *pose units* (`Resources/Characters/Face/units.bytes`, conversão Z-up validada).
- Reconstruídos: Harper, Ruth, Reyes, Hank, Caleb, Tommy, Eli, Dorothy, Gene, Joe, Abernathy, Ray, Martha, Bud, Lucy, Nora, Walter, Crane, Pruitt, Lyle, thug0-2 + elenco novo (Earl, June, Amos, Vernon, Otis, Wade, Cody). poss0-3/gunner/creature intactos.
- Reconstruir: `python3 build_characters.py --mh <makehuman> --proxies <hgw/data> --orig <bytes originais> [ids]`; preview: `python3 check.py <id> out.png`.
- Runtime: `FaceExpressions.cs` (humor por fala, visemas, dor, medo); `Humans.cs` material cutout (flag 8) para cabelo/sobrancelha; `FpsArms.cs` usa mangas da roupa.
- Texturas 2048 só para o elenco principal (`PHTextureImport.Leads`), resto 1024.

### Mundo e sistemas
- `World/Chapter2World.cs`: motel, cabana do Amos + grota, fazenda Whitaker, armazém do Blake (portão trancado), perua dos Parrish, juncos do lago.
- `World/CountyLife.cs`: `Reputation` (contador `rep`, mostrado no diário) e `WorldEvents` (5 eventos de estrada com consequências), criado em `MissionManager.Init`.
- `TownLife`: frequentadores vão ao bar das 17h30 às 23h e conversam; os outros voltam para casa ao entardecer; saudação por reputação e boatos do capítulo 2.
- NPCs reagem a arma apontada (medo, reputação −2/dia).

### Capítulo 2 (`Missions/Chapter2.cs`, `MissionManager` agora `partial`)
- Missões após m3: `c2_parrish`, `c2_bar`, `c2_amos`, `c2_otis`, `c2_blake` + caso extra `luzes` (noite, perto de `Refs.lakeLights`).
- Interrogatórios com contradição: Wade (2x), Bud, Vernon. Deduções/decisões com reputação (Parrish, Bud, Otis, notas promissórias).
- Posição do elenco derivada de flags (`PlaceChapter2Cast`), chamada também em `RestoreWorld` → saves em qualquer etapa.
- Smoke test: guarda 400 etapas + save/load em `c2_otis` etapa 3.

### Testes
- Compilação local (dotnet + stubs): **0 erros novos**. Previews offline dos personagens OK.
- **Não executados**: Unity/CI (precisa de commit + push autorizado).

### Pendências
- Conferir no Mac: alpha do cabelo, mangas nos braços FPS, posições de spots/NPCs do capítulo 2 (offsets estimados pela planta dos prédios).
- Combate (cobertura, reações, corpo a corpo) não alterado nesta etapa.

## Etapa 3 — Correção técnica (posicionamento, rig) e evolução visual — 2026-12-15

Branch: `claude/great-mendel-ivlm62`. Etapa 2 já commitada (222636b, CI verde). Nenhuma missão nova.

### Bugs corrigidos
- **Softlock "Confronte Wade"**: o depoimento que contradiz Wade pertence a outro caso (`amos`) e não aparecia na lista de provas. `Interrogation.extraCases` (Cases.cs) + `UIInquiry` passa a listar as provas desses casos; Wade/Blake usam. Progresso mostra "(2/2 — encerre a conversa)".
- **NPCs flutuando / Wade em cima do balcão**: causa real era o raycast "primeiro acerto" pegando cadeira/balcão. `Ext.StandHeight` (Util.cs) escolhe a superfície de apoio mais alta *plausível* (ignora rigidbodies dinâmicos, superfícies íngremes, colisores pequenos >0,3 m acima da referência). Usado em `NpcCharacter.Create/Teleport/andar`, `MissionManager.Floor`, `TownLife.Make`. Wade movido para trás do balcão (1.8, 0, 0.5).
- **Carros afundando na estrada**: o asfalto fica 0,12 m acima do terreno e os carros eram posicionados na altura do terreno, chatos. `Props.SeatOnWheels` mede a superfície sob cada roda e define altura + arfagem + rolagem (máx. 12°).
- **Perua branca dos Parrish na ponte**: estava a 3 m do bloqueio "ponte desabada" (-382,-13). `WorldMap.ParrishCar` → (-352, -9.5), sobre o acostamento asfaltado norte da Rota 9 (paralelo à pista, 92,6°), lado acessível — a primeira tentativa (-6.6) caiu no barranco e ficou inclinada com roda no ar (visto na captura Linux); `Refs.parrishCar` passa a ser a posição assentada do carro (spots e Earl seguem).
- Logo/anel branco nas camisetas: removido no pipeline (`build_characters.py`, inpaint do anel de baixa saturação) e texturas reconstruídas.

### Rig e postura (`Tools/characters/fix_anim.py`, clipes reescritos em `Resources/Characters/Anim`)
- Medido nos clipes originais: tronco inclinado −15 a −26°, cabeça 36° para baixo no idle, clavículas a ~30°, pés 6–11 cm acima do chão na caminhada (até 26 cm na corrida).
- Correção por clipe com alvos de inclinação de peito/cabeça no espaço do mundo (distribuída em spine/neck/head), clavículas relaxadas, compensação por quadro no ombro (braço mantém a orientação), dedos semi-flexionados, e altura da raiz ajustada para o tornozelo mais baixo tocar o chão (idle/talk/walk/run/aim/scared/look/prowl).
- Verificado só offline (renderizações LBS do Ruth/Hank). Original em git (HEAD antes desta etapa).

### Veículos (`World/CarBody.cs`)
- Carroceria procedural com seções *loft* superelípticas: capô/linha de cintura/porta-malas, caixas de roda redondas, poço escuro, estufa de vidro fumê com teto e colunas A/B/C, para-choques cromados envolventes, grade, faróis, lanternas, placas, retrovisores, frisos, maçanetas, costuras das portas, interior (painel, volante, bancos). Sedã e picape (caçamba com laterais e tampa).
- `Props.Car` usa o novo corpo + colisores coerentes; viatura preto-e-branco com barra de luz no teto novo.
- Caminhonete do jogador (`Vehicle.cs`) usa o mesmo gerador (picape bicolor). Física, WheelColliders, colisores, câmeras e entrada/saída **inalterados**; luzes reposicionadas no corpo novo.

### Vegetação (`World/Vegetation.cs`, `Tools/vegetation/make_cards.py`)
- Texturas-cartão renderizadas offline de modelos Poly Haven CC0: `veg_fir_top_d` (galhos de `fir_sapling`) e `veg_grass_d` (touceiras de `grass_medium_02`). Créditos em `Resources/PH/CREDITS.md`.
- Pinheiros perto (< ~165 m): tronco + 30–70 "guarda-chuvas" de galhos com recorte alfa (~1–1,7 mil triângulos, instanciados). Longe: pinheiro de cones antigo (LOD barato).
- Grama nova; rochas, arbustos e samambaias da vegetação usam os modelos CC0 já no projeto (rock_moss_set_01, shrub_02, fern_02). Fallback procedural se faltar.
- Modelos Poly Haven de árvores inteiras foram descartados: 0,4–17 milhões de polígonos com agulhas em geometria (inviável no M1, e decimar destrói a folhagem).

### Testes desta etapa
- Compilação local (dotnet + stubs): **0 erros novos**.
- Smoke test ganhou: auditoria de altura de NPCs/carros (`TLC_SMOKE ground ...`), capturas `16_parrish_car*`, `17_parked_*`, `18_motel_wade`, e o elenco do capítulo 2 no lineup de personagens.
- CI do commit 60fee3e (run 49434184784): build Unity 6 OK, smoke test macOS `errors=0` (história inteira, saves intro/m3/c2_otis OK, recarga das 3 armas OK, caminhonete dirige e sai, sono OK, auditoria de altura: 31 NPCs/carros, nenhum fora do chão), `mac-latest` publicado.
- Prévia Linux (renderização por software, run 49436420939) conferida visualmente: Wade atrás do balcão, postura ereta no lineup, carros novos na cidade, pinheiros de cartões na floresta. Defeitos vistos e corrigidos no commit seguinte: perua dos Parrish no barranco, ponteira clara no topo dos pinheiros, pintura branca manchada (textura de concreto) → pintura lisa.
- As capturas do runner macOS saem escuras/instáveis em cenas externas (GPU virtual "Apple Paravirtual"; já acontecia antes desta etapa em 10_cabin/12_town_night); as capturas Linux da mesma versão têm brilho normal.

### Pendências (não feitas nesta etapa)
- Árvores de folha larga (carvalhos) ainda são as esferas antigas; postes/fachadas não alterados.
- Armas e mãos FPS não alteradas (a recarga do rifle está intacta por definição).
- Personagens: roupas/cabelos continuam os proxies MakeHuman da etapa 2; sem IK de pés/mãos em runtime.
- Postura corrigida verificada apenas offline: conferir no jogo (lineup `00_characters*.png` do CI).

## Etapa 4 — Capítulo 3 "Território de Ninguém" (Ashford) — 2026-12-15

Branch: `claude/great-mendel-ivlm62`. Capítulos 1–2 preservados (missões, flags e ids intactos; capítulo 3 é anexado depois de `c2_blake`).

### Mundo
- Terreno único não quadrado: `WorldMap.MinX..MaxX` = −500..1300, Z −500..500 (área jogável `PlayMin/PlayMax`, `ClampInside` no `PlayerController` — única mudança no jogador). Rota 9 continua para leste pelo **Passo do Corvo** (crista aberta por `PassOpen`) e pela **ponte do rio Ash** (`BuildRiverAndBridge`, x 667–713). A barreira "obras do estado" em (382,27) (`Refs.eastRoadblock`) some quando a Ruth dá o briefing (`c3_brief`).
- `World/AshfordWorld.cs`: rua principal (delegacia, Copper Kettle, Ferragens Tan, Mercado Lane, escritório Voss Transportes, Ashford Agro, pensão, lavanderia, farmácia, Cinema Rex fechado, fórum), posto Ashford Fuel + Oficina do Gus, Rua Elm (8 casas, casa dos Reed), distrito industrial (Armazém 1, Depósito 3 com portão `wh3_key`, caminhão Q-17, escritório do pátio), propriedade Voss no morro (muro, portão principal/fundos `OpenVossGate`, guarita, mansão com escritório e cofre), Hollow Creek, serraria abandonada, sítios Kowalski e Brennan, Trilha do Rio. Novos `Refs`: ver `WorldRefs` (ash*, voss*, hollow*, sawmill, ashCinema, yardOffice…).
- Vegetação: o laço de Blackwood é o mesmo (mesmo RNG → Blackwood idêntico); Ashford tem laço próprio (`seed+7`).
- `World/AshfordLife.cs`: 7 pedestres com rotina (somem à noite, 2 ficam na porta do Copper Kettle), patrulha a pé do Ortega (9h–17h30 quando a história não precisa dele), tráfego cinemático na Rota 9 (um carro abastece no posto, viatura à noite, picape do pátio), param para o jogador e para outros carros, som de motor 3D; cenas de rua (conversa/discussão, cachorro). Dorme quando o jogador está a oeste de x≈520.
- `RegionStreamer` (mesmo arquivo): desliga renderizadores da cidade distante (Ashford ↔ Blackwood), com histerese; colisores, luzes e lógica continuam.

### Personagens (24 novos, `Tools/characters/outfits.py`)
- Elenco: Malcolm Voss, chefe Dale Mercer, Grace Okafor (promotoria), aj. Luis Ortega, Thomas e Ellen Reed, Frank Doyle, Rosa Delgado, Karl Brandt, juiz Harlan Pike (o mesmo "juiz Harlan" do mandado do Blake); cidade: Sal Romano, Gus Pell, Henry e Danny Tan, Peggy Lane, Paul Whitlock; seguranças guard0/guard1; figurantes ash_m0–2, ash_f0–2 (ash_m1 = Walt Kowalski, ash_f2 = Mae Brennan, ash_f0 = Nina Vasquez — não usados como pedestres).
- `NpcCharacter.Create(..., modelOverride)`; mapeamento nome→modelo em `ModelFor`. Texturas 2048 para voss/okafor/mercer/rosa (`PHTextureImport.Leads`).

### Capítulo 3 (`Missions/Chapter3.cs` + `Chapter3Missions.cs`)
- Casos: `c3_reed`, `c3_depot`, `c3_route`, `c3_voss` + extras `c3s_theft` (Danny Tan), `c3s_water` (poço da Mae Brennan), `c3s_hiker` (Nina Vasquez; dá a prova opcional `s_photo`).
- Missões: `c3_arrive`, `c3_reed`, `c3_depot`, `c3_witness`, `c3_smuggle`, `c3_estate`, `c3_siege`, `c3_voss`.
- Interrogatórios com contradição: Doyle, Rosa, Mercer, Voss (3 mentiras; fechar a conversa sempre avança — sem softlock), Danny, Walt.
- Decisões que pesam: onde proteger Rosa (Ashford a pé / Blackwood de viatura → emboscada em lugares diferentes), depoimento calmo × sob pressão, sabotar × rastrear o Q-17 (sabotar elimina a 3ª onda do cerco), virar × prender Mercer (virado = onda 2 menor), mandado do juiz × invasão noturna pelos fundos (prova legal vale mais), destino de Voss (prender / suborno / seguir o dinheiro até "D. Hollister"). `CaseStrength()` (0–10) decide se a prisão se sustenta (≥6).
- Toda decisão em diálogo pode ser reaberta falando de novo com o NPC; pontos de ação reutilizáveis (`StorySpot`) para o Q-17 e o portão dos fundos.
- Elenco posicionado só por flags (`PlaceChapter3Cast`), chamado em `RestoreWorld` → save em qualquer etapa.
- Save antigo que terminou o capítulo 2 retoma no início de `c3_arrive` (`Resume` zera o passo antigo se `c3_brief` não existe).

### Combate (`Enemies/EnemyTactics.cs`, `EnemyBase` agora `partial`)
- Só inimigos criados com `SpawnTactical` (capítulo 3) usam: busca de cobertura (16 candidatos, oculto a 0,9 m, linha de tiro a 1,7 m), agachar e espiar, reação a supressão, um flanqueador por grupo, alerta do grupo em 45 m, defesa de área, fuga de não veteranos, reforços por ondas (cerco). Tipo novo `Guard` (veterano, 150 PV). Capítulos 1–2 sem alteração de comportamento. Armas/recargas intactas.

### Testes
- Compilação local (dotnet + stubs): **0 erros novos**.
- Smoke test (`Core/SmokeTestC3.cs`) adiciona: save antigo do capítulo 2 → `c3_arrive/0`; amostragem da Rota 9 (x 150–1100) por buracos/degraus; caminhonete dirigida por piloto automático do passo até depois da ponte (física real; falha se cair no rio/capotar); troca de região (renderizadores) Blackwood↔Ashford; auditoria de altura em Ashford; save/load em `c3_reed` e `c3_estate`; tempo de quadro na rua principal (informativo); rendição do Brandt; os 6 interrogatórios do capítulo pela UI real (contradições esperadas); caso da trilheira; save final; lineup dos 24 personagens (`00_characters_c3.png`) e capturas `30_`–`38_`.
- **Correção importante no harness**: até o commit 8373d0d, `SmokeTest.OnLog` ignorava toda mensagem que começasse com "TLC_SMOKE" — ou seja, as verificações do próprio smoke (recarga, caminhonete, sono, saves, capítulo 3) nunca reprovavam o build. Isso vinha desde a Etapa 2. Agora só `TLC_SMOKE_RESULT` é ignorado. Com a contagem corrigida, o run de 8373d0d teria reprovado (caminhonete caía da ponte) — mas ele já tinha publicado o mac-latest; o run 81e6235 substituiu essa release.

### Resultado do CI (executado de verdade)
- `8373d0d` — Build macOS 49457317369: `errors=0` **falso**; o log mostrava "truck did not reach Ashford" e um degrau de 1,6 m na ponte (não contados pelo bug acima). Publicou mac-latest com o defeito.
- `81e6235` — Build macOS 49461670997: `TLC_SMOKE_RESULT phase=complete errors=0 seconds=513.8` com a contagem corrigida. Caminhonete do passo até x>760 em 16,8 s, sem cair (`rideBridge=-0.03` ≈ `rideLand=-0.02`); Rota 9 sem buracos, maior degrau 1,01 m no terreno do passo (x≈607); troca de regiões ok; auditoria de altura em Ashford 0 fora; saves c3_reed/c3_estate/c3_end ok; 6 interrogatórios com todas as contradições; rendição do Brandt ok; caso da trilheira ok. mac-latest republicado (TheLastCounty-Mac.zip, commit 81e6235).
- `81e6235` — Linux preview 49461711039: travessia e demais checagens do capítulo 3 ok; 2 erros de **recarga** (escopeta/rifle) porque a renderização por software roda a ~1 quadro/s e a espera era em tempo real. Corrigido apenas o teste (espera em tempo de jogo, até 6 s); a mecânica de recarga não foi alterada.
- `b5eb90d` — Build macOS 49465301517: `phase=complete errors=0 seconds=540.6` (recargas ok, travessia ok); Linux preview 49465332711: `phase=complete errors=0 seconds=971.4`. **mac-latest atual = b5eb90d** (TheLastCounty-Mac.zip, 263 MB).
- Desempenho (informativo, VM do CI, não é um Mac de jogador): rua principal de Ashford 32,8 ms/quadro médio no runner macOS (GPU virtual), ~600 renderizadores num raio de 150 m, 48 NPCs ativos no total.

### Pendências / não verificado
- **Faixa de asfalto virada para baixo (todas as estradas, desde antes do capítulo 3)**: `WorldBuilder.BuildRoads` gera os quads com a normal para baixo; vista de cima a faixa é descartada (o que aparece é a pintura do terreno) e o MeshCollider não segura rodas. Em terra o terreno sustenta; na ponte foi resolvido com colisores próprios. Corrigir a ordem dos vértices muda o visual e o apoio dos veículos nos capítulos 1–2 — deixado para uma etapa com validação visual.
- O smoke avança missões por `DebugAdvanceStep`; as decisões (proteção da Rosa, Q-17, Mercer, mandado, destino de Voss) e os finais não são jogados automaticamente, só a montagem dos passos. Casos do capítulo ficam `open=7 solved=0` no fim do smoke por esse motivo.
- Combate tático (cobertura/flanco/fuga) roda sem exceções no smoke, mas a qualidade do comportamento não foi avaliada por um teste automático.
- Desempenho real em M1 não medido (o CI não tem M1 físico com GPU real).

---

## Etapa 5 — Veículos, combustível, mecânico, economia e loja — 2026-12-15

Branch `claude/great-mendel-ivlm62` (sem merge na main).

### Bugs corrigidos
- **Caminhonete sumindo na ponte do Ash**: ela é filha da raiz da cidade de Blackwood (`TownBuilder`), e o `RegionStreamer` desligava seus renderizadores ao entrar em Ashford. `RegionStreamer.Add` agora ignora tudo que estiver sob um `Vehicle`/`Rigidbody`.
- **Delegacia de Ashford**: o terreno subia até +1 m dentro do prédio (influência da zona do posto). `WorldMap.Pads` nivelam o terreno sob a delegacia e a pensão na cota da cidade; calçada de entrada nivelada com o piso (sem degrau).
- **Carros estacionados sobrepostos**: `Props.ParkedCars` registra cada vaga (retângulo orientado) e `ClearParking` empurra o carro ao longo do eixo/para o lado até liberar; faixas do trânsito de Ashford afastadas do meio-fio.
- **Mãos nas armas longas** (pistola intacta): o braço esquerdo (0,57 m) não alcançava a telha/guarda-mão (0,85 m do ombro) e a mão ficava solta sob a culatra; a mão direita ficava abaixo do punho da coronha. Agora há postura "de lado" (`FpsArms.shoulderShiftL`, ombro esquerdo à frente só com escopeta/rifle), mão de apoio na telha/guarda-mão e mão direita no punho com o indicador no gatilho. Recargas usam os mesmos alvos de antes (não foram alteradas).
- **Visual da caminhonete**: o tom de dano era aplicado com uma cor única em todos os materiais (vidros e para-barros ficavam brancos). Agora é por material, a partir da cor original de cada um; sem dano nada é alterado.

### Novos sistemas
- **Física de colisão** (`World/Pushable.cs`, `Vehicle.ImpactAssist`): lixeiras, caixas, baldes, barris e bancos de rua viram corpos físicos quando a caminhonete chega — são empurrados sem parar o carro; pedestres caem (queda procedural em `NpcCharacter.Knock`) e levantam após ~3 s; postes, árvores e paredes param o carro.
- **Dano progressivo** (`Vehicle.ApplyDamage`): proporcional ao impulso do choque (~17% a 25 km/h numa parede, ~50% a 50 km/h). Abaixo de 60% o motor perde força, abaixo de 25% falha, em 0% funde; fumaça abaixo de 50%, lataria escurecida, farol quebrado abaixo de 30%.
- **Combustível**: consumo por distância e em marcha lenta; sem combustível o motor não funciona. HUD mostra COMBUSTÍVEL/ESTADO acima do velocímetro.
- **Economia** (`Player/Economy.cs`): dinheiro da Harper (início $80); recompensa paga uma única vez por missão/caso (flags `paid_*` no save), notificação "+$X"; saldo no HUD e no diário.
- **Serviços** (balcões interativos nos prédios existentes): bombas do Petro 9 e do Ashford Fuel (encher/colocar 25%), mecânico do Petro 9 e Oficina do Gus (diagnóstico, preço, conserto, reboque $45, galão), balcões de munição na Mercearia Hollis e nas Ferragens Tan (.45, cal. 12, .30-06, kit médico, galão; escopeta/rifle liberados pela progressão). Compra bloqueada sem dinheiro ou no limite.
- **Save v2**: `money`, `truckFuel`, `truckCondition`. Saves v1 recebem o pagamento retroativo do que já foi feito (uma vez) e a caminhonete cheia/intacta.
- **Qualidade gráfica** (menu de pausa; `Core/GraphicsQuality.cs`): Desempenho / Equilibrado (padrão) / Alto (= visual anterior). Equilibrado: sombras do sol até 90 m em 2 cascatas, 80% de render scale em telas Retina grandes, sombras da vegetação acompanham.

### Testes (smoke, `Core/SmokeTestEco.cs`; cada falha reprova o build)
Caminhonete visível na ponte e em Ashford; terreno sob o piso da delegacia, entrada nivelada e o jogador entrando a pé pela porta; sobreposição entre carros estacionados e com as faixas do trânsito; objeto leve empurrado sem frear o carro; pedestre derrubado e levantando; dano numa parede a ~25 e ~50 km/h (progressivo, sem atravessar); consumo, tanque vazio parado; bomba (sem dinheiro bloqueia; com dinheiro enche e cobra); mecânico (reboque, conserto e cobrança); loja (bloqueio sem dinheiro, compra de munição); missões pagas uma vez; persistência de dinheiro/combustível/dano/inventário; save v1 com pagamento retroativo sem duplicar ao recarregar.
Laboratório de mãos: `linux-preview` com a opção `hands` publica o release `linux-hands` (capturas de 5 ângulos por arma e números de alcance do IK).

### Resultado do CI (executado de verdade)
- `9da4829` — Mac: 2 erros reais do teste novo (porta da delegacia fechada no teste de entrada; nenhum trecho reto de 70 m na Rota 9). Corrigidos os testes. Não publicou.
- `b65913d` — Mac 49620471929: `errors=1` — o piloto do teste derivava de lado e não tocava a caixa. Teste passa a seguir a linha da estrada. Não publicou.
- `0313ae7` — Mac 49626090358 (2ª tentativa; a 1ª ficou sem runner macOS e foi cancelada sem rodar): **`phase=complete errors=0 seconds=612.0`**. Lixeira empurrada 7,2 m sem perder velocidade (38→38 km/h, dano 0); pedestre derrubado e de pé de novo; parede 16,9% a 25 km/h e 47,2% a 50 km/h, sem atravessar; 13%/km de consumo; tanque vazio parado; bomba/mecânico/loja cobrando o valor certo e bloqueando sem dinheiro; $3.340 ganhos na história, nenhum pagamento duplicado; persistência v2 e save v1 com retroativo. História dos capítulos 1–3 percorrida até o fim. **mac-latest = 0313ae7** (TheLastCounty-Mac.zip, 264 MB).
- Laboratório de mãos `0313ae7` (release `linux-hands`): alcance do IK com erro ≤ 3 mm nas duas mãos; palma esquerda sob a telha/guarda-mão, mão direita no punho com o indicador no gatilho.
- Desempenho no runner macOS (rua principal de Ashford, ~600 renderizadores, 48 NPCs): Alto 31,1 ms, Equilibrado 34,1 ms, Desempenho 35,0 ms. Sem ganho no CI: lá o gargalo é a CPU e a janela é pequena (o render scale para Retina nem entra). O efeito real em M1 com tela Retina não foi medido.

### Pendências / não verificado
- Desempenho real em M1 não medido; se o "Equilibrado" ainda ficar lento, o próximo passo é reduzir custo de CPU (NPCs/animação distantes, renderizadores fora de vista).
- Na visão em primeira pessoa da escopeta, as pontas dos dedos esquerdos aparecem um pouco acima do cano.
- Tom de pele dos braços em primeira pessoa é pálido (material da Harper), não foi alterado.
- Faixa de asfalto virada para baixo (todas as estradas) continua pendente (ver Etapa 4).
- Decisões e finais dos capítulos não são jogados automaticamente pelo smoke; casos do capítulo 3 ficam abertos no smoke.

## Etapa 6 — Armas dos inimigos, áudio gravado e candidatos de cenário — 2026-12-17

Branch `feature/visual-assets-overhaul`, sobre `df006b7` (personagens e sons do Mint, do Cursor). Commits autorizados pelo usuário em 2026-12-17.

### Armas dos inimigos (`Enemies/EnemyGunHold.cs`)
- Os homens armados (Gunman, Guard, GangBoss, PossessedGunner) seguram a mesma pistola, escopeta ou rifle do jogador, construída por `Pistol.Init`/`LongGun.Init` e limpa para o mundo (sem flash, luz, braços de caixa, scripts nem colisores). O revólver de caixas ficou só como reserva.
- A arma não fica presa ao pulso. Ela é posicionada por um soquete no corpo, orientado pela linha de visada: na pistola, a mira fica 42 cm à frente do olho direito; nas armas longas, a coronha vai no bolso do ombro direito. Em pronto baixo, a pistola fica no peito com o cano para baixo, e a arma longa atravessa o corpo. As duas mãos alcançam os pontos de empunhadura da própria arma (GripR/GripL) por IK de dois ossos no padrão do `FpsArms`. A mão de apoio protrai a clavícula quando não alcança, e os dedos usam `FpsArms.Curl`.
- O tronco gira para o alvo e se inclina com a elevação. Nas armas longas o corpo fica de lado (16–30°) e a cabeça desce na coronha. O recuo gira em volta do punho (pistola 16°, rifle 7°, escopeta 11°).
- Munição de verdade: 7, 5 e 2 tiros. O rifle passa o ferrolho depois de cada tiro, e a arma vazia é recarregada. Recargas animadas: pistola (carregador ao quadril, poço, ferrolho), rifle (ferrolho e três idas à cartucheira) e escopeta (bolso e culatra, duas vezes). Há sons 3D em cada passo. Quando há uma pausa, a arma pela metade é completada.
- A IA, o dano, o acerto e o alcance não mudaram. O tiro sai do cano real (`rig.muzzle`). A única mudança de ritmo é que o `cooldown` espera o ferrolho e a recarga da arma vazia. Para a escopeta, isso significa uma pausa a cada dois tiros.
- Na morte, a arma cai com física e some em 75 s (layer 2, não bloqueia tiros nem interação).
- O `HumanAnimator` ganhou `evalFrame`. Com ele, o IK não se acumula nos quadros em que o LOD de distância não reavalia o mocap.

### Cena de teste
- Menu The Last County > Laboratório de armas dos inimigos (`Editor/EnemyWeaponLabScene.cs`). Gera `Scenes/EnemyWeaponLab.unity` e dá Play. São 15 homens: 3 armas × 5 estados (pronto baixo, mirando, atirando, recarregando, andando). Não sobe o jogo nem toca em save, porque o `GameBootstrap` ignora a cena. Fora do build.
- Smoke `-tlcEnemyLab` (`Core/SmokeTestEnemies.cs`). No `linux-preview`, a opção `enemies` publica o release `linux-enemies` com 3 vistas por homem, linhas, um ciclo completo de recarga e o erro mão→empunhadura e o desvio da mira no log.

### Áudio (`Audio/SoundBankRecorded.cs`, `Resources/Audio/`, 78 OGG, 2,1 MB)
- Tiro próprio por arma, com variações sem repetir a anterior. O jogador ouve em estéreo; os NPCs, em 3D (pistola 4–130 m, escopeta 5–170 m, rifle 6–260 m).
- Recargas gravadas: carregador, ferrolho e cartucho. Impacto de metal gravado. Ricochete sintetizado em metal (40%) e concreto (20%).
- Inimigos humanos usam dor e morte de voz humana. Criatura, possuídos e animais ficaram como estavam.
- Fontes, licenças e a lista arquivo por arquivo estão em `ASSET_CREDITS.md` e `docs/TECHNICAL/AUDIO_SOURCES.md`.

### Construções e vegetação (só avaliação)
- 30 candidatos CC0 ficam em `Assets/Game/Art/Candidates/` (Poly Haven e OpenGameArt), com `CREDITS.md`. A galeria fica no menu The Last County > Galeria de candidatos CC0 (`Editor/CandidateGalleryBuilder.cs`). Ela põe Bubba como escala e os pinheiros CC-BY já existentes como referência, e grava o relatório e as fotos em `Logs/candidate-gallery/`. Nada foi colocado no condado.

### Testes novos no smoke (reprovam o build)
- `AudioCheck`: os 78 clipes gravados carregaram e são válidos, e há tiro gravado para cada arma.
- `CombatCheck` (história completa e laboratório): um guarda de Voss com cada arma, a 14 m, agressivo. Cada um tem de atirar pelo menos duas vezes pela IA real (cooldown, ferrolho, recarga), manter a mão direita a até 5 cm e a esquerda a até 6 cm da empunhadura com a arma erguida, apontar o cano a até 8° do alvo e soltar a arma ao morrer.
- CI desta branch: `build-macos` e `linux-preview` deixam o app, os logs e as capturas como artefatos da execução. Os releases `mac-latest` e `linux-*` só são substituídos a partir de main, master e claude/**.

### Verificação
- Compilação conferida fora da Unity com DLLs de referência da Unity 2021.3 e do UnityEditor 2021.1. Os erros que sobram são iguais aos da base: só APIs da Unity 6 que essas DLLs não têm.
- **Não executado**: nenhuma Unity rodou nesta etapa. O IK, as capturas e o áudio em jogo ainda precisam do Editor no Mac ou do CI (`linux-preview` com `enemies`).

## Etapa 7 — Integração: Ford, histórias, NPCs, cenário e armas — 2026-12-17

Branch `feature/visual-assets-overhaul`, sobre `00226ce` (merge do Cursor que juntou `67b4b54`, um save por história, com `8879d15`, Etapa 6). Os commits do Cursor (`5369d72`, `c815a72`, `df006b7`, `ebe0e05`, `67b4b54`) continuam no histórico.

### Diagnóstico das regressões relatadas no build do CI
- **Pistola e rifle cinza.** Os modelos FPS Guns 4K estão em `Assets/Game/Art/LocalOnly/` (ignorado pelo git; a licença não permite redistribuir). O build aprovado era local, no Mac, com essa pasta. O CI não tem esses modelos, e o catálogo versionado apontava para eles. A pistola e o rifle caíam no modelo procedural de caixas.
- **Menu de histórias sumiu.** O menu e os saves por história ainda não estavam no git; o Cursor publicou `67b4b54` depois. Agora estão no histórico e testados.
- **NPCs e construções novas ausentes.** Na Etapa 6 eles eram só candidatos de galeria; nada estava no mapa.
- **Erro real encontrado no CI (`8879d15`):** a escopeta externa tinha `isReadable: 0`, e `ExternalFirearm.Tris/Points` lia os triângulos dela no build. Isso gerou 60+ erros por execução.

### Correções
- **Armas do jogador** (`Weapons/ExternalFirearm.cs`):
  - Ordem de escolha: modelo licenciado em `Assets/Game/Art/Weapons/Player/{Pistol,Rifle}/`, depois LocalOnly (só na máquina do usuário), depois o modelo CC0 do Poly Haven já usado pelo jogo, com texturas. O README dessa pasta diz o que a licença precisa permitir.
  - Cada troca roda protegida: se falhar, o que foi adicionado é removido e o modelo do jogo volta a aparecer. A arma nunca fica invisível nem pela metade.
  - Malhas sem leitura usam a caixa delimitadora. A escopeta virou `isReadable: 1`.
- **Catálogo do build** (`Editor/ExternalAssetCatalogBuilder.cs`, `World/ExternalAssetCatalog.cs`):
  - O catálogo versionado não tem mais entradas LocalOnly.
  - Na máquina do usuário, com a pasta LocalOnly, o builder grava um segundo catálogo dentro dela (`LocalOnly/Resources/ExternalAssetCatalogLocal.asset`), também ignorado pelo git. O build local continua com os modelos 4K.
  - O build Linux também preenche o catálogo agora.
- **Saves:** o smoke test passou a usar uma pasta própria (`temporaryCachePath/tlc-smoke-saves`) e recusa rodar na pasta real. Antes, ele podia criar ou ocupar histórias de verdade. Os saves reais, o save do Capítulo 3 e o formato não mudaram.
- **Caminhonete:** para-choques dianteiro e traseiro na altura real da F-150, medida no modelo (~0,42 m). Antes, a caixa da carroceria começava a 0,6 m, e um balde de 0,55 m passava por baixo sem ser empurrado (o smoke da campanha reprovava). Física das rodas, motor, câmera e assento sem mudança.
- **Material:** `Scavenger_Body.mat` apontava para uma textura especular inexistente (não usada no fluxo metálico). A referência foi zerada.
- **Cenário e pessoas:** `World/CountyScenery.cs` coloca 22 modelos CC0 e as 9 pessoas Mint em pé. O resumo está em `docs/TECHNICAL/CANDIDATOS_CENARIO.md`, "Integração no condado". Nenhuma construção funcional foi trocada.

### Testes novos no smoke (reprovam o build)
- `StoriesCheck`:
  - salva a história 1, abre uma segunda e confirma que o arquivo da 1 não mudou;
  - abre o painel Histórias do menu e conta as entradas;
  - continua a história 1 e confere slot, missão e estado.
- `SceneryCheck`:
  - nenhum modelo ausente, 9 pessoas e pelo menos 80 peças;
  - cada pessoa no chão e com altura adulta;
  - capturas de cada pessoa.
- `GunsLookCheck`: pistola, escopeta e rifle do jogador têm renderizadores visíveis, um modelo real (não só caixas) e textura.

### Verificação
- Compilação conferida fora da Unity: os erros que sobram são iguais aos da base (APIs da Unity 6).
- As cenas de demonstração `VisualAssetDemo`, `VisualAssetGallery` e `VisualCharacterStage` ainda citam arquivos LocalOnly. Elas não estão no build; só abrem completas na máquina do usuário.

## Etapa 8 — Moradores animados, tráfego, armas 2K, saves com backup — 2026-12-17

Branch `feature/visual-assets-overhaul`, sobre `3b63edb` (Etapa 7). Nada em `main`.

### Moradores (NPCs)
- As 9 figuras Mint eram estátuas sem rig e saíram do mapa (`CountyScenery.PlaceStaticPeople = false`; os arquivos ficam no disco).
- No lugar delas, 9 moradores MakeHuman (CC0) feitos pelo pipeline do jogo, com o mesmo esqueleto e os mesmos clipes CMU (parado, andar, correr, conversar) do elenco:
  - Frank Delaney, açougueiro do mercado;
  - Roy Tanner, ferragens;
  - Owen Park, Copper Kettle;
  - Andre Wallace, segurança do cinema;
  - Loretta Banks, segurança do fórum;
  - Claire Dunmore, hóspede da pensão;
  - Mel Tucker, carteiro (as duas calçadas da Main Street);
  - Hector Ruiz, peão do Sítio Kowalski;
  - Carol Brennan, nora da Mae Brennan.
- Cada um tem rota de trabalho, pausas longas no posto (`AshfordLife.Work`), falas neutras do ofício e boatos da cidade. Walt Kowalski, Mae Brennan, o elenco e as missões não mudaram.
- Para refazer: `outfits.py` (bloco "Etapa 8") e `python3 build_characters.py --mh <makehuman> --proxies <HumanGenWeb/data> --orig <corpos originais> ash_farmer ...`.

### Tráfego de Ashford
- Os carros que circulam recebem as carrocerias realistas do pacote CC-BY já usado nos estacionados (`ExternalWorldDressing.DressTraffic`). Os tipos são sedã, SUV, wagon, hatch e picape; a viatura vira SUV com o giroflex.
- Só a aparência muda. Rotas, colisores, paradas e som continuam os do carro procedural.
- Dois carros diurnos a mais no circuito da Main Street (6 no total, contando a viatura noturna).
- A F-150 do jogador não foi tocada.

### Armas
- O Poly Haven só tem estes dois modelos de arma de fogo CC0. Não há outro .45, .30-06 ou escopeta realista com licença aberta nos sites permitidos.
- Melhoria aplicada: texturas da pistola e do rifle de 1K para 2K. Cor e normal ficam em 2048; a máscara de metal e rugosidade, em 1024.
- Malha, IK, empunhadura, animações, munição, dano e sons sem mudança.
- **Círculo nos inimigos:** era o decal de sangue, um quadrado plano de 0,35–0,96 m colado na cápsula do personagem. Agora o sangue do impacto em corpo cai no chão ou na parede atrás (`FX.BodySplat`). Nada foi removido do combate.

### Fazenda
- A caixa d'água e o galpão de lenha ficavam deitados porque `CountyScenery` zerava a rotação raiz do glTF, onde o arquivo guarda a correção de eixo.

### Saves
- **Backup automático** (`SaveSystem.Backup`): a cada abertura do jogo, antes de qualquer gravação, todos os arquivos `thelastcounty_*` são copiados.
  - Destino: `<pasta dos saves>/backups/<data-hora>/`.
  - A primeira cópia vai também para `backups/primeira-copia/`, que nunca é apagada. Das cópias datadas, ficam as 12 mais novas.
- O formato do save não mudou. Um arquivo do build antigo, inclusive o da versão 1, continua sendo lido.
- O save real do Capítulo 3 está no Mac do usuário: `~/Library/Application Support/TLC Indie/The Last County/thelastcounty_save.json` (backups em `.../The Last County/backups/`). Este ambiente não tem acesso a essa pasta.

### Correções de teste do CI anterior
- **"Streamer escondeu a caminhonete":** falso positivo. Os renderizadores da carroceria antiga ficam desligados de propósito desde a Ford; agora `ExternalPlayerTruck.Replaced` os identifica.
- **"Batida no muro sem dano":** o para-choque, alinhado com a frente da carroceria, dividia o impulso da batida. Ele passou a ficar 5 cm para dentro.

### Testes novos no smoke (reprovam o build)
- `WorkersCheck`:
  - os 9 moradores existem, com corpo MakeHuman animado;
  - pelo menos 7 saem do lugar em 90 s de jogo;
  - captura `21_morador_*` de cada um.
- `TrafficCheck`:
  - ao menos 6 carros, cada carro diurno com carroceria realista e colisor, e andando;
  - capturas `22_trafego_*`.
- `BackupAndLegacyCheck`:
  - o backup é idêntico byte a byte, e existe `primeira-copia`;
  - um save versão 1 (sem os campos dia, dinheiro, combustível e estado) é lido.
- Tudo roda na pasta de rascunho do smoke.
- `SceneryCheck`: reprova se aparecer figura parada.

## Fase 2 — Expansão do mundo, cidades e veículos — 2026-12-17

Branch `feature/visual-assets-overhaul`, sobre `74625f9` (Etapa 8). Nada em `main`.

### Tráfego: carros de lado, de ré e rodas paradas (corrigido no sistema)
- **Causa:** no pacote CC-BY, cada carroceria vem girada num ângulo diferente (de 0 a ±150°). O código antigo só girava em passos de 90° pelo tamanho da caixa e não sabia onde ficava a frente. Por isso havia carros atravessados (de lado) e carros com a traseira para a frente (de ré).
- **Correção:** `ExternalWorldDressing.FaceForward` faz isto:
  - acha o eixo comprido da carroceria pela análise dos vértices (PCA no plano);
  - escolhe como frente a ponta mais baixa, o capô;
  - gira a malha para o nariz ficar em +Z do carro.
- A regra foi conferida no Blender nas 10 carrocerias do pacote.
- **Eixo pelas rodas:** o eixo do carro agora sai do retângulo formado pelos centros das 4 rodas, cujo lado comprido é o eixo real.
  - No Blender, nas 10 carrocerias, esse eixo coincide com o PCA da carroceria com diferença de até 0,4°.
  - Uma tentativa intermediária, pelo ângulo de menor largura, falhou no cupê: a carroceria arredondada não tem um ângulo de menor largura definido, e o carro ficou 8,5° fora. O teste do CI pegou o erro, e essa tentativa foi substituída.
  - Carroceria sem 4 rodas usa o PCA.
- **Rodas:** `CarWheels` (novo):
  - monta cada roda num pivô de esterço com um filho de giro;
  - a rotação vem do deslocamento real do carro: ângulo = distância / raio;
  - as dianteiras esterçam pelo modelo de bicicleta, até ±35°;
  - parado, nada gira; de ré, giram para trás.
- Rotas, colisores, paradas e som não mudaram. A F-150 do jogador não foi tocada.
- **Faróis:** os carros do tráfego acendem do anoitecer em diante. Cada um tem uma luz spot na frente da carroceria desenhada, ligada só perto da câmera, e dois faróis brilhando.

### Batidas da F-150 (correção no sistema)
- A batida passou a ser medida pela velocidade de aproximação na normal do contato, e não pela velocidade relativa total.
- Antes, entrar numa emenda de malha de rua ou numa caixa do tabuleiro da ponte em velocidade contava como batida: som, tremor e, acima de 57 km/h, dano no motorista. No Mac, a batida real no muro caía dentro dessa janela e não causava dano.
- A fórmula do dano não mudou: no Linux, o teste dá 20,8% a 25 km/h e 53,2% a 50 km/h.

### Ashford
- **Rua Maple** (asfalto), ao sul da Main Street: liga a Rua da Ferrovia ao fundo da oficina do Gus. Tem 7 casas mobiliadas, postes, carros na garagem e placa.
- **Rua Oak** (asfalto), a rua dos fundos da fileira norte: vai da Estrada do Moinho até a Rua Elm. Tem 5 casas e a Praça Harlan (bancos, mesa, mastro).
- **Saída leste da Rota 9:**
  - Lanchonete Rota 9: balcão, banquetas, mesas, caixa, cozinha, jukebox, letreiro;
  - Motel Pinheiral: recepção e 5 quartos com divisórias, camas e números.
- Entradas oeste e leste iluminadas. Placas de velocidade (40 km/h) e de direção.

### Blackwood (moderado)
- Rua dos Pinheiros (cascalho), saindo da Rua dos Fundos, com 2 casas, longe da descida para o pátio do Motel Estrela.
- Mais uma casa na ponta leste da rua principal, do lado norte.
- Oficina do Hank.
- Poste na entrada da estrada da Fazenda Hale e placas de 40 km/h.

### Rota 9 entre as cidades
- Borracharia Mullins, 70 m depois do Petro 9.
- Postes só nos cruzamentos (Whitaker, Trilha do Lago). Os trechos entre eles continuam escuros.
- Placas de velocidade (90 e 70 km/h) e de distância.

### Desempenho
- À noite, só os postes a menos de 150 m da câmera têm luz real; os mais distantes mantêm a lâmpada acesa (emissiva). A verificação roda a cada 0,5 s (`DayNight.LampLightRange`).
- As casas novas usam o mesmo construtor e o mesmo streaming por região (`RegionStreamer`) das existentes.

### O que não mudou, e por quê
- Fazendas dos Capítulos 1 e 2, posto Petro 9 e locais de missão ficaram onde estavam. O save guarda posições (jogador, F-150) e chaves de interação calculadas a partir da posição de cada objeto. Mover esses lugares quebraria saves em andamento, inclusive o do Capítulo 3.
- Aumentar as distâncias entre as cidades exige uma camada de migração de save: traduzir posições e chaves antigas para as novas. A proposta fica para uma fase própria.
- No código, não há casa perto do Petro 9. O prédio mais próximo é o armazém Blake, em (130, 74), a 139 m; depois vem o Motel Estrela, em (120, −34), a 164 m. A borracharia nova fica a 78 m, mas é um comércio de beira de estrada, não residência.

### Testes novos no smoke (reprovam o build)
- `ExpansionCheck`, para cada prédio novo:
  - 9 pontos da planta com o terreno entre o piso e o fim da fundação;
  - nenhum ponto sobre rua;
  - registra no log o que de sólido houver dentro das paredes.
- `TrafficCheck`:
  - carroceria no sentido do nariz;
  - 4 rodas montadas, 2 delas dianteiras;
  - rodas girando enquanto o carro anda;
  - alguma dianteira esterçando em até 60 s.
- `TrafficCheck` (carroceria): o eixo do retângulo das rodas fica a no máximo 1,5° do nariz, e o capô, medido pelos vértices, fica na frente. Reprova carro de lado, inclinado ou de ré.
- `HeadlightsCheck`: carro rodando à noite com farol aceso.
- `NightLightBudgetCheck`: postes acesos no centro e nenhum aceso além do raio.
- Capturas novas, de `39_` a `46_`: Maple, Oak, saída leste de dia e de noite, Pinheiros e borracharia. Também `22_trafego_noite_farois`.
- CI: o limite do smoke agora é configurável (`-tlcSmokeTimeout`, padrão de 1500 s, como antes). O preview Linux por software usa 2700 s, porque já levava cerca de 1450 s, e imprime as linhas de diagnóstico e todos os erros.

## Região rural entre as cidades — Vale do Cedro — 2026-12-17

Branch `feature/visual-assets-overhaul`. Nada em `main`, sem release.

### Desenho: o mapa cresce para o sul, nada sai do lugar
- Mover Ashford para longe quebraria cerca de 250 coordenadas no código e as chaves de interação gravadas nos saves (inclusive o do Capítulo 3). Em vez disso, o mapa ganhou uma região nova ao sul (`MinZ` −1300; área jogável até z −1195) e a viagem entre as cidades passa por ela.
- **Rota 9 interditada** entre os entroncamentos J1 (578, 35) e J2 (650, 32): "obras de contenção da encosta" em (614, 34), com deslizamento de terra, barreiras, cones, escavadeira, giroflex e placas ("ROTA 9 INTERDITADA / DESVIO PELA ESTRADA DO VALE"). Um colisor de 96 × 9 m fecha a pista e as margens.
- **Estrada do Vale** (3,67 km, asfalto, 8,5 m): sai de J1 logo depois do Passo do Corvo, desce a Garganta do Corvo (cânion escavado no perfil da estrada, rampa máxima de 8%), cruza o vale, volta pela margem oeste do rio Ash (Subida do Rio Ash) e reencontra a Rota 9 em J2, antes da ponte. Raio mínimo de curva: ~48 m.
- O bloqueio antigo do Capítulo 3 em (382, 27) não mudou. A missão "Siga pela Rota 9 a leste: Passo do Corvo, ponte do rio Ash e Ashford" continua válida, e a emboscada do Passo fica no caminho, como antes.
- **Limitação conhecida:** o marcador da missão `c3_arrive` continua apontando para a ponte. Quem segue a seta em linha reta chega às obras, onde as placas indicam o desvio. Não alterei o texto nem os marcadores das missões.

### Distâncias revistas
- **Blackwood → Ashford:** antes eram ~1,0 km entre o Passo e a ponte; agora são ~3,7 km pelo vale. Pela estimativa, a viagem completa fica em ~4,5 km e 4–5 min de direção normal. O valor medido sai no log `TLC_SMOKE c3 trip`.
- **Ashford → fazendas (Estrada do Moinho), Blackwood → propriedades, Rota 9 → casas, missões → áreas urbanas:** iguais. Nenhum local de missão, fazenda ou casa existente foi deslocado. As fazendas dos capítulos continuam onde estavam, com seus pontos narrativos.
- A distância que cresceu é só a do trajeto entre as cidades, que agora passa pela região rural.

### Lugares (POIs) ao longo da estrada
- Ordem a partir de J1:
  - Mirante da Garganta;
  - Fazenda Miller (sede, celeiro, silo, trator, cercas, feno);
  - Casa dos Pruitt;
  - Vila da Encruzilhada:
    - Posto Cedro (bombas, cobertura iluminada, quiosque);
    - Mercadinho Cedro (conveniência);
    - Casa dos Whitlock;
    - Lanchonete Encruzilhada;
    - Oficina Rural do Dutch (com guincho);
  - Fazenda Dawson;
  - Cabana do Hollis Velho (pela Trilha da Mata do Cedro);
  - Parada de Caminhões do Vale;
  - Prainha do Rio Ash;
  - Lagoa do Cedro.
- Riachos: Riacho Fundo e Córrego do Cedro. A estrada os cruza em pontes de concreto, com tabuleiro de colisor próprio.
- Estradas de terra até as fazendas e casas.
- Cada lugar tem lote, acesso, estacionamento e iluminação.
- Pontos marcados para funcionários, clientes e NPCs futuros (`WorldRefs.valleySpots`): bomba, caixa, estacionamento, caminhão, mesa, cliente, balcão, mecânico, trabalho, morador, suspeito, pesca.
- O Posto Cedro e a Oficina do Dutch usam os mesmos serviços de combustível, conserto e guincho de `Economy`.
- Sinalização:
  - desvio em J1 e J2;
  - velocidade: 50 km/h na serra e 80 km/h no vale;
  - avisos de lugar à frente e de curva perigosa;
  - balizadores refletivos;
  - guard-rail do lado do rio.
- À noite, os trechos rurais ficam escuros. Só há luz nos lugares, nas obras e no entroncamento J2.

### Tráfego do vale (`RuralLife`)
- Sedãs, picapes, SUV, van, caminhão baú, dois cavalos-mecânicos e uma viatura, nos dois sentidos, num laço que vai da Rota 9 (x 470) pelo vale, atravessa a ponte do Ash e volta em x 752, antes do tráfego de Ashford (x 780).
  - Limites: 50 km/h na serra, até 75 km/h no vale, menos nas curvas (√(2,6·R)) e menos ainda para caminhões, com frenagem antes das curvas.
  - Um terço dos motoristas entra no posto, no mercadinho, na lanchonete ou na oficina, para e volta à estrada. Os caminhões param na Parada de Caminhões.
- Uma reserva troca veículos fora da vista, para dar variedade.
- As rodas usam o mesmo `CarWheels` de Ashford: giram pela distância e esterçam pelo modelo de bicicleta. Os veículos novos (`RuralVehicles`) informam o eixo dianteiro e o entre-eixos.
- A F-150 do jogador não foi alterada.
- **A cena do Capítulo 3 tem prioridade:** enquanto a emboscada do Passo do Corvo está montada (`rosa_blackwood` sem `c3w_safe`), ou há inimigo a menos de 250 m do Passo, o tráfego do vale não entra no trecho da Rota 9 a oeste de J1. Os veículos fazem o retorno no entroncamento, fora da vista.

### Ocorrências na estrada (`RoadEvents`)
- Tipos: carro quebrado, acidente leve, motorista pedindo ajuda, caminhão parado, veículo abandonado, caroneiro, atividade suspeita (só à noite), patrulha e evento de fazenda.
- **Fixas:**
  - feno caído na entrada da Miller (de manhã);
  - viatura na Encruzilhada (à noite);
  - carcaça de picape perto dos Pruitt.
- **Aleatórias:** sorteadas por peso, à frente do jogador e fora da vista, longe dos lugares, pontes e entroncamentos.
- **Controle de repetição:**
  - cada ocorrência tem seu tempo de espera;
  - nenhum tipo se repete entre os 3 últimos;
  - nunca há dois do mesmo tipo ao mesmo tempo;
  - no máximo 2 aleatórias ativas.
- Veículos e pessoas saem de pools pequenos, feitos uma vez.
- Preparado para missões secundárias:
  - cada definição tem `missionId`, `dialogueId` e `rewardId`;
  - eventos estáticos `Started`, `Interacted` e `Ended`;
  - `RoadEvents.Add` para registrar novas ocorrências.
- Nada disso entra no save, e nenhuma missão ou diálogo da campanha foi alterado.

### Desempenho
- O terreno passou a 2049² de altura e 2048² de pintura, porque o mapa ficou maior. O tempo de geração sai no log `[Terrain]`.
- A pintura e as estradas são calculadas só dentro da caixa de cada trecho.
- O NavMesh continua só no condado antigo. A vegetação do vale usa uma sequência aleatória própria, então o condado antigo continua igual.
- Os lugares do vale são escondidos a mais de 450 m e as luzes internas a mais de 150 m.
- Tráfego por distância:
  - atualização completa até 350 m;
  - a cada 4 quadros até 900 m;
  - grosseira além disso;
  - invisível depois de 600 m;
  - faróis só perto da câmera.

### Testes novos no smoke (reprovam o build)
- **`TravelCheck` (Capítulo 3):**
  - amostra a Rota 9 (sem o trecho interditado) e a Estrada do Vale inteira a cada 3 m, procurando buracos, degraus e tabuleiros de ponte;
  - confirma que as obras fecham a pista;
  - leva a F-150 do Passo pelo cânion, pelo vale, pela subida do Ash e pela ponte até Ashford, com piloto automático, respeitando o tráfego;
  - mede o tempo e a velocidade média e estima a viagem completa entre as cidades (`TLC_SMOKE c3 trip`).
- **`RuralCheck`:**
  - lugares, pontos e pontes;
  - construções no chão e fora do asfalto;
  - obras barrando a F-150 pelos dois lados;
  - tráfego nos dois sentidos, com caminhões, rodas girando e esterçando e entradas nos lugares;
  - cada tipo de ocorrência montado no acostamento, no chão e fora da pista;
  - doze sorteios sem repetição;
  - streaming por distância;
  - faróis à noite e orçamento de luzes;
  - tempo de quadro no vale (`perf vale_*`).
- **Capturas:**
  - `60_`–`6x_`: cada ocorrência;
  - `70_`–`83_`: estrada à noite com faróis, vila de noite e de dia, vista aérea, Garganta, Parada de Caminhões, ponte do riacho, obras de dia e de noite, Dawson, Dutch, lagoa, desvio J1.
- **CI Mac:** o smoke ficou cerca de 9 min mais longo. O jogo recebe `-tlcSmokeTimeout 2400`; o script mata o processo aos 2500 s, e o job tem limite de 75 min.

### Ajustes pedidos depois do primeiro CI da região rural
- **Combustível mais econômico:** `Vehicle.FuelPerMetre` caiu de 0,0115 para 0,0045 (% do tanque por metro) e `FuelIdle` de 0,008 para 0,004 (% por segundo). Um tanque passa de ~8,7 km para ~22 km, e a viagem pelo vale gasta ~15–20%. O TravelCheck reprova se a viagem usar mais de 30%.
- **Lanternas da Ford:**
  - O modelo realista escondia as lanternas antigas, então o farol só acendia o facho.
  - Agora as peças de lâmpada do próprio modelo (material "Light" do FBX, separadas em frente e traseira pela posição) trocam para um material emissivo do jogo, usando a textura da lâmpada como máscara.
  - Frente: branco quente, e os marcadores âmbar brilham âmbar. Traseira: vermelho médio com o farol e vermelho forte no freio, mais uma luz vermelha baixa iluminando o chão atrás.
  - A carroceria antiga (quando o modelo não carrega) segue a mesma regra.
- **Estrada à noite:**
  - Farol baixo da F-150 com alcance de 80 → 95 m e intensidade de 140 → 190, mais uma luz larga de preenchimento (32 m, 120°) para a pista e os acostamentos à frente.
  - Luar e ambiente noturno um pouco mais claros. A noite continua escura; faróis e postes seguem como as fontes principais.
  - Refletores dos balizadores levemente emissivos (olho-de-gato).
  - Balizadores também nos trechos escuros da Rota 9 entre as cidades, fora das cidades, da ponte, do trecho interditado e dos cruzamentos.
- **Batida (correção no sistema):** um objeto leve (corpo solto com menos de 120 kg, como um balde ou uma caixa) não ativa mais o tempo de espera entre batidas. Se um obstáculo sólido vier logo depois, a batida conta para ele.
  - Antes, um balde na frente de um muro anulava o dano da batida no muro.
  - O teste do muro pegou o problema porque o balde do teste de empurrar ficava na pista; agora o teste também tira o balde da pista.
- **Rodas do tráfego em máquina lenta:** `CarWheels` só tratava como "teletransporte" movimentos de até 5 m por quadro. Com o tráfego do vale atualizado a cada 4–10 quadros, num computador lento os veículos se moviam mais que isso entre atualizações e as rodas paravam. O limite passou a 30 m; as voltas do laço e as trocas da reserva continuam sendo saltos maiores que isso.
- **Picape destruída antes do Capítulo 3 (diagnóstico):** no Linux, a história deixou a F-150 com condição 0 antes da viagem. É a causa provável da falha da viagem no Mac do `0fcda90`. Todo dano de 5% ou mais agora vai para o log (`TLC_SMOKE truck damage …`, com o objeto atingido) para achar a origem.
- **CI Linux:** a execução passou de ~1250 s para ~2540 s com a viagem e o teste rural em renderização por software. O limite foi para `-tlcSmokeTimeout 3600` (shell 3900 s).
- **Picape destruída antes do Capítulo 3 (resultado):** no Mac do `852bcb3`, os registros de dano mostram batidas do próprio teste: o muro de fumaça (teste de batida), um muro em (602, 36) e um NPC atingido com a picape sem motorista. Nenhum dano veio da história, e a condição chegou ao Capítulo 3 em 49%.
- **Jogo congelado por diálogo sobreposto (correção no sistema):**
  - `ShowDialogue` e `ShowDocument` empilhavam uma sobreposição mesmo quando já havia um diálogo ou documento aberto. O primeiro callback se perdia e o contador ficava +1 para sempre: o tempo parava (`timeScale` 0) sem nada na tela.
  - No Mac do `852bcb3`, a picape ficou parada em t=0 por isso, durante 900 s de tempo real.
  - Agora um diálogo ou documento pedido por cima de outro entra numa fila e aparece quando o atual fecha; os dois callbacks rodam.
  - O TravelCheck fecha o que a conversa com a xerife deixou aberto, como um jogador faria (`CloseScreens`). Ele reprova se o jogo continuar congelado sem nada para fechar, e para depois de 30 s de tempo congelado.
- **Retorno do tráfego na boca da ponte (correção no sistema):**
  - O laço do tráfego rural fazia o retorno em U em x 664, a 3 m da ponte. Um cavalo-mecânico de 16 m atravessava as duas faixas ali.
  - No Mac do `fd0ec7c`, a F-150 do teste atravessou o vale inteiro (3,7 km, 18,7% do tanque) e bateu nele, em (674, 28), já na ponte.
  - Agora o retorno fica em x 752, em terra, depois da ponte. O veículo encosta no acostamento direito antes de virar.
  - Fora da vista do jogador, a troca de faixa é instantânea. À vista e com o jogador a menos de 60 m, o veículo espera no acostamento.
- **Piloto do teste de viagem:**
  - Faz a curva de 90° da J2 (estrada do vale → Rota 9) em arco de ~13 m, não no canto.
  - Freia para qualquer veículo do tráfego que esteja de fato à frente (BoxCast), inclusive um atravessado na pista.
  - O log informa `brakes=` e `eastTurnsHidden=`.
- **Tráfego atravessando a F-150 parada (correção no sistema):**
  - Os carros de Ashford e do vale paravam para o jogador e para outros carros, mas não para a picape sem motorista. Eles são movidos à mão, então atravessavam a picape parada na pista. A física a expulsava com violência e o motor morria.
  - No Mac do `4c7f81f` isso ficou registrado: 3740% de dano em (782, 23, 21), na entrada de Ashford, com dv de 834 m/s, logo depois de o teste estacionar a picape. É a explicação mais provável para a picape chegar destruída ao Capítulo 3 em execuções anteriores.
  - Agora os dois tráfegos param atrás da picape sem motorista que esteja na faixa. Com motorista, a regra de parar para o jogador já cobre o caso.
- **Teste das rodas do tráfego rural:** "andou" passou a contar só a distância percorrida durante a janela de medição. Um carro parado num estabelecimento a janela inteira era contado como "andando com as rodas paradas" por causa da distância total acumulada desde o início do jogo.
- **Viagem Blackwood → Ashford no Mac do `4c7f81f`:**
  - A picape chegou a Ashford pelo vale: 4,5 km em 5,1 min, 18,2% do tanque, 0 s fora da pista, sem capotar.
  - O tráfego fez 11 retornos invisíveis no fim leste do laço, e o piloto freou 29 vezes para veículos à frente.

### Resultado validado — `a5fcc6d` (2026-12-18)
- **Mac Apple Silicon:** run 50199938078.
  - Build ARM64 e assinatura/teste/compactação verdes; smoke `errors=0` em 1282 s.
  - Viagem Blackwood → Ashford pelo vale: 4,5 km em 5,0 min de jogo, 18,2% do tanque, sem sair da pista.
  - Lanternas da Ford: frente 3/3 e traseira 3/3.
  - Desempenho: 29–36 ms em média no vale e em Ashford.
- **Linux preview:** run 50199940775, smoke `errors=0` em 3806 s, capturas no artefato `linux-preview-shots`.
  - A picape chegou ao Capítulo 3 com condição 100%. Antes da correção do tráfego, chegava com 0%.
- O commit de documentação que vem depois deste não muda código.

## F-150 destruída por inimigos encostados e saldo inicial — 2026-12-19
Pedido do usuário: "se vem o inimigo me atacar e eu me escondo perto da minha Ford, o inimigo encosta nela, ela começa a bugar, tremer e já dá perda total"; e "o Harper começa com 80, não dá nem pra consertar; precisaria começar com pelo menos 1 mil".

### Causa da perda total
- Os inimigos andam pelo `NavMeshAgent`, e as hitboxes deles seguem os ossos. Nada disso tem corpo físico, então para a física um homem encostado na picape era uma parede de massa infinita entrando nela.
- A cada passo da física, a picape era empurrada para fora e tremia. Cada empurrão contava como batida (dv ≥ 3 m/s), e a condição ia a 0 em segundos.
- O NavMesh também não sabia da picape, então os inimigos tentavam passar por dentro dela para alcançar o jogador escondido ao lado.

### Correção (sistema, não esconder)
- `Physics.IgnoreLayerCollision(EnemyLayer, camada da picape)`: as hitboxes continuam valendo para tiros e raycasts, mas não tocam a picape fisicamente.
- Atropelar inimigo agora passa pelo `ImpactAssist`: a sonda à frente da picape, que já derrubava os moradores. O dano no inimigo é o de antes (6 × velocidade, acima de 5 m/s, com motorista), com no máximo um golpe por segundo para cada inimigo.
- `NavMeshObstacle` com carving quando a picape está parada: os inimigos e os moradores contornam a picape em vez de entrar nela.
- Batida com pessoa (inimigo, morador ou jogador) nunca abre janela de dano para a picape. O dano na pessoa continua.
- Picape sem motorista e parada (menos de 0,5 s rodando a mais de 2 m/s) não sofre dano de batida: só algo movido por script consegue empurrá-la.
- Teste novo `TruckShelterCheck`:
  - Cenário: a picape estacionada na Rota 9, o jogador ao lado e dois capangas investindo do outro lado por 12 s.
  - O teste reprova se a picape perder mais de 0,5%, andar mais de 0,25 m, girar mais de 3° ou girar a mais de 0,6 rad/s.
  - Também reprova se as hitboxes ainda colidirem com a picape.

### Saldo inicial
- `Economy.StartMoney`: 80 → 1000.
- `SaveData.version`: 2 → 3. Um save v2 com menos de $1.000 é ajustado uma vez para $1.000 ao carregar, com o aviso "Saldo ajustado…". Quem tem mais não perde nada.
- Saves v3 guardam o valor como está. O save do Capítulo 3 do usuário recebe o ajuste na primeira vez que for carregado.
- Teste: um save v2 com $80 vira $1.000; um save v2 com $1.700 continua $1.700; o persistente v3 com $321 continua $321.

### Ajustes depois do primeiro CI (`a92d34f`)
- No Mac do `a92d34f`, a picape não perdeu nada de condição com os capangas encostados. Mesmo assim, foi deslocada 0,21 m e girou 6°.
  - Mesmo parada, ela seguia como corpo físico livre, e qualquer coisa movida à mão podia empurrá-la, inclusive os moradores, que ficam na camada Default.
  - **Correção:** parada, sem ninguém dentro e com as rodas no chão por 1 s, a picape fica presa no lugar (kinematic, `ParkedFrozen`). Ao entrar nela ou reposicioná-la (`PlaceAt`), volta a ser corpo livre.
  - O teste mede antes uma linha de base sem ninguém por perto e registra todo colisor que encostar na picape (`Vehicle.DebugContacts`).
- **Tráfego rural:**
  - O teste passou a contar só a distância da janela, e assim apareceram 2 de 10 veículos sem andar. Os dois estavam parados no mesmo estacionamento, e as paradas duram até ~42 s (caminhões ~63 s), mais que a janela de 30 s do teste.
  - O teste agora reconhece quem ficou a janela inteira parado num estabelecimento.
  - Por segurança, dois veículos que se bloqueiam mutuamente por mais de 6 s saem do impasse: o que espera ignora os outros veículos por 4 s, mas continua respeitando o jogador e a picape. O log mostra `unjams=`.
- **No Mac do `9879c62`:**
  - Com os capangas por perto, a picape ficou 0,00 m / 0,0° (antes 0,21 m / 6°), sem perder condição. Mas `ParkedFrozen` não ligou: o corpo em repouso "dorme" e os WheelColliders deixam de informar chão. Agora o repouso também conta como parado.
  - Os 2 veículos rurais "parados" eram os mesmos nas três últimas execuções, no pátio do Posto Cedro: o teste punha o observador dentro do pátio, no caminho dos carros, e eles esperavam por ele (comportamento correto). O observador agora fica do outro lado da estrada.
- **No Mac do `9f19a7a`:**
  - O tráfego rural passou (10/10 andando, 3 entradas em estabelecimentos), e a picape ficou imóvel e sem dano entre os capangas.
  - A trava de estacionamento ainda não ligava. O critério agora não depende das rodas nem do "sono" da física: picape a menos de 2 cm e 0,5° de onde estava 1 s antes, ninguém dentro e chão logo abaixo (raycast).
  - Se a trava falhar, o teste mostra o estado completo (`ParkDebug`).
- **No Mac do `d84ef52` (o cenário exato do usuário):**
  - Os capangas não tocaram a picape. O único colisor que encostou nela foi o **jogador** (21 contatos): o capanga empurra o jogador contra a picape, o controlador do jogador entra nela, e a física a empurrou 10 m e girou 23°, sem perder condição.
  - A trava não ligou porque, depois de assentar, a picape desliza alguns cm/s sobre as rodas, e "2 cm em 1 s" nunca era cumprido.
  - Critério novo: sem motorista, abaixo de 0,15 m/s e 0,15 rad/s por 0,5 s, com chão embaixo. Presa assim, nem o jogador espremido contra ela a desloca.

### Causa real da Ford empurrada (commit seguinte a `c6bf10b`)
- `Vehicle.Update` tinha um "dorme longe / acorda perto": com o jogador a menos de 140 m, todo frame chamava
  `SetKinematic(false)` se a Ford estivesse kinematic. Isso desfazia a trava de estacionamento (`SettleParked`) no
  frame seguinte — por isso `parkedHeld=False` em todas as rodadas e a Ford empurrada pelo Harper (CC) quando os
  bandidos o pressionavam contra ela (26 m / 178° no CI do Mac `c6bf10b`).
- Agora o sono por distância é um estado próprio (`farAsleep`): voltar para perto só solta a Ford que foi posta para
  dormir por estar longe; a Ford já travada estacionada continua travada. `SetKinematic` explícito (PlaceAt, Enter)
  limpa o estado.
- CI Mac `0bf5bc8`: abrigo aprovado (`moved=0.00m turned=0.0deg spin=0.00 parkedHeld=True`, perda 0,0%); saldo e
  viagem do C3 aprovados. Único erro: carro do vale 0,64 m fora da superfície em (530, -130), a ~915 m do observador.
  Causa: o LOD mais distante (`skip 10`) não acertava a altura à estrada. Agora a altura é sempre a da superfície.
- CI Mac `380e4b9`: abrigo, saldo, viagem do C3 e tráfego rural aprovados (`worstOffRoad=0.00`). Único erro: o jogador
  não entrou andando na delegacia de Ashford (parou em local (3.23, -0.05, -6.50), na calçada, 3 m para o lado); nas
  30 rodadas anteriores sempre terminou dentro (z ≈ -3,6) e a geometria não mudou. Hipótese: um pedestre de Ashford
  parado na porta. O teste agora nomeia quem estiver no vão da porta (`station doorway people=`), espera até 30 s ele
  sair, e o critério da entrada continua o mesmo; se falhar de novo, a mensagem diz quem estava no caminho.
- CI Mac `6c3e183`: delegacia aprovada (`doorway people=none`, entrou em z -3,74; a falha anterior foi passageira).
  Abrigo, saldo, viagem e tráfego rural aprovados de novo. Novo erro, também inédito nas rodadas anteriores com a
  mesma lógica da Ford: a bomba de Blackwood recusou abastecer porque a Ford, posta a 4 m dela, estava a mais de
  10 m 0,6 s depois. O teste agora registra onde ela foi posta, onde está, a distância, o jogador e o estado da trava
  (`upd pump truck placed=`), para achar a causa real em vez de afrouxar o critério.
- CI Mac `efe4eb1` mostrou a causa: Ford posta na bomba em (266, 33) e achada 0,6 s depois em (132, 22), a posição
  anterior, travada (kinematic), com o jogador a ~550 m. `PlaceAt` movia só o transform; com o jogador longe o sono por
  distância a deixava kinematic de novo antes de um passo de física, e a interpolação do Rigidbody redesenhava a pose
  antiga. Bug real do jogo (reboque à oficina e save carregado longe da Ford), intermitente por depender da ordem
  Update/FixedUpdate. Correção: `PlaceAt` move também `rb.position/rotation` e desliga a interpolação por 2 passos.
- **Validado em `5b191af`:** Mac run 50455588327 (`errors=0`, build ARM64 assinado e compactado; abrigo moved=0.00m
  turned=0.0deg lost=0.0% parkedHeld=True; bomba fuel=100 money=168; reboque e saldo $1000 aprovados) e Linux run
  50455590309 (`errors=0`).

## Fase 3 — Rotina e Sustento: decisões e M0 — 2026-12-19

Plano aprovado com as decisões abaixo. O M0 só verifica o pipeline de personagens, ajusta o `.gitignore` e registra as
decisões. **Nada do M1 em diante foi implementado**; o M1 só começa depois de o resultado do M0 ser apresentado.

### Decisões do projeto (valem para todos os marcos da fase)

1. **Fome em saves existentes:** modo **Leve**, com aviso ao carregar um save antigo. Nada de mecânica nova silenciosa
   numa campanha em andamento.
2. **Ritmo:** Normal = −8 de saciedade por hora de jogo; Leve = −4/h; Desligado. **Leve é o padrão** para jogos novos
   e saves existentes. O jogador pode trocar ou desligar a qualquer momento. A fome nunca causa dano.
3. **Casas do vale:** mudam só os **nomes exibidos**, para não associar as casas aos Pruitt e aos Whitlock da história.
   Os ids (`casa_sul`, `casa_oeste`) ficam iguais (saves e testes). Nada de parentescos novos sem base na história.
   Onde o nome aparece hoje: `WorldMapValley.cs:319` ("Casa dos Pruitt"), `:324` ("Casa dos Whitlock"), a estrada
   "Entrada dos Whitlock" (`:336`) e as caixas de correio (`RuralRegion.cs:454`). O figurante "Wade Pruitt" de
   `RoadEvents.cs:237` também fica na lista de revisão.
4. **Mercado:** primeiro o **Mercado Lane** (Ashford). A **Mercearia Hollis** (Blackwood) fica para depois e continua
   como está: o balcão de munição (`Economy.cs:88`) e a personagem Dorothy Hollis não mudam.
5. **Conserto e reboque:** sempre disponíveis para o jogador, a qualquer hora. Horários podem mover os funcionários,
   mas nunca podem deixar o jogador sem conserto ou sem reboque.
6. **Modelos novos:** o pipeline pode ser testado no M0. O pacote **NPC Casual Set 00** é opcional e só local
   (`Assets/npc_casual_set_00/`, fora do git). Não pode haver dependência dele no CI, na nuvem ou em outras
   instalações, e nenhum modelo é distribuído sem licença verificada.

### Ajustes técnicos

- O `LifeDirector` inicia **depois** do registro do elenco protegido, mas **não depende só do Capítulo 3**: as rotinas
  precisam funcionar nos capítulos e regiões previstos na fase.
- Começar pela **menor demonstração** na Vila da Encruzilhada: poucos NPCs, uma rotina completa, um estabelecimento
  funcionando, uma compra, o consumo e um teste de salvar/carregar. Só depois de validada, expandir para Ashford e
  as outras regiões.
- Sem reescrever sistemas maduros: campanha, missões, investigações, combate, veículos, economia e saves ficam como
  estão. Recompensas e saldo inicial ($1000) não mudam.
- Desempenho não é aprovado pelo CI (a VM fica em ~35 ms por quadro em qualquer cena). A medição real no **Mac M1** é
  etapa obrigatória.
- Saves antigos continuam compatíveis; os testes atuais continuam com os mesmos critérios.

### M0 — verificação do pipeline de personagens (resultado)

Feito numa cópia isolada fora do projeto (o script grava direto em `Resources/Characters`, então não rodou no
repositório).

- **Entradas obtidas** (só GitHub, clones rasos e esparsos, apenas os arquivos usados):
  - `makehumancommunity/makehuman` @ `a8bc2d5` (2024-06-26): `base.obj`, `default.mhskel`, `default_weights.mhw`,
    `face-poseunits.bvh/.json`, 3,1 MB. Assets CC0 1.0 (`LICENSE.ASSETS.md`).
  - `NastyFFM/HumanGenWeb` @ `a8ee33f` (2026-10-22), pasta `data/`: proxies de roupa, cabelo, sobrancelha e peles.
    O README diz "Mesh and targets come from MakeHuman / mpfb2 and are CC0. App code: MIT" (o código não é usado).
    4,5 MB para um personagem e uma variante.
  - **Corpos originais (`--orig`)**: não estão como arquivos no repositório; saem do histórico, versão anterior à
    Etapa 2: `git show 222636b^:Assets/TheLastCounty/Resources/Characters/Meshes/<base>.bytes`. As 28 bases do
    `outfits.py` existem nesse commit (19 MB).
- **Reprodutibilidade:** `build_characters.py ash_clerk` gerou `Meshes/ash_clerk.bytes`, as 5 texturas
  (`ash_clerk_d`, `_c0_d`, `_c1_d`, `hp_short03_d`, `hp_eyebrow001_d`) e `Face/units.bytes` **idênticos byte a byte**
  aos do repositório. ~33 s por personagem (CPU), prévia com `check.py` ~7 s.
- **Variante nova (só no scratch, não commitada):** base `caleb`, pele `middleage_african_male`, macacão
  `male_worksuit01`, `shoes05`, cabelo `short01`, sobrancelha `eyebrow004`. Gerou sem erro (25 158 vértices,
  118 ossos, `miss 0`); a prévia mostra roupa, sapato, cabelo e expressões faciais corretos. Prova que dá para criar
  moradores novos sem asset externo, só combinando o que já é CC0.
- **Limitações encontradas:**
  - O script grava sempre em `Resources/Characters` (caminho fixo). Para gerar sem risco, rodar numa cópia da pasta
    `Tools/characters` montada fora do projeto (como no M0). Um `--out` opcional ficaria mais seguro; não foi feito
    porque o M0 não altera ferramentas.
  - Variedade limitada pelo espelho: 22 peles (10 caucasianas, 6 africanas, 6 asiáticas), 20 proxies de roupa (6 sapatos e 2 chapéus entre eles), 10 cabelos, 12
    sobrancelhas. A repetição de hoje (ash_m0, ash_m2 e ash_f1 usados por 7 pedestres) se resolve com combinações e
    tons diferentes dessas peças.
  - Cada personagem novo ocupa ~1,4–1,6 MB de malha e ~3–4 MB de texturas no repositório.
  - Na prévia do `check.py` os olhos saem brancos, inclusive no `ash_clerk` já publicado: é limitação do renderizador
    de prévia, não do modelo.
  - O **NPC Casual Set 00 não está no ambiente remoto**: formato e licença não puderam ser verificados aqui. O jogo
    carrega personagens como `.bytes` TLCC por `Resources`; um pacote FBX precisaria de conversão local ou de um
    carregador com fallback para os modelos atuais. Atenção: se o pacote tiver uma pasta `Resources/`, o Unity a
    inclui em qualquer build local, e esse build não pode ser distribuído.
- **`.gitignore`:** `/Assets/npc_casual_set_00/` e `/Assets/npc_casual_set_00.meta` ignorados (verificado com
  `git check-ignore`, inclusive arquivos dentro de `Resources/` do pacote); nenhum arquivo do pacote está no índice.

Para repetir o M0:

```bash
git clone --depth 1 --filter=blob:none --sparse https://github.com/makehumancommunity/makehuman mh
git -C mh sparse-checkout set --no-cone /makehuman/data/3dobjs/base.obj /makehuman/data/rigs/default.mhskel /makehuman/data/rigs/default_weights.mhw '/makehuman/data/poseunits/face-poseunits.*'
git clone --depth 1 --filter=blob:none --sparse https://github.com/NastyFFM/HumanGenWeb hgw
git -C hgw sparse-checkout set --no-cone /data/skins/<pele>.jpg /data/proxies/clothes/<roupa>.json /data/proxies/clothes/<roupa>.webp ...
```

(não usar `git ls-tree -l` no clone parcial: ele baixa blob por blob e trava.)

### M1 — demonstração mínima na Vila da Encruzilhada (2026-12-19)

Escopo autorizado: uma moradora com rotina completa, um estabelecimento, uma compra, o consumo e o teste de
salvar/carregar. Ashford e as outras regiões ficam para depois da aprovação desta demonstração.

**Arquitetura implementada**

- `Scripts/Life/People.cs` + `PeopleContent.cs`: cadastro com ids estáveis e modelo explícito. O elenco da
  história (20 pessoas: Dorothy Hollis, elenco do C3) entra como **protegido**, só como dado: os scripts de capítulo
  continuam criando e movendo essas pessoas, e o `LifeDirector` recusa rotina para elas. Moradora com rotina:
  `irene_haskell` (Irene Haskell, cozinheira, modelo `vale_cook`).
- `Scripts/Life/Places.cs` + `PlacesContent.cs`: `casa_haskell` (POI `casa_sul`) e `lanchonete_encruzilhada`
  (POI `diner`, 06:00–15:00), resolvidos sobre os prédios que `RuralRegion.cs` já constrói (mesmas coordenadas
  locais). `Places.Route` monta o caminho: de dentro da casa, pela entrada da casa, atravessa a Estrada do Vale uma
  vez, segue pelo acostamento, cruza o pátio, entra pela porta da frente, contorna o balcão.
- `Scripts/Life/Routines.cs`: rotina é **função pura do relógio** (`Resolve(pessoa, dia, hora)`), nada é simulado
  longe do jogador nem salvo. O horário de saída é calculado pelo tamanho real do caminho (chega antes das 06:00).
- `Scripts/Life/LifeDirector.cs`: criado no boot (passo "life", depois de "missions"), em qualquer capítulo; só
  depende do vale. Bolha 120 m (entra) / 150 m (sai). Ao entrar na bolha ou com salto no relógio (dormir, carregar
  save) a pessoa é posta onde a rotina manda; com o jogador por perto, ela **anda** o caminho todo. No trabalho fica
  no balcão e de vez em quando vai ao fogão (volta se o jogador chega ao balcão). Em casa fica escondida (dentro).
- `Scripts/Player/Shops.cs`: balcão da lanchonete (`StorySpot`). Fora do horário: "fechada"; no horário sem a
  cozinheira: "não tem ninguém no balcão"; com ela: menu de compra (sanduíche $8, +35; torta $5, +20; até 4 de cada).
- `Scripts/Player/Needs.cs`: saciedade 0–100 e bolsa de comida. Leve −4/h (padrão), Normal −8/h, Desligada.
  Salto de mais de 1 h (sono) conta 25% e não baixa de 25. Nunca causa dano: abaixo de 40 o fôlego recupera a 80%,
  abaixo de 15 a 60%. Tecla **G** come o item que melhor cobre a fome.
- Save **v4**: campos novos opcionais (`needsMode`, `satiety`, `foodIds`, `foodCounts`). Arquivo antigo não tem os
  campos: entra Leve, cheio, bolsa vazia, e aparece o aviso "Novidade nesta história: fome no modo Leve…". Um build
  antigo continua lendo um save v4 (o JsonUtility ignora campos desconhecidos).

**Alterações em sistemas existentes (aditivas, uma linha ou poucas cada)**

| Arquivo | Mudança | Risco |
|---|---|---|
| `GameBootstrap.cs` | `Needs.ResetNewGame()` no boot; passo "life" não essencial (falha só registra) | baixo |
| `SaveSystem.cs` | versão 4, 4 campos, `Needs.Export/Import`, aviso para save < 4 | baixo: campos com valor padrão |
| `GameInput.cs` | `EatPressed` (G, tecla livre) | nenhum |
| `PlayerController.cs` | recuperação do fôlego × `Needs.StaminaRegenFactor` (1 com fome desligada ou alimentado) | baixo |
| `NpcCharacter.cs` | método novo `Face(yaw)` (virar sem pulo) | nenhum: não muda o que existia |
| `UIScreens.cs` | botão "Fome" no menu de pausa; comida e saciedade no diário; G nos controles | baixo |
| `WorldMapValley.cs`, `RuralRegion.cs` | nomes exibidos: "Casa Haskell", "Casa Oeste do Vale", entradas e caixas de correio | nenhum: ids iguais |
| `SmokeTest.cs` | chama `LifeCheck` depois do `SleepCheck` | nenhum nos critérios existentes |
| `SmokeTest.cs` (vigia) | tempo máximo padrão 1500 s → 1800 s (Mac: 1377 s com o passo novo) | nenhum: só encerra execução travada |

Nada mudou em missões, diálogos da campanha, investigações, combate, veículos, recompensas, saldo inicial,
Mercearia Hollis, Dorothy Hollis ou personagens protegidos. O NPC Casual Set 00 não é usado.

**Teste automático (`SmokeTestLife.cs`, dentro do smoke test do Mac e do Linux, pasta de saves isolada)**: cadastros,
tabela da rotina, caminhada de ida (casa → balcão) e de volta (balcão → casa) sem teleporte nem reposicionamento,
balcão fechado antes das 06:00 e depois das 15:00, aberto com a Irene, compra (−$8, bolsa +1), consumo (50 → 85),
regras da fome, save v4 e o mesmo save sem os campos novos (versão 3). No fim, relógio, saldo, fome e bolsa voltam
ao que eram, para não afetar os testes seguintes.

**Resultados do CI (commit `c9bf7d9`)**

- Mac (run 50518131573, Apple Silicon): build ok, smoke `errors=0`, 1380 s (antes do M1: ~1225 s).
  - Cadastros: 21 pessoas (20 protegidas), 1 com rotina. Caminho casa → balcão: 176 m, 21 pontos, ~68 s reais a pé.
  - Turno calculado: acorda 03:38, sai 04:08, abre 06:00, fecha 15:00, em casa 16:52.
  - Ida: saiu 04:08, chegou 05:43; volta: saiu 15:00, chegou 15:56. Nas duas, 0 teleportes, 0 reposicionamentos,
    maior passo por quadro 0,72 m.
  - Fome: Leve 98 e Normal 96 após 30 min, sono 25, fôlego 0,8/0,6/1. Save v4 ok; save antigo (v3) entra Leve,
    100, bolsa vazia, 1 aviso, saldo igual.
  - Captura `40_vida_balcao_irene.png` (artefato de capturas do run).
- Primeira tentativa (`db07c5a`, run 50514348009) falhou no próprio teste: esperava 0,3 s entre definir a
  saciedade em 63 e salvar, e a fome continuou caindo (62,96 gravado corretamente). Corrigido em `c0c913c`
  comparando com o valor do instante do save (mesma tolerância 0,01).
- Observação de escala de tempo: o relógio do jogo corre 42 s reais por hora à noite, então 176 m a pé valem ~1,6 h
  de jogo; por isso a Irene sai às 04:08 para abrir às 06:00. É a mesma escala que o jogador tem a pé.
- Mac `37533ba` (run 50525808665): `errors=0`, 1315 s; travessia C3 worstUpright 0,99.
- Linux `37533ba` (run 50525806886): caminhão sem tombar (worstUpright 0,99; pior momento t=2,7 s, Semi a 13 m),
  mas 1 erro diferente: "c3 travel: step of 3.2 m on route9 near (654.12, 31.35)" (amostragem da pista com um
  veículo do tráfego por cima, a investigar) e 4590 s de 4800 s. Diagnóstico registrado à parte; veículos, física e
  tráfego não foram alterados. M1 aprovado pelo usuário após teste no Mac.

### Condado Vivo (2026-12-19/20)

Entrega integrada pedida depois da aprovação do M1. Mesma arquitetura (People, Places, Routines, LifeDirector);
nenhuma mudança em campanha, missões, diálogos, investigações, combate, veículos, física, tráfego, recompensas ou
saldo inicial. Save continua v4 (as rotinas são função do relógio; nada novo é gravado). NPC Casual Set 00 não usado.

**Alimentação e interface**
- Barra compacta de fome no HUD, logo abaixo da vida: ALIMENTADO / COM FOME (< 40) / FAMINTO (< 15, pisca),
  com "[G]"; some com a fome desligada.
- G abre uma janela pequena com a comida da bolsa (quantidade e saciedade de cada item); um clique come um.
  G não come mais o primeiro item automaticamente. O diário mantém o botão "Comer…".
- 13 alimentos (ids de texto livre, compatíveis com o save v4).

**Irene**: na volta, entra pela porta da frente, fecha a porta e só então é desativada (sem sumir na calçada).

**Moradores** (`PeopleContent.cs`): os 20 protegidos continuam sem rotina (o teste confere). Rotinas por paradas
(dias pares e ímpares), com ida ao trabalho, almoço, visitas a estabelecimentos e volta para casa:
- Ashford, 16 civis: 7 moradores (Hal, Rudy, Darlene, Ned, Ivy, Marcus, Betty) e os 9 trabalhadores que antes
  andavam pelo `AshfordLife` (Frank, Roy, Owen, Andre, Loretta, Claire, Mel, Hector, Carol), agora com casa, horário
  e rotina no LifeDirector. Modelos antigos preservados; 4 modelos novos para quem repetia corpo.
- Lanchonete Rota 9: Joyce Mabry (manhã) e Wes Corbin (noite), quartos do motel.
- Vale: Roscoe Pratt e Gil Navarro (Posto Cedro, dois turnos), Nell Carver (Mercadinho Cedro), Dutch Kessler
  (Oficina do Dutch). Irene não foi duplicada.
- Ashford fica ativa enquanto o jogador está em Ashford; o vale usa a bolha de 120/150 m. Limite de 30 visíveis.
- Calçadas de Ashford geradas no boot (`Walkways.cs`): nós ao longo das ruas, travessias, Dijkstra com heap e cache.

**Estabelecimentos** (`PlacesContent.cs`, `Shops.cs`): balcão com horário, atendente e cardápio.
| Local | Horário | Atende | Cardápio |
|---|---|---|---|
| Copper Kettle | 24 h | Owen Park (dia), Sal Romano (protegido, quando está lá) | café, torta de pêssego, bolo de carne, sanduíche |
| Mercado Lane | 07–20 | Frank Delaney, Peggy Lane (protegida) | maçã, pão, feijão, carne-seca |
| Lanchonete Rota 9 | 06–24 | Joyce Mabry / Wes Corbin | hambúrguer, sanduíche, café |
| Posto Cedro | 06–22 | Roscoe Pratt / Gil Navarro | café, salgadinho, sanduíche embalado |
| Lanchonete Encruzilhada | 06–15 | Irene Haskell | sanduíche, torta de nozes, café |
| Mercadinho Cedro | 08–20 | Nell Carver | maçã, feijão, carne-seca, barra de cereal |
| Parada de Caminhões | 24 h, máquina sem atendente | — | barra de cereal, salgadinho, café |
| Oficina do Dutch | 07–18 (Dutch) | conserto e guincho 24 h continuam sempre disponíveis; o balcão só informa se o Dutch está | — |
Mercearia Hollis, Dorothy Hollis e o balcão de munição ficam como estavam.

**Modelos novos** (pipeline do jogo, MakeHuman CC0, créditos em `ASSET_CREDITS.md`): ash_m3, ash_m4, ash_f3, ash_f4,
ash_cook, ash_cook2, vale_mechanic, vale_clerk, vale_clerk2, vale_grocer.

**Teste novo** `SmokeTestCounty.cs` (depois do `LifeCheck`, pasta de saves isolada): porta da Irene, cadastros, rotas,
linhas do tempo sem buracos, modelos, os 8 locais (aberto com atendente às 10:30, fechado às 03:00, máquina aberta
às 03:00 sem atendente, compra), seletor de comida e estados do HUD, 40 s de Ashford ao meio-dia abaixo do limite de
visíveis. Os testes antigos não mudaram de critério.

**Ajustes de infraestrutura de teste**
- Linux: tempo máximo do smoke 4800 → 6000 s (a última execução levou 4590 s, renderização por software).
- Vigia do smoke mantém o dano do jogador desligado: `SaveSystem.Apply` restaura a dificuldade e religava o dano
  depois de cada ida e volta de save (desde as primeiras verificações de save); uma morte reinicia a vida dos
  inimigos. Apareceu como "c3 brandt did not surrender" (vida 420 de 420 um segundo depois do dano) no primeiro CI.

**Primeiro CI (`5539501`, Mac run 50554106032)**: lojas, seletor, HUD, porta da Irene e limite de visíveis ok
(pico 12 de 30). Falhas reais: as 5 casas da Rua Oak não resolviam (índice errado ao ler o número da casa) e 5
moradores ficavam sem ator, o que também derrubava o WorkersCheck (5 de 9). Corrigido em `41f3525`.

**CI de `41f3525`**
- Mac (run 50557533955), tentativa 2 (só o job de teste, mesma build): smoke `errors=0`, 1374 s.
  - Cadastros: 43 pessoas, 20 protegidas sem rotina, 23 com rotina (18 em Ashford, 5 no vale), 23 modelos distintos.
  - WorkersCheck 9 de 9, todos andaram (678 m somados).
  - Irene: ida e volta com 0 teleportes e 0 reposicionamentos; porta fechada ao entrar.
  - Os 8 locais abertos às 10:30 com o atendente certo; fechados às 03:00; máquina da Parada às 03:00 sem atendente.
  - Seletor e HUD ok. Ashford ao meio-dia: 15 à vista, 10 trabalhando, pico 16 de 30, 0 resgates de NPC preso.
  - Brandt se rendeu (0 mortes).
  - Calçadas: 417 nós, 7 componentes, 4 rotas em linha reta (sem ligação na malha), a melhorar.
  - Desempenho no runner (não é o M1): Ashford 27,6–37,0 ms médios contra 35,6–44,2 ms antes (59 → 49 NPCs no
    raio da medição, porque parte dos moradores está dentro de casa). Medição no M1 do usuário continua obrigatória.
- Mac, tentativa 1 do mesmo run: 2 erros no teste de viagem (caminhão parado atrás de um BoxTruck do tráfego do vale
  em x≈738, perto do retorno do tráfego em x 752; 3532 esperas; tombou aos 440 s com o BoxTruck a 7 m).
- Linux (run 50557535557): `errors=1`, 5291 s (acima dos 4800 antigos: o aumento para 6000 era necessário).
  Mesmo ponto: "truck did not reach Ashford through the valley (737.4, 23.0, 25.2), lane point 1903/1951", sem tombar.

**Diagnóstico à parte (não corrigido, por instrução: tráfego, veículos e física intocados)**: o piloto automático do
teste segue atrás de um veículo do vale que, no retorno leste (x 752), espera o jogador passar quando ele está a
menos de 60 m. Os dois ficam esperando um pelo outro. Antes do Condado Vivo o Linux já registrava esperas
(96 esperas e 131 freadas em `37533ba`) e falhas de caminhão nesse trecho. Com o Condado Vivo a falha apareceu em 2
de 4 execuções. Não está confirmado se a carga extra de Ashford (os moradores entram em cena a partir de x 520)
muda o tempo do tráfego a ponto de favorecer o impasse. Próxima etapa: decidir com o usuário se o retorno leste do
tráfego do vale pode ser ajustado.

## Mundo Livre 1.0 — fauna, caça livre, eventos dinâmicos e exploração — 2026-12-21

Regra da etapa: implementação primeiro, uma rodada de CI, validação manual pelo usuário. Nada da campanha, do save
(versão continua 4), do tráfego, da física de veículos ou da F-150 foi alterado.

### Fauna e caça (`World/FaunaModels.cs`, `World/Fauna.cs`)
- Modelos: `Resources/Fauna/deer.bytes` e `wolf.bytes`, gerados por `Tools/fauna/export_animal.py`
  (`blender -b --python Tools/fauna/export_animal.py -- <deer|wolf> <pasta do FBX> Assets/TheLastCounty/Resources/Fauna`).
  Formato próprio: esqueleto plano em espaço do modelo, malha skinned, partes texturizadas, clipes amostrados por quadro.
  `FaunaRig` toca os clipes com crossfade; longe ou fora de vista atualiza menos (ou nada).
- `FaunaDirector` (passo de boot `fauna`, não essencial): 9 zonas nomeadas (5 de cervos, 4 de lobos) longe dos pontos da
  campanha; grupos postos fora de vista a 90–230 m do jogador, removidos além de 300 m; no máximo 8 cervos e 4 lobos.
  Nada é simulado longe e nada é salvo. Desligado nos smoke tests, a não ser em `FaunaCheck`.
- `Animal` (IDamageable, colisores na camada 29 dos inimigos: tiros e o raio de interação acham; a caminhonete, que ignora
  essa camada, passa — o atropelamento é tratado pelo próprio animal). Cervos pastam, olham, andam e fogem de
  proximidade, ruído (`GameEvents.NoiseMade`) e tiros; o grupo foge junto. Lobos rondam o território, param para observar,
  de dia em geral recuam; alcateia ousada (mais à noite) ataca com mordidas, mas desiste fora do território (75 m),
  após ~20 s de perseguição ou ferida. Nunca atacam o jogador dentro do veículo. Sem lobos perto de tiroteio da história.
- Carcaça (`Carcass`): cervo = 2 carnes + 1 couro; lobo = 1 carne + 1 pele. Vai para a bolsa (`Needs`); o que não cabe fica.
- Itens novos em `Food` (ids salvos no bag, sem migração): `carne_cervo` e `carne_lobo` (comestíveis), `couro_cervo` e
  `pele_lobo` (`edible = false`: não aparecem no seletor de comida). `PlaceDef.buys`: Mercado Lane compra os quatro,
  Mercadinho Cedro compra carne de cervo, couro e pele. `Shops.Sell`, `Economy.Earn` (ganho repetível).

### Eventos dinâmicos (`World/RoadEvents.cs`, sem arquitetura paralela)
- Tipos novos no enum (no fim, os antigos mantêm o número): `Cacador`, `AcampamentoAbandonado`, `PessoaPrecisaAjuda`,
  `CervosNaPista`. `RoadEventDef` ganhou variações (`thoughts`), falas dinâmicas, `onInteract`, `spotPrompt` e janela de horário.
- Caçador (Wes Hadley): aponta a zona de cervos e a de lobos mais próximas com direção e distância, e o posto de caça do pai.
- Acampamento abandonado: dinheiro e comida, ou cartuchos, ou um mapa que aponta o esconderijo do vale.
- Pessoa precisando de ajuda (3 variações): dar kit médico ou comida → reputação e um agradecimento em dinheiro; ignorar não pesa.
- Motorista com o carro parado (já existia): agora dá para tentar consertar ou prometer avisar o Dutch.
- Carro abandonado com porta-luvas (`abandonado_saque`): dinheiro, munição .45 ou uma pista da cabana do guarda.
- Cervos na pista (fim de tarde à manhã): os cervos só aparecem quando o jogador chega perto (~210 m).

### Descobertas (`World/Discoveries.cs`, montadas com o mundo, antes das árvores)
- Posto de caça do velho Hadley (mata oeste do vale): munição .30-06, carne-seca, caderno de caça (zonas e compradores).
- Acampamento abandonado dos lenhadores (norte do lago): dinheiro, feijão, cartuchos, bilhete (aponta os lobos e a cabana).
- Cabana do guarda-florestal (acima do Passo do Corvo, território dos lobos): kit médico, munição .45, diário (aponta o esconderijo).
- Esconderijo no mato leste do vale: dinheiro, munição .45, lista de entregas.
- Coletáveis e documentos rastreados pelo save como os demais (por posição); documentos novos não contam como colecionáveis
  (`StoryContent.RegisterExtra`). Primeira visita: flag `descoberta_<id>` e aviso.

### Testes
- Compilação local contra a baseline de 13 erros só do Unity 6: nenhum erro novo além do mesmo uso de `linearVelocity`.
- `SmokeTest.FaunaCheck` (curto): modelos e clipes, descobertas no chão, um cervo e um lobo postos, no chão e animados,
  abate → carcaça → bolsa → venda, couro fora do seletor; tudo é desfeito no fim. `RuralCheck` já monta todos os tipos de
  ocorrência registrados, então os quatro tipos novos entram nele sem mudança.
- CI (run 50828829486, commit aef4864): job "Unity build (StandaloneOSX, ARM64)" ok, artefato `TheLastCounty-unsigned`.
  O job "Assinar, testar e compactar" não pegou runner macOS do GitHub (falta de capacidade); uma reexecução foi pedida
  e não foi acompanhada: o usuário testa direto com o artefato sem assinatura. Smoke no Mac (incluindo `FaunaCheck`) não rodou.

## Ajustes pós-teste do Mundo Livre, minimapa e caderno da xerife — 2026-12-21

- **Histórias**: o menu não tinha como apagar história; com 8 salvas, "Novo Jogo" ficava bloqueado. Botão "Apagar" (com "Confirmar?") na lista; o arquivo vai para `apagadas/<data>` na pasta de saves, nunca é destruído. Com o limite cheio, "Novo Jogo" abre a lista. Smoke cobre (pasta de teste).
- **Animais brancos**: o material da fauna desligava `_NORMALMAP/_METALLICSPECGLOSSMAP/_OCCLUSIONMAP`; essa variante do Lit é removida do build e o animal saía sem textura. Agora segue a receita do PH (keywords ligadas, normal plano, máscara 2×2 sem metal). Smoke verifica textura e keywords.
- **Desempenho**: o CI do Mac não mostra piora do Mundo Livre (Ashford/Equilibrado 27,6 → 26,7 ms; vale 36,6 → 31,7 ms na VM). Fauna mais leve mesmo assim (longe e fora de vista atualiza a cada 4 quadros, SphereCast sem alocação, sombra só até 70 m). **F3** mostra FPS, ms e o pior quadro.
- **Minimapa** (`UI/Minimap.cs`): redondo no canto inferior esquerdo, gira com o jogador, abre mais dirigindo; imagem pintada uma vez a partir do `WorldMap` (estradas, rio, riachos, lago/lagoa pelo terreno, mata, relevo), alguns ms por quadro depois do mundo pronto. Locais, objetivo (dourado, preso na borda) e descobertas já encontradas (verde). **M** abre o mapa grande com nomes.
- **Caderno da xerife** (`World/CountyGuide.cs`): documento de 5 páginas (Blackwood, Ashford, Vale do Cedro, mato e caça, lugares esquecidos) com distâncias e direções calculadas do mapa. Aparece no diário ~8 s depois de entrar em jogo (história nova ou salva antes dele); só acrescenta um id em `docs`. O leitor de documentos agora vira páginas (`\f`): E/→ avança, ← volta, Esc fecha.


## Living County 2.0 (dez/2026)

Pacote sandbox opcional; a campanha, os saves v3/v4 e o formato do save não mudaram (tudo novo vive em flags e contadores de `GameEvents`).

- **Diretor** `Life/LivingEvents.cs` (`LivingCounty`, criado no passo `living` do `GameBootstrap`, depois da fauna): 8 crimes (assalto a loja, morador ameaçado, roubo de carro, negociação armada, saque, perseguição, pedágio, ferido) e 6 emboscadas (picape seguindo, picape suspeita, bloqueio, saída de prédio, recuperação do dinheiro, abordagem com envelope). Controle: só depois do 1º caso, nunca perto de missão (`LC.CampaignBusy`), no máx. 2 cenas e 6 inimigos nossos, recarga de 15 min por tipo, nenhum dos 3 últimos tipos, teto diário 6 crimes/3 emboscadas, emboscadas só com `org_heat` ≥ 15 e na área onde a organização ouviu falar da Harper. Bandidos são `LcActor` até a briga; aí viram `EnemyBase` (com navmesh local assado no vale, `LocalNav`).
- **Organização** `Life/LivingOrg.cs`: `Org` (calor/conhecimento/área, quadro `lc_org_quadro` com 3 níveis; o chefe nunca é nomeado), comandantes Ross Keller e Vic Marlow (aparecem em negociações), 4 esconderijos (`Hideouts`) com líder, membros, dinheiro, munição e documentos; o loot de mundo é persistido pelo `RegisterWorld`. Mapa: 4 estradas de terra + pátios em `Life/LivingMap.cs`, chamadas no fim do construtor estático do vale.
- **Lei** `Life/LivingLaw.cs`: crimes com contexto (caça no mato e tiroteio já começado não contam), testemunhas por distância/noite/linha de visão, denúncia em 12–25 s, viatura que vem pela estrada fora de vista, procura → abordagem → conversa (multa, explicar, render-se = noite na cela, fugir) → perseguição; só resistir vira `EnemyType.Police` (novo, no fim do enum). Procurado só na sessão. `Shops.TryOpen` recusa quem é procurado ou assaltou a loja (`Answer.Refused`, novo no fim); balcão tem "Assaltar o caixa"; carros estacionados nas cidades têm "Arrombar"; luta clandestina atrás do bar (21h–2h).
- **Parceiro** `Life/LivingPartner.cs`: Wes Hadley no posto de caça do pai (de dia, depois do 1º caso). T segue/espera; some dentro da caminhonete; só atira em quem já está brigando (nunca civis/polícia); não toma dano.
- **Casas** `Life/LivingHomes.cs`: Nº 41 (vale, $900), cabana do guarda ($450), quarto 5 do Motel Pinheiral ($300); cama, baú por casa e mesa para salvar. Sem troca de roupa.
- **Cavalo** `Life/LivingHorse.cs` + `Resources/Fauna/horse.bytes` (Quaternius CC0): comprado do Miller ($250, de graça com 3+ ajudas). E: montar/seguir/ficar; B: desmontar ou assobiar (250 m). Montaria = ganchos `Mounted/MountLift/MountSpeed` no `PlayerController`.
- **Sinuca** `Life/LivingPool.cs`: na mesa do Cervo Negro, física 2D própria, oito-bola simplificado contra o Earl, apostas.
- **Teclas novas**: T (parceiro), B (cavalo). Caderno da xerife ganhou a página 6. Smoke: `Core/SmokeTestLiving.cs` (linhas `TLC_SMOKE living`).

## Realism & Immersion 1.0 (dez/2026)

- **Vozes** (`Audio/Voice.cs`, `Audio/VoiceLife.cs`): clipes em `Resources/Voice/<voz>/<fnv(texto)>.ogg`, manifesto `Resources/Voice/manifest.txt` (L id voz · S falante voz · P paletas · B grupo categoria texto · C quando linha|linha). A chave é o hash FNV-1a (UTF-16) do texto final, então a fala toca venha de onde vier (`UIScreens.ShowLine`, `UIInquiry.Lines`, `UIManager.Thought`, `LC.Say`). Sem clipe a fala fica só em texto, nunca trava.
- **Geração** (`Tools/voice/`): `extract_lines.py` lê os `DialogueLine`/`L(...)`/`Say(...)`/`Thought(...)` literais e as listas de falas dos moradores; `gen_voice.py` sintetiza com Kokoro-82M (ONNX, Apache-2.0, local) e grava Vorbis mono 24 kHz. Elenco: tabela `MAIN` + paletas `cm0-3`/`cf0-2` (civis, por hash do nome — mesma regra em C# `Voice.PresetFor`), `cr0-2` (bandidos), `po0/po1/pof0` (polícia), `harper`, `wes`. Pronúncia de nomes ingleses: tabela `SAY` (só no texto enviado ao sintetizador). Falas novas de ambiente: `Resources/Voice/barks.json`. Rodar de novo só gera o que falta.
- **Lábios**: `HumanAnimator.Lip(level, shape)` (VoiceDirector mede RMS e espectro do AudioSource); maxilar pelo volume, visema (`LipsKiss`, `MouthPullSide`, `UpperLipUp`, `lowerLipDown`) pela banda dominante. Sem áudio continua o movimento aleatório antigo.
- **Terceira pessoa** (`Player/PlayerView.cs`): tecla **X** (V já era corpo a corpo), preferência em `PlayerPrefs view3p`. Corpo `harper` completo sempre presente: em 1ª pessoa só projeta sombra; em 3ª a câmera vai sobre o ombro direito do pivô de inclinação (`head`), recolhida por SphereCast, e o corpo carrega uma cópia estática da arma sacada. Interação mede a distância a partir dos olhos (`PlayerView.EyeOffset`). Dentro de veículo nada muda.
- **Pele**: modelo `Generated/Mat_Skin` (ProjectSetup) = PBR + detalhe `_DETAIL_MULX2` com `fab_skinpores_n`/`fab_skinmottle_d` (procedurais, `Tools/characters/skin_detail.py`), ladrilho 12×; brilho da pele 0.45→0.36, cabelo/sobrancelha limitados a 0.3/0.15.
- **Segunda dublagem (ElevenLabs, em piloto)**: `Tools/voice/gen_eleven.py` + `eleven_cast.json` (vozes, direção, sem credenciais) + `eleven_pilot.json` (30 falas). Chave só por `ELEVENLABS_API_KEY`. Gera em `Tools/voice/eleven_out/` (fora do git), com o mesmo nome de arquivo (`<voz>/<fnv(texto)>.ogg`), ledger `eleven_out/ledger.tsv` e retomada; só entra no jogo com `gen_eleven.py apply`. Nada do Unity muda. Nenhum áudio do ElevenLabs está no jogo ainda.
- **Piloto ElevenLabs (22/12/2026)**: 30 falas em `eleven_v3`, plano Free (só avaliação, sem licença comercial). Elenco em `eleven_cast.json`: Harper = voz "Protagonista" da conta (Voice Design pt-BR); demais = vozes prontas multilíngues. No Free a API recusa Voice Design e vozes da biblioteca (Carla, pt-BR). Transcrição Scribe: ElevenLabs 20/30 falas exatas, erro médio 4,2%; Kokoro 23/30, 4,7%. Custo real: 1 452 créditos para as 30 falas. Geração completa (1 282 clipes, ~75 mil caracteres) só depois da aprovação e com plano pago.
- **Decisão revista (22/12/2026)**: o usuário quer o ElevenLabs como dublagem principal, no plano Free (sem assinatura), usando os créditos mensais por prioridade (Harper → principais → secundários → ambiente); Kokoro fica só como provisório até cada fala ser substituída. Plano de créditos aguardando aprovação; nada do ElevenLabs integrado ainda.
- **Kokoro 1.1 (provisório: revisão de pronúncia e ritmo)**: `gen_voice.py` ganhou 30 grafias de pronúncia (Blackwood, Carter, Parrish, Harold, Hollister, Ellen…), "Sr./Sra." por extenso (eram soletrados), ".45" como "ponto quarenta e cinco", pausas reais entre frases e reticências (`GAP`) e ritmo 0,95× (`--pace`) nas falas com 45+ caracteres; falas curtas (gritos, respostas) ficam inteiras e na velocidade original. `--keys arquivo` regenera só uma lista `voz<TAB>id`. Foram refeitas 598 das 1 282 falas (86 por pronúncia, 512 por ritmo); mesmos ids, manifesto, legendas e lábios.
- **ElevenLabs Free, mês 1 (22/12/2026)**: 95 falas novas do Harper + 30 do piloto = 125 clipes ElevenLabs em `Resources/Voice` (mesmo id do Kokoro). Harper: falas ambientes 25/25, Cap. 1 (StoryContent, CaseContent, MissionManager) 50/50, Cap. 2 23/34; Cap. 3 e eventos ainda Kokoro. Créditos esgotados (a API recusa com `quota_exceeded`; o `/v1/user/subscription` atrasa e mostrava 761). Próxima cota: 03/01/2027. Para continuar: `gen_eleven.py batch --presets harper --workers 2 --reserve 300 --priority StoryContent,CaseContent,MissionManager,Chapter2.cs,Chapter3` e depois `apply` (refaz `docs/TECHNICAL/VOICE_STATUS.md`). Os clipes ficam em `Tools/voice/eleven_out/` (fora do git): guardar essa pasta ou regenerar o que faltar. Ordem: resto do Harper → Ruth, Okafor, Voss, Eli, Hank, Vernon, Crane, Reyes, Wes → secundários → ambiente (outro fornecedor a avaliar).

## Personagens: troca de pipeline em avaliação (22/12/2026)

- O refinamento da base MakeHuman foi **pausado**: a base não passa do aspecto de manequim. O código desse experimento (`Tools/characters/shape.py`, `skin_maps.py`, mudanças em `build_characters.py`/`outfits.py`, `Tools/characters/paused/*.patch`) está no repositório, mas os `.bytes` do jogo **não** foram regerados e o runtime não mudou.
- Avaliação completa, com preços, licenças, desempenho e recomendação: `docs/TECHNICAL/PERSONAGENS_PIPELINE_AVALIACAO.md`.
- Protótipo sem custo com **Microsoft Rocketbox (MIT)**: Harper = `Male_Adult_05`, Ruth = `Female_Adult_09`, morador = `Male_Adult_13`, posados com os clipes TLCA do jogo por `Tools/characters/rb_view.py` (Blender, só revisão). Imagens em `docs/TECHNICAL/img/personagens/`. Os assets Rocketbox não estão no repositório. Para baixá-los: `GIT_LFS_SKIP_SMUDGE=1 git clone --depth 1 --filter=blob:none --no-checkout https://github.com/microsoft/microsoft-rocketbox` e depois `git show HEAD:<caminho>` por arquivo.
- Nada foi comprado nem integrado. A próxima etapa depende da decisão do usuário: integrar o Rocketbox (conversor FBX→TLCC com nomes de ossos MakeHuman + blendshapes de visema) e/ou testar o Character Creator 5 em período gratuito para o elenco principal.

## Elenco Rocketbox — Fase 1 jogável (22/12/2026)

- Aprovado pelo usuário: seis ids trocam de corpo pelo Rocketbox (MIT). Detalhes, mapeamento, onde encontrar cada um e limites: `docs/TECHNICAL/PERSONAGENS_ROCKETBOX_FASE1.md`.
- Runtime: `CharacterModels.NewCast` (PlayerPrefs `tlc_cast_rb`, padrão 1; `-tlcClassicCast`/`-tlcRocketboxCast`) carrega `Resources/Characters/Meshes/rb_<id>.bytes` e cai no original em caso de falha. TLCC v2 = bloco `TLBS` de blendshapes depois das submalhas; v2 não monta o FaceRig. Rosto por `BlendFace` (FaceExpressions.cs).
- Gerar ou refazer: `RB_REPO=<clone Rocketbox> Tools/characters/rb_build_cast.sh [ids]` (lista em `rb_cast.txt`). O clone fica fora do repositório.
- Teste no jogo: `Linux preview` com `cast=true` (`-tlcCastLab`), capturas `cast_*.png` no artefato `linux-cast-shots`. Toda execução do smoke registra `TLC_SMOKE cast ...`.
- Próximo passo, só depois da avaliação do usuário: distribuir os 115 avatares pelo restante do elenco, um id por vez e sempre com fallback.

## Elenco Rocketbox completo, terceira pessoa armada e vozes (22/12/2026)

- **Elenco:** os 75 ids humanos usam Rocketbox, com fallback para o original. Mapeamento em `Tools/characters/rb_cast.txt` e na tabela de `docs/TECHNICAL/PERSONAGENS_ROCKETBOX_FASE1.md`.
- **Terceira pessoa:** o Harper segura a arma com o mesmo sistema dos NPCs (`EnemyGunHold` em modo `external`, com IK nas duas mãos).
  - Em repouso, a arma fica baixa; ao mirar ou depois de um tiro, sobe para o olho ou para o ombro, com recuo e recarga.
  - O clarão do cano, a fumaça e o cartucho saem da arma do corpo (`PlayerView.ThirdMuzzle`). `WeaponHub.Fired` avisa o corpo a cada tiro.
  - A cópia estática da arma da primeira pessoa (`Prop`) foi retirada.
- **Vozes:** só as 125 falas ElevenLabs ficam em `Resources/Voice`. As 1157 falas Kokoro (robóticas) foram movidas para `Tools/voice/kokoro_provisional/` (fora do build, para referência) por `gen_eleven.py apply`.
  - Uma fala sem take aparece só como legenda. As falas ambientes sorteiam apenas entre as que têm áudio.
  - As que faltam serão geradas no ElevenLabs quando os créditos do plano Free renovarem (status em `docs/TECHNICAL/VOICE_STATUS.md`).

## Etapa 1 — polimento e correções (22/12/2026)

- **Sirene** (`Life/LivingLaw.cs`, `SirenTick`): volume 0,2, queda logarítmica (7–220 m), toca só a caminho ou em perseguição, desliga na cena.
- **Seguranças do Voss:** `guard0` = Security_Male_01, `guard1` = Police_Male_04 com a boina escurecida (op `cap=` de `rb_costume.py`); `mercer` = Police_Male_07; `brandt` sem a viseira (op `drop=`).
- **Agachar** (`Characters/Humans.cs`): `crouchWalk` e `crouchDepth` agacham sobre o ciclo de parado e andar, com IK das pernas. `crouched` (clipe de ajoelhar) fica para o cavalo e para a cobertura dos NPCs.
- **Primeira pessoa agachada** (`Player/PlayerView.cs`, `FitFirstPersonBody`): o corpo é posto atrás e abaixo dos olhos pela posição real do pescoço.
- **Terceira pessoa:** offsets de câmera suavizados (andar, mirar, correr, agachar); `FaceMovement` vira o corpo para onde anda ou, mirando, para a câmera, com passo lateral e andar de costas (`locoSign`).
- **Veículo:** a tecla V alterna entre externa distante, externa próxima e dentro (`Vehicle.SetCameraMode` para testes).
- **Carros:** `ExternalWorldDressing.DressProcedural` veste todos os `Car`/`Pickup`/`PoliceCar`. `CarLook` escolhe modelo e pintura (a perua dos Parrish). `Props.CarPose` assenta nas quatro rodas os carros movidos depois de criados (RoadEvents, RuralLife parado, LcMover). Física sem alteração.
- **Lanterna** (`PlayerController.UpdateFlashlight`): o foco fica 0,7 m à frente, na linha da arma (antes iluminava o braço e a arma de perto e estourava em branco); padrão de feixe por cookie; menos intensa a menos de 7 m; na terceira pessoa sai dos olhos do Harper, não da câmera.
- **Carros de reserva** desligados recebiam a carroceria e a descartavam (limites vazios): agora são ligados durante a troca (`ExternalWorldDressing.Shell`).
- **Laboratório** (`cast=true`): capturas 37–43 (agachado 3ª/1ª pessoa, câmeras do veículo), `TLC_SMOKE cast vehicles shelled= old=` (erro se sobrar carro antigo). O log da execução traz miniaturas `TLC_IMG_BEGIN/END` em base64.
- **Etapa 2:** só diagnóstico e proposta, em `docs/TECHNICAL/VISUAL_WORLD_OVERHAUL_ETAPA2.md`. Nada foi comprado.
- **Agachamento ajustado depois do laboratório:** profundidade 0,30 (3ª pessoa) e 0,40 (corpo da 1ª pessoa), pé esquerdo à frente, tronco mais inclinado. O laboratório mostrou o quadril sentado nos calcanhares com 0,44.
- **Status da entrega (commit 7e62a5f):**
  - Passou: laboratório Linux (`cast=true`) do commit 12bbfcf, com erros=0, 75/75 personagens, carros `shelled=74 old=0`, câmeras do veículo e 1ª pessoa agachada sem o corpo na frente; build Unity macOS ARM64 do 7e62a5f (artefato `TheLastCounty-unsigned`).
  - Não verificado em captura: o agachamento final (7e62a5f), a câmera próxima do veículo e a lanterna à noite (as miniaturas do log vieram cortadas), e a sirene (só se ouve no jogo).

## Etapa 2 — Mundo visual e mundo vivo (22/12/2026)

Branch `feature/visual-assets-overhaul`. Orçamento zero: tudo é CC0, CC BY, MIT ou próprio (créditos em `ASSET_CREDITS.md`). Missões, falas, vozes, elenco Rocketbox, formato do save (versão 4) e posições de portas e provas não mudaram.

### Fase A — mundo visual
- **Materiais** (`World/WM.cs`, `Resources/World/Tex`): paredes, telhados, pisos, asfalto, calçada e terreno com PBR do Poly Haven. Gerar de novo: `Tools/world/make_world_textures.py`.
- **Construções** (`BuildingBuilder` em `World/Architecture.cs`): estilos por cidade. Blackwood é tábua envelhecida, Ashford é tijolo comercial, o vale é fazenda. **Interiores** mobiliados pelos modelos `Resources/PH`.
- **Árvores de folha larga** (`World/Vegetation.cs`, `Tools/vegetation/make_trees.py`): carvalho, bordo e bétula com três níveis de detalhe.
- **Luz**: noite menos fechada, lâmpadas e janelas quentes.

### Lanterna
- `Player/PlayerController.cs`: duas luzes. `flashlight` é o facho (38°, alcance 140 m) e `flashSpill` é a luz larga que clareia o chão perto. A potência acompanha a distância do que está na mira (`FlashNeed`). Não usar cookie: ele apagava a luz larga.
- `Player/FlashBeam.cs` + `Resources/Shaders/TLC_Glow.shader`: feixe visível da ponta da lanterna até o ponto da mira.

### Lago
- A "Trilha do Caçador" cruzava o lago sobre um aterro que enterrava o píer e a nota dele. Agora contorna a margem leste, e nenhuma estrada levanta o terreno dentro da bacia (`WorldMap.RoadSurface`). Árvores não nascem na água (`Vegetation.InWater`).

### Rio e riachos
- A superfície da água do Rio Ash (`World/AshfordWorld.cs`) e dos riachos do vale (`World/RuralRegion.cs`) estava com as faces viradas para o fundo, invisível de cima. Agora é virada para cima, com UV em metros como o lago.

### Fase B — cavalo
- `Life/HorseMotion.cs` move o "Bay Horse" (vinish.dev, CC BY 4.0): uma fase contínua para passo, trote, galope e disparada, cascos no chão por IK, inclinação nas curvas, sela e rédeas próprias. O Quaternius antigo (`horse.bytes`) é só reserva. Preço, posse, assobio e save iguais.

### Fase C — mundo vivo
- **Pesca** (`Life/Fishing.cs`, `Life/FishingRod.cs`): pesqueiros no lago, lagoa, rio e riachos; seis espécies com horário e isca; lançar, esperar, fisgar e brigar. A vara é vendida nos mercados, que também compram o peixe.
- **Fazendas** (`Life/FarmLife.cs`): vacas nos pastos Miller e Dawson; galinhas e galo em quatro terreiros (milho atrai, ovos uma vez por dia); corvos que levantam voo com passos ou tiros. Matar animal de fazenda custa reputação. Nada vai para o save.
- **Atividades** (`Life/WorkMotion.cs`, `Life/Activities.cs`): ferramentas na mão com IK (`HumanAnimator.holdR/holdL`) e cenas diárias com horário. Só existem a menos de 85 m, no máximo 12 pessoas, e somem com missão por perto. Moradores com rotina ganham gesto de trabalho ou de cliente sem mudar a rotina.
- **Ocorrências de rua** (`StreetIncidents` em `Life/Activities.cs`): discussão, furto com perseguição, mal-estar, carteira perdida, vaca na rua, homem mexendo em carro. Uma por vez, com minutos de intervalo, só depois da primeira missão.
- **Estrada** (`World/RoadEvents.cs`): vaca na pista, pneu furado, discussão, carga caída, abordagem policial. Os tipos novos ficam **no fim** do enum.
- **Itens novos** (`Player/Needs.cs`): peixes, vara, iscas e ovo. Os ids vão para o save: não renomear.

### Laboratório
- `Core/SmokeTestWorld.cs`, com `Linux preview` e `world=true`: capturas `mundo_01…87` e linhas `TLC_SMOKE world`. `parts` roda só alguns blocos (blackwood, ashford, campo, interiores, lanterna, cavalo, pesca, fazenda, atividades, ocorrencias).
- `HumanAnimator.LabLive` faz as pessoas se mexerem mesmo sem câmera. Fora do laboratório fica desligado.

### Teste da campanha
- `Linux preview` sem opções joga a história inteira e leva até umas 3 h no renderizador por software. Agora reprova quando há erro ou quando o tempo acaba (antes ficava verde).
- Na rodada #81 (commit b471a33) a história chegou ao fim. Os 5 erros da Irene eram do limite de tempo do teste (600 s reais).
- A viagem até Ashford parava em x≈737 (também antes da Etapa 2): defeito do jogo. Uma carreta esperando no fim leste da rota ficava a 36° com a traseira na faixa da direita. Agora ela encosta paralela (`RuralLife.BuildLoop`); laboratório: `parts=estrada`.
- `idle2` anda cerca de 1 m e gira: `HumanAnimator.steady`/`stayPut` trocam para `idle` em quem trabalha ou conversa.

### Build do Mac
- `build-macos.yml` entrega o app assinado (ad-hoc, `rcodesign`) no artefato **TheLastCounty-Mac-ARM64**, feito inteiro no Ubuntu. O teste num Mac do GitHub só roda com `testar_no_mac=true`. Em `feature/*` não há Release.
- Primeira compilação com shaders novos leva cerca de uma hora; com cache, uns 6 minutos.

## Auditoria de dublagem antes do Living County 3.0 (23/12/2026)

- Resultado em `docs/TECHNICAL/VOICE_AUDIT_LC3.md`, fala por fala em `VOICE_AUDIT_LC3.tsv`, gerados por `Tools/voice/audit_lines.py` (não chama a API). Nenhum crédito gasto.
- O inventário antigo (1.282 clipes) não via 509 falas. Pendentes reais: 1.666 clipes, 105.950 caracteres; 89.494 com 2 vozes por fala genérica.
- As vozes Default do ElevenLabs expiram em 31/12/2026: o elenco secundário precisa de vozes da biblioteca brasileira ou do Voice Design. A do Harper é própria e continua.
- Nada de assinar plano nem gerar áudio até o usuário decidir.

## Correções depois da build #95 (23/12/2026)

- **Entrega:** `d060ddb`. Campanha completa #96 com errors=0; app no artefato `TheLastCounty-Mac-ARM64` da execução 51375973081. Falta o retorno do usuário no Mac dele (FPS, volume dos corvos, sensação do trânsito).
- **Carros no ar:** a carroceria do pacote era medida com o carro já inclinado, e a caixa inclinada a erguia do chão. `ExternalWorldDressing.Shell` encaixa com o carro nivelado. `WheelsLab` (em `parts=assaltos`) mede as rodas de todos os carros; fica uma picape 0,21 m dentro da terra em (-318, 2).
- **Trânsito:** `Traffic` só sai para ultrapassar quando o corpo inteiro cabe até voltar à faixa, e quem encontra alguém de frente dá ré até a própria faixa. O laboratório reprova carro que anda menos de 150 m.
- **Fuga:** `LcMover.hurry` força a passagem depois de 1 s; `VergeCar` aponta o carro para onde a estrada continua.
- **Fotos de laboratório sem prédios:** `RegionStreamer` usa `Camera.main`. Sem câmera principal perto, Ashford fica escondida; no jogo isso não acontece.
- **Desenho (chamadas por quadro, #86 → #89):** rua de Ashford 6.845 → 4.649; lanchonete 15.260 → 4.986; rua de Blackwood 11.224 → 3.505; vale 6.999 → 1.683. O FPS real só se mede no Mac.

## Dublagem definitiva e trailer de abertura (23/12/2026)
- **Conta:** plano Starter do ElevenLabs (licença comercial), 30.000 créditos. Custo medido no `eleven_v3`: 0,4 crédito por caractere. Nenhuma recarga foi comprada; quem compra é o usuário.
- **Ferramenta:** `Tools/voice/dub.py` (`plan`, `record`, `apply`) substitui o `gen_eleven.py`. O plano fica em `dub_plan.tsv`, o elenco em `eleven_cast.json` e o registro do que foi gravado e custou em `dub_ledger.tsv`. `record` só grava o que falta e para no limite de `--budget`. **Os áudios saem em `eleven_out/` (fora do git): rode `apply` e faça commit antes de a sessão acabar.**
- **Blocos:** 1 Harper (gravado); 2 principais e Ruth, 3 campanha, 4 combate (elenco aprovado pelo usuário em 23/12, Ruth 01 e Voss 03); 5 comércio e eventos e 6 moradores e rua dependem da recarga de US$ 5.
- **Jogo (`Audio/Voice.cs`):** uma fala pode ter várias vozes no manifesto. Quem tem voz própria só fala com ela; figurantes usam outra voz de rua do mesmo sexo quando falta a sua. `Voice.Fits`/`Voice.Pick` escolhem falas que combinam com a pessoa.
- **Trailer de lançamento (90 s, 2.39:1):** filmado por `parts=trailer_rostos`, `trailer_noite`, `trailer_ashford` e `trailer_campo` (rodam em paralelo; acrescente `,prova` para só conferir enquadramentos). `parts=montar:run1,run2,...` junta as cenas dessas execuções, monta com `Tools/trailer` (`roteiro.py` = cortes no compasso, `som.py` = som, `montar.py` = imagem) e faz commit de `Assets/StreamingAssets/Trailer/abertura.mp4`. As cenas leves saem no log (`TLC_VID_BEGIN/END`) para editar com `montar.py --previa`.
- **Antes de vender na Steam:** trocar a F-150 (CC BY-NC-SA), zerar a coluna "antigo" de `VOICE_STATUS.md` e declarar o uso de IA.

## Versão 1.0, candidata (24/12/2026)
- **Documentos:** `V1_AUDITORIA.md` (como estava) e `V1_RELATORIO.md` (o que mudou, medidas, pendências).
- **Navegação:** `WorldBuilder.BuildNavMesh` tira os telhados da malha. Homens de missão ao ar livre passam por `EnemyBase.Outdoors`, que os empurra para fora de qualquer construção; quem nasce dentro de casa de propósito usa `GroundSpot`.
- **Sombras:** a oclusão usa padrão fixo e o sol anda em passos. Não volte ao ruído por quadro: é ele que faz a imagem tremer.
- **Laboratórios da CI (`linux-preview.yml`, `world=true`, `parts=`):** `casas`, `cabana`, `menu`, `trabalhos`, `assaltos`, `interiores`, `desempenho` (cerca de 50 min). Sem `parts`, joga a campanha inteira.
- **Builds:** `build-macos.yml` faz o Mac; com `plataforma=windows`, o Windows 64 bits. O número da candidata fica em `GameManager.Release`.
- **Vozes:** 455 textos sem áudio. Nada é gravado sem o usuário autorizar créditos.

## Combate realista, candidata 2 (26/12/2026)
- **Pistola:** modelo próprio em `Tools/weapons/m45/` (peças separadas; `_l` é a versão leve dos inimigos). As mãos continuam por IK em `FpsArms`. As molas do recuo andam em passos de 8 ms: com quadros longos a arma saía da tela.
- **Sons:** `Tools/audio/shots.py` monta estalo, corpo, eco e distância com gravações CC0. Foram medidos, não ouvidos.
- **Inimigos (`EnemyBase`, `EnemyTactics`):** rajadas curtas, abrigo já nos capítulos 1 e 2, reação por parte do corpo, no máximo uma escopeta por bando (`GroupGun`). `Plant` baixa o homem até o piso real, porque a malha de navegação passa até 20 cm acima de lajes.
- **Queda:** `Ragdoll` usa física por no máximo 4,5 s e depois congela. A arma vira `DroppedGun`, sem brilho, e guarda a munição.
- **Marcas de bala:** `FX.OnSurface` procura a malha de verdade nos objetos cujo colisor é só uma caixa.
- **Modelos Poly Haven:** o conversor antigo abria as costuras ao reduzir polígonos. `Tools/polyhaven/convert.py` agora usa o Blender (`bpy`); 74 objetos refeitos. `PH_ONLY="nome nome"` refaz só alguns.
- **Laboratórios:** `world=true` com `parts=combate` (cerca de 20 min) e `enemies=true`. A mira se mede no fim do quadro, depois do `LateUpdate`.
- **Vozes (26/12):** Dorothy completa e 3 pensamentos do Harper gravados (511 créditos). Saldo real lido na API: 351. O contador da conta demora alguns segundos para atualizar.

## Celeiro da Fazenda Hale (27/12/2026)
- **Marcador que fugia:** `RoadGuide` dizia que tudo ao sul de z -200 era vale, e o celeiro fica em z -214. Agora `RoadGuide.Side` divide as cidades pelas obras da Rota 9 e só considera vale a estrada do vale e o que fica ao sul de `CoreMinZ`. O mesmo erro atingia o sul de Ashford (Hollow Creek).
- **Etapa que travava:** a área de examinar a carga era menor que a pilha de caixas. Ficou do tamanho da pilha, e quem está dentro de uma área `ExamineSpot` também a encontra. Falar com o Caleb primeiro conclui a etapa, e um save parado nela se solta ao carregar.
- **Laboratório:** `world=true` com `parts=celeiro`. Inclui a conferência de alcance de todos os `ExamineSpot`.

Resultado do laboratório (execução 52123957353, partes `celeiro,trabalhos`): 0 erros; guia com 8.480 pontos conferidos e nenhum desvio; caixas respondem em 10 de 10 tentativas; save travado se solta; 55 pontos de exame do jogo alcançáveis, nenhum inacessível. A partir daqui o menu mostra "Versão 1.0, candidata 3".
