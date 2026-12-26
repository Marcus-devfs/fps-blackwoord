# Áudio gravado — origem arquivo por arquivo

Todos os arquivos ficam em `Assets/TheLastCounty/Resources/Audio/`. Cada um foi recortado, normalizado e convertido para OGG a partir do original baixado da página indicada. Todos vêm de páginas do OpenGameArt marcadas como CC0 1.0. Os originais não estão no repositório.

Os tiros do jogador (`shot_*`) são estéreo e secos; por cima deles toca a resposta do lugar (`Tails/out_*` ao ar livre, `Tails/in_*` em cômodo fechado). Os dos outros homens são mono para som 3D: `mid_*` de perto e `dist_*` de longe, sem o estalo e com o rolar do vale. Os tiros são misturas feitas por `Tools/audio/shots.py` a partir das gravações da biblioteca abaixo: estalo gravado, corpo grave (parte gravado, parte sintetizado) e presença. O zunido das balas é sintetizado.

| Arquivo | Origem (pacote: arquivo original) | Trecho | Duração | Canais | Página |
| --- | --- | --- | --- | --- | --- |
| `Foley/gun_drop_1.ogg` | Montado com `Foley/mag_*` e `Foley/slide_*` (CC0, abaixo) | arma batendo no chão | 0.55 s | 1 | - |
| `Foley/gun_drop_2.ogg` | Montado com `Foley/mag_*` e `Foley/slide_*` (CC0, abaixo) | arma batendo no chão | 0.55 s | 1 | - |
| `Foley/gun_drop_3.ogg` | Montado com `Foley/mag_*` e `Foley/slide_*` (CC0, abaixo) | arma batendo no chão | 0.55 s | 1 | - |
| `Weapons/Pistol/dist_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/dist_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/dist_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/dist_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/mid_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/mid_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/mid_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/mid_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Smith & Wesson 642/V_22P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/shot_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, 1911/A_34P, Bersa/F_47P, Smith & Wesson 642/V_22P, Nova/O_21P (grave) | mistura, primeira pessoa | 0.42 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/shot_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, 1911/A_34P, Bersa/F_47P, Smith & Wesson 642/V_22P, Nova/O_21P (grave) | mistura, primeira pessoa | 0.42 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/shot_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, 1911/A_34P, Bersa/F_47P, Smith & Wesson 642/V_22P, Nova/O_21P (grave) | mistura, primeira pessoa | 0.42 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/shot_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, 1911/A_34P, Bersa/F_47P, Smith & Wesson 642/V_22P, Nova/O_21P (grave) | mistura, primeira pessoa | 0.42 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/shot_05.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, 1911/A_34P, Bersa/F_47P, Smith & Wesson 642/V_22P, Nova/O_21P (grave) | mistura, primeira pessoa | 0.42 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Pistol/shot_06.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, 1911/A_34P, Bersa/F_47P, Smith & Wesson 642/V_22P, Nova/O_21P (grave) | mistura, primeira pessoa | 0.42 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/dist_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/dist_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/dist_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/dist_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/mid_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/mid_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/mid_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/mid_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_16P, Tikka/W_24P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/shot_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_24P, 1917/B_16P, Tikka/W_29P, Tikka/W_24P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/shot_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_24P, 1917/B_16P, Tikka/W_29P, Tikka/W_24P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/shot_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_24P, 1917/B_16P, Tikka/W_29P, Tikka/W_24P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Rifle/shot_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1917/B_24P, 1917/B_16P, Tikka/W_29P, Tikka/W_24P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/dist_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/dist_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/dist_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/dist_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, longe | 2.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/mid_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/mid_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/mid_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/mid_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_17P, CD/H_16P | mistura, perto | 1.60 s | 1 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/shot_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_21P, Nova/O_17P, CD/H_21P, CD/H_16P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/shot_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_21P, Nova/O_17P, CD/H_21P, CD/H_16P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/shot_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_21P, Nova/O_17P, CD/H_21P, CD/H_16P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Shotgun/shot_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): Nova/O_21P, Nova/O_17P, CD/H_21P, CD/H_16P | mistura, primeira pessoa | 0.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Tails/in_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, Bersa/F_47P | eco de cômodo | 0.95 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Tails/in_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, Bersa/F_47P | eco de cômodo | 0.95 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Tails/in_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_42P, Bersa/F_47P | eco de cômodo | 0.95 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Tails/out_01.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Tikka/W_24P, CD/H_16P | eco do vale | 2.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Tails/out_02.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Tikka/W_24P, CD/H_16P | eco do vale | 2.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Tails/out_03.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Tikka/W_24P, CD/H_16P | eco do vale | 2.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Tails/out_04.ogg` | Free Firearm Sound Library (OpenGameArt, CC0): 1911/A_34P, Tikka/W_24P, CD/H_16P | eco do vale | 2.60 s | 2 | https://opengameart.org/content/the-free-firearm-sound-library |
| `Weapons/Whiz/whiz_01.ogg` | Sintetizado no projeto | estalo e assobio de bala | 0.34 s | 1 | - |
| `Weapons/Whiz/whiz_02.ogg` | Sintetizado no projeto | estalo e assobio de bala | 0.34 s | 1 | - |
| `Weapons/Whiz/whiz_03.ogg` | Sintetizado no projeto | estalo e assobio de bala | 0.34 s | 1 | - |
| `Weapons/Whiz/whiz_04.ogg` | Sintetizado no projeto | estalo e assobio de bala | 0.34 s | 1 | - |
| `Weapons/Whiz/whiz_05.ogg` | Sintetizado no projeto | estalo e assobio de bala | 0.34 s | 1 | - |
| `Impacts/metal_clink1.ogg` | Metal Impact Sounds, BMacZero (OpenGameArt, CC0) | clink1_0 | 0.31 s | 1 | https://opengameart.org/content/metal-impact-sounds |
| `Impacts/metal_clink2.ogg` | Metal Impact Sounds, BMacZero (OpenGameArt, CC0) | clink2 | 0.26 s | 1 | https://opengameart.org/content/metal-impact-sounds |
| `Impacts/metal_clink3.ogg` | Metal Impact Sounds, BMacZero (OpenGameArt, CC0) | clink3 | 0.29 s | 1 | https://opengameart.org/content/metal-impact-sounds |
| `Impacts/metal_bing1.ogg` | Metal Impact Sounds, BMacZero (OpenGameArt, CC0) | bing1 | 0.72 s | 1 | https://opengameart.org/content/metal-impact-sounds |
| `Voice/HumanPain/strain_01.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-01 | 0.45 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_02.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-02 | 0.36 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_03.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-03 | 0.56 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_04.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-04 | 0.58 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_05.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-05 | 0.69 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_06.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-06 | 0.52 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_07.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-07 | 0.49 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_08.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-08 | 0.41 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_09.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-09 | 0.53 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_10.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-10 | 0.73 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_11.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-11 | 0.33 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_12.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-12 | 0.38 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_13.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-13 | 0.54 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_14.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-14 | 0.60 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/strain_15.ogg` | 15 vocal male strain/hurt/pain/jump sounds, qubodup (OpenGameArt, CC0) | slightscream-15 | 0.79 s | 1 | https://opengameart.org/content/15-vocal-male-strainhurtpainjump-sounds |
| `Voice/HumanPain/emopreben_01.ogg` | Pain sounds by EmoPreben (OpenGameArt, CC0) | Painsounds v2 - Track 1 - Arrrch.ogg | 0.50 s | 1 | https://opengameart.org/content/pain-sounds-by-emopreben |
| `Voice/HumanPain/emopreben_02.ogg` | Pain sounds by EmoPreben (OpenGameArt, CC0) | Painsounds v2 - Track 2 - Hurgh.ogg | 0.57 s | 1 | https://opengameart.org/content/pain-sounds-by-emopreben |
| `Voice/HumanPain/emopreben_03.ogg` | Pain sounds by EmoPreben (OpenGameArt, CC0) | Painsounds v2 - Track 3 - Huuurh.ogg | 0.69 s | 1 | https://opengameart.org/content/pain-sounds-by-emopreben |
| `Voice/HumanPain/emopreben_04.ogg` | Pain sounds by EmoPreben (OpenGameArt, CC0) | Painsounds v2 - Track 4 - Arrggh .ogg | 0.63 s | 1 | https://opengameart.org/content/pain-sounds-by-emopreben |
| `Voice/HumanPain/emopreben_05.ogg` | Pain sounds by EmoPreben (OpenGameArt, CC0) | Painsounds v2 - Track 5 - Urggh.ogg | 0.57 s | 1 | https://opengameart.org/content/pain-sounds-by-emopreben |
| `Voice/HumanPain/emopreben_06.ogg` | Pain sounds by EmoPreben (OpenGameArt, CC0) | Painsounds v2 - Track 6 - hyyrdhh.ogg | 0.81 s | 1 | https://opengameart.org/content/pain-sounds-by-emopreben |
| `Voice/HumanDeath/grunt_01.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 0.51-1.90s | 1.59 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_02.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 3.96-6.09s | 2.33 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_01.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 6.94-7.36s | 0.62 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_02.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 8.35-9.15s | 1.00 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_03.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 10.00-12.35s | 2.55 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_04.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 14.46-16.10s | 1.84 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_03.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 17.44-18.61s | 1.37 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_05.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 20.34-22.27s | 2.12 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_06.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 23.88-25.72s | 2.04 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_04.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 27.59-28.48s | 1.09 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_05.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 29.86-30.32s | 0.65 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_06.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 31.50-32.50s | 1.20 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_07.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 33.51-34.81s | 1.50 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_08.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 35.96-37.32s | 1.56 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_07.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 38.83-39.47s | 0.84 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_08.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 40.40-41.05s | 0.85 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_09.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 42.22-43.54s | 1.52 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanPain/grunt_09.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 44.95-45.98s | 1.23 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Voice/HumanDeath/grunt_10.ogg` | grunts of male death and pain, thebardofblasphemy (OpenGameArt, CC0) | 47.38-49.05s | 1.87 s | 1 | https://opengameart.org/content/grunts-male-death-and-pain |
| `Foley/mag_out_1.ogg` | Handgun Reload Sound Effect, zer0_sol (OpenGameArt, CC0) | 0.62-0.98s | 0.36 s | 1 | https://opengameart.org/content/handgun-reload-sound-effect |
| `Foley/mag_in_3.ogg` | Handgun Reload Sound Effect, zer0_sol (OpenGameArt, CC0) | 1.06s-fim | 0.53 s | 1 | https://opengameart.org/content/handgun-reload-sound-effect |
| `Foley/mag_in_1.ogg` | Gun Reload Sound Effects, BMacZero (OpenGameArt, CC0) | clipload1 | 0.26 s | 1 | https://opengameart.org/content/gun-reload-sound-effects |
| `Foley/mag_in_2.ogg` | Gun Reload Sound Effects, BMacZero (OpenGameArt, CC0) | clipload2 | 0.21 s | 1 | https://opengameart.org/content/gun-reload-sound-effects |
| `Foley/round_in_1.ogg` | Gun Reload Sound Effects, BMacZero (OpenGameArt, CC0) | singlebullet1 | 0.30 s | 1 | https://opengameart.org/content/gun-reload-sound-effects |
| `Foley/slide_1.ogg` | 2 Gun Reloads, StarNinjas (OpenGameArt, CC0) | gun_reload.1, 0.20s-fim | 0.76 s | 1 | https://opengameart.org/content/2-gun-reloads |
| `Foley/slide_2.ogg` | 2 Gun Reloads, StarNinjas (OpenGameArt, CC0) | gun_reload.2, 0.62s-fim | 0.74 s | 1 | https://opengameart.org/content/2-gun-reloads |
| `Foley/mag_in_4.ogg` | Gun reload sounds, SpringySpringo (OpenGameArt, CC0) | gunreload1, 1.20s-fim | 0.38 s | 1 | https://opengameart.org/content/gun-reload-sounds |
| `Foley/shell_in_1.ogg` | Shotgun Reload Sound effects, zer0_sol (OpenGameArt, CC0) | Subsequent Shells 0.66-1.45s | 0.79 s | 1 | https://opengameart.org/content/shotgun-reload-sound-effects |
| `Foley/shell_in_2.ogg` | Shotgun Reload Sound effects, zer0_sol (OpenGameArt, CC0) | Shell in Chamber 1.03-1.60s | 0.57 s | 1 | https://opengameart.org/content/shotgun-reload-sound-effects |

# Vozes: medição e tratamento (1.0, 24/12/2026)

Ferramentas: `Tools/voice/measure_clips.py` (mede) e `Tools/voice/treat_clips.py` (trata). Nada foi regravado e nenhum crédito foi gasto. Os originais ficam no git (commit `2f4ee2b`); `treat_clips.py --restore` devolve todos. **O Harper não foi tocado.**

| Medida (899 clipes, 82 min) | Antes | Depois |
|---|---|---|
| Volume médio | −22,0 a −14,8 LUFS | −18,2 a −17,9 LUFS |
| Clipes com pico acima de −1 dBTP | 16 | 0 |
| Clipes com corte (clipping) | 0 | 0 |
| Diferença de duração | | até 0,03 s: legenda e lábios continuam certos |

Por voz, e não por clipe (senão a mesma pessoa mudaria de timbre entre as falas): filtro de ronco, redução leve de ruído só onde havia chiado entre as palavras (no máximo 12 dB), equalização suave na direção do equilíbrio do elenco (no máximo 4 dB), compressão 2:1 nas sílabas mais fortes, −18 LUFS e pico abaixo de −1,5 dB. 562 clipes mudaram.

No jogo (`Audio/Voice.cs`), cada fala em 3D passa por um filtro que fecha com a distância e quando há parede entre a pessoa e o jogador.

A conferência foi por medição. **O ouvido de quem joga é o que decide**: se alguma voz ficou pior, `treat_clips.py --restore VOZ` desfaz só ela.

Voz gravada depois disto: `dub.py apply`, commit, e então `treat_clips.py --from HEAD VOZ`.
