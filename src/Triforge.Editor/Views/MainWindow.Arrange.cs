using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The project's own maps put side by side by hand: Link walks from one to the other over the side they share (<see cref="RegionAddress"/>, the grid the
/// generated worlds have too). In the World Overview a map is dragged to a side of another one, or chosen in the lists beside; the window of a new map
/// asks where it goes; Ctrl+arrows open the map beside.
/// </summary>
public sealed partial class MainWindow
{
    private const string kPlaced = "Place ", kAlone = "Put aside ";
    private const int kScrollSize = 32;   // (a map smaller than the game's areas: the picture closes and opens again between two of them)

    /// <summary>The four sides of a map: above, below, on the left, on the right (as Ctrl+arrows).</summary>
    internal static readonly (int X, int Y, string Words)[] Sides = { (0, -1, "above"), (0, 1, "below"), (-1, 0, "on the left of"), (1, 0, "on the right of") };

    /// <summary>The project's map on that side of one of them, null: none.</summary>
    internal BookMap MapBeside(int id, int side)
    {
        var grid = OpenBorders.Addresses(_project, _book);
        if (!grid.TryGetValue(id, out var a)) return null;
        foreach (var (other, b) in grid)
            if (b.Group == a.Group && b.Column == a.Column + Sides[side].X && b.Row == a.Row + Sides[side].Y) return _project.Map(other);
        return null;
    }

    /// <summary>Link walks from one to the other with the picture following him: two maps of the game's size or more, whose shared sides are as long.</summary>
    internal static bool ScrollsBetween(BookMap a, BookMap b, int side) =>
        Math.Min(Math.Min(a.Width, a.Height), Math.Min(b.Width, b.Height)) >= kScrollSize && (side < 2 ? a.Width == b.Width : a.Height == b.Height);

    /// <summary>A map of the project's put on a side of another one, one step to undo; what was there is put aside. False: nothing to do.</summary>
    internal bool PlaceMap(int id, int beside, int side)
    {
        if (id == beside || _project.Map(id) is not { } m || _project.Map(beside) is not { } other || MapBeside(beside, side) == m) return false;
        var step = Begin($"{kPlaced}{m.Name} {Sides[side].Words} {other.Name}", new[] { "world" }, MapNode.None, session: false);
        PutBeside(m, other, side);
        End(step);
        _state.Text = $"\"{m.Name}\" is {Sides[side].Words} \"{other.Name}\" (Ctrl+Z takes it back).";
        ShowEdges();
        return true;
    }

    // (inside a step of its own, or a new map's)
    private void PutBeside(BookMap m, BookMap other, int side)
    {
        var grid = OpenBorders.Addresses(_project, _book);
        var at = grid.GetValueOrDefault(other.Id) ?? new RegionAddress(FreeGroup(grid, other.Id), 0, 0, true);
        int left = grid.TryGetValue(m.Id, out var was) ? was.Group : at.Group;
        // (a world made by an older version has its places in its maps' names only: written down before one of them moves)
        foreach (var (id, a) in grid)
            if (a.Group == at.Group || a.Group == left) _project.Map(id).Region ??= a;
        other.Region = at;
        var to = at with { Column = at.Column + Sides[side].X, Row = at.Row + Sides[side].Y };
        foreach (var x in _project.Maps)
            if (x != m && x.Region is { } r && r.Group == to.Group && r.Column == to.Column && r.Row == to.Row) x.Region = null;
        m.Region = to;
        if (left != at.Group) DropLoneMap(left);
    }

    /// <summary>A map of the project's taken away from the ones beside it, one step to undo.</summary>
    internal bool PutAside(int id)
    {
        if (_project.Map(id) is not { Region: { } a } m) return false;
        var step = Begin($"{kAlone}{m.Name}", new[] { "world" }, MapNode.None, session: false);
        m.Region = null;
        DropLoneMap(a.Group);
        End(step);
        _state.Text = $"\"{m.Name}\" is on its own (Ctrl+Z takes it back).";
        ShowEdges();
        return true;
    }

    // a map left with nothing beside it has no place to keep (a generated world's one does: its roads and tools go by it)
    private void DropLoneMap(int group)
    {
        if (_project.Maps.Where(x => x.Region?.Group == group).Take(2).ToList() is [{ Region: { District: 0, Route: 0, Stage: 0 } } one]) one.Region = null;
    }

    private static int FreeGroup(Dictionary<int, RegionAddress> grid, int id) =>
        grid.Values.All(a => a.Group != id) ? id : grid.Values.Max(a => a.Group) + 1;

    /// <summary>Two maps beside each other made as long on their shared side, and as large as the picture needs to follow Link from one to the other.</summary>
    internal void MatchSizes(int id, int beside, int side)
    {
        if (_project.Map(id) is not { } a || _project.Map(beside) is not { } b) return;
        int along = Math.Max(kScrollSize, side < 2 ? Math.Max(a.Width, b.Width) : Math.Max(a.Height, b.Height));
        foreach (var m in new[] { a, b })
        {
            int w = side < 2 ? along : Math.Max(kScrollSize, m.Width), h = side < 2 ? Math.Max(kScrollSize, m.Height) : along;
            ChangeField(m.Id, m.Name, m.Folder, w, h, m.Look, m.Music, m.Weather);
        }
        _state.Text = $"\"{a.Name}\" and \"{b.Name}\": the picture follows Link from one to the other.";
    }

    /// <summary>The World Overview opened to put that map beside another one.</summary>
    internal void ArrangeFrom(MapNode n)
    {
        ShowOverview();
        _overview?.Arrange(n?.Kind == MapKind.Field ? n.Id : 0);
    }

    /// <summary>A place on the World Overview: that side of a map.</summary>
    internal readonly record struct Slot(Sheet Beside, int Side, Rect Box);

    internal sealed partial class OverviewPanel
    {
        internal readonly ToggleButton MoveMaps = new() { Content = "Move maps" };
        private bool _filling;

        private bool CanMove => View.World?.Maps.All(m => m.Node?.Kind == MapKind.Field) == true && View.BeginStroke == null;

        private void AddMoving(Panel bar)
        {
            ToolTip.SetTip(MoveMaps, "Drag a map to a side of another one: Link walks from one to the other there");
            MoveMaps.IsCheckedChanged += (_, _) =>
            {
                if (MoveMaps.IsChecked == true) SetWorldMode(0);
                if (!_filling) Rearranged(null, keep: true);
            };
            bar.Children.Add(MoveMaps);
            View.Drop = Dropped;
        }

        // On by itself where the maps are placed by hand; a generated world asks for it: its maps go with their roads.
        private void OfferMoving()
        {
            bool mine = View.World?.Maps.All(m => m.Node?.Kind == MapKind.Field) == true;
            _filling = true;
            MoveMaps.IsVisible = mine && MoveMaps.Parent != null;
            MoveMaps.IsChecked = mine && MoveMaps.IsVisible && View.World.Maps.Count > 1 &&
                (MoveMaps.IsChecked == true || !View.World.Maps.Any(m => m.Stories.Any(e => e.Name?.StartsWith("Road · ", StringComparison.Ordinal) == true)));
            _filling = false;
        }

        /// <summary>The maps to move, that one chosen (0: the one it had).</summary>
        internal void Arrange(int id)
        {
            int at = _worlds.FindIndex(w => w.Maps.Any(m => m.Node?.Kind == MapKind.Field && (id == 0 || m.Id == id)));
            if (at < 0) return;
            if (Picker.SelectedIndex != at) Picker.SelectedIndex = at;
            if (View.World.Maps.Count > 1) MoveMaps.IsChecked = true;
            if (View.World.Maps.Find(m => m.Id == id) is { } sheet) View.Select(sheet, false);
        }

        private void Dropped(Sheet m, Slot? at)
        {
            if (at is { } slot ? _owner.PlaceMap(m.Id, slot.Beside.Id, slot.Side) : _owner.PutAside(m.Id)) Rearranged(m.Id, keep: true);
        }

        /// <summary>The map being dragged goes back where it was. False: none is.</summary>
        internal bool CancelMove() => View.CancelMove();

        /// <summary>Ctrl+Z, Ctrl+Y: the last change of the project, the maps shown again.</summary>
        internal async Task History(bool back)
        {
            if (_tileStroke != null || !TileCommit.IsCompleted || View.BeginStroke != null && !DirectTileMode || _owner.UndoLabel(back) is not { } label) return;
            await _owner.UndoStep(back);
            Rearranged(null, keep: label.StartsWith(kPlaced, StringComparison.Ordinal) || label.StartsWith(kAlone, StringComparison.Ordinal));
        }

        // The maps' places read again, the view kept where it is; keep: the pictures already drawn are still right.
        private void Rearranged(int? chosen, bool keep)
        {
            var old = View.World;
            if (old == null) return;
            ++_version;
            var selected = chosen ?? View.Selected.Id;
            var anchor = old.Maps.FirstOrDefault(m => m.Id != selected && m.Cell != null) ?? old.Maps.FirstOrDefault(m => m.Id != selected);
            _worlds.Clear();
            _worlds.AddRange(_owner.WorldSheets(MoveMaps.IsChecked == true));
            int at = Math.Max(0, _worlds.FindIndex(w => w.Maps.Any(m => m.Id == selected && m.Node?.Kind == View.Selected.Node?.Kind)));
            _filling = true;
            Picker.ItemsSource = _worlds.Select(w => w.Name).ToArray();
            Picker.SelectedIndex = at;
            _filling = false;
            var world = _worlds[at];
            foreach (var m in old.Maps)
            {
                if (keep && world.Maps.Find(n => n.Id == m.Id && n.Node?.Kind == m.Node?.Kind && n.Box.Size == m.Box.Size) is { } now)
                {
                    (now.Image, now.Mask, now.Coverage) = (m.Image, m.Mask, m.Coverage);
                    (m.Image, m.Mask) = (null, null);
                }
                m.Release();
            }
            // (a map placed on the left of all of them moves the others along: not on the screen)
            if (anchor != null && world.Maps.Find(m => m.Id == anchor.Id && (m.Cell != null || anchor.Cell == null)) is { } same) View.Offset += (anchor.Box.Position - same.Box.Position) * View.Scale;
            View.World = world;
            View.Selected = world.Maps.Find(m => m.Id == selected) ?? world.Maps[0];
            View.Moving = MoveMaps.IsChecked == true && CanMove;
            Inspect();
            Pending = Load(world, _version);
        }

        // Beside each side of the chosen map, the map that is there, or the one to put there: the same without dragging anything.
        private void InspectSides(Sheet m)
        {
            var maps = _owner._project.Maps.Where(x => x.Id != m.Id).OrderBy(x => x.Region != null).ThenBy(x => x.Name).ToList();
            for (int side = 0; side < 4; side++)
            {
                var near = _owner.MapBeside(m.Id, side);
                var list = Combo(maps.Select(x => x.Name).Prepend("Nothing"), 1 + maps.FindIndex(x => x == near));
                list.HorizontalAlignment = HorizontalAlignment.Stretch;
                ToolTip.SetTip(list, $"The map {Sides[side].Words} this one. Link walks there from the side they share");
                int s = side;
                list.SelectionChanged += (_, _) =>
                {
                    int n = list.SelectedIndex;
                    if (n < 0 || !(n == 0 ? near != null && _owner.PutAside(near.Id) : _owner.PlaceMap(maps[n - 1].Id, m.Id, s))) return;
                    Avalonia.Threading.Dispatcher.UIThread.Post(() => Rearranged(null, keep: true));   // (once the list is closed)
                };
                _details.Children.Add(new DockPanel { Children = { Docked(new TextBlock { Text = kEdgeArrows[side], Width = 22, VerticalAlignment = VerticalAlignment.Center }, Dock.Left), list } });
                if (near == null || ScrollsBetween(_owner._project.Map(m.Id), near, side)) continue;
                _details.Children.Add(Note($"The picture closes and opens again between these two: it follows Link between maps of {kScrollSize} × {kScrollSize} tiles or more whose shared sides are as long."));
                _details.Children.Add(ActionButton("Make them match", () => { _owner.MatchSizes(m.Id, near.Id, s); Rearranged(null, keep: true); }));
            }
        }

        // ---- the self test's hands
        internal IReadOnlyList<ComboBox> TestSides => _details.Children.OfType<DockPanel>().SelectMany(d => d.Children.OfType<ComboBox>()).ToList();
        internal Button TestMatch => _details.Children.OfType<Button>().FirstOrDefault(b => b.Content as string == "Make them match");
    }

    internal sealed partial class Mosaic
    {
        internal bool Moving;                        // the left button moves a map
        internal Action<Sheet, Slot?> Drop;          // let go on a side of another one, or away from all of them
        private (Sheet Map, Vector Grip, Point From)? _lift;   // the map under the button, where it is held
        private Point? _ghost;                       // its place as it is dragged, in tiles
        private Slot? _slot;

        private Point InTiles(Point p) => new((p.X - Offset.X) / Scale, (p.Y - Offset.Y) / Scale);

        /// <summary>The free side of a map nearest to where that one is dragged, no farther than <paramref name="reach"/> tiles; null: none.</summary>
        internal static Slot? SlotFor(Spread world, Sheet m, Point at, double reach)
        {
            Slot? best = null;
            foreach (var t in world.Maps)
                for (int side = 0; side < 4 && t != m; side++)
                {
                    var (dx, dy, _) = Sides[side];
                    if (t.Cell is { } c && world.Maps.Any(o => o != m && o.Cell == new PixelPoint(c.X + dx, c.Y + dy))) continue;
                    var box = new Rect(dx < 0 ? t.Box.X - m.Box.Width : dx > 0 ? t.Box.Right : t.Box.X, dy < 0 ? t.Box.Y - m.Box.Height : dy > 0 ? t.Box.Bottom : t.Box.Y, m.Box.Width, m.Box.Height);
                    double far = ((Vector)(box.Position - at)).Length;
                    if (far > reach) continue;
                    (best, reach) = (new Slot(t, side, box), far);
                }
            return best;
        }

        private bool Lift(Sheet m, Point p)
        {
            if (!Moving || m == null) return false;
            _lift = (m, InTiles(p) - m.Box.Position, p);
            return true;
        }

        private bool MoveLifted(Point p)
        {
            if (_lift is not { } l) return false;
            if (_ghost == null && ((Vector)(p - l.From)).Length < 5) return true;
            _ghost = InTiles(p) - l.Grip;
            _slot = SlotFor(World, l.Map, _ghost.Value, Math.Max(14, 90 / Scale));
            Cursor = new Cursor(StandardCursorType.SizeAll);
            InvalidateVisual();
            return true;
        }

        private void LetGo()
        {
            var (lift, ghost, slot) = (_lift, _ghost, _slot);
            if (!CancelMove() || ghost == null) return;
            var m = lift.Value.Map;
            // (let go away from the others: on its own; a map that was already, or that did not leave its place, stays)
            if (slot != null || m.Cell != null && ((Vector)(ghost.Value - m.Box.Position)).Length > Math.Max(14, 90 / Scale)) Drop?.Invoke(m, slot);
        }

        internal bool CancelMove()
        {
            bool any = _ghost != null;
            (_lift, _ghost, _slot) = (null, null, null);
            Cursor = Cursor.Default;
            InvalidateVisual();
            return any;
        }

        // the map on its way, the side it goes to in the connections' blue
        private void DrawLifted(DrawingContext dc)
        {
            if (_ghost is not { } at || _lift is not { } l) return;
            Rect Screen(Rect r) => new(r.X * Scale + Offset.X, r.Y * Scale + Offset.Y, r.Width * Scale, r.Height * Scale);
            using (dc.PushOpacity(.6)) dc.FillRectangle(Ui.MapBack, Box(l.Map));
            var to = Screen(_slot?.Box ?? new Rect(at, l.Map.Box.Size));
            using (dc.PushOpacity(_slot == null ? .7 : .95))
                if (l.Map.Image != null) dc.DrawImage(l.Map.Image, to); else dc.FillRectangle(Ui.Island2, to);
            dc.DrawRectangle(null, new Pen(_slot == null ? Ui.Gold : Brushes.DeepSkyBlue, 2, _slot == null ? DashStyle.Dash : null), to);
            string words = "On its own";
            if (_slot is { } s)
            {
                var (a, side) = (Box(s.Beside), new Pen(Brushes.DeepSkyBlue, 6));
                double x = s.Side == 2 ? a.Left : a.Right, y = s.Side == 0 ? a.Top : a.Bottom;
                if (s.Side < 2) dc.DrawLine(side, new(a.Left, y), new(a.Left + Math.Min(a.Width, to.Width), y));
                else dc.DrawLine(side, new(x, a.Top), new(x, a.Top + Math.Min(a.Height, to.Height)));
                words = $"{char.ToUpperInvariant(Sides[s.Side].Words[0])}{Sides[s.Side].Words[1..]} {s.Beside.Title}";
            }
            var text = new FormattedText(words, System.Globalization.CultureInfo.CurrentCulture, FlowDirection.LeftToRight, Typeface.Default, 14, Ui.Cream);
            var card = new Rect(to.Center.X - text.Width / 2 - 10, to.Center.Y - 14, text.Width + 20, 28);
            dc.DrawRectangle(Ui.Head, null, card, 6, 6);
            dc.DrawText(text, new Point(card.X + 10, card.Y + (28 - text.Height) / 2));
        }

        // ---- the self test's hands
        internal void TestDrag(Sheet m, Point to)
        {
            var from = Box(m).Center;
            Lift(m, from);
            MoveLifted(from + new Vector(8, 0));
            MoveLifted(from + (to - m.Box.Position) * Scale);
        }
        internal void TestLetGo() => LetGo();
        internal Slot? TestSlot => _slot;
    }
}
