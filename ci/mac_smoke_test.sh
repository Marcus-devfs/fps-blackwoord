#!/usr/bin/env bash
# Uso: ci/mac_smoke_test.sh TheLastCounty.app   (roda no macOS)
# Executa o jogo compilado com -tlcSmokeTest: carrega o mundo, inicia um novo jogo, percorre
# todas as etapas das 3 missões (teleporta até cada objetivo, elimina os inimigos gerados),
# abre o diário e a tela final. Falha se o jogo registrar qualquer erro/exceção ou travar.
set -uo pipefail
APP="$1"
WORK="$(pwd)"
TMP="$(mktemp -d)"
ditto "$APP" "$TMP/$(basename "$APP")"
EXE_NAME=$(/usr/libexec/PlistBuddy -c "Print :CFBundleExecutable" "$APP/Contents/Info.plist")
EXE="$TMP/$(basename "$APP")/Contents/MacOS/$EXE_NAME"

run() { # $1 = log file, rest = extra args
  local log="$1"; shift
  rm -f "$log"
  # the in-game watchdog (-tlcSmokeTimeout) fires first and logs where the run stood; this kill is the last resort
  "$EXE" -batchmode -tlcSmokeTest -tlcSmokeTimeout 2400 -logFile "$log" "$@" &
  local pid=$! waited=0
  while kill -0 "$pid" 2>/dev/null; do
    sleep 5; waited=$((waited + 5))
    if [ $waited -ge 2500 ]; then echo "Tempo esgotado; encerrando o jogo."; kill -9 "$pid" 2>/dev/null; break; fi
  done
  wait "$pid" 2>/dev/null; local code=$?
  echo "Processo terminou com código $code após ~${waited}s"
  return 0
}

echo "== Tentativa 1: com dispositivo gráfico (Metal) =="
run "$WORK/smoke.log" -tlcShots "$WORK/shots"
LOG="$WORK/smoke.log"
if ! grep -q "TLC_SMOKE start" "$LOG" 2>/dev/null; then
  echo "O jogo não iniciou com gráficos neste runner; tentando sem dispositivo gráfico (-nographics)."
  tail -n 30 "$LOG" 2>/dev/null || true
  echo "== Tentativa 2: -nographics =="
  run "$WORK/smoke-nographics.log" -nographics
  LOG="$WORK/smoke-nographics.log"
fi

echo "---- linhas do smoke test ----"
grep "TLC_SMOKE" "$LOG" || true
echo "------------------------------"
if grep -q "TLC_SMOKE_RESULT phase=complete errors=0" "$LOG"; then
  echo "SMOKE TEST APROVADO"
  exit 0
fi
echo "::error::Smoke test falhou. Primeiras exceções/erros do log:"
grep -n -m 20 -E "Exception|Error|error CS" "$LOG" || true
echo "---- fim do log ----"
tail -n 80 "$LOG" || true
exit 1
