# Incoming — arquivos que podem ir ao repositório

Cópias para o Claude na nuvem. Os originais continuam em `~/Downloads` e não foram alterados. Cada GLB do Mint foi conferido pelo tamanho exato contra o catálogo público de 9.251 modelos (atualizado em 2026-12-09), cuja licença de capa é CC0 1.0. O GLB em si não traz campo de licença; a prova é o catálogo mais o tamanho idêntico.

Nenhum arquivo desta pasta passa de 50 MB. O repositório não usa Git LFS.

## Characters

Modelos estáticos, uma malha, cerca de 19 mil triângulos, sem rig. O catálogo da Mint avisa que não estão em escala real.

Uso no jogo (Etapa 7): os 9 personagens Mint em pé estão no mapa como figuras paradas (`Scripts/World/CountyScenery.cs`), redimensionados para 1,78 m (homens) e 1,66 m (mulheres). As duas figuras sentadas não estão no mapa.

| Arquivo | SHA-256 | Bytes | Licença |
| --- | --- | --- | --- |
| `farmer-in-overalls.glb` | `97bca9698297819c0c0fc8cd3fb6d7298e0d975ac85e8ee6e9a46e05398f288b` | 1861748 | CC0 1.0. Fazendeiro masculino. [página](https://mint.gg/free-3d-models/farmer-in-overalls) |
| `female-farmer-character.glb` | `dbec8bada7613387b5afaadf2c1c06fbe213cb2989893f52e38a1e1747e7eee4` | 1838392 | CC0 1.0. [página](https://mint.gg/free-3d-models/female-farmer-character) |
| `security-guard-character.glb` | `1318f38e4438f45514f0b14aabfff23ee136627d76e18634a5e8a94777c44106` | 1207712 | CC0 1.0. [página](https://mint.gg/free-3d-models/security-guard-character) |
| `female-security-guard.glb` | `9df6c51d1ebc0310b08172bb2bdf25ea5bc3167679986a9947204b0c9112fe8e` | 1293156 | CC0 1.0. [página](https://mint.gg/free-3d-models/female-security-guard) |
| `prison-guard-character.glb` | `b320aa781137b8f0051efd9c19c24d37c542ffc2967856779c5216e58db7f113` | 1353896 | CC0 1.0. [página](https://mint.gg/free-3d-models/prison-guard-character) |
| `office-worker-character.glb` | `e9e7274595f0130acdb3a6ece721c8ad5bd72579e60c2eacc2761a05ae9d6a9d` | 1379536 | CC0 1.0. [página](https://mint.gg/free-3d-models/office-worker-character) |
| `office-worker-sitting-at-desk.glb` | `8926a97ee2bad66b682d5ccde45b0ac349f44fc7c5123567d00ff66712cd00be` | 1411564 | CC0 1.0. [página](https://mint.gg/free-3d-models/office-worker-sitting-at-desk) |
| `traveler-with-suitcase.glb` | `57de49954db24d06a49df5ae307b90652a2f232288d0493c6abc9735541fbcc0` | 1862604 | CC0 1.0. [página](https://mint.gg/free-3d-models/traveler-with-suitcase) |
| `butcher-character.glb` | `d39ac074692d26d6b0150321991ca37090380aa3efbd215056d5f35b14c0018d` | 1488484 | CC0 1.0. [página](https://mint.gg/free-3d-models/butcher-character) |
| `carpenter-character.glb` | `8a30ebf440743be41b17bbf4be329b6ff17c2dc12d4279fa0a7e23c1d68b89a2` | 1588464 | CC0 1.0. [página](https://mint.gg/free-3d-models/carpenter-character) |
| `lilac_evening__seated_portrait.glb` | `645657ef5a7ff0110e95005e8143a70ce380733dd5ef3cd81c425e20d83f53a3` | 17044480 | CC-BY 4.0. Autor: XRProfXR (https://sketchfab.com/pinckneyb). [modelo](https://sketchfab.com/3d-models/lilac-evening-seated-portrait-7005ec538d4b4d8682b9e2b56818c6d9). Retrato sentado, não é um NPC com rig. |

## Audio

SFXMint: só 3 dos 59 sons do pacote, os que vieram no zip gratuito. `LICENSE.txt` dentro do zip diz CC0 1.0. O hash de cada mp3 confere com o `sounds.json`.

| Arquivo | SHA-256 | Bytes |
| --- | --- | --- |
| `SFXMint/ambience-1-horror-ambience-dark-39.mp3` | `0874e815ec949046f48aadcd5ccc41cebe08b4112e7b32ff8881d8798059afb0` | 97009 |
| `SFXMint/jump-scares-1-horror-stinger-30.mp3` | `c0d093301eda19192618f4f4960d665eb93ecaac63f7d4fc335214b53440e8ab` | 177257 |
| `SFXMint/footsteps-1-footsteps-concrete-03.mp3` | `790a5805f5d8211bba3ece819851c552be14c09eeef5099e398efb0b71373d58` | 65244 |
| `SFXMint/sounds.json` | `95ebd90f04cda47f8af59d1f1255d4ff56884eed76da958042bbc941e16b83b4` | 3527 |
| `SFXMint/README.txt` | `e3d1be745b8d417a7e3db255b5c8374821391d3e1e1a5e243e88938fe7e2340d` | 154 |
| `SFXMint/LICENSE.txt` | `f6fb493aa6627546d46df33b2d45436f1c4e64845926e614307e29d00424d9af` | 172 |

Zip de origem `horror-game-mp3-3-free.zip`: SHA-256 `7be9bd76a3d2c9b0477135ef2d3d6401be6b2805389b027fbcfea90decad3bc9`, 344125 bytes. https://sfxmint.com/

Escopeta, OpenGameArt, CC0, autor zer0_sol. Página: https://opengameart.org/content/shotgun-reload-sound-effects. O zip tem 324193 bytes e a data dos arquivos é 2021-06-20, igual à página.

| Arquivo | SHA-256 | Bytes |
| --- | --- | --- |
| `ShotgunReload/4 Shell Reload.mp3` | `ac86ce820257475105a97125500f865623eb54f15a5a0aec688cf264b11ce3bc` | 84329 |
| `ShotgunReload/5 Shell Reload.mp3` | `1d1d16370dda7011c834c70f0a25d1179d69571c873def09237d495923ba023a` | 98422 |
| `ShotgunReload/First Shell.mp3` | `0e3a8da11bb98a92700b30b809e939bfd2002a629176269ce24b8a9291bdd095` | 51412 |
| `ShotgunReload/Rack.mp3` | `c97f10056f123dce481e249457263329aa95237ecd7a77ee1fa96f8eaed0bf91` | 17743 |
| `ShotgunReload/Shell in Chamber.mp3` | `ca91beab4d3f05ea536e420583a91df316711833c3d474338103d9b2ba3080a7` | 27822 |
| `ShotgunReload/Subsequent Shells.mp3` | `47bae369718bfe74979dbc419ee11c561b53a66385c9b0281a0a3d588719ca1e` | 51261 |

Zip de origem `shotgunsounds.zip`: SHA-256 `31128a93eee729cadcd1cdeabca6b6b1f655578101109b59c0fb5dd4b96e6079`.
