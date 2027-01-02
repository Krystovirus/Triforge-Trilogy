using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using GdeMcp.Art;
using GdeMcp.Bridge;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace GdeMcp;

/// <summary>
/// The editor's generators and smart brushes: terrain, villages, dungeons, caves, enemies, whole worlds. Each is the editor's own window,
/// opened, set, waited for and applied here, so that what comes out is what a person gets from it.
/// </summary>
internal static class BuildTools
{
    private static MainWindow W => WorldHost.W;
    private static readonly string[] kKinds = { "terrain", "village", "dungeon", "cave", "encounters", "world", "brush" };
    private const string Portal = "Entrance";

    [Tool("generate", "The editor's generators: a field's whole terrain, a village with furnished houses, a dungeon with keys and locks, a cave, enemies, a whole world of maps; and its smart brushes (path, lake, cliff, hills, trees...), which join edges by themselves. Made with the editor's own artwork, one step of world_undo. With no kind: how to use it (read that first).", World = true)]
    [Arg("kind", "string?", "which", OneOf = new[] { "terrain", "village", "dungeon", "cave", "encounters", "world", "brush" })]
    [Arg("map", "any?", "the map it is made on; dungeon, cave: where its entrance stands (none: rooms only)")]
    [Arg("list", "boolean?", "true: only the options there are, with what they are now and may be")]
    [Arg("options", "object?", "{\"its name in the editor\": value}, e.g. {\"Seed\": 7, \"Biome\": \"Forest\"}")]
    [Arg("brush", "string?", "kind brush: which one (\"Dirt path\", \"Lake\"...)")]
    [Arg("way", "array?", "brush: the tiles a stroke goes through, [[x,y],[x,y]...]; several strokes: a list of such lists")]
    [Arg("area", "array?", "brush, village: [x, y, w, h] in tiles")]
    [Arg("at", "array?", "[x, y]: the village's middle, a building's or the entrance's place")]
    [Arg("preview", "boolean?", "true: only SHOW it, change nothing (the same call without it makes the same)")]
    internal static Answer Generate(Args a)
    {
        if (!a.Has("kind")) return new Answer(Guide());
        string kind = a.Text("kind");
        if (W.Shapes != null || W.DungeonTool != null || W.WorldDialog != null) throw new ToolException("A draft is open in the editor: apply it or cancel it first (editor_look shows it, editor_do presses).");
        if (kind != "brush" && (a.Has("brush") || a.Has("way"))) throw new ToolException("brush and way are for kind \"brush\"");
        return WorldHost.Run(() => Make(kind, a));
    }

    internal static string Guide()
    {
        using var s = typeof(BuildTools).Assembly.GetManifestResourceStream("build.md");
        return new StreamReader(s).ReadToEnd();
    }

    private static async Task<Answer> Make(string kind, Args a)
    {
        bool rooms = kind is "dungeon" or "cave", list = a.Flag("list"), preview = a.Flag("preview");
        if (W.VanillaOnly && kind is not ("dungeon" or "cave" or "brush")) throw new ToolException("This world is set to the game's own tiles only (Vanilla), which have no generator: in the editor, at the top, \"Expanded\" allows it (editor_read, find \"Expanded\"); or paint with kind \"brush\".");
        // the map it is made on, open on its lower layer
        if (!rooms || a.Has("map") && !list)
        {
            var (on, id) = a.Has("map") ? WorldTools.MapOf(a["map"]) : kind == "world" || list ? (MapKind.Field, W.World.Maps.FirstOrDefault()?.Id ?? throw new ToolException("The world has no map of its own: map_set makes one.")) : throw new ToolException($"map: which map? ({string.Join(", ", W.World.Maps.Select(x => $"{x.Id} {x.Name}"))})");
            if (on != MapKind.Field && kind != "brush") throw new ToolException("This is made on a map of the project's own (map_set makes one), not in the game's areas and rooms.");
            if (!rooms)
            {
                await W.Open(W.Find(on, id));
                W.SetLayer(EditLayer.Lower);
                await Calm();
            }
        }
        var before = new Before(W.OpenNode is { Kind: not MapKind.Room } n ? n.Kind == MapKind.Field ? 0x100000 + n.Id : n.Id : -1, list || preview ? null : await W.Problems());
        var answer = new Answer();
        Task whole = Task.CompletedTask;
        try
        {
            string said = kind switch
            {
                "terrain" => await Terrain(a, answer, list, preview),
                "dungeon" or "cave" => await Rooms(a, answer, kind == "cave", list, preview),
                "world" => await World(a, answer, list, preview, t => whole = t),
                _ => await Painted(kind, a, answer, list, preview, t => whole = t),
            };
            if (list) return new Answer(said);
            if (preview) return First(answer, $"PREVIEW, nothing is changed. {said}\nThe same call without \"preview\" makes it.");
            return First(answer, said + await before.Tell(kind is "terrain" or "brush" or "encounters"));
        }
        finally
        {
            // whatever happened, no window of it stays
            if (W.DungeonTool is { } d) { d.Picker?.Close(); d.Close(); await W.DungeonFinished; }
            if (W.WorldDialog is { } g) g.Close();
            if (W.Shapes is { } s) { if (s.Studio) { W.FinishGenerator(false); await W.GeneratorCommit; } else s.Close(); }
            try { await whole; } catch (Exception e) when (e is InvalidOperationException or ToolException) { }
        }
    }

    private static Answer First(Answer pictures, string text)
    {
        pictures.Content.Insert(0, new JsonObject { ["type"] = "text", ["text"] = text });
        return pictures;
    }

    // ---------------------------------------------------------------- time

    private static async Task Until(Func<bool> done, int seconds = 120)
    {
        var end = DateTime.UtcNow.AddSeconds(seconds);
        while (!done()) { if (DateTime.UtcNow > end) throw new ToolException($"The editor was not ready after {seconds} seconds. {W.RemoteState}"); await Task.Delay(15); }
    }

    /// <summary>Until the preview that the last option asked for is drawn (each one asks for a new one).</summary>
    private static async Task Drawn(Func<Task> pending)
    {
        for (Task t = null; t != pending(); await Task.Delay(40)) await (t = pending());
    }

    private static Task Calm() => Until(() => !W.RemoteBusy);

    private static ToolException Cannot(string what) => new($"The editor did not open {what}: {W.RemoteState}");

    // ---------------------------------------------------------------- the kinds

    private static async Task<string> Terrain(Args a, Answer answer, bool list, bool preview)
    {
        W.OpenGenerator();
        var s = W.Shapes is { Studio: true } ? W.Shapes : throw Cannot("its terrain generator");
        var panel = new Options((Control)((Panel)W.Content).Children[^1], s, hidden: true);
        await Drawn(() => s.Pending);
        if (list) return panel.Tell();
        panel.Set(a.Object("options") ?? new());
        await Drawn(() => s.Pending);
        string said = Plain(s.GeneratorStatus.Text);
        bool can = s.ApplyButton.IsEnabled;
        answer.Picture(Fit(s.CanvasMap.Bitmap));
        if (!can) throw new ToolException($"Nothing to apply: {said}");
        if (!preview) { W.FinishGenerator(true); await W.GeneratorCommit; await Calm(); }
        return said;
    }

    private static async Task<string> Painted(string kind, Args a, Answer answer, bool list, bool preview, Action<Task> begun)
    {
        string brush = a.Text("brush");
        var task = W.ShapePaint(kind switch { "village" => "Generate village", "encounters" => "Populate enemies", _ => null });
        begun(task);
        var s = W.Shapes ?? throw Cannot("it here");
        if (kind == "brush")
        {
            var there = s.Material.Items.OfType<string>().ToList();
            string names = $"The brushes of this map: {string.Join(" | ", there)}";
            if (brush == null) return list ? names : throw new ToolException("brush: which one? " + names);
            s.Material.SelectedItem = there.FirstOrDefault(x => x.Equals(brush, StringComparison.OrdinalIgnoreCase)) ?? throw new ToolException($"No brush \"{brush}\". {names}");
        }
        var panel = new Options(s, s);
        await Drawn(() => s.Pending);
        if (list) return panel.Tell();
        panel.Set(a.Object("options") ?? new());
        await Drawn(() => s.Pending);

        // the strokes, as the mouse makes them
        void Stroke(IReadOnlyList<PixelPoint> l)
        {
            foreach (var p in l) if (p.X < 0 || p.Y < 0 || p.X >= Across(s) || p.Y >= Down(s)) throw new ToolException($"{p.X},{p.Y} is outside the map: 0 to {Across(s) - 1}, 0 to {Down(s) - 1}");
            s.CanvasMap.TestPress(l[0], false);
            foreach (var p in l.Skip(1)) s.CanvasMap.TestDrag(p);
            s.CanvasMap.TestRelease(l[^1]);
        }
        static PixelPoint Tile(JsonNode v) => v is JsonArray { Count: 2 } p ? new((int)p[0], (int)p[1]) : throw new ToolException("a tile is [x, y]");
        if (a.List("area") is { } r)
        {
            if (r.Count != 4 || (int)r[2] < 1 || (int)r[3] < 1) throw new ToolException("area: [x, y, width, height]");
            var from = new PixelPoint((int)r[0], (int)r[1]);
            if (kind == "brush" && s.Shape.IsEnabled && s.Shape.SelectedIndex == 0) s.Shape.SelectedIndex = 1;
            Stroke([from, new(from.X + (int)r[2] - 1, from.Y + (int)r[3] - 1)]);
            await Drawn(() => s.Pending);
        }
        if (a.List("at") is { } at) { Stroke([Tile(at)]); await Drawn(() => s.Pending); }
        if (a.List("way") is { Count: > 0 } way)
            foreach (var l in way[0] is JsonArray { Count: > 0 } f && f[0] is JsonArray ? way.Select(x => x.AsArray()) : [way]) { Stroke(l.Select(Tile).ToList()); await Drawn(() => s.Pending); }

        string said = Plain(kind == "encounters" ? Options.LastWords(s, 1) : s._count.Text);
        bool can = s.ApplyButton.IsEnabled;
        if (!can) throw new ToolException($"Nothing to apply: {said}{(s.PlacementReason is { Length: > 0 } why && said?.Contains(why) != true ? " " + why : "")}{(kind == "brush" && !a.Has("way") && !a.Has("at") && !a.Has("area") ? " (give way, at or area: where to paint)" : "")}");
        answer.Picture(kind == "encounters" ? WorldHost.Look(s) : Fit(s.CanvasMap.Bitmap));
        if (kind == "village") said += $"\nfront doors at {string.Join(", ", s.VillageDoors.Select(d => $"{d.X},{d.Y}"))}";
        if (!preview) { Options.Press(s.ApplyButton); await task; await Calm(); }
        return said;
    }

    // (what is said at the end too)
    private static string Plain(string s) => Regex.Replace((s ?? "").Replace("\n", ", "), @"(  ·  |, )?one undo step", "", RegexOptions.IgnoreCase).Replace("  ·  ", ", ");

    private static int Across(MainWindow.ShapeWindow s) => s.CanvasMap.Bitmap.PixelSize.Width / s.CanvasMap.CellSize;
    private static int Down(MainWindow.ShapeWindow s) => s.CanvasMap.Bitmap.PixelSize.Height / s.CanvasMap.CellSize;

    private static async Task<string> Rooms(Args a, Answer answer, bool cave, bool list, bool preview)
    {
        if (cave) W.StartCaveSketch(); else W.StartDungeonSketch();
        var d = W.DungeonTool ?? throw Cannot("its " + (cave ? "cave" : "dungeon") + " window");
        await Drawn(() => d.Pending);
        var panel = new Options(d, d);
        if (list) return panel.Tell(new Dictionary<string, string> { [Portal] = (cave ? "cliff" : "facade") + " (or portal; with map)" });
        var given = a.Object("options")?.DeepClone().AsObject() ?? new();
        string gate = (string)given[Portal];
        given.Remove(Portal);
        given.Remove("Overworld entrance");   // (map says it)
        panel.Set(given);
        await Drawn(() => d.Pending);
        if (!a.Has("map")) { d.Outside.IsChecked = false; await Drawn(() => d.Pending); }
        else await Entrance(d, WorldTools.MapOf(a["map"]), gate, a.List("at"));
        if (!d.ApplyButton.IsEnabled) throw new ToolException($"It cannot be made so: {d.Notice}");
        answer.Picture(WorldHost.Look(d));
        string said = $"\"{d.PlaceName.Text}\", {(d.Linked ? $"its entrance{(d.Site.Arch ? "" : $", a portal{(gate == null ? " (no clear place there for a front)" : "")},")} on \"{d.Site.Map.Name}\" at {d.Door.Value.X},{d.Door.Value.Y}" : "no entrance outdoors (give map for one; or an event's transfer leads in)")}";
        if (preview) return said;
        Options.Press(d.ApplyButton);
        await d.Pending;
        if (!d.Accepted) throw new ToolException($"The editor did not make it: {d.Notice}\nAnother Seed, or fewer rooms, helps.");
        await W.DungeonFinished;
        await Calm();
        return said;
    }

    // the window where a person clicks the entrance's place
    private static async Task Entrance(MainWindow.DungeonWindow d, (MapKind Kind, int Id) map, string gate, JsonArray at)
    {
        if (!d.MoveEntrance.IsEnabled) throw new ToolException("No map can take an entrance: map_set makes one.");
        Options.Press(d.MoveEntrance);
        await Until(() => d.Picker != null);
        var p = d.Picker;
        await p.Pending;
        // (two maps may have one name)
        string name = W.Find(map.Kind, map.Id)?.Name;
        foreach (int i in Enumerable.Range(0, p.MapsBox.ItemCount).Where(i => (string)p.MapsBox.Items[i] == name))
        {
            if (p.MapsBox.SelectedIndex != i) { p.MapsBox.SelectedIndex = i; await p.Pending; }
            if (p.Site?.Map is { } m && m.Kind == map.Kind && m.Id == map.Id) break;
        }
        if (p.Site?.Map is not { } found || found.Kind != map.Kind || found.Id != map.Id) throw new ToolException($"\"{name}\" cannot take an entrance.");
        if (gate != null)
        {
            int want = gate.Contains("portal", StringComparison.OrdinalIgnoreCase) ? 1 : 0;
            if (p.Kind.SelectedIndex != want) { if (!p.Kind.IsEnabled) throw new ToolException("Only a portal can stand there."); p.Kind.SelectedIndex = want; await p.Pending; }
        }
        PixelPoint? tile = at is { Count: 2 } ? new((int)at[0], (int)at[1]) : p.Site.Suggested;
        if (tile is { } t) p.CanvasMap.TestPress(t, false);
        if (!p.Use.IsEnabled)
        {
            string near = tile is { } q ? string.Join(", ", p.Site.Spots.OrderBy(s => Math.Abs(s.X - q.X) + Math.Abs(s.Y - q.Y)).Take(6).Select(s => $"{s.X},{s.Y}")) : "";
            throw new ToolException($"No room for the entrance {(tile is { } w ? $"at {w.X},{w.Y}" : "on that map")}: {(near == "" ? $"clear, level ground is needed{(W.World.Start is { Room: null } g && map.Kind == MapKind.Field && g.Map == map.Id ? $" that Link can walk to from his start ({g.X},{g.Y}: start_set moves it, if he is shut in there)" : "")}. Brush \"Reset ground\" makes some; the option \"Entrance\": \"portal\" needs less" : "free near it are " + near)}");
        }
        Options.Press(p.Use);
        await Until(() => d.Picker == null);
        await Drawn(() => d.Pending);
    }

    private static async Task<string> World(Args a, Answer answer, bool list, bool preview, Action<Task> begun)
    {
        var task = W.OpenContinent();
        begun(task);
        await Until(() => W.WorldDialog != null || task.IsCompleted);
        var g = W.WorldDialog ?? throw Cannot("its world generator");
        var panel = new Options(g, g, hidden: true);
        async Task Planned() { await Task.Delay(300); await Until(() => !g.LiveState.Contains("pending=True") && !g.LiveState.Contains("drawing=True")); }
        await Planned();
        if (list) return panel.Tell();
        panel.Set(a.Object("options") ?? new());
        await Planned();
        string Words() => Options.LastWords(g);
        if (!g.Generate.IsEnabled) throw new ToolException($"It cannot be made so: {Words()}");
        string said = $"{g.Plan.Hubs.Length * (g.Night == null ? 1 : 2)} maps, {g.Plan.Width} x {g.Plan.Height} tiles in all, seed {g.Plan.Seed}. {Regex.Match(Words() ?? "", @"\d+ villages?.*").Value.Replace("   ·   ", ", ")}";
        answer.Picture(WorldHost.Look(g));
        if (preview) return said;
        Options.Press(g.Generate);
        await Until(() => task.IsCompleted || g.Failure != null && !g.Busy, 540);
        if (g.Failure != null) throw new ToolException($"The editor did not make it: {g.Failure.Message}");
        await task;
        await Calm();
        return said;
    }

    // ---------------------------------------------------------------- what was made

    private sealed class Before(int key, List<MainWindow.Problem> old)
    {
        private readonly long _tiles = Tiles(key);
        private static long Tiles(int key)
        {
            long n = 17;
            if (key >= 0) foreach (bool upper in new[] { false, true }) foreach (int t in W.RemoteTiles(key, upper)) n = unchecked(n * 31 + t);
            return n;
        }
        private readonly HashSet<int> _maps = W.World.Maps.Select(m => m.Id).ToHashSet(), _rooms = W.RemotePlaces.Rooms.Select(r => r.Id).ToHashSet();
        private readonly HashSet<string> _events = W.RemoteBook.Events.Select(Key).ToHashSet();
        private readonly string _step = W.UndoLabel(true);
        private static string Key(ScriptEvent e) => $"{e.Map}/{e.Id}";

        public async Task<string> Tell(bool small)
        {
            var o = new StringBuilder();
            void Row(string what, IEnumerable<string> l, int most = 40) { var all = l.ToList(); if (all.Count > 0) o.Append($"\n{what} ({all.Count}): {string.Join("; ", all.Take(most))}{(all.Count > most ? "; ..." : "")}"); }
            Row("maps made", W.World.Maps.Where(m => !_maps.Contains(m.Id)).Select(m => $"{m.Id} \"{m.Name}\" {m.Width} x {m.Height}"));
            foreach (var place in W.RemotePlaces.Rooms.Where(r => !_rooms.Contains(r.Id)).GroupBy(r => r.Place))
                Row($"rooms made, place {place.Key} \"{W.RemotePlaces.Place(place.Key)?.Name}\"", place.Select(r => $"{r.Id:X}{(string.IsNullOrEmpty(r.Name) ? "" : $" {r.Name}")}"));
            var made = W.RemoteBook.Events.Where(e => !_events.Contains(Key(e))).ToList();
            bool Leads(ScriptEvent e) => e.Pages.Any(p => p.Commands.Any(c => c.Op == "transfer"));
            Row("doors made", made.Where(Leads).Select(e => $"event {e.Id} \"{e.Name}\" on {e.Map} at {e.X},{e.Y}"), 12);
            Row("other events made", made.Where(e => !Leads(e)).GroupBy(e => $"{e.Map} {e.Name}").Select(x => $"{x.Key}{(x.Count() > 1 ? $" x {x.Count()}" : "")}"), 12);
            string step = W.UndoLabel(true);
            o.Append(step == _step && o.Length == 0 && Tiles(key) == _tiles ? $"\nThe editor says: {W.RemoteState}" : $"\nOne step of world_undo (\"{step}\").");
            if (small) return o.Append(" LOOK: world_picture.").ToString();
            var known = old.Select(p => p.Title + p.Detail).ToHashSet();
            var news = (await W.Problems()).Select((p, i) => (p, N: i + 1)).Where(x => !known.Contains(x.p.Title + x.p.Detail)).ToList();
            var wrong = news.Select(x => x.p).ToList();
            var fix = news.Where(x => x.p.Fix != null).Select(x => x.N).ToList();
            o.Append(wrong.Count == 0 ? "\nworld_check: nothing wrong with it." : $"\nworld_check says {wrong.Count}: {string.Join("; ", wrong.Take(4).Select(p => p.Title))}{(wrong.Count > 4 ? "..." : "")}{(fix.Count > 0 ? $"\nIts repairs: world_check {{\"fix\": [{string.Join(",", fix.Take(60))}]}}" : "")}");
            return o.Append("\nLOOK: world_picture of the map and of a room or two.").ToString();
        }
    }

    private static byte[] Fit(Bitmap b)
    {
        var m = new MemoryStream();
        b.Save(m);
        var (px, w, h) = Png.Read(m.ToArray(), solid: true);
        // small ones bigger, big ones smaller: what an AI's eye takes
        int big = Math.Clamp(1400 / Math.Max(w, h), 1, 3), less = (Math.Max(w, h) + 1399) / 1400;
        if (big == 1 && less == 1) return m.ToArray();
        int nw = w * big / less, nh = h * big / less;
        var o = new uint[nw * nh];
        for (int y = 0; y < nh; y++)
            for (int x = 0; x < nw; x++)
            {
                if (less == 1) { o[y * nw + x] = px[y / big * w + x / big]; continue; }
                uint r = 0, g = 0, l = 0, n = 0;
                for (int v = y * less; v < Math.Min(h, (y + 1) * less); v++) for (int u = x * less; u < Math.Min(w, (x + 1) * less); u++) { uint c = px[v * w + u]; r += c & 255; g += c >> 8 & 255; l += c >> 16 & 255; n++; }
                o[y * nw + x] = 0xff000000 | l / n << 16 | g / n << 8 | r / n;
            }
        return Png.Write(o, nw, nh);
    }
}
