using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using GdeMcp.Art;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Modding;
using Triforge.Editor.Engine;

namespace GdeMcp;

/// <summary>
/// The project's data as the editor keeps it, read and changed at any place: what has no tool of its own (a new version's new parts
/// too) is reached here. Its texts and tables; own looks; sharing; the game with the world in it.
/// </summary>
internal static class DataTools
{
    private static Triforge.Editor.Views.MainWindow W => WorldHost.W;
    private static readonly string[] kParts = { "world", "events", "rooms", "objects", "database" };

    internal static string Json(string part) => part == "database" ? WorldHost.Run(() => W.RemoteDatabaseJson()) : W.RemoteJson(part switch { "events" => "book", "objects" => "decor", _ => part });

    [Tool("data_get", "The project's own data as JSON, whole or at a path: world (maps, folders, tilesets, start), events (also enemy groups, gates, switches), rooms (places, puzzles, effects), objects (water, depth, saved things), database (creatures, items, shops, prizes, names, music, the start's items, own items, effects... only what differs from the game).", ReadOnly = true, World = true)]
    [Arg("part", "string", "which", OneOf = new[] { "world", "events", "rooms", "objects", "database" })]
    [Arg("path", "string?", "\"Maps/0/Name\"; none: its outline")]
    [Arg("most", "integer?", "characters at most (12000)")]
    internal static Answer Get(Args a)
    {
        var o = JsonNode.Parse(Json(a.Text("part")));
        int most = Math.Clamp(a.Int("most", 12000), 200, 200000);
        if (!a.Has("path"))
            return string.Join("\n", o.AsObject().Select(p => $"{p.Key}: {p.Value switch { null => "null", JsonArray l => $"list of {l.Count}", JsonObject d => $"{d.Count} entries{(d.Count is > 0 and < 30 ? ": " + string.Join(", ", d.Select(x => x.Key)) : "")}", var v => Short(v.ToJsonString(Rpc.Json), 200) }}"));
        var steps = Steps(a.Text("path"));
        Type t = Checks.Root(a.Text("part")), of = null; string at = "", key = null;
        foreach (string s in steps)
        {
            var (now, _) = Step(o, ref t, ref of, ref key, s, at, false);
            o = Child(o, now) ?? throw new ToolException($"Nothing is set at \"{at}{now}\" yet{(a.Text("part") == "database" ? " (it is as in the game)" : "")}. It holds: {Checks.Shape(t)}");
            at += now + "/";
        }
        return Short(o.ToJsonString(Project.Indented), most);
    }

    private static string Short(string s, int most) => s.Length <= most ? s : s[..most] + $"\n... ({s.Length} characters: ask for a deeper path)";
    private static string[] Steps(string path) => path.Split('/', StringSplitOptions.RemoveEmptyEntries);
    internal static JsonNode Child(JsonNode o, string s) => o switch { JsonArray l => int.TryParse(s, out int i) && i >= 0 && i < l.Count ? l[i] : null, JsonObject d => d[s], _ => null };

    // one step of a path: the key as the data has it, and what type is there; an unknown one is refused
    private static (string Key, bool End) Step(JsonNode o, ref Type t, ref Type of, ref string prop, string s, string at, bool last)
    {
        string here = at.TrimEnd('/');
        if (t == null || Checks.Shape(t) == "anything") { t = null; return (s, s == "-"); }
        if (Checks.Leaf(t)) throw new ToolException($"{here} is {Checks.Shape(t)}: there is nothing in it to go on to (\"{s}\").");
        if (Checks.Map(t) is { } each) { s = Checks.Entry(of, prop, s, here); t = each; return ((o as JsonObject)?.FirstOrDefault(p => p.Key.Equals(s, StringComparison.OrdinalIgnoreCase)).Key ?? s, false); }
        if (Checks.List(t) is { } item)
        {
            int n = (o as JsonArray)?.Count ?? 0;
            if (s == "-" && !last) throw new ToolException($"{here}: \"-\" ends a path (the whole new one is its value: {Checks.Shape(item)}).");
            if (s != "-" && !(int.TryParse(s, out int i) && i >= 0 && i < n)) throw new ToolException($"{here} is a list{(n == 0 ? " with nothing in it yet" : $": 0 to {n - 1}")}; \"{here}/-\" adds one at its end: {Checks.Shape(item)}.");
            t = item;
            return (s, s == "-");
        }
        var f = Checks.Key(t, s, here);
        (of, prop, t) = (t, f.Name, f.Type);
        return (f.Name, false);
    }

    [Tool("data_set", "Changes the project's data at any path (one step to undo). Paths and keys as data_get has them; an unknown one, a name that stands for nothing, a file that is not there or a plan the game would skip is refused. For what has no tool of its own.", World = true)]
    [Arg("part", "string", "which", OneOf = new[] { "world", "events", "rooms", "objects", "database" })]
    [Arg("changes", "array", "[{\"path\": \"shops/0/prices/0\", \"value\": anything}]: a list's end is \"-\" (it makes the list too); {\"path\": .., \"remove\": true}. A number that stands for a choice may be its name (\"Tactic\": \"Rush\", \"damage\": \"1 heart\"); a file: its path from the server's root")]
    internal static Answer Set(Args a)
    {
        string part = a.Text("part");
        var was = JsonNode.Parse(Json(part));
        var database = part == "database" ? was : JsonNode.Parse(Json("database"));
        var root = was.DeepClone();
        var files = Checks.Files();
        var walk = new Checks.Walk(part, files, Checks.Patterns(database));
        var put = new List<(string Path, JsonNode Value)>();
        foreach (var c in a.List("changes"))
        {
            if (c is not JsonObject given || given["path"]?.GetValueKind() != JsonValueKind.String) throw new ToolException("changes: {\"path\": \"..\", \"value\": ..} each");
            bool gone = (bool?)given["remove"] ?? false;
            if (!gone && !given.ContainsKey("value")) throw new ToolException($"{given["path"]}: \"value\", or \"remove\": true");
            var steps = Steps((string)given["path"]);
            Type t = Checks.Root(part), of = null; string key = null, path = "";
            if (steps.Length == 0) { root = walk.Go(given["value"], t, "", null, null) ?? throw new ToolException("path: which place? data_get without a path has the outline."); continue; }
            var at = root;
            for (int i = 0; i < steps.Length; i++)
            {
                bool last = i == steps.Length - 1;
                var (now, end) = Step(at, ref t, ref of, ref key, steps[i], path, last);
                path += (path == "" ? "" : "/") + now;
                if (!last)
                {
                    var next = Child(at, now);
                    if (next == null)
                    {
                        if (gone) throw new ToolException($"{path}: nothing is there to remove.");
                        next = t != null && Checks.List(t) != null ? new JsonArray() : new JsonObject();
                        if (at is JsonArray above) above[int.Parse(now)] = next; else at[now] = next;
                    }
                    at = next;
                    continue;
                }
                if (gone && (end || Child(at, now) == null && !(at is JsonObject there && there.ContainsKey(now)))) throw new ToolException($"{path}: nothing is there to remove.");
                if (gone) { if (at is JsonArray l) l.RemoveAt(int.Parse(now)); else at.AsObject().Remove(now); continue; }
                var value = t == null ? given["value"]?.DeepClone() : walk.Go(given["value"], t, path, of, key);
                if (at is JsonArray list) { if (end) list.Add(value); else list[int.Parse(now)] = value; }
                else at[now] = value;
                if (!end) put.Add((path, value));
            }
        }
        // what was wrong before stays as it is; what is new of it is not taken
        var before = Checks.Part(part, was, files, database).Select(b => b.Text).GroupBy(x => x).ToDictionary(g => g.Key, g => g.Count());
        var bad = Checks.Part(part, root, files, part == "database" ? root : database).Where(b => !before.TryGetValue(b.Text, out int n) || (before[b.Text] = n - 1) < 0).ToList();
        if (bad.Count > 0) throw new ToolException($"Not changed:\n{string.Join("\n", bad.Take(8).Select(b => b.Lost ? b.Text : $"{b.At}: {b.Text}"))}{(bad.Count > 8 ? $"\n... ({bad.Count})" : "")}");
        string json = root.ToJsonString();
        if (part != "database") WorldHost.Run(() => W.RemotePutJson($"Change the {part}", part switch { "events" => "book", "objects" => "decor", _ => part }, json));
        else WorldHost.Run(() => W.RemoteDatabaseChange("Change the database", async g =>
        {
            // read by the editor's own reader, from a copy with the pictures: what it makes of it is put in
            // (a folder of its own each time: music, sounds and icons are read from it until they are saved)
            string all = Path.Combine(WorldHost.Home, "database"), dir = Path.Combine(all, $"{++s_copies}");
            if (s_copies == 1 && Directory.Exists(all)) Directory.Delete(all, true);
            Directory.CreateDirectory(dir);
            File.Copy(WorldHost.Data, Path.Combine(dir, Path.GetFileName(WorldHost.Data)));
            g.WriteTo(Path.Combine(dir, Path.GetFileName(WorldHost.Data)), copy: true);
            GameDatabase.FromJson(json);
            File.WriteAllText(Path.Combine(dir, GameDatabase.FileName), json);
            var read = await GameSprites.Load(Path.Combine(dir, Path.GetFileName(WorldHost.Data)));
            g.Restore(read.Snapshot());
        }));
        // read back: what is as in the game is not kept
        var after = JsonNode.Parse(Json(part));
        var left = put.Where(p => p.Value != null && Steps(p.Path).Aggregate(after, (o, s) => o == null ? null : Child(o, s)) == null).Select(p => p.Path).ToList();
        return $"Changed. {W.RemoteState}{(left.Count > 0 ? $"\nNot kept, as it is the same as without it: {string.Join(", ", left.Take(8))}" : "")}{string.Concat(walk.Notes.Distinct().Take(8).Select(n => "\nNote: " + n))}";
    }
    private static int s_copies;

    [Tool("text_set", "The game's texts (what its people and signs say): find them, read or change them. Your own events' texts are in the events.", World = true)]
    [Arg("find", "string?", "words: their numbers and texts")]
    [Arg("index", "integer?", "one text's number")]
    [Arg("text", "string?", "its new text (the game's notation: [Name], [2], [3], [Scroll], [Waitkey]...)")]
    internal static Answer TextSet(Args a)
    {
        var t = W.RemoteTexts;
        if (a.Has("find")) return string.Join("\n", t.Search(a.Text("find")).Take(60).Select(i => $"{i}: {t.Get(i)}").DefaultIfEmpty("none"));
        if (!a.Has("index")) throw new ToolException("find or index");
        int n = a.Int("index");
        if (n < 0 || n >= t.Count) throw new ToolException($"0 to {t.Count - 1}");
        if (!a.Has("text")) return t.Get(n);
        string wrong = null;
        WorldHost.Run(() => W.RemoteChange($"Text {n}", new[] { "texts" }, () => { wrong = t.Set(n, a.Text("text")); if (wrong != null) throw new ToolException(wrong); return Task.CompletedTask; }));
        return $"{n}: {t.Get(n)}";
    }

    [Tool("table_set", "The game's own tables of places: entrances (a door's room and where Link stands), exits, starting points, signs, telepathy tiles, room layouts, the bird's and the whirlpools' places. With no row: the columns; with a row: its values; with values: changed.", World = true)]
    [Arg("table", "string", "which", OneOf = new[] { "entrances", "exits", "starts", "signs", "telepathy", "layout", "birds", "whirlpools" })]
    [Arg("row", "integer?", "its row; -1: a new one like the last")]
    [Arg("values", "object?", "{column: number}")]
    [Arg("standAt", "object?", "entrances, starts: {\"room\": \"104\", \"x\": 8-pixel tile, \"y\": n}: the row's columns worked out for that place, as the editor does")]
    internal static Answer TableSet(Args a)
    {
        var all = W.RemoteTables;
        var t = a.Text("table") switch { "entrances" => all.Entrances, "exits" => all.Exits, "starts" => all.Starts, "signs" => all.Signs, "telepathy" => all.Telepathy, "layout" => all.Layout, "birds" => all.Birds, _ => all.Whirlpools };
        string Short(string asset) => asset[(asset.IndexOf('_') + 1)..];
        if (!a.Has("row")) return $"{t.Count} rows; columns: {string.Join(", ", t.Columns.Select(c => Short(c.Asset) + (c.PerRow > 1 ? $" x{c.PerRow}" : "")))}";
        int row = a.Int("row");
        if (row >= t.Count || row < -1) throw new ToolException($"row: 0 to {t.Count - 1}");
        if (row == -1 || a.Has("values") || a.Has("standAt"))
            WorldHost.Run(() => W.RemoteChange($"Change the {a.Text("table")}", new[] { "tables" }, () =>
            {
                if (row == -1) row = t.Add(t.Count - 1);
                if (a.Object("standAt") is { } s) all.PlaceLink(t, a.Text("table") == "starts" ? EventTables.S : EventTables.E, row, ProjectTools.Hex((string)s["room"], 0xffff), (int)s["x"], (int)s["y"], W.RemoteRooms.Get(ProjectTools.Hex((string)s["room"], 0xffff)).LayoutByte >> 2);
                foreach (var (k, v) in a.Object("values") ?? new())
                {
                    var c = t.Columns.FirstOrDefault(x => Short(x.Asset).Equals(k.Split('/')[0], StringComparison.OrdinalIgnoreCase)) ?? throw new ToolException($"no column {k}");
                    t.Set(c.Asset, row, (int)v, k.Contains('/') ? int.Parse(k.Split('/')[1]) : 0);
                }
                return Task.CompletedTask;
            }));
        return $"row {row}: " + string.Join(", ", t.Columns.Select(c => $"{Short(c.Asset)}={string.Join("/", Enumerable.Range(0, c.PerRow).Select(k => t.Get(c.Asset, row, k)))}"));
    }

    // 0 to 6 as Schema.Damage says, or words
    private static int Damage(JsonNode v) => v.GetValueKind() == JsonValueKind.Number ? EditorBridge.DamageClass((int)Choices.Number(v))
        : v.GetValueKind() == JsonValueKind.String && (Choices.Hurts.Find((string)v) ?? (Choices.Hearts((string)v) is { } h ? Choices.Hurts.Find($"{h} heart{(h == 1 ? "" : "s")}") : null)) is { } c ? c : throw new ToolException("damage: " + Schema.Damage + "; or " + string.Join(", ", Choices.Hurts.All.Select(x => $"\"{x.Name}\"")));

    [Tool("look_set", "Puts a drawing of the project into the world as an own look: a creature or person of the world's own, with the ways of a game creature (or none, as an event's figure). Its number goes into an event's page as EnemyVariant, with Sprite = like; into room_set and area_set as variant.", World = true)]
    [Arg("sprite", "string", "the drawing; its tags are its animations. A person who walks: tags walk_up, walk_down, walk_left, walk_right (or walk), idle...")]
    [Arg("name", "string?", "its name in the database (the drawing's)")]
    [Arg("like", "string?", "the game creature it is like, hexadecimal (default 16, an old man)")]
    [Arg("health", "integer?", "1-255 (the first sword takes 2)")]
    [Arg("damage", "any?", "when Link touches it: " + Schema.Damage + "; or in words, \"1 heart\"")]
    [Arg("foot", "array?", "[x, y]: the pixel of the picture between its feet (default: the drawing's own)")]
    internal static Answer LookSet(Args a)
    {
        var d = SpriteTools.Load(a.Text("sprite"));
        if (d.W > 128 || d.H > 128) throw new ToolException($"{d.W} x {d.H}: 128 a side at most");
        string name = a.Text("name", a.Text("sprite"));
        int like = ProjectTools.Hex(a.Text("like", "16"));
        var foot = a.List("foot") is { } f ? ((int)f[0], (int)f[1]) : ModTools.Foot(d, false);
        int number = 0;
        var ways = new List<string>();
        WorldHost.Run(() => W.RemoteDatabaseChange($"The look of {name}", g =>
        {
            var from = g.All.FirstOrDefault(s => s.Id == like) ?? throw new ToolException($"The game has no sprite type {like:X2}.");
            var own = g.Variants.FirstOrDefault(v => v.Name == name && v.Id == like) ?? g.Duplicate(from);
            own.Name = name;
            if (a.Has("health")) own.Health = Math.Clamp(a.Int("health"), 1, 255);
            if (a.Has("damage")) own.Damage = Damage(a["damage"]);
            var tags = d.Tags.Count > 0 ? d.Tags : new() { new() { Name = "still", From = 0, To = d.Frames - 1 } };
            own.Look = new LookModel
            {
                FrameWidth = d.W, FrameHeight = d.H, OriginX = foot.Item1 - 8, OriginY = foot.Item2 - 16, Pictures = Enumerable.Range(0, d.Frames).Select(i => d.Frame(i)).ToList(),
                Otherwise = (tags.FirstOrDefault(t => t.Name.StartsWith("walk")) ?? tags[0]).Name,
                Animations = tags.Select(t => new AnimationModel { Name = t.Name, Frames = Drawing.Order(t).ToList(), Times = Drawing.Order(t).Select(i => ModTools.Ticks(d.Times[i])).ToList() }).ToList(),
            };
            // which way it walks: the game shows a creature going each way in pictures of its own ("graphics:direction"), the first one also
            // as it stands: each is given its part of the drawing's walk of that way
            var game = Game.Sprites[(SpriteId)like].Pictures;
            foreach (Facing way in new[] { Facing.Down, Facing.Up, Facing.Left, Facing.Right })
                if (tags.FirstOrDefault(t => string.Equals(t.Name, "walk_" + way, StringComparison.OrdinalIgnoreCase)) is { } walk)
                {
                    var steps = Drawing.Order(walk).ToList();
                    var poses = game.Walking(way).Select(f => $"{f.Graphics}:{f.Direction}").Distinct().ToList();
                    for (int k = 0; k < poses.Count; k++)
                    {
                        if (own.Look.Shows.ContainsKey(poses[k])) continue;   // one picture for all ways (the townspeople): seen from the front; the engine takes the walks by name
                        string show = walk.Name;
                        if (poses.Count > 1 && steps.Count >= poses.Count)
                        {
                            var part = steps.Where((_, i) => i % poses.Count == k).Distinct().ToList();
                            own.Look.Animations.Add(new AnimationModel { Name = show = $"{walk.Name} {k + 1}", Frames = part, Times = part.Select(_ => 16).ToList() });
                        }
                        own.Look.Shows[poses[k]] = show;
                        ways.Add($"{poses[k]} = {show}");
                    }
                }
            number = own.Variant;
            return Task.CompletedTask;
        }));
        if (ways.Count > 0) ways[0] = "\nWays: " + ways[0];
        return $"\"{name}\" is the world's own look {number}: in an event's page \"Sprite\": {like}, \"EnemyVariant\": {number}.{string.Join(", ", ways)}";
    }

    [Tool("share", "Files to give away or take in, as the editor's Share menu: a map (.tfmap), a map's events (.tfevents), or the whole game (.tfgame: only what you made, nothing of the ROM).", World = true)]
    [Arg("what", "string", "what to do", OneOf = new[] { "export_map", "export_events", "export_game", "import" })]
    [Arg("file", "string", "the file, from the server's root")]
    [Arg("map", "any?", "the map it is about; import: the one it goes onto (none: a new map)")]
    internal static Answer Share(Args a)
    {
        string file = Project.InsideRoot(a.Text("file")), what = a.Text("what");
        if (what == "export_game")
        {
            if (W.RemoteUnsaved) throw new ToolException("The game is shared as it is saved: world_save first, then this again.");
            W.TestShareGamePath = file;
            try { WorldHost.Run(() => W.ShareMyGame()); } finally { W.TestShareGamePath = null; }
            return W.RemoteState + (File.Exists(file) ? $"\nThe file: {file}\nTo play it, or to open it in the GD Editor: Triforge's launcher, Game data, \"Add a shared game...\", this file. Others do the same, with their own ROM." : "");
        }
        if (a.Has("map")) { var (kind, id) = WorldTools.MapOf(a["map"]); WorldHost.Run(() => W.Open(W.Find(kind, id))); }
        if (what == "import")
        {
            var m = Triforge.Editor.Views.MainWindow.ReadShared(file) ?? throw new ToolException($"{file} is no map or events written by the editor (.tfmap, .tfevents). A whole game (.tfgame) is added in Triforge's launcher: Game data, \"Add a shared game...\".");
            return WorldHost.Run(() => W.Import(m, a.Has("map") ? Triforge.Editor.Views.MainWindow.ImportTo.Open : Triforge.Editor.Views.MainWindow.ImportTo.New));
        }
        if (!a.Has("map")) throw new ToolException("map: which one? world_status lists them.");
        WorldHost.Run(() => W.RemoteExport(file, what == "export_events"));
        return $"Written: {file}";
    }

    [Tool("world_play", "Tries the world in the real game (hidden or shown, as the server was started) with every change, saved or not, and SHOWS pictures: Link at the start or on a tile, buttons held, pictures at the frames asked for, a GIF.", World = true)]
    [Arg("map", "any?", "where: a map, area or room; none: the world's start")]
    [Arg("x", "integer?", "tile")]
    [Arg("y", "integer?", "tile")]
    [Arg("hold", "array?", "buttons, frames counted from when Link can walk: [\"20-80 right\", \"90-92 A\"]")]
    [Arg("shots", "array?", "frames to take a picture of (8 at most)")]
    [Arg("gif", "object?", "{\"from\": n, \"to\": n, \"every\": 4, \"name\": \"walk\"}")]
    [Arg("wide", "boolean?", "true: the 16:9 picture")]
    [Arg("kit", "string?", "what he carries (TF_TESTKIT: sword=1;shield=1;hearts=3, whole hearts)")]
    [Arg("mod", "boolean?", "true: with the mod project that is open, its creatures on this world's maps too")]
    [Arg("do", "array?", "with the mod: what happens, as in play ([\"60 hp Boss 20\"])")]
    internal static Answer Play(Args a)
    {
        string root = Project.IsOpen ? Project.PathOf(".gde/world-test") : Path.Combine(WorldHost.Home, "test");
        MapNode at = null; Avalonia.PixelPoint? tile = null;
        if (a.Has("map"))
        {
            var (kind, id) = WorldTools.MapOf(a["map"]);
            at = W.Find(kind, id);
            tile = new(a.Int("x"), a.Int("y"));
        }
        var args = WorldHost.Run(() => W.RemoteTest(root, at, tile));
        return ModTools.PlayWorld(root, args, a);
    }
}
