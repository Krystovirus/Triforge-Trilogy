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

    private static string Json(string part) => part == "database" ? WorldHost.Run(() => W.RemoteDatabaseJson()) : W.RemoteJson(part switch { "events" => "book", "objects" => "decor", _ => part });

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
        foreach (string s in Steps(a.Text("path"))) o = Child(o, s) ?? throw new ToolException($"nothing at \"{s}\" of {a.Text("path")}");
        return Short(o.ToJsonString(Project.Indented), most);
    }

    private static string Short(string s, int most) => s.Length <= most ? s : s[..most] + $"\n... ({s.Length} characters: ask for a deeper path)";
    private static string[] Steps(string path) => path.Split('/', StringSplitOptions.RemoveEmptyEntries);
    private static JsonNode Child(JsonNode o, string s) => o switch { JsonArray l => int.TryParse(s, out int i) && i >= 0 && i < l.Count ? l[i] : null, JsonObject d => d[s], _ => null };

    [Tool("data_set", "Changes the project's data at any path (one step to undo); the editor reads the whole again, so a wrong shape is refused. For what has no tool of its own.", World = true)]
    [Arg("part", "string", "which", OneOf = new[] { "world", "events", "rooms", "objects", "database" })]
    [Arg("changes", "array", "[{\"path\": \"Shops/0/Price\", \"value\": anything}]: a list's end is \"-\"; {\"path\": .., \"remove\": true}")]
    internal static Answer Set(Args a)
    {
        string part = a.Text("part");
        var root = JsonNode.Parse(Json(part));
        foreach (var c in a.List("changes"))
        {
            var steps = Steps((string)c["path"]);
            if (steps.Length == 0) { root = c["value"].DeepClone(); continue; }
            var at = root;
            for (int i = 0; i < steps.Length - 1; i++)
            {
                var next = Child(at, steps[i]);
                if (next == null) { if (at is not JsonObject d) throw new ToolException($"nothing at \"{steps[i]}\" of {c["path"]}"); d[steps[i]] = next = new JsonObject(); }
                at = next;
            }
            bool gone = (bool?)c["remove"] ?? false;
            if (at is JsonArray l)
            {
                if (steps[^1] == "-") l.Add(c["value"]?.DeepClone());
                else { int i = int.Parse(steps[^1]); if (i < 0 || i >= l.Count) throw new ToolException($"{c["path"]}: 0 to {l.Count - 1}"); if (gone) l.RemoveAt(i); else l[i] = c["value"]?.DeepClone(); }
            }
            else if (at is JsonObject o) { if (gone) o.Remove(steps[^1]); else o[steps[^1]] = c["value"]?.DeepClone(); }
            else throw new ToolException($"{c["path"]}: nothing to put it in");
        }
        string json = root.ToJsonString();
        if (part != "database") WorldHost.Run(() => W.RemotePutJson($"Change the {part}", part switch { "events" => "book", "objects" => "decor", _ => part }, json));
        else WorldHost.Run(() => W.RemoteDatabaseChange("Change the database", async g =>
        {
            // read by the editor's own reader, from a copy with the pictures: what it makes of it is put in
            string dir = Path.Combine(WorldHost.Home, "database");
            if (Directory.Exists(dir)) Directory.Delete(dir, true);
            Directory.CreateDirectory(dir);
            File.Copy(WorldHost.Data, Path.Combine(dir, Path.GetFileName(WorldHost.Data)));
            g.WriteTo(Path.Combine(dir, Path.GetFileName(WorldHost.Data)), copy: true);
            GameDatabase.FromJson(json);
            File.WriteAllText(Path.Combine(dir, GameDatabase.FileName), json);
            var read = await GameSprites.Load(Path.Combine(dir, Path.GetFileName(WorldHost.Data)));
            g.Restore(read.Snapshot());
        }));
        return $"Changed. {W.RemoteState}";
    }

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

    [Tool("look_set", "Puts a drawing of the project into the world as an own look: a creature or person of the world's own, with the ways of a game creature (or none, as an event's figure). Its number goes into an event's page as EnemyVariant, with Sprite = like; into room_set and area_set as variant.", World = true)]
    [Arg("sprite", "string", "the drawing; its tags are its animations. A person who walks: tags walk_up, walk_down, walk_left, walk_right (or walk), idle...")]
    [Arg("name", "string?", "its name in the database (the drawing's)")]
    [Arg("like", "string?", "the game creature it is like, hexadecimal (default 16, an old man)")]
    [Arg("health", "integer?", "1-255")]
    [Arg("damage", "integer?", "0-6: a full heart is 3")]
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
            if (a.Has("damage")) own.Damage = new[] { 2, 1, 3, 5, 8, 6, 9 }[Math.Clamp(a.Int("damage"), 0, 6)];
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
            if (W.RemoteUnsaved) throw new ToolException("The game is shared as it is saved: world_save first.");
            W.TestShareGamePath = file;
            try { WorldHost.Run(() => W.ShareMyGame()); } finally { W.TestShareGamePath = null; }
            return W.RemoteState;
        }
        if (a.Has("map")) { var (kind, id) = WorldTools.MapOf(a["map"]); WorldHost.Run(() => W.Open(W.Find(kind, id))); }
        if (what == "import")
        {
            var m = Triforge.Editor.Views.MainWindow.ReadShared(file) ?? throw new ToolException("It is no map or events written by the editor.");
            return WorldHost.Run(() => W.Import(m, a.Has("map") ? Triforge.Editor.Views.MainWindow.ImportTo.Open : Triforge.Editor.Views.MainWindow.ImportTo.New));
        }
        if (!a.Has("map")) throw new ToolException("which map?");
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
    [Arg("kit", "string?", "what he carries (TF_TESTKIT: sword=1;shield=1;hearts=3)")]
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
