using System;
using System.Drawing;
using System.IO;
using System.Linq;
using Photino.NET;
using Triforge.Launcher.Model;
using Triforge.Launcher.Shell;

namespace Triforge.Launcher;

internal static class Program
{
    [STAThread]
    public static int Main(string[] args)
    {
        AppDomain.CurrentDomain.UnhandledException += (_, e) => Crash(e.ExceptionObject as Exception);
        try { return Run(args); }
        catch (Exception ex)
        {
            Crash(ex);
            LinuxDesktop.TellWhy(ex, Path.Combine(ProfileStore.LauncherFolder, "launcher-error.log"));
            return 1;
        }
    }

    // A crash written to LauncherData\launcher-error.log (the game's folder), to know why it closed.
    private static void Crash(Exception ex)
    {
        try
        {
            Directory.CreateDirectory(ProfileStore.LauncherFolder);
            File.AppendAllText(Path.Combine(ProfileStore.LauncherFolder, "launcher-error.log"), $"{DateTime.Now:yyyy-MM-dd HH:mm:ss} {ex}{Environment.NewLine}");
        }
        catch (Exception) { }
    }

    // Once the window exists: whole on a screen, with its title bar in reach. The screen may be smaller than the window (a small
    // laptop, a low resolution, a television), and the place kept may be on a screen unplugged since.
    private static void KeepOnAScreen(PhotinoWindow w)
    {
        try
        {
            var r = new Rectangle(w.Left, w.Top, w.Width, w.Height);
            var free = w.Monitors.Select(m => m.WorkArea).Where(a => a.Width > 0 && a.Height > 0).ToArray();
            if (LaunchArgs.Get("TF_WORKAREA") is { Length: > 0 } test)   // the tests: another screen, "X,Y,WIDTH,HEIGHT"
            {
                var n = Array.ConvertAll(test.Split(','), int.Parse);
                free = new[] { new Rectangle(n[0], n[1], n[2], n[3]) };
            }
            if (free.Length == 0)
                return;
            long On(Rectangle a) { var both = Rectangle.Intersect(a, r); return (long)both.Width * both.Height; }
            var screen = free.MaxBy(On);   // (the one most of the window is on)
            bool nowhere = On(screen) == 0;
            if (w.Maximized)
            {
                if (nowhere)
                    w.Center();
                return;
            }
            var size = new Size(Math.Min(r.Width, screen.Width), Math.Min(r.Height, screen.Height));
            if (size != r.Size)
            {
                w.SetMinSize(Math.Min(kLeastWidth, size.Width), Math.Min(kLeastHeight, size.Height));
                w.SetSize(size.Width, size.Height);
            }
            if (OperatingSystem.IsMacOS())   // (a Mac counts a screen's free place from its bottom, the window's from its top)
            {
                if (nowhere || size != r.Size)
                    w.Center();
                return;
            }
            var at = nowhere
                ? new Point(screen.X + (screen.Width - size.Width) / 2, screen.Y + (screen.Height - size.Height) / 2)
                : new Point(Math.Clamp(r.X, screen.Left, screen.Right - size.Width), Math.Clamp(r.Y, screen.Top, screen.Bottom - size.Height));
            if (at != r.Location)
                w.Location = at;
        }
        catch (Exception) { }
    }

    /// <summary>The smallest the window gets by hand (less on a screen that has not that much: <see cref="KeepOnAScreen"/>).</summary>
    private const int kLeastWidth = 1024, kLeastHeight = 700;

    private static int Run(string[] args)
    {
        LaunchArgs.Read(args);
        SystemCulture.Settle(LaunchArgs.Get("TF_CULTURE"));   // (before anything is written or read)
        if (LaunchArgs.Get("VERSION") != null)   // (a new version tried by the one it is going to replace)
        {
            Console.Out.Write(News.OwnVersion);
            return 0;
        }
        ProgramUpdate.AfterStart();
        ProfileStore.Load();
        Library.FirstTime();
        Library.AddIncluded();
        if (LaunchArgs.Get("TF_SELFTEST") is { Length: > 0 } test)
            return SelfTest.Run(test);
        if (LaunchArgs.Get("TF_STATE") is { Length: > 0 } dump)
        {
            State.Dump(dump);
            return 0;
        }

        string notice = null;
        if (DirectStart.Asked is { } asked && DirectStart.Play(asked, out notice) is { } ended)
            return ended;
        if (OpenedFiles.LeftToTheOther(LaunchArgs.Files))
            return 0;
        LinuxDesktop.Prepare();
        var window = new PhotinoWindow()
            .SetLogVerbosity(0)                  // (it would write each message in the terminal the launcher was started from)
            .SetTitle("Triforge")
            .SetChromeless(true)                 // its own title bar, in the page
            .SetUseOsDefaultSize(false)
            .SetUseOsDefaultLocation(false)
            .SetSize(1280, 800)
            .SetMinSize(kLeastWidth, kLeastHeight)
            .SetResizable(true)
            .SetContextMenuEnabled(false)
            .SetDevToolsEnabled(LaunchArgs.Get("DEVTOOLS") != null)
            .SetZoom(100)
            .SetMediaAutoplayEnabled(true)
            .SetJavascriptClipboardAccessEnabled(true)
            .SetTemporaryFilesPath(Path.Combine(ProfileStore.LauncherFolder, "webview"));
        if (LaunchArgs.Get("DEVPORT") is { Length: > 0 } port)   // the tests: the web view's page looked at from outside (CDP)
            window.SetBrowserControlInitParameters($"--remote-debugging-port={port}");
        string icon = Path.Combine(AppContext.BaseDirectory, OperatingSystem.IsLinux() ? "Icon.png" : "Icon.ico");   // (GTK reads no compressed .ico)
        if (File.Exists(icon))
            window.SetIconFile(icon);
        var bridge = new Bridge(new PhotinoLauncherWindow(window)) { Notice = notice };
        // the tests: the page's first message written, then the window closes
        if (LaunchArgs.Get("TF_BRIDGETEST") is { Length: > 0 } log)
            bridge.OnReady = text =>
            {
                File.WriteAllText(log, text);
                window.Invoke(() => window.Close());
            };
        // the window where it was left (when that place is still on a screen), and kept when it closes
        if (LauncherSettings.Current.Window is { Width: > 0, Height: > 0 } place)
        {
            window.SetSize(place.Width, place.Height).SetLeft(place.X).SetTop(place.Y);
            if (place.Maximized)
                window.SetMaximized(true);
        }
        else
            window.Center();
        window.RegisterWindowCreatedHandler((s, e) => KeepOnAScreen((PhotinoWindow)s));
        if (OperatingSystem.IsWindows())
            window.RegisterWindowCreatedHandler((s, e) => BesideTaskbar.Keep(((PhotinoWindow)s).WindowHandle));
        window.RegisterWindowClosingHandler((s, e) =>
        {
            var w = (PhotinoWindow)s;
            var set = LauncherSettings.Current;
            bool max = w.Maximized;
            set.Window = max && set.Window != null
                ? new LauncherSettings.WindowPlace { X = set.Window.X, Y = set.Window.Y, Width = set.Window.Width, Height = set.Window.Height, Maximized = true }
                : new LauncherSettings.WindowPlace { X = w.Left, Y = w.Top, Width = w.Width, Height = w.Height, Maximized = max };
            set.Save();
            return false;   // (true would keep it open)
        });
        window.RegisterWindowCreatedHandler((s, e) => SdlControllers.Start(pads =>
        {
            bool isInFront = false;
            window.Invoke(() => isInFront = LinuxDesktop.IsInFront("Triforge"));
            bridge.Tell("pads", new { isInFront, pads });
        }, () => bridge.IsPlaying));
        window.RegisterWebMessageReceivedHandler((s, m) => bridge.Receive(s, m));
        using var looking = new System.Threading.Timer(_ => bridge.LookForFiles(), null, 1000, 1000);
        // the page, from inside the program, straight into the web view (no file, no address of its own); its pictures
        // and font come through the bridge
        // (Photino 4.0.22 on Windows looks for the end of these UTF-8 letters two bytes at a time: without a zero of two bytes it reads on past them, and
        // the launcher closed as it opened, more than one time in two with a page under 1 MB, 31/12/2026)
        window.LoadRawString(Assets.Page() + "\0\0\0\0");
        window.WaitForClose();
        return 0;
    }
}
