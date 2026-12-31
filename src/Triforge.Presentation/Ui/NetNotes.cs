using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>
/// What happens to the players of the other devices, said at the top of the game's picture for a few seconds, in the player's color: one
/// comes in, is back, leaves, lost the network. And as long as it lasts: a player who is not heard, the game waited for.
/// </summary>
internal static class NetNotes
{
    private const double Life = 5, Fade = 0.25;
    private const int Most = 3;

    private sealed record Note(string Text, int Color, double At);
    private static readonly List<Note> s_notes = new();
    private static readonly Stopwatch s_clock = Stopwatch.StartNew();
    private static string s_waiting;
    private static bool s_installed;

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        UiScreens.AddHud(Draw);
    }

    /// <param name="color">a player's (<see cref="PlayerColors"/>); -1: nobody's</param>
    public static void Show(string text, int color)
    {
        s_notes.Add(new(text, color, s_clock.Elapsed.TotalSeconds));
        if (s_notes.Count > Most)
            s_notes.RemoveAt(0);
    }

    public static void Show(NetNews what, string name, int color) => Show((what switch
    {
        NetNews.Joined => EngineTexts.NetSomeoneJoins,
        NetNews.Back => EngineTexts.NetSomeoneBack,
        NetNews.Left => EngineTexts.NetSomeoneLeft,
        _ => EngineTexts.NetSomeoneLost,
    }).Format(name), color);

    /// <summary>Said until it is null: the device whose game it is is not heard.</summary>
    public static void Waiting(string text) => s_waiting = text;

    private static void Draw(UiPainter p)
    {
        double now = s_clock.Elapsed.TotalSeconds;
        s_notes.RemoveAll(n => now - n.At >= Life);
        if (s_notes.Count == 0 && s_waiting == null && !Party.Far)
            return;
        var view = p.GameView.Width > 0 ? p.GameView : new Rectangle(0, 0, p.Width, p.Height);
        float y = view.Y + 64 * p.S, keep = p.Alpha;   // (under the hearts and the items)
        if (s_waiting != null)
            Card(p, view, s_waiting, -1, ref y);
        foreach (var s in Party.Seats.Where(s => s.Weak))
            Card(p, view, EngineTexts.NetWeak.Format(s.Name), s.Color, ref y);
        foreach (var n in s_notes)
        {
            p.Alpha = keep * (float)Math.Clamp(Math.Min((now - n.At) / Fade, (Life - now + n.At) / Fade), 0, 1);
            Card(p, view, n.Text, n.Color, ref y);
            p.Alpha = keep;
        }
    }

    private static void Card(UiPainter p, Rectangle view, string text, int color, ref float y)
    {
        float S = p.S, line = p.LineHeight(UiTextSize.Normal), most = Math.Min(view.Width - 40 * S, 720 * S);
        var lines = p.Wrap(text, most - 44 * S, UiTextSize.Normal);
        float w = lines.Max(l => p.Measure(l, UiTextSize.Normal).X) + 44 * S, h = lines.Count * line + 14 * S;
        var box = new Rectangle((int)(view.X + (view.Width - w) / 2), (int)y, (int)w, (int)h);
        p.Fill(box, new Color(14, 11, 30) * 0.92f);
        p.Fill(new Rectangle(box.X, box.Y, (int)(8 * S), box.Height), color < 0 ? UiTheme.Gold : PlayerColors.Of(color));
        p.Frame(box, UiTheme.KeyCapLine, Math.Max(1, (int)S));
        float at = box.Y + 7 * S;
        foreach (var l in lines)
        {
            p.TextCentered(l, box.Center.X + 4 * S, at, UiTheme.Text);
            at += line;
        }
        y += h + 6 * S;
    }
}
