"""RetroAchievements tried in the real game, hidden and silent, with a site of this computer (site.py): never the true one.

    python -X utf8 tools/retro/trial.py [NAME ...]       # about a minute, eight games at a time; "ALL OK" at the end

Each trial starts the Debug build with a profile of its own (a game file that begins in the house), presses what a player would, and reads
what the game's log and the site's say. Its pictures: local/retro/trial/NAME/. The game's data: the C reference's (docs/dev/setup.md).
"""
import concurrent.futures
import hashlib
import json
import os
import re
import shutil
import subprocess
import sys
import time
import urllib.request

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), "..", ".."))
BUILD = os.path.join(ROOT, "src", "Triforge", "bin", "Debug", "net9.0")
OUT = os.path.join(ROOT, "local", "retro", "trial")
ASSETS = os.path.join(ROOT, "external", "zelda3-reference", "zelda3_assets.dat")
SAVE = os.path.join(ROOT, "local", "tf_autotest", "sram_user.dat")
AMERICAN, FRENCH = "608c22b8ff930c62dc2de54bcd6eba72", "0123456789abcdef0123456789abcdef"
START = "".join(f"{f}-{f + 3}:256;" for f in range(100, 371, 30))       # through the title screen, to the first game file

ONE = [[201, "The only one", "Wake up in the house", 5, "0xH000010=7_d0xH000010!=7"]]
# (what the site adds for a program it does not know yet: no achievement, a warning)
NOTICE = [[101000001, "Warning: Unknown Emulator", "Hardcore unlocks cannot be earned using this emulator.", 0, "1=1.200."]] + ONE


def unlocked(log, one):
    m = re.search(rf"\[F(\d+)\] retro: {one} unlocked", log)
    return int(m[1]) if m else None


# name: what is given to the game, then what must be true. T has the log, the site's requests, the folder.
TRIALS = {
    "play": dict(hold="430-560:32;", shots="60;400;520;640;760", check=lambda t: [
        ("the site is told the true agent, casual, signed", all(not r["wrong"] for r in t.site if "wrong" in r)),
        ("the set starts", "A test game, 1 of 8" in t.log),
        ("waking up", unlocked(t.log, 101)), ("the cartridge's memory is read", unlocked(t.log, 106)),
        ("going out", unlocked(t.log, 102)), ("the challenge", unlocked(t.log, 104)),
        ("not the one that needs 300 frames", not unlocked(t.log, 103)), ("not the one nobody can earn", not unlocked(t.log, 108)),
        ("each one sent once", sorted(t.sent) == ["101", "102", "104", "106"]),
        ("the launcher will show them", set(t.earned()) == {"101", "102", "104", "105", "106"})]),
    "patience": dict(shots="620", check=lambda t: [("300 frames counted one by one", unlocked(t.log, 103) - unlocked(t.log, 101) == 299)]),
    # (saved after about 120 frames, loaded 100 later: the count goes back with the game)
    "state": dict(keys="400-404:LeftShift,F1;500-504:F1", shots="760", check=lambda t: [
        ("the count is kept beside the state", os.path.exists(os.path.join(t.saves, "save0.retro"))),
        ("it goes back with the game", 395 <= unlocked(t.log, 103) - unlocked(t.log, 101) <= 402)]),
    # (the same state with another's count: not taken, the count begins again)
    "state-other": dict(keys="400-404:LeftShift,F1;500-504:F1", shots="860", at=[("save0.retro", "spoil")], check=lambda t: [
        ("another state's count is not taken", 515 <= unlocked(t.log, 103) - unlocked(t.log, 101) <= 520)]),
    "replay": dict(keys="400-404:LeftShift,F1;420-424:LeftControl,F1", shots="430;700", check=lambda t: [
        ("nothing is earned by a replay", not unlocked(t.log, 103) or unlocked(t.log, 103) > 690)]),
    "menu": dict(open="pause:400", hold="420-423:32;440-443:32;460-463:32;480-483:256;", shots="410;520;560", check=lambda t: [("the list is there", True)]),
    "menu-classic": dict(open="pause:400", hold="420-423:32;440-443:32;460-463:32;480-483:256;", shots="410;520;560", style="Classic", check=lambda t: [("the list is there", True)]),
    "offline": dict(down=(0, 10), shots="60;400;1500", check=lambda t: [
        ("said once", t.log.count("retro: Connecting") == 1), ("it comes back by itself", "A test game, 1 of 8" in t.log)]),
    "cut": dict(down=("Game 355 loaded", 9), shots="420;800;900;1100", check=lambda t: [
        ("the line is lost, then back", len(t.sent) >= 2), ("nothing is lost", {"101", "106"} <= set(t.sent))]),
    "logged-out": dict(token="ANOTHER", shots="60;400", check=lambda t: [("asked to log in again", "-35" in t.log or "-34" in t.log), ("nothing sent", not t.sent)]),
    "french": dict(print=FRENCH, shots="60;400", check=lambda t: [("no achievements for it", "-29" in t.log), ("nothing sent", not t.sent)]),
    "mods": dict(mods=["EnhancedInventory"], shots="60;400", check=lambda t: [("it waits", "retro: Mods" in t.log), ("the site is not asked", not t.site)]),
    "mods-too": dict(mods=["EnhancedInventory"], args=["--retro-with", "mods"], shots="60;400", check=lambda t: [("the player's choice", unlocked(t.log, 101))]),
    "edited": dict(args=["--retro-not", "edited"], shots="60;400", check=lambda t: [("it waits", "retro: Edited" in t.log), ("the site is not asked", not t.site)]),
    "nobody": dict(account=False, shots="60;400", check=lambda t: [("it waits", "retro: LogIn" in t.log), ("the site is not asked", not t.site)]),
    "debug": dict(args=["--debug"], shots="60;400", check=lambda t: [("nothing is earned in the debug mode", "Game 355 loaded" in t.log and not t.sent)]),
    "completed": dict(set=ONE, shots="60;420;560;640;800;1000", check=lambda t: [("the only one", unlocked(t.log, 201)), ("said once", t.log.count("retro: all of them earned") == 1)]),
    "notice": dict(set=NOTICE, shots="60;230;420", check=lambda t: [
        ("the site's warning is no achievement", "A test game, 0 of 1" in t.log and not unlocked(t.log, 101000001)), ("the true one is earned", unlocked(t.log, 201)),
        ("the launcher has the true one only", set(t.earned()) == {"201"})]),
    # the game itself is the same with and without them: the same moment saved, byte for byte
    "same": dict(keys="600-604:LeftShift,F1", hold="430-560:32;", shots="620", check=lambda t: [("it plays", unlocked(t.log, 102))]),
    "same-without": dict(keys="600-604:LeftShift,F1", hold="430-560:32;", shots="620", without=True, check=lambda t: [
        ("nothing of it runs", "retro:" not in t.log), ("the site is not asked", not t.site)]),
}


class Trial:
    def __init__(self, name, port, copy):
        self.name, self.port, self.copy, self.what = name, port, copy, TRIALS[name]
        self.folder = os.path.join(OUT, name)
        self.saves = os.path.join(self.folder, "profile", "saves")

    def ask(self, what):
        return urllib.request.urlopen(f"http://127.0.0.1:{self.port}/control?{what}", timeout=5).read()

    def earned(self):
        return json.loads(self.read(os.path.join(self.folder, "account", "games", f"{self.what.get('print', AMERICAN)}-tester-earned.json")) or "{}")

    def read(self, path):
        try:
            with open(path, encoding="utf-8", errors="replace") as f:
                return f.read()
        except OSError:
            return ""

    def run(self):
        w = self.what
        shutil.rmtree(self.folder, ignore_errors=True)
        os.makedirs(self.saves)
        os.makedirs(os.path.join(self.folder, "profile", "Mods"))
        shutil.copy(SAVE, os.path.join(self.saves, "sram.dat"))
        for m in w.get("mods", []):
            shutil.copytree(os.path.join(BUILD, "Mods", m), os.path.join(self.folder, "profile", "Mods", m))
        with open(os.path.join(self.folder, "profile", "settings.json"), "w") as f:
            json.dump({"display": {"resolution": "1280x720", "showFps": "off", "menuStyle": w.get("style", "NightSky")}, "audio": {"enabled": False},
                       "system": {"autosave": False, "skipIntro": True}}, f)
        account = os.path.join(self.folder, "account")
        os.makedirs(account)
        if w.get("account", True):
            with open(os.path.join(account, "account.json"), "w") as f:
                json.dump({"User": "Tester", "Name": "Tester", "Token": "KEY0123456789", "Points": 1234}, f)
        asked = os.path.join(self.folder, "site.log")
        site = [sys.executable, "-X", "utf8", os.path.join(ROOT, "tools", "retro", "site.py"), str(self.port), asked]
        if "set" in w:
            with open(os.path.join(self.folder, "set.json"), "w") as f:
                json.dump(w["set"], f)
            site.append(os.path.join(self.folder, "set.json"))
        site = subprocess.Popen(site)
        try:
            for _ in range(50):
                try:
                    self.ask("")
                    break
                except OSError:
                    time.sleep(0.1)
            if "token" in w:
                self.ask("token=" + w["token"])
            when, seconds = w.get("down", (None, 0))
            if when == 0:
                self.ask("down=1")
            args = ["--profile", os.path.join(self.folder, "profile"), "--assets", ASSETS]
            if not w.get("without"):
                args += ["--retro", account, "--retro-print", w.get("print", AMERICAN), f"--TF_RETRO_HOST=http://127.0.0.1:{self.port}"]
            args += [f"--TF_HOLD={START}{w.get('hold', '')}", f"--TF_SHOT=-1,{w['shots']},{self.folder}"] + w.get("args", [])
            args += [f"--TF_KEYS={w['keys']}"] if "keys" in w else []
            args += [f"--TF_OPEN={w['open']}"] if "open" in w else []
            log = os.path.join(self.copy, "zelda_debug.log")
            if os.path.exists(log):
                os.remove(log)
            game = subprocess.Popen(["powershell", "-NoProfile", "-ExecutionPolicy", "Bypass", "-File", os.path.join(ROOT, "tools", "run-hidden.ps1"), "Triforge.exe", "60"] + args,
                                    cwd=self.copy, stdout=subprocess.DEVNULL, stderr=subprocess.DEVNULL)
            back, spoil = None, [n for n, what in w.get("at", []) if what == "spoil"]
            if when == 0:
                back = time.time() + seconds
            while game.poll() is None:
                if isinstance(when, str) and when in self.read(log):
                    self.ask("down=1")
                    when, back = None, time.time() + seconds
                if back and time.time() > back:
                    self.ask("down=0")
                    back = None
                for n in list(spoil):
                    path = os.path.join(self.saves, n)
                    if os.path.exists(path) and os.path.getsize(path) > 16:
                        with open(path, "r+b") as f:
                            f.write(b"\0" * 16)
                        spoil.remove(n)
                time.sleep(0.05)
            self.log = self.read(log)
            shutil.copy(log, os.path.join(self.folder, "game.log"))
        finally:
            site.kill()
        self.site = [json.loads(line) for line in self.read(asked).splitlines()]
        self.sent = [r["asked"]["a"] for r in self.site if r.get("r") == "awardachievement"]
        said = [("the game ended by itself", "Log closed" in self.log and "CRASH" not in self.log)]
        try:
            said += w["check"](self)
        except TypeError as ex:      # (one never earned, counted all the same)
            said.append((f"what is counted was earned ({ex})", False))
        return said


def main(names):
    os.makedirs(OUT, exist_ok=True)
    copies, jobs = [], 8
    for i in range(jobs):            # a folder for each game running (its log is there): links, no room taken
        copy = os.path.join(OUT, f"game{i}")
        shutil.rmtree(copy, ignore_errors=True)
        shutil.copytree(BUILD, copy, copy_function=os.link,
                        ignore=lambda d, n: {"Mods", "Profiles", "Editor", "DevPanel", "Launcher", "LauncherData"} | {x for x in n if x.endswith(".log")} if d == BUILD else set())
        copies.append(copy)
    names = names or list(TRIALS)
    bad = 0

    def one(i_name):
        i, name = i_name
        copy = copies.pop()
        try:
            return name, Trial(name, 8800 + i, copy).run()
        finally:
            copies.append(copy)
    with concurrent.futures.ThreadPoolExecutor(jobs) as pool:
        for name, said in pool.map(one, enumerate(names)):
            wrong = [text for text, ok in said if not ok]
            bad += len(wrong)
            print(f"{'FAIL' if wrong else 'ok  '} {name}" + "".join(f"\n       not: {text}" for text in wrong), flush=True)
    if {"same", "same-without"} <= set(names):
        both = [hashlib.md5(open(os.path.join(OUT, n, "profile", "saves", "save0.sav"), "rb").read()).hexdigest() for n in ("same", "same-without")]
        bad += both[0] != both[1]
        print("ok   the game is the same with and without them, byte for byte" if both[0] == both[1] else "FAIL the game is not the same with and without them")
    print("ALL OK" if not bad else f"{bad} FAIL")
    return bad != 0


if __name__ == "__main__":
    sys.exit(main(sys.argv[1:]))
