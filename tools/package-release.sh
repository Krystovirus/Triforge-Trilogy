#!/bin/bash
# Makes Triforge's release packages (Git Bash): for each system, the game with its launcher, map editor and dedicated
# server, self-contained (no .NET to install). No mod comes with it: the mods are published apart. The mod makers'
# template (the NuGet package Triforge.Templates) is made too: in each computer's package (ModKit/; Windows' has the dev panel too) and
# beside the archives. Nothing is
# published: the archives and their SHA256SUMS.txt are left in local/release/<version>/.
# Never in a package: the ROM nor anything made from it (the game's data is made by the launcher from the player's
# own ROM); the script stops if such a file is found.
# What comes out: win-x64 and win-x86, a setup (Inno Setup 6, tools/release/setup.iss) and a portable zip; linux-x64,
# a tar.gz; osx-x64 and osx-arm64, a tar.gz with Triforge.app in it (tools/release/macos); flatpak and flatpak-arm64, the linux-x64 and linux-arm64 packages as one file each for any Linux (tools/release/flatpak.sh; ARM has this one only: on its handhelds an archive finds no WebKitGTK, and the launcher does not open);
# appimage, the same as one file to start, nothing to install (tools/release/appimage.sh);
# android, an apk (src/Triforge.Android, for arm64 and x64), signed with the key given.
# Usage: tools/package-release.sh <version> [rid...]
#   default rids: win-x64 win-x86 linux-x64 flatpak flatpak-arm64 appimage osx-x64 osx-arm64 android
#   --android-key=FOLDER  the folder of the apk's signing key (default local/android-key: docs/dev/release.md)
#   --flatpak-key=FOLDER  the folder of the Flatpak's (default local/flatpak-key; none there: a file that brings no new version by itself)
set -o pipefail
R=$(cd "$(dirname "$0")/.." && pwd)
cd "$R"
V=$1
[[ "$V" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.]+)?$ ]] || { echo "Usage: tools/package-release.sh <version, e.g. 1.0.0> [rid...]"; exit 1; }
shift
KEYS=$R/local/android-key
FLATPAK_KEY=$R/local/flatpak-key
RIDS=""
for a in "$@"; do
  case "$a" in --android-key=*) KEYS=${a#*=} ;; --flatpak-key=*) FLATPAK_KEY=${a#*=} ;; *) RIDS="$RIDS $a" ;; esac
done
RIDS=${RIDS:-win-x64 win-x86 linux-x64 flatpak flatpak-arm64 appimage osx-x64 osx-arm64 android}
ANDROID=0
[[ " $RIDS " == *" android "* ]] && { ANDROID=1; RIDS=$(tr ' ' '\n' <<< "$RIDS" | grep -v '^android$' | tr '\n' ' '); }
APPIMAGE=0
[[ " $RIDS " == *" appimage "* ]] && { APPIMAGE=1; RIDS=$(tr ' ' '\n' <<< "$RIDS" | grep -v '^appimage$' | tr '\n' ' '); [[ " $RIDS " == *" linux-x64 "* ]] || RIDS="$RIDS linux-x64"; }
FLATPAK=0
[[ " $RIDS " == *" flatpak "* ]] && { FLATPAK=1; RIDS=$(tr ' ' '\n' <<< "$RIDS" | grep -v '^flatpak$' | tr '\n' ' '); [[ " $RIDS " == *" linux-x64 "* ]] || RIDS="$RIDS linux-x64"; }
FLATPAK_ARM=0
[[ " $RIDS " == *" flatpak-arm64 "* ]] && { FLATPAK_ARM=1; RIDS=$(tr ' ' '\n' <<< "$RIDS" | grep -v '^flatpak-arm64$' | tr '\n' ' '); [[ " $RIDS " == *" linux-arm64 "* ]] || RIDS="$RIDS linux-arm64"; }
# what the Windows packages need, looked for before the long work
if [[ " $RIDS" == *" win-"* ]]; then
  for d in "$(cygpath -F 0x1c)/Programs" "$(cygpath -F 0x2a)" "$(cygpath -F 0x26)"; do   # (the user's programs, Program Files (x86), Program Files)
    [ -f "$d/Inno Setup 6/ISCC.exe" ] && ISCC="$d/Inno Setup 6/ISCC.exe" && break
  done
  [ -n "$ISCC" ] || { echo "Inno Setup 6 was not found (winget install JRSoftware.InnoSetup)"; exit 1; }
fi
if [[ " $RIDS " == *" win-x86 "* ]]; then
  X86=$(bash tools/release/win-x86-natives.sh "$R/local/release-natives" | tail -1)
  [ -f "$X86/Photino.Native.dll" ] || { echo "$X86"; echo "win-x86: its native libraries could not be made"; exit 1; }
fi
if [ $ANDROID = 1 ]; then
  for d in "$(cygpath -F 0x2a)/Android/android-sdk" "$(cygpath -F 0x1c)/Android/Sdk"; do
    [ -d "$d/platforms" ] && SDK=$d && break
  done
  [ -n "$SDK" ] || { echo "The Android SDK was not found (Visual Studio's .NET mobile workload brings it)"; exit 1; }
  [ -f "$KEYS/triforge.keystore" ] && [ -f "$KEYS/password.txt" ] || { echo "The apk's signing key is not in $KEYS (docs/dev/release.md, Android)"; exit 1; }
fi
if [[ " $RIDS" == *" osx-"* ]]; then
  SIGN=$(bash tools/release/macos/rcodesign.sh "$R/local/release-natives" | tail -1)
  [ -f "$SIGN" ] || { echo "$SIGN"; echo "macOS: the signing tool is not there"; exit 1; }
fi
OUT=$R/local/release/$V
rm -rf "${OUT:?}"
mkdir -p "$OUT"
NUM=${V%%-*}

# the mod template, at this version (its script is read by bash: never with Windows' line ends)
sed -i 's/\r$//' tools/ModTemplate/Triforge.Setup.sh || exit 1
dotnet pack tools/TemplatePack -c Release -o "$OUT" -v q -nologo -p:Version="$V" > "$OUT/pack.log" 2>&1 || { grep -E "error" "$OUT/pack.log" | sort -u | head; echo "mod template: pack failed"; exit 1; }
rm -f "$OUT/pack.log"
KIT=$OUT/Triforge.Templates.$V.nupkg
[ -f "$KIT" ] || { echo "mod template: $KIT was not made"; exit 1; }

for rid in $RIDS; do
  S=$OUT/stage/$rid/Triforge
  # (no debugging files: a player's copy has none, and Avalonia would write their whole path in the editor)
  pub() { dotnet publish "src/$1" -c Release -r "$rid" --self-contained true -o "$2" -v q -p:Version="$NUM" \
            -p:DebugType=none -p:InformationalVersion="$V" > "$OUT/publish.log" 2>&1 || { cat "$OUT/publish.log" | grep -E "error" | sort -u | head; echo "$1 ($rid): publish failed"; exit 1; }; }
  pub Triforge "$S"
  pub Triforge.Server "$S"
  pub Triforge.Launcher "$S/Launcher"
  pub Triforge.Editor "$S/Editor"
  [[ $rid == win-* ]] && { dotnet publish src/Triforge.DevPanel -c Release -r "$rid" --self-contained false -o "$S/DevPanel" -v q -p:DebugType=none -p:Version="$NUM" > "$OUT/publish.log" 2>&1 || { echo "dev panel: publish failed"; exit 1; }; }
  mkdir -p "$S/ModKit" && cp "$KIT" "$S/ModKit/Triforge.Templates.nupkg" && cp "$R/docs/release/MODKIT.txt" "$S/ModKit/README.txt" || exit 1
  rm -f "$OUT/publish.log"
  # x86: the libraries MonoGame and Photino do not ship for it, beside each program that uses them
  [[ $rid == win-x86 ]] && { cp "$X86"/{SDL2,openal}.dll "$S/" && cp "$X86"/{SDL2,openal}.dll "$S/Editor/" && cp "$X86"/{Photino.Native,WebView2Loader}.dll "$S/Launcher/" || exit 1; }
  # what a build leaves that a player's copy must not have: the game's data, saves, profiles, debugging files
  rm -rf "${S:?}/Assets" "${S:?}/Profiles" "${S:?}/saves" "${S:?}/Mods" "${S:?}/IncludedMods" "${S:?}/LauncherData" "${S:?}/Editor/Assets"
  find "$S" -name "*.pdb" -delete
  case $rid in win-*) DOC=windows ;; osx-*) DOC=macos ;; *) DOC=linux ;; esac
  cp "$R/docs/release/README-$DOC.txt" "$S/README.txt"
  cp "$R/LICENSE" "$S/LICENSE.txt"
  cp "$R/THIRD-PARTY-NOTICES.txt" "$S/THIRD-PARTY-NOTICES.txt"
  # macOS: an application, what is to read beside it
  if [[ $rid == osx-* ]]; then
    A=$OUT/stage/$rid/app
    mkdir -p "$A"
    cp "$S"/{README,LICENSE,THIRD-PARTY-NOTICES}.txt "$A/" && rm "$S/README.txt" && mv "$S/ModKit" "$A/" || exit 1
    python tools/release/macos/make-app.py "$(cygpath -m "$S")" "$V" "$(cygpath -m "$A")" "$(cygpath -m "$SIGN")" || { echo "$rid: Triforge.app was not made"; exit 1; }
    mv "$A" "$S" || exit 1
  fi
  # what the build of this system leaves beside its package: 1 to 2 GB, copied again into the next systems' (30/12/2026: 12 GB, the disk was full)
  for p in Triforge/bin/Release/net9.0 Triforge.Server/bin/Release/net9.0 Triforge.Launcher/bin/Release/net9.0 Triforge.Editor/bin/Release/net9.0 Triforge.DevPanel/bin/Release/net9.0-windows; do
    rm -rf "${R:?}/src/$p/${rid:?}"
  done
done

# the Android app. Its version code must grow with each release: 1.2.3 is 1020399, its betas 10203<their number>; a trial
# made of it for a few players (1.2.3-trial1) is 1020400: it goes over 1.2.3, and 1.2.4 goes over it.
if [ $ANDROID = 1 ]; then
  IFS=. read -r a b c <<< "$NUM"
  n=99; [[ "$V" == *-* ]] && { n=$(grep -o '[0-9]*$' <<< "$V"); n=$((10#${n:-0} % 99)); [[ "$V" == *-trial* ]] && n=$((n + 99)); }
  # each one from nothing: over what the other left, the app is made and stops as it opens (29/12/2026)
  A=$OUT/stage/android
  mkdir -p "$A"
  rm -rf src/Triforge.Android/obj src/Triforge.Android/bin
  dotnet publish src/Triforge.Android -c Release -o "$(cygpath -w "$A")" -v q -p:Version="$NUM" -p:InformationalVersion="$V" \
    -p:ApplicationDisplayVersion="$V" -p:ApplicationVersion=$((a * 1000000 + b * 10000 + c * 100 + n)) "-p:AndroidSdkDirectory=$(cygpath -w "$SDK")" \
    -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$(cygpath -w "$KEYS/triforge.keystore")" -p:AndroidSigningKeyAlias=triforge \
    "-p:AndroidSigningStorePass=file:$(cygpath -w "$KEYS/password.txt")" "-p:AndroidSigningKeyPass=file:$(cygpath -w "$KEYS/password.txt")" \
    > "$OUT/publish.log" 2>&1 || { grep -E "error" "$OUT/publish.log" | sort -u | head; echo "Android: publish failed"; exit 1; }
  rm -f "$OUT/publish.log"
  mv "$A"/*-Signed.apk "$OUT/Triforge-$V-android.apk" || exit 1
  # the same for 32-bit systems (a Fire TV Cube), on Mono and on trial: never the one for a phone (docs/dev/android.md, "The 32-bit app")
  rm -rf src/Triforge.Android/obj src/Triforge.Android/bin
  dotnet publish src/Triforge.Android -c Release -o "$(cygpath -w "$A")" -v q -m:1 -p:RuntimeIdentifiers=android-arm -p:RuntimeIdentifier=android-arm \
    -p:Version="$NUM" -p:InformationalVersion="$V" -p:ApplicationDisplayVersion="$V" -p:ApplicationVersion=$((a * 1000000 + b * 10000 + c * 100 + n)) \
    "-p:AndroidSdkDirectory=$(cygpath -w "$SDK")" -p:AndroidKeyStore=true "-p:AndroidSigningKeyStore=$(cygpath -w "$KEYS/triforge.keystore")" -p:AndroidSigningKeyAlias=triforge \
    "-p:AndroidSigningStorePass=file:$(cygpath -w "$KEYS/password.txt")" "-p:AndroidSigningKeyPass=file:$(cygpath -w "$KEYS/password.txt")" \
    > "$OUT/publish.log" 2>&1 || { grep -E "error" "$OUT/publish.log" | sort -u | head; echo "Android, 32 bits: publish failed"; exit 1; }
  rm -f "$OUT/publish.log"
  mv "$A"/*-Signed.apk "$OUT/Triforge-$V-firetv-32bit.apk" || exit 1
  for f in android firetv-32bit; do
    "$(ls -d "$SDK"/build-tools/* | sort -V | tail -1)/apksigner.bat" verify "$(cygpath -w "$OUT/Triforge-$V-$f.apk")" || { echo "Android: the signature of $f.apk is not right"; exit 1; }
  done
  rm -rf "${A:?}"
fi

# the check: nothing from the game's ROM (by name, by what a file holds, inside a .tfmod too), and no file that names the
# user's folder on the PC that made it (src/Directory.Build.props maps the sources' names)
python - "$OUT" "$(cygpath -w ~)" <<'PY' || exit 1
import os, re, sys, zipfile
bad_ext = ('.sfc', '.smc', '.dat', '.tables', '.srm', '.bps', '.ips', '.ups', '.spc', '.brr')
bad_name = ('zelda3', 'sram', 'alttp')
found = []
home = re.compile(rb'[\\/]+'.join(re.escape(x.encode()) for x in re.split(r'[\\/]+', sys.argv[2])[1:]) + rb'[\\/]', re.I)
def check(name, data=None):
    low = name.lower().replace('\\', '/')
    base = low.rsplit('/', 1)[-1]
    if base.endswith(bad_ext) or any(b in base for b in bad_name):
        found.append(name)
    elif data is not None and len(data) >= 0x8000 and any(data[o:o + 21].startswith(t) for o in (0x7fc0, 0x81c0) for t in (b'THE LEGEND OF ZELDA', b'ZELDANODENSETSU')):
        found.append(name + ' (a ROM)')
    if data is not None and (home.search(data) or home.search(data.replace(b'\0', b''))):
        found.append(name + ' (names the folder of this PC\'s user)')
for root, _, files in os.walk(sys.argv[1]):
    for f in files:
        p = os.path.join(root, f)
        with open(p, 'rb') as fh:
            data = fh.read()
        check(p, data)
        if f.endswith(('.tfmod', '.apk', '.nupkg')):
            with zipfile.ZipFile(p) as z:
                for n in z.namelist():
                    check(p + '!' + n, z.read(n))
if found:
    print('Refused, in the packages:')
    print('\n'.join('  ' + x for x in found[:30]))
    sys.exit(1)
PY

SIGNED=(); [ -f "$FLATPAK_KEY/triforge-flatpak.asc" ] && SIGNED=("--key=$FLATPAK_KEY")
if [ $FLATPAK = 1 ]; then
  bash tools/release/flatpak.sh "$OUT/stage/linux-x64/Triforge" "$V" "$OUT/Triforge-$V-linux-x64.flatpak" "${SIGNED[@]}" || { echo "flatpak: failed"; exit 1; }
fi
if [ $FLATPAK_ARM = 1 ]; then
  bash tools/release/flatpak.sh "$OUT/stage/linux-arm64/Triforge" "$V" "$OUT/Triforge-$V-only-for-arm64-linux.flatpak" "${SIGNED[@]}" || { echo "flatpak-arm64: failed"; exit 1; }
fi
if [ $APPIMAGE = 1 ]; then
  bash tools/release/appimage.sh "$OUT/stage/linux-x64/Triforge" "$V" "$OUT/Triforge-$V-linux-x64.AppImage" || { echo "appimage: failed"; exit 1; }
fi

# Windows' setups
for rid in $RIDS; do
  [[ $rid == win-* ]] || continue
  MSYS2_ARG_CONV_EXCL='*' "$ISCC" /Qp "/DVersion=$V" "/DNumber=$NUM" "/DArch=${rid#win-}" "/DSource=$(cygpath -w "$OUT/stage/$rid/Triforge")" \
    "/DOut=$(cygpath -w "$OUT")" "$(cygpath -w "$R/tools/release/setup.iss")" || { echo "$rid: setup failed"; exit 1; }
done

# the archives: a zip for Windows, a tar.gz for Linux and macOS (the programs marked executable)
python - "$OUT" "$V" $RIDS <<'PY' || exit 1
import os, sys, tarfile, zipfile, hashlib
out, v, rids = sys.argv[1], sys.argv[2], sys.argv[3:]
exe = {'Triforge', 'Triforge.Server', 'TriforgeLauncher', 'TriforgeEditor', 'createdump'}
sums = []
for rid in rids:
    if rid == 'linux-arm64':   # (its Flatpak only)
        continue
    top = os.path.join(out, 'stage', rid)
    name = f'Triforge-{v}-{rid}'
    if rid.startswith('win'):
        arc = os.path.join(out, name + '.zip')
        with zipfile.ZipFile(arc, 'w', zipfile.ZIP_DEFLATED) as z:
            for root, _, files in os.walk(top):
                for f in sorted(files):
                    p = os.path.join(root, f)
                    z.write(p, os.path.relpath(p, top))
    else:
        arc = os.path.join(out, name + '.tar.gz')
        def mode(ti):
            ti.uid = ti.gid = 0; ti.uname = ti.gname = ''
            if ti.isdir() or os.path.basename(ti.name) in exe:
                ti.mode = 0o755
            else:
                ti.mode = 0o644
            return ti
        with tarfile.open(arc, 'w:gz') as t:
            t.add(os.path.join(top, 'Triforge'), 'Triforge', filter=mode)
    h = hashlib.sha256(open(arc, 'rb').read()).hexdigest()
    sums.append(f'{h}  {os.path.basename(arc)}')
    print(f'{os.path.basename(arc)}: {os.path.getsize(arc) // (1 << 20)} MB')
for f in sorted(os.listdir(out)):
    if f.endswith(('.nupkg', '.apk', '.flatpak', '.AppImage', '-setup.exe')):
        sums.append(f"{hashlib.sha256(open(os.path.join(out, f), 'rb').read()).hexdigest()}  {f}")
        print(f'{f}: {os.path.getsize(os.path.join(out, f)) // 1024} KB')
open(os.path.join(out, 'SHA256SUMS.txt'), 'w', newline='\n').write('\n'.join(sums) + '\n')
PY
rm -rf "${OUT:?}/stage"
echo "Release $V ready (not published): $OUT"
