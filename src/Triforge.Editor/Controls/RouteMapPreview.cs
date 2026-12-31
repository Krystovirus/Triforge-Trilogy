using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Modding;

namespace Triforge.Editor.Controls;

/// <summary>Authored tile positions before each step. Runtime-dependent positions are left unknown.</summary>
internal sealed class EventRoutePath
{
    internal readonly record struct Pose(PixelPoint Tile, int? Facing, bool Hidden);
    internal Pose?[] Before { get; }
    internal int FirstUnknown { get; private set; } = -1;

    internal EventRoutePath(IReadOnlyList<string> steps, PixelPoint? start, bool link, bool fixedFacing)
    {
        Before = new Pose?[steps.Count + 1];
        if (start is not { } tile) return;
        int? facing = 1; // Event actors spawn facing down. The preview starts Link facing down as well.
        bool hidden = false;
        Before[0] = new(tile, facing, hidden);
        for (int i = 0; i < steps.Count; i++)
        {
            if (EventRoute.Read(steps[i]) is { } step && (!link || step.Kind.ForLink))
            {
                int? walk = null, turn = null;
                switch (step.Kind.Words)
                {
                    case "Up": walk = 0; break;
                    case "Down": walk = 1; break;
                    case "Left": walk = 2; break;
                    case "Right": walk = 3; break;
                    case "Forward" when facing.HasValue: walk = facing; break;
                    case "Forward": case "Random step": case "Toward Link": case "Away from Link":
                        FirstUnknown = i;
                        return;
                    case "Jump {0} {1}":
                        tile = new(tile.X + step.A, tile.Y + step.B);
                        if (step.A != 0 || step.B != 0) turn = EventRoute.Toward(step.A, step.B);
                        break;
                    case "Face up": turn = 0; break;
                    case "Face down": turn = 1; break;
                    case "Face left": turn = 2; break;
                    case "Face right": turn = 3; break;
                    case "Face Link": case "Face away from Link":
                        if (!fixedFacing) facing = null;
                        break;
                    case "Turn left" when facing.HasValue: turn = EventRoute.TurnLeft(facing.Value); break;
                    case "Turn right" when facing.HasValue: turn = EventRoute.TurnRight(facing.Value); break;
                    case "Turn around" when facing.HasValue: turn = EventRoute.Back(facing.Value); break;
                    case "Fixed facing on": fixedFacing = true; break;
                    case "Fixed facing off": fixedFacing = false; break;
                    case "Hide": hidden = true; break;
                    case "Show": hidden = false; break;
                }
                if (walk is int way)
                {
                    var (dx, dy) = EventRoute.Delta(way);
                    tile = new(tile.X + dx, tile.Y + dy);
                    turn = way;
                }
                if (!fixedFacing && turn.HasValue) facing = turn;
            }
            Before[i + 1] = new(tile, facing, hidden);
        }
    }

    // The hover line and committed walk both go across first, then vertically.
    internal static IEnumerable<string> Walk(PixelPoint from, PixelPoint to) =>
        Enumerable.Repeat(to.X < from.X ? "Left" : "Right", Math.Abs(to.X - from.X))
            .Concat(Enumerable.Repeat(to.Y < from.Y ? "Up" : "Down", Math.Abs(to.Y - from.Y)));
}

internal sealed class RouteMapPreview : Control
{
    internal IImage Ground { get; init; }
    internal IImage Upper { get; init; }
    internal IImage Actor { get; set; }
    internal EventRoutePath Path { get; set; }
    internal int Step { get; set; }
    internal double PlaybackProgress { get; set; }
    internal bool WholeMap { get; set; }
    internal PixelPoint? Anchor { get; set; }
    internal bool CanDraw { get; set; }
    internal event Action<PixelPoint> Picked;
    private PixelPoint? _hover;
    private static readonly IBrush Ink = new SolidColorBrush(Color.Parse("#211c26"));
    private static readonly IBrush PathColor = new SolidColorBrush(Color.Parse("#86e1ce"));
    private static readonly IBrush CurrentColor = new SolidColorBrush(Color.Parse("#ffcf7c"));
    private static readonly Pen GridPen = new(new SolidColorBrush(Color.Parse("#38403346")), 1);

    internal RouteMapPreview()
    {
        Height = 212; ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Cross);
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    private (Rect Source, Rect Display) View()
    {
        if (Ground == null || Bounds.Width <= 0 || Bounds.Height <= 0) return default;
        int cols = (int)Ground.Size.Width / 16, rows = (int)Ground.Size.Height / 16;
        if (cols <= 0 || rows <= 0) return default;
        int x = 0, y = 0, width = cols, height = rows;
        if (!WholeMap && Anchor is { } anchor)
        {
            int left = Math.Clamp(anchor.X, 0, cols - 1), right = left;
            int top = Math.Clamp(anchor.Y, 0, rows - 1), bottom = top;
            foreach (var pose in Path?.Before ?? [])
            {
                if (pose is not { } p) continue;
                int px = Math.Clamp(p.Tile.X, 0, cols - 1), py = Math.Clamp(p.Tile.Y, 0, rows - 1);
                left = Math.Min(left, px); right = Math.Max(right, px);
                top = Math.Min(top, py); bottom = Math.Max(bottom, py);
            }
            width = Math.Clamp(right - left + 5, Math.Min(14, cols), cols);
            height = Math.Clamp(bottom - top + 5, Math.Min(9, rows), rows);
            x = Math.Clamp(left + (right - left + 1 - width) / 2, 0, cols - width);
            y = Math.Clamp(top + (bottom - top + 1 - height) / 2, 0, rows - height);
        }
        var source = new Rect(x * 16, y * 16, width * 16, height * 16);
        double scale = Math.Min(Bounds.Width / source.Width, Bounds.Height / source.Height);
        var size = new Size(source.Width * scale, source.Height * scale);
        return (source, new Rect((Bounds.Width - size.Width) / 2, (Bounds.Height - size.Height) / 2, size.Width, size.Height));
    }

    internal bool ContainsTile(PixelPoint tile) => Ground != null && tile.X >= 0 && tile.Y >= 0 &&
        tile.X < Ground.Size.Width / 16 && tile.Y < Ground.Size.Height / 16;

    private static Point Center(PixelPoint tile, Rect src, Rect display) => new(
        display.X + ((tile.X + .5) * 16 - src.X) * display.Width / src.Width,
        display.Y + ((tile.Y + .5) * 16 - src.Y) * display.Height / src.Height);

    internal Point PointAt(PixelPoint tile)
    {
        var (src, display) = View();
        return display.Width == 0 ? default : Center(tile, src, display);
    }

    internal PixelPoint? TileAt(Point point)
    {
        var (src, display) = View();
        if (display.Width <= 0 || point.X < display.X || point.Y < display.Y || point.X >= display.Right || point.Y >= display.Bottom) return null;
        return new((int)((src.X + (point.X - display.X) * src.Width / display.Width) / 16),
            (int)((src.Y + (point.Y - display.Y) * src.Height / display.Height) / 16));
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && TileAt(e.GetPosition(this)) is { } tile)
        { Picked?.Invoke(tile); e.Handled = true; }
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        var tile = TileAt(e.GetPosition(this));
        if (_hover != tile) { _hover = tile; InvalidateVisual(); }
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e); _hover = null; InvalidateVisual();
    }

    public override void Render(DrawingContext dc)
    {
        dc.DrawRectangle(Ink, null, new Rect(Bounds.Size));
        var (src, display) = View();
        if (display.Width <= 0) return;
        using var clip = dc.PushClip(display);
        dc.DrawImage(Ground, src, display);
        if (Upper != null) dc.DrawImage(Upper, src, display);
        double scale = display.Width / src.Width, tile = 16 * scale;
        Point At(PixelPoint p) => Center(p, src, display);
        if (tile >= 11)
        {
            for (double x = display.X; x < display.Right; x += tile) dc.DrawLine(GridPen, new(x, display.Y), new(x, display.Bottom));
            for (double y = display.Y; y < display.Bottom; y += tile) dc.DrawLine(GridPen, new(display.X, y), new(display.Right, y));
        }
        if (Anchor is not { } start) return;
        var poses = Path?.Before ?? [];
        var line = new Pen(PathColor, 2.4); var edge = new Pen(Ink, 4.5);
        for (int i = 1; i < poses.Length; i++)
        {
            if (poses[i - 1] is not { } a || poses[i] is not { } b) break;
            if (a.Tile == b.Tile) continue;
            var from = At(a.Tile); var to = At(b.Tile);
            dc.DrawLine(edge, from, to); dc.DrawLine(line, from, to);
        }
        var origin = At(start);
        dc.DrawEllipse(Ink, new Pen(PathColor, 2), origin, 4, 4);
        if (Step >= poses.Length || poses[Step] is not { } current) return;
        var now = At(current.Tile);
        if (Step + 1 < poses.Length && poses[Step + 1] is { } next)
        {
            var to = At(next.Tile);
            dc.DrawLine(new Pen(CurrentColor, 2.5), now, to);
            now += (to - now) * PlaybackProgress;
        }
        if (CanDraw && _hover is { } hover && current.Tile != hover)
        {
            var dotted = new Pen(Brushes.White, 2, DashStyle.Dash);
            var corner = At(new(hover.X, current.Tile.Y));
            dc.DrawLine(dotted, now, corner); dc.DrawLine(dotted, corner, At(hover));
        }
        if (Actor != null && !current.Hidden)
            dc.DrawImage(Actor, new Rect(Actor.Size), new Rect(now.X - Actor.Size.Width * scale / 2, now.Y + tile / 2 - Actor.Size.Height * scale,
                Actor.Size.Width * scale, Actor.Size.Height * scale));
        var square = new Rect(now.X - tile / 2, now.Y - tile / 2, tile, tile);
        dc.DrawRectangle(null, new Pen(Ink, 4), square);
        dc.DrawRectangle(null, new Pen(CurrentColor, 2), square);
        if (current.Facing is int way)
        {
            var (dx, dy) = EventRoute.Delta(way);
            var dot = now + new Vector(dx * tile * .47, dy * tile * .47);
            dc.DrawEllipse(CurrentColor, new Pen(Ink, 1), dot, 3, 3);
        }
    }
}
