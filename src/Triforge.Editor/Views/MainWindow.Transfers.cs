using Avalonia;
using System.Globalization;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private static PixelPoint DoorLanding(int kind, PixelPoint door, PixelSize size)
    {
        var near = FitTransferTile(kind, new(door.X, Math.Clamp(door.Y, 0, size.Height - 1) + 2), size);
        return near == door ? FitTransferTile(kind, new(door.X, door.Y - 1), size) : near;
    }

    // RoomArrival places Link inside the walls. Outdoor exits position his body one tile above his feet.
    private static PixelPoint FitTransferTile(int kind, PixelPoint tile, PixelSize size) => kind == 2
        ? new(Math.Clamp(tile.X, 1, 30), Math.Clamp(tile.Y, 2, 30))
        : new(Math.Clamp(tile.X, 0, size.Width - 1), Math.Clamp(tile.Y, 1, size.Height - 1));

    // The game's exit registry accepts normal overworld areas and resolves quadrant IDs to their parent area.
    private static int TransferArea(int id) => Overworld.GameAreaHead(id & 0x3f) | (id & 0x40);

    private PixelSize? TransferSize(int kind, int id)
    {
        if (kind == 3 && _project.Map(id) is { } field) return new(field.Width, field.Height);
        if (kind == 2 && (id is >= 0 and < MapCatalog.RoomCount || _places.Room(id) != null)) return new(32, 32);
        if (kind != 0 || id is < 0 or >= 0x80) return null;
        int side = MapCatalog.IsLarge(TransferArea(id)) ? 64 : 32;
        return new(side, side);
    }

    private void StartTransferAtEvent(List<int> n, ScriptEvent ev)
    {
        if (StoryMap(ev?.Map ?? OpenMapKey) is not { } map) return;
        int kind = map.Kind switch { MapKind.Field => 3, MapKind.Room => 2, _ => 0 };
        if (TransferSize(kind, map.Id) is not { } size) return;
        n[0] = kind; n[1] = map.Id;
        var tile = ev == null ? new PixelPoint(size.Width / 2, size.Height / 2) : DoorLanding(kind, new(ev.X, ev.Y), size);
        n[2] = tile.X; n[3] = tile.Y;
    }

    private string TransferTitle(int kind, int id) => kind switch
    {
        0 when id is >= 0 and < 0x80 => MapCatalog.AreaName(TransferArea(id)),
        1 when id >= 0 && id < _tables.Entrances.Count => Events.EntranceName(id),
        2 when id is >= 0 and < MapCatalog.RoomCount || _places.Room(id) != null => MapCatalog.Title(id),
        3 when _project.Map(id) is { } field => field.Name,
        _ => $"Unavailable destination {id}"
    };

    private List<(int Id, string Name)> TransferChoices(int group)
    {
        if (group == 3) return _project.Maps.Select(m => (m.Id, $"{m.Name}  ({m.Width} × {m.Height}) · #{m.Id}")).ToList();
        if (group == kMyRoom) return OwnRoomChoices;
        if (group == 2) return RoomChoices.Where(r => _places.Room(r.Item1) == null).ToList();
        if (group == 1) return EntranceChoicesNow.Select(e => (e.Item1, $"{e.Item2}  ({e.Item1:X2})")).ToList();
        return Enumerable.Range(0, 0x80).Where(id => TransferArea(id) == id)
            .Select(id => (id, $"{MapCatalog.AreaName(id)}  ({id:X2})")).ToList();
    }

    private void TransferSettings(EventWindow w, StackPanel p, List<int> n)
    {
        const int unknown = int.MinValue;
        int kind = n[0], id = n[1];
        int group = kind == 2 && _places.Room(id) != null ? kMyRoom : kind is >= 0 and <= 3 ? kind : unknown;
        var groups = new List<(int, string)> { (0, "Overworld area"), (2, "Game room"), (1, "Game entrance") };
        if (_project.Maps.Count > 0 || group == 3) groups.Insert(0, (3, "Project map"));
        if (OwnRoomChoices.Count > 0) groups.Insert(_project.Maps.Count > 0 ? 1 : 0, (kMyRoom, "Project room"));
        if (group == unknown) groups.Add((unknown, $"Saved destination type {kind}"));

        void SelectMap(int targetGroup, int target, bool resetTile)
        {
            n[0] = targetGroup == kMyRoom ? 2 : targetGroup;
            n[1] = target;
            if (TransferSize(n[0], target) is { } bounds)
            {
                int start = n[0] == 2 ? 8 : 16;
                var tile = FitTransferTile(n[0], new(resetTile ? start : n[2], resetTile ? start : n[3]), bounds);
                n[2] = tile.X; n[3] = tile.Y;
            }
        }
        var types = w.Choice(groups, group, value =>
        {
            if (value == unknown) return;
            var options = TransferChoices(value);
            int preferred = value == 0 ? 0x2c : value == 2 ? 0x104 : options.FirstOrDefault().Id;
            if (options.Count > 0) SelectMap(value, options.Any(x => x.Id == preferred) ? preferred : options[0].Id, true);
        }, true);
        types.Name = "TransferType";
        p.Children.Add(EventWindow.Row("Destination type", types));
        if (group == unknown)
        {
            p.Children.Add(EventWindow.Note($"Saved type {kind}, destination {id}, tile {n[2]}, {n[3]}. OK keeps these values. Choose a destination type to replace them."));
            return;
        }
        var choices = TransferChoices(group);
        bool entrance = kind == 1;
        bool available = entrance ? id >= 0 && id < _tables.Entrances.Count : TransferSize(kind, id).HasValue;
        if (choices.All(x => x.Id != id))
            choices.Add((id, available ? $"{TransferTitle(kind, id)} · saved screen {id:X2}" : $"Unavailable · saved ID {id}"));
        var selector = w.Choice(choices, id, v => SelectMap(group, v, false), true);
        selector.Name = "TransferDestination";
        p.Children.Add(EventWindow.Row(entrance ? "Entrance" : "Map", selector));
        if (choices.Count > 1) p.Children.Add(FindTransferDestination(choices, v =>
        {
            if (v != id) SelectMap(group, v, false);
            w.Rebuild();
        }));

        int previewId = kind == 0 && available ? TransferArea(id) : id;
        int previewKind = kind;
        PixelPoint tile = new(n[2], n[3]);
        if (entrance && available)
        {
            previewKind = 2;
            previewId = _tables.Entrances.Get(E + "rooms", id);
            int x = _tables.Entrances.Get(E + "playerX", id) & 0x1ff;
            int y = _tables.Entrances.Get(E + "playerY", id) & 0x1ff;
            tile = new((x + 8) / 16, (y + 20) / 16);
        }
        var bounds = TransferSize(previewKind, previewId);
        var status = EventWindow.Note(""); status.Name = "TransferArrival"; status.Foreground = Ui.Cream;
        var map = new EventMapPreview { Name = "TransferMap", Height = 260, WholeMap = true, EventTile = tile, ArrivalFacing = n[4] };
        var zoom = new ToggleButton { Name = "TransferZoom", Content = "Zoom to arrival", IsChecked = false };
        zoom.IsCheckedChanged += (_, _) => { map.WholeMap = zoom.IsChecked != true; map.InvalidateVisual(); };
        var failure = EventWindow.Note("Loading map…"); failure.Name = "TransferMapStatus";
        NumericUpDown xBox = null, yBox = null;
        bool syncing = false, pickedEdge = false;
        void Refresh()
        {
            if (bounds is not { } size) return;
            bool inside = (uint)tile.X < size.Width && (uint)tile.Y < size.Height;
            var landing = inside && !entrance ? FitTransferTile(kind, tile, size) : tile;
            map.EventTile = landing; map.ArrivalFacing = n[4]; map.InvalidateVisual();
            status.Foreground = inside && tile == landing ? Ui.Cream : Ui.Gold;
            status.Text = !inside ? $"Saved arrival {tile.X}, {tile.Y} is outside this {size.Width} × {size.Height} map. OK keeps it. Choose a tile to correct it."
                : tile != landing ? $"Saved tile {tile.X}, {tile.Y} lands at {landing.X}, {landing.Y} in the game. OK keeps the saved tile. Click the map to change it."
                : entrance ? $"{TransferTitle(2, previewId)} · entrance arrival {tile.X}, {tile.Y} · set by the entrance"
                : $"{TransferTitle(kind, id)} · arrival {tile.X}, {tile.Y} · {size.Width} × {size.Height} tiles" + (pickedEdge ? " · nearest landing inside the map edge" : "");
        }
        void Pick(PixelPoint at)
        {
            if (syncing || entrance || bounds is not { } size) return;
            tile = FitTransferTile(kind, at, size);
            pickedEdge = tile != at;
            n[2] = tile.X; n[3] = tile.Y;
            syncing = true;
            xBox.Value = tile.X; yBox.Value = tile.Y;
            var min = FitTransferTile(kind, default, size);
            var max = FitTransferTile(kind, new(size.Width - 1, size.Height - 1), size);
            xBox.Minimum = min.X; yBox.Minimum = min.Y; xBox.Maximum = max.X; yBox.Maximum = max.Y;
            syncing = false;
            Refresh();
        }
        if (available && bounds is { } size)
        {
            p.Children.Add(status); p.Children.Add(map); p.Children.Add(failure);
            var controls = EventWindow.Buttons(zoom);
            if (!entrance)
            {
                var min = FitTransferTile(kind, default, size);
                var max = FitTransferTile(kind, new(size.Width - 1, size.Height - 1), size);
                xBox = (NumericUpDown)w.Number(tile.X, Math.Min(min.X, tile.X), Math.Max(max.X, tile.X), x => Pick(new(x, tile.Y)));
                yBox = (NumericUpDown)w.Number(tile.Y, Math.Min(min.Y, tile.Y), Math.Max(max.Y, tile.Y), y => Pick(new(tile.X, y)));
                void Axis(string label, NumericUpDown box)
                {
                    box.Width = 110; box.Name = "Transfer" + label; Avalonia.Automation.AutomationProperties.SetName(box, "Arrival tile " + label);
                    controls.Children.Add(new TextBlock { Text = label, Margin = new Thickness(8, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
                    controls.Children.Add(box);
                }
                Axis("X", xBox); Axis("Y", yBox);
                map.Picked += Pick;
            }
            else map.Cursor = Cursor.Default;
            p.Children.Add(controls);
            p.Children.Add(EventWindow.Note(entrance ? "This entrance supplies its room and arrival tile." : "Click the destination map to place Link’s feet. Zoom in for a precise tile."));
            Refresh();
            LoadTransferMap(map, failure, previewKind, previewId);
        }
        else
        {
            status.Foreground = Ui.Gold;
            status.Text = !available ? $"Destination {id} is unavailable. OK keeps the saved destination and tile {n[2]}, {n[3]}. Choose another destination to replace it."
                : $"This entrance points to unavailable room {previewId}. OK keeps the saved entrance.";
            p.Children.Add(status);
        }
        var facing = w.Choice(new[] { (0, "Keep current facing"), (1, "Up"), (2, "Down"), (3, "Left"), (4, "Right") }, n[4], v => { n[4] = v; Refresh(); });
        facing.Name = "TransferFacing"; p.Children.Add(EventWindow.Row("Facing on arrival", facing));
        var fade = w.Choice(new[] { (0, "Game transition"), (1, "Fade to black and back") }, n[5], v => n[5] = v);
        fade.Name = "TransferTransition"; p.Children.Add(EventWindow.Row("Transition", fade));
    }

    private static Control FindTransferDestination(List<(int Id, string Name)> choices, Action<int> choose)
    {
        var search = new TextBox { Name = "TransferSearch", Watermark = "Find a destination by name or ID" };
        var matches = new ListBox { Name = "TransferMatches", MaxHeight = 118, IsVisible = false };
        var empty = EventWindow.Note("No matching destination."); empty.IsVisible = false;
        List<(int Id, string Name)> found = [];
        static bool Matches((int Id, string Name) choice, string word)
        {
            if (choice.Name.Contains(word, StringComparison.OrdinalIgnoreCase)) return true;
            if (int.TryParse(word.TrimStart('#'), out int number) && number == choice.Id) return true;
            string hex = word.StartsWith("0x", StringComparison.OrdinalIgnoreCase) ? word[2..] : word;
            return int.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out number) && number == choice.Id;
        }
        search.TextChanged += (_, _) =>
        {
            string[] words = (search.Text ?? "").Split((char[])null, StringSplitOptions.RemoveEmptyEntries);
            found = words.Length == 0 ? [] : choices.Where(c => words.All(word => Matches(c, word))).ToList();
            matches.SelectedIndex = -1;
            matches.ItemsSource = found.Select(c => c.Name).ToArray();
            matches.IsVisible = found.Count > 0; empty.IsVisible = words.Length > 0 && found.Count == 0;
        };
        matches.SelectionChanged += (_, _) => { int i = matches.SelectedIndex; if (i >= 0 && i < found.Count) choose(found[i].Id); };
        search.KeyDown += (_, e) => { if (e.Key == Key.Enter && found.Count > 0) { e.Handled = true; choose(found[0].Id); } };
        return new StackPanel { Spacing = 3, Children = { search, matches, empty } };
    }

    private void LoadTransferMap(EventMapPreview preview, TextBlock status, int kind, int id)
    {
        string key = kind == 3 ? EventBook.FieldKey(id) : EventBook.MapKey(kind == 2, id);
        int generation = 0;
        WriteableBitmap owned = null;
        preview.AttachedToVisualTree += async (_, _) =>
        {
            int version = ++generation;
            try
            {
                if (OpenMapKey == key && _map.Bitmap != null) { preview.Map = _map.Bitmap; preview.Upper = _map.Upper; }
                else
                {
                    await Task.Delay(60);
                    if (version != generation) return;
                    var ground = kind == 2 ? await MapPictureOf(key) : await LayeredMapPicture(id, kind == 3);
                    if (version != generation) return;
                    if (ground == null) { status.Text = "The map picture is unavailable."; return; }
                    owned = Bitmaps.From(ground); preview.Map = owned;
                }
                status.IsVisible = false; preview.InvalidateVisual();
            }
            catch (Exception ex) { if (version == generation) { status.Text = "The map picture could not be loaded. " + ex.Message; status.IsVisible = true; } }
        };
        preview.DetachedFromVisualTree += (_, _) => { generation++; preview.Map = preview.Upper = null; owned?.Dispose(); owned = null; };
    }
}
