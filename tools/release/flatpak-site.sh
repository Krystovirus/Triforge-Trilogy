#!/bin/bash
# Triforge's Flatpak repository: from it the software centers (Discover, GNOME Software) bring each new version to those who installed the
# .flatpak file. Static files, put online as they are (GitHub Pages of Lejiww/Triforge-flatpak). Adds a version to it, signed; only the
# last one stays. Runs on Linux; from Windows it runs itself again in WSL.
# Usage: tools/release/flatpak-site.sh <the version's .flatpak> <the key's folder> <the repository's folder, made if it is not there>
#   (one processor's file at a time: run it for each; the other one's stays there)
set -eo pipefail
HERE=$(cd "$(dirname "$0")" && pwd)
if [[ "$(uname)" != Linux ]]; then
  for d in $(wsl -l -q | tr -d '\r\0'); do   # the first of WSL's systems that has flatpak
    MSYS2_ARG_CONV_EXCL='*' wsl -d "$d" -- sh -c 'command -v flatpak && command -v bash' > /dev/null 2>&1 && DISTRO=$d && break
  done
  [[ -n "$DISTRO" ]] || { echo "flatpak-site: no Linux in WSL has flatpak (docs/dev/release.md)"; exit 1; }
  w() { echo "/mnt/$(cygpath -ma "$1" | sed -E 's#^([A-Za-z]):#\L\1#')"; }
  mkdir -p "$3"
  MSYS2_ARG_CONV_EXCL='*' wsl -d "$DISTRO" -- bash -lc "tr -d '\r' < '$(w "$HERE/flatpak-site.sh")' > /tmp/triforge-flatpak-site.sh && bash /tmp/triforge-flatpak-site.sh '$(w "$1")' '$(w "$2")' '$(w "$3")'"
  exit
fi
FILE=$1; KEY=$2; SITE=$3
[[ -f "$FILE" && -f "$KEY/triforge-flatpak.asc" ]] || { echo "flatpak-site: the .flatpak or the key is missing"; exit 1; }
W=$(mktemp -d); trap 'gpgconf --homedir "$W/gpg" --kill all 2> /dev/null || true; rm -rf "$W"' EXIT
do_it() { "$@" > "$W/log" 2>&1 || { echo "flatpak-site: $*"; cat "$W/log"; exit 1; }; }
mkdir -m 700 "$W/gpg"
do_it gpg --homedir "$W/gpg" --batch --import "$KEY/triforge-flatpak.asc"
ID_KEY=$(gpg --homedir "$W/gpg" --batch --with-colons -K 2> /dev/null | awk -F: '/^fpr/ { print $10; exit }')

# worked on in Linux's own files (the repository's links are not Windows'), from what is online
mkdir -p "$W/repo" "$SITE"
[[ -f "$SITE/config" ]] && tar -C "$SITE" --exclude='./.git*' --exclude=./README.md --exclude=./.nojekyll -cf - . | tar -C "$W/repo" -xf -
mkdir -p "$W/repo"/{objects,refs/heads,refs/mirrors,refs/remotes,state,tmp,extensions}   # (git keeps no empty folder)
[[ -f "$W/repo/config" ]] || printf '[core]\nrepo_version=1\nmode=archive-z2\nindexed-deltas=true\n' > "$W/repo/config"
cp "$FILE" "$W/triforge.flatpak"
do_it flatpak build-import-bundle --no-update-summary --gpg-sign="$ID_KEY" --gpg-homedir="$W/gpg" "$W/repo" "$W/triforge.flatpak"
do_it flatpak build-update-repo --title=Triforge --default-branch=stable --prune --prune-depth=0 --gpg-sign="$ID_KEY" --gpg-homedir="$W/gpg" "$W/repo"

cat > "$W/repo/README.md" <<'README'
# Triforge's Flatpak repository

From these files, your software center (Discover, GNOME Software, or `flatpak update`) brings each new version of
[Triforge](https://github.com/Lejiww/Triforge) to those who installed its `.flatpak` file. There is nothing to download here: Triforge is
installed from its [releases](https://github.com/Lejiww/Triforge/releases/latest).
README
echo '* -text' > "$W/repo/.gitattributes"   # (every file as it is, on any computer)
touch "$W/repo/.nojekyll"
rm -rf "$W/repo"/{tmp,state,extensions} "$W/repo/.lock"
find "$SITE" -mindepth 1 -maxdepth 1 ! -name .git -exec rm -rf {} +
tar -C "$W/repo" -cf - . | tar -C "$SITE" --no-same-owner --no-same-permissions -xf -
echo "Triforge's Flatpak repository, in $SITE: $(find "$W/repo" -type f | wc -l) files, $(du -sm "$W/repo" | cut -f1) MB"
