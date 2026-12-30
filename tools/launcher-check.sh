#!/bin/bash
# The launcher's real page used as a player does, hidden: its options (lists, bars, the keyboard, the mouse), the way back from a mod to its
# list, a controller, a patch put on a game. Before each version (skill build-release, step 3), and after any change of src/Triforge.Launcher/ui.
#   bash tools/launcher-check.sh [options|way-back|controller|patch ...]     (about a minute; "ALL OK" for each, exit code 1 otherwise)
# On local/tf_launcher_test (a game folder with a profile named "test"); the pictures: local/launcher-check/NAME.
R=$(cd "$(dirname "$0")/.." && pwd); cd "$R" || exit 1
W=$(pwd -W); out=local/launcher-check; mkdir -p "$out" local/published-mods; bad=0
[ -f local/published-mods/index.json ] || curl -sSf -m 30 https://raw.githubusercontent.com/Lejiww/Triforge-mods/main/index.json -o local/published-mods/index.json || exit 1
stop() { powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='TriforgeLauncher.exe'\" | Where-Object { \$_.CommandLine -like '*tf_launcher_test*' } | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force }" > /dev/null 2>&1; }
[ $# -gt 0 ] || set -- options way-back controller patch
for steps in "$@"; do
  stop; port=$((9300 + RANDOM % 600))
  ( powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-hidden.ps1 "$W/src/Triforge.Launcher/bin/Debug/net9.0/TriforgeLauncher.exe" 90 \
      "--GAME=$W/local/tf_launcher_test" "--DEVPORT=$port" "--CATALOG=$W/local/published-mods/index.json" > "$out/$steps.run" 2>&1 & )
  sleep 3
  echo "== $steps"; node tools/launcher-check/drive.mjs $port "$W/tools/launcher-check/$steps.mjs" "$W/$out/$steps" || bad=1
done
stop; exit $bad
