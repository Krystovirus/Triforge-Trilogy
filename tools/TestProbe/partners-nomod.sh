#!/bin/bash
# Several players in a game without a single mod, the Probe neither: compulsory before each version (skill build-release, step 3). 1.13.0 came out with
# players 2 to 4 invisible there, all its trials having the Probe on.
#   bash tools/TestProbe/partners-nomod.sh [WORD]        (about a minute, hidden and silent; WORD: only the cases whose name holds it)
# TF_BUILD=FOLDER: another build than the Debug one (a release unpacked). Four simulated controllers come in by the pause menu's Players, then each walks
# their own way. A line per case, OK or FAIL and why: each one's color is looked for in the picture. Pictures: local/partners-nomod/NAME.
R=$(cd "$(dirname "$0")/../.." && pwd); cd "$R" || exit 1
B=${TF_BUILD:-$R/src/Triforge/bin/${TF_CONFIG:-Debug}/net9.0}; . tools/usercopy.sh
only=$1; out=local/partners-nomod; mkdir -p "$out"

# run NAME PLAYERS PADS FRAMES "settings" "file options" [VAR=VALUE...]
run() {
  local name=$1 players=$2 pads=$3 frames=$4 set=$5 fileset=$6; shift 6
  [ -z "$only" ] || [[ "$name" == *"$only"* ]] || return 0
  local T=$R/local/tf_nomod_$name i hold=""
  rm -rf "$T"; mkdir -p "$T/saves" "$T/Mods" "$out/$name"; rm -f "$out/$name"/*
  cp -r "$B"/*.dll "$B"/Triforge.exe "$B"/Triforge.runtimeconfig.json "$B"/Triforge.deps.json "$B"/Content "$B"/runtimes "$T/" 2>/dev/null
  cp -r "${TF_ASSETS:-$R/src/Triforge/bin/Debug/net9.0/Assets}" "$T/"
  cp "$U/saves/sram.dat" "$T/saves/"; for i in 1 2 3; do cp "$U/saves/file$i.json" "$T/saves/" 2>/dev/null; done
  python tools/settings_edit.py "$U/settings.json" "$T/settings.json" display.resolution=1280x720 display.showFps=off display.showPlayTime=off audio.enabled=false \
    system.autosave=false system.skipIntro=true controls.stickAsDpad=true "effects.*=false" display.filter= display.screenEffect= $set > /dev/null
  python tools/settings_edit.py "$T/saves/file1.json" "$T/saves/file1.json" openWorld=false achievements=false itemsOnLR=true $fileset > /dev/null
  [ -n "$NOSTART" ] || for i in $(seq 100 30 370); do hold="$hold$i-$((i+3)):256;"; done
  (cd "$T" && env TF_NOTOASTS=1 TF_HOLD="$hold$HOLD" TF_PAD="$pads" TF_SHOT="-1,$frames,$(cygpath -w "$R/$out/$name")" "$@" \
    powershell -NoProfile -ExecutionPolicy Bypass -File "$(cygpath -w "$R/tools/run-hidden.ps1")" Triforge.exe 70 > /dev/null 2>&1)
  cp "$T"/zelda_debug.log "$T"/crash-report.txt "$out/$name/" 2>/dev/null
  for i in $(seq 40); do { : >> "$T/Triforge.Game.dll"; } 2>/dev/null && break; sleep 0.25; done
  rm -rf "$T"
  python -X utf8 tools/TestProbe/partners_seen.py "$name" "$out/$name" "$players"
}

WAY=("" DPadDown DPadRight DPadLeft)
# The controllers: there from the start; Players opened (the second line of the pause menu), 2 to 4 come in by the button that confirms (B, as the game's own A), the first one starts; then each their own way.
come() {   # come PLAYERS
  local n=$1 i p=""
  for i in $(seq 0 $((n-1))); do p="$p$i:1-99999:;"; done
  p="${p}0:720-724:DPadDown;0:760-764:B;"
  for i in $(seq 1 $((n-1))); do p="$p$i:$((800+30*i))-$((804+30*i)):B;"; done
  for i in $(seq 1 $((n-1))); do p="$p$i:1560-$((1580+10*i)):${WAY[$i]};"; done
  echo "${p}0:1500-1506:B;"
}
F="${FRAMES:-1490;1550;1640;1700}"
OPEN=TF_OPEN=pause:700
run split2 2 "$(come 2)" "$F" "display.playersOneScreen=false" "" $OPEN &
run split4 4 "$(come 4)" "$F" "display.playersOneScreen=false" "" $OPEN &
run one4 4 "$(come 4)" "$F" "display.playersOneScreen=true" "" $OPEN &
# out of Link's house, all of them taken along; then the map, with each one's head on it
run out4 4 "$(come 4)0:1720-1900:DPadDown;1:2050-2090:DPadDown;1:2091-2125:DPadRight;2:2050-2075:DPadDown;2:2076-2110:DPadLeft;3:2050-2065:DPadDown;3:2066-2110:DPadRight;" "1950;2260" "display.playersOneScreen=false" "" $OPEN &
run map3 3 "$(come 3)0:1720-1900:DPadDown;1:2050-2100:DPadDown;2:2050-2090:DPadRight;0:2300-2306:Y;" "2260;2470;2478;2486;2494;2502;2510;2518" "display.playersOneScreen=false effects.worldMap=Original" "" $OPEN &
# one player: the items put on L and R shown under the one on Y; the line of items while L is held
HOLD="700-706:8;860-920:1024;890-896:128;960-1020:2048;990-996:128;1080-1086:8;1400-1500:1024" run items 1 "" "1300;1460" "" "showLRItems=true itemLine=true" &
HOLD="700-800:1024" run line 1 "" "680;780" "" "showLRItems=true itemLine=true" &
# two devices of the network: the game of the first one, seen by each; the second one's player walks
LAN="TF_LANLOCAL=1"
run lan_host 2 "0:1-99999:;" "1200;1400" "" "" $LAN TF_LAN=open &
NOSTART=1 run lan_guest 2 "0:1-99999:;0:900-930:DPadDown;" "1200;1400" "" "" $LAN TF_LAN=join &
# the effects, the smoothed motion (its pictures between two frames): to be looked at, the colors are not the game's there
[ "$only" = hd ] && run hd4 4 "$(come 4)0:1720-1900:DPadDown;1:2050-2090:DPadDown;1:2091-2125:DPadRight;2:2050-2075:DPadDown;2:2076-2110:DPadLeft;3:2050-2065:DPadDown;3:2066-2110:DPadRight;" "1550;2080;2260" \
  "effects.*=true effects.worldMap=realWorld effects.mapNames=off effects.glow=Off display.filter=scalefx display.motionSmoothing=true display.fpsLimit=120" "" $OPEN &
wait
