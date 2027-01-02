using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Media;
using Avalonia.VisualTree;

namespace Triforge.Editor.Views;

/// <summary>
/// The interface's size (View › Interface size), for the screens where the texts are small: every window's content drawn
/// bigger, the window with it, and its lists, menus and tips (Theme.axaml: Popup). At 100 % nothing is touched. The map keeps
/// its own zoom, so its pixels stay even (MainWindow.SetScale).
/// </summary>
internal static class UiSize
{
    /// <summary>The sizes to choose from, in percent; a window offers those its screen has room for.</summary>
    public static readonly int[] Steps = { 70, 80, 90, 100, 110, 125, 150, 175, 200, 250, 300 };

    public static int Percent { get; private set; } = 100;
    public static double Scale => Percent / 100.0;

    // a window open: what draws its content bigger, the size its own measures were multiplied by
    private sealed class Kept { public LayoutTransformControl Body; public double By = 1; }
    private static readonly Dictionary<Window, Kept> s_open = new();
    private static bool s_installed;

    /// <summary>Every window that opens from now on is made at the size chosen.</summary>
    public static void Install()
    {
        if (s_installed) return;
        s_installed = true;
        Window.WindowOpenedEvent.AddClassHandler<Window>((w, _) => Opening(w));   // (raised before the window reads its measures)
        TemplatedControl.TemplateAppliedEvent.AddClassHandler<Window>((w, e) => { if (e.Source == w) Wrap(w, e.NameScope); });
    }

    /// <summary>The size chosen, for the windows open too.</summary>
    public static void Choose(int percent)
    {
        percent = Steps.Contains(percent) ? percent : 100;
        if (percent == Percent) return;
        Percent = percent;
        foreach (var (w, k) in s_open.ToArray())
        {
            Measure(w, k, opening: false);
            Draw(k);
        }
    }

    /// <summary>The screen has room for the editor's smallest window at this size.</summary>
    public static bool Fits(Window w, int percent) =>
        percent <= 100 || Room(w) is not { } r || r.Width * 100 / percent >= 900 && r.Height * 100 / percent >= 560;

    private static void Opening(Window w)
    {
        if (!s_open.TryGetValue(w, out var k))
        {
            s_open[w] = k = new Kept();
            w.Closed += (_, _) => s_open.Remove(w);
        }
        Measure(w, k, opening: true);
    }

    // the window's own measures: written for 100 %
    private static void Measure(Window w, Kept k, bool opening)
    {
        double by = Scale / k.By;
        if (by == 1) return;
        k.By = Scale;
        var room = Room(w) ?? new Size(double.PositiveInfinity, double.PositiveInfinity);
        double Wide(double v) => Math.Min(v * by, room.Width);
        double High(double v) => Math.Min(v * by, room.Height);
        w.MinWidth = Wide(w.MinWidth);
        w.MinHeight = High(w.MinHeight);
        if (!double.IsInfinity(w.MaxWidth)) w.MaxWidth *= by;
        if (!double.IsInfinity(w.MaxHeight)) w.MaxHeight *= by;
        if (w.WindowState != WindowState.Normal) return;
        // the main window open keeps its size, as a page does when its text grows
        bool keep = !opening && w is MainWindow;
        if (!double.IsNaN(w.Width)) w.Width = keep ? Math.Max(w.Width, w.MinWidth) : Wide(w.Width);
        if (!double.IsNaN(w.Height)) w.Height = keep ? Math.Max(w.Height, w.MinHeight) : High(w.Height);
    }

    private static void Wrap(Window w, INameScope names)
    {
        if (names.Find<ContentPresenter>("PART_ContentPresenter") is not { } inside) return;
        if (!s_open.TryGetValue(w, out var k)) return;
        var body = new LayoutTransformControl();
        switch (inside.GetVisualParent())
        {
            case Decorator d: d.Child = null; body.Child = inside; d.Child = body; break;
            case Panel p: int at = p.Children.IndexOf(inside); p.Children.RemoveAt(at); body.Child = inside; p.Children.Insert(at, body); break;
            default: return;
        }
        k.Body = body;
        Draw(k);
    }

    private static void Draw(Kept k)
    {
        if (k.Body != null) k.Body.LayoutTransform = Percent == 100 ? null : new ScaleTransform(Scale, Scale);
    }

    // the screen's room for a window (its bars left out)
    private static Size? Room(Window w)
    {
        var s = w.Screens;
        var on = w.IsVisible ? s?.ScreenFromWindow(w) : w.Owner is Window o ? s?.ScreenFromWindow(o) : null;
        on ??= s?.Primary;
        return on == null || on.WorkingArea.Width <= 0 ? null : new Size(on.WorkingArea.Width / on.Scaling, on.WorkingArea.Height / on.Scaling);
    }

    /// <summary>(The self test's: the control a window's content is drawn bigger by.)</summary>
    internal static LayoutTransformControl BodyOf(Window w) => s_open.TryGetValue(w, out var k) ? k.Body : null;
}
