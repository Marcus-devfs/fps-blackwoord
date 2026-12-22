#!/usr/bin/env bash
# Builds the Rocketbox cast (rb_<id>.bytes + textures) listed in rb_cast.txt.
#   RB_REPO=<clone of github.com/microsoft/Microsoft-Rocketbox> Tools/characters/rb_build_cast.sh [id ...]
# A shallow, blob-less clone is enough (git clone --depth 1 --filter=blob:none --no-checkout); files are read with git show.
set -euo pipefail
HERE="$(cd "$(dirname "$0")" && pwd)"; ROOT="$HERE/../.."
RES="$ROOT/Assets/TheLastCounty/Resources/Characters"
WORK="${RB_WORK:-$(mktemp -d)}"
: "${RB_REPO:?set RB_REPO to a clone of microsoft/Microsoft-Rocketbox}"
grep -v '^#' "$HERE/rb_cast.txt" | while read -r id av size lead ops; do
  [ -z "$id" ] && continue
  if [ $# -gt 0 ] && [[ " $* " != *" $id "* ]]; then continue; fi
  name="$(basename "$av")"; src="$WORK/$av"
  git -C "$RB_REPO" ls-tree -r --name-only HEAD "Assets/Avatars/$av" | grep -E '_facial\.fbx$|\.tga$' | while IFS= read -r f; do
    o="$WORK/${f#Assets/Avatars/}"; mkdir -p "$(dirname "$o")"; [ -f "$o" ] || git -C "$RB_REPO" show "HEAD:$f" > "$o" < /dev/null
  done
  drop="$(tr ',' '\n' <<< "${ops:--}" | sed -n 's/^drop=//p')"
  blender -b -P "$HERE/rb_convert.py" -- "$src/Export/${name}_facial.fbx" "$id" "$RES/Meshes" "$RES/Tex" "$size" "$lead" "${drop:--}" | grep RBC
  python3 "$HERE/rb_costume.py" "$RES/Meshes" "$RES/Tex" "$id" "$src/Textures" "${ops:--}"
done
