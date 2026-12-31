using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace GdeMcp;

/// <summary>Events: people, doors, signs, chests, scenes; common events; the names of switches and variables.</summary>
internal static class EventTools
{
    private static Triforge.Editor.Views.MainWindow W => WorldHost.W;

    [Tool("event_commands", "Every command an event can run, with its numbers and text, from the editor itself; and what a page can be set to.", ReadOnly = true)]
    [Arg("group", "string?", "one group only (Messages, Flow, Game progress, Link, The world, Places & sprites, Movement, Enemy actions, ..., Sound & screen)")]
    [Arg("op", "string?", "one command only")]
    internal static Answer Commands(Args a)
    {
        var o = new StringBuilder();
        if (!a.Has("group") && !a.Has("op"))
            o.Append("A command: [\"op\", numbers..., \"text\"], in order; left out numbers have the default. Blocks: [\"if\", ...] [\"else\"] [\"end\"]; [\"choices\", \"Question\\nYes\\nNo\"] [\"when\", 0] ... [\"when\", 1] ... [\"end\"]; [\"loop\"] [\"end\"].\n"
                + "A PAGE (the last whose conditions hold is the one shown):\n" + Fields(typeof(EventPage)) + "\nCOMMANDS\n");
        foreach (var g in EventCommands.All.Where(k => (a.Text("op") is not { } op || k.Op == op) && (a.Text("group") is not { } gr || k.Group.Equals(gr, StringComparison.OrdinalIgnoreCase))).GroupBy(k => k.Group))
        {
            o.Append($"\n{g.Key}\n");
            foreach (var k in g)
                o.Append($"{k.Op}: {k.Name}. {k.Help}{(k.Params.Length > 0 ? " [" + string.Join("; ", k.Params.Select(p => $"{p.Label}{(p.Kind == ParamKind.Number ? "" : $" ({p.Kind})")} {p.Min}..{p.Max}={p.Default}")) + "]" : "")}{(k.TextLabel != null ? $" + text: {k.TextLabel}" : "")}\n");
        }
        if (a.Text("op") is null or "if") o.Append("\nif: first number, what is asked: " + string.Join(", ", EventCommands.IfKinds.Select((x, i) => $"{i} {x}")) + "\n");
        if (a.Text("op") is null or "sound") o.Append("sound: by name, [\"sound\", \"DoorOpen\"]: " + SoundNames + "\n");
        if (a.Text("op") is null or "transfer") o.Append("transfer: kind 0 an area, 1 a game entrance, 2 a room, 3 a map of the project's own; facing 0 as he is, 1 up, 2 down, 3 left, 4 right; fade 1.\n");
        return o.ToString();
    }

    private static string Fields(Type t)
    {
        var d = Activator.CreateInstance(t);
        return string.Join("\n", t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite).Select(p =>
        {
            var u = Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType;
            string kind = u.IsEnum ? string.Join("/", Enum.GetNames(u)) : u == typeof(int) ? "number" : u == typeof(bool) ? "true/false" : u == typeof(string) ? "text" : p.PropertyType.IsGenericType ? "list" : u.Name;
            return $"  {p.Name}: {kind}{(p.GetValue(d) is { } v and not System.Collections.ICollection && $"{v}" != "" ? $" (={v})" : "")}";
        }));
    }

    [Tool("event_get", "Events as JSON (as event_set takes them), a short list of them, or the common events and the names of switches and variables.", ReadOnly = true, World = true)]
    [Arg("map", "any?", "a map's number or name, \"area:2C\", \"room:104\"")]
    [Arg("ids", "array?", "these only, in full")]
    [Arg("common", "boolean?", "true: the common events, switches and variables")]
    internal static Answer Get(Args a)
    {
        var b = JsonNode.Parse(W.RemoteBook.ToJson()).AsObject();
        if (a.Flag("common")) return new JsonObject { ["Common"] = b["Common"]?.DeepClone() ?? new JsonArray(), ["Switches"] = b["Switches"]?.DeepClone(), ["Variables"] = b["Variables"]?.DeepClone() }.ToJsonString(Project.Indented);
        var ids = a.List("ids")?.Select(x => (int)x).ToHashSet();
        string key = a.Has("map") ? WorldTools.EventKey(a["map"]) : null;
        var l = (b["Events"] as JsonArray ?? new()).Where(e => (ids == null || ids.Contains((int?)e["Id"] ?? 0)) && (key == null || (string)e["Map"] == key)).ToList();
        if (ids != null) return new JsonArray(l.Select(e => e.DeepClone()).ToArray()).ToJsonString(Project.Indented);
        return l.Count == 0 ? "No events." : string.Join("\n", l.Select(e =>
        {
            var ev = W.RemoteBook.Events.First(x => x.Id == (int)e["Id"]);
            return $"{ev.Id} \"{ev.Name}\" {ev.Map} {ev.X},{ev.Y}: " + string.Join(" | ", ev.Pages.Select(p => $"{p.Trigger}{(p.Sprite >= 0 ? $", sprite {p.Sprite:X2}{(p.EnemyVariant > 0 ? $" own look {p.EnemyVariant}" : "")}" : "")}, {p.Commands.Count} commands{(p.Commands.Count > 0 ? ": " + string.Join("; ", p.Commands.Take(4).Select(c => EventCommands.Describe(c, W.RemoteBook))) : "")}"));
        }));
    }

    // names as the book writes them, whatever the case; an unknown one is told
    private static JsonObject Proper(JsonObject o, Type t, string what)
    {
        var all = t.GetProperties(BindingFlags.Public | BindingFlags.Instance).Where(p => p.CanWrite).ToList();
        var r = new JsonObject();
        foreach (var (k, v) in o)
        {
            var p = all.FirstOrDefault(x => x.Name.Equals(k, StringComparison.OrdinalIgnoreCase)) ?? throw new ToolException($"{what} has no \"{k}\": {string.Join(", ", all.Select(x => x.Name))}");
            r[p.Name] = v?.DeepClone();
        }
        return r;
    }

    private static string SoundNames => string.Join(", ", Enum.GetNames<SoundEffect>());

    private static int? Named(ParamKind kind, string name) => kind == ParamKind.Sound
        ? Enum.TryParse<SoundEffect>(name, true, out var s) && Enum.IsDefined(s) ? (int)s : null
        : Enum.TryParse<MusicTrack>(name, true, out var m) && Enum.IsDefined(m) ? (int)m : null;

    /// <summary>A sound the game can play: its channel (1, 2) times 256 and its id there. Any other number stops the event with an error.</summary>
    internal static bool IsSound(int v) => (v >> 8) is 1 or 2 && (v & 0xff) is >= 1 and <= 0x3f;

    private static JsonArray CommandList(JsonNode v, string what)
    {
        var r = new JsonArray();
        int n = 0, depth = 0;
        foreach (var c in v as JsonArray ?? throw new ToolException($"{what}: Commands is a list"))
        {
            n++;
            string op; var numbers = new List<int>(); var text = new List<string>();
            if (c is JsonArray l)
            {
                op = l.Count > 0 ? (string)l[0] : null;
                foreach (var x in l.Skip(1)) if (x?.GetValueKind() == JsonValueKind.Number) numbers.Add((int)x); else if (x?.GetValueKind() is JsonValueKind.True or JsonValueKind.False) numbers.Add((bool)x ? 1 : 0); else text.Add((string)x);
            }
            else if (c is JsonObject o)
            {
                var p = Proper(o, typeof(EventCommand), $"{what}, command {n}");
                op = (string)p["Op"];
                numbers.AddRange((p["N"] as JsonArray)?.Select(x => (int)x) ?? Array.Empty<int>());
                if ((string)p["T"] is { } t) text.Add(t);
            }
            else throw new ToolException($"{what}, command {n}: [\"op\", numbers..., \"text\"]");
            var kind = EventCommands.Kind(op);
            if (kind == null && !EventCommands.BlockParts.Contains(op)) throw new ToolException($"{what}, command {n}: no command \"{op}\" (event_commands lists them)");
            if (kind?.OpensBlock == true) depth++;
            if (op == "end" && --depth < 0) throw new ToolException($"{what}, command {n}: an \"end\" with no block");
            // a sound or a piece of music by its name, where the command has no text of its own for it
            if (kind?.Params is { Length: > 0 } ps && ps[0].Kind is ParamKind.Sound or ParamKind.Music && numbers.Count == 0 && text.Count == 1 && Named(ps[0].Kind, text[0]) is int named) { numbers.Add(named); text.Clear(); }
            if (kind != null) for (int i = numbers.Count; i < kind.Params.Length; i++) numbers.Add(kind.Params[i].Default);
            if (kind != null) for (int i = 0; i < kind.Params.Length; i++)
                if (kind.Params[i].Kind == ParamKind.Sound && !IsSound(numbers[i])) throw new ToolException($"{what}, command {n}: {(text.Count > 0 ? $"\"{text[0]}\"" : numbers[i])} is no sound. [\"sound\", \"DoorOpen\"], or its number (533): {SoundNames}");
            r.Add(new JsonObject { ["Op"] = op, ["N"] = new JsonArray(numbers.Select(x => (JsonNode)x).ToArray()), ["T"] = string.Join("\n", text) });
        }
        if (depth != 0) throw new ToolException($"{what}: {depth} block(s) without \"end\"");
        return r;
    }

    [Tool("event_set", "Makes events or changes them (one step to undo). A new event has no id; with an id, what is given replaces what it has. Read event_commands once first.", World = true)]
    [Arg("events", "array", "[{\"id\": n?, \"map\": MAP, \"x\": n, \"y\": n, \"name\": \"..\", \"pages\": [PAGE...]}]; or \"quick\": person, sign, chest, door, enemy, touchreaction (the editor's ready-made one) with \"pages\" left out. PAGE: {\"Trigger\": \"Action\", \"Sprite\": n, \"EnemyVariant\": n, \"Move\": \"Route\", \"Route\": [..], \"Commands\": [[\"text\", \"Hello\"], ...]}. A door: Trigger Touch, [\"sound\", 21], [\"transfer\", 3, MAP, X, Y, 1, 1]")]
    internal static Answer Set(Args a)
    {
        var l = new List<(JsonObject E, string Quick)>();
        foreach (var x in a.List("events"))
        {
            var o = x as JsonObject ?? throw new ToolException("events: objects");
            string quick = (string)o["quick"];
            var e = Proper(new JsonObject(o.Where(p => !p.Key.Equals("quick", StringComparison.OrdinalIgnoreCase)).Select(p => KeyValuePair.Create(p.Key, p.Value?.DeepClone()))), typeof(ScriptEvent), "an event");
            string what = $"event \"{(string)e["Name"] ?? $"{e["Id"]}"}\"";
            if (e["Map"] != null) e["Map"] = WorldTools.EventKey(e["Map"]);
            if (e["Pages"] is JsonArray pages)
                e["Pages"] = new JsonArray(pages.Select((p, i) =>
                {
                    var g = Proper(p as JsonObject ?? throw new ToolException($"{what}: a page is an object"), typeof(EventPage), $"{what}, page {i + 1}");
                    if (g["Commands"] is { } c) g["Commands"] = CommandList(c, $"{what}, page {i + 1}");
                    return (JsonNode)g;
                }).ToArray());
            l.Add((e, quick));
        }
        var made = new List<string>();
        WorldHost.Run(() => W.RemoteEvents(l.Count == 1 ? "An event" : $"{l.Count} events", book =>
        {
            foreach (var (e, quick) in l)
            {
                int id = (int?)e["Id"] ?? 0;
                var old = id == 0 ? null : book.Events.FirstOrDefault(v => v.Id == id) ?? throw new ToolException($"no event {id}");
                var json = old == null ? new JsonObject() : JsonNode.Parse(new EventBook { Events = { old } }.ToJson())["Events"][0].AsObject();
                foreach (var (k, v) in e) json[k] = v?.DeepClone();
                json.Remove("Id");
                ScriptEvent now;
                try { now = EventBook.FromJson(new JsonObject { ["Events"] = new JsonArray(json.DeepClone()) }.ToJsonString()).Events[0]; }
                catch (JsonException x) { throw new ToolException($"event \"{(string)e["Name"] ?? $"{id}"}\": {x.Message}"); }
                now.Id = old?.Id ?? book.NewEventId();
                if (string.IsNullOrEmpty(now.Map)) throw new ToolException("an event needs a map");
                var m = now.Map.StartsWith("map:") ? W.World.Map(Convert.ToInt32(now.Map[4..], 16)) : null;
                if (m != null && (now.X < 0 || now.Y < 0 || now.X >= m.Width || now.Y >= m.Height)) throw new ToolException($"event \"{now.Name}\": {now.X},{now.Y} is outside the map ({m.Width} x {m.Height})");
                if (quick != null && e["Pages"] == null)
                {
                    string name = now.Name;
                    Triforge.Editor.Views.MainWindow.MakeQuick(now, quick, now.Map.StartsWith("room:"), Convert.ToInt32(now.Map[(now.Map.IndexOf(':') + 1)..], 16), m);
                    if (!string.IsNullOrEmpty(name)) now.Name = name;
                }
                if (old == null) book.Events.Add(now); else book.Events[book.Events.IndexOf(old)] = now;
                made.Add($"{now.Id} \"{now.Name}\" {now.Map} {now.X},{now.Y}");
            }
        }));
        return string.Join("\n", made);
    }

    [Tool("event_delete", "Deletes events, or common events.", World = true)]
    [Arg("ids", "array", "their numbers")]
    [Arg("common", "boolean?", "true: common events")]
    internal static Answer Delete(Args a)
    {
        var ids = a.List("ids").Select(x => (int)x).ToHashSet();
        int n = 0;
        WorldHost.Run(() => W.RemoteEvents($"Delete {ids.Count} event(s)", b => n = a.Flag("common") ? b.Common.RemoveAll(c => ids.Contains(c.Id)) : b.Events.RemoveAll(e => ids.Contains(e.Id))));
        return $"{n} deleted.";
    }

    [Tool("common_set", "Common events (commands any event can call, or that run by themselves while a switch is on), and the names of switches and variables.", World = true)]
    [Arg("events", "array?", "[{\"id\": n?, \"name\": \"..\", \"trigger\": \"Call\"/\"Autorun\"/\"Parallel\", \"switch\": n, \"commands\": [...]}]")]
    [Arg("switches", "object?", "{\"1\": \"The gate is open\"}")]
    [Arg("variables", "object?", "{\"1\": \"Mushrooms found\"}")]
    internal static Answer CommonSet(Args a)
    {
        var made = new List<string>();
        WorldHost.Run(() => W.RemoteEvents("Common events and names", b =>
        {
            foreach (var x in a.List("events") ?? new())
            {
                var e = Proper(x as JsonObject ?? throw new ToolException("events: objects"), typeof(CommonEvent), "a common event");
                if (e["Commands"] is { } c) e["Commands"] = CommandList(c, $"common event \"{e["Name"]}\"");
                int id = (int?)e["Id"] ?? 0;
                var old = id == 0 ? null : b.Common.FirstOrDefault(v => v.Id == id) ?? throw new ToolException($"no common event {id}");
                var json = old == null ? new JsonObject() : JsonNode.Parse(new EventBook { Common = { old } }.ToJson())["Common"][0].AsObject();
                foreach (var (k, v) in e) json[k] = v?.DeepClone();
                json.Remove("Id");
                var now = EventBook.FromJson(new JsonObject { ["Common"] = new JsonArray(json.DeepClone()) }.ToJsonString()).Common[0];
                now.Id = old?.Id ?? b.NewCommonId();
                if (old == null) b.Common.Add(now); else b.Common[b.Common.IndexOf(old)] = now;
                made.Add($"{now.Id} \"{now.Name}\"");
            }
            void Names(string arg, List<string> to)
            {
                foreach (var (k, v) in a.Object(arg) ?? new())
                {
                    int n = int.TryParse(k, out int i) && i is > 0 and < 10000 ? i : throw new ToolException($"{arg}: a number from 1");
                    while (to.Count < n) to.Add("");
                    to[n - 1] = (string)v ?? "";
                }
            }
            Names("switches", b.Switches);
            Names("variables", b.Variables);
        }));
        return made.Count > 0 ? string.Join("\n", made) : "Done.";
    }
}
