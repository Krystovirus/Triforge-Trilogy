#!/bin/bash
# A game joined from another device, as players do it: the one who has the game is still in their menu when the other comes in, and closes it seconds
# later. Compulsory before each version (skill build-release, step 3): in 1.13.0 and 1.13.1 the one who joined saw a picture that never moved, while their
# Link walked on the other's screen; every trial had joined a game already running.
#   bash tools/TestProbe/lan.sh [WORD]      (about two minutes and a half, hidden and silent; WORD: only the cases whose name holds it)
# TF_BUILD=FOLDER: another build than the Debug one (a release unpacked). Without a mod and with every published one, a good Wi-Fi and a bad one, the
# HD effects at 120 pictures a second. A line per case, OK or FAIL and why; pictures and logs: local/lan/NAME.
R=$(cd "$(dirname "${BASH_SOURCE[0]}")/../.." && pwd); cd "$R" || exit 1
B=${TF_BUILD:-$R/src/Triforge/bin/${TF_CONFIG:-Debug}/net9.0}; . tools/usercopy.sh
only=$1; out=local/lan; mkdir -p "$out"; rm -f "$out"/*/FAILED
want() { [ -z "$only" ] || [[ "$1" == *"$only"* ]]; }
want mods && { bash tools/TestProbe/published-mods.sh "$out/mods.all" || exit 1; }
rm -rf "$out/mods.all/LinkToTheFirst" "$out/mods.all/ZeldaII"   # (other games by themselves: they open their page at the start and wait for their own ROM)

# one FOLDER MODS "settings" [VAR=VALUE...]: a game of its own, from its start to its last picture
one() {
  local name=$1 mods=$2 set=$3 T=$R/local/tf_lan_${1//\//_} i; shift 3
  rm -rf "$T" "$out/$name"; mkdir -p "$T/saves" "$T/Mods" "$out/$name"
  cp -r "$B"/*.dll "$B"/Triforge.exe "$B"/Triforge.runtimeconfig.json "$B"/Triforge.deps.json "$B"/Content "$B"/runtimes "$T/" 2>/dev/null
  cp -r "${TF_ASSETS:-$R/src/Triforge/bin/Debug/net9.0/Assets}" "$T/"
  [ "$mods" = mods ] && cp -r "$out/mods.all"/* "$T/Mods/"
  # (what the launcher keeps beside the game's data, on one device only: a phone films no title. It is the same game; 1.14.0 to 1.15.1 refused it)
  [ "$name" = beside/guest ] && for i in title-scene.bin title.tfclip rom.json rom.sfc original.sfc; do echo "$i $RANDOM" > "$T/Assets/$i"; done
  # (a patch the player put on their game, a translation: the same one on both, whatever it is called; then on the guest's only. local/lan-patched: that game's data)
  if [[ "$name" = patch/* || "$name" = patch_one/guest ]]; then
    cp local/lan-patched/* "$T/Assets/"; printf '{ "Patch": { "Names": [ "%s" ] } }' "$([ "$name" = patch/host ] && echo "Translation (1)" || echo "My translation")" > "$T/Assets/rom.json"
  fi
  cp "$U/saves/sram.dat" "$T/saves/"; for i in 1 2 3; do cp "$U/saves/file$i.json" "$T/saves/" 2>/dev/null; done
  python tools/settings_edit.py "$U/settings.json" "$T/settings.json" display.resolution=1280x720 display.showFps=off display.showPlayTime=off audio.enabled=false \
    system.autosave=false system.skipIntro=true controls.stickAsDpad=true "effects.*=false" display.filter= display.screenEffect= $set > /dev/null
  python tools/settings_edit.py "$T/saves/file1.json" "$T/saves/file1.json" openWorld=false achievements=false > /dev/null
  (cd "$T" && env TF_NOTOASTS=1 "$@" powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$R/tools/run-hidden.ps1")" Triforge.exe 90 > /dev/null 2>&1)
  cp "$T"/zelda_debug.log "$T"/crash-report.txt "$out/$name/" 2>/dev/null
  for i in $(seq 40); do { : >> "$T/Triforge.Game.dll"; } 2>/dev/null && break; sleep 0.25; done
  rm -rf "$T"
}

# over FOLDER: that program ends (this one, by its own folder)
over() {
  powershell -NoProfile -Command "Get-CimInstance Win32_Process -Filter \"Name='Triforge.exe'\" | ? { \$_.ExecutablePath -like '*\\local\\tf_lan_${1//\//_}\\*' } | % { Stop-Process -Id \$_.ProcessId -Force -ErrorAction SilentlyContinue }"
}

# pair NAME GROUP none|mods "settings" [VAR=VALUE...]: the one who has the game in file 1, the game opened to the network from their menu, which closes two
# seconds after the other came in (--TF_LAN=menu). Then both walk, the host again and again, the guest at frames 1020 and 1220.
hold=""; for i in $(seq 100 30 370); do hold="$hold$i-$((i+3)):256;"; done
walk=""; for i in $(seq 900 200 40000); do walk="$walk$i-$((i+30)):DPadLeft;$((i+100))-$((i+130)):DPadRight;"; done
pair() {
  local name=$1 group=$2 mods=$3 set=$4 h g i others=""; shift 4
  want "$name" || return 0
  h=$(cygpath -w "$R/$out/$name/host") g=$(cygpath -w "$R/$out/$name/guest")
  one "$name/host" "$mods" "$set" TF_LANLOCAL=$group TF_LAN=menu TF_OPEN=pause:430 TF_HOLD="$hold" "$@" TF_PAD="0:1-99999:;$(sed 's/[0-9]*-/0:&/g' <<< "$walk")" TF_SHOT="-1,420;99999,$h" &
  for i in $(seq 2 ${GUESTS:-1}); do   # (the others, each at its own time)
    { sleep $((i - 1)); one "$name/guest$i" "$mods" "$set" TF_LANLOCAL=$group TF_LAN=join "$@" TF_PAD="0:1-99999:;0:1020-1060:DPadRight;0:1220-1260:DPadUp;" TF_SHOT="-1,1000;1100;1200;1300;1500,$g$i"; } &
    others="$others $!"
  done
  one "$name/guest" "$mods" "$set" TF_LANLOCAL=$group TF_LAN=join "$@" TF_PAD="0:1-99999:;0:1020-1060:DPadDown;0:1220-1260:DPadUp;" TF_SHOT="-1,1000;1100;1200;1300;1700,$g"
  [ -z "$others" ] || wait $others
  over "$name/host"   # (the guests are done)
  wait
  for i in "" $(seq 2 ${GUESTS:-1}); do python -X utf8 tools/TestProbe/lan_seen.py "$name" "$out/$name" "guest$i"; done
}

# refused NAME GROUP "WORDS": the one who joins has not the same game: not let in, and told why in those words
refused() {
  want "$1" || return 0
  one "$1/host" none "" TF_LANLOCAL=$2 TF_LAN=menu TF_OPEN=pause:430 TF_HOLD="$hold" TF_PAD="0:1-99999:;" TF_SHOT="-1,420;99999999,$(cygpath -w "$R/$out/$1/host")" &
  one "$1/guest" none "" TF_LANLOCAL=$2 TF_LAN=join TF_SHOTPICTURES=1 TF_SHOT="-1,1500,$(cygpath -w "$R/$out/$1/guest")"
  over "$1/host"; wait
  if grep -q "is not let in (not the same game: .*$3" "$out/$1/host/zelda_debug.log"; then echo "OK   $1: $(grep -o "not the same game: .*" "$out/$1/host/zelda_debug.log" | head -1)"
  else echo "FAIL $1: not told \"$3\""; echo x > "$out/$1/FAILED"; fi
}

# cut NAME GROUP: the network of the one who joined is cut for four seconds; they are back by themselves, and it goes on
cutoff() {
  want "$1" || return 0
  one "$1/host" none "" TF_LANLOCAL=$2 TF_LAN=menu TF_OPEN=pause:430 TF_HOLD="$hold" TF_PAD="0:1-99999:;" TF_SHOT="-1,420;99999999,$(cygpath -w "$R/$out/$1/host")" &
  one "$1/guest" none "" TF_LANLOCAL=$2 TF_LAN=join TF_LANCUT=1000,4 TF_SHOT="-1,900;99999999,$(cygpath -w "$R/$out/$1/guest")" &
  for i in $(seq 200); do [ "$(grep -c "in the game of" "$R/local/tf_lan_$1_guest/zelda_debug.log" 2>/dev/null)" = 2 ] && break; sleep 0.25; done
  sleep 10; over "$1/host"; sleep 6; over "$1/guest"; wait
  python -X utf8 - "$1" "$out/$1/guest/zelda_debug.log" <<'PY'
import re, sys
log = open(sys.argv[2], encoding="utf-8", errors="replace").read()
came, lost = ([int(f) for f in re.findall(r"\[F(\d+)\] \[LAN\] " + w, log)] for w in ("in the game of", "the network is lost"))
after = lost[1] - came[1] if len(came) == 2 and len(lost) == 2 else 0
print(f"{'OK' if after > 400 else 'FAIL'} {sys.argv[1]}: in the game {len(came)} times, {after} frames once back")
PY
}

[ "${BASH_SOURCE[0]}" = "$0" ] || return 0   # (lan_apart.sh takes what is above)

HD="effects.water=true effects.reflections=true effects.lights=true effects.ambience=true effects.cloudShadows=true effects.atmosphere=true effects.softShadows=true"
SMOOTH="display.motionSmoothing=true display.fpsLimit=120"
BAD="TF_LANLAG=20,60,8"   # each message 20 to 60 ms late, 8 in 100 lost
pair plain 1 none "" & pair badwifi 2 none "" $BAD & pair hd120 3 none "$HD $SMOOTH" & wait
pair mods 1 mods "" & pair mods_badwifi 2 mods "$HD $SMOOTH" $BAD & wait
cutoff cut 4 & GUESTS=3 pair three 5 none "" & pair beside 6 none "" & wait
if [ -d local/lan-patched ]; then pair patch 1 none "" & refused patch_one 2 "patch My translation" & wait; fi
