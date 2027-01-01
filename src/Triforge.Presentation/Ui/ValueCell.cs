using System;
using Microsoft.Xna.Framework;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The value of a line of the options and of the mods' menus, drawn in its box: two cases side by side, a list that opens
/// (<see cref="ChoiceListScreen"/>), a bar with its cursor, a button. The chosen line's is gold, or ringed.
/// </summary>
internal static class ValueCell
{
    /// <summary>Two choices side by side, the one in use lit.</summary>
    /// <returns>Where each is.</returns>
    public static (Rectangle First, Rectangle Second) Cases(UiPainter p, Rectangle v, string first, string second, bool isSecond, bool chosen, bool live)
    {
        float S = p.S;
        p.Fill(v, UiTheme.Value);
        int pad = Math.Max(2, (int)(3 * S)), w = (v.Width - 2 * pad) / 2, line = Math.Max(2, (int)(3 * S));
        var (a, b) = (new Rectangle(v.X + pad, v.Y + pad, w, v.Height - 2 * pad), new Rectangle(v.X + pad + w, v.Y + pad, w, v.Height - 2 * pad));
        var size = Fits(p, first, second, w) ? UiTextSize.Normal : UiTextSize.Small;
        float y = v.Center.Y - p.LineHeight(size) / 2;
        foreach (var (r, name, on) in new[] { (a, first, !isSecond), (b, second, isSecond) })
        {
            bool gold = on && chosen && live;   // (gold with dark letters in both styles: the line itself is lit around it)
            bool off = !UiStyle.Classic && name == EngineTexts.OptionsOff.Text;   // (green says on)
            if (on) p.Fill(r, gold ? UiTheme.Gold : off ? UiTheme.PanelLine : UiTheme.CaseOn);
            if (gold && !UiStyle.Classic) p.Frame(r, UiTheme.RingColor, Math.Max(1, (int)(2 * S)));
            else if (gold) p.Ringed(r);
            else if (on && !UiStyle.Classic) p.Frame(r, !live ? UiTheme.Faint : off ? UiTheme.NoteBar : UiTheme.Ok * 0.8f, Math.Max(1, (int)(2 * S)));
            else if (on) p.Fill(new Rectangle(r.X, r.Bottom - line, r.Width, line), live ? UiTheme.Gold : UiTheme.Faint);
            p.TextCentered(p.Ellipsis(name, r.Width - 8 * S, size), r.Center.X, y, !live ? UiTheme.Faint : gold ? UiTheme.ChosenText : on ? UiTheme.CaseOnText : UiTheme.Dim, size);
        }
        return (a, b);
    }

    private static bool Fits(UiPainter p, string a, string b, float w) =>
        Math.Max(p.Measure(a, UiTextSize.Normal).X, p.Measure(b, UiTextSize.Normal).X) <= w - 12 * p.S;

    /// <summary>The choice in use of a line whose list opens.</summary>
    public static void List(UiPainter p, Rectangle v, string text, bool chosen, bool live)
    {
        float S = p.S, arrow = 44 * S;
        bool gold = chosen && live;
        if (gold && UiStyle.Classic) p.Chosen(v);
        else p.Fill(v, UiTheme.Value);
        var ink = !live ? UiTheme.Faint : gold ? UiTheme.ChosenInk : UiTheme.Text;
        p.TriangleDown(new Vector2(v.Right - arrow / 2, v.Center.Y), 15 * S, !live ? UiTheme.Faint : gold && UiStyle.Classic ? UiTheme.ChosenInk : UiTheme.ArrowInk);
        // (in the middle; a long one goes up to the arrow, then in smaller letters, rather than cut)
        float room = v.Width - arrow - 14 * S;
        var size = p.Measure(text, UiTextSize.Normal).X <= room ? UiTextSize.Normal : UiTextSize.Small;
        text = p.Ellipsis(text, room, size);
        float w = p.Measure(text, size).X, x = Math.Min(v.Center.X - w / 2, v.Right - arrow - w);
        p.Text(text, x, v.Center.Y - p.LineHeight(size) / 2, ink, size);
    }

    /// <summary>A bar and its cursor, its value at its right.</summary>
    /// <param name="at">Where the cursor is, 0 to 1.</param>
    /// <param name="widest">The longest value it can show: the bar keeps its length.</param>
    /// <returns>The bar, from its first notch to its last.</returns>
    public static Rectangle Bar(UiPainter p, Rectangle v, float at, string text, string widest, bool chosen, bool live)
    {
        float S = p.S;
        p.Fill(v, UiTheme.Value);
        if (chosen && live && UiStyle.Classic) p.Ringed(v);
        float num = Math.Max(p.Measure(widest, UiTextSize.Normal).X, p.Measure(text, UiTextSize.Normal).X);
        int h = Math.Max(4, (int)(8 * S)), kw = Math.Max(6, (int)(14 * S)), kh = Math.Min(v.Height - (int)(10 * S), (int)(28 * S)), edge = Math.Max(1, (int)(2 * S));
        var track = new Rectangle(v.X + (int)(22 * S), v.Center.Y - h / 2, (int)(v.Width - 22 * S - num - 44 * S), h);
        p.Fill(new Rectangle(track.X - edge, track.Y - edge, track.Width + 2 * edge, track.Height + 2 * edge), UiTheme.PanelLine);
        p.Fill(track, UiTheme.ScrollTrack);
        int x = (int)MathF.Round(track.Width * Math.Clamp(at, 0, 1));
        p.Fill(new Rectangle(track.X, track.Y, x, track.Height), live ? UiTheme.Gold : UiTheme.Faint);
        var knob = new Rectangle(track.X + x - kw / 2, v.Center.Y - kh / 2, kw, kh);
        p.Fill(new Rectangle(knob.X - edge, knob.Y - edge, knob.Width + 2 * edge, knob.Height + 2 * edge), UiTheme.RingGap);
        p.Fill(knob, !live ? UiTheme.Faint : chosen ? UiTheme.RingColor : UiTheme.Scroll);
        p.TextRight(text, v.Right - 14 * S, v.Center.Y - p.LineHeight(UiTextSize.Normal) / 2, live ? UiTheme.Text : UiTheme.Faint);
        return track;
    }

    /// <summary>The part of a line where its bar is taken: over its whole height, and a little past its ends.</summary>
    public static Rectangle Grab(Rectangle track, Rectangle line, float S) =>
        new(track.X - (int)(18 * S), line.Y, track.Width + (int)(36 * S), line.Height);

    /// <summary>The notch of a bar nearest to a point of the window.</summary>
    public static int Notch(Rectangle track, int x, int last) =>
        (int)Math.Clamp(MathF.Round((x - track.X) / (float)Math.Max(1, track.Width) * last), 0, last);

    /// <summary>An action: the box is its button.</summary>
    public static void Button(UiPainter p, Rectangle v, string text, bool chosen, bool live = true, Color? ink = null)
    {
        bool gold = chosen && live;
        if (gold && UiStyle.Classic) p.Chosen(v);
        else p.Fill(v, gold ? UiTheme.Gold : UiTheme.Value);
        p.TextCentered(p.Ellipsis(text, v.Width - 20 * p.S, UiTextSize.Normal), v.Center.X, v.Center.Y - p.LineHeight(UiTextSize.Normal) / 2,
            ink ?? (!live ? UiTheme.Faint : gold ? UiTheme.ChosenText : UiTheme.Text));
    }
}
