using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Triforge.Editor.Controls;

/// <summary>A map tile picker for the event draft and transfer destination.</summary>
public sealed class EventMapPreview : Control
{
    public IImage Map { get; set; }
    public IImage Upper { get; set; }
    public IImage Actor { get; set; }
    public PixelPoint EventTile { get; set; }
    public PixelPoint? TestTile { get; set; }
    public bool WholeMap { get; set; }
    public int ArrivalFacing { get; set; }
    public IReadOnlyList<PixelPoint> Neighbors { get; init; } = Array.Empty<PixelPoint>();
    public event Action<PixelPoint> Picked;

    public EventMapPreview()
    {
        Height = 148;
        ClipToBounds = true;
        Cursor = new Cursor(StandardCursorType.Cross);
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
    }

    private (Rect Source, Rect Display) View()
    {
        if (Map == null || Bounds.Width <= 0 || Bounds.Height <= 0) return default;
        double width = WholeMap ? Map.Size.Width : Math.Min(256, Map.Size.Width);
        double height = WholeMap ? Map.Size.Height : Math.Min(128, Map.Size.Height);
        double x = Math.Clamp((EventTile.X + .5) * 16 - width / 2, 0, Map.Size.Width - width);
        double y = Math.Clamp((EventTile.Y + .5) * 16 - height / 2, 0, Map.Size.Height - height);
        double scale = Math.Min(Bounds.Width / width, Bounds.Height / height);
        return (new Rect(Math.Floor(x / 16) * 16, Math.Floor(y / 16) * 16, width, height),
            new Rect((Bounds.Width - width * scale) / 2, (Bounds.Height - height * scale) / 2, width * scale, height * scale));
    }

    internal PixelPoint? TileAt(Point point)
    {
        var (source, display) = View();
        if (display.Width <= 0 || point.X < display.X || point.Y < display.Y || point.X >= display.Right || point.Y >= display.Bottom) return null;
        return new PixelPoint((int)((source.X + (point.X - display.X) * source.Width / display.Width) / 16),
            (int)((source.Y + (point.Y - display.Y) * source.Height / display.Height) / 16));
    }

    internal Point PointAt(PixelPoint tile)
    {
        var (source, display) = View();
        if (display.Width <= 0) return default;
        return new Point(display.X + ((tile.X + .5) * 16 - source.X) * display.Width / source.Width,
            display.Y + ((tile.Y + .5) * 16 - source.Y) * display.Height / source.Height);
    }

    internal void Pick(PixelPoint tile) => Picked?.Invoke(tile);

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed && TileAt(e.GetPosition(this)) is { } tile)
        { Pick(tile); e.Handled = true; }
    }

    public override void Render(DrawingContext context)
    {
        context.DrawRectangle(new SolidColorBrush(Color.Parse("#150d12")), null, new Rect(Bounds.Size));
        var (source, display) = View();
        if (display.Width <= 0) return;
        using var clip = context.PushClip(display);
        context.DrawImage(Map, source, display);
        if (Upper != null) context.DrawImage(Upper, source, display);
        foreach (var other in Neighbors)
            context.DrawEllipse(Brushes.Black, new Pen(Brushes.White, 1), PointAt(other), 3, 3);
        if (EventTile.X < 0 || EventTile.Y < 0 || EventTile.X >= Map.Size.Width / 16 || EventTile.Y >= Map.Size.Height / 16) return;
        double tileSize = 16 * display.Width / source.Width;
        var at = PointAt(EventTile);
        var square = new Rect(at.X - tileSize / 2, at.Y - tileSize / 2, tileSize, tileSize);
        if (Actor != null)
        {
            // The actor image is already at its authored size in map pixels.
            // Auto-fitting every actor to one tile concealed size differences.
            double scale = display.Width / source.Width;
            context.DrawImage(Actor, new Rect(Actor.Size), new Rect(at.X - Actor.Size.Width * scale / 2,
                square.Bottom - Actor.Size.Height * scale, Actor.Size.Width * scale, Actor.Size.Height * scale));
        }
        if (WholeMap && tileSize < 13)
        {
            context.DrawEllipse(null, new Pen(Brushes.Black, 4), at, 8, 8);
            context.DrawEllipse(null, new Pen(Brushes.White, 2), at, 8, 8);
        }
        context.DrawRectangle(null, new Pen(Brushes.Black, 4), square);
        context.DrawRectangle(null, new Pen(new SolidColorBrush(Color.Parse("#f2c17d")), 2), square);
        if (ArrivalFacing is >= 1 and <= 4)
        {
            var direction = ArrivalFacing switch { 1 => new Vector(0, -1), 2 => new Vector(0, 1), 3 => new Vector(-1, 0), _ => new Vector(1, 0) };
            var tip = at + direction * Math.Clamp(tileSize * 0.65, 5, 15);
            var side = new Vector(-direction.Y, direction.X) * 3.5;
            foreach (var pen in new[] { new Pen(Brushes.Black, 4), new Pen(Brushes.White, 2) })
            {
                context.DrawLine(pen, at, tip);
                context.DrawLine(pen, tip, tip - direction * 4 + side);
                context.DrawLine(pen, tip, tip - direction * 4 - side);
            }
        }
        if (TestTile is { } start)
        {
            var point = PointAt(start);
            context.DrawEllipse(new SolidColorBrush(Color.Parse("#8fe39e")), new Pen(Brushes.Black, 2), point, 6, 6);
            context.DrawLine(new Pen(Brushes.Black, 1.5), point + new Vector(-3, 0), point + new Vector(3, 0));
            context.DrawLine(new Pen(Brushes.Black, 1.5), point + new Vector(0, -3), point + new Vector(0, 3));
        }
    }
}
