using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.VisualTree;
using Avalonia.Media;
using Triforge.Api;
using DoorGroup = Triforge.Api.DoorGroup;
using Canvas = Avalonia.Controls.Canvas;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed record PuzzlePin(string Kind, int X, int Y, int Layer, int Index, string Detail)
    {
        public bool Output => Kind is "Shutter" or "Chest" or "Lock";
        public string Where => $"Cell {X / 8}, {Y / 8} / L{Layer + 1}";
    }

    internal List<PuzzlePin> PuzzlePins(int room, RoomShape shape)
    {
        var pins = new List<PuzzlePin>();
        void Points(List<ushort> positions, string kind)
        {
            for (int i = 0; i < positions.Count; i++)
            {
                int raw = positions[i], p = (raw & 0x3fff) / 2;
                pins.Add(new(kind, p % 64 * 8, p / 64 * 8, (raw & 0x4000) == 0 ? 0 : 2, i, kind));
            }
        }
        Points(shape.Torches, "Torch");
        Points(shape.Blocks, "Block");
        var switches = _rm.Secrets(room).Where(s => s.Data == 0x88).Select(s => (int)s.Position).ToHashSet();
        for (int l = 0; l < 3; l++)
        {
            for (int i = 0; i < shape.Objects[l].Count; i++)
            {
                var o = shape.Objects[l][i];
                if (RoomObjectBytes.IsChest(o) && !RoomObjectBytes.IsBigChest(o)) pins.Add(new("Chest", o.X * 8, o.Y * 8, l, i, "Chest"));
                else if (RoomObjectBytes.Family(o) == 3 && RoomObjectBytes.Id(o) == 0x13)
                    pins.Add(new("Switch", o.X * 8, o.Y * 8, l, i, "Floor switch"));
                else if (RoomObjectBytes.IsPot(o) && switches.Contains(RoomObjectBytes.PotPlace(o, l)))
                    pins.Add(new("Switch", o.X * 8, o.Y * 8, l, i, "Switch under pot"));
            }
            for (int i = 0; i < shape.Doors[l].Count; i++)
            {
                var d = shape.Doors[l][i];
                if (d.Position >= 12 || d.DoorType is not (RoomDoorType.SmallKey or RoomDoorType.BigKey or RoomDoorType.Shutters or RoomDoorType.Shutter or RoomDoorType.ShutterTrapUpRight or RoomDoorType.ShutterTrapDownLeft)) continue;
                var (x, y, w, h) = RoomLook.DoorFrame((int)d.Side, d.Position);
                bool locked = d.DoorType is RoomDoorType.SmallKey or RoomDoorType.BigKey;
                pins.Add(new(locked ? "Lock" : "Shutter", x + w / 2 - 8, y + h / 2 - 8, l, i, locked ? $"{d.Side} {(d.DoorType == RoomDoorType.SmallKey ? "small" : "big")} key" : $"{d.Side} shutter"));
            }
        }
        return pins;
    }

    private PuzzlePin PinForItem(int room, RoomShape shape, RoomItem item) =>
        item == null ? null : PuzzlePins(room, shape).FirstOrDefault(p => p.Index == item.Index && p.Layer == item.Layer &&
            item.Kind == (p.Kind switch { "Torch" => RoomItemKind.Torch, "Block" => RoomItemKind.Block, "Shutter" or "Lock" => RoomItemKind.Door, _ => RoomItemKind.Object }));
    private bool _wireOpening;
    private PuzzlePin _startPin;
    private void ConnectFromRoom(MapNode room, PuzzlePin pin)
    {
        _puzzleRoom = room.Id;
        _puzzleSlot = _props.Header(room.Id)[5] == 0 ? 0 : 1;
        _startPin = pin;
        _wireOpening = true;
        try { ShowStory(_storyId, true); } finally { _startPin = null; _wireOpening = false; }
    }

    internal static byte PinRule(string input, string target, bool toggle) => (input, target) switch
    {
        ("Torch", "Shutter") => 51,
        ("Torch", "Chest") => 62,
        ("Block", "Shutter") => 19,
        ("Block", "Chest") => 60,
        ("Switch", "Shutter") => toggle ? (byte)23 : (byte)22,
        ("Switch", "Chest") => 39,
        _ => 0
    };

    private async Task PuzzleMap(MapNode room, RoomShape shape, byte[] header, List<PuzzlePin> pins,
        ContentControl graph, StackPanel info, Action back, PuzzlePin start, bool custom = false, DoorGroup edit = null)
    {
        if (start?.Kind == "Lock") custom = true;
        var loading = new TextBlock { Text = "Drawing room...", Margin = new Thickness(16) };
        graph.Content = loading;
        info.Children.Clear();
        Button ButtonFor(string title, string name, Action click)
        {
            var b = new Button { Content = title, Name = name };
            b.Click += (_, _) => click();
            return b;
        }
        var backButton = ButtonFor("Back to graph", "WireBack", back);
        info.Children.Add(backButton);
        try
        {
            var mp = await GameEngine.Room(room.Id, header, shape);
            if (graph.Content != loading || _puzzleRoom != room.Id || !graph.IsAttachedToVisualTree()) return;
            if (mp == null) { loading.Text = "Could not draw the room."; return; }
            var bitmap = Bitmaps.From(mp.Picture);
            var board = new Canvas { Width = 512, Height = 512, Name = "WireBoard" };
            var picture = new Image { Width = 512, Height = 512, Source = bitmap };
            RenderOptions.SetBitmapInterpolationMode(picture, Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            board.Children.Add(picture);
            board.DetachedFromVisualTree += (_, _) => bitmap.Dispose();
            var paths = new Canvas { Width = 512, Height = 512, IsHitTestVisible = false };
            board.Children.Add(paths);
            var view = new Viewbox { Child = board, Stretch = Stretch.Uniform, Margin = new Thickness(6) };
            graph.Content = view;
            var controls = new StackPanel { Spacing = 10 };
            info.Children.Add(controls);
            PuzzlePin input = start?.Output == false ? start : null, output = start?.Output == true ? start : null;
            bool toggle = false;
            var badges = new Dictionary<PuzzlePin, Button>();
            var marks = new Dictionary<PuzzlePin, Button>();
            var numbers = new Dictionary<PuzzlePin, string>();
            var selected = new HashSet<PuzzlePin>();
            if (edit != null)
            {
                foreach (var p in pins.Where(p => IsInput(p) && edit.Inputs.Contains(InputKey(p)))) selected.Add(p);
                output = pins.FirstOrDefault(p => Targets(shape, p, edit));
            }
            else if (input != null && IsInput(input)) selected.Add(input);
            var title = new TextBox { Name = "GroupName", Text = edit?.Name ?? $"Group {GroupsFor(room.Id).Count + 1}" };
            var weight = new CheckBox { Name = "WeightOnPlates", Content = "Blocks can hold floor switches", IsChecked = edit?.WeightedPlates ?? false };
            var persist = new CheckBox { Name = "RememberSolved", Content = "Remember solved per save file", IsChecked = (edit?.CompletionId ?? Guid.Empty) != Guid.Empty };
            int count = edit?.Required ?? 0;
            bool all = edit == null || edit.Required == edit.Inputs.Length;
            void DrawGroup()
            {
                void Note(string s, IBrush color) => controls.Children.Add(new TextBlock { Text = s, Foreground = color, TextWrapping = TextWrapping.Wrap });
                Note("One door · independent group", Ui.Gold);
                controls.Children.Add(title);
                Note("Pick torches, floor switches or movable blocks, then one shutter or key door. Click again to deselect an input.", Ui.Cream);
                foreach (var (p, b) in marks)
                {
                    bool active = selected.Contains(p) || p == output;
                    bool allowed = IsInput(p) || IsGate(shape, p);
                    var ink = p.Output ? Ui.Gold : Ui.Ok;
                    b.IsEnabled = badges[p].IsEnabled = allowed;
                    b.Opacity = badges[p].Opacity = allowed ? 1 : 0.28;
                    b.Background = Brushes.Transparent; b.BorderBrush = ink;
                    badges[p].Background = active ? ink : Ui.Island;
                    badges[p].Foreground = active ? Ui.MapBack : ink;
                    b.BorderThickness = new Thickness(active ? 3 : 1);
                    if (output != null && selected.Contains(p))
                        paths.Children.Add(new Avalonia.Controls.Shapes.Line { StartPoint = new Point(p.X + 8, p.Y + 8), EndPoint = new Point(output.X + 8, output.Y + 8), Stroke = Ui.Ok, StrokeThickness = 2 });
                }
                Note("Inputs / " + (selected.Count == 0 ? "None" : string.Join(", ", selected.Select(p => numbers[p]))), Ui.Ok);
                Note("Door / " + (output == null ? "None" : numbers[output] + " " + output.Detail), Ui.Gold);
                int n = selected.Count;
                if (n > 0)
                {
                    count = all ? n : Math.Clamp(count, 1, n);
                    var threshold = new ComboBox
                    {
                        Name = "GroupCount",
                        HorizontalAlignment = HorizontalAlignment.Stretch,
                        ItemsSource = Enumerable.Range(1, n).Select(i => n == 1 ? "This input active" : i == n ? $"All {n} active" : i == 1 ? "Any one active" : $"At least {i} of {n} active").ToArray(),
                        SelectedIndex = count - 1
                    };
                    threshold.SelectionChanged += (_, _) => { if (threshold.SelectedIndex >= 0) { count = threshold.SelectedIndex + 1; all = count == n; } };
                    controls.Children.Add(threshold);
                }
                if (selected.Any(p => p.Kind == "Switch")) controls.Children.Add(weight);
                controls.Children.Add(persist);
                if (selected.Any(p => p.Kind == "Block")) Note("Push the selected block in any direction. It counts until you leave the room.", Ui.Muted);
                Note(output?.Kind == "Lock" ? "Solve first, then use the matching key. Unlocking follows the usual game rules." : "Without memory the shutter closes when the condition stops and the doorway is clear.", Ui.Muted);
                var issue = new TextBlock { Foreground = Ui.Bad, TextWrapping = TextWrapping.Wrap };
                controls.Children.Add(issue);
                var save = ButtonFor("Save group and view graph", "SaveGroup", () =>
                {
                    if (output == null || n == 0) return;
                    string name = title.Text?.Trim();
                    var others = GroupsFor(room.Id).Where(g => g != edit).ToList();
                    if (string.IsNullOrWhiteSpace(name) || name.Length > 40 || others.Any(g => string.Equals(g.Name, name, StringComparison.OrdinalIgnoreCase)))
                    { issue.Text = "Choose a unique name of 1 to 40 characters."; return; }
                    if (others.Any(g => Targets(shape, output, g))) { issue.Text = "Another group already owns this door."; return; }
                    if (!_ro.Get(room.Id).SameAs(shape) || edit != null && !GroupsFor(room.Id).Contains(edit)) { issue.Text = "Room changed. Reopen the map."; return; }
                    var d = shape.Doors[output.Layer][output.Index];
                    var group = new DoorGroup { Room = room.Id, Side = (int)d.Side, Position = d.Position, Name = name, Required = count, WeightedPlates = weight.IsChecked == true && selected.Any(p => p.Kind == "Switch"), Inputs = selected.Select(InputKey).Order().ToArray() };
                    group.KeyType = output.Kind == "Lock" ? (int)d.DoorType : 0;
                    if (persist.IsChecked == true) group.CompletionId = edit != null && edit.CompletionId != Guid.Empty ? edit.CompletionId : Guid.NewGuid();
                    if (!group.Valid || pins.Count(p => Targets(shape, p, group)) != 1 || group.Inputs.Any(k => pins.Count(p => IsInput(p) && InputKey(p) == k) != 1))
                    { issue.Text = "Resolve overlapping inputs or doors first."; return; }
                    ChangeGroup(room, edit, group);
                });
                save.Classes.Add("gold");
                save.IsEnabled = n > 0 && output != null;
                controls.Children.Add(save);
                if (!pins.Any(p => IsGate(shape, p))) Note("Place a regular shutter or a small or big key door first.", Ui.Bad);
                foreach (var p in pins.Where(p => IsInput(p) || IsGate(shape, p)))
                    controls.Children.Add(ButtonFor($"{numbers[p]}   {p.Detail} / {p.Where}", "Choose" + numbers[p], () => Pick(p)));
            }
            void Pick(PuzzlePin pin)
            {
                if (!custom && pin.Kind == "Lock") { custom = true; if (input != null && IsInput(input)) selected.Add(input); }
                if (custom)
                {
                    if (IsGate(shape, pin)) output = pin;
                    else if (IsInput(pin) && !selected.Add(pin)) selected.Remove(pin);
                }
                else if (pin.Output) output = pin; else input = pin;
                Draw();
            }
            foreach (var group in pins.GroupBy(p => p.Kind))
            {
                int index = 0;
                foreach (var p in group)
                {
                    var code = (p.Kind switch { "Shutter" => "D", "Switch" => "S", _ => p.Kind[..1] }) + (++index);
                    numbers[p] = code;
                    var badge = ButtonFor(code, "Badge" + code, () => Pick(p));
                    badge.Width = 25; badge.Height = 16; badge.MinHeight = badge.MinWidth = 0; badge.Padding = new Thickness(0);
                    badge.FontSize = 10; badge.HorizontalContentAlignment = HorizontalAlignment.Center;
                    Canvas.SetLeft(badge, Math.Clamp(p.X - 4, 0, 487));
                    Canvas.SetTop(badge, p.Y >= 20 ? p.Y - 19 : p.Y + 19);
                    badges[p] = badge;
                    board.Children.Add(badge);
                    var b = ButtonFor("", "Wire" + code, () => Pick(p));
                    b.Width = 26; b.Height = 24; b.MinHeight = 0; b.MinWidth = 0; b.FontSize = 11;
                    b.Padding = new Thickness(0); b.HorizontalContentAlignment = HorizontalAlignment.Center;
                    b.BorderThickness = new Thickness(2);
                    string description = $"{code} · {p.Detail} / {p.Where}";
                    ToolTip.SetTip(b, description);
                    ToolTip.SetTip(badge, description);
                    Avalonia.Automation.AutomationProperties.SetName(b, description);
                    Avalonia.Automation.AutomationProperties.SetName(badge, description);
                    Canvas.SetLeft(b, Math.Clamp(p.X - 5, 0, 486)); Canvas.SetTop(b, Math.Clamp(p.Y - 4, 0, 488));
                    marks[p] = b;
                    board.Children.Add(b);
                }
            }
            void Draw()
            {
                paths.Children.Clear();
                controls.Children.Clear();
                void Note(string text, IBrush color, double size = 13) => controls.Children.Add(new TextBlock
                { Text = text, Foreground = color, FontSize = size, TextWrapping = TextWrapping.Wrap });
                if (custom) { DrawGroup(); return; }
                controls.Children.Add(ButtonFor("New independent group", "StartGroup", () =>
                {
                    custom = true;
                    if (input != null && IsInput(input)) selected.Add(input);
                    if (output != null && !IsGate(shape, output)) output = null;
                    Draw();
                }));
                Note("Connect on map", Ui.Gold, 18);
                Note("Choose a trigger and an effect in either order. You can also use the list below.", Ui.Cream);
                foreach (var (p, b) in marks)
                {
                    bool chosen = p == input || p == output;
                    bool member = p.Kind == input?.Kind || p.Kind == output?.Kind;
                    var ink = p.Output ? Ui.Gold : Ui.Ok;
                    b.Background = Brushes.Transparent;
                    badges[p].Background = chosen ? ink : Ui.Island;
                    badges[p].Foreground = chosen ? Ui.MapBack : ink;
                    b.Foreground = chosen ? Ui.MapBack : ink;
                    b.BorderBrush = ink;
                    b.Opacity = member || (p.Output ? output == null : input == null) ? 1 : 0.6;
                }
                string Label(PuzzlePin pin) => numbers[pin] + "  " + pin.Detail + " / " + pin.Where;
                Note(input == null ? "1   Torch, block or switch" : Label(input), Ui.Ok);
                Note(output == null ? "2   Shutter or chest" : Label(output), Ui.Gold);
                if (!pins.Any(p => !p.Output)) Note("Place a torch, block or floor switch in the room first.", Ui.Bad);
                if (!pins.Any(p => p.Output)) Note("Place a shutter, key door or small chest in the room first.", Ui.Bad);
                if (shape.Objects.SelectMany(l => l).Any(o => RoomObjectBytes.IsBigChest(o))) Note("Big chests are always visible and cannot be hidden by this rule.", Ui.Muted);
                if (input != null && output != null)
                {
                    var sources = pins.Where(p => p.Kind == input.Kind).ToList();
                    var targets = pins.Where(p => p.Kind == output.Kind).ToList();
                    var center = new Point((input.X + output.X) / 2 + 8, (input.Y + output.Y) / 2 + 8);
                    foreach (var p in sources.Concat(targets))
                        paths.Children.Add(new Avalonia.Controls.Shapes.Line
                        {
                            StartPoint = new Point(p.X + 8, p.Y + 8),
                            EndPoint = center,
                            Stroke = p.Output ? Ui.Gold : Ui.Ok,
                            StrokeThickness = p == input || p == output ? 3 : 1.5
                        });
                    if (input.Kind == "Switch" && output.Kind == "Shutter")
                    {
                        var mode = new CheckBox { Content = "Toggle on each press", IsChecked = toggle, Name = "WireToggle" };
                        mode.IsCheckedChanged += (_, _) => { toggle = mode.IsChecked == true; Draw(); };
                        controls.Children.Add(mode);
                    }
                    if (output.Kind == "Shutter" && GroupsFor(room.Id).Any(g => Targets(shape, output, g)))
                    {
                        Note("This shutter is controlled by an independent group. Use the group graph to edit it.", Ui.Gold);
                        return;
                    }
                    byte tag = PinRule(input.Kind, output.Kind, toggle);
                    Note(PuzzleName(tag), Ui.Gold, 16);
                    Note($"Room-wide rule / {sources.Count} input{(sources.Count == 1 ? "" : "s")}, {targets.Count} target{(targets.Count == 1 ? "" : "s")}. " +
                        (input.Kind == "Torch" ? "Any four torches must burn together." : input.Kind == "Switch" && tag == 22 ? "Hold a switch down to open." : "Any qualifying input can trigger it."), Ui.Cream);
                    int existing = header[5] == tag ? 0 : header[6] == tag ? 1 : -1;
                    bool SameEffect(byte v) => output.Kind == "Shutter" ? v is >= 1 and <= 23 or 51 : v is 39 or >= 41 and <= 50 or 60 or 62;
                    var conflicts = Enumerable.Range(0, 2).Where(i => SameEffect(header[i + 5])).ToList();
                    if (existing >= 0)
                    {
                        Note("Already connected in slot " + (existing + 1) + ".", Ui.Ok);
                        controls.Children.Add(ButtonFor(LegacyStoryEnabled ? "View in Story Studio" : "View in Puzzles", "WireExisting", () => { _puzzleSlot = existing; ShowStory(_storyId, true); }));
                    }
                    else if (input.Kind == "Torch" && sources.Count < 4) Note("Add more torches to reach four before connecting.", Ui.Bad);
                    else if (conflicts.Count > 1) Note("Both slots control this effect. Clear one in the graph first.", Ui.Bad);
                    else
                    {
                        int slot = conflicts.Count == 1 ? conflicts[0] : header[5] == 0 ? 0 : header[6] == 0 ? 1 : -1;
                        if (slot < 0) Note("Both slots are occupied. Clear a slot in the graph first.", Ui.Bad);
                        else
                        {
                            byte old = header[slot + 5];
                            if (old != 0) Note($"Replaces slot {slot + 1} / {PuzzleName(old)}. Other slot stays unchanged.", Ui.Gold);
                            var apply = ButtonFor(old == 0 ? "Connect and view graph" : "Replace and view graph", "WireApply", () =>
                            {
                                if (!_ro.Get(room.Id).SameAs(shape) || !_props.Header(room.Id).SequenceEqual(header) || !SetPuzzle(room, slot, old, tag))
                                { Note("Room changed. Return to the graph and try again.", Ui.Bad); return; }
                                _puzzleSlot = slot; _puzzleRoom = room.Id;
                                ShowStory(_storyId, true);
                            });
                            apply.Classes.Add("gold");
                            controls.Children.Add(apply);
                        }
                    }
                }
                if (input != null || output != null) controls.Children.Add(ButtonFor("Clear selection", "WireClear", () => { input = output = null; Draw(); }));
                Note("Room objects", Ui.Muted);
                foreach (var p in pins)
                {
                    var row = ButtonFor(Label(p), "WireList" + numbers[p], () => Pick(p));
                    row.FontSize = 12;
                    controls.Children.Add(row);
                }
            }
            Draw();
        }
        catch (Exception e) { if (graph.Content == loading || graph.Content is Viewbox) graph.Content = new TextBlock { Text = "Cannot draw room. " + e.Message, TextWrapping = TextWrapping.Wrap }; }
    }
}
