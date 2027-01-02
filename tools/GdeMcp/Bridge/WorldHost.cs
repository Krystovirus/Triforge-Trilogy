using System.Reflection;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using Triforge.Editor;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace GdeMcp.Bridge;

/// <summary>
/// The other program (--world FOLDER): the GD Editor's own window on a world, in memory, never shown. Everything runs on this one
/// thread, as in the editor: a call is run, then the window is given time until it is quiet.
/// </summary>
internal static class WorldHost
{
    private static MainWindow s_w;
    private static readonly List<Window> s_windows = new();

    public static string Folder { get; private set; }
    public static string Data => Path.Combine(Folder, "zelda3_assets.dat");
    /// <summary>What belongs to this server's editor (settings, recovery copies, tests, pictures): beside the world; of one that lies outside the root, in the root.</summary>
    public static string Home => Project.InRoot(Folder) ? Path.Combine(Path.GetDirectoryName(Folder), ".gde", "editor", Path.GetFileName(Folder))
        : Path.Combine(Settings.Root, ".gde", "editor", $"{Path.GetFileName(Folder)}-{Convert.ToHexString(System.Security.Cryptography.SHA1.HashData(System.Text.Encoding.UTF8.GetBytes(Folder.ToLowerInvariant())))[..8]}");

    /// <summary>A picture kept as a file: with the project open, else with the world's own things (a world needs no project).</summary>
    public static string Keep(string relative, byte[] bytes)
    {
        if (Project.IsOpen) return Project.Scratch(relative, bytes);
        string path = Path.GetFullPath(Path.Combine(Home, relative));
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        File.WriteAllBytes(path, bytes);
        return path;
    }

    /// <summary>The program ends: the world is free for another editor.</summary>
    public static void Leave()
    {
        string held = Path.Combine(Folder, "editor.lock");
        try { if (File.Exists(held) && File.ReadAllText(held).Trim() == $"{Environment.ProcessId}") File.Delete(held); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }
    /// <summary>The editor's window (a question open over it: only the hands may go on).</summary>
    public static MainWindow W => s_w ?? throw new ToolException("No world is open: world_open opens one.");
    public static IReadOnlyList<Window> Windows => s_windows;

    public static void Open(string folder)
    {
        Folder = folder;
        AppBuilder.Configure<App>().UseSkia().WithInterFont().UseHeadless(new AvaloniaHeadlessPlatformOptions { UseHeadlessDrawing = false }).SetupWithoutStarting();
        // the settings, recovery copies and tests of this editor: beside the world, never the player's own
        string home = Home;
        Directory.CreateDirectory(Path.Combine(home, "LauncherData"));
        string settings = Path.Combine(home, "LauncherData", "editor-settings.json");
        if (!File.Exists(settings)) File.WriteAllText(settings, "{ \"TourSeen\": true }");
        if (Settings.Game != null) MainWindow.GameFolderOverride = Settings.Game;
        MainWindow.RemoteHome(home);
        Window.WindowOpenedEvent.AddClassHandler<Window>((w, _) => { if (!s_windows.Contains(w)) { s_windows.Add(w); Pickers.Give(w); } });
        Window.WindowClosedEvent.AddClassHandler<Window>((w, _) => s_windows.Remove(w));
        s_w = new MainWindow(new GameDataChoice(Name(folder), Path.GetFileName(folder), Data)) { Width = 1600, Height = 1000 };
        s_w.Show();
        Run(() => s_w.Ready, asks: true);
    }

    private static string Name(string folder)
    {
        try { return Triforge.Modding.WorldBook.Beside(Path.Combine(folder, "zelda3_assets.dat")).Name ?? Path.GetFileName(folder); } catch (Exception) { return Path.GetFileName(folder); }
    }

    // ---------------------------------------------------------------- time

    /// <summary>A task of the editor's run to its end, without questions to a person (as its self test does).</summary>
    public static T Run<T>(Func<Task<T>> work)
    {
        if (s_windows.Count > 1) throw new ToolException($"The editor waits for an answer in the window \"{s_windows[^1].Title}\": editor_look shows it, editor_do answers it.");
        T got = default;
        Quiet(async () => got = await work());
        return got;
    }

    public static void Run(Func<Task> work) => Run(async () => { await work(); return 0; });

    private static void Quiet(Func<Task> work)
    {
        MainWindow.SelfTesting = true;
        try { Run(work, asks: false); Settle(); }
        finally { MainWindow.SelfTesting = false; }
    }

    private static void Run(Func<Task> work, bool asks)
    {
        var task = work();
        var end = DateTime.UtcNow.AddMinutes(10);
        while (!task.IsCompleted)
        {
            Dispatcher.UIThread.RunJobs();
            if (asks && s_windows.Count > 1) { Settle(); return; }   // (a question: it is answered by the next calls)
            if (DateTime.UtcNow > end) throw new TimeoutException("The editor did not end this within ten minutes.");
            Thread.Sleep(2);
        }
        Dispatcher.UIThread.RunJobs();
        task.GetAwaiter().GetResult();
    }

    /// <summary>The window given time until nothing goes on in it.</summary>
    public static void Settle(int quiet = 120, int most = 60_000)
    {
        var (start, calm) = (Environment.TickCount64, Environment.TickCount64);
        while (Environment.TickCount64 - calm < quiet && Environment.TickCount64 - start < most)
        {
            Dispatcher.UIThread.RunJobs();
            if (Working(out bool making)) calm = Environment.TickCount64;
            if (making && Environment.TickCount64 - start < most && most < 600_000) most = 600_000;   // (a dungeon, a world: minutes, not seconds)
            Thread.Sleep(4);
        }
    }

    /// <summary>Whether the editor is at work: its map, a preview, or something applied (which goes on after the click that began it).</summary>
    private static bool Working(out bool making)
    {
        making = false;
        if (s_w == null) return false;
        bool alone = s_windows.Count < 2;   // (else a task may wait for an answer)
        if (s_w.DungeonTool is { } d)
        {
            if (d.Picker is { } p) return p.Pending is { IsCompleted: false };
            return making = !d.Pending.IsCompleted;
        }
        if (s_w.WorldDialog is { Busy: true }) return making = true;
        if (s_w.Shapes is { } s && !s.Pending.IsCompleted) return true;
        making = alone && (!s_w.DungeonFinished.IsCompleted || !s_w.GeneratorCommit.IsCompleted || !s_w.PaintCommit.IsCompleted);
        return making || alone && (s_w.RemoteBusy || !s_w.WorkspaceSwitch.IsCompleted);
    }

    // ---------------------------------------------------------------- pictures

    public static byte[] Look(Window w)
    {
        for (int i = 0; i < 4; i++) { Dispatcher.UIThread.RunJobs(); AvaloniaHeadlessPlatform.ForceRenderTimerTick(); }
        using var frame = w.CaptureRenderedFrame() ?? throw new ToolException("The window draws nothing.");
        var m = new MemoryStream();
        frame.Save(m);
        return m.ToArray();
    }

    /// <summary>The editor's picture (blue, green, red, alpha bytes) as this server's pixels.</summary>
    public static (uint[] Px, int W, int H) Pixels(Picture p)
    {
        var px = new uint[p.Width * p.Height];
        for (int i = 0; i < px.Length; i++) px[i] = Art.Png.Rgba(p.Bgra[i * 4 + 2], p.Bgra[i * 4 + 1], p.Bgra[i * 4]);
        return (px, p.Width, p.Height);
    }

    // ---------------------------------------------------------------- the files the editor asks for

    /// <summary>Stands where the system's file windows would open: gives the paths editor_do was told ("file").</summary>
    public class Pickers : DispatchProxy
    {
        public static readonly Queue<string> Next = new();
        public static string Asked { get; private set; }

        public static void Give(TopLevel to) => typeof(TopLevel).GetField("_storageProvider", BindingFlags.Instance | BindingFlags.NonPublic)
            ?.SetValue(to, Create<IStorageProvider, Pickers>());

        protected override object Invoke(MethodInfo m, object[] args)
        {
            switch (m.Name)
            {
                case "get_CanOpen" or "get_CanSave" or "get_CanPickFolder": return true;
                case nameof(IStorageProvider.OpenFilePickerAsync):
                    return Task.FromResult<IReadOnlyList<IStorageFile>>(Take(args[0]) is { } f ? new[] { File(f) } : Array.Empty<IStorageFile>());
                case nameof(IStorageProvider.SaveFilePickerAsync): return Task.FromResult(Take(args[0]) is { } s ? File(s) : null);
                case nameof(IStorageProvider.OpenFolderPickerAsync):
                    return Task.FromResult<IReadOnlyList<IStorageFolder>>(Take(args[0]) is { } d ? new[] { (IStorageFolder)Item("BclStorageFolder", new DirectoryInfo(d)) } : Array.Empty<IStorageFolder>());
                case nameof(IStorageProvider.TryGetFileFromPathAsync): return Task.FromResult(args[0] is Uri u && System.IO.File.Exists(u.LocalPath) ? File(u.LocalPath) : null);
                case nameof(IStorageProvider.TryGetFolderFromPathAsync): return Task.FromResult(args[0] is Uri v && Directory.Exists(v.LocalPath) ? (IStorageFolder)Item("BclStorageFolder", new DirectoryInfo(v.LocalPath)) : null);
                case nameof(IStorageProvider.TryGetWellKnownFolderAsync): return Task.FromResult<IStorageFolder>(null);
                default: throw new NotSupportedException(m.Name);
            }
        }

        private static string Take(object options)
        {
            Asked = (string)options?.GetType().GetProperty("Title")?.GetValue(options) ?? "a file";
            if (!Next.TryDequeue(out var path)) { Console.Error.WriteLine($"file asked for and none given: {Asked}"); return null; }
            return path;
        }

        private static IStorageFile File(string path) => (IStorageFile)Item("BclStorageFile", new FileInfo(path));
        private static object Item(string type, FileSystemInfo at) =>
            Activator.CreateInstance(typeof(IStorageProvider).Assembly.GetType("Avalonia.Platform.Storage.FileIO." + type, true), BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic, null, new object[] { at }, null);
    }
}
