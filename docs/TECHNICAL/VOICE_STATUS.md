# Estado da dublagem

Gerado por `Tools/voice/dub.py apply`. Todas as falas, com texto e voz: `Tools/voice/dub_plan.tsv`. Elenco: `Tools/voice/eleven_cast.json`.

**Pago** = gravado com o plano Starter (licença comercial). **Antigo** = take do plano Free, sem licença comercial: sai do jogo quando a versão paga entra.

| bloco | categoria | clipes | pago | antigo | falta | caracteres que faltam |
|---|---|---|---|---|---|---|
| 1 | Harper (diálogos) | 93 | 93 | 0 | 0 | 0 |
| 1 | Pensamentos do protagonista | 233 | 230 | 0 | 3 | 446 |
| 2 | Personagens principais | 220 | 220 | 0 | 0 | 0 |
| 2 | Ruth | 83 | 83 | 0 | 0 | 0 |
| 3 | Campanha (demais personagens) | 113 | 113 | 0 | 0 | 0 |
| 4 | Combate | 84 | 84 | 0 | 0 | 0 |
| 4 | Criminosos | 32 | 32 | 0 | 0 | 0 |
| 4 | Facções | 3 | 3 | 0 | 0 | 0 |
| 4 | Policiais | 16 | 16 | 0 | 0 | 0 |
| 5 | Comerciantes | 77 | 7 | 0 | 70 | 5676 |
| 5 | Eventos dinâmicos | 80 | 3 | 0 | 77 | 4033 |
| 6 | Conversas ambientais | 108 | 0 | 2 | 106 | 3918 |
| 6 | Moradores | 173 | 5 | 0 | 168 | 12735 |
| 6 | Reações | 32 | 0 | 1 | 31 | 1130 |
| | **Total** | 1347 | 889 | 3 | 455 | 27938 |

## Personagens com voz própria que ainda têm falas sem áudio

| voz | falas | caracteres | créditos (0,4 por caractere) |
|---|---|---|---|
| danny | 8 | 486 | 194 |
| sal | 7 | 668 | 267 |
| dorothy | 6 | 829 | 332 |
| gus | 6 | 619 | 248 |
| joe | 6 | 602 | 241 |
| tommy | 6 | 512 | 205 |
| henry | 5 | 524 | 210 |
| harper | 3 | 446 | 178 |
| aber | 3 | 398 | 159 |
| raytol | 3 | 251 | 100 |
| wes | 2 | 86 | 34 |

## Tratamento dos áudios

Volume, ruído, timbre e picos foram nivelados com os do Harper por `Tools/voice/treat_clips.py` (nada foi regravado; `--restore` devolve os originais). Medidas e método: `AUDIO_SOURCES.md`.
