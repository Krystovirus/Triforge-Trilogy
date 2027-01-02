using System.Reflection;
using System.Text.Encodings.Web;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace GdeMcp;

/// <summary>
/// The protocol: MCP over stdio, both ways of opening it. A client that sends <c>initialize</c> gets the version it asks for (up to
/// 2025-11-25); one that sends <c>_meta</c> with each request (2026-07-28) is answered request by request, <c>server/discover</c> too.
/// </summary>
internal static class Rpc
{
    public static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };
    private const string Modern = "2026-07-28", VersionKey = "io.modelcontextprotocol/protocolVersion";
    private static readonly string[] kLegacy = { "2025-11-25", "2025-06-18", "2025-03-26", "2024-11-05" };

    private static JsonObject Info => new() { ["name"] = "gde-mcp", ["title"] = "GD Editor for Triforge", ["version"] = "0.3.0" };
    private static JsonObject Capabilities => new() { ["tools"] = new JsonObject() };
    private static string Instructions
    {
        get
        {
            const string worlds = "worlds, maps, tilesets, passage, depth, events, rooms and dungeons, the game's areas, texts and database", mods = "creatures, bosses, people, animations and spell effects (a mod project, art in .aseprite)";
            string half = Settings.Half;
            return (half switch { "mod" => $"Makes {mods} for Triforge. ", "world" => $"Runs the GD Editor for Triforge: {worlds}. ", _ => $"Runs the whole GD Editor for Triforge: {worlds}; and makes {mods}. A mod adds to the game as it is; a world is a game of one's own, or the game's world changed. " })
                + $"Start with project_create or project_open, read the guide tool once (topics: {half switch { "mod" => "loop, drawing, creatures, effects", "world" => "world, build, drawing", _ => "loop, drawing, creatures, effects, world, build" }}), draw with sprite_draw, LOOK at sprite_preview after every change and correct what is weak. Every write in the project can be taken back with project_undo. "
                + (half == "world" ? "" : "For a mod: then creature_set / effect_set, place, validate, play, and mod_build with package: true for the one file the person plays and shares. What no tool makes is written in C#: code_get, code_set. ")
                + (half == "mod" ? "" : "For a world: world_create or world_open, map_set, the ground with generate (the editor's own terrain, villages, dungeons, caves and brushes: call it with nothing first) or with art of its own (tileset_set, map_tiles or tiles_paint, depth_set), event_set, look_set, room_set, file_add (own music, sounds, pictures); LOOK at world_picture after every change, then world_check and world_play; world_undo takes back. What no tool names is reached with editor_look, editor_read and editor_do. ")
                + Setup.Hint();
        }
    }

    public static JsonObject Answer(string line)
    {
        JsonObject q;
        try { q = JsonNode.Parse(line) as JsonObject; }
        catch (JsonException e) { return Error(null, -32700, "not JSON: " + e.Message); }
        if (q == null) return Error(null, -32600, "a request is one JSON object");
        JsonNode id = null;
        try
        {
        id = q["id"]?.DeepClone();
        string method = q["method"] is JsonValue mv && mv.TryGetValue(out string m) ? m : null;
        if (id == null) return null;   // a notification: nothing to say
        if (method == null) return Error(id, -32600, "no method");
        var p = q["params"] as JsonObject ?? new JsonObject();
        string asked = (string)(p["_meta"] as JsonObject)?[VersionKey];
        bool modern = asked != null || method == "server/discover";
        if (asked != null && asked != Modern)
            return Error(id, -32022, "Unsupported protocol version", new JsonObject { ["supported"] = new JsonArray(Modern), ["requested"] = asked });
            JsonObject result;
            switch (method)
            {
                case "initialize":
                    string want = (string)p["protocolVersion"];
                    result = new() { ["protocolVersion"] = kLegacy.Contains(want) ? want : kLegacy[0], ["capabilities"] = Capabilities, ["serverInfo"] = Info, ["instructions"] = Instructions };
                    break;
                case "server/discover":
                    result = new() { ["supportedVersions"] = new JsonArray(Modern), ["capabilities"] = Capabilities, ["instructions"] = Instructions, ["ttlMs"] = 3600000, ["cacheScope"] = "private" };
                    break;
                case "ping": result = new(); break;
                case "tools/list":
                    result = new() { ["tools"] = new JsonArray(Toolbox.Loaded.Select(t => (JsonNode)t.Describe()).ToArray()) };
                    if (modern) { result["ttlMs"] = 3600000; result["cacheScope"] = "private"; }
                    break;
                case "tools/call":
                    var tool = Toolbox.All.FirstOrDefault(t => t.Name == (string)p["name"]);
                    if (tool == null) return Error(id, -32602, $"Unknown tool: {p["name"]}");
                    var meta = p["_meta"] as JsonObject;
                    if (Settings.World != null) { if ((string)meta?[Bridge.WorldLink.ProjectKey] is { } open && !(Project.IsOpen && Project.Folder == open)) Project.Open(open); }   // (opened after the world)
                    else Progress.Begin(meta?["progressToken"], tool.Name);
                    try { result = tool.Call(p["arguments"] as JsonObject ?? new JsonObject()); }
                    finally { Progress.End(); }
                    break;
                default: return Error(id, -32601, "Method not found: " + method);
            }
            if (modern) { result["resultType"] = "complete"; result["_meta"] = new JsonObject { ["io.modelcontextprotocol/serverInfo"] = Info }; }
            return new() { ["jsonrpc"] = "2.0", ["id"] = id, ["result"] = result };
        }
        catch (Exception e) { return Error(id, -32603, e.Message); }
    }

    private static JsonObject Error(JsonNode id, int code, string message, JsonNode data = null)
    {
        var e = new JsonObject { ["code"] = code, ["message"] = message };
        if (data != null) e["data"] = data;
        return new() { ["jsonrpc"] = "2.0", ["id"] = id, ["error"] = e };
    }
}

/// <summary>A mistake of the caller's, told as it is (no stack).</summary>
internal sealed class ToolException(string message) : Exception(message);

/// <summary>What a tool gives back: text, and pictures the caller can look at.</summary>
internal sealed class Answer
{
    public readonly JsonArray Content = new();
    public Answer(string text = null) { if (text != null) Text(text); }
    public Answer Text(string text) { Content.Add(new JsonObject { ["type"] = "text", ["text"] = text }); return this; }
    public Answer Picture(byte[] bytes, string mime = "image/png") { Content.Add(new JsonObject { ["type"] = "image", ["data"] = Convert.ToBase64String(bytes), ["mimeType"] = mime }); return this; }
    public static implicit operator Answer(string text) => new(text);
}

/// <summary>An argument of a tool. Kind: string, integer, number, boolean, object, array; a "?" after it: not required.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true)]
internal sealed class ArgAttribute(string name, string kind, string help) : Attribute
{
    public string Name => name;
    public string Kind => kind.TrimEnd('?');
    public bool Required => !kind.EndsWith('?');
    public string Help => help;
    public string[] OneOf { get; init; }
}

[AttributeUsage(AttributeTargets.Method)]
internal sealed class ToolAttribute(string name, string help) : Attribute
{
    public string Name => name;
    public string Help => help;
    public bool ReadOnly { get; init; }
    /// <summary>A tool of the world open: run by the editor that holds it (Bridge/WorldLink).</summary>
    public bool World { get; init; }
    /// <summary>Only for mods ("mod") or only for worlds ("world": all with World too); null: for both. The config's "tools" loads one half.</summary>
    public string Half { get; init; }
}

/// <summary>A tool: a static method (Args) → Answer, described by its attributes.</summary>
internal sealed class Tool(ToolAttribute about, ArgAttribute[] args, Func<Args, Answer> run)
{
    public string Name => about.Name;
    public bool Loaded => Settings.World != null || Settings.Half is not ("mod" or "world") || (about.World ? "world" : about.Half) is not { } half || half == Settings.Half;

    public JsonObject Describe()
    {
        var properties = new JsonObject();
        foreach (var a in args)
        {
            var d = new JsonObject { ["description"] = a.Help };
            if (a.Kind != "any") d["type"] = a.Kind;
            if (a.Kind == "array") d["items"] = new JsonObject();
            if (a.OneOf != null) d["enum"] = new JsonArray(a.OneOf.Select(x => (JsonNode)x).ToArray());
            properties[a.Name] = d;
        }
        var schema = new JsonObject { ["type"] = "object", ["properties"] = properties, ["additionalProperties"] = false };
        if (args.Any(a => a.Required)) schema["required"] = new JsonArray(args.Where(a => a.Required).Select(a => (JsonNode)a.Name).ToArray());
        return new()
        {
            ["name"] = Name, ["description"] = about.Help, ["inputSchema"] = schema,
            ["annotations"] = new JsonObject { ["readOnlyHint"] = about.ReadOnly, ["destructiveHint"] = Name is "editor_export" or "project_undo" or "part_delete" or "sprite_delete" or "map_delete" or "event_delete" or "place_delete", ["openWorldHint"] = false },
        };
    }

    public JsonObject Call(JsonObject given)
    {
        try
        {
            if (Settings.World == null) Setup.NeedAny();
            if (!Loaded) throw new ToolException($"{Name} is not loaded: the config says \"tools\": \"{Settings.Half}\". The person takes that line out and starts the AI app again to have all tools.");
            foreach (var (k, v) in given)
            {
                var a = args.FirstOrDefault(x => x.Name == k) ?? throw new ToolException($"{Name} has no argument \"{k}\" (it takes: {string.Join(", ", args.Select(x => x.Name))})");
                if (v != null && !Fits(a.Kind, v)) throw new ToolException($"{Name}: \"{k}\" is not {(a.Kind is "integer" or "object" or "array" ? "an" : "a")} {a.Kind}");
                if (a.OneOf != null && v != null && !a.OneOf.Contains((string)v)) throw new ToolException($"{Name}: \"{k}\" is one of {string.Join(", ", a.OneOf)}");
            }
            foreach (var a in args)
                if (a.Required && given[a.Name] == null) throw new ToolException($"{Name} needs \"{a.Name}\": {a.Help}");
            if (about.World && Settings.World == null) return Bridge.WorldLink.Call(Name, given);
            Project.Begin(Name);
            var answer = run(new Args(given));
            Project.End();
            return new() { ["content"] = answer.Content, ["isError"] = false };
        }
        catch (Exception e)
        {
            var x = e is TargetInvocationException or AggregateException ? e.InnerException ?? e : e;
            string back = Project.RollBack();
            bool plain = x is ToolException or FormatException or InvalidDataException or JsonException;
            if (!plain) Console.Error.WriteLine(x);
            return new() { ["content"] = new Answer((plain ? x.Message : $"{x.GetType().Name}: {x.Message}") + back).Content, ["isError"] = true };
        }
    }

    private static bool Fits(string kind, JsonNode v) => kind switch
    {
        "any" => true,
        "object" => v is JsonObject,
        "array" => v is JsonArray,
        "string" => v.GetValueKind() == JsonValueKind.String,
        "boolean" => v.GetValueKind() is JsonValueKind.True or JsonValueKind.False,
        "integer" => v.GetValueKind() == JsonValueKind.Number && v.AsValue().TryGetValue(out double d) && d == Math.Floor(d),
        _ => v.GetValueKind() == JsonValueKind.Number,
    };
}

/// <summary>The arguments of a call.</summary>
internal readonly struct Args(JsonObject o)
{
    public JsonObject Raw => o;
    public JsonNode this[string name] => o[name];
    public bool Has(string name) => o[name] != null;
    public string Text(string name, string without = null) => (string)o[name] ?? without;
    public int Int(string name, int without = 0) => o[name] is { } v ? (int)v.AsValue().GetValue<double>() : without;
    public double Number(string name, double without = 0) => o[name] is { } v ? v.AsValue().GetValue<double>() : without;
    public bool Flag(string name, bool without = false) => o[name] is { } v ? (bool)v : without;
    public JsonArray List(string name) => o[name] as JsonArray;
    public JsonObject Object(string name) => o[name] as JsonObject;
}

internal static class Toolbox
{
    public static IEnumerable<Tool> Loaded => All.Where(t => t.Loaded);
    public static readonly List<Tool> All = typeof(Toolbox).Assembly.GetTypes()
        .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.NonPublic | BindingFlags.Public))
        .Select(m => (Method: m, About: m.GetCustomAttribute<ToolAttribute>())).Where(x => x.About != null)
        .OrderBy(x => x.About.Name, StringComparer.Ordinal)
        .Select(x => new Tool(x.About, x.Method.GetCustomAttributes<ArgAttribute>().ToArray(), x.Method.CreateDelegate<Func<Args, Answer>>())).ToList();
}
