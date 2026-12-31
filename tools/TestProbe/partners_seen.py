"""Are the other players' Links in the pictures of a run (partners-nomod.sh)? Usage: python partners_seen.py NAME FOLDER PLAYERS
Each one's tunic has its color (PlayerColors.kTunic: red, blue, purple for players 2 to 4), more or less light: its pixels are counted in the last
picture, taken once each has walked away. (On the network, the first picture:
one of the two games is over before the other.) The run is without effects nor filter, so that the colors are the game's own;
the boxes of their HUD have the color whole, and do not count."""
import glob
import os
import re
import sys

from PIL import Image

COLORS = [("2 (red)", (0xe0, 0x30, 0x30)), ("3 (blue)", (0x38, 0x68, 0xd0)), ("4 (purple)", (0x98, 0x48, 0xc0))]

name, at, players = sys.argv[1], sys.argv[2], int(sys.argv[3])
wrong, said = [], []
shots = sorted(glob.glob(at + "/shot_*.png"), key=lambda p: int(re.findall(r"\d+", os.path.basename(p))[0]))
log = open(at + "/zelda_debug.log", encoding="utf-8", errors="replace").read() if os.path.exists(at + "/zelda_debug.log") else ""
if log.count("CRASH"):
    wrong.append(f"{log.count('CRASH')} crash(es)")
if not shots:
    wrong.append("no picture")
else:
    last = Image.open(shots[0 if name.startswith("lan") else -1]).convert("RGB")
    seen = last.getcolors(1 << 24)
    gold = sum(n for n, c in seen if max(abs(c[0] - 0xf0), abs(c[1] - 0xa5), abs(c[2] - 0x28)) < 8)
    if gold > 1500:   # (the menus' own gold: their heads have the same colors)
        wrong.append("a menu is still open")
    for who, (r, g, b) in COLORS[:players - 1]:
        count = 0
        for n, (x, y, z) in seen:
            light = max(x, y, z) / max(r, g, b)
            if 0.35 < light < 0.95 and max(abs(x - r * light), abs(y - g * light), abs(z - b * light)) <= 9:
                count += n
        said.append(f"{who}: {count}")
        if count < 100:
            wrong.append(f"player {who} is not seen ({count} pixels)")
if name in ("items", "line") and len(shots) == 2:   # the gold line of the boxes: that of Y; those of L and R under it; the middle one of the line of items
    gold = [sum(n for n, c in Image.open(s).convert("RGB").getcolors(1 << 24) if max(abs(c[0] - 0xe7), abs(c[1] - 0xad), c[2]) < 6) for s in shots]
    said.append(f"none, gold lines {gold}")
    if name == "items" and gold[0] < 3000:
        wrong.append(f"the items on L and R are not shown (gold lines {gold})")
    if name == "line" and gold[1] < gold[0] * 1.5:
        wrong.append(f"the line of items is not shown (gold lines {gold})")
print(("OK   " if not wrong else "FAIL ") + name + " : " + (" ; ".join(wrong) if wrong else "pixels of player " + ", ".join(said)))
sys.exit(1 if wrong else 0)
