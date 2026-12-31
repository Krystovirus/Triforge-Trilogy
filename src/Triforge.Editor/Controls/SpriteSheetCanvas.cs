using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace Triforge.Editor.Controls;

/// <summary>The full source sheet with a selectable frame grid or freely drawn crop rectangles.</summary>
internal sealed class SpriteSheetCanvas : Grid
{
    internal readonly PixelCanvas Picture = new() { ShowGrid = false, Name = "SpriteSheetPixels" };
    private readonly Markings _marks;
    private PixelPoint? _start;
    private PixelRect? _drag;
    private bool _right;
    internal bool FreeRectangles { get; set; }
    internal List<PixelRect> Cells { get; set; } = new();
    internal List<PixelRect> Selected { get; } = new();
    internal Action Changed;
    internal Action<string> Notice;
    private int _width, _height;
    internal int Zoom { get => Picture.Zoom; set { Picture.Zoom = value; Width = _width * value; Height = _height * value; _marks.InvalidateVisual(); } }

    internal SpriteSheetCanvas(uint[] pixels, int width, int height)
    {
        _width = width; _height = height;
        _marks = new Markings(this) { IsHitTestVisible = false };
        Children.Add(Picture); Children.Add(_marks); Picture.ShowColours(pixels, width, height); Zoom = 2;
        Picture.PixelPressed += (p, right) => { _start = p; _right = right; _drag = null; };
        Picture.PixelDragged += p => { if (_start is { } first) { _drag = Rect(first, p); _marks.InvalidateVisual(); } };
        Picture.PixelReleased += Release;
    }

    private static PixelRect Rect(PixelPoint a, PixelPoint b) => new(Math.Min(a.X, b.X), Math.Min(a.Y, b.Y), Math.Abs(a.X - b.X) + 1, Math.Abs(a.Y - b.Y) + 1);
    private static bool Contains(PixelRect r, PixelPoint p) => p.X >= r.X && p.Y >= r.Y && p.X < r.X + r.Width && p.Y < r.Y + r.Height;
    private static bool Touches(PixelRect a, PixelRect b) => a.X < b.X + b.Width && a.Y < b.Y + b.Height && a.X + a.Width > b.X && a.Y + a.Height > b.Y;

    private void Release()
    {
        if (_start is not { } start) return;
        if (_right)
            Selected.RemoveAll(r => _drag is { } span ? Touches(r, span) : Contains(r, start));
        else if (FreeRectangles)
        {
            if (_drag is { } r && r.Width <= 128 && r.Height <= 128) Add(r);
            else Notice?.Invoke("Drag a frame rectangle up to 128 × 128 pixels. Right-click removes it.");
        }
        else if (_drag is { } selection)
            foreach (var r in Cells.Where(r => Touches(r, selection))) Add(r);
        else
        {
            int cell = Cells.FindIndex(r => Contains(r, start));
            if (cell >= 0) { var r = Cells[cell]; if (!Selected.Remove(r)) Add(r); }
        }
        _start = null; _drag = null; Refresh();
    }

    internal void Add(PixelRect r)
    {
        if (Selected.Contains(r)) return;
        if (Selected.Count >= Engine.SpriteSheetImport.MaxFrames) { Notice?.Invoke("Select up to 256 frames per animation."); return; }
        Selected.Add(r);
    }
    internal void Refresh() { _marks.InvalidateVisual(); Changed?.Invoke(); }

    private sealed class Markings(SpriteSheetCanvas owner) : Control
    {
        public override void Render(DrawingContext context)
        {
            int zoom = owner.Zoom;
            Rect BoundsOf(PixelRect r) => new(r.X * zoom, r.Y * zoom, r.Width * zoom, r.Height * zoom);
            if (!owner.FreeRectangles)
            {
                var pen = new Pen(new SolidColorBrush(Color.FromArgb(110, 240, 228, 206)), 1);
                var visible = Bounds;
                foreach (var r in owner.Cells) if (BoundsOf(r).Intersects(visible)) context.DrawRectangle(null, pen, BoundsOf(r));
            }
            for (int i = 0; i < owner.Selected.Count; i++)
            {
                var r = BoundsOf(owner.Selected[i]);
                context.DrawRectangle(new SolidColorBrush(Color.FromArgb(35, 242, 193, 125)), new Pen(Brushes.Gold, 2), r);
                var text = new FormattedText((i + 1).ToString(), System.Globalization.CultureInfo.InvariantCulture, FlowDirection.LeftToRight,
                    new Typeface("Inter"), 12, Brushes.White);
                context.DrawRectangle(Brushes.Black, null, new Rect(r.X, r.Y, text.Width + 6, text.Height));
                context.DrawText(text, new Point(r.X + 3, r.Y));
            }
            if (owner._drag is { } drag) context.DrawRectangle(null, new Pen(Brushes.White, 2), BoundsOf(drag));
        }
    }
}
