using System.Diagnostics;
using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace GdeMcp;

/// <summary>
/// What the server was started with, looked at: the config's text, the files and programs it names, .NET. <c>gde-mcp --check --config FILE</c>
/// prints all of it. A tool that needs what is wrong answers with the same words (<see cref="Need"/>): the AI can tell the person.
/// </summary>
internal static class Setup
{
    internal sealed record Line(string About, string Mark, string Said) { public bool Bad => Mark == kWrong; }
    private const string kRight = "ok", kWrong = "WRONG", kNote = "note", kDat = "zelda3_assets.dat";
    private static readonly string[] kKeys = { "root", "assets", "game", "repo", "folders", "tools", "build", "play" };
    /// <summary>What was wrong with the config's own text, found as it was read.</summary>
    private static readonly List<Line> s_read = new();

    private static List<Line> Right(string about, string said) => new() { new(about, kRight, said) };
    private static List<Line> Wrong(string about, string said) => new() { new(about, kWrong, said) };

    // ---------------------------------------------------------------- the config's text

    /// <summary>The config file as JSON; null: it cannot be read (said in the check).</summary>
    public static JsonObject Read(string path)
    {
        if (!File.Exists(path))
        {
            s_read.Add(new("config", kWrong, Directory.Exists(path) ? $"{path} is a folder: give the config file in it." : $"there is no file {path}."
                + (File.Exists(path + ".txt") ? $" There is {Path.GetFileName(path)}.txt: take the .txt off its name (in Notepad: Save as, \"All files\")." : " Write it there, or correct the path after --config.")));
            return null;
        }
        string text = File.ReadAllText(path);
        try
        {
            if (JsonNode.Parse(text, new() { PropertyNameCaseInsensitive = true }, Project.Loose) is not JsonObject o) { s_read.Add(new("config", kWrong, "it must begin with { and end with }, as config.sample.json does.")); return null; }
            foreach (string k in o.Select(p => p.Key).Where(k => !kKeys.Contains(k, StringComparer.OrdinalIgnoreCase) && !Regex.IsMatch(k, @"^[$_/#]")))
                s_read.Add(new("keys", kWrong, $"\"{k}\" is no key of this file{(kKeys.FirstOrDefault(x => Near(k.ToLowerInvariant(), x)) is { } meant ? $": did you mean \"{meant}\"?" : ".")} There are: {string.Join(", ", kKeys)}."));
            return o;
        }
        catch (Exception e) when (e is JsonException or ArgumentException) { foreach (string said in Why(text, e)) s_read.Add(new("config", kWrong, said)); return null; }
    }

    private static IEnumerable<string> Why(string text, Exception e)
    {
        var lines = text.Split('\n').Select(l => l.TrimEnd('\r')).ToArray();
        int found = 0;
        for (int i = 0; i < lines.Length; i++)
        {
            if (lines[i].Any(c => c is '\u201c' or '\u201d' or '\u201e')) { found++; yield return $"line {i + 1} has curly quotes: {lines[i].Trim()}  Type straight ones: \""; }
            if (Regex.Matches(lines[i], @"\\+").Any(m => m.Length % 2 == 1)) { found++; yield return $"line {i + 1} has a path with \\: {lines[i].Trim()}  Write it with / (C:/TriforgeAI/projects)."; }
        }
        if (found > 0) yield break;
        if (e is not JsonException { LineNumber: { } at }) { yield return "a key is in it twice: " + e.Message; yield break; }
        string what = Regex.Replace(e.Message, @"\s*(Path: .*?\|\s*)?LineNumber:.*$", "");
        yield return what.Contains("Expected depth to be zero") ? "its end is missing: a } (or a ] of a list)."
            : what.Contains("after a value. Expected either ','") && at > 0 ? $"line {at} needs a comma at its end: {lines[Math.Min(at - 1, lines.Length - 1)].Trim()}"
            : $"line {at + 1} is not understood: {(at < lines.Length ? lines[at].Trim() : "")}  ({what})";
    }

    private static bool Near(string a, string b)
    {
        if (a.Length > 2 && (a.Contains(b) || b.Contains(a))) return true;
        var row = Enumerable.Range(0, b.Length + 1).ToArray();
        for (int i = 1; i <= a.Length; i++)
            for (int j = 1, corner = row[0]++; j <= b.Length; j++)
                (corner, row[j]) = (row[j], Math.Min(Math.Min(row[j], row[j - 1]) + 1, corner + (a[i - 1] == b[j - 1] ? 0 : 1)));
        return row[b.Length] <= 2;
    }

    /// <summary>A key's text; null: not given, or no text (said in the check).</summary>
    public static string Text(JsonObject o, string key) => o?[key] is { } v ? One(key, v) : null;

    /// <summary>A key's list of texts; null: not given, or no such list.</summary>
    public static string[] Words(JsonObject o, string key)
    {
        if (o?[key] is not { } v) return null;
        if (v is not JsonArray { Count: > 0 } l) { if (v is not JsonArray) s_read.Add(new(key, kWrong, $"a list is wanted: \"{key}\": [\"...\", \"...\"]")); return null; }
        var words = l.Select(x => One(key, x)).ToArray();
        return words.Contains(null) ? null : words;
    }

    private static string One(string key, JsonNode v)
    {
        if (v is not JsonValue || v.GetValueKind() != JsonValueKind.String) { s_read.Add(new(key, kWrong, $"{v?.ToJsonString() ?? "null"} is no text: put it in quotes.")); return null; }
        string s = (string)v;
        if (!s.Any(char.IsControl)) return s;   // ("C:\temp" is read as C:, a tab, emp)
        s_read.Add(new(key, kWrong, $"{v.ToJsonString()} has a single \\ in it. Write the path with / (C:/TriforgeAI/projects)."));
        return null;
    }

    // ---------------------------------------------------------------- what it names

    /// <summary>One part of the setup looked at, as it is now.</summary>
    private static List<Line> Look(string about)
    {
        var read = s_read.Where(l => l.About == about).ToList();
        if (read.Count > 0) return read;
        try
        {
            return about switch
            {
                "root" => Root(), "assets" => Assets(), "game" => Game(), "repo" => Repo(), "folders" => Settings.Folders.SelectMany(Extra).ToList(), "tools" => Half(),
                "build" => Command("build", Settings.BuildPrefix), "play" => Command("play", Settings.PlayCommand), ".NET" => Sdk(), _ => new(),
            };
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException) { return Wrong(about, e.Message); }
    }

    private static List<Line> Root()
    {
        if (Settings.Root is not { } r) return Wrong("root", "it is not given. It is the folder your mods and worlds are kept in: \"root\": \"C:/TriforgeAI/projects\"");
        if (r.IndexOfAny(new[] { ',', ';' }) >= 0) return Wrong("root", $"{r}: take a folder without , and ; in its name.");
        if (File.Exists(r)) return Wrong("root", $"{r} is a file: a folder is wanted.");
        return Directory.Exists(r) ? Right("root", $"{r} (your mods and worlds)") : Wrong("root", $"there is no folder {r}: make it, or correct the path.");
    }

    private static List<Line> Assets()
    {
        if (Settings.Assets is not { } a) return Wrong("assets", $"it is not given. {Where()}");
        if (Directory.Exists(a)) return Wrong("assets", File.Exists(Path.Combine(a, kDat)) ? $"{a} is a folder: add /{kDat} to it." : $"{a} is a folder: the file {kDat} is wanted. {Where()}");
        if (!File.Exists(a)) return Wrong("assets", $"there is no file {a}. {Where()}");
        if (Path.GetExtension(a).ToLowerInvariant() is ".sfc" or ".smc") return Wrong("assets", $"{a} is a ROM: the file the launcher made from it is wanted. {Where()}");
        var head = new byte[9];
        using (var f = File.OpenRead(a)) f.ReadAtLeast(head, 9, false);
        if (Encoding.ASCII.GetString(head) != "Zelda3_v0") return Wrong("assets", $"{a} is not Triforge's game data. {Where()}");
        var l = Right("assets", a);
        string folder = Path.GetDirectoryName(a);
        if (!File.Exists(Path.Combine(folder, "rom.json"))) l.Add(new("assets", kNote, "there is no rom.json beside it: a world you share will not say which ROM it needs. Name the file where the launcher keeps it, not a copy of it."));
        else if (WorldTools.Edited(folder)) l.Add(new("assets", kNote, "this is somebody's project, not the game as the ROM makes it: new worlds are made from it."));
        return l;
    }

    /// <summary>Where the game data is found, and where it is on this PC.</summary>
    private static string Where()
    {
        var there = new[] { Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Programs", "Triforge"), Settings.Game }.Where(f => f != null).Select(f => Path.Combine(f, "LauncherData", "roms")).Where(Directory.Exists)
            .SelectMany(Directory.GetDirectories).Where(d => File.Exists(Path.Combine(d, "rom.sfc")) && File.Exists(Path.Combine(d, kDat))).Select(d => Path.Combine(d, kDat).Replace('\\', '/')).Take(3).ToList();
        return $"It is {kDat}, made by the launcher from your ROM: in the folder of the Triforge you play, LauncherData/roms, in the folder that also has rom.sfc." + (there.Count > 0 ? " On this PC: " + string.Join("  or  ", there) : "");
    }

    private static string Exe => OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge";

    private static List<Line> Game()
    {
        if (Settings.Game is not { } g) return Wrong("game", $"it is not given: without it mod_build, play and world_play cannot work. It is a folder with {Exe}, a copy for tests: \"game\": \"C:/TriforgeAI/game\"");
        if (File.Exists(g)) return Wrong("game", $"{g} is a file: give the folder it is in.");
        if (!Directory.Exists(g)) return Wrong("game", $"there is no folder {g}: unzip Triforge there, or correct the path.");
        bool exe = File.Exists(Path.Combine(g, Exe)), api = File.Exists(Path.Combine(g, "Triforge.Api.dll"));
        if (!exe || !api)
            return Wrong("game", Directory.GetDirectories(g).FirstOrDefault(d => File.Exists(Path.Combine(d, Exe))) is { } deeper ? $"{Exe} is one folder deeper: {deeper.Replace('\\', '/')}"
                : File.Exists(Path.Combine(g, "Triforge.sln")) ? $"{g} is the source code: the folder of the program is wanted, with {Exe} in it (the zip for your system)."
                : exe ? $"{g} is not whole (no Triforge.Api.dll): unzip Triforge there again." : $"there is no {Exe} in {g}: unzip Triforge there, or correct the path.");
        var l = Right("game", g);
        Version its = AssemblyName.GetAssemblyName(Path.Combine(g, "Triforge.Api.dll")).Version, ours = typeof(Triforge.Api.Game).Assembly.GetName().Version;
        if (its != ours) l.Add(new("game", kNote, $"it is {(its < ours ? "older" : "newer")} than this server (modding API {its.ToString(2)} and {ours.ToString(2)}): take both from the same version of Triforge."));
        return l;
    }

    private static List<Line> Repo() => Settings.Repo is { } r && Directory.Exists(Path.Combine(r, "tools", "ModTemplate")) ? Right("repo", $"{r} (Triforge's source code: new mods are made from its template)")
        : Wrong("repo", (Settings.Repo is { } x ? $"{x} is not Triforge's source code (no tools/ModTemplate in it)." : "Triforge's source code was not found from here.") + " project_create needs it: build this server into a folder inside the source code, or add \"repo\": \"C:/TriforgeAI/source\"");

    private static IEnumerable<Line> Extra(string f) => Path.GetPathRoot(f) == f ? Wrong("folders", $"{f} is a whole drive: name the folder the projects are in.")
        : Directory.Exists(f) ? Right("folders", $"{f} (projects in it can be opened too)") : Wrong("folders", $"there is no folder {f}.");

    private static List<Line> Half() => Settings.Half switch
    {
        "all" => new(), "mod" => Right("tools", "only those for mods"), "world" => Right("tools", "only those for worlds"), var h => Wrong("tools", $"\"{h}\" is not one of all, mod, world: all are loaded."),
    };

    private static List<Line> Command(string about, string[] words)
    {
        if (words is not { Length: > 0 }) return new();
        if (Find(words[0]) == null) return Wrong(about, $"there is no program {words[0]}: its first word is a program. Take the line out if you did not want it.");
        string missing = about == "play" ? string.Join(", ", new[] { "{exe}", "{profile}", "{assets}" }.Where(w => !words.Any(x => x.Contains(w)))) : "";
        return missing == "" ? Right(about, string.Join(" ", words)) : Wrong(about, $"this is missing in it: {missing}. The whole command that starts the game is wanted. Take the line out if you did not want it.");
    }

    private static string Find(string program)
    {
        if (program.Contains('/') || program.Contains('\\')) return new[] { program, program + ".exe" }.FirstOrDefault(File.Exists);
        return (Environment.GetEnvironmentVariable("PATH") ?? "").Split(Path.PathSeparator, StringSplitOptions.RemoveEmptyEntries).SelectMany(d => new[] { "", ".exe", ".cmd", ".bat" }.Select(x => Path.Combine(d.Trim('"'), program + x))).FirstOrDefault(File.Exists);
    }

    private static List<Line> Sdk()
    {
        string said = "";
        try
        {
            using var p = Process.Start(new ProcessStartInfo("dotnet", "--list-sdks") { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true, RedirectStandardError = true, RedirectStandardInput = true });
            p.StandardInput.Close();
            var all = p.StandardOutput.ReadToEndAsync();
            if (p.WaitForExit(20000)) said = all.GetAwaiter().GetResult(); else p.Kill(true);
        }
        catch (System.ComponentModel.Win32Exception) { }
        var have = Regex.Matches(said, @"^(\d+)\.\d+\.\S+", RegexOptions.Multiline).Select(m => (Major: int.Parse(m.Groups[1].Value), Name: m.Value)).ToList();
        if (have.Any(h => h.Major >= 9)) return Right(".NET", $"SDK {have.Where(h => h.Major >= 9).Last().Name} (this server runs on {Environment.Version})");
        string no = have.Count == 0 ? "no .NET SDK was found" : $"only an old .NET SDK was found ({have[^1].Name})";
        return Settings.Half == "world" ? new() { new(".NET", kNote, no + ": worlds do not need it, mods do.") }
            : Wrong(".NET", $"{no}: mod_build and play need version 9 or newer. In a Command Prompt: winget install Microsoft.DotNet.SDK.10   Then open a new window, and start the AI app again.");
    }

    // ---------------------------------------------------------------- told

    private static IEnumerable<Line> All() => new[] { "config", "keys" }.Concat(kKeys).Append(".NET").SelectMany(Look);

    /// <summary>--check: a line for each thing; 0 when nothing is wrong, 1 when something is.</summary>
    public static int Print(TextWriter o)
    {
        o.WriteLine($"gde-mcp, started with {Settings.Config ?? "no config (--config FILE)"}");
        var all = (s_read.Any(l => l.About == "config") ? Look("config") : All()).ToList();   // (a config that cannot be read: nothing else is known yet)
        foreach (var l in all) o.WriteLine($"{l.Mark,-5}  {l.About}: {l.Said}");
        int bad = all.Count(l => l.Bad);
        o.WriteLine(bad == 0 ? "All is right: start your AI app." : $"{bad} to put right. Then run this check again.");
        return bad == 0 ? 0 : 1;
    }

    private static string Tell(IReadOnlyCollection<Line> bad) => "The server is not set up right:\n" + string.Join("\n", bad.Select(l => $"{l.About}: {l.Said}"))
        + (bad.All(l => l.About == ".NET") ? "\nTell the person." : $"\nTell the person: this is put right in {Settings.Config ?? "the command that starts the server"}, then the AI app is started again (the server reads it once, when it starts).");

    /// <summary>What is wrong with one part, as an error to throw (also a key nobody knows: it may have been meant).</summary>
    public static ToolException Error(string about) => new(Tell(Look(about).Concat(Look("keys")).Where(l => l.Bad).DefaultIfEmpty(new(about, kWrong, "it is not right.")).ToList()));

    /// <summary>A tool needs this part: when it is not right, the call ends here with the check's words.</summary>
    public static void Need(string about) { if (Look(about).Any(l => l.Bad)) throw Error(about); }

    /// <summary>Nothing can be done at all: no config that can be read, no root.</summary>
    public static void NeedAny() { if (Look("config").Any(l => l.Bad)) throw new ToolException(Tell(Look("config"))); Need("root"); }

    /// <summary>For the program that connects: what is wrong, told at once. Null: nothing. (Not .NET: asking for it takes a moment.)</summary>
    public static string Hint()
    {
        var bad = (s_read.Any(l => l.About == "config") ? Look("config") : new[] { "keys" }.Concat(kKeys).SelectMany(Look)).Where(l => l.Bad).ToList();
        return bad.Count == 0 ? null : Tell(bad);
    }
}

/// <summary>A long call goes on: a client that asked for it (<c>_meta.progressToken</c>) is told every few seconds, so that it does not give up.</summary>
internal static class Progress
{
    private static readonly object s_gate = new();
    private static TextWriter s_to;
    private static JsonNode s_token;
    private static string s_tool, s_now;
    private static long s_start;
    private static Timer s_timer;

    /// <summary>What is being done, in a few words.</summary>
    public static void Now(string what) { lock (s_gate) s_now = what; }

    public static void Open(TextWriter to) => s_to = to;
    public static void Write(string line) { lock (s_gate) s_to.WriteLine(line); }

    public static void Begin(JsonNode token, string tool)
    {
        if (token == null || s_to == null) return;
        lock (s_gate) (s_token, s_tool, s_now, s_start) = (token.DeepClone(), tool, null, Environment.TickCount64);
        s_timer = new(_ => Tell(), null, 5000, 5000);
    }

    /// <summary>The call is over: nothing more is said of it.</summary>
    public static void End()
    {
        s_timer?.Dispose();
        s_timer = null;
        lock (s_gate) s_token = null;
    }

    private static void Tell()
    {
        lock (s_gate)
        {
            if (s_token == null) return;
            long seconds = (Environment.TickCount64 - s_start) / 1000;
            try { s_to.WriteLine(new JsonObject { ["jsonrpc"] = "2.0", ["method"] = "notifications/progress", ["params"] = new JsonObject { ["progressToken"] = s_token.DeepClone(), ["progress"] = seconds, ["message"] = $"{s_tool}: {s_now ?? "at work"}, {seconds} s" } }.ToJsonString(Rpc.Json)); }
            catch (IOException) { s_token = null; }   // (the client has gone)
        }
    }
}
