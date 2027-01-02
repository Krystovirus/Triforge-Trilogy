#!/bin/bash
# Every button of the game pressed, and what it does read in the game's memory: compulsory before each version (skill build-release, step 3).
#   bash tools/TestProbe/buttons.sh [WORD]        (about 2 minutes, hidden and silent; WORD: only the cases whose name holds it)
#   NEW="Randomizer" bash tools/TestProbe/buttons.sh        (that mod as built here in the place of the published one: before it is published)
# The Debug build, alone, then with every published mod together (tools/TestProbe/published-mods.sh), by a button mask, the keyboard and a
# simulated controller, an ordinary one and a Steam Controller (ProbeSteamPad); then the Randomizer with each kind of seed it knows (local/buttons/seeds: never in git), its own "L/R quick swap" and
# the game file's "Items on L and R" on and off; the dungeons' mechanisms with Open Dungeons. Four games at once, in local/tf_buttons1..4.
# A line per case, OK or FAIL and why; the exit code is 1 when one fails. Pictures and logs: local/buttons/runs/NAME.
R=$(cd "$(dirname "$0")/../.." && pwd); cd "$R" || exit 1
W=$(pwd -W); out=local/buttons/runs; mkdir -p "$out"
[ -n "$NO_FETCH" ] || bash tools/TestProbe/published-mods.sh local/buttons/mods || exit 1
rm -rf local/buttons/mods/LinkToTheFirst   # (another game by itself: it opens its page at the start and waits for its own ROM)
rm -rf local/buttons/mods/GoldenHandgun   # (its gun takes the bow's place: the bow is what Y is tried with, and what opens the eye)
rm -rf local/buttons/mods/QuickItemSelect   # (L and R are its own: held, they open its list, and pressed they change nothing)
for m in $NEW; do rm -rf "local/buttons/mods/$m"; cp -r "src/Triforge/bin/Debug/net9.0/Mods/$m" local/buttons/mods/ || exit 1; done   # (the mods not published yet: as built here)
export TF_USERCOPY=${TF_USERCOPY:-$W/local/Triforge_test}
only=$1

# The items given at the first frames of play, before the first press even when many mods make the start longer (the boomerang in hand, the bow before it and the hookshot after it), the boots, a sword.
ITEMS="170:F340=03,F341=01,F342=01,F343=0A,F345=01,F346=01,F34A=01,F34B=01,F34C=03,F355=01,F359=02,F379=6C,202=02,303=02"
# L R L R, X three times (the map: near, whole, closed), Start twice (the item menu; a mod's own closes by B), B, B, Y, A held: the pictures'
# numbers for the mask, the updates' for the others
MASK="760-766:1024;820-826:2048;880-886:1024;940-946:2048;1010-1016:512;1200-1206:512;1360-1366:512;1560-1566:8;1700-1706:8;1860-1866:1;2060-2066:1;2180-2186:2;2300-2360:256"
KEYS="620-626:C;680-686:V;740-746:C;800-806:V;880-886:S;1000-1006:S;1120-1126:S;1300-1306:Enter;1420-1426:Enter;1560-1566:Z;1720-1726:Z;1840-1846:A;1960-2040:X"
PAD="620-626:9;680-686:10;740-746:9;800-806:10;880-886:3;1000-1006:3;1120-1126:3;1300-1306:6;1420-1426:6;1560-1566:0;1720-1726:0;1840-1846:2;1960-2040:1"
SWAP="202=02>01>02>01>02" NOSWAP="202=02"
BUTTONS="3c=00>08/09 301=00>80 5d=00>11"
REST="10+11=0900>0e07>0900>0e01>0900 $BUTTONS" OWNMENU="10+11=0900>0e07>0900 ui=-|*|- $BUTTONS"

# run NAME COPY MODS|- WANTED VAR=VALUE... : one game; WANTED: "ADDRESS=V>V>V ..." (202 must be exactly that, the others hold it in that order)
run() {
  local name=$1 copy=$2 mods=$3 want=$4; shift 4
  [ -z "$only" ] || [[ "$name" == *"$only"* ]] || return 0
  local T=$R/local/$copy
  rm -rf "$T/Mods"
  local hold=$MASK frames="740;1100;1300;1480;1640;1800;1960;2080;2220;2420" extra="" i
  [ "$mods" = - ] || extra=".=$W/$mods/."
  for v in "$@"; do case $v in HOLD=*) hold=${v#HOLD=};; FRAMES=*) frames=${v#FRAMES=};; esac; done
  env TF_AUTOTEST="$W/local/$copy" EXTRA="$extra" PLOG=100000 LOGN=4000 PTIME=80 TF_FAST=1 TF_NOTOASTS=1 PSCRIPT="20-135:32" PRAMAT="$ITEMS" \
    PWATCH=202,10,11,3C,5D,301,642,468,ui FILESET="openWorld=false achievements=false itemsOnLR=true leftHanded=false" \
    SET="display.resolution=1280x720 display.showPlayTime=off effects.worldMap=Original" "$@" \
    bash tools/TestProbe/play.sh "$name" "$hold" "$frames" > "$out/$name.out" 2>&1
  for i in $(seq 40); do { : >> "$T/Triforge.Game.dll"; } 2>/dev/null && break; sleep 0.25; done   # (the program lets its files go a moment after it ends)
  rm -rf "$out/$name"; mkdir -p "$out/$name"; mv "$T"/shot_*.png "$out/$name/" 2>/dev/null; cp "$T/Mods/mods.log" "$T/zelda_debug.log" "$out/$name/" 2>/dev/null
  python -X utf8 - "$name" "$out/$name" "$want" <<'PY'
import os, re, sys
name, at, want = sys.argv[1:]
wrong, seen = [], []
def text(f):
    p = f'{at}/{f}'
    return open(p, encoding='utf-8', errors='replace').read() if os.path.exists(p) else ''
log = text('mods.log')
for m in re.finditer(r'watch f(\d+): (.*)', log):
    now = {**(seen[-1] if seen else {'ui': '-'}), **dict(p.split('=') for p in m[2].split())}
    if int(m[1]) <= (171 if '202' in want else 170): seen = [now]   # (what the items given leave: the start)
    else: seen.append(now)
if not seen: wrong.append('the game did not play')
crashes = text('zelda_debug.log').count('CRASH')
if crashes: wrong.append(f'{crashes} crash(es)')
errors = sorted({l[13:160] for l in log.splitlines() if 'ERROR' in l})
wrong += errors[:3]
for w in want.split():
    of, values = w.split('=', 1); values = values.replace('|', '>').split('>')
    got = []
    for s in seen:
        v = ''.join(s.get(a, '--') for a in of.split('+'))
        if not got or got[-1] != v: got.append(v)
    if of == '202': ok = got == values
    else:
        left = list(values)
        for v in got:
            if left and (v in left[0].split('/') or left[0] == '*' and v != '-'): left.pop(0)   # (08/09: one or the other, the first lasts an instant that a busy computer misses)
        ok = not left
    if not ok: wrong.append(f'{of}: wanted {">".join(values)}, got {">".join(got[:14])}')
print(('OK   ' if not wrong else 'FAIL ') + name + ('' if not wrong else ' : ' + ' ; '.join(wrong)))
sys.exit(1 if wrong else 0)
PY
}
S1="$SWAP $REST" S0="$NOSWAP $REST" M1="$SWAP $OWNMENU" M0="$NOSWAP $OWNMENU" M=local/buttons/mods
play() { run "$@"; }
KEYED=(TF_FAST= HOLD= TF_KEYS="$KEYS" FRAMES="1500;2200;3000;3800;4400;5200")
PADDED=(TF_FAST= HOLD= PPAD="$PAD" PPADEVERY=5000 PPADFOCUS=1 FRAMES="1500;2200;3000;3800;4400;5200")
swapped() { rm -rf "local/buttons/mods_$1"; cp -r "$M" "local/buttons/mods_$1"; mkdir -p "local/buttons/mods_$1/Randomizer/Seeds"; cp local/buttons/seeds/*.json "local/buttons/mods_$1/Randomizer/Seeds/"
  [ "$1" = quick ] && echo '{"Comfort": "{\"quickswap\":\"true\"}"}' > "local/buttons/mods_$1/Randomizer/settings.json"; }
swapped plain; swapped quick
{
play alone_mask tf_buttons1 - "$S1" & play alone_off tf_buttons2 - "$S0" FILESET="openWorld=false achievements=false itemsOnLR=false" &
play alone_keyboard tf_buttons3 - "$S1" "${KEYED[@]}" & play alone_controller tf_buttons4 - "$S1" "${PADDED[@]}" & wait
play mods_mask tf_buttons1 $M "$M1" & play mods_off tf_buttons2 $M "$M0" FILESET="openWorld=false achievements=false itemsOnLR=false" &
play mods_keyboard tf_buttons3 $M "$M1" "${KEYED[@]}" & play mods_controller tf_buttons4 $M "$M1" "${PADDED[@]}" & wait
play steam_controller tf_buttons1 - "$S1" "${PADDED[@]}" PPADKIND=steam & play mods_steam_controller tf_buttons2 $M "$M1" "${PADDED[@]}" PPADKIND=steam & wait
} > "$out/results.txt"
# An item put on X (the boomerang, the bow on Y): with a button of its own (the left stick's click, F) that uses it, and X opens the map near, whole, then closes it;
# without one, X uses it and Select opens the map.
FOUR="${ITEMS/202=02,303=02/202=01,303=03,656=02}" APART="controls.gamepadFourthItem=L3 controls.keyboardFourthItem=F"
fourth() { local name=$1 copy=$2 set=$3 want=$4; shift 4; run "fourth_$name" "$copy" - "$want" PRAMAT="$FOUR" SET="display.resolution=1280x720 display.showPlayTime=off effects.worldMap=Original $set" "$@"; }
{
fourth controller tf_buttons1 "$APART" "301=00>80>00 10+11=0900>0e07>0900 656=02" TF_FAST= HOLD= PPAD="620-626:7;880-886:3;1000-1006:3;1120-1126:3;1300-1306:7" PPADEVERY=5000 PPADFOCUS=1 PWATCH=10,11,301,656 FRAMES="1240;1500;2200;2700" &
fourth keyboard tf_buttons2 "$APART" "301=00>80>00 10+11=0900>0e07>0900 656=02" TF_FAST= HOLD= TF_KEYS="620-626:F;880-886:S;1000-1006:S;1120-1126:S;1300-1306:F" PWATCH=10,11,301,656 FRAMES="1240;1500;2200;2700" &
fourth on_x tf_buttons3 "" "301=00>80>00 10+11=0900>0e07>0900 656=02" TF_FAST= HOLD= PPAD="620-626:3;880-886:4;1000-1006:4;1120-1126:4;1300-1306:3" PPADEVERY=5000 PPADFOCUS=1 PWATCH=10,11,301,656 FRAMES="1240;1500;2200;2700" &
fourth in_menu tf_buttons4 "$APART" "10+11=0900>0e01>0900 656=02>03" TF_FAST= HOLD= PPAD="620-626:6;760-860:7;800-806:14;1100-1106:6" PPADEVERY=5000 PPADFOCUS=1 PWATCH=10,11,301,656,202 FRAMES="1400;1560;1700" & wait
} >> "$out/results.txt"
seed() { local name=$1 copy=$2 set=$3 file=$4 lr=$5 want=$6; run "seed_$name" "$copy" "local/buttons/mods_$set" "$want" RANDO_TESTSEED="$file" FILESET="openWorld=false achievements=false itemsOnLR=$lr"; }
{
seed race tf_buttons1 plain race_nospoiler true "$M1" & seed race_quick tf_buttons2 quick race_nospoiler false "$M1" & seed open_quick tf_buttons3 quick open false "$M1" & seed bosses_apart tf_buttons4 plain trin true "$M1" & wait
seed own_quick tf_buttons1 quick made_112 false "$M1" & seed own_forbids tf_buttons2 quick made_110 true "$M0" & seed archipelago tf_buttons3 quick ap_default false "$M1" & seed race_none tf_buttons4 plain race_nospoiler false "$M0" & wait
seed inverted tf_buttons1 quick made_0 false "${M1% *}" & seed enemies tf_buttons2 plain made_10 true "$M1" & seed bosses tf_buttons3 quick made_106 false "$M1" & seed two_players tf_buttons4 plain deux true "$M1" & wait
} >> "$out/results.txt"
# The rooms' mechanisms with every published mod, Open Dungeons among them: a statue pushed on its button (642 the button held, 468 the shutters: 0 open),
# an eye statue shot by the bow; a step up then down between two rooms (the scroll), in a wide picture.
room() { local name=$1 copy=$2 want=$3; shift 3; run "$name" "$copy" "$M" "$want" PENEMIES=1 PGOD=1 FILESET="openWorld=false achievements=false itemsOnLR=true" "$@"; }
WIDE="display.resolution=1280x720 display.showPlayTime=off display.aspectRatio=16:9 display.tallerScreen=true"
{
room statue tf_buttons1 "642=00>01 468=01>00" PROBE=room:002B PTILE=10:13 PRAMAT="165:40C=0C" SET="$WIDE" FRAMES="1240;1480;1600;1720" \
  HOLD="720-900:16;905-916:128;920-935:16;940-944:256;980-984:32;990-994:256;1000-1020:16;1025-1029:256;1065-1069:32;1075-1079:256;1085-1105:16;1110-1114:256;1150-1154:32;1160-1164:256;1170-1200:32;1205-1227:64;1232-1252:16;1256-1340:128;1345-1362:32;1366-1377:128;1381-1600:16" &
room eye tf_buttons2 "642=00>01" PROBE=room:001B PTILE=16:9 PRAMAT="165:40C=0C;400:F340=02,202=01,303=03,F377=1E" SET="$WIDE" HOLD="720-726:16;740-744:2" FRAMES="700;760;900;1300" &
room stairs_down tf_buttons3 "10+11=0700>0702>0700" PROBE=room:0072 PTILE=12:26 PRAMAT="165:40C=02" SET="$WIDE" HOLD="480-800:32" FRAMES="470;560;580;700" &
room stairs_up tf_buttons4 "10+11=0700>0702>0700" PROBE=room:0082 PTILE=12:3 PRAMAT="165:40C=02" SET="$WIDE" HOLD="480-800:16" FRAMES="470;560;580;700" & wait
} >> "$out/results.txt"
cat "$out/results.txt"
n=$(grep -c "^FAIL" "$out/results.txt"); echo "$(grep -c "^OK" "$out/results.txt") OK, $n FAIL"
[ "$n" = 0 ]
