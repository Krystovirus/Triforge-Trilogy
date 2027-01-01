using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Nodes;

namespace Triforge.Launcher.Model;

/// <summary>
/// What the mods keep in a game file (their ModContext.FileData: saves\mods\&lt;id&gt;\fileN.json), for the save editor. A mod says how its values
/// are shown in its Content\save-editor.json (the wiki's page Save-Editor-for-Mods); what it does not say is shown by its own name, apart. It
/// may also name anew what it made of the game's own items. The launcher never runs a mod: that file is all it reads of one.
/// </summary>
public static class ModSaves
{
    public const string FileName = "save-editor.json";
    private const int kMostFile = 256 * 1024, kMostValues = 400;
    private const string SavedAs = "$savedAs";   // (the game's ModFileData: what the game file was as the mod's data was written)

    private static readonly JsonDocumentOptions s_reading = new() { AllowTrailingCommas = true, CommentHandling = JsonCommentHandling.Skip };
    private static readonly JsonSerializerOptions s_writing = new() { WriteIndented = true };

    /// <summary>A mod's values of a game file, with the file they are written to.</summary>
    public sealed class Data
    {
        public string Path { get; init; }
        public JsonObject Values { get; init; }
        public bool Changed { get; set; }

        public void Write()
        {
            Directory.CreateDirectory(System.IO.Path.GetDirectoryName(Path));
            File.WriteAllText(Path + ".new", Values.ToJsonString(s_writing));
            File.Move(Path + ".new", Path, true);
        }
    }

    /// <summary>The pages of the mods: those installed that say how they are shown or kept something, then those no longer there.</summary>
    /// <param name="ofGame">The game's own fields, which a mod that is on may name anew.</param>
    public static List<SavePage> Pages(Profile p, int slot, byte[] file, IReadOnlyList<SavePage> ofGame, List<Data> written)
    {
        var pages = new List<SavePage>();
        string folder = Path.Combine(p.SavesFolder, "mods");
        var kept = Directory.Exists(folder)
            ? Directory.GetDirectories(folder).Where(d => File.Exists(Path.Combine(d, $"file{slot}.json"))).Select(Path.GetFileName).ToHashSet(StringComparer.OrdinalIgnoreCase) : new();
        kept.Remove("Triforge");   // (Triforge's own notes: which mods saved the file, their quests and perks)
        foreach (var m in p.Mods)
        {
            bool has = kept.Remove(m.Id);
            string says = Path.Combine(m.Folder, "Content", FileName);
            if (!has && !File.Exists(says))
                continue;
            var page = new SavePage { Id = "mod:" + m.Id, Name = m.Name, Mod = m.Id, Note = m.Off ? "This mod is turned off." : null };
            var data = Open(Path.Combine(folder, m.Id, $"file{slot}.json"));
            var shown = new HashSet<string> { SavedAs };
            if (File.Exists(says))
                try { Describe(says, page, data, shown, file, m.Off ? Array.Empty<SavePage>() : ofGame); }
                catch (Exception ex) when (ex is InvalidDataException or JsonException or IOException or UnauthorizedAccessException)
                {
                    page.Groups.Clear();
                    shown.RemoveWhere(k => k != SavedAs);
                    page.Note = $"{FileName}: {ex.Message}";
                }
            Others(page, data, shown);
            if (page.Groups.Count == 0 && page.Note == null)
                continue;
            written.Add(data);
            pages.Add(page);
        }
        foreach (string id in kept.OrderBy(x => x, StringComparer.OrdinalIgnoreCase))
        {
            var page = new SavePage { Id = "mod:" + id, Name = id, Mod = id, Note = "This mod is not in this profile. What it kept is used again if it comes back." };
            var data = Open(Path.Combine(folder, id, $"file{slot}.json"));
            Others(page, data, new() { SavedAs });
            if (page.Groups.Count == 0)
                continue;
            written.Add(data);
            pages.Add(page);
        }
        return pages;
    }

    private static Data Open(string path)
    {
        JsonObject values = null;
        try { values = File.Exists(path) ? JsonNode.Parse(File.ReadAllText(path)) as JsonObject : null; }
        catch (JsonException) { }
        return new Data { Path = path, Values = values ?? new JsonObject() };
    }

    /// <summary>After a change of the game file: the mods' data that were of it still are (else the game tells them it was played without them).</summary>
    public static void Follow(string savesFolder, int slot, string was, string now)
    {
        string folder = Path.Combine(savesFolder, "mods");
        if (was == now || !Directory.Exists(folder))
            return;
        foreach (string path in Directory.GetDirectories(folder).Select(d => Path.Combine(d, $"file{slot}.json")).Where(File.Exists))
        {
            var data = Open(path);
            if (data.Values[SavedAs] is JsonValue v && v.TryGetValue(out string mark) && mark == was)
            {
                data.Values[SavedAs] = now;
                data.Write();
            }
        }
    }

    // ------------------------------------------------------------------ what a mod says

    private static InvalidDataException Wrong(string what) => new(what);

    private static string Text(JsonObject o, string key, int most = 300) =>
        o[key] is not { } n ? null : n is JsonValue v && v.TryGetValue(out string s) ? s.Length <= most ? s : s[..most] : throw Wrong($"\"{key}\" must be a text");

    private static long? Whole(JsonObject o, string key) =>
        o[key] is not { } n ? null : long.TryParse(n.ToJsonString(), NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long i) ? i : throw Wrong($"\"{key}\" must be a whole number");

    private static IEnumerable<JsonObject> Objects(JsonObject o, string key) => o[key] is not { } n ? Array.Empty<JsonObject>()
        : n is JsonArray a && a.All(x => x is JsonObject) ? a.Cast<JsonObject>() : throw Wrong($"\"{key}\" must be a list of {{ }}");

    private static void Describe(string path, SavePage page, Data data, HashSet<string> shown, byte[] file, IReadOnlyList<SavePage> ofGame)
    {
        if (new FileInfo(path).Length > kMostFile)
            throw Wrong("the file is too big");
        var root = JsonNode.Parse(File.ReadAllText(path), null, s_reading) as JsonObject ?? throw Wrong("it must begin with {");
        page.Note ??= Text(root, "note");
        foreach (var g in Objects(root, "groups"))
        {
            var group = new SaveGroup(Text(g, "name", 60) ?? page.Name, new());
            foreach (var f in Objects(g, "fields"))
                group.Fields.Add(Field(f, page.Id, data, shown));
            if (group.Fields.Count != 0)
                page.Groups.Add(group);
        }
        if (root["hide"] is JsonArray hide)
            foreach (var k in hide)
                shown.Add(k?.ToString() ?? "");
        // what it made of the game's own things
        var own = new SaveGroup("In the game's own file", new());
        foreach (var f in Objects(root, "game"))
            if (OfGame(f, page.Id, file, ofGame) is { } field)
                own.Fields.Add(field);
        if (own.Fields.Count != 0)
            page.Groups.Add(own);
    }

    private static (string Value, string Label)[] ChoicesOf(JsonObject f)
    {
        switch (f["choices"])
        {
            case null: return null;
            case JsonArray a: return a.Select((n, i) => (i.ToString(), n?.ToString() ?? "")).ToArray();   // (names alone: 0, 1, 2...)
            case JsonObject o: return o.Select(k => (k.Key, k.Value?.ToString() ?? k.Key)).ToArray();
            default: throw Wrong("\"choices\" must be [ ] or { }");
        }
    }

    // A value of the mod's: "key", and "path" for one that is inside (names, or places in a list).
    private static SaveField Field(JsonObject f, string page, Data data, HashSet<string> shown)
    {
        string key = Text(f, "key") ?? throw Wrong("a field has no \"key\"");
        var path = new List<string>();
        if (f["path"] is JsonArray inside)
            path.AddRange(inside.Select(n => n?.ToString() ?? ""));
        shown.Add(key);
        string type = Text(f, "type") ?? throw Wrong($"{key}: no \"type\"");
        if (type is not ("number" or "switch" or "choice" or "text" or "list"))
            throw Wrong($"{key}: \"{type}\" is not a type (number, switch, choice, text, list)");
        var choices = ChoicesOf(f);
        if (type is "choice" or "list" && choices is not { Length: > 0 })
            throw Wrong($"{key}: a {type} needs \"choices\"");
        JsonNode otherwise = f["default"];

        JsonNode Now()
        {
            JsonNode n = data.Values[key];
            foreach (string step in path)
                n = n is JsonObject o ? o[step] : n is JsonArray a && int.TryParse(step, out int i) && i >= 0 && i < a.Count ? a[i] : null;
            return n ?? otherwise;
        }
        void Put(JsonNode value)
        {
            data.Changed = true;
            if (path.Count == 0)
            {
                data.Values[key] = value;
                return;
            }
            JsonNode n = data.Values[key] ??= new JsonObject();
            for (int i = 0; ; i++)
            {
                bool last = i == path.Count - 1;
                if (n is JsonObject o)
                {
                    if (last) { o[path[i]] = value; return; }
                    n = o[path[i]] ??= new JsonObject();
                }
                else if (n is JsonArray a && int.TryParse(path[i], out int at) && at >= 0 && at < a.Count)
                {
                    if (last) { a[at] = value; return; }
                    n = a[at] ??= new JsonObject();
                }
                else
                    throw new InvalidOperationException($"{key}: this value cannot be changed.");
            }
        }
        // (a choice's or a list's values: numbers in the mod's data when every one of them is a number, unless it keeps texts there)
        bool numbers = choices != null && choices.All(c => long.TryParse(c.Value, out _))
            && (Now() is JsonArray l ? l.All(x => x?.GetValueKind() == JsonValueKind.Number) : Now() is not { } n0 || n0.GetValueKind() != JsonValueKind.String);
        JsonNode Of(string v) => numbers ? JsonValue.Create(long.Parse(v, CultureInfo.InvariantCulture)) : JsonValue.Create(v);

        var field = new SaveField
        {
            Id = $"{page}/{string.Join("/", path.Prepend(key))}", Label = Text(f, "label", 80) ?? key, Help = Text(f, "help"), Type = type,
            Min = Whole(f, "min") ?? (type == "number" ? int.MinValue : 0), Max = Whole(f, "max") ?? (type == "text" ? 60 : int.MaxValue), Choices = choices,
        };
        switch (type)
        {
            case "number":
                field.Get = () => Plain(Now()) is { } s && double.TryParse(s, NumberStyles.Float, CultureInfo.InvariantCulture, out double d) ? ((long)d).ToString() : Math.Max(0, field.Min).ToString();
                field.Set = v => Put(JsonValue.Create(long.Parse(v)));
                break;
            case "switch":
                field.Get = () => Now() is JsonValue b && (b.GetValueKind() == JsonValueKind.True || b.GetValueKind() == JsonValueKind.Number && b.ToString() != "0") ? "1" : "0";
                field.Set = v => Put(Now() is JsonValue b && b.GetValueKind() == JsonValueKind.Number ? JsonValue.Create(int.Parse(v)) : JsonValue.Create(v == "1"));
                break;
            case "choice":
                field.Get = () => Plain(Now()) ?? "";
                field.Set = v => Put(Of(v));
                if (!choices.Any(c => c.Value == field.Get()))   // (what it has now, which the mod did not foresee)
                {
                    string now = field.Get();
                    field.Choices = choices.Append((now, now.Length == 0 ? "Not set" : $"As it is ({now})")).ToArray();
                    field.Set = v => { if (v != now) Put(Of(v)); };
                }
                break;
            case "text":
                field.Get = () => Plain(Now()) ?? "";
                field.Set = v => Put(JsonValue.Create(v));
                break;
            case "list":
                field.Get = () => string.Join("\n", choices.Select(c => c.Value).Where(Listed().Contains));
                // (what the list holds and the mod did not foresee stays in it, in its place)
                field.Set = v =>
                {
                    var want = v.Split('\n', StringSplitOptions.RemoveEmptyEntries).ToHashSet();
                    var list = new JsonArray((Now() as JsonArray ?? new()).Where(x => Plain(x) is not { } s || want.Remove(s) || !choices.Any(c => c.Value == s)).Select(x => x?.DeepClone()).ToArray());
                    foreach (var c in choices.Where(c => want.Contains(c.Value)))
                        list.Add(Of(c.Value));
                    Put(list);
                };
                HashSet<string> Listed() => (Now() as JsonArray ?? new()).Select(Plain).Where(s => s != null).ToHashSet();
                break;
        }
        return field;
    }

    private static string Plain(JsonNode n) => n is JsonValue v ? v.GetValueKind() switch
    {
        JsonValueKind.String => v.GetValue<string>(), JsonValueKind.True => "1", JsonValueKind.False => "0", JsonValueKind.Number => v.ToJsonString(), _ => null,
    } : null;

    // A byte of the game's own file: one the editor shows is named anew there; another is the mod's to show.
    private static SaveField OfGame(JsonObject f, string page, byte[] file, IReadOnlyList<SavePage> ofGame)
    {
        int at;
        try
        {
            string s = f["at"]?.ToString() ?? "";
            at = s.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? Convert.ToInt32(s[2..], 16) : int.Parse(s, CultureInfo.InvariantCulture);
        }
        catch (Exception ex) when (ex is FormatException or OverflowException or ArgumentException) { throw Wrong("\"game\": a field needs \"at\", such as \"0x34D\""); }
        if (at is < 0 or >= GameFileData.SumAt or >= GameFileData.NameAt and < GameFileData.MarkAt + 2)
            throw Wrong($"\"game\": nothing can be changed at 0x{at:X3}");
        string label = Text(f, "label", 80), help = Text(f, "help");
        var choices = ChoicesOf(f);
        int[] Values() => choices.Select(c => byte.TryParse(c.Value, out byte b) ? (int)b : throw Wrong($"0x{at:X3}: its choices are numbers from 0 to 255")).ToArray();
        if (f["bit"] is not null)
        {
            if (Whole(f, "bit") is not (>= 0 and <= 7) || label == null)
                throw Wrong($"0x{at:X3}: \"bit\" goes from 0 to 7, with a \"label\"");
            var bit = GameFields.Bit(file, label, at, 1 << (int)Whole(f, "bit").Value, help);
            return new SaveField { Id = page + "/" + bit.Id, Label = label, Help = help, Type = bit.Type, Get = bit.Get, Set = bit.Set };
        }
        foreach (var g in ofGame.SelectMany(p => p.Groups))
        {
            int i = g.Fields.FindIndex(x => x.At == at);
            if (i < 0)
                continue;
            var was = g.Fields[i];
            if (f["hide"]?.GetValueKind() == JsonValueKind.True)
            {
                g.Fields.RemoveAt(i);
                return null;
            }
            was.Label = label ?? was.Label;
            was.Help = help ?? was.Help;
            if (choices != null)
                g.Fields[i] = GameFields.Choice(file, was.Label, at, Values().Zip(choices, (v, c) => (v, c.Label)).ToArray(), was.Help);
            else if (was.Type == "number")
                (was.Min, was.Max) = (Math.Clamp(Whole(f, "min") ?? was.Min, 0, 255), Whole(f, "max") is { } m ? Math.Clamp(m, 0, was.Id[0] == 'w' ? 65535 : 255) : was.Max);
            return null;
        }
        if (f["hide"]?.GetValueKind() == JsonValueKind.True)
            return null;
        if (label == null)
            throw Wrong($"0x{at:X3}: no \"label\"");
        if (choices != null)
        {
            var c = GameFields.Choice(file, label, at, Values().Zip(choices, (v, x) => (v, x.Label)).ToArray(), help);
            return new SaveField { Id = page + "/" + c.Id, Label = label, Help = help, Type = c.Type, Choices = c.Choices, Get = c.Get, Set = c.Set };
        }
        return new SaveField
        {
            Id = $"{page}/b{at:X3}", Label = label, Help = help, Type = "number", Min = Math.Clamp(Whole(f, "min") ?? 0, 0, 255), Max = Math.Clamp(Whole(f, "max") ?? 255, 0, 255),
            Get = () => file[at].ToString(), Set = v => file[at] = byte.Parse(v),
        };
    }

    // ------------------------------------------------------------------ what it does not say

    // The numbers, switches and texts it keeps, by their own names.
    private static void Others(SavePage page, Data data, HashSet<string> shown)
    {
        var fields = new List<SaveField>();
        void Add(string label, string[] path, JsonNode node)
        {
            if (fields.Count >= kMostValues)
                return;
            switch (node)
            {
                case JsonObject o when path.Length < 4:
                    foreach (var k in o)
                        Add($"{label} › {k.Key}", path.Append(k.Key).ToArray(), k.Value);
                    return;
                case JsonValue v when v.GetValueKind() is JsonValueKind.True or JsonValueKind.False or JsonValueKind.String || v.GetValueKind() == JsonValueKind.Number && v.TryGetValue(out long _):
                    var say = new JsonObject
                    {
                        ["key"] = path[0], ["label"] = label, ["path"] = new JsonArray(path[1..].Select(x => (JsonNode)x).ToArray()), ["max"] = null,
                        ["type"] = v.GetValueKind() switch { JsonValueKind.Number => "number", JsonValueKind.String => "text", _ => "switch" },
                    };
                    if (v.GetValueKind() == JsonValueKind.String)
                    {
                        if (v.GetValue<string>() is { Length: > 200 } || v.GetValue<string>().Any(char.IsControl))
                            return;
                        say["max"] = 200;
                    }
                    else if (v.GetValueKind() == JsonValueKind.Number)
                        (say["min"], say["max"]) = (-(1L << 53), 1L << 53);
                    fields.Add(Field(say, page.Id, data, new()));
                    return;
            }
        }
        foreach (var k in data.Values.Where(k => !shown.Contains(k.Key)).ToArray())
            Add(k.Key, new[] { k.Key }, k.Value);
        if (fields.Count != 0)
            page.Groups.Add(new SaveGroup("By the mod's own names", fields, "raw"));
    }
}
