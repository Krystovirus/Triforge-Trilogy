using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

namespace Triforge.Launcher.Model;

/// <summary>A game the launcher started: running or over.</summary>
public interface IGameRun
{
    bool HasExited { get; }

    /// <summary>Once it is over, what it ended with; null: not known on this system.</summary>
    int? ExitCode => null;

    /// <summary>Calls that once the game is over (at once when it is already).</summary>
    void WhenOver(Action then);
    /// <summary>What the program said last of an error it could not survive (.NET's own words: a method that called itself without end...); null: nothing.</summary>
    string LastWords => null;

    /// <summary>Its window in front, where the system lets a program do that.</summary>
    void Show() { }
}

/// <summary>
/// What the launcher asks of the system it runs on: the game's program (started to play, or with no window for a piece
/// of work: --settings-export, --install-mods...), and the system's own programs (a folder, a web page, a text shown).
/// This one is the computers' (Windows, macOS, Linux): the game is a program beside the launcher. Another system's
/// launcher (src/Triforge.Android) gives its own at its start.
/// </summary>
public class GameSystem
{
    public static GameSystem Current { get; set; } = new();

    /// <summary>The system's name for the page, whose words follow it: windows, macos, linux, flatpak (or another launcher's: android).</summary>
    /// <summary>A TV, or a box beside one: used with a remote, no finger nor mouse.</summary>
    public virtual bool IsTv => false;

    public virtual string Name => OperatingSystem.IsWindows() ? "windows" : OperatingSystem.IsMacOS() ? "macos" : File.Exists("/.flatpak-info") ? "flatpak" : "linux";

    /// <summary>
    /// A Steam Deck, or another machine on SteamOS: with the launcher's window still there, even hidden, the controller can stay the
    /// desktop's (its buttons typing Escape and Enter) while the game is played.
    /// </summary>
    public virtual bool IsSteamDeck => LaunchArgs.Get("TF_DECK") != null || OperatingSystem.IsLinux()
        && OnSteamOS(TextOf(File.Exists("/.flatpak-info") ? "/run/host/os-release" : "/etc/os-release"), Machine);

    /// <summary>A Steam Deck itself, with its own controller: not another machine on SteamOS.</summary>
    public bool HasDeckController => LaunchArgs.Get("TF_DECK") != null || OperatingSystem.IsLinux() && IsDeck(Machine);

    /// <summary>
    /// A device the launcher starts light on, until the player chooses a look: a phone, a tablet or a TV, a handheld computer, or a
    /// computer with few processors or little memory. (--TF_WEAK=1 or 0, for the tests.)
    /// </summary>
    public bool IsWeak => s_weak ??= LaunchArgs.Get("TF_WEAK") is { } told ? told != "0"
        : Name == "android" || IsTv || HasDeckController || IsHandheld(OperatingSystem.IsWindows() ? WindowsMachine() : Machine)
          || TooSmall(Environment.ProcessorCount, GC.GetGCMemoryInfo().TotalAvailableMemoryBytes);
    private static bool? s_weak;

    /// <summary>4 processors or fewer, or 4 GB of memory or less (a little of it is never counted, a little more than that is allowed for).</summary>
    internal static bool TooSmall(int processors, long memory) => processors <= 4 || memory is > 0 and < 4_500_000_000;

    /// <summary>A handheld computer, by the name its maker gave it.</summary>
    internal static bool IsHandheld(string machine) =>
        new[] { "ROG Ally", "Legion Go", "83E1", "83L3", "83N0", "83N6", "83Q2", "83Q3", "Claw 7", "Claw 8", "Claw A", "AYANEO", "AYA NEO", "ONEXPLAYER", "G1618", "G1617", "G1619", "Loki", "MiniBook" }
            .Any(n => machine.Contains(n, StringComparison.OrdinalIgnoreCase));

    [System.Runtime.Versioning.SupportedOSPlatform("windows")]
    private static string WindowsMachine()
    {
        try
        {
            using var k = Microsoft.Win32.Registry.LocalMachine.OpenSubKey(@"HARDWARE\DESCRIPTION\System\BIOS");
            return $"{k?.GetValue("SystemManufacturer")} {k?.GetValue("SystemProductName")}";
        }
        catch (Exception e) when (e is UnauthorizedAccessException or System.Security.SecurityException or IOException) { return ""; }
    }

    private static string Machine => TextOf("/sys/devices/virtual/dmi/id/product_name");
    private static bool IsDeck(string machine) => machine.Trim() is "Jupiter" or "Galileo";

    /// <summary>What a system says of itself (its os-release file) and of its machine is SteamOS's, or a Steam Deck's with another Linux.</summary>
    internal static bool OnSteamOS(string osRelease, string machine) =>
        osRelease.Split('\n').Any(l => l.Trim().Replace("\"", "") == "ID=steamos") || IsDeck(machine);

    private static string TextOf(string file)
    {
        try { return File.ReadAllText(file); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { return ""; }
    }

    /// <summary>The game is in that folder.</summary>
    public virtual bool HasGame(string folder) => File.Exists(Path.Combine(folder, GameInstall.ExeName));

    /// <summary>The game's modding API version, or null when it is not known.</summary>
    public virtual Version ApiVersion(string folder)
    {
        string dll = Path.Combine(folder, "Triforge.Api.dll");
        return File.Exists(dll) ? System.Reflection.AssemblyName.GetAssemblyName(dll).Version : null;
    }

    /// <summary>
    /// The game does a piece of work with no window: its exit code and what it wrote; null when it did not end within
    /// <paramref name="milliseconds"/> (it was stopped).
    /// </summary>
    public virtual (int Exit, string Output, string Errors)? Run(IReadOnlyList<string> args, int milliseconds)
    {
        var psi = Program(args);
        psi.CreateNoWindow = psi.RedirectStandardOutput = psi.RedirectStandardError = true;
        using var game = Process.Start(psi) ?? throw new InvalidOperationException("The game could not start.");
        // (both read at once: one left unread would fill and hold the game)
        Task<string> errors = game.StandardError.ReadToEndAsync(), output = game.StandardOutput.ReadToEndAsync();
        if (!game.WaitForExit(milliseconds))
        {
            try { game.Kill(true); } catch (InvalidOperationException) { }
            return null;
        }
        game.WaitForExit();
        return (game.ExitCode, output.Result, errors.Result);
    }

    /// <summary>The game started to play.</summary>
    public virtual IGameRun Play(IReadOnlyList<string> args)
    {
        var psi = Program(args);
        psi.RedirectStandardError = ListensToGame;
        return new ProcessRun(Process.Start(psi), ListensToGame);
    }

    /// <summary>The launcher stays while the game runs: it hears what the game says of a fatal error. (Once it is gone nobody would listen.)</summary>
    public static bool ListensToGame { get; set; }

    /// <summary>The title screen of a new game data can be filmed (the game run hidden: GameInstall.FilmTitle).</summary>
    public virtual bool FilmsTitles => true;

    /// <summary>The end of the name of the release's file that brings this copy up to date; null: it cannot update itself (ProgramUpdate).</summary>
    public virtual string UpdateFile => ProgramUpdate.FileForThisCopy;

    /// <summary>A newer version's file, downloaded and checked, put in place. True: it starts, this launcher closes.</summary>
    public virtual bool InstallUpdate(string file, string version) => ProgramUpdate.Install(file, version);

    /// <summary>The player's own folders may be read and written: a phone gives an app its own only, until the player allows it the others.</summary>
    public virtual bool MayUseFolders => true;

    /// <summary>Asks the player for them, in the system's own way, and waits: allowed or not.</summary>
    public virtual bool AskForFolders() => true;

    /// <summary>One of the system's own folders (a phone's Documents, Download...), for all the apps: the profiles go in one of theirs inside, empty or not.</summary>
    public virtual bool IsForAll(string folder) => false;

    /// <summary>A folder shown in the system's file manager.</summary>
    public virtual void OpenFolder(string folder)
    {
        var psi = OperatingSystem.IsWindows() ? new ProcessStartInfo("explorer.exe", $"\"{folder}\"")
            : OperatingSystem.IsMacOS() ? new ProcessStartInfo("open", $"\"{folder}\"")
            : new ProcessStartInfo("xdg-open", $"\"{folder}\"");
        psi.UseShellExecute = false;
        try { Process.Start(psi); }
        catch (Exception) { }
    }

    /// <summary>A web address opened in the system's browser.</summary>
    public virtual void OpenWeb(string address) => Process.Start(new ProcessStartInfo(address) { UseShellExecute = true });

    private static ProcessStartInfo Program(IReadOnlyList<string> args)
    {
        var psi = new ProcessStartInfo(Path.Combine(GameInstall.Folder, GameInstall.ExeName)) { WorkingDirectory = GameInstall.Folder, UseShellExecute = false };
        foreach (string a in args)
            psi.ArgumentList.Add(a);
        return psi;
    }

    private sealed class ProcessRun : IGameRun
    {
        private const int Kept = 120;   // lines: the first ones (what went wrong, where), then the last
        private readonly Process process;
        private readonly List<string> _said = new();
        private readonly System.Threading.ManualResetEventSlim _silent = new(true);

        public ProcessRun(Process process, bool listens)
        {
            this.process = process;
            if (!listens)
                return;
            _silent.Reset();
            process.ErrorDataReceived += (_, e) =>
            {
                if (e.Data == null) _silent.Set();   // (the program is gone, all of it was heard)
                if (string.IsNullOrWhiteSpace(e.Data)) return;
                lock (_said)
                {
                    _said.Add(e.Data.Length > 400 ? e.Data[..400] : e.Data);
                    if (_said.Count > Kept) _said.RemoveAt(Kept / 2);
                }
            };
            process.BeginErrorReadLine();
        }

        // (its last words may come a moment after its end)
        public string LastWords { get { _silent.Wait(2000); lock (_said) return _said.Count == 0 ? null : string.Join(Environment.NewLine, _said); } }

        public bool HasExited => process.HasExited;

        public int? ExitCode
        {
            get { try { return process.HasExited ? process.ExitCode : null; } catch (InvalidOperationException) { return null; } }
        }

        public void WhenOver(Action then)
        {
            process.Exited += (_, _) => then();
            process.EnableRaisingEvents = true;   // (after: a game over already is told at once)
        }

        public void Show()
        {
            if (OperatingSystem.IsWindows())
                WindowsFront.Show(process);
        }
    }
}
