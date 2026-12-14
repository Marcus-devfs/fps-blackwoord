#!/usr/bin/env bash
# Gera o build macOS (Apple Silicon) de THE LAST COUNTY sem abrir o Editor.
# Uso:  ./build_mac.sh            (procura o Unity 6 instalado pelo Unity Hub)
#       UNITY=/caminho/Unity ./build_mac.sh
set -euo pipefail
cd "$(dirname "$0")"
PROJECT="$PWD"

if [ -z "${UNITY:-}" ]; then
  for c in /Applications/Unity/Hub/Editor/6000.*/Unity.app/Contents/MacOS/Unity; do
    [ -x "$c" ] && UNITY="$c"
  done
fi
if [ -z "${UNITY:-}" ] || [ ! -x "$UNITY" ]; then
  echo "Unity 6 (6000.x) não encontrado em /Applications/Unity/Hub/Editor."
  echo "Instale pelo Unity Hub ou rode: UNITY=/caminho/para/Unity ./build_mac.sh"
  exit 1
fi

echo "Usando: $UNITY"
echo "Compilando... (log em build.log; a primeira vez importa o projeto e pode levar alguns minutos)"
set +e
"$UNITY" -batchmode -quit -projectPath "$PROJECT" \
  -buildTarget OSXUniversal \
  -executeMethod TheLastCounty.EditorTools.BuildScript.BuildMacOS \
  -logFile "$PROJECT/build.log"
STATUS=$?
set -e

APP="$PROJECT/Builds/macOS/TheLastCounty.app"
if [ $STATUS -ne 0 ] || [ ! -d "$APP" ]; then
  echo "Falha no build (código $STATUS). Veja as últimas linhas de build.log:"
  tail -n 40 "$PROJECT/build.log" || true
  exit 1
fi

xattr -dr com.apple.quarantine "$APP" 2>/dev/null || true
codesign --force --deep --sign - "$APP" 2>/dev/null || true
ZIP="$PROJECT/Builds/macOS/TheLastCounty-Mac.zip"
rm -f "$ZIP"
ditto -c -k --sequesterRsrc --keepParent "$APP" "$ZIP"
echo "Build pronto: $APP"
echo "Zip:          $ZIP"
if [ "${SMOKE:-0}" = "1" ]; then
  (cd "$PROJECT/Builds/macOS" && bash "$PROJECT/ci/mac_smoke_test.sh" "TheLastCounty.app")
fi
echo "Para jogar:  open \"$APP\""
