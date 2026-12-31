"""Does the game go on for the one who joined it (lan.sh)? Usage: python lan_seen.py NAME FOLDER [guest2]      (FOLDER/host, FOLDER/guest: their logs and pictures)
Every frame the host plays from the one the guest begins at is to be played there too; the two memories are to be the same; the guest's picture moves."""
import glob
import os
import re
import sys

from PIL import Image, ImageChops

name, at, who_joined = (sys.argv[1:] + ["guest"])[:3]
first = who_joined == "guest"   # (the others come in once the game goes on: how much of it they had is not told)
wrong, logs = [], {}
for who in ("host", "guest"):
    p = f"{at}/{who if who == 'host' else who_joined}/zelda_debug.log"
    logs[who] = open(p, encoding="utf-8", errors="replace").read() if os.path.exists(p) else ""
    if not logs[who]:
        wrong.append(f"no log of the {who}")
    if logs[who].count("CRASH"):
        wrong.append(f"{logs[who].count('CRASH')} crash(es) of the {who}")


def frame(who, words, last=False):
    m = re.findall(r"\[F(\d+)\] \[LAN\] [^\n]*" + "(?:" + words + ")", logs[who])
    return int(m[-1 if last else 0]) if m else None


began, came = frame("host", "comes in"), frame("guest", "in the game of")
if first and came is not None and came < (frame("guest", "answers") or 0) + 90:
    wrong.append("the host had closed their menu before the guest came: this trial says nothing")
ended, over = frame("host", "game is closed|is out"), frame("guest", "is over|network is lost|back to the game", last=True)
said = "the guest never came in"
if None in (began, came, ended, over):
    wrong.append(said)
else:
    played, had = over - came, ended - began
    said = f"{played} of the host's {had} frames" if first else f"{played} frames"
    if (had if first else played) < 500:
        wrong.append("the host did not play long enough")
    if first and played < had * 0.95 - 10:
        wrong.append("the guest's game stands still")
    differs = logs["guest"].count("the game is not the same here")
    if differs > 1:   # (once can be: a mod that keeps something outside the game's state)
        wrong.append(f"the two games differed {differs} times")
    shots = {int(re.findall(r"\d+", os.path.basename(p))[0]): p for p in glob.glob(f"{at}/{who_joined}/shot_*.png")}
    during = [shots[f] for f in sorted(shots) if came < f < over]
    if len(during) < 4:
        wrong.append(f"{len(during)} pictures of the guest during the game")
    for a, b in list(zip(during, during[1:]))[::2]:   # (their player walks between the first two, and between the next two)
        d = ImageChops.difference(Image.open(a).convert("RGB"), Image.open(b).convert("RGB")).convert("L").point(lambda v: 255 if v > 40 else 0)
        if sum(d.histogram()[1:]) < 100:
            wrong.append(f"nothing moves between {os.path.basename(a)} and {os.path.basename(b)}")
print(f"{'FAIL' if wrong else 'OK'} {name}{'' if first else ' ' + who_joined}: {said}" + (" - " + "; ".join(wrong) if wrong else ""))
