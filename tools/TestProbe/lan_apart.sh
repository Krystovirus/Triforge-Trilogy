#!/bin/bash
# Players on several devices who go each their own way and meet again: out of Link's house (where the test copy's file 1 begins) and back into it, one
# player taken to another by the menu and by the map, the network cut while they are apart. Compulsory before each version, after lan.sh, which it takes
# its functions from (skill build-release, step 3).
#   bash tools/TestProbe/lan_apart.sh [WORD]      (about four minutes, hidden and silent; WORD: only the cases whose name holds it)
# A line per case, OK or FAIL and why (lan_apart_seen.py): who parted, who met, that the games stayed the same. Pictures and logs: local/lan/NAME.
. "$(dirname "${BASH_SOURCE[0]}")/lan.sh" "$1"

# away NAME GROUP none|mods "settings" "host's buttons" "guest's" ["guest 2's"] "MEETINGS" [VAR=VALUE...]: the game is open from the start, the others
# come in. MEETINGS: how many times each device must have met the others again (host guest [guest2]). HOSTVARS, GUESTVARS: settings of one of them only.
SHOTS=${SHOTS:-"1000;1150;1300;1450;1600;1750;1900;2050;2200"}
away() {
  local name=$1 group=$2 mods=$3 set=$4 host=$5 guest=$6 guest2=$7 meet=$8; shift 8
  want "$name" || return 0
  one "$name/host" "$mods" "$set" TF_LANLOCAL=$group TF_LAN=open TF_HOLD="$hold" "$@" $HOSTVARS TF_PAD="0:1-99999:;$host" TF_SHOT="-1,$SHOTS;2500,$(cygpath -w "$R/$out/$name/host")" &
  [ -z "$guest2" ] || { sleep 1; one "$name/guest2" "$mods" "$set" TF_LANLOCAL=$group TF_LAN=join "$@" TF_PAD="0:1-99999:;$guest2" TF_SHOT="-1,$SHOTS,$(cygpath -w "$R/$out/$name/guest2")"; } &
  one "$name/guest" "$mods" "$set" TF_LANLOCAL=$group TF_LAN=join "$@" $GUESTVARS TF_PAD="0:1-99999:;$guest" TF_SHOT="-1,$SHOTS,$(cygpath -w "$R/$out/$name/guest")" &
  wait $(jobs -p)
  python -X utf8 tools/TestProbe/lan_apart_seen.py "$name" "$out/$name" $meet
}

# out of the house (about frame 1095), a step, and back in
OUT="0:1020-1120:DPadDown;" BACK="0:1250-1262:DPadDown;0:1350-1470:DPadUp;"
STAYS="0:1100-1130:DPadLeft;0:1200-1230:DPadRight;" END="0:1800-1830:DPadLeft;0:1950-1980:DPadRight;" END2="0:1850-1880:DPadRight;0:2000-2030:DPadLeft;"

cases() {   # cases SUFFIX GROUP none|mods "settings" [VAR=VALUE...]
  local x=$1 g=$2 m=$3 s=$4; shift 4
  # the one who joined goes and comes back; the host does; the host comes where the other one is; two meet outside without the host, then all are in the house again
  away goes$x $((g)) $m "$s" "$STAYS$END" "$OUT$BACK$END2" "" "1 1" "$@" &
  away hostgoes$x $((g+1)) $m "$s" "$OUT$BACK$END" "$STAYS$END2" "" "1 1" "$@" &
  away hostfollows$x $((g+2)) $m "$s" "0:1400-1500:DPadDown;$END" "${OUT}0:1250-1270:DPadLeft;$END2" "" "1 1" "$@" &
  away threeapart$x $((g+3)) $m "$s" "$STAYS$END" "${OUT}0:1200-1220:DPadLeft;0:1600-1620:DPadRight;0:1640-1760:DPadUp;$END2" "0:1300-1400:DPadDown;0:1700-1710:DPadDown;0:1900-2000:DPadUp;" "2 2 2" "$@" &
  wait
}

[ "${BASH_SOURCE[0]}" = "$0" ] || return 0
# (never more than nine games at once: slower, their buttons come at the wrong moments)
cases "" 11 none ""
cases _bad 31 none "effects.water=true effects.lights=true effects.softShadows=true display.motionSmoothing=true display.fpsLimit=120" TF_LANLAG=20,60,8
# (these games run faster than a clock, and a page takes no press in its first third of a second: the presses that follow its opening come 90 frames later)
# to the other one: by the menu's Players, "Go to a player" (the one who joined, then the host), and by the players' map
MENU="0:1322-1326:DPadDown;0:1336-1340:DPadDown;0:1360-1364:B;0:1400-1404:DPadDown;"
( GUESTVARS=TF_OPEN=pause:1300; away goto 41 none "" "$STAYS$END" "$OUT${MENU}0:1450-1454:B;$END2" "" "1 1" ) &
( HOSTVARS=TF_OPEN=pause:1300; away gotohost 42 none "" "$OUT${MENU}0:1450-1454:B;$END" "$STAYS$END2" "" "1 1" ) &
( GUESTVARS=TF_OPEN=pause:1300; away mapgo 43 none "" "$STAYS$END" "$OUT${MENU}0:1415-1419:DPadDown;0:1500-1504:B;0:1600-1604:DPadDown;0:1700-1704:B;$END2" "" "1 1" ) &
wait
# the network of the one who is elsewhere is cut for two seconds (the host has not missed them yet: they stood still for 15 seconds), alone there, with a third player in the house, with one beside them
( GUESTVARS=TF_LANCUT=1300,2; away cutalone 44 none "" "$STAYS$END" "$OUT$END2" "" "0 0" ) &
( GUESTVARS=TF_LANCUT=1300,2; away cutapart 45 none "" "$STAYS$END" "$OUT" "0:1150-1180:DPadDown;0:2050-2080:DPadRight;" "0 0 0" ) &
( GUESTVARS=TF_LANCUT=1450,2; away cutleader 46 none "" "$STAYS$END" "$OUT" "0:1200-1300:DPadDown;0:2050-2080:DPadRight;" "0 1 1" ) &
wait
cases _mods 21 mods ""
