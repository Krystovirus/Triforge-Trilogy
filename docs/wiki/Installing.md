# Installing

Triforge runs on Windows, Linux, SteamOS, macOS and Android. Take the file made for your system, install it, and start
Triforge: it asks for your ROM of the game.

Download: [the latest release](https://github.com/Lejiww/Triforge/releases/latest)

> **Note:** Paths in this guide are written with `\`, as on Windows. On Linux and macOS, read `/`.

## Which file

| System | File | What the system needs |
|---|---|---|
| Windows 10 or 11 (64 bits) | `Triforge-<version>-win-x64-setup.exe`, or the portable `Triforge-<version>-win-x64.zip` | WebView2, the system's web view, for the launcher's window. The setup installs it if it is missing. |
| Only for an old PC whose Windows 10 is a 32-bit one | `Triforge-<version>-win-x86-setup.exe`, or the portable `Triforge-<version>-win-x86.zip` | The same. |
| Linux (x64), any distribution | `Triforge-<version>-linux-x64.flatpak` | Flatpak. The file brings the rest. |
| Linux (x64), one file to start, nothing to install | `Triforge-<version>-linux-x64.AppImage` | A system of 2022 or later (Ubuntu 22.04, Debian 12, Fedora 36, Arch...). The file brings the rest. |
| SteamOS (Steam Deck) | `Triforge-<version>-linux-x64.flatpak`, or `Triforge-<version>-linux-x64.AppImage` | Nothing: SteamOS has Flatpak, and starts an AppImage as it is. |
| Linux (x64), without Flatpak | `Triforge-<version>-linux-x64.tar.gz` | A recent system (Ubuntu 24.04, Debian 13, Fedora 39 or later), with WebKitGTK (`libwebkit2gtk-4.1-0`) and `libnotify4` for the launcher's window, and OpenSSL 3. Most desktops have them; the newest Arch has OpenSSL 4 only: take the AppImage there. |
| Linux on a 64-bit ARM processor | `Triforge-<version>-only-for-arm64-linux.flatpak` | On trial. Flatpak. The file brings the rest. See [On a Linux ARM device](#on-a-linux-arm-device). |
| macOS, Apple silicon (M1 and later) | `Triforge-<version>-osx-arm64.tar.gz` | macOS 14 or later. |
| macOS, Intel | `Triforge-<version>-osx-x64.tar.gz` | macOS 14 or later. |
| Android 8 or later | `Triforge-<version>-android.apk` | A 64-bit phone or tablet. See [On Android](#on-android). |
| Only for a Fire TV Cube, or another device whose Android is a 32-bit one | `Triforge-<version>-firetv-32bit.apk` | On trial and slow. **Not for phones.** See [On a Fire TV Cube](#on-a-fire-tv-cube). |

No .NET runtime has to be installed on any system: the programs carry their own.

`SHA256SUMS.txt`, beside the archives, holds the SHA-256 of each file (see
[Checking the download](#checking-the-download)).

## On Windows

**With the setup.** Start it and follow it. It installs Triforge for you alone, without an administrator's password,
in `%LOCALAPPDATA%\Programs\Triforge` (you may choose another folder), and makes a shortcut to the launcher.

**With the portable zip.** Choose "Extract All" on the zip and put the `Triforge` folder where you like: your user
folder, another drive, a USB disk. Start `Launcher\TriforgeLauncher.exe`.

The programs are not signed: the first time, Windows may show "Windows protected your PC". Choose "More info", then
"Run anyway".

## On Linux

**With Flatpak.** Open the `.flatpak` file with your software center, or in a terminal:

```sh
flatpak install --user ./Triforge-<version>-linux-x64.flatpak
```

Flatpak fetches what Triforge runs on, from Flathub, the first time. Then start Triforge from your applications' menu,
or with `flatpak run io.github.lejiww.triforge`. Of your files, it sees your Downloads folder and what is plugged in (a card, a
stick), and the files you choose in your desktop's own dialog: a bug report is kept in Downloads.

**With the AppImage.** It is the whole of Triforge in one file. Allow it to run (the file's properties, Permissions,
or the first line below), then open it:

```sh
chmod +x Triforge-<version>-linux-x64.AppImage
./Triforge-<version>-linux-x64.AppImage
```

**With the archive.** Unpack it, then start `Launcher/TriforgeLauncher`:

```sh
tar -xzf Triforge-<version>-linux-x64.tar.gz
./Triforge/Launcher/TriforgeLauncher
```

### On a Linux ARM device

For a computer or a handheld whose **Linux** runs on a 64-bit ARM processor (`uname -m` says `aarch64`). A player installed it and plays with it on a
Retroid Pocket 6 with ArmadaOS. It is still on trial: no other device was tried. On Android, take the `.apk` instead.

Open `Triforge-<version>-only-for-arm64-linux.flatpak` with the software center, or type:

```sh
flatpak install --user Triforge-<version>-only-for-arm64-linux.flatpak
```

It brings everything the launcher needs. It takes the place of the archive of Triforge 1.11.0, which did not open on a handheld without
WebKitGTK; if you play with that one, [your profiles and your saves](#where-your-files-are) can be copied to the Flatpak's folder.

If the game is slow, take **Fast** in the options' picture presets.

Tell us how it goes, with the name of your device, in the Discord's `#bug-reports`: it is the best help there is for this one.

## On SteamOS

1. In Desktop Mode, download the `.flatpak` file and open it: Discover installs it.
2. Start Triforge from the applications' menu and give it your ROM. The choice of a file is easier in Desktop Mode, with
   the trackpad.
3. To play in Gaming Mode, right-click Triforge in the applications' menu and choose "Add to Steam". To start one of your
   profiles at once from there, see [Playing it from Steam](Profiles#playing-it-from-steam-or-from-a-shortcut).

While you play, the launcher closes, so that the controller is the game's alone; it opens again when the game ends. In the
launcher's Settings, "While playing" keeps it open, or closes it for good.

With the AppImage: put the file where it will stay, allow it to run (right-click, Properties, Permissions), open it, and
right-click it to choose "Add to Steam".

## On Batocera

1. Take the `.AppImage` and put it in `/userdata/roms/ports`. Leave the `.flatpak` out of `roms/flatpak`: Batocera would try to play that
   file itself.
2. Open a terminal (F1, then Applications) and start it once, unpacked for the time you play:

   ```sh
   cd /userdata/roms/ports
   chmod +x Triforge-<version>-linux-x64.AppImage
   ./Triforge-<version>-linux-x64.AppImage --appimage-extract-and-run
   ```

3. For a line in the menu of Ports, put that last command in a file `Triforge.sh` in the same folder.

Your profiles and saves are in `/userdata/system/.local/share/Triforge`, whatever the way Triforge is started: they stay when the console
is turned off. Since 1.10.0; before it, they were in the unpacked folder. If you unpacked an older Triforge for good, copy `Profiles` and
`LauncherData` from its `usr/lib/triforge` folder to that place before you replace it.

## On macOS

1. Double-click the archive: it unpacks a `Triforge` folder.
2. Drag `Triforge` (the application in it) to your Applications folder and open it.
3. Triforge is not signed with an Apple certificate: the first time, macOS says it could not check it. Close that
   message, open System Settings > Privacy & Security, scroll down, and choose "Open Anyway". macOS asks only once.

In Terminal, one command does the same as step 3:

```sh
xattr -dr com.apple.quarantine /Applications/Triforge.app
```

## On Android

1. Download the `.apk` on the phone and open it. Android asks you to allow your browser or your file manager to
   install apps: allow it, then install.
2. Open Triforge. It is the same launcher as on a computer: give it your ROM, choose a profile, press **Play**.

The launcher's pages are in the bar at the foot of the screen: **Home** (your profiles and the news), **Mods**, **Game
data** and **Settings**. Touch a profile to open it: its mods, its options, its game files and its backups each have
their own page. The arrow at the top, or the phone's Back gesture, goes back.

The game shows a controller on the screen: the cross (or a round stick, as you prefer), A B X Y, L and R, Select and Start. The button with three bars,
or the phone's Back gesture, opens the game's menu, whose last line goes back to the launcher. Connect a controller
(Bluetooth or USB) and the buttons leave the screen.

The buttons are set in the options, under **Touch**, from the game's menu or the profile's page:

| Setting | What it does |
|---|---|
| Buttons on the screen | Auto hides them while a controller is connected; Always and Never do as they say. |
| Opacity | How much they hide the game: from 10% to 100%. |
| Button size | From 70% to 130%. |
| Move, change, add buttons | Each group is dragged where your thumbs want it. Tap a button to choose what it does; **Add a button** gives up to six more, for a state saved, turbo or a control of a mod. **Reset** puts everything back. |
| Move Link with | The cross, or a round stick. |
| Cross under the thumb | The cross (or the stick) comes where the left thumb touches the screen. |
| Vibration | A short one for each button pressed. |
| Fast-forward button | One more button: a press speeds the game up, another brings it back. |

Menus are used with a finger: tap a line, drag a page to scroll it.

**In portrait, or on two screens.** Under **Video**, set **Screen orientation** to **Portrait** (or **Auto**, which turns
with the phone): the game is at the top, the buttons at the bottom. Between them are the hearts, the magic and the
counters, and where the screen is long enough three pages. **Items** shows what you have: touch an item, or one of the
bottles, to put it on Y. When mods add more items than fit, the tall buttons on the sides turn the pages. **Map** is the world as the **World map** option has it, or the dungeon Link
is in: its rooms in their own shapes as he finds them, the others dim once he has the dungeon's map. The golden triangles go up and
down its floors. The third page holds the game's own **Start menu**, where a touch puts an item on Y too; touch its tab again to have the
achievements there instead, or a menu of your mods. On a console with a
second screen, such as the AYN Thor, the Ayaneo Pocket DS or the Retroid Pocket Duo, all this fills the lower screen and the game keeps the
upper one to itself. If it does not show there, set **Lower screen** to **Always**. A second screen above the console, such as the Retroid Dual Screen Add-on: turn on **Swap the screens**, and the game goes up there. **Show the HUD on** chooses which of the two has the hearts
and the counters.

What differs from a computer:

- The GD Editor, the dedicated server and the tools for making mods are on computers only. A game made with the GD
  Editor and shared as a file is played on Android as well.
- Your profiles are in the phone's Files app, under **Triforge** in its menu. A profile's page opens its folder there
  (the three dots at the top, then **Show in Files**): copy into a mod's folder the files it asks for, or copy your saves out.
- The HD effects ask much of a phone. If the game slows down, turn some off in the profile's options.
- **Removing the app removes your profiles and saves**: export them first, or keep them in
  [a folder of the phone](Profiles#on-android). Installing a newer `.apk` over it keeps them.

### On a TV

No USB stick and no file app are needed: your ROM comes from your phone or your computer, by your own network.

1. On the TV, press **Choose the file…**. The launcher shows an address, a code and a square picture.
2. On a phone or a computer **on the same Wi-Fi**, open that address in the browser and write the code. With a phone, point the camera at the
   square instead: the address and the code are in it.
3. Choose your file there. The TV shows it coming, then goes on by itself.

Mods, patches, profiles and game files are sent the same way: wherever the launcher asks for a file. **A file on this TV…** opens the TV's own screen
of files instead.

- The file goes straight from one device to the other: nothing is put on the internet. The TV listens only while it shows the address.
- The page does not open? The two devices must be on the same network: not a guest Wi-Fi, not a VPN, and the phone not on its mobile data. Write
  the address as it is shown, with its last number (`192.168.1.20:8080`), and `http://` before it if the browser searches for it.

### On a Fire TV Cube

A Fire TV Cube's Android is a 32-bit one: the usual `.apk` does not install there. `Triforge-<version>-firetv-32bit.apk` is for it, and for
the few other devices in the same case.

- **Never take it for a phone or a tablet**: the usual `.apk` is much faster there.
- It is on trial: it has not been tried on every device, and what it is made with is no longer looked after for 32-bit systems. It may stop at a later
  version.
- It is slow. In the profile's options, choose the **Fast** graphics; the HD effects are too much for it. On a Fire TV Cube, a player measured 38 to 50 pictures a second that way.
- **What James Lovelace saw on other TVs and boxes**:

  | Device | Result |
  |---|---|
  | Toshiba Fire TV, 65 inches (Fire OS 8.1.8.5), version 1.11 | The game plays, with no mod and no HD effect. The sound crackles at times. |
  | An older Toshiba Fire TV (Fire OS 7), version 1.11 | Plays badly, and the sound crackles, with everything at its lowest. |
  | Sony Bravia TV of 2022 (Android 14), Chromecast HD, version 1.10 | It installs and plays, very slowly, with everything at its lowest. |
  | Fire TV Stick (Fire OS 7), version 1.10 | Too slow to play. |

- **On a TV that is too slow, stream the game instead**: play on your computer, and show it on the TV with an app made for that, such as Steam Link. The same player had it
  working perfectly on their Fire TV, with a wired network.
- **To let the launcher bring Triforge up to date**, allow it once in the Fire TV's *Settings*, *My Fire TV*, *Developer options*, *Install unknown apps*: turn
  **Triforge** on, then press **Update** on the launcher's Home page.
- The remote is enough for the menus: the arrows, OK and Back; Rewind and Fast-forward go from one tab of the options to the next (or Up from the first
  line, then left and right). To play, connect a controller.
- If something goes wrong, the launcher's settings have **Save the game's log…**: the file is what to send with a report.

## Checking the download

Compute the SHA-256 of the archive you downloaded and compare it with its line in `SHA256SUMS.txt`. The two must be
the same; upper or lower case does not matter.

Windows (PowerShell):

```powershell
Get-FileHash .\Triforge-<version>-win-x64.zip -Algorithm SHA256
```

Linux:

```sh
sha256sum Triforge-<version>-linux-x64.tar.gz
```

macOS:

```sh
shasum -a 256 Triforge-<version>-osx-arm64.tar.gz
```

(for a setup, the portable zip or the `.apk`, put that file's name instead)

If they differ, the download is incomplete or is not the published file: delete it and download it again from the
releases page.

## Where your files are

Your profiles, saves, mods, settings and game data are two folders, `Profiles` and `LauncherData`:

| Triforge comes from | The two folders are in |
|---|---|
| The Windows setup | Triforge's own folder: `%LOCALAPPDATA%\Programs\Triforge`, or the one you chose |
| The Windows zip, the Linux archive | The `Triforge` folder you unpacked |
| The Linux Flatpak | `~/.var/app/io.github.lejiww.triforge/data/Triforge` |
| The Linux AppImage | `~/.local/share/Triforge` (on Batocera, `/userdata/system/.local/share/Triforge`) |
| The macOS application | `~/Library/Application Support/Triforge` |
| The Android app | The app itself; `Profiles` is in the Files app, under Triforge |

When Triforge is in a folder it may not write to, they are in your own files instead: `%LOCALAPPDATA%\Triforge` on
Windows (Triforge put in `Program Files`), `~/.local/share/Triforge` on Linux (in `/opt`).

The other pages of this guide call that place **the Triforge folder**. A profile's page opens the profile's folder in it:
**More**, then **Open the folder** (**Show in Finder** on macOS, **Show in Files** on Android).

| Folder | What it holds |
|---|---|
| `Profiles\` | Every profile: its mods, saves, settings and backups. |
| `LauncherData\` | The launcher's own files: the mod library, your ROMs and the game data made from them, the launcher's settings, the removed things. |

## Moving Triforge

The Windows zip and the Linux archive: close the launcher and the game, then move the whole `Triforge` folder. Your files
go with it.

From one computer to another, or from one kind of file to another: install Triforge there, close it, then copy
`Profiles` and `LauncherData` to their place on that computer.

## Updating to another version

**From the launcher** (since 1.0.1): when a new version is out, the launcher offers it at its start, then keeps an
**Update** button on Home and in Settings. It downloads the new version from this project's releases, checks that the file is
the right one and that it starts on your computer, puts it in place and opens again. If anything goes wrong, the version you
had stays as it was. On Android, your phone asks you before it installs; the first time, it may ask you to allow Triforge to
install apps, and Google Play Protect may offer to scan the app.

**The Flatpak**, since 1.0.7: your software center (Discover, GNOME Software…) brings each new version with those of your other
programs, or `flatpak update` in a terminal. A Flatpak older than 1.0.7 knows no place to look: install the file of a newer version
once, over the old one, and the next ones come by themselves. If your software center then says it does not trust where Triforge comes
from, uninstall Triforge, keep its data, and install the file again.

**By hand**: from 1.0.0, or when the launcher shows no **Update** button (Triforge is in a folder it cannot write to):

| Triforge comes from | To update |
|---|---|
| The Windows setup, the Flatpak, the Android app | Install the new version over the old one. |
| The macOS application, the Linux AppImage | Put the new one in place of the old one. |
| The Windows zip, the Linux archive | Unpack the new version elsewhere, then move `Profiles` and `LauncherData` into it. |

Your files are kept. A copy of `Profiles` and `LauncherData` before a change of version is still a good habit.

What Triforge does by itself after a change of version:

- Game data is made again from the ROM the launcher kept, when a version of Triforge makes it another way. You are
  not asked for your ROM again.
- A mod made for an older or a newer modding API does not load, and the game says which of the two it is (see
  [Troubleshooting](Troubleshooting#a-mod-does-not-load)).

## Removing Triforge

| System | How | Your files |
|---|---|---|
| Windows, with the setup | Uninstall Triforge in Windows' settings. | They stay in its folder: delete it too if you no longer want them. |
| Windows zip, Linux archive | Delete the `Triforge` folder. | They go with it. |
| Linux, Flatpak | Your software center, or `flatpak uninstall io.github.lejiww.triforge`. | They stay, unless you add `--delete-data` or tick that choice. |
| Linux, AppImage | Delete the file. | They stay: delete `~/.local/share/Triforge` too if you no longer want them. |
| macOS | Put the application in the Trash. | They stay: delete `~/Library/Application Support/Triforge` too if you no longer want them. |
| Android | Uninstall the app. | **They go with it**: copy them out first. |

Files you exported yourself (a shared profile, exported game files) stay where you saved them.
