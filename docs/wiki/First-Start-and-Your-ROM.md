# First start and your ROM

Triforge ships nothing of the original game. You give your own ROM of *A Link to the Past*, and the launcher builds
the game data from it on your computer. Triforge is not affiliated with Nintendo.

A ROM is a file holding the contents of the game's cartridge. The game data is the file the game reads: the maps, the
graphics, the music and the texts, taken from your ROM.

## The first start

1. Start the launcher (see [Installing](Installing)). It opens on a card titled **Welcome**: "To play,
   choose your copy of A Link to the Past." The menu on the left stays locked until a ROM is given.
2. Give your ROM: drop the file on the card ("Drop your ROM here"), or press **Choose the file…** and pick it.
3. The launcher names the version it found, for example "A Link to the Past · USA", marked **Recognised**. The
   **Name** field holds the name of this game data, "A Link to the Past (USA)" for that version; you may type another
   while the data is made.
4. The launcher makes the game data. It shows four steps: "Reading the ROM", "The world, the dungeons and the music",
   "The pictures and the text", "Loading data".
5. A **Ready to play** dialog says the game data has been added. Press **Let's go**.
6. The launcher shows its Home page. Press **Play**.

The profile selected on the Home page is "My game", made by the launcher at its very first start. A profile is a
separate way of playing, with its own mods, saves and settings: see [Profiles](Profiles). The ROM you gave is the
game data of that profile.

## Which files are accepted

| What | Accepted |
|---|---|
| Extension | `.sfc` or `.smc`; `.nes` for [the two NES games](Supported-Game-Versions#the-legend-of-zelda-and-zelda-ii). A [patch](Patches) has its own: `.ips`, `.ups` or `.bps`, or the `.zip`, `.rar` or `.7z` it came in. |
| Size | From 512 KB to 8 MB. |
| Copier header | A 512-byte header at the start of the file (common in `.smc` files) is removed before the ROM is read. |
| Version | An unmodified ROM of one of the versions listed in [Supported game versions](Supported-Game-Versions). |

The launcher identifies a ROM by its SHA-1, a fingerprint computed from the file's contents (without the copier
header). The file's name does not matter. A ROM that was patched or changed in any way has another SHA-1: it can
be added only after the unmodified ROM it was made from, which Triforge needs to see what was changed. Translations and other
patches made by fans are put on the game by the launcher itself: see [Patches](Patches).

A ROM inside an archive (a `.zip`, for example) must be unpacked first.

## What the launcher does with your ROM

It reads the ROM once and keeps three things in `LauncherData\roms\<SHA-1>\`, inside the Triforge folder:

| File | What it is |
|---|---|
| `rom.sfc` | A copy of your file. |
| `rom.json` | Which version it is, its name, when it was added. |
| `zelda3_assets.dat` | The game data made from it. Every version also has `zelda3_assets.tables` beside it. |

The game data is made once and serves every profile. The launcher keeps the copy of your ROM so that it can make the
data again by itself when a version of Triforge makes it another way. The original file you chose is not changed and
is no longer needed by Triforge.

Nothing is sent anywhere: the ROM is read and the data is made on your computer.

Other versions of the game can be added at any time, and each profile chooses which one it plays: see
[Game data](Game-Data).

## When the ROM is refused

The launcher says what is wrong inside the card, and waits for another file. The list of versions at the end of a
message is the list of playable versions.

| The launcher says | What it means |
|---|---|
| "This file is empty: it holds no game." | The file has no contents. |
| "This file is not a ROM of A Link to the Past." | The file is too small or too big to be the game, or a dropped file does not end in `.sfc` or `.smc`. |
| "This ROM is not one Triforge knows. It needs an unmodified A Link to the Past: USA, Germany, France, Canada (French), Europe, Chinese translation, Russian translation, Japan 1.0, Japan 1.1 or Japan 1.2." | The ROM's SHA-1 is not one in Triforge's list: another game, a patched or changed ROM, or a damaged file. |
| "This ROM is not one Triforge knows: an unmodified A Link to the Past is needed first (…). A changed one can be added after the version it was made from." | The same, or this one was made with a patch: add first the unmodified ROM it was made from. |
| "The game's data could not be made from this ROM: …" | The ROM is a playable version, but making its data failed; the reason follows. |
| "This file is no longer there." | The file chosen was moved or deleted before it was read. |
| "This file could not be read." | The dropped file did not reach the launcher whole. Drop it again, or use **Choose the file…**. |

The difference between a playable and a recognised version is explained in
[Supported game versions](Supported-Game-Versions).
