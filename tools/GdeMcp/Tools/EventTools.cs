using System.Reflection;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using System.Text.RegularExpressions;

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
            o.Append("A command: [\"op\", numbers..., \"text\"], in order; left out numbers have the default. A number that stands for a choice may be its name ([\"item\", \"Lamp\"]): event_commands with op lists them. Blocks: [\"if\", ...] [\"else\"] [\"end\"]; [\"choices\", \"Question\\nYes\\nNo\"] [\"when\", 0] ... [\"when\", 1] ... [\"end\"]; [\"loop\"] [\"end\"].\n"
                + "A PAGE (the last whose conditions hold is the one shown):\n" + Fields(typeof(EventPage)) + "\nCOMMANDS\n");
        foreach (var g in EventCommands.All.Where(k => (a.Text("op") is not { } op || k.Op == op) && (a.Text("group") is not { } gr || k.Group.Equals(gr, StringComparison.OrdinalIgnoreCase))).GroupBy(k => k.Group))
        {
            o.Append($"\n{g.Key}\n");
            foreach (var k in g)
                o.Append($"{k.Op}: {k.Name}. {k.Help}{(k.Params.Length > 0 ? " [" + string.Join("; ", k.Params.Select(p => $"{p.Label}{(p.Kind == ParamKind.Number ? "" : $" ({p.Kind})")} {p.Min}..{p.Max}={p.Default}")) + "]" : "")}{(k.TextLabel != null ? $" + text: {k.TextLabel}" : "")}\n");
        }
        string one = a.Text("op");
        if (one != null && o.Length == 0) throw new ToolException($"There is no command \"{one}\"{Choices.Meant(one, EventCommands.All.Select(k => k.Op))} event_commands without op lists them.");
        if (one != null) o.Append(Choices.Tell(EventCommands.Kind(one)));
        else if (!a.Has("group") || a.Text("group").Equals("Flow", StringComparison.OrdinalIgnoreCase)) o.Append("\n" + Choices.TellIf() + "\n");
        if (one is null or "sound" && !a.Has("group")) o.Append("sound: by name, [\"sound\", \"DoorOpen\"]" + (one == null ? ": game_list, sounds\n" : "\n"));
        if (one is null or "transfer") o.Append("transfer: [\"transfer\", \"map:House\", x, y, \"up\", \"fade\"]; \"area:2C\", \"room:104\" (hexadecimal) or \"entrance:NAME\" the same way. In numbers: kind 0 an area, 1 an entrance, 2 a room, 3 a map of the project's own, then its number (decimal), x, y, facing, fade.\n");
        if (one is null or "route") o.Append(RouteHelp + "\n");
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

    /// <summary>A sound the game can play: its channel (1, 2) times 256 and its id there. Any other number stops the event with an error.</summary>
    internal static bool IsSound(int v) => (v >> 8) is 1 or 2 && (v & 0xff) is >= 1 and <= 0x3f;

    // ---------------------------------------------------------------- routes

    internal static readonly string RouteHelp = "route, and a page's Route: one step a line (one tile each): " + string.Join(", ", EventRoute.Kinds.Select(k => (k.Numbers == 0 ? k.Words : k.Words.Replace("{0}", $"{k.Min}..{k.Max}").Replace("{1}", $"{k.Min}..{k.Max}")) + (k.ForLink ? "" : "*"))) + ". (* not for Link)";

    /// <summary>A route's steps as the game reads them; several in one line are taken apart where that can only mean one thing.</summary>
    internal static List<string> Route(IEnumerable<string> lines, bool link, string what, bool asWritten = false)
    {
        var r = new List<string>();
        foreach (string line in lines.Where(x => !string.IsNullOrWhiteSpace(x)))
        {
            var w = Regex.Matches(line, @"[A-Za-z]+|-?\d+|[^\sA-Za-z\d,;]+").Select(m => m.Value).ToList();
            var steps = new List<string>();
            int i = 0;
            while (i < w.Count)
            {
                // the longest step that begins here: "Face up" before "Face", "Up"
                var k = EventRoute.Kinds.Where(x => Head(x) is var h && h.Length <= w.Count - i && h.Select((s, j) => s.Equals(w[i + j], StringComparison.OrdinalIgnoreCase)).All(b => b)).OrderByDescending(x => Head(x).Length).FirstOrDefault();
                if (k == null) throw new ToolException($"{what}: \"{string.Join(" ", w.Skip(i))}\" is no step{(steps.Count > 0 ? $" (after \"{steps[^1]}\"; a step is one tile, without a number)" : Choices.Meant(w[i], EventRoute.Kinds.Select(x => string.Join(" ", Head(x)))).TrimEnd('.'))}. {RouteHelp}");
                i += Head(k).Length;
                var n = new List<int>();
                while (n.Count < k.Numbers && i < w.Count && int.TryParse(w[i], out int v)) { n.Add(v); i++; }
                if (n.FirstOrDefault(v => v < k.Min || v > k.Max, k.Min) is var far && (far < k.Min || far > k.Max)) throw new ToolException($"{what}: {EventRoute.Write(k, n[0], n.Count > 1 ? n[1] : 0)}: {k.Min} to {k.Max}");
                while (n.Count < 2) n.Add(k.Default);
                if (link && !k.ForLink) throw new ToolException($"{what}: Link does not take the step \"{EventRoute.Write(k, n[0], n[1])}\" (only an event does). {RouteHelp}");
                steps.Add(EventRoute.Write(k, n[0], n[1]));
            }
            if (asWritten && EventRoute.Read(line) == null) throw new ToolException($"{what}: the game skips \"{line}\"; written a step a line it is {string.Join(", ", steps.Select(x => $"\"{x}\""))}");
            r.AddRange(steps);
        }
        return r;
    }
    private static string[] Head(EventRoute.StepKind k) => k.Words.Split(' ').Where(x => x[0] != '{').ToArray();

    // ---------------------------------------------------------------- commands

    // the commands that take a text though their list does not say so
    private static bool TakesText(CommandKind k) => k == null || k.TextLabel != null || k.Op is "if" or "chest" or "boss" or "stamp" or "look" or "picture" or "musicfile" or "soundfile";

    /// <summary>Where a transfer leads, in words.</summary>
    private static string Leads(int kind, int id) => kind switch
    {
        0 => $"area {id:X2} \"{MapCatalog.AreaName(id)}\"", 1 => $"entrance {id} \"{Events.EntranceName(id)}\"", 2 => $"room {id:X}{(W.RemoteHasRoom(id) ? $" \"{MapCatalog.Title(id)}\"" : ", which is not there")}",
        _ => W.World.Map(id) is { } m ? $"map {id} \"{m.Name}\"" : $"map {id}, which is not there ({string.Join(", ", W.World.Maps.Select(x => $"{x.Id} {x.Name}"))})",
    };

    // ["transfer", "map:House", x, y, "up", "fade"]; [3, "House", ...]; [2, 631, ...]
    private static List<JsonNode> Place(List<JsonNode> l, List<string> notes, string what)
    {
        string S(int i) => l.Count > i && l[i]?.GetValueKind() == JsonValueKind.String ? (string)l[i] : null;
        var kinds = Choices.Of(EventCommands.Kind("transfer"), 0, null);
        int kind = S(0) is { } k0 ? kinds.Find(k0) ?? -1 : l.Count > 0 && l[0]?.GetValueKind() == JsonValueKind.Number ? (int)l[0] : 0, at = S(0) != null && kind < 0 ? 0 : 1;
        if (S(at) is not { } s)
        {
            // a number: said where it leads, if it may have been meant as the hexadecimal number the other tools take
            if (l.Count > 1 && l[1]?.GetValueKind() == JsonValueKind.Number && kind is 0 or 2 && (int)l[1] is > 9 and var n && Choices.Number("0x" + n) is { } other && (kind == 2 ? W.RemoteHasRoom(other) : other < 0xa0))
                notes?.Add($"{what} leads to {Leads(kind, n)}, as {n} is read as decimal. If {(kind == 2 ? "room" : "area")} {other:X} was meant: [\"transfer\", \"{(kind == 2 ? "room" : "area")}:{other:X2}\", x, y, ...].");
            else if (l.Count > 1 && l[1]?.GetValueKind() == JsonValueKind.Number && (kind == 3 && W.World.Map((int)l[1]) == null || kind == 2 && !W.RemoteHasRoom((int)l[1]))) notes?.Add($"{what} leads to {Leads(kind, (int)l[1])}.");
            if (notes == null && kind == 3 && l.Count > 1 && W.World.Map((int)l[1]) == null) throw new ToolException($"it leads to {Leads(3, (int)l[1])}");
            return l;
        }
        int id;
        if (s.StartsWith("entrance:", StringComparison.OrdinalIgnoreCase) || at == 1 && kind == 1)
        {
            string e = s[(s.IndexOf(':') + 1)..];
            (kind, id) = (1, Choices.Number(e) ?? Choices.Entrances.Find(e) ?? throw new ToolException($"there is no entrance \"{e}\"{Choices.Meant(e, Choices.Entrances.All.Select(x => x.Name))} game_list, entrances, has them."));
        }
        else
        {
            if (at == 1 && !s.Contains(':') && kind is 0 or 2) s = (kind == 0 ? "area:" : "room:") + s;
            MapKind to;
            (to, id) = WorldTools.MapOf(s);
            kind = to == MapKind.Field ? 3 : to == MapKind.Room ? 2 : 0;
        }
        return l.Skip(at + 1).Prepend(id).Prepend(kind).ToList();
    }

    // a file an event shows or plays: its name in the game data's folder; one of the person's own is taken in
    private static string File_(string given, string sub, string[] ends, bool take)
    {
        if (string.IsNullOrWhiteSpace(given)) throw new ToolException($"which file? [\"op\", numbers..., \"FILE\"]{There(sub)}");
        if (!ends.Contains(Path.GetExtension(given).ToLowerInvariant())) throw new ToolException($"\"{given}\": a file ending in {string.Join(", ", ends)} is wanted{There(sub)}");
        if (W.EventFile(sub, given) != null && Path.GetFileName(given) == given) return given;
        if (!take || Checks.Own(given) is not { } own) throw new ToolException($"there is no file \"{given}\" in the world's {sub}{There(sub)}. Give the path of a file of your own from the server's root ({Settings.Root}): it is taken in");
        string name = Path.GetFileName(own);
        W.EventFiles[sub + "/" + name] = File.ReadAllBytes(own);
        return name;
    }

    private static string There(string sub)
    {
        string dir = Path.Combine(W.RemoteFolder, GameDatabase.PicturesFolder, sub);
        var l = (Directory.Exists(dir) ? Directory.GetFiles(dir).Select(Path.GetFileName) : []).Concat(W.EventFiles.Keys.Where(k => k.StartsWith(sub + "/")).Select(k => k[(sub.Length + 1)..])).Distinct().ToList();
        return $" (there: {(l.Count == 0 ? "none" : string.Join(", ", l.Take(30)))})";
    }

    /// <summary>A list of commands as the book has it: names made numbers, left out ones the default. What the game would skip or stumble over is refused (or told to <paramref name="wrong"/>, by the command's number).</summary>
    internal static JsonArray CommandList(JsonNode v, string what, List<string> notes = null, Action<int, string> wrong = null, bool blocks = true)
    {
        var r = new JsonArray();
        int n = 0, depth = 0;
        void Bad(string text) { if (wrong == null) throw new ToolException($"{what}, command {n}: {text}"); wrong(n, text); }
        foreach (var c in v as JsonArray ?? throw new ToolException($"{what}: Commands is a list"))
        {
            n++;
            try
            {
                var (made, kind) = One(c, notes, $"{what}{(what == "" ? "" : ", ")}command {n}");
                r.Add(made);
                if (!blocks) continue;
                if (kind?.OpensBlock == true) depth++;
                if ((string)made["Op"] == "end" && --depth < 0) { depth = 0; Bad("an \"end\" with no block"); }
            }
            catch (ToolException e) { if (wrong == null) throw new ToolException($"{what}, command {n}: {e.Message}"); wrong(n, e.Message); r.Add(c?.DeepClone()); }
        }
        if (depth != 0 && blocks) Bad($"{depth} block(s) without \"end\"");
        if (blocks)
            foreach (var (c, i) in r.Select((c, i) => (c as JsonObject, i + 1)))
                if ((string)c?["Op"] == "jump" && !r.Any(x => (string)(x as JsonObject)?["Op"] == "label" && (string)x["T"] == (string)c["T"])) { n = i; Bad($"jumps to \"{c["T"]}\", and there is no [\"label\", \"{c["T"]}\"] among these commands"); }
        return r;
    }

    private static (JsonObject Made, CommandKind Kind) One(JsonNode c, List<string> notes, string what)
    {
        string op, text = null; List<JsonNode> given;
        if (c is JsonArray l) { op = l.Count > 0 && l[0]?.GetValueKind() == JsonValueKind.String ? (string)l[0] : null; given = l.Skip(1).ToList(); }
        else if (c is JsonObject o)
        {
            var p = Proper(o, typeof(EventCommand), "a command");
            (op, text) = ((string)p["Op"], (string)p["T"]);
            given = (p["N"] as JsonArray)?.ToList() ?? new();
        }
        else throw new ToolException("[\"op\", numbers..., \"text\"]");
        var kind = EventCommands.Kind(op);
        if (kind == null && !EventCommands.BlockParts.Contains(op)) throw new ToolException($"no command \"{op}\"{Choices.Meant(op ?? "", EventCommands.All.Select(k => k.Op))} event_commands lists them");
        if (op == "transfer") given = Place(given, notes, what);

        var numbers = new List<int>(); var texts = new List<string>();
        if (!string.IsNullOrEmpty(text)) texts.Add(text);
        for (int i = 0; i < given.Count; i++)
            switch (given[i]?.GetValueKind())
            {
                case JsonValueKind.Number: numbers.Add(Choices.Number(given[i]) is { } d && d == Math.Floor(d) ? (int)d : throw new ToolException($"{given[i].ToJsonString()}: a whole number is wanted")); break;
                case JsonValueKind.True or JsonValueKind.False: numbers.Add((bool)given[i] ? 1 : 0); break;
                case JsonValueKind.String:
                    string s = (string)given[i];
                    if (kind != null && Named(kind, numbers, s, texts.Count > 0 || given.Skip(i + 1).Any(x => x?.GetValueKind() == JsonValueKind.String), given.Skip(i + 1).Any(x => x?.GetValueKind() == JsonValueKind.Number)) is { } v) numbers.Add(v); else texts.Add(s);
                    break;
                default: throw new ToolException("[\"op\", numbers..., \"text\"]");
            }
        int said = numbers.Count;
        if (kind != null) for (int i = numbers.Count; i < kind.Params.Length; i++) numbers.Add(kind.Params[i].Default);
        text = string.Join("\n", texts);
        if (kind != null) text = Look(kind, numbers, text, said, notes, what);
        return (new JsonObject { ["Op"] = op, ["N"] = new JsonArray(numbers.Select(x => (JsonNode)x).ToArray()), ["T"] = text }, kind);
    }

    // a text where a number is next: the number it names; null: it is the command's text
    private static int? Named(CommandKind k, List<int> n, string s, bool moreTexts, bool moreNumbers)
    {
        int i = n.Count;
        bool takes = TakesText(k);
        if (i >= (k.Op == "if" ? 5 : k.Params.Length)) return takes ? null : throw new ToolException($"{k.Op} has {k.Params.Length} numbers and no text: \"{s}\" is one too many");
        var all = Choices.Of(k, i, n);
        string label = k.Params[Math.Min(i, k.Params.Length - 1)].Label;
        // (["route", "Left"]: an event may be called so; the last text is the command's own)
        if (k.TextLabel != null && k.Params[i].Kind is ParamKind.Target or ParamKind.EnemyTarget or ParamKind.CueTarget && !moreTexts) return null;
        if (all?.Find(s) is { } there) return there;
        if (i < k.Params.Length && k.Params[i].Max == 0xffffff && Regex.IsMatch(s, @"^#[0-9A-Fa-f]{6}$")) return Convert.ToInt32(s[1..], 16);
        if ((k.Op, i) is ("hearts", 0) || k.Op == "if" && i == 1 && n[0] == 5) if (Choices.Hearts(s.TrimStart('-')) is { } h) return (int)Math.Round(h * 8) * (s.StartsWith('-') ? -1 : 1);
        if (!takes && Choices.Number(s) is { } m) return m;
        bool close = all != null && s.Length > 3 && Choices.Near(s, all.All.Select(x => x.Name), 1) is { Count: > 0 } near && Choices.Far(Choices.Plain(s), Choices.Plain(near[0])) <= 2;
        if (takes && !close && !(k.Op == "if" && (i == 0 || n[0] is not (8 or 9 or 10)))) return null;
        throw new ToolException($"{label}: there is no \"{s}\"{Choices.Meant(s, all?.All.Select(x => x.Name) ?? [])}" + (all == null || all.All.Count == 0 ? " A number is wanted." : all.All.Count > 130 ? " game_list has the names." : $" There are: {all.Tell()}"));
    }

    // the whole command looked at; gives its text back
    private static string Look(CommandKind k, List<int> n, string text, int said, List<string> notes, string what)
    {
        for (int i = 0; i < k.Params.Length; i++)
        {
            var p = k.Params[i];
            if (p.Kind == ParamKind.Sound) { if (!IsSound(n[i])) throw new ToolException($"{n[i]} is no sound. [\"sound\", \"DoorOpen\"], or its number (533): game_list, sounds"); continue; }
            if (k.Op == "if" && i > 0 && n[0] == 15 || EventCombat.IsCommand(k.Op) || EventCues.IsCommand(k.Op)) continue;
            if (Choices.Of(k, i, n) is { Closed: true } all) { if (!all.Has(n[i])) throw new ToolException($"{p.Label}: {n[i]} stands for nothing. {(all.All.Count > 130 ? "game_list has them." : $"There are: {all.Tell()}")}"); }
            else if (k.Op != "if" && p.Kind is ParamKind.Number or ParamKind.Frames or ParamKind.YesNo && (n[i] < p.Min || n[i] > p.Max)) notes?.Add($"{what}, {k.Op}: {p.Label} is {p.Min} to {p.Max}, not {n[i]}.");
        }
        if ((EventCombat.Problem(new EventCommand(k.Op, text, n.ToArray())) ?? EventCues.Problem(new EventCommand(k.Op, text, n.ToArray()))) is { } wrong) throw new ToolException($"{k.Op}: {wrong}." + (k.Op == "enemyplan" && wrong.Contains("range") ? Checks.PlanRanges : ""));
        switch (k.Op)
        {
            case "if":
                if (n[0] is 0 or 2 && said == 2) notes?.Add($"{what}: this \"if\" asks whether the switch is OFF; for on: [\"if\", {n[0]}, {n[1]}, \"on\"].");
                if (n[0] == 8) text = text == "" ? throw new ToolException("which map? [\"if\", \"map\", \"House\"]") : WorldTools.EventKey(text);
                if (n[0] is 9 or 10) text = RoomKey(text);
                else if (n[0] != 8 && text != "") throw new ToolException($"\"{text}\": this \"if\" takes no text. {Choices.TellIf().Split('\n').First(x => x.StartsWith($"  {n[0]} ")).Trim()}");
                break;
            case "chest" or "boss": text = RoomKey(text); break;
            case "route":
                var steps = Route(EventRoute.Lines(text), n[0] == 0, "route", notes == null);
                if (steps.Count == 0) notes?.Add($"{what}: a route without a step. {RouteHelp}");
                text = string.Join("\n", steps);
                break;
            case "picture": text = File_(text, "pictures", new[] { ".png" }, notes != null); break;
            case "soundfile": text = File_(text, "sounds", new[] { ".ogg", ".mp3", ".wav" }, notes != null); break;
            case "musicfile" when n[0] == 0: text = File_(text, "music", new[] { ".ogg", ".mp3", ".wav" }, notes != null); break;
            case "look" when n[0] == 0 && text != "": text = File_(text, "looks", new[] { ".zspr" }, notes != null); break;
            case "choices": if (EventRoute.Lines(text).Count is < 3 or > 4) notes?.Add($"{what}: choices are the question, then 2 or 3 answers, a line each."); break;
        }
        return text;
    }

    private static string RoomKey(string s) => s == "" ? s : WorldTools.EventKey(s.Contains(':') ? s : "room:" + s) is var key && key.StartsWith("room:") ? key : throw new ToolException($"\"{s}\" is no room: \"room:104\"");

    [Tool("event_set", "Makes events or changes them (one step to undo). A new event has no id; with an id, what is given replaces what it has. Read event_commands once first.", World = true)]
    [Arg("events", "array", "[{\"id\": n?, \"map\": MAP, \"x\": n, \"y\": n, \"name\": \"..\", \"pages\": [PAGE...]}]; or \"quick\": person, sign, chest, door, enemy, touchreaction (the editor's ready-made one) with \"pages\" left out. PAGE: {\"Trigger\": \"Action\", \"Sprite\": n, \"EnemyVariant\": n, \"Move\": \"Route\", \"Route\": [..], \"Commands\": [[\"text\", \"Hello\"], ...]}. A door: Trigger Touch, [\"sound\", \"DoorOpen\"], [\"transfer\", \"map:House\", X, Y, \"up\", \"fade\"]. Route: a step each, [\"Right\", \"Wait 30\"]")]
    internal static Answer Set(Args a)
    {
        var l = new List<(JsonObject E, string Quick)>();
        var notes = new List<string>();
        Dictionary<string, EnemyAttackPlan> patterns = null;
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
                    string where = $"{what}, page {i + 1}";
                    if (g["Commands"] is { } c) { g["Commands"] = CommandList(c, where, notes); }
                    if (g["Route"] is JsonValue r && r.GetValueKind() == JsonValueKind.String) g["Route"] = new JsonArray(EventRoute.Lines((string)r).Select(x => (JsonNode)x).ToArray());
                    var commands = g["Commands"]; g.Remove("Commands");
                    var walk = new Checks.Walk("events", null, patterns ??= Checks.Patterns(JsonNode.Parse(DataTools.Json("database"))));
                    g = walk.Go(g, typeof(EventPage), "", null, null).AsObject();
                    if (walk.Bad.Count > 0) throw new ToolException(string.Join("\n", walk.Bad.Take(6).Select(b => $"{where}, {b.At}: {b.Text}")));
                    if (commands != null) g["Commands"] = commands;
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
                var old = id == 0 ? null : book.Events.FirstOrDefault(v => v.Id == id) ?? throw new ToolException($"no event {id}: event_get lists them; without \"Id\" a new one is made");
                var json = old == null ? new JsonObject() : JsonNode.Parse(new EventBook { Events = { old } }.ToJson())["Events"][0].AsObject();
                foreach (var (k, v) in e) json[k] = v?.DeepClone();
                json.Remove("Id");
                ScriptEvent now;
                try { now = EventBook.FromJson(new JsonObject { ["Events"] = new JsonArray(json.DeepClone()) }.ToJsonString()).Events[0]; }
                catch (JsonException x) { throw new ToolException($"event \"{(string)e["Name"] ?? $"{id}"}\": {x.Message}"); }
                now.Id = old?.Id ?? book.NewEventId();
                if (string.IsNullOrEmpty(now.Map)) throw new ToolException("An event needs \"map\": a map's number or name, \"area:2C\" or \"room:104\".");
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
        return string.Join("\n", made) + Told(notes);
    }

    private static string Told(List<string> notes) => string.Concat(notes.Distinct().Take(12).Select(n => "\nNote: " + n));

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
        List<string> made = new(), notes = new();
        WorldHost.Run(() => W.RemoteEvents("Common events and names", b =>
        {
            foreach (var x in a.List("events") ?? new())
            {
                var e = Proper(x as JsonObject ?? throw new ToolException("events: objects"), typeof(CommonEvent), "a common event");
                if (e["Commands"] is { } c) e["Commands"] = CommandList(c, $"common event \"{e["Name"]}\"", notes);
                int id = (int?)e["Id"] ?? 0;
                var old = id == 0 ? null : b.Common.FirstOrDefault(v => v.Id == id) ?? throw new ToolException($"no common event {id}: event_get with \"common\" lists them; without \"Id\" a new one is made");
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
        return (made.Count > 0 ? string.Join("\n", made) : "Done.") + Told(notes);
    }
}
