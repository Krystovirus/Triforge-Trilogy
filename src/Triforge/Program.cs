using Triforge;
using Triforge.Host;

// --mods <folder>: the mods loaded from that folder only (a mod being made, run from its project: the mod template's
// Play); --build <solution or project>: built first (dotnet build; --build-config <Debug or Release>: in that
// configuration); --debug: the debug mode (the mod makers' tools); --panel: the dev panel opened beside the game
// (DevPanel\Triforge.DevPanel.exe), --panel-pipe NAME: linked to the panel listening there (it started this game).
// The game plays a profile (GameFolders: its saves\, Mods\ and settings.json): --profile <folder> (the launcher's);
// --assets <file>: the game's data to read (the launcher's, made from the profile's ROM; else Assets\zelda3_assets.dat);
// --debug-profile, or --mods: the debug profile (Profiles\Debug; a mod maker's run, from Visual Studio). With neither,
// it does not play: it opens the launcher (LauncherGate).
// --launcher-after: the launcher, closed for the game, opened again once it is over (LauncherGate).
// --language <file>: the menus in that language (Languages\es.po...: Language). --texts-export FILE: their texts, for the translators.
// --shared-profile <computer>: the profile is in a folder shared between computers, that one plays it (SharedProfile).
// --settings-export / --settings-set: no game; the profile's options read or stored (the launcher's Settings page).
// --pack BUILD: no game; makes a mod's .tfmod from its build (the mod template's Publish; ModPackages.PackCommand).
SystemCulture.Settle(LaunchArgs.Get("TF_CULTURE"));   // (before anything is written or read)
Triforge.Presentation.Input.SdlLibrary.KnownTo(typeof(TriforgeEngine).Assembly);
// A run nobody sees (a preview's scene, the launcher's title clip): on Windows made again on a hidden desktop.
if (Triforge.Host.HiddenRun.Relay(args) is int hiddenExit)
    System.Environment.Exit(hiddenExit);
if (Triforge.Host.HiddenRun.Active)
    Triforge.Diagnostics.GameLog.FileName = "zelda_debug_hidden.log";   // (the game's own log stays the game's: the launcher reads it after a crash)
bool debugProfile = ProgramRun.Read(args);
if (ProgramRun.Work(args) is int workExit)
    System.Environment.Exit(workExit);

CrashReport.Watch();   // an error that ends the game leaves its report in the profile

if (!Triforge.ZeldaGame.GameFolders.Chosen)
{
    if (!debugProfile)
    {
        LauncherGate.Show();
        return;
    }
    Triforge.ZeldaGame.GameFolders.PlayDebugProfile();
}

if (!LauncherGate.GameDataThere(debugProfile))
{
    LauncherGate.After();
    return;
}

// (a run making a preview's scene, started by the game itself, plays beside it: --TF_PREVIEWSCENE)
using var instance = SceneMaker.Active ? null : SingleInstance.TryAcquire();
if (instance == null && !SceneMaker.Active)
{
    LauncherGate.After();
    return;
}

// --TF_3D=1: the world in three dimensions, a trial (docs/dev/3d-view.md). Without it its library is not even loaded.
if (LaunchArgs.Get("TF_3D") == "1")
    Triforge.Presentation.WorldView.Make = (gd, content) => new Triforge.View3D.Scene3D(gd, content);

Triforge.Host.DevTools.DevPanelLink.Start(args);

// (a profile whose ROM is an NES game's: that game's engine)
using (Microsoft.Xna.Framework.Game engine = Triforge.Host.Classic.ClassicStart.Is(Triforge.ZeldaGame.GameFolders.AssetsFile) ? new Triforge.Host.Classic.ClassicEngine() : new TriforgeEngine())
    engine.Run();
if (SharedProfile.Player is { } computer)
    SharedProfile.Ends(Triforge.ZeldaGame.GameFolders.Profile, computer);
LauncherGate.After();
