using System.Text;
using System.Text.Json.Nodes;

namespace GdeMcp;

/// <summary>
/// The server: JSON-RPC lines on stdin and stdout. <c>gde-mcp --config FILE</c>, or <c>--root FOLDER --assets FILE --game FOLDER</c>
/// (see README.md). Nothing but the protocol is written to stdout: the game's engine and the editor's code write to stderr.
/// </summary>
internal static class Program
{
    private static int Main(string[] args)
    {
        var output = new StreamWriter(Console.OpenStandardOutput(), new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };
        Console.SetOut(Console.Error);
        try { Settings.Read(args); }
        catch (Exception e) { Console.Error.WriteLine("gde-mcp: " + e.Message); return 2; }
        if (Settings.World != null)
            try { if (Settings.Project != null) Project.Open(Settings.Project); Bridge.WorldHost.Open(Settings.World); }
            catch (Exception e) { Console.Error.WriteLine(e); return 3; }
        var input = new StreamReader(Console.OpenStandardInput(), new UTF8Encoding(false));
        while (input.ReadLine() is { } line)
        {
            if (string.IsNullOrWhiteSpace(line)) continue;
            if (Rpc.Answer(line) is { } answer) output.WriteLine(answer.ToJsonString(Rpc.Json));
        }
        Bridge.WorldLink.Close();
        return 0;
    }
}

/// <summary>What the server was started with.</summary>
internal static class Settings
{
    /// <summary>The folder that holds the projects: nothing is written outside it.</summary>
    public static string Root { get; private set; } = Directory.GetCurrentDirectory();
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
        JsonObject file = null;
        Given = args;
        (World, Project) = (At("--world"), At("--project"));
        if (At("--config") is { } config)
            file = JsonNode.Parse(File.ReadAllText(config), null, new() { CommentHandling = System.Text.Json.JsonCommentHandling.Skip, AllowTrailingCommas = true }) as JsonObject;
        string Of(string name) => At("--" + name) ?? (string)file?[name];
        Root = Of("root") ?? throw new ArgumentException("root is needed (--root, or in the config)");
        Root = Path.GetFullPath(Root);
        if (Root.IndexOfAny(new[] { ',', ';' }) >= 0) throw new ArgumentException("root: a folder without , or ;");
        if (!Directory.Exists(Root)) throw new DirectoryNotFoundException($"--root: no folder {Root}");
        Assets = Of("assets") is { } a ? Path.GetFullPath(a) : null;
        Game = Of("game") is { } g ? Path.GetFullPath(g) : null;
        Repo = Of("repo") is { } r ? Path.GetFullPath(r) : FindRepo();
        BuildPrefix = file?["build"] is JsonArray b ? b.Select(x => (string)x).ToArray() : BuildPrefix;
        PlayCommand = file?["play"] is JsonArray p ? p.Select(x => (string)x).ToArray() : null;
    }

    private static string FindRepo()
    {
        for (var d = new DirectoryInfo(AppContext.BaseDirectory); d != null; d = d.Parent)
            if (File.Exists(Path.Combine(d.FullName, "tools", "ModTemplate", "Triforge.Mod.targets"))) return d.FullName;
        return null;
    }
}
