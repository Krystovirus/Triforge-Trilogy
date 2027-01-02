#!/bin/bash
# The launcher's real page used as a player does, hidden: its options (lists, bars, the keyboard, the mouse), the way back from a mod to its
# list, a controller, a patch put on a game, the question on its look, RetroAchievements (a site of this computer: tools/retro/site.py), the GD Editor opened from it (its last build is copied there first). Before each version (skill build-release, step 3), and after any change of src/Triforge.Launcher/ui.
#   bash tools/launcher-check.sh [look|look-again|options|way-back|controller|patch|retro|editor ...]     (about a minute; "ALL OK" for each, exit code 1 otherwise)
# On local/tf_launcher_test (a game folder with a profile named "test"); the pictures: local/launcher-check/NAME.
R=$(cd "$(dirname "$0")/.." && pwd); cd "$R" || exit 1
W=$(pwd -W); out=local/launcher-check; mkdir -p "$out" local/published-mods; bad=0
[ -f local/published-mods/index.json ] || curl -sSf -m 30 https://raw.githubusercontent.com/Lejiww/Triforge-mods/main/index.json -o local/published-mods/index.json || exit 1
# (the web view of the launcher before keeps its folder a moment: one opened meanwhile has no debugging port)
stop() { powershell -NoProfile -Command "
  function Get-Ours(\$name) { Get-CimInstance Win32_Process -Filter \"Name='\$name'\" | Where-Object { \$_.CommandLine -like '*tf_launcher_test*' } }
  Get-Ours TriforgeLauncher.exe | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force -ErrorAction SilentlyContinue }
  for (\$i = 0; \$i -lt 12 -and (Get-Ours msedgewebview2.exe); \$i++) { Start-Sleep -Milliseconds 250 }
  Get-Ours msedgewebview2.exe | ForEach-Object { Stop-Process -Id \$_.ProcessId -Force -ErrorAction SilentlyContinue }"; }
trap 'stop; [ -n "$site" ] && kill $site 2>/dev/null' EXIT
# (a build made before the version changed asks for its look again, over every page: 11 FAIL for nothing, 02/01/2027)
built=$(powershell -NoProfile -Command "(Get-Item '$W/src/Triforge.Launcher/bin/Debug/net9.0/TriforgeLauncher.dll').VersionInfo.ProductVersion" | tr -d '\r' | sed 's/[+-].*//')
[ "$built" = "$(tr -d ' \r\n' < docs/release/VERSION)" ] || { echo "the Debug launcher is $built, docs/release/VERSION says $(cat docs/release/VERSION): build it first"; exit 1; }
[ $# -gt 0 ] || set -- look look-again options way-back controller patch retro editor
for steps in "$@"; do
  stop; port=$((9300 + RANDOM % 600)); more=
  if [[ "$steps" = retro* ]]; then   # (its own site, no account at first)
    rm -rf local/tf_launcher_test/LauncherData/retro; python -X utf8 tools/retro/site.py 8790 "$out/retro-site.log" & site=$!; more=--TF_RETRO_HOST=http://127.0.0.1:8790
  fi
  if [ "$steps" = editor ]; then mkdir -p local/tf_launcher_test/Editor; cp -r src/Triforge.Editor/bin/Debug/net9.0/. local/tf_launcher_test/Editor/; fi
  # the question on the look is asked by the trials "look" and "look-again" alone, and answered already for the others: it would stand before their pages
  python - "$W/local/tf_launcher_test/LauncherData/settings.json" "$steps" <<'EOP'
import json, os, sys
s = json.load(open(sys.argv[1], encoding='utf-8-sig')) if os.path.exists(sys.argv[1]) else {}
for k in ('lookAnswered', 'lookVersion', 'style', 'moving'): s.pop(k, None)
if sys.argv[2] == 'look-again': s.update(lookAnswered='dark', style='dark', lookVersion='1.13.2')
elif sys.argv[2] != 'look': s.update(lookAnswered='night', style='night', lookVersion=open('docs/release/VERSION').read().strip())
json.dump(s, open(sys.argv[1], 'w', encoding='utf-8'), indent=2)
EOP
  ( powershell -NoProfile -ExecutionPolicy Bypass -File tools/run-hidden.ps1 "$W/src/Triforge.Launcher/bin/Debug/net9.0/TriforgeLauncher.exe" 90 \
      "--GAME=$W/local/tf_launcher_test" "--DEVPORT=$port" "--CATALOG=$W/local/published-mods/index.json" $more > "$out/$steps.run" 2>&1 & )
  sleep 3
  echo "== $steps"; node tools/launcher-check/drive.mjs $port "$W/tools/launcher-check/$steps.mjs" "$W/$out/$steps" || bad=1
done
exit $bad
