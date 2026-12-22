# Elenco Rocketbox — Fase 1 jogável (22/12/2026)

Primeira integração real dos avatares Microsoft Rocketbox (licença MIT) dentro da Unity. Seis personagens trocam
só de corpo. Os ids, as rotinas, os diálogos, as vozes ElevenLabs, as missões, os saves e os clipes de animação
continuam os mesmos. Os modelos MakeHuman originais continuam no projeto e servem de fallback.

## Quem foi trocado

| Papel | Id no jogo | Avatar Rocketbox | Onde encontrar |
| --- | --- | --- | --- |
| Harper (jogador) | `harper` | `Adults/Male_Adult_05` | Sempre: braços em primeira pessoa e corpo em terceira (tecla X) |
| Ruth, xerife | `ruth` | `Adults/Female_Adult_09`, com estrela de xerife no casaco | Delegacia de Blackwood (diálogos da campanha) |
| Morador | `ash_m0` | `Adults/Male_Adult_13` | Hal Hutchins, Ashford (Copper Kettle às 7h30, Praça, Mercado); também Wade Pruitt (ocorrência de estrada) e vítimas de crimes |
| Moradora | `ash_f1` | `Adults/Female_Adult_07` | Darlene Fisk, Ashford (Mercado às 8h30, Copper Kettle, Praça); também Marla Jensen (estrada) e vítimas |
| Policial | `ash_guard` | `Professions/Police_Male_01`, com distintivo genérico de condado | Polícia do condado quando chamada a um crime; Andre Wallace, segurança do Cinema Rex (Ashford, 10h–22h); policiais hostis se o Harper resistir à prisão |
| Criminoso | `thug0` | `Adults/Male_Adult_11` | Bandidos armados das missões e emboscadas (`thug0`, sorteado entre os três tipos de capanga); lutador da sinuca usa `thug1` |

`ash_guardf` (a policial Ruiz) e os demais NPCs continuam com o corpo antigo nesta fase.

## Como alternar entre o elenco novo e o antigo

- **Pausa > Opções > "Personagens: NOVOS (Rocketbox)"**: um clique alterna para "CLÁSSICOS". Vale ao carregar a
  história de novo ("Carregar esta história"). A escolha fica salva nas preferências e não altera o save.
- Linha de comando, para testes: `-tlcClassicCast` força os modelos antigos e `-tlcRocketboxCast` força os novos.
- Se um arquivo `rb_<id>.bytes` faltar ou estiver corrompido, o jogo registra o erro e carrega o original
  automaticamente.

## O que mudou no código (só a camada visual)

| Arquivo | Mudança |
| --- | --- |
| `Characters/Humans.cs` | Formato TLCC v2: depois das submalhas vem um bloco `TLBS` de blendshapes. `CharacterModels.NewCast` carrega `rb_<id>` quando ele existe e cai no original se falhar. A pálpebra por osso (FaceRig) só é montada nos corpos antigos |
| `Characters/FaceExpressions.cs` | `BlendFace`: piscadas, pálpebra caída, sobrancelhas de ênfase, humores do diálogo, dor e visemas da dublagem, todos por blendshape |
| `HumanAnimator` (mesmo arquivo) | Usa `BlendFace` quando o corpo tem blendshapes. A mandíbula por osso fica em 30%, porque a boca já abre pelos visemas |
| `Characters/FpsArms.cs` | O cache dos braços em primeira pessoa é refeito quando o corpo do Harper muda |
| `UI/UIScreens.cs` | Botão de alternância em Opções |
| `Editor/PHTextureImport.cs` | Texturas `rb_*`: Harper e Ruth em 2048, cabelo e cílios com alfa recortado |
| `Player/PlayerController.cs`, `HumanAnimator.lidOverride` | Ganchos para os testes (inclinar a câmera, segurar a pálpebra) |
| `Core/SmokeTestCast.cs` | Verificação em toda execução do smoke e o laboratório `-tlcCastLab` |

## Pipeline (reprodutível)

1. `Tools/characters/rb_cast.txt` lista cada id do jogo com o avatar, o tamanho da textura e se é personagem principal.
2. `Tools/characters/rb_build_cast.sh` (com `RB_REPO` apontando para um clone do Rocketbox) roda, para cada linha:
   - `rb_convert.py` (Blender 4.0): importa `<avatar>_facial.fbx` e coloca o avatar na pose T do jogo, que é o
     repouso de todos os clipes TLCA. Transfere os pesos dos 80 ossos Biped para os 77 ossos do jogo, com os mesmos
     nomes e a mesma ordem, posicionados nas articulações do próprio avatar. Grava 51 blendshapes no espaço da pose T
     (14 visemas e 37 ARKit) e as texturas no formato URP (cor, normal e máscara com suavidade no alfa);
   - `rb_costume.py`: retoques de figurino. A Ruth ganha a estrela metálica de xerife. No policial, a bandeira
     estrangeira e o brasão do uniforme original são cobertos por um distintivo de condado sem texto.
3. Saída: `Resources/Characters/Meshes/rb_<id>.bytes` e `Resources/Characters/Tex/rb_<id>_*`.

| Personagem | Vértices | Triângulos | Arquivo | Texturas |
| --- | --- | --- | --- | --- |
| Harper | 4 982 | 7 836 | 565 KB | 2048 |
| Ruth | 5 752 | 9 032 | 632 KB | 2048 |
| Morador (`ash_m0`) | 3 949 | 6 710 | 511 KB | 1024 |
| Moradora (`ash_f1`) | 5 441 | 8 308 | 612 KB | 1024 |
| Policial (`ash_guard`) | 5 686 | 8 687 | 605 KB | 1024 |
| Criminoso (`thug0`) | 3 999 | 6 740 | 513 KB | 1024 |

Para comparação, um corpo MakeHuman do jogo tem cerca de 32 mil vértices, 43 mil triângulos e 118 ossos. Os novos
são de 6 a 8 vezes mais leves para o skinning, o que é melhor para os Macs M1–M5. As texturas somam cerca de 40 MB
no repositório. Em memória, só as dos personagens presentes na cena são carregadas.

## Verificação

- **Dentro da Unity (CI):** `Linux preview` com a opção `cast` roda o jogo de verdade (URP, iluminação e sombras do
  jogo) e fotografa:
  - a cena de rua de dia, de noite e à tarde, com a Ruth falando, o morador andando, a moradora olhando, o policial e
    o criminoso armados um contra o outro, e o Harper em terceira pessoa;
  - os nove estados de animação (parado, andando, correndo, falando, mirando, atacando, assustado, atingido,
    morrendo) com os seis lado a lado, e closes de corpo, mãos e pés;
  - os rostos neutros, nos visemas "a", "o" e "i", sorrindo, com raiva e piscando, de dia, e todos de noite;
  - o Harper em primeira pessoa com a pistola, olhando para o próprio corpo, e em terceira pessoa;
  - a Ruth do mundo dizendo a fala dublada da introdução (com o peso medido dos visemas) e os moradores de Ashford na
    rotina e com reação de medo, quando estão presentes.

  O job reprova se algum dos seis não carregar o corpo novo, se faltar um osso que o jogo procura ou uma expressão
  facial, ou se o jogo registrar qualquer erro.
- **Toda execução do smoke** (inclusive a história inteira no Mac) registra `TLC_SMOKE cast ...` com os dados de
  cada corpo.
- **Offline (só apoio):** `blender_view.py` lê o `.bytes` convertido e aplica os clipes com a mesma matemática de
  skinning do jogo. Foi usado para conferir a conversão antes de subir; não vale como validação da integração.

## Limites conhecidos desta fase

- O nível visual é o dos NPCs de 2012–2015: rosto com pouca geometria e cabelo de "capacete". Melhora muito em
  relação ao corpo atual, mas não chega ao RDR2.
- Sem pele translúcida (SSS) no URP. A pele usa o shader de pele do jogo com poros em detalhe.
- Os figurinos são os do Rocketbox. A Ruth veste casaco de lã com estrela; uma farda própria de xerife pede uma
  retextura maior.
- Os blendshapes vêm em pesos de 0 a 100 sem correção entre si. Combinações extremas, como raiva junto com o visema
  "a", podem exagerar a boca.
- Pegada das armas: `EnemyGunHold` e `FpsArms` foram ajustados nas mãos do MakeHuman. As mãos Rocketbox ficam na
  pose T com as mesmas direções, mas pequenos desvios de dedos e punho só aparecem nas capturas do jogo.

## Depois da aprovação

Distribuir os 115 avatares pelo elenco (cerca de 90 ids). A proposta é esta, sempre com fallback e um id por vez:

- os principais primeiro (Hank, Caleb, Eli, Dorothy, Gene e o elenco do Capítulo 3);
- depois moradores, trabalhadores e vítimas;
- por fim inimigos e figurantes.

Avatares de profissão (Construction, Business, Medical, Fire) servem para os ofícios; os uniformes estrangeiros
precisam do mesmo retoque do policial.

## Elenco completo (22/12/2026, depois da aprovação)

O usuário aprovou a Fase 1 ("pode implementar em todos"). Todos os **75 personagens humanos** passaram a usar Rocketbox. Isso inclui a campanha dos capítulos 1 a 3, os moradores e comerciantes de Ashford e do vale, a polícia e os criminosos, distribuídos por 60 avatares diferentes. Os ids sobrenaturais (`creature`, `poss0`–`poss3`) mantêm o corpo antigo, de propósito.

- **Fallback mantido:** com `tlc_cast_rb=0` ou `-tlcClassicCast`, todos voltam ao modelo original. Nenhum modelo antigo foi apagado.
- **Rostos repetidos:** só aparecem em figurantes e inimigos. Nesses casos, a roupa muda de cor (`hue`/`val` em `rb_costume.py`, sem tocar na pele).
- **Personagens com fala:** todos têm rosto próprio. Os avatares de operário e a piloto da Peggy perderam o capacete, o cinto de ferramentas ou o quepe (`drop=` no `rb_convert.py`). Vértices que nenhum triângulo usa são removidos da malha.
- **Grisalho:** `grey` só tem efeito em avatares com textura de cabelo separada (`_opacity`).
- **Verificação:** o `CastCheck` do smoke testa os 75 ids no laboratório (`cast ok=75/75 all=True`, exigido pelo `linux-preview.yml`). Ele checa ossos, 51 expressões, altura e texturas. O laboratório também fotografa o elenco inteiro, dez por vez (`cast_05_elenco_*.png`).

| id | avatar | ajustes |
|---|---|---|
| `harper` | `Male_Adult_05` |  |
| `ruth` | `Female_Adult_09` |  |
| `ash_m0` | `Male_Adult_13` |  |
| `ash_f1` | `Female_Adult_07` |  |
| `ash_guard` | `Police_Male_01` |  |
| `thug0` | `Male_Adult_11` |  |
| `hank` | `Male_Adult_07` |  |
| `caleb` | `Male_Adult_06` |  |
| `tommy` | `Male_Adult_01` |  |
| `eli` | `Gardener_Male_01` |  |
| `dorothy` | `Business_Female_02` | grey |
| `gene` | `Business_Male_04` |  |
| `joe` | `Male_Adult_14` |  |
| `abernathy` | `Business_Female_03` | grey |
| `ray` | `Male_Adult_12` |  |
| `martha` | `Female_Adult_15` |  |
| `bud` | `Delivery_Male_01` |  |
| `lucy` | `Female_Adult_01` |  |
| `nora` | `Business_Female_04` |  |
| `walter` | `Male_Adult_20` |  |
| `crane` | `Male_Adult_03` |  |
| `pruitt` | `Male_Adult_02` |  |
| `lyle` | `Construction_Male_05` | drop=helmet |
| `reyes` | `Wood_Male_01` |  |
| `earl` | `Male_Adult_08` |  |
| `june` | `Female_Adult_11` |  |
| `amos` | `Delivery_Male_01` | grey,hue=25,val=0.85 |
| `vernon` | `Business_Male_01` |  |
| `otis` | `Business_Male_07` |  |
| `wade` | `Male_Adult_04` |  |
| `cody` | `Male_Adult_16` |  |
| `voss` | `Business_Male_03` |  |
| `mercer` | `Police_Male_07` |  |
| `ortega` | `Police_Male_06` |  |
| `okafor` | `Business_Female_01` |  |
| `ellen` | `Female_Adult_13` |  |
| `rosa` | `Female_Adult_05` |  |
| `gus` | `Construction_Male_03` | drop=helmet+tools |
| `henry` | `Male_Adult_09` | grey |
| `peggy` | `Pilot_Female_02` | drop=hat,grey |
| `danny` | `Male_Adult_10` |  |
| `pike` | `Business_Male_05` | grey |
| `ash_clerk` | `Business_Male_02` |  |
| `ash_cook` | `Medical_Female_01` |  |
| `ash_f0` | `Female_Adult_12` |  |
| `ash_f2` | `Female_Adult_03` | grey |
| `ash_f3` | `Female_Adult_17` |  |
| `ash_f4` | `Female_Adult_02` | grey |
| `ash_farmwife` | `Female_Adult_08` |  |
| `ash_guardf` | `Security_Female_01` |  |
| `ash_traveler` | `Female_Adult_04` |  |
| `vale_clerk2` | `Male_Adult_17` |  |
| `vale_cook` | `Chef_Female_01` |  |
| `vale_grocer` | `Female_Adult_14` | grey |
| `reed` | `Business_Male_06` |  |
| `doyle` | `Construction_Male_08` | drop=helmet |
| `brandt` | `Construction_Male_01` | drop=helmet+tools+opacity,val=0.7 |
| `sal` | `Business_Male_07` | hue=30,val=0.8 |
| `paul` | `Male_Adult_16` | hue=-30 |
| `ash_butcher` | `Male_Adult_20` | hue=40 |
| `ash_carpenter` | `Construction_Male_06` | drop=helmet+tools |
| `ash_cook2` | `Male_Adult_06` | hue=40 |
| `ash_farmer` | `Gardener_Male_01` | hue=30 |
| `ash_m1` | `Construction_Male_04` | drop=helmet+tools |
| `ash_m2` | `Male_Adult_04` | hue=40 |
| `ash_m3` | `Male_Adult_08` | hue=40 |
| `ash_m4` | `Male_Adult_12` | hue=40 |
| `ash_postman` | `Male_Adult_01` | hue=40 |
| `vale_clerk` | `Male_Adult_18` |  |
| `vale_mechanic` | `Construction_Male_02` | drop=helmet |
| `guard0` | `Security_Male_01` | val=0.8 |
| `guard1` | `Police_Male_04` | cap=0.55:0.6:1:0.985:202226 |
| `gunner` | `Male_Adult_20` | hue=-40,val=0.8 |
| `thug1` | `Male_Adult_04` | hue=-40,val=0.8 |
| `thug2` | `Male_Adult_02` | hue=40,val=0.85 |
