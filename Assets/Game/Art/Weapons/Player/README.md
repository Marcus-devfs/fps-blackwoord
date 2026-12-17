# Armas do jogador — substituição futura

Esta pasta recebe os modelos realistas da pistola e do rifle do jogador. Por enquanto está vazia.

## Ordem que o jogo usa (`ExternalFirearm`)

1. `Pistol/pistol.glb` ou `Pistol/pistol.fbx`, e `Rifle/rifle.glb` ou `Rifle/rifle.fbx` desta pasta.
2. Os arquivos antigos do FPS Guns 4K em `Assets/Game/Art/LocalOnly`. Só são usados numa máquina que ainda os tem; a pasta fica fora do git e não é distribuída.
3. Se nenhum dos dois existir, ficam a pistola de serviço e o rifle de ferrolho do Poly Haven (CC0). São construídos por `Pistol` e `LongGun` e ficam sempre no repositório, com textura. Nenhuma arma fica invisível nem sem material.

O catálogo do build (`ExternalAssetCatalogBuilder`) inclui esta pasta automaticamente. Não é preciso mexer em código para trocar o modelo.

## Requisitos para um modelo entrar aqui

- **Licença que permita redistribuir o arquivo-fonte num repositório público** (CC0, CC-BY com crédito em `ASSET_CREDITS.md`, ou licença comercial que permita isso por escrito). Licenças "só para uso no jogo" continuam em `LocalOnly`.
- Escala em metros. Cano para +Z ou −X: `ExternalFirearm.Aim` encontra a boca do cano pela geometria.
- Materiais PBR próprios (URP/Lit ou glTF). Se o material não for URP, o jogo refaz como URP/Lit com a primeira textura de cor e de normal.
- Peças separadas ajudam a animação. Na pistola, nós com `slide` e `magazine` no nome; no rifle, nós com `bolt` no nome.
- Registre origem, autor, URL e licença em `ASSET_CREDITS.md`.
