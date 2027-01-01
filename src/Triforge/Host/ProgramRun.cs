using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// The program's arguments (Program.cs lists them): what the run plays, and the pieces of work done with no game
/// shown (a mod packed or checked, a profile's mods installed, its options read or stored). Used by the program and by
/// the Android app (src/Triforge.Android), whose launcher asks for the same work without starting a program.
/// </summary>
internal static class ProgramRun
{
    /// <summary>Reads what the run plays (the profile, the game's data, the mods being made); true for the debug profile.</summary>
    public static bool Read(string[] args)
    {
        bool debugProfile = false;
        for (int i = 0; i < args.Length; i++)
        {
            if (args[i] == "--debug")
                Engine.Settings.DebugMode.FromLaunch = true;
            else if (args[i] == "--debug-profile")
                debugProfile = true;
            else if (args[i] == "--launcher-after")
                LauncherGate.OpensAfter = true;
            else if (i + 1 >= args.Length)
                break;
            else if (args[i] == "--mods")
            {
                Modding.ModLoader.FolderOverride = Path.GetFullPath(args[++i]);
                debugProfile = true;   // a mod being made
            }
            else if (args[i] == "--profile")
                GameFolders.PlayProfile(args[++i]);
            else if (args[i] == "--language")
                Language.Speak(args[++i]);
            else if (args[i] == "--menu-style")   // (the launcher's question on the look: night, dark, forest or classic)
                Engine.Settings.DisplaySettings.MenuStyleAnswered = args[++i] switch
                {
                    "dark" => Engine.Settings.MenuStyle.DarkWorld, "forest" => Engine.Settings.MenuStyle.Forest,
                    "night" => Engine.Settings.MenuStyle.NightSky, _ => Engine.Settings.MenuStyle.Classic,
                };
            else if (args[i] == "--moving-menus")   // (on or off, as in the launcher)
                Engine.Settings.DisplaySettings.MovingMenusAnswered = args[++i] == "on";
            else if (args[i] == "--menu-effects")
                Engine.Settings.DisplaySettings.MenuEffectsAnswered = args[++i] == "on";
            else if (args[i] == "--shared-profile")
                SharedProfile.Player = args[++i];
            else if (Retro.RetroPlay.Argument(args[i], args[i + 1]))   // (RetroAchievements, chosen in the launcher)
                i++;
            else if (args[i] == "--assets")
                GameFolders.UseAssets(args[++i]);
            else if (args[i] == "--first-quest")
            {
                string romPath = args[++i];
                GameFolders.OwnSaves = RomData.NesRom.RemakeSaves;
                Engine.Settings.PicturePresets.NewPictures = true;
                MirrorWorld.Never = true;
                Rendering.World3D.Possible = false;   // (another land than the one the 3D view knows)
                Presentation.Settings.GameSettings.Without = new HashSet<string> { "MirroredLightWorld", "MirroredDarkWorld", "MirroredDungeons", "BirdOnSpectacleRock", "SeriesNames", "WonGame" };
                Modding.ModLoader.FirstQuest = new FirstQuest.WorldLifecycle(new FirstQuest.WorldSession(File.ReadAllBytes(romPath)));
            }
            else if (args[i] == "--build")
                Modding.ModLoader.BuildFirst = Path.GetFullPath(args[++i]);
            else if (args[i] == "--build-config")
                Modding.ModLoader.BuildConfiguration = args[++i];
        }
        return debugProfile;
    }

    /// <summary>The work asked with no game (its exit code), or null: the run plays.</summary>
    public static int? Work(string[] args)
    {
        if (Has(args, "--pack"))
        {
            ConsoleOutput.Attach();
            return Modding.ModPackages.PackCommand(args);
        }
        // --check-files DIR: warns about the original game's files in a mod's build (the mod template's build).
        if (Has(args, "--check-files"))
        {
            ConsoleOutput.Attach();
            return Modding.ModPackages.CheckFilesCommand(args);
        }
        // --texts-export FILE: every text of the game's own screens and where it shows, for their translation (tools/texts.py).
        if (Array.IndexOf(args, "--texts-export") is >= 0 and var texts && texts + 1 < args.Length)
        {
            var said = Presentation.Ui.EngineTexts.All.Select(t => (t.Original, t.Where)).Concat(Presentation.Ui.EngineTexts.OnOtherSystems)
                .Concat(Presentation.Settings.GameSettings.Groups.Select(g => (g, "the options: the header of a group")))
                .Concat(Engine.Achievements.GameAchievements.Make().SelectMany(a => new[] { (a.Name, "an achievement"), (a.Description, $"the achievement \"{a.Name}\"") }))
                .Concat(Zelda1.Zelda1Game.FeatTexts.SelectMany(a => new[] { (a.Name, "an achievement of The Legend of Zelda"), (a.Description, $"The Legend of Zelda: the achievement \"{a.Name}\"") }))
                .Concat(Zelda2.Zelda2Game.FeatTexts.SelectMany(a => new[] { (a.Name, "an achievement of Zelda II"), (a.Description, $"Zelda II: the achievement \"{a.Name}\"") }))
                .Concat(Engine.Achievements.GamePlaces.Names.Concat(Presentation.Hd.MapPlaceNames.Game.SelectMany(w => w.Select(n => n.Name))).Select(n => (n, "a place's name")))
                .Concat(ZeldaGame.CodeRevision.All.Select(r => (r.Label, "a version of the game")));
            File.WriteAllText(args[texts + 1], string.Concat(said.Select(t => t.Item1 + "\x1f" + t.Item2 + "\x1e")));
            return 0;
        }
        // --install-mods: the profile's .tfmod installed now (the launcher installing a mod into a profile).
        // --settings-export FILE / --settings-set TAB/key=choice...: the profile's options for the launcher (its
        // Settings page), read as JSON or stored (Presentation's SettingsExport, the options menu's own lines).
        bool install = Has(args, "--install-mods");
        int export = Array.IndexOf(args, "--settings-export"), set = Array.IndexOf(args, "--settings-set");
        if (!install && export < 0 && set < 0)
            return null;
        ConsoleOutput.Attach();
        if (!GameFolders.Chosen)
        {
            Console.Error.WriteLine("--profile <folder> is needed.");
            return 2;
        }
        if (install)
            return Modding.ModPackages.InstallCommand(GameFolders.Mods);
        // (an NES game's own lines, and its mod menu)
        Classic.ClassicEngine.UseSettings(Has(args, "--assets") ? Classic.ClassicStart.GameOf(GameFolders.AssetsFile) : null);
        if (export >= 0 && export + 1 < args.Length)
            Presentation.Settings.SettingsExport.Export(args[export + 1]);
        if (set >= 0)
        {
            var changes = new List<string>();
            for (int i = set + 1; i < args.Length && !args[i].StartsWith("--"); i++)
                changes.Add(args[i]);
            foreach (string problem in Presentation.Settings.SettingsExport.Set(changes))
                Console.Error.WriteLine(problem);
        }
        return 0;
    }

    private static bool Has(string[] args, string name) => Array.IndexOf(args, name) >= 0;
}
