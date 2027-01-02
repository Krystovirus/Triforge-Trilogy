# Saves and backups

A profile has three game files, as the cartridge had (and three others for [Parallel Worlds](Parallel-Worlds), if it plays it). The game saves them; the launcher keeps dated copies of them and can export, import and bring them back. It can also [change what is in one](#editing-a-game-file) and [take the saves of an emulator](#from-an-emulator).

## Where the saves live

Everything a profile saves is in its own folder, inside the Triforge folder ([where it is on your system](Installing#where-your-files-are)):

```text
Profiles\<profile>\saves\
```

| File | Content |
|---|---|
| `sram.dat` | The three game files, as the cartridge's save memory holds them |
| `file1.json`, `file2.json`, `file3.json` | Each game file's options (the GAME FILE tab of [Game Options](Game-Options)) |
| `file1.achievements.json` … `file3.achievements.json` | Each game file's achievements, its time played and the place Link was last |
| `file1.places.json` … `file3.places.json` | The places Link has been to in each game file, for the world map's **Map fog** |
| `achievements.json` | The list of every achievement the profile's game knows (see [Achievements](Achievements)) |
| `file1.edited` … `file3.edited` | The game file was changed with the [save editor](#editing-a-game-file) |
| `save0.sav` … `save9.sav` | The save states |
| `save10.sav` | Your own save state, kept with **Save state** (see [Controls](Controls#in-the-options)) |
| Other files | What the profile's mods keep |

The profile's general settings are beside that folder, in `Profiles\<profile>\settings.json`, and the launcher's copies in `Profiles\<profile>\backups\`. See [Profiles](Profiles).

## The three game files

The file select screen is the original game's: it starts a game file, copies one to another place and erases one. A game file copied or erased there takes its options, its achievements and its time played with it. The time played on each game file is shown on the file select.

A game file saved with other mods than the ones installed opens a screen, **Game file N: other mods**, which lists the missing mods, the mods in another version and the mods installed since, with **Play anyway** and **Back**. What a missing mod kept for the file is not lost: it comes back when the mod is installed again.

## Saving while playing

A game file is saved:

- by the original game itself, as on the Super Nintendo (its Save and Quit, and after a Game Over);
- at any time from the pause menu: press `Esc`, choose **Save**. **Saved** shows beside the line. **Save** is greyed while no game file is played and during a transition.

The pause menu's **Save** stores the same progress as the game's own save and leaves you playing. A game file holds Link's progress, not the exact spot where he stands: to resume at the exact spot, use [Autosave](#autosave).

**Reset** and **Quit game** always ask first. With progress not saved, the question says "Your progress since the last save is not saved yet." and offers **Save and reset** / **Save and quit**, **Reset without saving** / **Quit without saving**, and **Back**. Closing the window asks the same question.

### Autosave

**Autosave** is an option of the SYSTEM tab, off by default. It does not save at intervals. With it on:

1. When the game closes, the whole game is written as it is, in save state 1 (`save0.sav`).
2. At the next start, the game resumes from that state, right where you were.

Nothing is written when the game is closed on its loading screen, nor while a replay or another player's game is shown.

> **Note:** Resuming loads a state, so the achievements earned in that session are not clean. See [Achievements](Achievements#clean-achievements).

### Save states

A *save state* is a copy of the whole game at one instant, in one of ten slots. It is separate from the three game files.

| Keys | Does |
|---|---|
| `Shift` + `F1` … `F10` | Saves the state in slot 1 … 10 |
| `F1` … `F10` | Loads the state of slot 1 … 10 |

Slot 1 (`F1`, `save0.sav`) is the one **Autosave** writes when the game closes: with Autosave on, keep your own states in slots 2 to 10.

## Editing a game file

On a profile's page, each game file has a pencil. It opens the save editor:

- **Link**: his name, hearts, magic, rupees, bombs and arrows, and his equipment.
- **Items**: each item of the menu, and what is in the bottles.
- **Dungeons**: the pendants and the crystals, and the keys, compass and map of each dungeon.
- **Story**: how far the story is, who follows Link, where he begins.
- A page for each mod that keeps something in the game file. How clear it is depends on the mod ([for mod makers](Save-Editor-for-Mods)).

Nothing is written until you press **Save**. A backup of the game files is made first, each time. The game must be closed.

The **Story** page only says how far the story is. Doors opened, chests emptied and bosses beaten stay as they are, so a step forward may leave something closed.

With [Autosave](#autosave) on, the game would go on from before your changes: the editor puts that autosave away, and the game begins from the file select next time. Save states you made yourself (`F1` to `F10`) hold the game file as it was then: loading one brings the old one back.

What is earned afterwards in an edited file counts, but is not [clean](Achievements#clean-achievements). Changing only the name keeps the file clean.

In a profile that plays [Parallel Worlds](Parallel-Worlds), the editor has the names of its items, its jewels and its dungeons.

## From an emulator

**From an emulator…**, above a profile's game files (also in **More**, as **Import from an emulator…**), takes the games you began in an emulator. You can also drop the file on the window.

1. Save in the game itself (Save and Quit), then close the emulator.
2. Choose the file. The one to take first is the `.srm` (or `.sav`) with the name of your ROM.
3. Say in which of the profile's three files each game goes. A game that is replaced stays in the profile's backups.

It reads:

- battery saves (`.srm`, `.sav`) of any emulator;
- save states of Snes9x, bsnes and most others that keep the memory in the file. In a state, the game being played is found too, as it was at that moment. Link then begins at his starting place, not where he stood;
- these in a `.zip` or a `.gz`, and RetroArch's compressed saves.

| | |
|---|---|
| Parallel Worlds | Yes, in a profile that plays Parallel Worlds. |
| A Japanese game | Yes. In a profile that plays another version, the player is named Link: the others cannot write that name. |
| A randomizer | Only what Link has comes over, not the seed. |
| The Game Boy Advance version | No, its saves are of another kind. |

## To an emulator

**More**, **Export for an emulator…** writes the three game files as an `.srm`. Give it the same name as your ROM and put it where your emulator keeps its saves, with the game closed there. More than 999 rupees become 999, except in Parallel Worlds. What mods keep does not go with it. The game files of Parallel Remodel cannot be exported this way.

## The launcher's backups

A *backup* (the launcher also calls it a *copy*) is a `.zip` of the profile's whole `saves\` folder, named with its date and time, in `Profiles\<profile>\backups\`.

### When one is made

- **Before each game**: the launcher makes one each time it starts the game on a profile that has saves. This is the setting **Back up before each game** (on by default).
- **When you ask**: the **Back up** button of a profile's page, or **Make a copy** on the **Saves** page.
- **Before the launcher changes the game files**: bringing a copy back, importing game files or an emulator's, or saving in the save editor first copies what is there.

Each profile keeps its newest backups, 20 by default; the oldest go. The launcher's **Settings** page, panel **Backups**, has both settings:

| Setting | Choices | Default |
|---|---|---|
| Back up before each game | Off, On | On |
| Backups kept per profile | 5, 10, 20, 50 | 20 |

### Bringing a backup back

1. Close the game.
2. In the launcher, open the profile. On its **Overview** tab, panel **Backups**, choose **Bring one back**.
3. Choose the copy by its date, then **Bring it back**.

The copy takes the place of the current game files (the whole `saves\` folder). The files that were there are copied first, so the step can be undone the same way.

### Exporting and importing game files

Both are in the **More** menu of a profile's page.

- **Export the game files…** writes the profile's `saves\` folder as one `.zip` where you choose.
- **Import game files…** asks, then puts the game files of a `.zip` in place of the profile's. The current ones are copied to a backup first. The launcher refuses a `.zip` that has no `sram.dat`. The game must be closed.

To move saves from one profile to another, export them from the first and import them into the second: all three game files go together. A single game file cannot be sent to another profile; inside a profile, the file select copies a game file to another place.

Two other entries of the **More** menu concern saves:

- **Duplicate** makes a new profile with the same mods, game files, settings and notes (not its backups).
- **Share…** writes the profile's mods and settings as a `.zip`, with no game file.

## The Saves page

**Saves**, in the launcher's menu, shows every profile at once: its three game files (name, hearts, time played, or **Empty**), how many copies it has and when the last one was made, with **Make a copy** and **Open profile**.

A profile's **Overview** tab shows the same three files as cards, with the pendants and crystals won, the place Link was last, and **Last played** on the most recent one.

## Nothing is lost by a click

Deleting a profile, or removing a mod from a profile, does not erase it: the launcher moves it to

```text
LauncherData\deleted\
```

in a folder named with the date and time. A deleted profile goes there whole, with its game files and its backups.

The launcher's **Settings** page, panel **Removed profiles and mods**, shows how many items are kept there and their size. **Delete for good…** empties the folder; that cannot be undone.

The launcher has no button to bring a deleted profile back. With the launcher closed, move its folder from `LauncherData\deleted\` back into `Profiles\`.
