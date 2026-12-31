"""lan_apart_seen.py NAME FOLDER MEETINGS...: what the logs of a trial of lan_apart.sh say (host, guest, guest2)."""
import os, re, sys

name, folder, meetings = sys.argv[1], sys.argv[2], [int(n) for n in sys.argv[3:]]
wrong = []
for device, wanted in zip(("host", "guest", "guest2"), meetings):
    try:
        log = open(f"{folder}/{device}/zelda_debug.log", encoding="utf-8", errors="replace").read()
    except OSError:
        wrong.append(f"{device}: no log")
        continue
    if os.path.exists(f"{folder}/{device}/crash-report.txt"):
        wrong.append(f"{device}: it crashed")
    lines = [(int(f), said) for f, said in re.findall(r"\[F(\d+)\] \[LAN\] (.*)", log)]
    parted = sum("elsewhere from now on" in s for _, s in lines)
    met = sum("with the others again" in s or "is here too" in s or "came to player" in s for _, s in lines)
    if not parted:
        wrong.append(f"{device}: nobody went elsewhere")
    if met < wanted:
        wrong.append(f"{device}: met the others {met} times of {wanted}")
    # (the file's first frames may differ with some mods: the state then puts it right; never later)
    for f, s in lines:
        if f > 1000 and ("not the same here" in s or "cannot be" in s):
            wrong.append(f"{device}, frame {f}: {s}")
    if "is cut for" in log:
        cut = max(f for f, s in lines if "is cut for" in s)
        back = [f for f, s in lines if f >= cut and "in the game of" in s]
        over = [f for f, s in lines if s.startswith(("the network is lost", "back to the game played here"))]
        if len(back) != 1 or not any(f > back[0] + 200 for f in over):   # (the last one: the trial's end, whoever of the two ends first)
            wrong.append(f"{device}: back {len(back)} times after the cut, then not 200 frames in the game")
    pictures = len([p for p in os.listdir(f"{folder}/{device}") if p.startswith("shot_")])
    if pictures < 7:
        wrong.append(f"{device}: {pictures} pictures only")
print(f"{'FAIL' if wrong else 'OK'} {name}" + "".join(f"\n     {w}" for w in wrong))
