# Installing and updating mods

A mod is a program that changes or adds to the game. It comes as one file ending in `.tfmod`. No mod comes with
Triforge.

Mods are handled in the launcher only, in two steps:

1. The `.tfmod` is added to the **library**, the launcher's own store of mods (`LauncherData\library\`). The **My
   mods** page shows it.
2. From the library, the mod is installed into the profiles you choose. A profile is a separate way of playing with
   its own mods and saves (see [Profiles](Profiles)), so the same mod can be in one profile and not in another.

> **Warning:** A mod is a program that runs on your computer with the game. Install mods from authors you trust.

## My mods

The **My mods** page (menu on the left) lists every mod on this computer: those of the library, and those a profile
has.

| On the page | What it does |
|---|---|
| **Search…** | Filters by name, author, tag or description. |
| **+ Add a .tfmod** | Adds mod files to the library. |
| **All**, **Updates** | Shows every mod, or only those for which a profile has an older version than the library. |
| **Update all (N)** | Shown when N mods can be updated: updates them in every profile that has them. |
| A mod's line | Its icon, name, version, author and description. Clicking it opens the mod's page. |
| The profile names on a line | The profiles that have the mod. "↑" marks a profile with an older version than the library's; "· off" one where the mod is turned off. |
| **Install…** | Installs the library's mod into profiles. |

## Adding a .tfmod

Either:

- press **+ Add a .tfmod** in My mods and choose one or several files; or
- drop `.tfmod` files anywhere on the launcher's window.

The launcher answers "✓ Added:" with the mod's name and version, and the version the library had before when it was
another one. A file that cannot be added is named with the reason:

| The launcher says | What it means |
|---|---|
| "Only .tfmod files can be added." | The dropped files are not mods. |
| "this is not a Triforge mod (no mod.json in it)" | The file ends in `.tfmod` but is not a mod package. |
| "its mod.json gives no id or no version" | The package is not complete. |

Adding a mod to the library installs it nowhere yet.

## Installing a mod into profiles

1. In My mods, or on the mod's page, press **Install…**.
2. The question "In which profiles?" lists every profile. Tick those that get the mod.
3. Press **Install in N profiles**.

What the list shows beside a profile:

| Mark | Meaning |
|---|---|
| "Already in it" | The profile has this version, turned on. It stays ticked and cannot be changed here. |
| "Update 1.0.0 → 1.1.0" | The profile has an older version; installing updates it. |
| "Off: turned on" | The profile has the mod turned off; installing turns it on. |

The last line, **A new profile**, makes a profile named after the mod and installs the mod into it.

The game itself installs the mod into each profile, at once and without opening a window. It checks every file of
the package against the SHA-256 the package lists for it, and refuses a package that is damaged or was changed. The
launcher then says "installed in" with the profiles' names, or lists the problems, profile by profile. The answers
to a refused mod are in [Troubleshooting](Troubleshooting#a-mod-does-not-install).

## A mod that needs a newer Triforge

A mod is not installed when your Triforge cannot run it. The launcher says why, and what to do:

- **Made for a newer Triforge than yours.** Press **Update Triforge**: Triforge is updated, opens again, and goes on with that
  mod. When an older version of the mod runs on the Triforge you have, that one can be installed instead. Where the launcher
  cannot update Triforge itself, it says how to get the new version ([Updating Triforge](Installing#updating-to-another-version)).
- **It uses a modding API this Triforge no longer supports.** A newer Triforge changes nothing: the mod needs an update from
  its author. This is rare: a mod keeps running on every later Triforge until the API's first number changes
  ([Compatibility and versioning](Compatibility-and-Versioning)).

## Mods that need other mods

A mod may need other mods, each from a least version. The mod's page lists them under **Needs**, marked "(missing)"
when the library does not have them.

- When the library has a needed mod, installing the mod installs the needed one into the same profiles first.
- When it does not, the launcher says so: "needs … which the library does not have." Add the needed mod's `.tfmod`
  to the library, then install again. Without it, the game refuses to load the mod.

The game loads a mod after the mods it needs. The order is not set by hand.

## A mod's page

Clicking a mod opens its page: its banner, icon, name, author, version and tags, and two tabs.

| On the page | What it shows |
|---|---|
| **Overview** | The mod's description and its pictures. A picture opens larger when clicked. |
| **Changes** | The author's notes about its versions. |
| **About** | Its version, the mods it needs, its website. |
| **⤓ Install…** | The install question. |
| **Remove from the library…** | Takes the mod out of the library. |

## A profile's mods

A profile's page has a **Mods** tab listing the mods of that profile.

| On a mod's line | What it does |
|---|---|
| The switch | Turns the mod off or on. A mod turned off stays in the profile with its files and settings; the game does not load it. |
| **Update** | Shown when the library has a newer version: brings the profile's mod to it. |
| The eye | Opens the mod's page. |
| The bin | Removes the mod from this profile, after "It leaves this profile." |

Above the list: a search box, **Update all (N)** when N mods can be updated, and **+ Add mods**, which opens My
mods.

The profile's mods cannot be changed while the game runs: "Close the game before changing its files."

A profile with no mod plays the original game.

## Updating a mod

A mod is updated from a newer `.tfmod`:

1. Add the newer `.tfmod` to the library ([Adding a .tfmod](#adding-a-tfmod)). My mods then counts the mod under
   **Updates**, and each profile having the older version is marked.
2. Update it where you want it:
   - in **My mods**, press **Update all (N)**: every mod with a newer version is updated, in every profile that has it; or
   - in a profile's **Mods** tab, press **Update** on its line, or **Update all (N)**; or
   - press **Install…** and tick the profiles marked "Update".

The mod's settings in that profile are kept. **Update all** leaves a mod that a profile keeps at a version, and a mod that is
turned off is updated and stays off.

**Before you play**, the launcher tells you when mods of the profile have an update, and what each brings:

| Button | What it does |
|---|---|
| **Update and play** | Updates those mods, then starts the game. |
| **Play without updating** | Starts the game as it is. You are asked again next time. |
| **Skip these versions** | Starts the game as it is, and no longer asks about these versions, only about newer ones. |

A mod turned off, or kept at a version, is not in that list. With no internet connection, the game starts with what is already
known. If a mod will not load at all, the launcher says so first: you can play with it off, or update Triforge when that is what
it needs. A profile started from Steam or a shortcut does not ask about updates; the launcher opens only for a mod that will not
load, until you choose to play with it off.

A profile is never updated by itself: adding a newer version to the library changes no profile until you update it.

## Removing a mod

- **From a profile**: the bin on its line in the profile's **Mods** tab. The other profiles and the library keep it.
- **From the library**: **Remove from the library…** on the mod's page. "The profiles that have it keep it."

Either way the files are moved to the launcher's removed things, not erased: see
[Removed things](Profiles#removed-things).

## Files a mod opens

Some mods open files of their own: a seed or settings for a randomizer, for example. Give such a file to the launcher in
one of these ways:

| System | How |
|---|---|
| Every system | Drop the file on the launcher's window, or on the game's window while you play. |
| Windows | Right-click the file, **Open with**, then Triforge. Triforge is offered there but stays the program of `.tfmod` files only. |
| Linux (Flatpak) | Open the file with Triforge from the file manager. |
| Android | In another app, **Open with** or **Share**, then Triforge. |

The launcher answers "Open … ?" and names the profile that will play. When several profiles have a mod for the file, it
asks which one. The game then starts and the mod shows the file. If that profile is already being played, the game takes
the file at once.

"No profile opens …" means that none of your profiles has a mod for this kind of file: add the mod it was made for, then
open the file again.

Two kinds are for the launcher itself: a `.tfmod` is added to the library, and your ROM of the game is added to the
[game data](Game-Data).

## A mod's settings

A mod's own settings are in the game, not in the launcher: the **MODS** tab of the game's options lists the mods of
the profile being played, and opens each mod's settings. See [Game options](Game-Options).

## Mods and playing online

Joining a game needs the same game and exactly the same mods at the same versions as its host; a difference is
refused. Before playing with others, install the same versions of the same mods into the profile you play with. See
[Playing online](Playing-Online).

## The catalogue (Browse)

The catalogue is the list of published mods that the launcher's **Browse** page shows.

- **Where it is.** The Browse page reads the GitHub repository `Lejiww/Triforge-mods`, which keeps every published
  version of every mod. Authors send their mods there ([Publishing a mod](Publishing-a-Mod)).
- **Installing from it.** The launcher downloads the mod's `.tfmod`, checks its SHA-256 against the one the index
  lists, and installs it. A file whose SHA-256 differs is not installed.
- **Versions.** A published version is never replaced, and the older versions stay listed. Playing online needs
  exactly the same versions on every player's computer, so an older version can still be installed.
- **What "listed" means.** Since 28 December 2026, a mod or a new version is listed only once its source code, open on GitHub, was
  read and compared with its package. This is no promise that it has no fault: a mod is a program that runs on your computer, so
  install mods from authors you trust.
- **Mods from elsewhere.** A `.tfmod` obtained outside the catalogue can still be added by hand
  ([Adding a .tfmod](#adding-a-tfmod)). The launcher then asks you to confirm a mod that is "not from the
  catalogue".
