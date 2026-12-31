using System.Text.RegularExpressions;
using System.Text;
using System.Text.Json.Nodes;
using GdeMcp.Art;
using GdeMcp.Bridge;

namespace GdeMcp;

internal static class ProjectTools
{
    [Tool("guide", "How to use this server, by topic. Read \"loop\" first, then \"drawing\" before drawing and \"creatures\", \"effects\" or \"world\" (maps, tilesets, towns, dungeons, events) before making one.", ReadOnly = true)]
    [Arg("topic", "string", "what about", OneOf = new[] { "loop", "drawing", "creatures", "effects", "world" })]
    internal static Answer Guide(Args a)
    {
        string t = a.Text("topic");
        using var s = typeof(ProjectTools).Assembly.GetManifestResourceStream(t + ".md") ?? throw new ToolException("no such topic");
        string text = new StreamReader(s).ReadToEnd();
        if (t == "creatures") text += Schema.Tell("creature", "phase", "move", "step", "shoot", "summon", "talk", "gift", "light") + "\nSOUNDS: " + string.Join(", ", EditorBridge.Sounds);
        if (t == "effects") text += Schema.Tell("effect", "spell", "shoot", "light") + "\nWEAPONS: " + string.Join(", ", EditorBridge.Weapons);
        return text;
    }

    [Tool("project_create", "Makes a new mod project in a folder under the server's root, and opens it: a C# mod like tools/ModTemplate's, whose creatures are JSON files and whose art is .aseprite files.")]
    [Arg("folder", "string", "a new folder, from the server's root")]
    [Arg("id", "string", "the mod's id: letters, digits, _; never changed once shared")]
    [Arg("title", "string", "its name for the players")]
    [Arg("author", "string", "who made it")]
    [Arg("description", "string", "what it does, for the MODS tab")]
    internal static Answer Create(Args a)
    {
        string folder = Project.InsideRoot(a.Text("folder")), id = Project.Name(a.Text("id"), "The id");
        if (!Regex.IsMatch(a.Text("folder"), @"^[A-Za-z0-9_\-/ ]+\z")) throw new ToolException("folder: letters, digits, spaces, _ - and / only");
        if (Directory.Exists(folder) && Directory.EnumerateFileSystemEntries(folder).Any()) throw new ToolException($"{folder} is not empty: a project is made in a new folder.");
        string template = Settings.Repo == null ? null : Path.Combine(Settings.Repo, "tools", "ModTemplate");
        if (template == null || !Directory.Exists(template)) throw new ToolException("tools/ModTemplate was not found: start the server with --repo FOLDER (Triforge's repository).");
        Directory.CreateDirectory(folder);
        File.WriteAllText(Path.Combine(folder, Project.FileName), new JsonObject
        {
            ["id"] = id, ["title"] = a.Text("title"), ["version"] = "0.1.0", ["author"] = a.Text("author"), ["description"] = a.Text("description"), ["places"] = new JsonArray(),
        }.ToJsonString(Project.Indented) + "\n");
        Project.Open(a.Text("folder"));
        foreach (string f in new[] { "Triforge.Mod.targets", "Triforge.Shaders.targets", "Triforge.Setup.ps1", "Triforge.Setup.sh", "Triforge.Setup.png", "Package/README.md", "Properties/PublishProfiles/Triforge.pubxml" })
            if (File.Exists(Path.Combine(template, f))) Project.Made(f, File.ReadAllBytes(Path.Combine(template, f)));
        string csproj = File.ReadAllText(Path.Combine(template, "MyMod.csproj")).Replace("MyMod", id);
        csproj = csproj.Replace("</ImplicitUsings>\n", "</ImplicitUsings>\n    <!-- gde-mcp's play tool: the build it tries, with its probe -->\n    <DefineConstants Condition=\"'$(GdeTest)' == 'true'\">$(DefineConstants);GDE_TEST</DefineConstants>\n    <!-- no folder names of this computer in what is given away -->\n    <PathMap>$(MSBuildProjectDirectory)=.</PathMap>\n")
            .Replace("</ImplicitUsings>\r\n", "</ImplicitUsings>\r\n    <DefineConstants Condition=\"'$(GdeTest)' == 'true'\">$(DefineConstants);GDE_TEST</DefineConstants>\r\n");
        Project.Made(id + ".csproj", Encoding.UTF8.GetBytes(csproj));
        Project.Made(".gitignore", "bin/\nobj/\n.triforge/\n.gde/\n"u8.ToArray());
        foreach (string d in new[] { "Art", "Creatures", "Effects", "Spells" }) Directory.CreateDirectory(Path.Combine(folder, d));
        return $"Made and opened: {folder}\nNext: sprite_create.";
    }

    [Tool("project_open", "Opens a project (or, with no folder, lists those under the server's root).")]
    [Arg("folder", "string?", "from the server's root")]
    internal static Answer Open(Args a)
    {
        if (!a.Has("folder")) return "Projects in " + Settings.Root + ":\n" + string.Join("\n", Project.List().DefaultIfEmpty("(none: project_create)"));
        Project.Open(a.Text("folder"));
        return Status();
    }

    [Tool("project_status", "What the open project holds, what was done last, and what the server was started with.", ReadOnly = true)]
    internal static Answer StatusTool(Args a) => Status();

    private static string Status()
    {
        var p = Project.About;
        var o = new StringBuilder($"{p["title"]} ({p["id"]} {p["version"]}) by {p["author"]}, in {Project.Folder}\n");
        void Row(string what, IEnumerable<string> l) => o.Append($"{what}: {string.Join(", ", l.DefaultIfEmpty("none"))}\n");
        Row("sprites", SpriteTools.Names());
        Row("creatures", ModTools.Names("creature"));
        Row("effects", ModTools.Names("effect"));
        Row("spells", ModTools.Names("spell"));
        Row("places", (p["places"] as JsonArray ?? new()).Select(x => $"{x["creature"]} at {(x["room"] != null ? "room " + x["room"] : "area " + x["area"])} {x["x"]},{x["y"]}"));
        Row("last changes", Project.LastSteps(8));
        o.Append($"game data: {Settings.Assets ?? "none (no game_ tools, no play)"}\ngame: {Settings.Game ?? "none (no mod_build, no play)"}");
        return o.ToString();
    }

    [Tool("project_undo", "Takes back the last call that wrote files (60 are kept).")]
    [Arg("times", "integer?", "how many, default 1")]
    internal static Answer Undo(Args a) { _ = Project.Folder; return Project.Undo(Math.Clamp(a.Int("times", 1), 1, 60)); }

    [Tool("project_set", "Changes the mod's title, version, author or description.")]
    [Arg("title", "string?", "")]
    [Arg("version", "string?", "1.2.3")]
    [Arg("author", "string?", "")]
    [Arg("description", "string?", "")]
    internal static Answer Set(Args a)
    {
        var p = Project.About;
        foreach (var (k, v) in a.Raw) p[k] = v?.DeepClone();
        if (!Version.TryParse((string)p["version"], out _)) throw new ToolException("version: 1.2.3");
        Project.WriteJson(Project.FileName, p);
        return Status();
    }

    // ---------------------------------------------------------------- the game, to look at

    private static string Data(Args a) => a.Text("editorProject") is { } f ? Path.Combine(Project.InsideRoot(f), "zelda3_assets.dat") : Settings.Assets;

    [Tool("game_list", "The game's rooms and areas, or its creatures (their numbers and rules), found by a word.", ReadOnly = true)]
    [Arg("what", "string", "", OneOf = new[] { "maps", "sprites" })]
    [Arg("find", "string?", "only those with this in their name")]
    [Arg("editorProject", "string?", "an editor project's folder (from the root) instead of the game: its own creatures too")]
    internal static Answer List(Args a)
    {
        string find = a.Text("find", "");
        var all = a.Text("what") == "maps"
            ? EditorBridge.Maps(Data(a)).Select(m => $"{m.Kind} {m.Id:X}: {m.Path}")
            : EditorBridge.Sprites(Data(a)).Select(s => $"{s.Id:X2}{(s.Variant > 0 ? $" own #{s.Variant}" : "")} {s.Name}: {s.Kind}, health {s.Health}, damage {s.Damage}{(s.Animations.Length > 0 ? "; its own look: " + string.Join(", ", s.Animations) : "")}");
        var hit = all.Where(x => x.Contains(find, StringComparison.OrdinalIgnoreCase)).ToList();
        return $"{hit.Count} found{(hit.Count > 150 ? ", the first 150" : "")}:\n" + string.Join("\n", hit.Take(150));
    }

    [Tool("game_map", "SEE a room or an area of the game as the game draws it, with a grid of 16-pixel tiles and what this mod puts there: to choose places.", ReadOnly = true)]
    [Arg("room", "string?", "a room's number, hexadecimal")]
    [Arg("area", "string?", "an area's number, hexadecimal")]
    internal static Answer Map(Args a)
    {
        if (a.Has("room") == a.Has("area")) throw new ToolException("room or area: one of them");
        bool room = a.Has("room");
        int id = Hex(a.Text(room ? "room" : "area"));
        var (px, w, h) = EditorBridge.Map(Settings.Assets, room, id);
        int zoom = w <= 512 ? 2 : 1;
        var s = new Sheet(w * zoom + 16, h * zoom + 12, Color.Parse("#2B2A33"));
        s.Put(px, w, h, 16, 12, zoom);
        for (int t = 0; t < w / 16; t++) { s.Rect(16 + t * 16 * zoom, 12, 1, h * zoom, 0x30ffffff); s.Text($"{t}", 18 + t * 16 * zoom, 3, 0xffd8e4e9); }
        for (int t = 0; t < h / 16; t++) { s.Rect(16, 12 + t * 16 * zoom, w * zoom, 1, 0x30ffffff); s.Text($"{t}", 3, 14 + t * 16 * zoom, 0xffd8e4e9); }
        if (Project.IsOpen)
            foreach (var p in Project.About["places"] as JsonArray ?? new())
                if ((string)p[room ? "room" : "area"] is { } at && Hex(at) == id && ModTools.Has("creature", (string)p["creature"]))
                {
                    var d = SpriteTools.Load((string)ModTools.Read("creature", (string)p["creature"])["sprite"]);
                    s.Put(d.Frame(0), d.W, d.H, 16 + ((int)p["x"] * 16 + 8 - d.W / 2) * zoom, 12 + ((int)p["y"] * 16 + 16 - d.H) * zoom, zoom);
                    s.Frame(16 + (int)p["x"] * 16 * zoom, 12 + (int)p["y"] * 16 * zoom, 16 * zoom, 16 * zoom, 0xff40e0ff);
                }
        var names = EditorBridge.Sprites(Settings.Assets).Where(x => x.Variant == 0).GroupBy(x => x.Id).ToDictionary(x => x.Key, x => x.First().Name);
        var there = EditorBridge.Placed(Settings.Assets, room, id);
        return new Answer($"{(room ? "Room" : "Area")} {id:X}, {w / 16} x {h / 16} tiles\nThe game's own creatures here (x,y type name): {(there.Count == 0 ? "none" : string.Join("; ", there.Select(t => $"{t.X},{t.Y} {t.Type:X2} {names.GetValueOrDefault(t.Type, "?")}")))}").Picture(s.Png());
    }

    internal static int Hex(string t, int most = 0x1ff) => int.TryParse(t, System.Globalization.NumberStyles.HexNumber, null, out int v) && v >= 0 && v <= most ? v : throw new ToolException($"\"{t}\" is not a number of a room or area (hexadecimal, as game_list tells them)");

    [Tool("game_sprite", "SEE one of the game's own creatures, frame by frame: for its size and how it moves. To learn from, never to copy: what this server makes is original art.", ReadOnly = true)]
    [Arg("id", "string", "its number, hexadecimal (game_list, sprites)")]
    internal static Answer Sprite(Args a)
    {
        var frames = EditorBridge.Frames(Settings.Assets, Hex(a.Text("id"))).Take(40).ToList();
        if (frames.Count == 0) throw new ToolException("The game draws nothing for it.");
        int cw = frames.Max(f => f.W) * 3 + 8, ch = frames.Max(f => f.H) * 3 + 14, per = Math.Clamp(1200 / cw, 1, 10);
        var s = new Sheet(per * cw + 8, (frames.Count + per - 1) / per * ch + 8, Color.Parse("#6B707C"));
        for (int i = 0; i < frames.Count; i++) { s.Put(frames[i].Px, frames[i].W, frames[i].H, 8 + i % per * cw, 8 + i / per * ch, 3); s.Text($"{i} {frames[i].W}X{frames[i].H}", 8 + i % per * cw, i / per * ch + ch - 2, 0xffffffff); }
        return new Answer($"{frames.Count} frames").Picture(s.Png());
    }
}
