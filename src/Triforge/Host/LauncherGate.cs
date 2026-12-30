using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace Triforge.Host;

/// <summary>
/// The game started with no profile (not by the launcher, not as a mod maker's run): it does not play, it opens the
/// launcher, where the profile is chosen (the one already open comes forward). What cannot go on is said in a message of
/// the system (SDL's, the library MonoGame runs on: Windows, macOS, Linux).
/// </summary>
internal static class LauncherGate
{
    private const uint kInformation = 0x40;

    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int ShowMessageBox(uint flags, IntPtr title, IntPtr message, IntPtr window);

    /// <summary>The launcher's program beside the game (Launcher\), or null.</summary>
    public static string LauncherPath
    {
        get
        {
            string p = Path.Combine(AppContext.BaseDirectory, "Launcher", OperatingSystem.IsWindows() ? "TriforgeLauncher.exe" : "TriforgeLauncher");
            return File.Exists(p) ? p : null;
        }
    }

    public static void Show()
    {
        if (LauncherPath is not { } launcher)
            Say("Triforge starts from its launcher, and the launcher is missing: install Triforge again.");
        else if (HiddenRun.Active)   // (a run nobody sees opens nothing)
            Console.Error.WriteLine("Triforge starts from its launcher.");
        else if (!BroughtForward(launcher) && Open(launcher) is { } why)
            Say("Triforge's launcher could not start: " + why);
    }

    // This folder's launcher, already open (Windows: it lets the program the player just started put it in front).
    private static bool BroughtForward(string launcher)
    {
        if (!OperatingSystem.IsWindows())
            return false;
        foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(launcher)))
            using (p)
                try
                {
                    if (p.MainWindowHandle != IntPtr.Zero && string.Equals(p.MainModule?.FileName, launcher, StringComparison.OrdinalIgnoreCase))
                    {
                        SingleInstance.Forward(p.MainWindowHandle);
                        return true;
                    }
                }
                catch (Exception ex) when (ex is System.ComponentModel.Win32Exception or InvalidOperationException) { }   // (over, or not ours to look at)
        return false;
    }

    /// <summary>Whether the launcher of this player's folder is open (it holds LauncherData\launcher.lock: its OpenedFiles).</summary>
    public static bool IsOpen
    {
        get
        {
            string file = Path.Combine(ZeldaGame.GameFolders.DataOf(AppContext.BaseDirectory), "LauncherData", "launcher.lock");
            if (!File.Exists(file))
                return false;
            try
            {
                using (new FileStream(file, FileMode.Open, FileAccess.ReadWrite, FileShare.None)) { }
                return false;
            }
            catch (IOException) { return true; }
            catch (UnauthorizedAccessException) { return false; }
        }
    }

    /// <summary>The launcher closed for the game (a Steam Deck: its Bridge.Play) and is opened again by it (--launcher-after).</summary>
    public static bool OpensAfter { get; set; }

    /// <summary>The game is over, whatever ended it: the launcher again, when it is for the game to open it.</summary>
    public static void After()
    {
        if (OpensAfter && LauncherPath is { } launcher)
            Open(launcher);
        OpensAfter = false;
    }

    // Why it could not start, null: it did.
    private static string Open(string launcher)
    {
        var start = new ProcessStartInfo(launcher) { UseShellExecute = false, WorkingDirectory = Path.GetDirectoryName(launcher) };
        if (LaunchArgs.Get("APPIMAGE") is { Length: > 0 } image)
            start.ArgumentList.Add("--APPIMAGE=" + image);
        try { Process.Start(start); return null; }
        catch (Exception ex)
        {
            Console.Error.WriteLine("The launcher could not start: " + ex.Message);
            return ex.Message;
        }
    }

    /// <summary>
    /// The game's data is there (GameFolders.AssetsFile, or the patch that makes it); else the game does not start:
    /// it says what is missing, and to a mod maker (Play: the mod's own copy of the game) how to get it.
    /// </summary>
    public static bool GameDataThere(bool modMaker)
    {
        string file = Triforge.ZeldaGame.GameFolders.AssetsFile;
        if (File.Exists(file) || File.Exists(Path.ChangeExtension(file, ".bps")))
            return true;
        string message = modMaker
            ? $"This copy of Triforge has no game data ({file}).\n\nStart the installed Triforge, add your ROM there, then build the mod again: its copy of the game gets the data."
            : $"The game's data is missing ({file}).\n\nStart Triforge from its launcher: it makes the data from your ROM.";
        Say(message);
        return false;
    }

    // On the console, and in a message of the system unless nobody sees this run (it would wait for an answer no one can
    // give: the launcher filming the title screen of a new game data).
    private static void Say(string message)
    {
        Console.Error.WriteLine(message);
        if (HiddenRun.Active || LoadSdl() is not { } show)
            return;
        IntPtr title = Marshal.StringToCoTaskMemUTF8("Triforge"), text = Marshal.StringToCoTaskMemUTF8(message);
        try { show(kInformation, title, text, IntPtr.Zero); }
        finally
        {
            Marshal.FreeCoTaskMem(title);
            Marshal.FreeCoTaskMem(text);
        }
    }

    // SDL2 as MonoGame ships it (runtimes\<system>\native), else the system's.
    private static ShowMessageBox LoadSdl()
    {
        string rid = RuntimeInformation.ProcessArchitecture switch { Architecture.Arm64 => "arm64", Architecture.X86 => "x86", _ => "x64" };
        string[] candidates = OperatingSystem.IsWindows()
            ? new[] { Path.Combine(AppContext.BaseDirectory, "runtimes", "win-" + rid, "native", "SDL2.dll"), "SDL2.dll" }
            : OperatingSystem.IsMacOS()
                ? new[] { Path.Combine(AppContext.BaseDirectory, "runtimes", "osx", "native", "libSDL2-2.0.0.dylib"), "libSDL2-2.0.0.dylib" }
                : new[] { Path.Combine(AppContext.BaseDirectory, "runtimes", "linux-" + rid, "native", "libSDL2-2.0.so.0"), "libSDL2-2.0.so.0" };
        foreach (string c in candidates)
            if (NativeLibrary.TryLoad(c, out IntPtr lib) && NativeLibrary.TryGetExport(lib, "SDL_ShowSimpleMessageBox", out IntPtr fn))
                return Marshal.GetDelegateForFunctionPointer<ShowMessageBox>(fn);
        return null;
    }
}
