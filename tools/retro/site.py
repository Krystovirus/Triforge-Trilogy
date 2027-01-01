"""RetroAchievements' site as the tests see it: a server of this computer that answers the launcher and the game as the true one does
(rcheevos' src/rapi says what is asked and answered), with a small set of achievements of its own, one for each thing to try.

    python -X utf8 tools/retro/site.py PORT LOG [SET.json]       # until it is stopped; LOG: each request, a JSON line

The set's conditions are written as the site's are, on the console's memory. /control?down=1 (0): no answer any more, as without Internet.
/control?token=... changes the key accepted (the player logged out elsewhere). Nothing here comes from the true site.
"""
import hashlib
import io
import json
import re
import sys
import threading
import time
from http.server import BaseHTTPRequestHandler, ThreadingHTTPServer
from urllib.parse import parse_qs, urlparse

from PIL import Image, ImageDraw

PORT, LOG = int(sys.argv[1]), sys.argv[2]
GAME, USER, PASSWORD = 355, "Tester", "a password"
AMERICAN = "608c22b8ff930c62dc2de54bcd6eba72"
now = {"token": "KEY0123456789", "down": False, "slow": 0.0}
unlocks = {105: 1790000000}
writing = threading.Lock()

# id, title, what to do, points, the condition
SET = [
    (101, "Good morning", "Wake up in the house", 5, "0xH000010=7_d0xH000010!=7"),
    (102, "Fresh air", "Go out of the house", 10, "0xH000010=9_d0xH000010!=9"),
    (103, "Patience", "Stay 300 frames indoors", 5, "M:0xH00001b=1.300._0xH000010=7"),
    (104, "Straight out", "Leave the house without opening the menu", 10, "0xH00001b=1.1._R:0xH000010=14_T:0xH000010=9"),
    (105, "Long ago", "Earned before this game", 25, "0xH000010=255"),
    (106, "The save is read", "Have a game file in the cartridge", 3, "0x 0203e5=21930_0xH000010=7"),
    (107, "Elsewhere", "An address the console has not", 5, "0xH0b0000=1"),
    (108, "Never", "Nobody can", 50, "0xH00001a=1_0xH00001a=2"),
]


def picture(text, color):
    im = Image.new("RGB", (64, 64), color)
    d = ImageDraw.Draw(im)
    d.rectangle((2, 2, 61, 61), outline="white", width=2)
    d.text((14, 24), text, fill="white")
    to = io.BytesIO()
    im.save(to, "PNG")
    return to.getvalue()


def sets(host):
    return {"Success": True, "GameId": GAME, "Title": "A test game", "ConsoleId": 3, "ImageIconUrl": host + "/Images/000001.png", "RichPresenceGameId": GAME,
            "RichPresencePatch": "Format:Number\r\nFormatType=VALUE\r\n\r\nDisplay:\r\nIn room @Number(0x 0000a0)\r\n",
            "Sets": [{"AchievementSetId": 1, "GameId": GAME, "Title": "A test game", "Type": "core", "ImageIconUrl": host + "/Images/000001.png", "Leaderboards": [],
                      "Achievements": [{"ID": i, "Title": t, "Description": d, "Flags": 3, "Points": p, "MemAddr": m, "Author": "Tests", "BadgeName": f"{i:05}", "Created": 1700000000,
                                        "Modified": 1700000000, "Type": None, "Rarity": 50.0, "RarityHardcore": 20.0, "BadgeURL": f"{host}/Badge/{i:05}.png",
                                        "BadgeLockedURL": f"{host}/Badge/{i:05}_lock.png"} for i, t, d, p, m in SET]}]}


class Site(BaseHTTPRequestHandler):
    protocol_version = "HTTP/1.1"

    def log_message(self, *a):
        pass

    def give(self, what, status=200, kind="application/json"):
        body = what if isinstance(what, bytes) else json.dumps(what).encode()
        self.send_response(status)
        self.send_header("Content-Type", kind)
        self.send_header("Content-Length", str(len(body)))
        self.end_headers()
        self.wfile.write(body)

    def note(self, **more):
        with writing, open(LOG, "a", encoding="utf-8") as f:   # (one line at a time: several requests come together)
            f.write(json.dumps({"at": round(time.time(), 2), "agent": self.headers.get("User-Agent"), **more}) + "\n")

    def answer(self, q):
        q = {k: v[0] for k, v in q.items()}
        r = q.get("r")
        host = f"http://127.0.0.1:{PORT}"
        wrong = []
        if not re.fullmatch(r"Triforge/\d+\.\d+\.\d+ \([^()/]+\) rcheevos/\d+\.\d+", self.headers.get("User-Agent") or ""):
            wrong.append("agent")
        if q.get("h", "0") != "0":
            wrong.append("not casual")
        if r == "awardachievement" and q.get("v") != hashlib.md5((q["a"] + q["u"] + q["h"] + (q["o"] + q["a"] if "o" in q else "")).encode()).hexdigest() and "o" not in q:
            wrong.append("signature")
        self.note(r=r, wrong=wrong, asked={k: ("*" if k in "pt" else v) for k, v in q.items() if k != "r"})
        if r == "gameid":
            return self.give({"Success": True, "GameID": GAME if q.get("m") == AMERICAN else 0})
        if r == "login2":
            if q.get("u", "").lower() != USER.lower() or ("p" in q and q["p"] != PASSWORD):
                return self.give({"Success": False, "Status": 401, "Code": "invalid_credentials", "Error": "Invalid user/password combination. Please try again."}, 401)
            if "p" not in q and q.get("t") != now["token"]:
                return self.give({"Success": False, "Status": 401, "Code": "expired_token", "Error": "The access token has expired. Please log in again."}, 401)
            return self.give({"Success": True, "User": USER, "AvatarUrl": host + "/UserPic/Tester.png", "Token": now["token"], "Score": 40, "SoftcoreScore": 1234, "Messages": 0,
                              "Permissions": 1, "AccountType": "Registered"})
        if q.get("t") != now["token"]:
            return self.give({"Success": False, "Status": 401, "Code": "invalid_credentials", "Error": "Invalid user/token combination."}, 401)
        if r == "achievementsets":
            if q.get("m") != AMERICAN:
                return self.give({"Success": False, "Status": 404, "Code": "not_found", "Error": "Unknown game."}, 404)
            return self.give(sets(host))
        if r == "startsession":
            return self.give({"Success": True, "HardcoreUnlocks": [], "Unlocks": [{"ID": i, "When": t} for i, t in unlocks.items()], "ServerNow": int(time.time())})
        if r == "unlocks":
            return self.give({"Success": True, "UserUnlocks": list(unlocks), "GameID": GAME, "HardcoreMode": False})
        if r == "ping":
            return self.give({"Success": True})
        if r == "awardachievement":
            new = int(q["a"]) not in unlocks
            unlocks.setdefault(int(q["a"]), int(time.time()))
            return self.give({"Success": True, "Score": 40, "SoftcoreScore": 1234, "AchievementID": int(q["a"]), "AchievementsRemaining": sum(a[0] not in unlocks for a in SET)} if new
                             else {"Success": False, "Error": "User already has this achievement unlocked.", "Score": 40, "SoftcoreScore": 1234, "AchievementID": int(q["a"]), "AchievementsRemaining": 1})
        return self.give({"Success": False, "Error": "?"}, 404)

    def handle_any(self, body=None):
        u = urlparse(self.path)
        if u.path == "/control":
            for k, v in parse_qs(u.query).items():
                now[k] = v[0] == "1" if k == "down" else float(v[0]) if k == "slow" else v[0]
            return self.give({"unlocks": list(unlocks)})
        if now["down"]:
            self.note(r="down")
            self.close_connection = True
            return self.connection.close()
        time.sleep(now["slow"])
        if u.path == "/dorequest.php":
            return self.answer(parse_qs(body if body is not None else u.query))
        if m := re.fullmatch(r"/(Badge|Images|UserPic)/(\w+)\.png", u.path):
            self.note(r="picture", path=u.path)
            return self.give(picture(m[2][-3:] if "lock" not in m[2] else "off", "#7a1f2b" if "lock" not in m[2] else "#444444"), kind="image/png")
        self.give({"Success": False}, 404)

    def do_GET(self):
        self.handle_any()

    def do_POST(self):
        self.handle_any(self.rfile.read(int(self.headers.get("Content-Length") or 0)).decode())


if len(sys.argv) > 3:
    with open(sys.argv[3], encoding="utf-8") as f:
        SET = [tuple(a) for a in json.load(f)]
open(LOG, "w").close()
server = ThreadingHTTPServer(("127.0.0.1", PORT), Site)
server.handle_error = lambda *a: None   # (the game closed its lines as it ended)
server.serve_forever()
