using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;

namespace Triforge.Editor.Views;

/// <summary>
/// A panel in the look's metal frame (EditorLook.cs), its inside the look's card, over which clouds or leaves go by. In Classic it is
/// its <see cref="Fill"/> alone, with no edge: the panel as it was.
/// </summary>
internal sealed class FrameBox : Decorator
{
    private readonly string _metal;
    private readonly double _edge;
    private static readonly HashSet<FrameBox> s_shown = new();

    /// <summary>What Classic paints behind the panel (null: nothing).</summary>
    public IBrush Fill { get; init; }

    /// <param name="metal">"main" (the bright one) or "side".</param>
    /// <param name="edge">The frame's width, in screen points (its picture's is 6).</param>
    public FrameBox(Control child, string metal = "side", double edge = 6)
    {
        (_metal, _edge) = (metal, edge);
        Child = child;
        ClipToBounds = true;
        RenderOptions.SetBitmapInterpolationMode(this, BitmapInterpolationMode.None);
        Fit();
    }

    internal static bool AnySeen => s_shown.Any(f => f.IsEffectivelyVisible && TopLevel.GetTopLevel(f) is Window { IsActive: true, WindowState: not WindowState.Minimized } or null);
    internal static void MoveAll() { foreach (var f in s_shown) if (f.IsEffectivelyVisible) f.InvalidateVisual(); }

    private void Fit()
    {
        Padding = new Thickness(EditorLook.Classic ? 0 : _edge);
        InvalidateVisual();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        s_shown.Add(this);
        EditorLook.Changed += Fit;
        Fit();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        s_shown.Remove(this);
        EditorLook.Changed -= Fit;
    }

    public override void Render(DrawingContext ctx)
    {
        var all = new Rect(Bounds.Size);
        if (EditorLook.Classic)
        {
            if (Fill != null) ctx.FillRectangle(Fill, all);
            return;
        }
        ctx.FillRectangle(Tiles("card", 0, 0), all);
        int d = EditorLook.Drift;
        ctx.FillRectangle(Tiles("drift", d % 320, d / 3 % 320), all);
        Frame(ctx, EditorLook.Picture(_metal), all, _edge);
    }

    private static ImageBrush Tiles(string name, double x, double y) => new(EditorLook.Picture(name))
    {
        TileMode = TileMode.Tile, Stretch = Stretch.Fill,
        DestinationRect = new RelativeRect(x, y, 320, 320, RelativeUnit.Absolute),
    };

    /// <summary>A frame's picture (48 x 48, its edge 6) round a place: its corners once, its sides again and again.</summary>
    internal static void Frame(DrawingContext ctx, Bitmap b, Rect r, double e)
    {
        double side = 36 * e / 6;
        void Row(double sy, double y)
        {
            for (double x = r.X + e; x < r.Right - e; x += side)
            {
                double w = Math.Min(side, r.Right - e - x);
                ctx.DrawImage(b, new Rect(6, sy, w * 6 / e, 6), new Rect(x, y, w, e));
            }
        }
        void Column(double sx, double x)
        {
            for (double y = r.Y + e; y < r.Bottom - e; y += side)
            {
                double h = Math.Min(side, r.Bottom - e - y);
                ctx.DrawImage(b, new Rect(sx, 6, 6, h * 6 / e), new Rect(x, y, e, h));
            }
        }
        Row(0, r.Y); Row(42, r.Bottom - e);
        Column(0, r.X); Column(42, r.Right - e);
        foreach (var (sx, x) in new[] { (0, r.X), (42, r.Right - e) })
            foreach (var (sy, y) in new[] { (0, r.Y), (42, r.Bottom - e) })
                ctx.DrawImage(b, new Rect(sx, sy, 6, 6), new Rect(x, y, e, e));
    }
}

/// <summary>The metal line under the bars (the launcher's under its pages' names); nothing in Classic.</summary>
internal sealed class MetalRule : Control
{
    public MetalRule() => Fit();
    private void Fit() { Height = EditorLook.Classic ? 0 : 6; InvalidateVisual(); }
    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) { base.OnAttachedToVisualTree(e); EditorLook.Changed += Fit; Fit(); }
    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) { base.OnDetachedFromVisualTree(e); EditorLook.Changed -= Fit; }

    public override void Render(DrawingContext ctx)
    {
        if (EditorLook.Classic) return;
        var b = EditorLook.Picture("main");
        for (double x = 0; x < Bounds.Width; x += 36)
            ctx.DrawImage(b, new Rect(6, 0, Math.Min(36, Bounds.Width - x), 4), new Rect(x, 0, Math.Min(36, Bounds.Width - x), 4));
        ctx.FillRectangle(Brushes.Black, new Rect(0, 4, Bounds.Width, 2));
    }
}
