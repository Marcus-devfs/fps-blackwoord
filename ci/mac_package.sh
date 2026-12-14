#!/usr/bin/env bash
# Uso: ci/mac_package.sh TheLastCounty.app TheLastCounty-Mac.zip   (roda no macOS)
# Confere que o app é ARM64, aplica assinatura ad-hoc e gera o .zip distribuível.
set -euo pipefail
APP="$1"; ZIP="$2"
[ -d "$APP" ] || { echo "::error::$APP não encontrado"; exit 1; }

EXE_NAME=$(/usr/libexec/PlistBuddy -c "Print :CFBundleExecutable" "$APP/Contents/Info.plist")
EXE="$APP/Contents/MacOS/$EXE_NAME"
chmod +x "$EXE"
echo "Executável: $EXE"
ARCHS=$(lipo -archs "$EXE")
echo "Arquiteturas: $ARCHS"
case " $ARCHS " in
  *" arm64 "*) echo "OK: contém arm64 (Apple Silicon)";;
  *) echo "::error::O executável não contém arm64 ($ARCHS)"; exit 1;;
esac

xattr -cr "$APP"
codesign --force --deep --sign - "$APP"
codesign --verify --deep --strict --verbose=2 "$APP"

rm -f "$ZIP"
ditto -c -k --sequesterRsrc --keepParent "$APP" "$ZIP"
ls -la "$ZIP"
shasum -a 256 "$ZIP"
