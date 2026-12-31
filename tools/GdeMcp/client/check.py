"""gde-mcp's own check, over the real protocol (a minute, no window, no game):
    python check.py SERVER.exe CONFIG.json [EDITOR_PROJECT] [--build]
Makes the project "GdeCheck" under the server's root anew. EDITOR_PROJECT: a COPY of an editor project under the root, to try editor_export on.
--build: also compiles the mod."""
import json, os, shutil, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from gde import Server, ToolError
from PIL import Image, ImageDraw
sys.stdout.reconfigure(encoding="utf-8")
args = [a for a in sys.argv[1:] if not a.startswith("--")]
exe, config = args[:2]
root = json.loads("\n".join(l.split(" //")[0] if not '"' in l else l for l in open(config, encoding="utf-8").read().replace("{ //", "{\n//").split("\n") if not l.strip().startswith("//")))["root"]
bad = 0


def ok(what, good):
    global bad
    bad += not good
    print(("ok    " if good else "WRONG ") + what)


with Server(exe, "--config", config) as s:
    q = lambda t, **a: s(t, quiet=True, **a)

    def refused(what, t, **a):
        try: q(t, **a)
        except ToolError as e: ok(f"refused: {what} ({str(e).splitlines()[0][:80]})", True)
        else: ok("refused: " + what, False)

    ok("older protocol: " + s.hello["protocolVersion"], len(s.ask("tools/list")["tools"]) >= 27)
    home = os.path.join(root, "GdeCheck")
    if os.path.isfile(os.path.join(home, "gde.json")): shutil.rmtree(home)
    q("project_create", folder="GdeCheck", id="GdeCheck", title="Check", author="nobody", description="made by check.py")
    q("sprite_create", name="blob", width=24, height=24, ramps={"c": ["#201030", "#603050", "#A06060", "#E0B080"]}, tags=[dict(name="idle", frames=2, ms=200), dict(name="death", frames=1)])
    q("sprite_draw", name="blob", cels=[dict(tag="idle", ops=[dict(op="ball", cx=12, cy=14, rx=8, ry=8, ramp="c"), dict(op="outline")]), dict(frame=1, ops=[dict(op="ball", cx=12, cy=16, rx=9, ry=6, ramp="c"), dict(op="outline")]), dict(frame=2, ops=[dict(op="ball", cx=12, cy=20, rx=9, ry=2, ramp="c")])])

    # out and in again
    q("sprite_export", name="blob", **{"as": "png"}); q("sprite_export", name="blob", **{"as": "aseprite"}); q("sprite_export", name="blob", **{"as": "gif"})
    out = os.path.join(home, "Export")
    sheet = Image.open(os.path.join(out, "blob.png")).convert("RGBA")
    ok(f"PNG sheet {sheet.size}", sheet.size == (72, 24))
    ok("GIF has its 2 frames", Image.open(os.path.join(out, "blob_idle.gif")).n_frames == 2)
    q("sprite_import", name="again", path=os.path.join(out, "blob.aseprite")); q("sprite_export", name="again", **{"as": "png"})
    ok("aseprite out and in: the same pixels", Image.open(os.path.join(out, "again.png")).convert("RGBA").tobytes() == sheet.tobytes())
    q("sprite_import", name="frompng", path=os.path.join(out, "blob.png"), frameWidth=24, frameHeight=24, tags=[{"name": "idle", "from": 0, "to": 1, "ms": 200}]); q("sprite_export", name="frompng", **{"as": "png"})
    ok("PNG in and out: the same pixels", Image.open(os.path.join(out, "frompng.png")).convert("RGBA").tobytes() == sheet.tobytes())

    ok("game_map: the picture and who is there", "Soldier" in q("game_map", area="2C"))

    # what must not be
    refused("a name with a path", "sprite_create", name="../x", width=8, height=8)
    refused("a project outside the root", "project_create", folder="../../x", id="X", title="", author="", description="")
    refused("an editor project outside the root", "editor_export", creature="Blob", editorProject="../..", like="08")
    refused("a ramp that is not there", "sprite_draw", name="blob", cels=[dict(frame=0, ops=[dict(op="ball", cx=1, cy=1, rx=3, ramp="zz")])])
    refused("a file that is no picture", "sprite_import", name="z", path=os.path.abspath(__file__))
    refused("a creature with a wrong key", "creature_set", id="Q", data=dict(helth=3))
    refused("a tool that is not there", "nope")
    refused("an argument too many", "sprite_info", name="blob", b=1)

    # a creature, a shot, a place; then back
    q("effect_set", id="puff", data=dict(sprite="again", tag="idle", speed=2, life=40, damage=1, hits="link"))
    q("creature_set", id="Blob", data=dict(name="Blob", kind="enemy", sprite="blob", health=4, damage=2, phases=[dict(below=1, roam="chase", speed=0.5, moves=[dict(name="spit", steps=[dict(anim="idle", frames=30, shoot=dict(effect="puff"))])])]))
    q("place", creature="Blob", area="2C", x=5, y=5)
    ok("validate finds nothing wrong", "No errors" in q("validate"))
    ok("deleting a sprite in use says who used it", "creature Blob" in q("sprite_delete", name="blob"))
    q("project_undo")
    before = q("part_get", type="creature", id="Blob")
    q("creature_set", id="Blob", data=dict(health=9)); q("project_undo")
    ok("undo brings the creature back", q("part_get", type="creature", id="Blob") == before)
    if len(args) > 2:
        said = q("editor_export", creature="Blob", editorProject=args[2], like="08")
        ok("editor_export, read back by the editor's code: the same", "the same pictures and animations" in said)
        print("      " + said.splitlines()[0][:200])
    if "--build" in sys.argv: ok("mod_build", "Built" in q("mod_build"))

    # a little world: a sheet of tiles, two maps side by side, a tree that stands, somebody who lives there, a door
    sheet = Image.new("RGBA", (128, 64), (0, 0, 0, 0)); d = ImageDraw.Draw(sheet)
    def tile(n, colour, spots):
        x, y = n % 8 * 16, n // 8 * 16
        d.rectangle((x, y, x + 15, y + 15), fill=colour)
        for i in range(5): d.point((x + (i * 7 + n * 3) % 16, y + (i * 5 + n) % 16), fill=spots)
    tile(0, "#6FA84F", "#8CC063"); tile(1, "#C8A870", "#B08F58"); tile(2, "#A89880", "#8C7C68"); tile(3, "#5A3A28", "#78503A")
    d.rectangle((22, 50, 25, 63), fill="#6A4630", outline="#3A2418"); d.ellipse((1, 17, 46, 54), fill="#3F7A3C", outline="#1E3E24"); d.ellipse((8, 20, 30, 38), fill="#5C9A4A")
    sheet.save(os.path.join(home, "tiles.png"))
    who = Image.new("RGBA", (16 * 4, 24), (0, 0, 0, 0)); d = ImageDraw.Draw(who)
    for i, face in enumerate((8, None, 4, 11)):   # down, up, left, right
        x = i * 16
        d.rectangle((x + 3, 11, x + 12, 22), fill="#3C6CB0", outline="#1C2C50"); d.ellipse((x + 2, 1, x + 13, 13), fill="#E8B888" if face else "#8A5A30", outline="#4A2C18")
        if face: d.point((x + face - 1, 7), fill="#201010"); d.point((x + face + 1, 7), fill="#201010")
    who.save(os.path.join(home, "who.png"))
    q("world_create", name="Meadow", kind="empty", width=32, height=32)
    q("tileset_set", name="Meadow", png="GdeCheck/tiles.png", types={"ground": ["0-1"], "wall": [2]})
    W, H = 32, 32
    lower = [[0] * W for _ in range(H)]; upper = [[-1] * W for _ in range(H)]; cells = []
    for x in range(W): lower[16][x] = lower[17][x] = 1
    for y in range(8, 11):
        for x in range(20, 25): lower[y][x] = 2
    lower[10][22] = 3
    for r in range(3):
        for c in range(3):
            upper[11 + r][10 + c] = 8 + r * 8 + c
            cells.append({"at": [10 + c, 11 + r], "depth": 3 - r, "name": "tree", "solid": "1111" if (r, c) == (2, 1) else "0000"})
    json.dump({"lower": lower, "upper": upper, "cells": cells}, open(os.path.join(home, "west.json"), "w"))
    json.dump({"lower": lower, "upper": [[-1] * W] * H, "cells": []}, open(os.path.join(home, "east.json"), "w"))
    first = json.loads(q("data_get", part="world", path="Maps/0/Id"))
    q("map_set", map=first, name="West", tileset="Meadow"); q("map_tiles", map="West", file="GdeCheck/west.json")
    said = q("map_set", name="East", width=32, height=32, tileset="Meadow", beside=dict(map="West", side="right")); q("map_tiles", map="East", file="GdeCheck/east.json")
    ok("a map put beside another one, as the editor does", "west: map" in said and "open" in said)
    q("sprite_import", name="who", path=os.path.join(home, "who.png"), frameWidth=16, frameHeight=24, tags=[{"name": f"walk_{w}", "from": i, "to": i, "ms": 200} for i, w in enumerate(("down", "up", "left", "right"))])
    look = int(q("look_set", sprite="who", like="29", foot=[8, 22]).split("own look ")[1].split()[0].strip(".:,;"))
    door = lambda sound: [dict(map="West", x=22, y=10, name="Door", pages=[dict(Trigger="Touch", Commands=[["sound", sound], ["transfer", 3, 1, 22, 13, 2, 1]])])]
    refused("a sound that is none", "event_set", events=door(21)); refused("a sound by a wrong name", "event_set", events=door("Dooropn"))
    q("event_set", events=door("DoorOpen") + [dict(map="West", x=14, y=14, name="Neighbour", pages=[dict(Sprite=0x29, EnemyVariant=look, Move="Route", Route=["Face left"], Commands=[["text", "Good morning!"]])])])
    ok("a sound by its name", [533] in [c["N"] for e in json.loads(q("data_get", part="events", path="Events")) for c in e["Pages"][0]["Commands"]])
    refused("an item that is none", "start_set", **{"with": dict(items=dict(Lampp=1))})
    q("start_set", map="West", x=16, y=16, **{"with": dict(hearts=6, items=dict(lamp=1), equipment=dict(Sword=1, Shield=1))})
    ok("what Link starts with", json.loads(q("data_get", part="database", path="start")) == dict(hearts=6, items=dict(Lamp=1), equipment=dict(Sword=1, Shield=1), progress=1))
    q("world_save"); said = q("world_check"); ok("world_check: " + said.splitlines()[0][:120], said == "Nothing wrong found.")

with Server(exe, "--config", config, modern=True) as s:
    ok("newer protocol: server/discover and a call", bool(s.ask("server/discover")) and "content" in s.ask("tools/call", {"name": "guide", "arguments": {}}))
print("all well" if not bad else f"{bad} WRONG")
sys.exit(bool(bad))
