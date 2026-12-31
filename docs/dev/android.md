# Triforge on Android

`src/Triforge.Android` is one app holding the launcher and the game. It is not in `Triforge.sln`: it needs .NET's Android
workload (`dotnet workload install android`, .NET 11) and the Android SDK.

```sh
dotnet build src/Triforge.Android "-p:AndroidSdkDirectory=C:\Program Files (x86)\Android\android-sdk"
adb install -r src/Triforge.Android/bin/Debug/net11.0-android/io.github.lejiww.triforge-Signed.apk
```

The release's apk is made by `tools/package-release.sh` (`<version> android` for it alone).

## How it is made

- **The same sources.** The game is `src/Triforge`'s files, compiled again for MonoGame's Android library (its program,
  `Program.cs`, left out), over the same libraries as on a computer. The launcher is `src/Triforge.Launcher`'s model,
  bridge and page (`LauncherCore/`, a library apart), without its Photino window. The app's assembly is named
  `Triforge`: the libraries open their internals to that name.
- **Two processes.** `LauncherActivity` (the page in the system's web view) and `GameActivity` (process `:game`), which
  ends with the game: every game starts afresh, as the program does on a computer.
- **What depends on the system** goes through two types of the launcher: `GameSystem` (starting the game, running its
  work without a window, opening a folder or an address) and `ILauncherWindow` (messages, file dialogs). The app gives
  its own of each. A phone's file chooser gives a document, not a file: it is copied to the app's cache first, and
  a file to save is written there, then to the document (`Saved`).
- **The program's work without a window** (`--settings-export`, `--settings-set`, `--install-mods`) is
  `Triforge.Host.ProgramRun`, called in the launcher's process.
- **The files.** The app's own folder is `AppContext.BaseDirectory`: `Profiles/`, `LauncherData/` are there. What the
  game opens as files (`Content/Map`, `Content/Sounds`, the licenses...) is copied there from the apk at the first start
  of each installed version (`TriforgeApp.PutFiles`). An error that stops the app is written in its `crash.log`.
- **The shaders** are MonoGame's for OpenGL, corrected as they are read (`EsContent`): highest precision, and OpenGL
  ES's name for the extension of `tex2Dgrad`. A shader OpenGL ES refuses stops the picture: after changing a `.fx`,
  look at its effect in the emulator.
- **Touch**: `Triforge.Presentation.Input.TouchPad`, a SNES controller drawn over the game, gone while a real one is
  connected. The player's choices (`EngineSettings.Touch`: when it shows, opacity, size, places, cross or round stick, cross under the thumb,
  vibration, fast-forward) are the TOUCH tab of the options, on Android only (`GameSettings.kOnlyOnTouch`; what means
  nothing there is in `kNotOnTouch`). The places are moved in `TouchLayoutScreen`, where a button tapped gets something else to do and
  others are added (`TouchActions`: the controller's buttons, the shortcuts, the mods' controls by `ExtraControl.Key`; `Touch.Changed`,
  `Touch.Added`). What is not a button of the game has a bit past its twelve, which only `TouchPad.Holds` reads.
- **Held upright** (`Upright`): the picture along the top, the pad along the foot, the panel between them. `GameActivity`
  asks the system for the orientation the player chose (`Display.ScreensChosen`); the picture takes its new shape when
  the window did (`Display.Turned`).
- **The panel** (`Host/SidePanel`, drawn by `Host/Panel`): the hearts, the counters, the items, the map, drawn into a picture
  of its own fifteen times a second. It only reads the game, but for an item touched. The items (`PanelItems`) are in a
  grid of as large cells as the page allows, each bottle and each mod's item in its own, on several pages when they would get smaller than a finger (`kFinger`); the Real world map and the Parchment are the game's map
  shader with a view of its own (`ShaderPipeline.PanelMap`), the other two the game's flat picture. A dungeon's
  floors are drawn from the tiles of the game's own dungeon map (`Messaging.DungeonFloorTiles`). While it shows, the game's HUD is
  left out of the picture (`IHostServices.HudAway`), its tilemap put back after each frame, and with it what is drawn on its
  pieces (a mod's item on Y, the hearts past twenty); what a mod draws elsewhere on the HUD stays in the picture.
- **The panel's map** has three buttons at its right (`PanelPainter.Zooms`): nearer, further, the whole world. The step is kept
  in `Display.PanelMapZoom`, and the map glides to it (`PanelPainter.Glide`, drawn at each picture meanwhile). A dungeon's page has none.
- **A menu on the panel** (`Host/Panel/PanelMenus`, `UiScreens.Beside`): its third page is the game's Start menu (`StartMenuPage`,
  the first in the list, shown until the player chooses another), the achievements, or a mod's screen from `ModContext.AddMenu`, HD or
  described, made as the options make it and not changed for it. It lives beside the game, not over it: it is
  updated after the game's frames, gets the finger and no key of its own, and a screen it opens stays there unless it needs the
  keyboard. As such a screen expects a game that is paused, an HD one is made anew when Link has a new item or opened something, but
  not within 20 seconds of a touch on it. Where the page would be too low for it (`PanelMenus.Fits`: a phone held upright, or a 4:3 screen for a mod's), it takes the
  place of the hearts and the counters, and those are drawn over the game again (`PanelPainter.HasStatus`).
- **The surface kept** (`KeptSurface`): MonoGame makes its surface again at each turn of the phone, and draws on nothing for good when
  the system refuses it once. A few times a second the game's activity looks whether there is one, of its view's size, and asks for it again.
- **A second screen** (`SecondDisplay`): a `Presentation` that never takes the keys, holding a surface. The game's thread draws the
  panel's picture there with the game's own GL context, made current on that surface for the time of one quad. A built-in screen is told
  from a television by Android itself from 16's second release on (`DISPLAY_CATEGORY_BUILT_IN_DISPLAYS`), before it by the screen's name,
  the same as the first screen's in the system's language, or by the consoles' names (`SecondDisplay.BuiltIn`, `HasTwo`). The biggest of the
  device's own screens is the main one: Triforge opened on the other opens again on it (`SecondDisplay.MainElsewhere`,
  `LauncherActivity.ToMainScreen`), and the game follows. The screens the system opens to the apps (`FLAG_PRESENTATION`) are taken first; with the option on
  *Always* the others are tried too, and one that refuses is left for the next (`WhyNot`).
- **The screens the other way round** (`Display.SwapScreens`): nothing moves from one screen to the other but the pictures. The whole picture of the game is drawn aside
  (`WindowPicture.Elsewhere`) and shown on the second screen, as large as it can be (`SecondScreen.Place`); the window shows the panel
  (`WindowPicture.Instead`). The fingers follow: the window's are the panel's (`TouchPad.OnWindow`), the second screen's are the game's (`SecondScreen.AsTouches`).
  Only while there is a controller, and the second screen: else the game is in its window at once (`SidePanel.Swap`). On this PC, with `--TF_SECONDSCREEN` and
  `--TF_GLYPHS=xbox`: `shot_N.png` is the game, `window_N.png` what the window shows. In the emulator: `settings put global overlay_display_devices 1920x1080/240`
  is a second screen, `input -d 2 tap X Y` touches it, and a file of `uinput` a controller.
- **What the game says of the second screen** (`Triforge.Host.SecondScreen`): what happens to it (a screen found, lost or refused, its
  size, the buttons gone to another window, an error of its picture) goes in the log as `[SCREEN]` lines; a bug report has a "Second screen" part
  (`Report`): every screen of the device and what is done with it, the time a picture takes there, the touches felt, the last notes.
- **The screens under a finger**: the engine's own (`UiScreen.TouchSized`) are drawn bigger, with no pad, and a Back button
  (`TouchBack`); a tap is a click, a drag scrolls. A mod's own screen (`ModHdScreen`) is drawn the same way when it says
  `MadeForTouch`; else it was made for keys and a pointer: it is drawn between two columns of buttons
  (`TouchPad.Column`), or above the pad on a phone held upright, where the pad stays as it is in the game (`TouchPad.Room`: the
  part of the window the screen has), and a tap or a drag in it is a click or the wheel. With `KeepsGameButtons`, and for the
  retro screens, the pad stays over them as it is over the game.
- **A phone on this PC**: `--TF_TOUCH=DENSITY` draws and reads the touch screen as on a phone of that density (a phone of
  2772x1272 at half its size: `1.9375` in a window of 1386x636), `--TF_FINGER="FRAME:X,Y;FROM-TO:X,Y>X2,Y2"` touches it, and
  `--TF_GLYPHS=xbox` with them is a phone with a controller connected. A window higher than wide is a phone held upright.
  `--TF_SECONDSCREEN=1240x1080` with a `TF_SHOT` run saves what a second screen of that size shows beside each picture;
  `"1240x1080;1290:260,655"` taps it there at that frame, `1290:260,655>260,300` drags, `1290:600,655*200>500,0` pinches, `1290:600,655*200>200,-300` sweeps two fingers up.
  Two fingers (`Input/Gestures.cs`) mean the same on every map: a pinch, or a floor up or down. A screen has them in `UiInput`
  (`Pinch`, `FloorSwipe`), the panel in `SidePanel.Finger`; two `TF_FINGER`s in the same frames try them.
- **The launcher's page on a phone**: `ui/phone.js` (its pages) and `ui/phone.css` (`html.android`), put in the page by
  `Assets.Page(phone: true)` and in no other system's. The state, the words and what the buttons do stay `app.js`'s. One
  column, nothing scrolls sideways: the four pages in a bar at the foot (at the left when the screen is wider than high), a
  page opened from another has its way back at the top (`phOpen`, `phBack`: the phone's Back too), a choice comes up from the
  bottom (`phSheet`). The app gives the page the system bar's height (`--sb`).
- **The profiles in a folder all the apps see** (`SharedStorage`): the launcher's own setting (`ProfileStore.Use`), on a real path. The system gives it with the access to
  all files, asked when the player chooses such a folder and never before (`profiles.may`, `profiles.allow`; a question before Android 11). Taken back: the folder is said missing, and
  *Try again* asks once more. Inside Documents, Download and the like, a `Triforge` folder (`GameSystem.IsForAll`).
- **The files, for the player**: `FilesProvider` shows the profiles, and nothing else, in the phone's Files app. `zelda_debug.log`, which is not in them, is saved by a line of the launcher's settings (`log.save`).
- **Files from the other apps**: `OpenActivity` ("Open with", "Share"; content addresses only) copies them in the app's cache and
  leaves them to the launcher, brought in front as the icon does it: a game being played stays on top and takes them itself
  (docs/dev/launcher.md, "Files opened with Triforge"). In the game, `Game.Ui.Files` shows the phone's own screens
  (`GameActivity.Files`).
- **A TV** (`TriforgeApp.IsTv`: no touch screen, or the system's TV feature): its remote's arrows, OK and Back come as a keyboard's; Rewind, Fast-forward and Menu
  are taken in `GameActivity.DispatchKeyEvent` (`Presentation.Input.TvRemote`: the options' tabs, the pause menu). No buttons are drawn over the game there, unless the
  player asks for them. The launcher's page takes the focus and chooses Play. `Resources/drawable-xhdpi/banner.png` is its picture among the TV's apps.
  To try it: `--TF_TVREMOTE` with `--TF_TOUCH=2` on this PC, or in the launcher's `args` in the emulator.
- **A file asked for on a TV** (`Shell/SentFiles`, called by `LauncherActivity.OpenFiles`: every choice of a file goes through it): sent by the network, many
  TVs having no screen of files a remote can use. The launcher listens on port 8080 (or one of the next nine) while the question is shown, no longer, and gives one page
  (`ui/send.html`) that posts the file with the four digits the TV shows, in a header no other site can set; twenty wrong codes and nothing is taken any more. The file is kept
  under a name made safe, then read as any chosen file. The address is drawn by `Shell/QrCode` (one size of code, 42 characters). The self test plays all of it on
  `127.0.0.1` (`SelfTestSend`). In the emulator: `adb forward tcp:18080 tcp:8080`, then `http://127.0.0.1:18080/`.
- **Several players on the same network** (`src/Triforge/Host/Lan`): `AwakeWifi` holds two locks while a game is open, joined or looked for: without the first one Android drops what is
  sent to every device of the network, and the second one keeps the Wi-Fi from napping between two frames. They go with the last use (`LanLink.Used`).
- **`targetSdkVersion` stays at 36** (`AndroidManifest.xml`), whatever the workload's own number: from 37 on (Android 17), an app reaches the local network only after a question to the player
  (`ACCESS_LOCAL_NETWORK`). To raise it: that question first, or neither the shared games nor the file sent to a TV work any more.
- **Little memory** (`DeviceInfo.HasLittleMemory`: 3 GB or less; `--TF_SMALLMEMORY` says so for a trial): the launcher's web view is destroyed while the game is over it
  (`LauncherActivity.OnStop`, some 290 MB) and its page made anew after; the drawn world map is half as fine; the speed test leaves the heavy sets out.
- **The icon**: `python tools/scripts/make_android_icon.py` (an adaptive icon: background, foreground, monochrome).
- **Leaving**: a game has no window to close there. `TriforgeEngine.Ended` closes the screen once everything is saved.
- Not there: the GD Editor, the server, the dev panel, the filmed title screens and the options' live pictures (both
  made by a second game run hidden).

## The 32-bit app

`Triforge-<version>-firetv-32bit.apk`, for a system that is 32-bit only (a Fire TV Cube, HIGHFLIII's, GitHub #88), beside the usual one and never in its place:

- .NET's usual runtime (CoreCLR) does not exist for `android-arm`: this one app is on Mono, which .NET 11 refuses there unless
  `_DisableCheckForUnsupportedMonoMobileRuntime` is set, a private property of the SDK. All of it is in `src/Directory.Build.props`, for that runtime
  identifier alone: the usual app does not change. The day the SDK drops it, this file stops, and the release says so.
- Without ahead-of-time code (Mono wants the libraries trimmed for it, which the mods forbid): the first seconds are slow, and the game after them. On a Fire TV Cube
  HIGHFLIII measured 38 to 50 pictures a second with the Fast graphics; the rest is too heavy.
- Its own file at each update: `AndroidGameSystem.UpdateFile` (the app put on a 64-bit device by mistake brings the usual one).
- `package-release.sh ... android` makes the two, signed with the same key. Said everywhere the file is named: for a Fire TV Cube and the like, on trial, not for phones.
- To try it here: an emulator of Android 11 for x86 with the Google APIs, which reads 32-bit ARM programs.

## Trying it

The emulator without a window, on the computer's graphics card (the software renderer is far too slow for the HD effects):

```sh
emulator -avd NAME -no-window -no-audio -gpu host
adb exec-out screencap -p > screen.png
```

A phone's shape is given to it with `adb shell wm size 1272x2772` and `wm density 620` (`reset` puts them back).

**A trial version for a few players** (a console nobody has here): `bash tools/package-release.sh 1.0.6-trial1 android` makes 1.0.6 marked
"trial 1" in the launcher, on the title and on the second screen (`Host/TrialStamp`, `News.Trial`). Its version code is over 1.0.6's and under
1.0.7's: it installs over the player's Triforge, keeps all that is his, is not offered 1.0.6 again and gets 1.0.7 as everybody. It is given in private: a private
repository, the players invited one by one, with what to try and how to send the report.

With the published app already there, build another beside it: `-p:ApplicationId=io.github.lejiww.triforge.trial` (and another
`FilesProvider.Authority` for that build); `-read-only` on the emulator's command line leaves it as it was.

A debug build may be looked into: `adb shell run-as io.github.lejiww.triforge ls files`, and its launcher takes the
launch arguments of the tests from its intent (`args`), and those of a game to start at once (`game`): a profile put in
`files/Profiles` with the Probe mod plays as `play.sh` does here, `am start -S -n .../...LauncherActivity --esa game
"--profile,<folder>,--assets,<data>,--TF_NOAUDIO=1,--PROBE=..."` (a comma inside a value: `\,`; the whole quoted for the phone's shell).
