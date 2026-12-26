# THE LAST COUNTY — créditos dos assets externos

Cópia de trabalho em `Assets/Game/Art/External/`. Os originais continuam em `~/Downloads`.

Nada daqui substitui Ruth, Hank, Caleb, a xerife nem o bartender. A pistola, o rifle e a escopeta de primeira pessoa passam a usar os modelos novos quando o Unity Editor encontra os arquivos. Harlan Briggs e Colby Vess continuam extras. O Bud Carter troca só o corpo, pelo Handyman ver. 4, e o Joe Whitaker pelo Handyman ver. 5; os dois guardam o mesmo diálogo e o mesmo caminho. A caminhonete dirigível usa a Ford F-150 no Editor; colisores, combustível, entrada e o save não mudam. Os carros de bloco em Blackwood, no Petro 9 e no pátio da fazenda passam a usar o pacote genérico. A delegacia, a fazenda Hale e as casas continuam as do jogo; os GLB de construção ficam na galeria. Ashford, o caminhão do bosque, o carro do Parrish e os quatro carros já estacionados na rua principal ficam onde estão. A cena `Assets/TheLastCounty/Scenes/VisualAssetDemo.unity` continua só para a rua de teste. A avaliação dos modelos está em `Assets/TheLastCounty/Scenes/VisualAssetGallery.unity`, com fotos em `Logs/visual-gallery/`. A primeira integração no condado (quatro carros estacionados e um trecho de pinheiros em Blackwood) está em `Logs/visual-world/`.

**Não enviar estes arquivos ao GitHub público sem revisar a licença.** A EULA da Asset Store e o sampler da Akuyzer permitem o uso dentro do jogo, e proíbem redistribuir os arquivos brutos. O repositório `fps-blackwoord` é público.

Texturas acima de 2048 px foram reduzidas só nesta cópia. Downloads não foi alterado.

## Importados nesta etapa

| Asset | Categoria | Formato | Autor | Licença | Atribuição |
| --- | --- | --- | --- | --- | --- |
| Bubba The Handyman (só URP; HDRP ficou de fora) | Personagem | FBX, prefabs, animações idle/walk/run | Paul N. | Unity Asset Store EULA, Extension Asset, gratuito | [Bubba The Handyman](https://assetstore.unity.com/packages/3d/characters/humanoids/humans/bubba-the-handyman-388822) |
| Modern Female Character B (`civilian_girl`) | Personagem | FBX, prefab, texturas PBR. Sem animações. Materiais originais são Built-in; a cena converte para URP/Lit | Asset Store, pacote `femalecivilian` (Unity 2021.3.28) | Unity Asset Store EULA, Extension Asset, gratuito | [Modern Female Character B](https://assetstore.unity.com/packages/3d/characters/humanoids/humans/modern-female-character-b-283633) |
| Free Scavenger | Personagem | FBX, prefab, controller, uma animação de caminhada | Paul N. | Unity Asset Store EULA, Extension Asset, gratuito | [Free Scavenger](https://assetstore.unity.com/packages/3d/characters/humanoids/humans/free-scavenger-261065) |
| Rigged Characters Sampler: outdoor man, rugged man, police officer | Personagem | FBX com textura embutida. Rig Mixamo, sem clipes | Akuyzer (gerados no Tripo3D, depois rigados) | Uso pessoal e comercial. Proibida a revenda ou redistribuição dos arquivos brutos | O FBX entra no Unity como esfera cinza. Ficou no disco e **fora da galeria**. Ver `Characters/RiggedSampler/README.txt` |
| Abandoned House | Construção | GLB com PBR 1024 embutido (64 578 tris). OBJ, blend e texturas 2048 não foram copiados | Autor do pacote CC0 em Downloads | CC0 1.0 | Importado. Fora da rua: a casca de teste ficou branca e aberta. Crédito apreciado, não obrigatório. `Buildings/AbandonedHouse/LICENSE.txt` |
| Farmhouse (low poly) | Construção | GLB, 2 479 tris | Raphael Escamilla (Sketchfab / Raffey) | CC-BY 4.0 | Importado. Fora da fazenda Hale: a casca de teste ficou fina e sem textura. [modelo](https://sketchfab.com/3d-models/farmhouse--low-poly-442eb96d05a24a3eb3325da990147264) |
| Police Station | Construção | GLB, 9 242 tris, LOD0 | VertexForge (Sketchfab) | CC-BY 4.0 | Importado. Fora da delegacia: a casca de teste ficou um painel e a sala apareceu vazada. [modelo](https://sketchfab.com/3d-models/police-station-4dfba1abaff74c38a016396a92e6a195) |
| Vegetation Set Pine | Vegetação | GLB, 9 107 tris, vários pinheiros no mesmo arquivo | Falk Lochmann (Sketchfab) | CC-BY 4.0 | [modelo](https://sketchfab.com/3d-models/vegetation-set-pine-8b5c6203c4f64281a789e55546db64fc) |
| Coniferous Forest Assets Pack | Vegetação | GLB, 58 390 tris | Dari (Sketchfab) | CC-BY 4.0 | [modelo](https://sketchfab.com/3d-models/coniferous-forest-assets-pack-240ce9cf0ad3474f809a59f9446e63cd) |
| WRAD ARMS | Braços em primeira pessoa, não é uma arma | FBX + dois albedos. Blend, OBJ e GLB não foram copiados | wriks | CC0 1.0 | “WRAD ARMS” by wriks — https://wriks.itch.io/wrad-arms |
| Generic passenger car pack | Veículo | FBX com 10 carrocerias e rodas. A picape procedural do jogo não faz parte deste pacote | Comrade1280 | CC-BY 4.0. Uso comercial com atribuição | [modelo](https://sketchfab.com/3d-models/generic-passenger-car-pack-20f9af9b8a404d5cb022ac6fe87f21f5). O download local não tinha todos os nomes de cor do FBX; a galeria usa a cor que estava no disco (sedan e hatch amarelos, SUV preto, wagon azul, e o restante conforme o arquivo). Ver `Vehicles/GenericPassengerCars/CREDITS.txt` |
| 2024 Ford F-150 Raptor R | Veículo | FBX + texturas. Cerca de 235 mil vértices na página | Ddiaz Design | CC BY-NC-SA 4.0. A página diz que o modelo parte de um 3D de Racing Master | [modelo](https://sketchfab.com/3d-models/2024-ford-f-150-raptor-r-91aedf1119724f3396dcfe87686545c1). É a caminhonete do jogador no Editor. A física antiga permanece. Uso não comercial, com atribuição a Ddiaz Design. Ver `Vehicles/FordF150RaptorR/CREDITS.txt` |
| Gas station | Construção | FBX + texturas | Autor não assinado no arquivo | CC0, carimbo dentro do FBX | Importado. Não substitui o Posto Petro 9. Ver `Buildings/GasStation/CREDITS.txt` |
| Double Barrel Shotgun | Arma | FBX + PBR. O nome `DoubleBarrelShotgun_00.fbx` é o do pacote | ExodeCode | CC BY 4.0 | [itch](https://exode.itch.io/double-barrel-shotgun). É a escopeta em primeira pessoa. O FBX é uma malha só, então os canos não abrem; a recarga do jogo (cartucho por cartucho, 6 tiros) permanece. Ver `Weapons/DoubleBarrelShotgun/CREDITS.txt` |

O GLB entra pelo pacote gratuito `com.unity.cloud.gltfast` 6.22.0.

FPS Guns 4K Pistol 2 e Rifle 1 (Heart State Games) podem ser usados num jogo e não podem ser redistribuídos. A cópia de trabalho fica em `Assets/Game/Art/LocalOnly/`, fora do Git. Texturas limitadas a 2048. Os originais em Downloads não foram alterados. [Pistol 2](https://sketchfab.com/3d-models/fps-guns-4k-pistol-2-965653145c6b47698414afa6123cf000).

As mãos de primeira pessoa continuam sendo as de Harper, porque o WRAD Arms é uma malha estática sem osso de dedo e não consegue pôr o indicador no gatilho.

## Identificados e não importados

Licença ausente no arquivo, ou uso comercial não confirmado. Não entram no jogo até isso estar claro.

| Asset | Categoria | Formato observado | Motivo |
| --- | --- | --- | --- |
| Weapons Pack Lowpoly Pro | Arma | FBX. `LICENSE.txt` vazio | A página do Sketchfab não publica licença Creative Commons. Não importado. [página](https://sketchfab.com/3d-models/weapons-pack-lowpoly-pro-094a428a5dc54bb1a7a06eabae6b7f87) |
| SM_Flashlight.fbx | Prop | FBX | Sem licença no download |
| Aria Blake | Personagem | FBX único, ~85 MB | Sem licença no download |
| butcher, carpenter, plague doctor, priest | Personagem | GLB sem pele/rig no JSON | Sem licença. Peste e padre também fogem do condado rural |
| modular kit city builder | Construção | FBX + blend | Sem licença. O blend não importa sem Blender |
| saloon_interior_mid | Interior | 57 FBX LOD2, ~206 MB | O FBX não traz licença. O caminho interno é um processo `qpic`, sem autor nem CC. Não importado |
| oak-pine forest grounds vol. 20 teaser | Vegetação | FBX “teaser” | Pacote de amostra, sem licença de uso no jogo |
| pine-tree (`Tree.fbx`) | Vegetação | FBX do Blender 2.83 | Sem licença |
| confederate officer slouch hat | Prop | FBX toon | Sem licença e fora da direção visual |
| pasta `police-station` (zip aninhado) | Construção | Zip | Não usada. A delegacia CC-BY é o GLB separado |

Fora por custo de malha, mesmo com CC-BY 4.0:

| Asset | Tris | Motivo |
| --- | --- | --- |
| Burned Pine Stump (kj3987) | 92 329 | Um toco com essa malha não cabe no orçamento de vegetação do M1 |
| Pine forest, hill, oil pipeline and rill (Metazeon) | 374 283 | Cena inteira numa malha só. A continuidade já descartou árvores nesse peso |

CC0, mas não usados nesta etapa porque o estilo low poly fantasia não aproxima o jogo de GTA V / RDR2:

- Modular Character Outfits — Fantasy, Quaternius
- Universal Base Characters, Quaternius

“Free Nomad” não apareceu em Downloads. O personagem rural mais próximo é o Free Scavenger.

## O que o jogo já usava

A pistola inicial (uma .45 no desenho clássico de 1911) foi modelada e texturizada para este jogo: `Tools/weapons/m45/`, sem material de terceiros e com marcas fictícias. O rifle Poly Haven (CC0) continua em uso e a pistola Poly Haven ficou no disco como comparação. No jogo, a primeira pessoa usa os modelos novos quando a cópia local está presente. Os corpos MakeHuman do elenco principal não mudam. Créditos antigos: `Assets/TheLastCounty/Resources/PH/CREDITS.md`.

## Áudio gravado (tiros, recargas, impactos, vozes humanas)

Os 107 arquivos estão em `Assets/TheLastCounty/Resources/Audio/` (OGG). A lista arquivo por arquivo, com o original e o trecho, está em `docs/TECHNICAL/AUDIO_SOURCES.md`. Todos vêm de páginas do OpenGameArt marcadas como CC0 1.0, onde o crédito é opcional. Os originais ficaram fora do repositório. Se faltar algum arquivo, o jogo volta ao som sintetizado. Os sons de animais, da criatura e dos possuídos não mudaram.

| Pacote | Autor (página) | Licença | Uso no jogo |
| --- | --- | --- | --- |
| [The Free Firearm Sound Library](https://opengameart.org/content/the-free-firearm-sound-library) | bart (envio). Gravação de um projeto universitário de 2013 | CC0 1.0 na página. O zip não traz arquivo de licença | Tiros, pelas pastas do pacote: `1911` (pistola .45), `1917`, `Tikka` e `Arisaka` (rifle de ferrolho), `Nova` e `CD` (escopeta), mais `Bersa` e `Smith & Wesson 642` como variações da pistola. Misturados por `Tools/audio/shots.py` em camadas: estalo, corpo, eco do lugar e distância |
| [Handgun Reload Sound Effect](https://opengameart.org/content/handgun-reload-sound-effect) | zer0_sol | CC0 1.0 | Carregador entrando, ferrolho da pistola |
| [Gun Reload Sound Effects](https://opengameart.org/content/gun-reload-sound-effects) | BMacZero | CC0 1.0 | Carregador saindo e entrando |
| [2 Gun Reloads](https://opengameart.org/content/2-gun-reloads) | StarNinjas | CC0 1.0 | Carregador entrando, ferrolho |
| [Gun reload sounds](https://opengameart.org/content/gun-reload-sounds) | SpringySpringo | CC0 1.0 | Cartucho de rifle entrando |
| [Shotgun Reload Sound effects](https://opengameart.org/content/shotgun-reload-sound-effects) | zer0_sol | CC0 1.0 | Cartucho de escopeta entrando |
| [Metal Impact Sounds](https://opengameart.org/content/metal-impact-sounds) | BMacZero | CC0 1.0 | Impacto em metal (somado aos sintetizados) |
| [15 vocal male strain/hurt/pain/jump sounds](https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds) | qubodup | CC0 1.0 (a página diz “CC0 a partir de 2024-08-30”) | Dor de homem (inimigos humanos) |
| [Pain sounds by EmoPreben](https://opengameart.org/content/pain-sounds-by-emopreben) | EmoPreben | CC0 1.0 | Dor de homem |
| [grunts of male death and pain](https://opengameart.org/content/grunts-male-death-and-pain) | thebardofblasphemy | CC0 1.0 | Dor curta e morte de homem |

Recusados ou deixados de lado:

- “Gunshot Sounds” (Tabasco): a página do OpenGameArt diz CC0, mas o `creativecommons.txt` dentro do zip diz “Copyright (c) 2009 Vincent Sevedge … CC BY 3.0”. Com as duas informações em conflito, o pacote ficou fora.
- Kenney (kenney.nl): o site devolve HTTP 403 para downloads automáticos. Nada foi contornado. Os pacotes de áudio da Kenney são CC0 e podem ser baixados à mão, se você quiser comparar.
- Freesound: precisa de login. Não usado.
- Zunido de bala passando perto: sintetizado no projeto (`Tools/audio/shots.py`).
- Ricochete, ferrolho do rifle do inimigo e fechamento da escopeta: não achei gravação CC0 boa. Continuam sintetizados.

## Cenário CC0 do condado

30 modelos (Poly Haven e OpenGameArt, todos CC0 1.0) em `Assets/Game/Art/Candidates/`. Desde a Etapa 7, 22 deles estão no mapa e no build. As 9 pessoas Mint de `Assets/Game/Art/Incoming/Characters/` (CC0 1.0) ficaram no disco, mas saíram do mapa na Etapa 8: eram figuras paradas, sem rig. No lugar delas entraram os moradores animados descritos abaixo. A tabela com autor, URL, triângulos e tamanho está em `Assets/Game/Art/Candidates/CREDITS.md`. A triagem completa, com os recusados e o motivo de cada um, está em `docs/TECHNICAL/CANDIDATOS_CENARIO.md`.

## Etapa 8: moradores animados, tráfego e armas

| O quê | Origem | Licença | Observação |
|---|---|---|---|
| 9 moradores de Ashford (`ash_farmer`, `ash_farmwife`, `ash_butcher`, `ash_carpenter`, `ash_guard`, `ash_guardf`, `ash_clerk`, `ash_traveler`, `ash_postman`) | Corpos [MakeHuman](https://github.com/makehumancommunity/makehuman) (assets CC0 1.0), roupas e cabelos do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, os assets de sistema do MakeHuman, CC0 1.0), animações do [CMU Motion Capture Database](http://mocap.cs.cmu.edu/) já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU: "free for all uses") | Gerados pelo pipeline do próprio jogo (`Tools/characters/build_characters.py` + `outfits.py`). Mesmo esqueleto e mesmos clipes (parado, andar, correr, conversar) do elenco. O pipeline foi validado reproduzindo `ash_m0` byte a byte |
| Carros do tráfego de Ashford | Mesmo Generic passenger car pack (Comrade1280) já creditado acima | CC-BY 4.0 | Agora também nos carros que circulam, não só nos estacionados. Só a aparência muda: rotas, colisores e movimento continuam os do carro procedural |
| Perua branca dos Parrish e demais carros do condado | Mesmo Generic passenger car pack (Comrade1280) | CC-BY 4.0 | `textures/WagonWhite.png` é uma derivação: a pintura `WagonGrey.png` recolorida de branco para a perua da história. Desde a Etapa 1 todo carro estacionado do condado (Ashford, vale, estrada, esconderijos, viatura) usa as carrocerias do pacote |
| Pistola de serviço e rifle de ferrolho 7.62, texturas 2K | [Poly Haven](https://polyhaven.com/a/service_pistol) e [Poly Haven](https://polyhaven.com/a/bolt_action_rifle_7_62), Project Lighthouse | CC0 1.0 | Mesmo modelo e mesma malha; só as texturas subiram de 1K para 2K (cor e normal 2048, máscara 1024) |

### Atenção: licenças de arquivos já no repositório público

Estes arquivos foram importados antes da Etapa 8 e estão no git, que é público:

- Bubba The Handyman, Free Scavenger e Modern Female Character B: Unity Asset Store EULA. A EULA permite usar no jogo, mas não redistribuir os arquivos-fonte num repositório aberto.
- Rigged Characters Sampler (outdoor man, rugged man, police officer): o README proíbe "resell or redistribute the raw model files".

Nada foi apagado. A decisão é do dono do projeto: tornar o repositório privado, mover esses pacotes para `LocalOnly` (fora do git) ou mantê-los assumindo o risco.

## Fase 3 (M1): Vila da Encruzilhada

| O quê | Origem | Licença | Observação |
|---|---|---|---|
| Irene Haskell, cozinheira da Lanchonete Encruzilhada (`vale_cook`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `martha` já do jogo), roupa `female_casualsuit01`, sapato `shoes05`, cabelo `ponytail01`, sobrancelha `eyebrow006` e pele `middleage_asian_female` do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerada pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada `vale_cook` em `outfits.py`), validado no M0. Nenhum asset do NPC Casual Set 00 foi usado |

## Fase 3: Condado Vivo

| O quê | Origem | Licença | Observação |
|---|---|---|---|
| Joyce Mabry, cozinheira da Lanchonete Rota 9 (`ash_cook`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `ruth`, roupa `female_casualsuit01`, sapato `shoes05`, cabelo `ponytail01`, pele `middleage_african_female`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Wes Corbin, cozinheiro da noite da Lanchonete Rota 9 (`ash_cook2`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `thug0`, roupa `male_casualsuit01`, sapato `shoes01`, cabelo `short02`, pele `young_caucasian_male`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Morador de Ashford (`ash_m3`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `gunner`, roupa `male_casualsuit02`, sapato `shoes01`, cabelo `short04`, pele `middleage_caucasian_male`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Morador de Ashford (`ash_m4`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `thug1`, roupa `male_casualsuit06`, sapato `shoes03`, cabelo `short01`, pele `middleage_african_male`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Moradora de Ashford (`ash_f3`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `poss2`, roupa `female_casualsuit02`, sapato `shoes05`, cabelo `long01`, pele `young_caucasian_female`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Moradora de Ashford (`ash_f4`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `nora`, roupa `female_elegantsuit01`, sapato `shoes03`, cabelo `bob02`, pele `old_caucasian_female`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Dutch Kessler, mecânico da Oficina do Dutch (`vale_mechanic`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `walter`, roupa `male_worksuit01`, sapato `shoes02`, cabelo `short02`, pele `old_caucasian_male`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Roscoe Pratt, caixa do Posto Cedro (`vale_clerk`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `pruitt`, roupa `male_casualsuit04`, sapato `shoes03`, cabelo `short01`, pele `middleage_african_male`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Gil Navarro, caixa do Posto Cedro (`vale_clerk2`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `poss1`, roupa `male_casualsuit06`, sapato `shoes06`, cabelo `short03`, pele `young_asian_male`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |
| Nell Carver, Mercadinho Cedro (`vale_grocer`) | Corpo [MakeHuman](https://github.com/makehumancommunity/makehuman) (base `abernathy`, roupa `female_casualsuit02`, sapato `shoes03`, cabelo `bob01`, pele `old_caucasian_female`) do espelho [HumanGenWeb](https://github.com/NastyFFM/HumanGenWeb) (`data/`, assets de sistema do MakeHuman), animações CMU já usadas pelo jogo | CC0 1.0 (MakeHuman), uso livre (CMU) | Gerado pelo pipeline do jogo (`Tools/characters/build_characters.py`, entrada em `outfits.py`). Nenhum asset do NPC Casual Set 00 foi usado |

## Mundo Livre 1.0: fauna

| O quê | Origem | Licença | Observação |
|---|---|---|---|
| Cervo (corça): malha, texturas `doe-body.png`/`doe-head.png` e animações idle, run e die (`Resources/Fauna/deer.bytes`, `deer_doe-*.png`) | "Deer Female", de Čestmír Dammer (cdmir, projeto kelgar.org), [OpenGameArt](https://opengameart.org/content/deer-female), arquivo `deer-female-FBX.7z` | CC0 1.0 (License.txt do pacote: "License: CC0 Public Domain") | Convertido pelo exportador do projeto (`Tools/fauna/export_animal.py`, Blender 4.0). Os clipes walk, graze e alert foram sintetizados pelo exportador sobre o esqueleto original |
| Lobo: malha e textura de cor (`Resources/Fauna/wolf.bytes`, `wolf_dog2color.png`) | "3D wolf", de newdlc, [OpenGameArt](https://opengameart.org/content/3d-wolf), arquivo `3dwolf_FBX.zip` (`dog2.FBX`, `dog2Color.png`) | CC0 1.0 (indicada na página do asset) | O pacote não traz animações: idle, walk, run (trote), attack, die e sniff foram sintetizados pelo exportador do projeto. Mapas normal/rugosidade/especular não foram usados |
| Cavalo (égua "Canela"): malha e animações idle, walk, trot, run e die (`Resources/Fauna/horse.bytes`) | "Lowpoly Animated Farm Animal Pack", de Quaternius, [OpenGameArt](https://opengameart.org/content/lowpoly-animated-farm-animal-pack), arquivo `Farm Animals by @Quaternius.zip` (`Horse.fbx`) | CC0 1.0 (indicada na página do asset) | Convertido pelo exportador do projeto (`Tools/fauna/export_animal.py`, configuração `horse`, Blender 4.0); cores sólidas do próprio modelo (sem textura). Sons do cavalo (cascos, relincho) sintetizados pelo jogo. **Desde a Etapa 2 é só reserva**: a Canela do jogo usa o "Bay Horse" (abaixo) |
| Sons dos animais | Sintetizados pelo jogo (`SoundBank`: uivo, rosnado, latido; `FaunaDirector.MakeSnort`: bufo do cervo) | Próprios | Nenhum arquivo de áudio de terceiros |

## Realism & Immersion 1.0: vozes e pele

| Asset | Uso | Autor / origem | Licença | Observação |
| --- | --- | --- | --- | --- |
| Kokoro-82M (`kokoro-v1.0.onnx`, `voices-v1.0.bin`) — **fora do jogo** | Usado em versões antigas; nenhuma fala da 1.0 vem dele (todas são ElevenLabs, abaixo) | hexgrad (modelo); conversão ONNX por thewh1teagle, [kokoro-onnx releases](https://github.com/thewh1teagle/kokoro-onnx/releases/tag/model-files-v1.0) | Apache-2.0 (modelo e vozes); kokoro-onnx: MIT | Usado só na geração, fora do jogo. O modelo **não** vai no build nem no repositório. As vozes do jogo são misturas das vozes sintéticas do próprio Kokoro (pm_alex, pm_santa, pf_dora, em_alex, em_santa, ef_dora, im_nicola, if_sara), com tom ajustado; nenhuma imita pessoa real |
| espeak-ng (via `espeakng-loader`) | Fonemização pt-BR durante a geração | projeto espeak-ng | GPL-3.0 | Ferramenta de geração; nenhum código ou dado dele vai no jogo. Os áudios gerados não herdam a licença |
| ffmpeg (rubberband, libvorbis) | Ajuste de tom, compressão leve, limitador e codificação Vorbis | FFmpeg / Rubber Band / Xiph | LGPL/GPL (ferramentas) | Só na geração |
| Falas geradas (`Resources/Voice/*/*.ogg`) | Diálogos, pensamentos, falas ambientes, reações e combate | Gerado por `Tools/voice/dub.py` (ElevenLabs) a partir dos textos do próprio jogo e de `Resources/Voice/barks.json` | Conteúdo do projeto | Inventário em `docs/TECHNICAL/VOICE_INVENTORY.md` |
| Detalhe de pele (`fab_skinpores_n.png`, `fab_skinmottle_d.png`) | Poros, rugas finas e variação de tom sobre a pele de todos os personagens | Gerado proceduralmente por `Tools/characters/skin_detail.py` | Conteúdo do projeto (sem fonte externa) | Ladrilho 512 px compartilhado |

**ElevenLabs — dublagem definitiva.** Modelo `eleven_v3`, gerada por `Tools/voice/dub.py` a partir de 23/12/2026 com a conta no **plano Starter (licença comercial)**. Harper usa a voz criada na conta (Voice Design); o resto do elenco usa vozes brasileiras da Voice Library, listadas em `Tools/voice/eleven_cast.json`. Nenhuma imita pessoa real. **Até a troca terminar, alguns clipes antigos do plano Free, sem licença comercial, continuam no jogo; a contagem atual está na coluna "antigo" de `docs/TECHNICAL/VOICE_STATUS.md` e precisa estar em zero antes da venda.** A Steam pede que o uso de IA seja declarado.

## Elenco Rocketbox (22/12/2026: Fase 1 com 6 personagens, depois o elenco completo)

| Asset | Uso | Autor / origem | Licença | Observação |
| --- | --- | --- | --- | --- |
| Microsoft Rocketbox Avatar Library: 62 avatares para os 75 personagens humanos do jogo (lista id → avatar em `Tools/characters/rb_cast.txt`): `Business_Female_01`, `Business_Female_02`, `Business_Female_03`, `Business_Female_04`, `Business_Male_01`, `Business_Male_02`, `Business_Male_03`, `Business_Male_04`, `Business_Male_05`, `Business_Male_06`, `Business_Male_07`, `Chef_Female_01`, `Construction_Male_01`, `Construction_Male_02`, `Construction_Male_03`, `Construction_Male_04`, `Construction_Male_05`, `Construction_Male_06`, `Construction_Male_08`, `Delivery_Male_01`, `Female_Adult_01`, `Female_Adult_02`, `Female_Adult_03`, `Female_Adult_04`, `Female_Adult_05`, `Female_Adult_07`, `Female_Adult_08`, `Female_Adult_09`, `Female_Adult_11`, `Female_Adult_12`, `Female_Adult_13`, `Female_Adult_14`, `Female_Adult_15`, `Female_Adult_17`, `Gardener_Male_01`, `Male_Adult_01`, `Male_Adult_02`, `Male_Adult_03`, `Male_Adult_04`, `Male_Adult_05`, `Male_Adult_06`, `Male_Adult_07`, `Male_Adult_08`, `Male_Adult_09`, `Male_Adult_10`, `Male_Adult_11`, `Male_Adult_12`, `Male_Adult_13`, `Male_Adult_14`, `Male_Adult_16`, `Male_Adult_17`, `Male_Adult_18`, `Male_Adult_20`, `Medical_Female_01`, `Pilot_Female_02`, `Police_Male_01`, `Police_Male_04`, `Police_Male_06`, `Police_Male_07`, `Security_Female_01`, `Security_Male_01`, `Wood_Male_01`. Malha, pesos, 51 blendshapes faciais (visemas e ARKit) e texturas de cor, normal e especular | Corpos novos dos personagens (`Resources/Characters/Meshes/rb_*.bytes`, `Resources/Characters/Tex/rb_*`), com os mesmos ids, rotinas, falas e clipes do jogo; os modelos originais ficam como fallback | Microsoft, [github.com/microsoft/Microsoft-Rocketbox](https://github.com/microsoft/Microsoft-Rocketbox), arquivos `Assets/Avatars/<grupo>/<avatar>/Export/<avatar>_facial.fbx` e `Textures/*.tga` | MIT, "Copyright (c) 2020 Microsoft" (licença desde 12/2020). Uso comercial permitido; o aviso de copyright e a licença acompanham o jogo: `Resources/Characters/LICENSE_Rocketbox_MIT.txt` | Convertido por `Tools/characters/rb_convert.py` (Blender 4.0): pose T do jogo, pesos renomeados para o esqueleto do jogo, texturas reduzidas a 2048 (Harper e Ruth) ou 1024. Modificações por `rb_convert.py`/`rb_costume.py`: capacetes, viseira, cintos de ferramentas e quepes de alguns uniformes removidos; a boina vermelha de um uniforme recolorida de escuro (segurança particular); cabelo grisalho em personagens mais velhos; cor da roupa trocada nos figurantes que repetem um avatar; estrela de xerife no casaco da Ruth; no policial, a bandeira e o brasão do uniforme original cobertos por um distintivo genérico de condado (sem texto, sem órgão real) |

## Etapa 2: mundo visual e mundo vivo (22/12/2026)

Tudo desta seção é gratuito e permite uso comercial. Nada foi comprado, assinado ou obtido em teste pago. Licenças conferidas na página de cada item nesta data.

| O quê | Origem | Licença | Observação |
| --- | --- | --- | --- |
| **Cavalo (égua "Canela")**: malha, texturas e animações (`Resources/Fauna/horse2*`) | "Bay Horse", de **vinish.dev**, [vinish.dev/free-3d-models](https://vinish.dev/free-3d-models/) | **CC BY 4.0: exige este crédito** | Modificado: malha reduzida, animações assadas e com novo ritmo, sela, cabeçada e rédeas próprias. Conversão em `Tools/fauna/export_horse.py` |
| Vaca (`Resources/Fauna/cow*`) | "Realtime Ranchers 3D model pack", de Lyndon Daniels, [OpenGameArt](https://opengameart.org/content/realtime-ranchers-3d-model-pack) | CC0 1.0 | Esqueleto e animações próprios (`Tools/fauna/make_cow.py`) |
| Galinha (`Resources/Fauna/chicken*`) | "Chicken (animated)", de Čestmír Dammer (kelgar.org), [OpenGameArt](https://opengameart.org/content/chicken-animated) | CC0 1.0 | Texturas derivadas de fotos de Rick Hoppmann, conforme a página |
| Galo (`Resources/Fauna/rooster*`) | "Rooster (Animated)", de Čestmír Dammer (kelgar.org), [OpenGameArt](https://opengameart.org/content/rooster-animated) | CC0 1.0 | Idem |
| Corvo (`Resources/Fauna/raven*`) | "Raven", [OpenGameArt](https://opengameart.org/content/raven-0) (`raven_0.blend`) | CC0 1.0 | Não confundir com `content/raven`, outro modelo, sob GPL, que **não** foi usado |
| Mobília, vegetação, cercas, louça, ferramentas e objetos de rua | [Poly Haven](https://polyhaven.com) | CC0 1.0 | Lista completa, com autores, em `Assets/TheLastCounty/Resources/PH/CREDITS.md` |
| Texturas de paredes, pisos, telhados, asfalto, calçada e terreno (`Resources/World/Tex/w_*`) | [Poly Haven](https://polyhaven.com/textures): asphalt_02, asphalt_04, concrete_floor_worn_001, concrete_wall_006, red_brick_03, brick_wall_006, painted_brick, painted_plaster_wall, white_plaster_02, wood_floor, laminate_floor_02, old_wood_floor, wood_floor_worn, floor_tiles_06, interior_tiles, long_white_tiles, weathered_planks, brown_planks_03, white_planks_clean, corrugated_iron, rusty_corrugated_iron, worn_corrugated_iron, stacked_stone_wall, bark_brown_02, wood_table_001, oak_veneer_01, fabric_leather_02, grass_ground, forest_ground_04, forest_leaves_02, rock_face_03 | CC0 1.0 | Ajustadas em cor e empacotadas para o URP por `Tools/world/make_world_textures.py` |
| Quadros nas paredes | Recortes filtrados de prévias de HDRIs do Poly Haven | CC0 1.0 | Mesmo script |
| Tábua de fachada, telha asfáltica, papéis de parede e tapetes | Gerados pelo projeto | Próprio | Mesmo script |
| Árvores de folha larga | Troncos e copas gerados por `Tools/vegetation/make_trees.py`; folhas e casca de fotos CC0 do Poly Haven | Próprio + CC0 1.0 | |
| Seis peixes (`Resources/Fauna/Fish`), vara, molinete, iscas, efeitos e sons de água | Gerados pelo projeto (`Tools/fishing/make_fish.py`, `Life/FishingRod.cs`) | Próprio | |
| Sons de vaca, galinha, galo, corvo, cascos, relincho, vassoura | Sintetizados pelo jogo | Próprio | Nenhum arquivo de áudio de terceiros |
| Feixe da lanterna (`Resources/Shaders/TLC_Glow.shader`) e ferramentas de trabalho dos moradores | Código do projeto | Próprio | |

## Trailer de abertura

| Item | Origem | Licença |
|---|---|---|
| Imagens | Filmadas dentro do próprio jogo (`Core/SmokeTestTrailer.cs`). A caminhonete do Harper (F-150, CC BY-NC-SA) fica fora do quadro | Valem as licenças dos modelos listados neste arquivo |
| Música | "Black Drought", de **Zander Noriega** ([OpenGameArt](https://opengameart.org/content/black-drought)), 2013. Trecho editado e remontado no compasso (`Tools/trailer/trilha.ogg`) | [CC BY 3.0](https://creativecommons.org/licenses/by/3.0/): uso comercial permitido, **com crédito obrigatório** no jogo, na página da loja e em qualquer lugar onde o trailer for publicado |
| Vozes e tiros | Falas da dublagem e disparos gravados que já estão no jogo | As mesmas do jogo, listadas neste arquivo |
| Efeitos (impactos, vento, galope, motor, fogo) | Sintetizados por código em `Tools/trailer/som.py`, sem amostras de terceiros | Própria do projeto |
| Letreiros | Fonte [Oswald](https://github.com/googlefonts/OswaldFont), em `Tools/trailer/fontes` | SIL Open Font License 1.1 (texto em `OFL-Oswald.txt`): uso comercial permitido |

## Versão 1.0, candidata (24/12/2026)

Nenhum asset de terceiros novo. Antes de vender o jogo é preciso:

- trocar a caminhonete F-150 (CC BY-NC-SA, proíbe uso comercial);
- regravar ou retirar as 3 falas do plano gratuito da ElevenLabs (`cf0/d2de570d`, `cf1/2548aed6`, `cm1/4142595c`);
- tirar do repositório público os arquivos brutos da Unity Asset Store e da Akuyzer (Bubba, Free Scavenger, Modern Female Character B, amostra Akuyzer), que não podem ser redistribuídos;
- repetir os créditos CC BY (já no rodapé do menu principal) na página da loja, e declarar o uso de IA.
