using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.ZeldaGame;
using Canvas = Avalonia.Controls.Canvas;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private List<DoorGroup> GroupsFor(int room) =>
        _book.DoorGroups?.Where(g => g?.Room == room && g.Valid).ToList() ?? new();

    private static int InputKey(PuzzlePin p) => p.X / 8 + p.Y / 8 * 64 + (p.Layer == 2 ? 4096 : 0) + (p.Kind == "Switch" ? 8192 : p.Kind == "Block" ? 16384 : 0);

    private static bool IsInput(PuzzlePin p) => p.Kind is "Torch" or "Switch" or "Block";
    private static bool IsGate(RoomShape shape, PuzzlePin p) => p.Kind == "Lock" || p.Kind == "Shutter" &&
        shape.Doors[p.Layer][p.Index].DoorType is RoomDoorType.Shutter or RoomDoorType.Shutters;
    private static bool Targets(RoomShape shape, PuzzlePin p, DoorGroup group)
    {
        if (!IsGate(shape, p)) return false;
        var d = shape.Doors[p.Layer][p.Index];
        return (p.Kind == "Lock" ? (int)d.DoorType : 0) == group.KeyType && (int)d.Side == group.Side && d.Position == group.Position;
    }

    private void ChangeGroup(MapNode room, DoorGroup old, DoorGroup next)
    {
        var step = Begin(next == null ? "Remove door group" : "Connect door group", new[] { "book" }, room, session: false);
        var groups = _book.DoorGroups ??= new();
        if (old != null) groups.Remove(old);
        if (next != null) groups.Add(next);
        if (groups.Count == 0) _book.DoorGroups = null;
        End(step);
        ShowStory(_storyId, true);
    }

    private async Task OpenGroupRoom(MapNode room)
    {
        ShowEditor();
        if (_open != room) { HideGenerators(); Select(room); await Open(room); }
        ShowInTree(room);
    }

    private void GroupGraph(MapNode room, RoomShape shape, List<PuzzlePin> pins, List<DoorGroup> groups,
        ContentControl graph, StackPanel info, Action<DoorGroup> edit, Action back)
    {
        var nodes = new List<ScriptEvent>();
        var edges = new List<(int From, int To, string Label)>();
        var captions = new Dictionary<int, string>();
        var owner = new Dictionary<int, DoorGroup>();
        int Add(DoorGroup g, string kind, string name, string detail)
        {
            int id = nodes.Count + 1;
            captions[id] = kind; owner[id] = g;
            nodes.Add(new ScriptEvent { Id = id, Name = name, Map = detail });
            return id;
        }
        foreach (var g in groups)
        {
            int gate = Add(g, "Trigger group", g.Name, $"Needs {g.Required} of {g.Inputs.Length}");
            foreach (int key in g.Inputs)
            {
                var p = pins.FirstOrDefault(p => IsInput(p) && InputKey(p) == key);
                edges.Add((Add(g, "Input", p?.Detail ?? "Missing input", p?.Where ?? "Reconnect on map"), gate, "Counts"));
            }
            var door = pins.FirstOrDefault(p => Targets(shape, p, g));
            edges.Add((gate, Add(g, "Independent door", door?.Detail ?? "Missing door", door?.Where ?? "Reconnect on map"), g.KeyType == 0 ? "Opens" : "Enables key"));
        }
        void Inspect(int id)
        {
            var g = owner[id];
            info.Children.Clear();
            void B(string title, Action act, string name)
            {
                var b = new Button { Content = title, Name = name };
                b.Click += (_, _) => act(); info.Children.Add(b);
            }
            B("Room rules", back, "GroupBack");
            B("New independent group", () => edit(null), "GroupNew");
            void Note(string s, IBrush ink) => info.Children.Add(new TextBlock { Text = s, TextWrapping = TextWrapping.Wrap, Foreground = ink });
            Note(g.Name, Ui.Gold);
            string effect = g.KeyType == 0 ? "opens this shutter" : "enables this lock";
            string condition = g.Inputs.Length == 1 ? "One active input" : $"Activating {g.Required} of {g.Inputs.Length} inputs";
            Note($"{condition} {effect}. " + (g.CompletionId == Guid.Empty ? "The condition must stay active." : "The solution is remembered per save file."), Ui.Cream);
            if (g.KeyType != 0) Note("Solve first, then use the matching key.", Ui.Gold);
            if (g.Inputs.Any(k => (k & 8192) != 0))
                Note(g.WeightedPlates ? "Link or a block can hold a switch." : "Only Link can hold a switch.", Ui.Muted);
            B("Edit on map", () => edit(g), "GroupEdit");
            info.Children.Add(PuzzleInspector(room, shape, g));
            foreach (var n in nodes.Where(n => owner[n.Id] == g && captions[n.Id] != "Trigger group"))
                Note(n.Name + " / " + n.Map, n.Name.StartsWith("Missing") ? Ui.Bad : Ui.Muted);
            B("Open room", () => _ = OpenGroupRoom(room), "GroupLocate");
            B("Remove group", () => ChangeGroup(room, g, null), "GroupRemove");
            foreach (var other in groups.Where(x => x != g)) B(other.Name, () => Inspect(nodes.First(n => owner[n.Id] == other).Id), "OtherGroup" + groups.IndexOf(other));
        }
        graph.Content = StoryCanvas(nodes, edges, 1, Inspect, id => edit(owner[id]), captions, doorGroups: true);
        Inspect(1);
    }
}