using System.Text;
using System.Text.Json.Nodes;

namespace GdeMcp;

/// <summary>
/// The server: JSON-RPC lines on stdin and stdout. <c>gde-mcp --config FILE</c>, or <c>--root FOLDER --assets FILE --game FOLDER</c>
/// (see README.md); with <c>--check</c> it only says what is right and wrong in that, and ends. Nothing but the protocol is written to
/// stdout: the game's engine and the editor's code write to stderr. Wrong settings do not end it: its tools answer what is wrong (Setup).
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        Settings.Read(args);
        if (args.Contains("--check")) return Setup.Print(Console.Out);
        Console.SetOut(Console.Error);
        if (Settings.World == null)
        {
            Progress.Open(output);
            if (Setup.Hint() is { } wrong) Console.Error.WriteLine("gde-mcp: " + wrong);
        }
        if (Settings.World != null)
            try { if (Settings.Project != null) Project.Open(Settings.Project); Bridge.WorldHost.Open(Settings.World); }
            catch (Exception e) { Console.Error.WriteLine(e); return 3; }
        var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        while (input.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (Rpc.Answer(line) is { } answer) { if (Settings.World == null) Progress.Write(answer.ToJsonString(Rpc.Json)); else output.WriteLine(answer.ToJsonString(Rpc.Json)); }
        }
        if (Settings.World != null) Bridge.WorldHost.Leave(); else Bridge.WorldLink.Close();
        return 0;
    }
}

/// <summary>What the server was started with.</summary>
internal static class Settings
{
    /// <summary>The config file; null: everything came as arguments.</summary>
    public static string Config { get; private set; }
    /// <summary>The folder that holds the projects: what is new is only made in it.</summary>
    public static string Root { get; private set; }
    /// <summary>More folders whose projects may be opened where they are (the launcher's LauncherData/roms).</summary>
    public static string[] Folders { get; private set; } = Array.Empty<string>();
    /// <summary>Which tools are loaded: all, mod (creatures, spells) or world (maps, events).</summary>
    public static string Half { get; private set; } = "all";
    /// <summary>The player's own game data (zelda3_assets.dat): read only.</summary>
    public static string Assets { get; private set; }
    /// <summary>A built Triforge (the folder with Triforge.exe): what the mods are built against and tried in.</summary>
    public static string Game { get; private set; }
    /// <summary>The repository (its mod template).</summary>
    public static string Repo { get; private set; }
    /// <summary>Words put before a build's command, and before a run's: a queue, a hidden desktop. {exe} {profile} {assets} {seconds} are filled in.</summary>
    public static string[] BuildPrefix { get; private set; } = Array.Empty<string>();
    public static string[] PlayCommand { get; private set; }
    /// <summary>This program is the editor of a world (Bridge/WorldLink started it): the world's folder, and the project open.</summary>
    public static string World { get; private set; }
    public static string Project { get; private set; }
    /// <summary>The arguments as they came.</summary>
    public static string[] Given { get; private set; } = Array.Empty<string>();

    public static void Read(string[] args)
    {
        string At(string name) { int i = Array.IndexOf(args, name); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        Given = args;
        (World, Project) = (At("--world"), At("--project"));
        Config = At("--config") is { } c ? Path.GetFullPath(c) : null;
        var file = Config != null ? Setup.Read(Config) : null;
        string Of(string name) => At("--" + name) ?? Setup.Text(file, name);
        string PathOf(string name) => Of(name) is { Length: > 0 } p ? Path.GetFullPath(p) : null;
        (Root, Assets, Game, Repo) = (PathOf("root"), PathOf("assets"), PathOf("game"), PathOf("repo") ?? FindRepo());
        Folders = (At("--folders")?.Split(';', StringSplitOptions.RemoveEmptyEntries) ?? Setup.Words(file, "folders") ?? Folders).Select(f => Path.TrimEndingDirectorySeparator(Path.GetFullPath(f))).ToArray();
        Half = Of("tools")?.ToLowerInvariant() ?? "all";
        BuildPrefix = Setup.Words(file, "build") ?? BuildPrefix;
        PlayCommand = Setup.Words(file, "play");
    }

    private static string FindRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "tools", "ModTemplate", "Triforge.Mod.targets"))) return d.FullName;
        return null;
    }
}
