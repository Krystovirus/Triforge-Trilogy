using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private static readonly IBrush RouteInk = Ui.Brush("#a9b5ff");
    private static IBrush LinkInk(string label) => label.StartsWith("Call") ? Ui.Gold :
        label.StartsWith("Route /") || label.StartsWith("Place /") ? RouteInk : Ui.Ok;

    private Control StoryCanvas(List<ScriptEvent> nodes, List<(int From, int To, string Label)> edges,
        int selected, Action<int> select, Action<int> edit, Dictionary<int,string> captions = null, bool doorGroups = false,
        StorySurface map = null, Action<int,int> connect = null)
    {
        var view = new StoryGraph(this,nodes, edges, selected, select, edit, captions, doorGroups, map, connect) { Name = "StoryGraphView" };
        var tools = new WrapPanel { Margin = new Thickness(6) };
        void Tool(object title, Action action)
        {
            var button = new Button { Content = title, Margin = new Thickness(3) };
            button.Click += (_, _) => action();
            tools.Children.Add(button);
        }
        Tool("−", () => view.Zoom(0.8));
        Tool("+", () => view.Zoom(1.25));
        Tool(Ui.WithText(Ui.Fit, "Fit all", 15), () => view.Fit());
        if (map != null) Tool("Arrange",view.Arrange);
        tools.Children.Add(new TextBlock { Text = doorGroups ? "Click to inspect  /  Double-click to edit on map" : captions != null ? "Click to inspect  /  Double-click to open room" : "Drag onto a card to connect · Double-click to edit",
            Margin = new Thickness(6), Foreground = Ui.Muted, FontSize = 12, VerticalAlignment = VerticalAlignment.Center });
        Grid.SetRow(tools, 1);
        return new Grid { RowDefinitions = new RowDefinitions("*,Auto"), Children = { view, tools } };
    }

    private static void HighlightStoryNode(Control canvas, int eventId)
    {
        if (canvas is Grid grid && grid.Children.FirstOrDefault() is StoryGraph view) view.Highlight(eventId, true);
    }

    internal sealed class StoryGraph : Control
    {
        private readonly Dictionary<int, Rect> _boxes = new();
        private readonly List<ScriptEvent> _nodes;
        private readonly List<(int From, int To, string Label)> _edges;
        private readonly Dictionary<int,string> _captions;
        private int _selected;
        private double _zoom = 1;
        private Point _offset;
        private bool _fit = true;
        private Point? _drag;
        private int? _card;
        private Rect _before;
        private bool _moved;
        private int? _over;
        private readonly Dictionary<int, Rect> _layout;
        private readonly StorySurface _surface;
        private readonly Action<int,int> _connect;

        internal void Arrange()
        {
            foreach (var (id,box) in _layout)
            {
                _boxes[id]=box;
                _owner._storyPositions.Remove(id);
            }
            Fit();
        }

        internal bool Moving => _drag!=null;
        internal void CancelMove()
        {
            if (_card is int id) _boxes[id]=_before;
            _card=null; _over=null; _drag=null;
            _surface?.ClearPreview();
            InvalidateVisual();
        }

        private int? Hit(Point at,int? skip=null)
        {
            foreach (var (id,box) in _boxes.Reverse())
                if (id!=skip && Screen(box).Contains(at)) return id;
            return null;
        }

        private bool OnMap(Point pos) => _surface is { IsEffectivelyVisible:true } &&
            new Rect(_surface.Bounds.Size).Contains(pos);


        private readonly MainWindow _owner;
        public StoryGraph(MainWindow owner,List<ScriptEvent> nodes, List<(int From, int To, string Label)> edges,
            int selected, Action<int> select, Action<int> edit, Dictionary<int,string> captions, bool doorGroups,
            StorySurface map, Action<int,int> connect)
        {
            _owner = owner;
            RenderOptions.SetBitmapInterpolationMode(this,Avalonia.Media.Imaging.BitmapInterpolationMode.None);
            if (captions == null)
                foreach (var node in nodes) _ = owner.PrepareStoryTile(node,node.Pages.FirstOrDefault(),this);
            _captions = captions;
            _nodes = nodes;
            _selected = selected;
            ClipToBounds = true;
            var ids = nodes.Select(n => n.Id).ToHashSet();
            _edges = edges.Where(e => ids.Contains(e.From) && ids.Contains(e.To))
                .GroupBy(e => (e.From, e.To))
                .Select(g => (g.Key.From, g.Key.To, g.OrderByDescending(e => e.Label.StartsWith("Call")).First().Label + (g.Count() > 1 ? $" +{g.Count()-1}" : ""))).ToList();
            // Entry events first, then unvisited cycles. Pack disconnected events below.
            var outgoing = _edges.ToLookup(e => e.From, e => e.To);
            var incoming = _edges.Select(e => e.To).ToHashSet();
            var rows = new Dictionary<int, int>();
            var todo = new Queue<(int Id, int Level)>();
            foreach (var n in nodes.Where(n => !incoming.Contains(n.Id) && outgoing.Contains(n.Id))) todo.Enqueue((n.Id, 0));
            foreach (var root in nodes.Where(n => outgoing.Contains(n.Id)))
            {
                if (todo.Count == 0) todo.Enqueue((root.Id, 0));
                while (todo.TryDequeue(out var current))
                {
                    var (id, level) = current;
                    if (_boxes.ContainsKey(id)) continue;
                    int row = rows.GetValueOrDefault(level);
                    _boxes[id] = new Rect(level * 292, row * 138, 222, 78);
                    rows[level] = row + 1;
                    foreach (int dest in outgoing[id]) todo.Enqueue((dest, level + 1));
                }
            }
            // Inputs are ordered by group. Keep each group's wires in its own band.
            if (doorGroups)
            {
                foreach (var gate in nodes.Where(n => incoming.Contains(n.Id) && outgoing.Contains(n.Id)))
                {
                    double y = _edges.Where(e => e.To == gate.Id).Average(e => _boxes[e.From].Y);
                    _boxes[gate.Id] = new Rect(292, y, 222, 78);
                    foreach (int dest in outgoing[gate.Id]) _boxes[dest] = new Rect(584, y, 222, 78);
                }
            }
            // Pack unconnected hooks beside tall dependency chains.
            int loose = nodes.Count - _boxes.Count;
            bool beside = rows.Values.DefaultIfEmpty(0).Max() >= 4 && rows.Count <= 2;
            int columns = Math.Max(1, (int)Math.Ceiling(Math.Sqrt(loose * (beside ? 0.46 : 0.72))));
            double startX = beside ? _boxes.Values.Max(b => b.Right) + 44 : 0;
            int start = rows.Values.DefaultIfEmpty(0).Max(), count = 0;
            foreach (var n in nodes.Where(n => !_boxes.ContainsKey(n.Id)))
            {
                _boxes[n.Id] = new Rect(startX + count % columns * 242, (beside ? 0 : start * 138) + count / columns * 99, 222, 78);
                count++;
            }

            _surface=map;
            _connect=connect;
            _layout=new(_boxes);
            if (map != null)
                foreach (var (id,slot) in _layout)
                    if (_owner._storyPositions.TryGetValue(id,out var saved)) _boxes[id]=new Rect(saved,slot.Size);
            SizeChanged += (_, _) => { if (_fit) Fit(map!=null); };
            PointerWheelChanged += (_, e) => { Zoom(Math.Pow(1.18, e.Delta.Y), e.GetPosition(this)); e.Handled = true; };
            PointerPressed += (_, e) =>
            {
                var pos = e.GetPosition(this);
                var buttons = e.GetCurrentPoint(this).Properties;
                if (!buttons.IsLeftButtonPressed && !buttons.IsMiddleButtonPressed) return;
                e.Handled = true;
                if (buttons.IsLeftButtonPressed && Hit(pos) is int id)
                {
                    if (_surface == null || e.ClickCount==2)
                    {
                        Highlight(id,false);
                        if (e.ClickCount==2) edit(id); else select(id);
                        return;
                    }
                    _card=id; _before=_boxes[id]; _moved=false;
                }
                _drag = pos;
                e.Pointer.Capture(this);
            };
            PointerMoved += (_, e) =>
            {
                if (_drag is not { } before) return;
                var pos = e.GetPosition(this);
                if (_card is int id)
                {
                    Vector d=pos-before;
                    if (!_moved && d.Length<4) return;
                    _moved=true;
                    var local=e.GetPosition(_surface);
                    if (OnMap(local)) _surface.Preview(local,id);
                    else _surface.ClearPreview();
                    _over=Hit(pos,id);
                    _boxes[id]=new Rect(_before.TopLeft+d/_zoom,_before.Size);
                }
                else
                {
                    _offset += pos - before;
                    _drag = pos;
                    _fit = false;
                }
                InvalidateVisual();
            };
            PointerReleased += (_, e) =>
            {
                if (_drag == null) return;
                var pos=e.GetPosition(this);
                var card=_card;
                var local=_surface==null?default:e.GetPosition(_surface);
                var target=Hit(pos,card);
                bool relocate=_moved && OnMap(local);
                if (card is int key && _moved && !relocate && target==null && new Rect(Bounds.Size).Contains(pos))
                {
                    _owner._storyPositions[key]=_boxes[key].TopLeft;
                    _fit=false;
                    _card=null;
                }
                CancelMove();
                e.Pointer.Capture(null);
                if (card is not int id) return;
                if (!_moved) { Highlight(id,false); select(id); }
                else if (relocate)
                {
                    if (_surface.TileAt(local) is {} cell) _surface.Drop(id,cell);
                }
                else if (target is int to) _connect?.Invoke(id,to);
            };
            PointerCaptureLost += (_, _) => CancelMove();
        }

        internal Point CardCenter(int id) => Screen(_boxes[id]).Center;
        private Point Middle => new(Bounds.Width / 2, Bounds.Height / 2);
        private Rect Screen(Rect r) => new(r.X * _zoom + _offset.X, r.Y * _zoom + _offset.Y, r.Width * _zoom, r.Height * _zoom);
        internal void Highlight(int id, bool reveal)
        {
            _selected = id;
            if (reveal && _boxes.TryGetValue(id, out var box) && !new Rect(Bounds.Size).Contains(Screen(box).Center))
            {
                _offset += Middle - Screen(box).Center;
                _fit = false;
            }
            InvalidateVisual();
        }

        internal void Fit(bool readable = false)
        {
            _fit = true;
            if (_boxes.Count == 0 || Bounds.Width < 20 || Bounds.Height < 20) return;
            var extent = _boxes.Values.Aggregate((a,b)=>a.Union(b));
            _zoom = Math.Min(1.25, Math.Min(Bounds.Width / (extent.Width + 112), Bounds.Height / (extent.Height + 90)));
            var center=extent.Center;
            if (readable && _zoom<.72)
            {
                _zoom=.78;
                center=_boxes.GetValueOrDefault(_selected,_boxes.Values.First()).Center;
                double x=Math.Max(0,Bounds.Width/(2*_zoom)-32), y=Math.Max(0,Bounds.Height/(2*_zoom)-28);
                if (extent.Width>2*x) center=center.WithX(Math.Clamp(center.X,extent.Left+x,extent.Right-x));
                if (extent.Height>2*y) center=center.WithY(Math.Clamp(center.Y,extent.Top+y,extent.Bottom-y));
            }
            _offset = new Point(Bounds.Width/2-center.X*_zoom, Bounds.Height/2-center.Y*_zoom);
            InvalidateVisual();
        }

        internal void Zoom(double factor, Point? cursor = null)
        {
            _fit = false;
            var p = cursor ?? Middle;
            var scale = Math.Clamp(_zoom * factor, .001, 4);
            _offset = new Point(p.X - (p.X - _offset.X) * scale / _zoom, p.Y - (p.Y - _offset.Y) * scale / _zoom);
            _zoom = scale;
            InvalidateVisual();
        }

        public override void Render(DrawingContext dc)
        {
            var viewport = new Rect(Bounds.Size);
            dc.DrawRectangle(Ui.MapBack, null, viewport);
            void Text(string value, Point pos, double size, double max, IBrush ink)
            {
                if (size * _zoom < 5) return;
                var text = new FormattedText(value ?? "", CultureInfo.CurrentCulture, FlowDirection.LeftToRight,
                    Typeface.Default, size * _zoom, ink) { MaxLineCount = 1, MaxTextWidth = max * _zoom, Trimming = TextTrimming.CharacterEllipsis };
                dc.DrawText(text, pos);
            }
            if (_boxes.Count == 0) { Text("No events to display", new Point(16, 16), 14, 250, Ui.Muted); return; }
            Point Shift(Point p, double x, double y) => new(p.X + x * _zoom, p.Y + y * _zoom);
            foreach (var active in new[] { false, true })
            foreach (var (from, to, label) in _edges)
            {
                if (active != (from == _selected || to == _selected)) continue;
                var a = Screen(_boxes[from]);
                var b = Screen(_boxes[to]);
                var ink = LinkInk(label);
                using var opacity = dc.PushOpacity(active ? 1 : .55);
                var pen = new Pen(ink, Math.Max(1, (active ? 2.5 : 1.3) * _zoom));
                var p = new Point(a.Right, a.Center.Y);
                var q = new Point(b.Left, b.Center.Y);
                var bend = Shift(p, 47, 0);
                dc.DrawLine(pen, p, bend);
                if (_boxes[to].X - _boxes[from].X == 292)
                {
                    var end = new Point(bend.X, q.Y);
                    dc.DrawLine(pen, bend, end);
                    dc.DrawLine(pen, end, q);
                }
                else
                {
                    var corner = Shift(bend, 0, -66);
                    var other = new Point(q.X - 34 * _zoom, corner.Y);
                    var end = new Point(other.X, q.Y);
                    dc.DrawLine(pen, bend, corner);
                    dc.DrawLine(pen, corner, other);
                    dc.DrawLine(pen, other, end);
                    dc.DrawLine(pen, end, q);
                }
                dc.DrawLine(pen, Shift(q, -8, -5), q);
                dc.DrawLine(pen, Shift(q, -8, 5), q);
                if (active && !string.IsNullOrEmpty(label))
                    Text(label, Shift(from == _selected ? b.BottomLeft : a.TopLeft, 4, from == _selected ? 3 : -19),
                        12, 196, ink);
            }
            foreach (var n in _nodes)
            {
                var box = Screen(_boxes[n.Id]);
                if (!box.Intersects(viewport)) continue;
                bool on = n.Id == _selected || _over == n.Id;
                using var dragging = dc.PushOpacity(_card==n.Id && _moved ? .45 : 1);
                dc.DrawRectangle(on ? Ui.Sel : Ui.Island, new Pen(on ? Ui.Gold : Ui.Line, on ? 2 : 1), box, 9 * _zoom, 9 * _zoom);
                var page = _captions == null ? n.Pages.FirstOrDefault() : null;
                var caption = _captions?.GetValueOrDefault(n.Id);
                var label = page == null ? "Event" : TriggerLabel(page.Trigger);
                var thumb = new Rect(Shift(box.TopLeft,9,18),new Size(39*_zoom,39*_zoom));
                _owner.DrawStoryTile(dc,thumb,page,n.Id<0,caption==null?null:PuzzleSymbol(caption,n.Name), n);
                Text(caption ?? $"{StoryKey(n.Id)} · {label}" + (n.Pages.Count>1 ? $" +{n.Pages.Count-1}" : ""),
                    Shift(box.TopLeft,59,8),12,155,page==null ? Ui.Gold : SymbolColor(page.Trigger.ToString()));
                Text(string.IsNullOrWhiteSpace(n.Name) ? "Untitled event" : n.Name, Shift(box.TopLeft,59,27),15,155,Ui.Cream);
                Text(caption == null && n.Id > 0 ? $"{_owner.StoryMap(n.Map)?.Name ?? n.Map} · {n.X},{n.Y}" : n.Map,
                    Shift(box.TopLeft,59,52),12,155,Ui.Muted);
            }
        }
    }
}
