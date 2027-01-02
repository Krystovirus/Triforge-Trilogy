using System;
using System.Linq;
using System.Threading;

namespace Triforge.Launcher.Model;

/// <summary>
/// A profile played at once, with no window of the launcher: --play=&lt;its name&gt; (from Steam, from a shortcut). The launcher
/// waits for the end of the game: whoever started it (Steam, an AppImage) counts the game's time with its own.
/// </summary>
public static class DirectStart
{
    /// <summary>What is asked for (LaunchArgs), or null.</summary>
    public static string Asked => LaunchArgs.Get("play") is { Length: > 0 } name ? name.Trim() : null;

    /// <summary>The profile called so: by its folder's name, which never changes, else by the name shown.</summary>
    public static Profile Find(string name) =>
        ProfileStore.All.FirstOrDefault(p => string.Equals(p.Id, name, StringComparison.OrdinalIgnoreCase))
        ?? ProfileStore.All.FirstOrDefault(p => string.Equals(p.Name, name, StringComparison.CurrentCultureIgnoreCase));

    /// <summary>Plays it to its end; null when it cannot be: the window opens as usual, and tells <paramref name="problem"/>.</summary>
    public static int? Play(string name, out string problem)
    {
        var p = Find(name);
        if (p == null)
        {
            problem = string.Format(Language.Say("There is no profile called “{0}”."), name);
            return null;
        }
        ProfileStore.Select(p);
        // (what the player has to answer first is asked in the window)
        if (ProfileStore.IsShared && SharedProfile.Look(p.Folder, LauncherSettings.ThisComputer()).What is var trouble and not SharedProfile.Trouble.None)
        {
            problem = trouble == SharedProfile.Trouble.Open
                ? Language.Say("This profile is still open on another computer. Close the game there first.")
                : Language.Say("Your last game on another computer has not come here yet. Wait for your cloud drive to finish.");
            return null;
        }
        if (p.NotLoading.FirstOrDefault(m => !p.PlaysWithout(m)) is { } left)
        {
            problem = string.Format(Language.Say("{0} will not load with this version of Triforge. Press Play to choose what to do."), left.Name);
            return null;
        }
        var started = DateTime.UtcNow;
        GameSystem.ListensToGame = true;
        if (GameInstall.Play(p, out problem) is not { } game)
            return null;
        using var over = new ManualResetEventSlim();
        game.WhenOver(over.Set);
        over.Wait();
        CrashReports.GameOver(p, started, game.ExitCode, game.LastWords);
        ProfileStore.TellOthers(p);
        return game.ExitCode ?? 0;
    }

    /// <summary>What a program that starts others (Steam) is given for that profile: which program, null when it is already among its games, and its arguments.</summary>
    public static (string Program, string Arguments) For(Profile p) =>
        (GameSystem.Current.Name == "flatpak" ? null : LaunchArgs.Get("APPIMAGE") is { Length: > 0 } image ? image : Environment.ProcessPath, "--play=" + p.Id);
}
