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
