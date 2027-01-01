"""RetroAchievements' library for every system Triforge runs on, made on this PC in about a minute:

    python -X utf8 tools/retro/natives.py [SYSTEM ...]        # none named: all of them

rcheevos (https://github.com/RetroAchievements/rcheevos, MIT), at the commit below, with tools/retro/triforge_retro.c in front of it, compiled
by zig (one compiler for every system, fetched by pip). The results are in git, src/Triforge/Retro/native/<system>/: nobody needs a C compiler
to build Triforge. What is fetched stays in local/release-natives/retro/. Raise COMMIT, run it, then `ZeldaDiff`-free trials: docs/dev/retroachievements.md.
"""
import io
import os
import subprocess
import sys
import urllib.request
import zipfile
from concurrent.futures import ThreadPoolExecutor

COMMIT = "1433173220a7eaede6a9ed7a18e94117be1821e0"                      # v12.5.0
ZIG = "0.17.1"
NDK = "https://dl.google.com/android/repository/android-ndk-r27c-linux.zip"   # (its C headers alone are read)

ROOT = os.path.dirname(os.path.dirname(os.path.dirname(os.path.abspath(__file__)))).replace("\\", "/")
WORK = ROOT + "/local/release-natives/retro"
OUT = ROOT + "/src/Triforge/Retro/native"

# the system: zig's target, the library's name
SYSTEMS = {
    "win-x64": ("x86_64-windows-gnu", "triforge_retro.dll"),
    "win-x86": ("x86-windows-gnu", "triforge_retro.dll"),
    "linux-x64": ("x86_64-linux-gnu.2.31", "libtriforge_retro.so"),
    "linux-arm64": ("aarch64-linux-gnu.2.31", "libtriforge_retro.so"),
    "osx-x64": ("x86_64-macos.11.0", "libtriforge_retro.dylib"),
    "osx-arm64": ("aarch64-macos.11.0", "libtriforge_retro.dylib"),
    "android-arm64": ("aarch64-linux-android.23", "libtriforge_retro.so"),
    "android-x64": ("x86_64-linux-android.23", "libtriforge_retro.so"),
    "android-arm": ("arm-linux-androideabi.23", "libtriforge_retro.so"),
}
TRIPLES = {"android-arm64": "aarch64-linux-android", "android-x64": "x86_64-linux-android", "android-arm": "arm-linux-androideabi"}


class Web(io.RawIOBase):
    """A file of the web read by pieces."""

    def __init__(self, url):
        self.url, self.at, self.low, self.kept = url, 0, 0, b""
        with urllib.request.urlopen(urllib.request.Request(url, method="HEAD")) as r:
            self.size = int(r.headers["Content-Length"])

    def ahead(self, a, b):
        with urllib.request.urlopen(urllib.request.Request(self.url, headers={"Range": f"bytes={a}-{b - 1}"})) as r:
            self.low, self.kept = a, r.read()

    def seekable(self):
        return True

    def readable(self):
        return True

    def tell(self):
        return self.at

    def seek(self, to, whence=0):
        self.at = to + (0, self.at, self.size)[whence]
        return self.at

    def read(self, n=-1):
        a = self.at
        b = min(self.size, a + n) if n >= 0 else self.size
        if not (self.low <= a and b <= self.low + len(self.kept)):
            self.ahead(a, min(self.size, max(b, a + (1 << 20))))
        self.at = b
        return self.kept[a - self.low:b - self.low]


def android_headers():
    to = WORK + "/bionic"
    if os.path.isfile(to + "/stdio.h"):
        return to
    web = Web(NDK)
    web.ahead(web.size - (6 << 20), web.size)
    ndk = zipfile.ZipFile(web)
    mark = "/sysroot/usr/include/"
    want = [i for i in ndk.infolist() if mark in i.filename and not i.is_dir() and "/c++/" not in i.filename]
    web.ahead(min(i.header_offset for i in want), max(i.header_offset + i.compress_size + 400 for i in want))
    for i in want:
        path = to + "/" + i.filename.split(mark, 1)[1]
        os.makedirs(os.path.dirname(path), exist_ok=True)
        with open(path, "wb") as f:
            f.write(ndk.read(i))
    return to


def android_libraries(system):
    """The C library to link with, as .NET's own Android workload brings it."""
    packs = os.path.join(os.environ.get("ProgramFiles", "C:/Program Files"), "dotnet/packs")
    found = sorted(p for p in os.listdir(packs) if p.startswith("Microsoft.Android.Runtime.CoreCLR.") and p.endswith("." + system))
    if not found:
        sys.exit("the .NET workload `android` is missing (dotnet workload install android)")
    pack = os.path.join(packs, found[-1])
    return os.path.join(pack, sorted(os.listdir(pack))[-1], "runtimes", system, "native").replace("\\", "/")


def zig():
    exe = WORK + "/zig/ziglang/zig" + (".exe" if os.name == "nt" else "")
    if not os.path.isfile(exe):
        subprocess.run([sys.executable, "-m", "pip", "install", "-q", "--target", WORK + "/zig", "ziglang==" + ZIG], check=True)
    return exe


def source():
    to = WORK + "/rcheevos"
    if not os.path.isdir(to + "/.git"):
        subprocess.run(["git", "init", "-q", to], check=True)
        subprocess.run(["git", "-C", to, "remote", "add", "origin", "https://github.com/RetroAchievements/rcheevos.git"], check=True)
    if subprocess.run(["git", "-C", to, "rev-parse", "HEAD"], capture_output=True, text=True).stdout.strip() != COMMIT:
        subprocess.run(["git", "-C", to, "fetch", "-q", "--depth", "1", "origin", COMMIT], check=True)
        subprocess.run(["git", "-C", to, "checkout", "-q", "--detach", COMMIT], check=True)
    return to


def build(system, compiler, src):
    target, name = SYSTEMS[system]
    os.makedirs(f"{OUT}/{system}", exist_ok=True)
    out = f"{OUT}/{system}/{name}"
    files = [ROOT + "/tools/retro/triforge_retro.c"] + [f"{src}/src/{f}.c" for f in ("rc_client", "rc_compat", "rc_util", "rc_version")]
    for part in ("rapi", "rcheevos"):
        files += sorted(f"{src}/src/{part}/{f}" for f in os.listdir(f"{src}/src/{part}") if f.endswith(".c"))
    files.append(src + "/src/rhash/md5.c")
    its = dict(os.environ)
    args = [compiler, "cc", "-target", target, "-shared", "-O2", "-s", "-DNDEBUG", "-DRC_STATIC", "-DRC_NO_THREADS", "-DRC_DISABLE_LUA",
            "-fvisibility=hidden", "-ffile-prefix-map=" + src + "=rcheevos", "-ffile-prefix-map=" + ROOT + "=triforge",
            f"-I{src}/include", f"-I{src}/src"]
    if system.startswith("android"):
        said = f"{WORK}/bionic-{system}.txt"    # (where zig finds that system's C library)
        with open(said, "w", encoding="utf-8", newline="\n") as f:
            libs = android_libraries(system)
            f.write(f"include_dir={WORK}/bionic\nsys_include_dir={WORK}/bionic/{TRIPLES[system]}\ncrt_dir={libs}\n"
                    f"msvc_lib_dir=\nkernel32_lib_dir=\ngcc_dir={libs}\ncc_dir={libs}\ndarwin_sdk_dir=\n")
        its["ZIG_LIBC"] = said                   # (zig cc takes it this way only)
        args += [f"-isystem{WORK}/bionic/{TRIPLES[system]}", "-fPIC", "-Wl,-z,max-page-size=16384"]    # (16 KB pages: what Android 15 asks of every library)
    if not system.startswith("win"):
        args += ["-Wl,-soname," + name] if not system.startswith("osx") else ["-Wl,-install_name,@rpath/" + name]
    done = subprocess.run(args + files + ["-o", out], capture_output=True, text=True, cwd=WORK, env=its)
    for left in (f"{OUT}/{system}/triforge_retro.pdb", f"{OUT}/{system}/triforge_retro.lib"):
        if os.path.isfile(left):
            os.remove(left)
    return system, done.returncode, os.path.getsize(out) if os.path.isfile(out) else 0, done.stderr


if __name__ == "__main__":
    systems = sys.argv[1:] or list(SYSTEMS)
    os.makedirs(WORK, exist_ok=True)
    compiler, src = zig(), source()
    if any(s.startswith("android") for s in systems):
        android_headers()
    bad = 0
    with ThreadPoolExecutor(3) as pool:
        for system, code, size, said in pool.map(lambda s: build(s, compiler, src), systems):
            print(f"{system}: {'OK' if code == 0 else 'FAILED'}, {size // 1024} KB")
            if code != 0:
                bad += 1
                print(said[:3000])
    sys.exit(1 if bad else 0)
