using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;

namespace Triforge.Launcher.Model;

/// <summary>
/// The launcher's own settings (not the game's, which are each profile's): what it does while the game runs, the game
/// files' copies, the page it opens on, its animations, and its window's place. Kept in the game's
/// LauncherData\settings.json.
/// </summary>
public sealed class LauncherSettings
{
    /// <summary>While the game runs: "minimize" (and back when it closes), "stay", "close" (the launcher closes).</summary>
    public string WhilePlaying { get; set; } = "minimize";
    /// <summary>A copy of the profile's game files before each game.</summary>
    public bool CopyBeforeGame { get; set; } = true;
    /// <summary>How many copies a profile keeps (the oldest go).</summary>
    public int CopiesKept { get; set; } = 20;
    /// <summary>The page the launcher opens on: "home", "profile" (the profile chosen last), "profiles".</summary>
    public string StartPage { get; set; } = "home";
    /// <summary>No animation, no transition (comfort).</summary>
    public bool ReduceMotion { get; set; }
    /// <summary>The launcher's look: "night", "dark", "forest" (docs/dev/new-look.md), "classic", the one it had before, or "light"
    /// (docs/dev/light-look.md), the one that asks the least of a device. As it was chosen: <see cref="StyleNow"/> is the one shown.</summary>
    public string Style { get; set; } = "classic";
    /// <summary>The player chose <see cref="Style"/>, in the settings or at the question. Until then a weak device has the light look.</summary>
    public bool StyleChosen { get; set; }
    /// <summary>The look shown: the one chosen, or the light one on a weak device (<see cref="GameSystem.IsWeak"/>) where none was.</summary>
    internal string StyleNow => !StyleChosen && GameSystem.Current.IsWeak ? "light" : Style;
    /// <summary>The new look's backgrounds move (the cards', the home page's scene); null: they do but on a phone or a TV, until
    /// the page finds this device too slow for it (app.js: tooSlow).</summary>
    public bool? Moving { get; set; }
    /// <summary>What lives in the moving cards (ui/effects.js: stars, lightning, fireflies); off until the player wants it.</summary>
    public bool CardEffects { get; set; }
    /// <summary>The new look's letters: "triforge" (its own pixel capitals for the titles), "plain", "game" (those of the player's ROM, PlayerLetters).</summary>
    public string Letters { get; set; } = "triforge";

    /// <summary>The look answered to the first start's question, one of <see cref="Looks"/>: the launcher's then, and the game's menus' in the
    /// profiles whose options say nothing else (the game's --menu-style). Null: not answered yet.</summary>
    public string LookAnswered { get; set; }

    /// <summary>The version of Triforge the question was answered in: each one asks it again, once, at its first start.</summary>
    public string LookVersion { get; set; }

    /// <summary>The question on the look is still to be asked in this version: of a new player once the ROM is added, of the others at a start.</summary>
    internal bool AsksLook => (LookAnswered == null || LookVersion != News.OwnVersion) && LaunchArgs.Get("TF_SHOT") == null;

    /// <summary>Whether the backgrounds move, chosen or not.</summary>
    internal bool Moves => Moving ?? !OperatingSystem.IsAndroid();

    /// <summary>Whether the cards have their effects: only where the backgrounds move.</summary>
    internal bool Effects => CardEffects;

    /// <summary>The question's answer.</summary>
    internal void AnswerLook(string look, bool moving)
    {
        if (!Looks.Contains(look))
            throw new InvalidOperationException($"Unknown look: {look}");
        Style = LookAnswered = look;
        StyleChosen = true;
        LookVersion = News.OwnVersion;
        if (moving != Moves)
            Moving = moving;
        Save();
    }

    /// <summary>The game told of that answer, among its arguments (its own menus have no light look: Classic is the one that asks the least there).</summary>
    internal static void TellGame(List<string> args)
    {
        if (Current.LookAnswered is { } look)
            args.AddRange(new[] { "--menu-style", look == "light" ? "classic" : look, "--moving-menus", Current.Moves ? "on" : "off", "--menu-effects", Current.Effects ? "on" : "off" });
    }

    // The page's classes for them (ui/new.css); the game's letters are asked for by the page, once it is there.
    internal string Look => StyleNow is "classic" ? "" : StyleNow is "light" ? "light" : "new " + StyleNow + (Letters == "plain" ? " plain" : "") + (Moves ? " moves" : "") + (Effects ? " effects" : "");

    /// <summary>The language chosen ("es"), "en" for English; null: the system's when there is one (Languages).</summary>
    public string Language { get; set; }
    /// <summary>The time of the last crash report the player was told of (CrashReports).</summary>
    public DateTime CrashTold { get; set; }
    /// <summary>This computer among the player's, in the profiles they share (SharedProfile): drawn at random the first time.</summary>
    public string Computer { get; set; }

    /// <summary><see cref="Computer"/>, drawn if it is not yet.</summary>
    public static string ThisComputer()
    {
        if (string.IsNullOrEmpty(Current.Computer))
        {
            Current.Computer = Guid.NewGuid().ToString("N")[..12];
            Current.Save();
        }
        return Current.Computer;
    }
    /// <summary>The last new version of Triforge the player was asked about at a start (then only the quiet line on Home).</summary>
    public string UpdateTold { get; set; }
    /// <summary>What to go on with once Triforge is updated (the mod that needed it); null: nothing.</summary>
    public AfterUpdate Next { get; set; }

    /// <summary>A mod the player was installing when Triforge had to be updated first.</summary>
    public sealed class AfterUpdate
    {
        /// <summary>The version of Triforge it was asked with: gone on with by a newer one only.</summary>
        public string From { get; set; }
        public DateTime At { get; set; }
        /// <summary>The catalogue's mod and its version...</summary>
        public string Id { get; set; }
        public string Version { get; set; }
        /// <summary>...or the .tfmod the player gave, kept in LauncherData\waiting.</summary>
        public string File { get; set; }
    }

    /// <summary>The window's place and size when it last closed (null: centered, 1280 x 800).</summary>
    public WindowPlace Window { get; set; }

    public sealed class WindowPlace
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Width { get; set; }
        public int Height { get; set; }
        public bool Maximized { get; set; }
    }

    public static readonly string[] WhilePlayingChoices = { "minimize", "stay", "close" };
    public static readonly string[] Looks = { "night", "dark", "forest", "classic", "light" };
    public static readonly string[] StartPages = { "home", "profile", "profiles" };
    public static readonly int[] CopiesChoices = { 5, 10, 20, 50 };

    private static string PathOf => Path.Combine(ProfileStore.LauncherFolder, "settings.json");

    public static LauncherSettings Current { get; private set; } = Load();

    private static LauncherSettings Load()
    {
        try
        {
            if (File.Exists(PathOf))
                return Checked(JsonSerializer.Deserialize<LauncherSettings>(File.ReadAllText(PathOf), Profile.Json) ?? new LauncherSettings());
        }
        catch (JsonException) { }
        catch (IOException) { }
        return new LauncherSettings();
    }

    private static LauncherSettings Checked(LauncherSettings s)
    {
        if (!WhilePlayingChoices.Contains(s.WhilePlaying))
            s.WhilePlaying = "minimize";
        if (!StartPages.Contains(s.StartPage))
            s.StartPage = "home";
        if (!CopiesChoices.Contains(s.CopiesKept))
            s.CopiesKept = 20;
        if (!Looks.Contains(s.Style))
            s.Style = "classic";
        if (!Looks.Contains(s.LookAnswered))
            s.LookAnswered = null;
        s.StyleChosen |= s.LookAnswered != null || s.Style != "classic";   // (chosen before this was written down)
        return s;
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(ProfileStore.LauncherFolder);
            File.WriteAllText(PathOf, JsonSerializer.Serialize(Checked(this), Profile.Json));
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }
}
