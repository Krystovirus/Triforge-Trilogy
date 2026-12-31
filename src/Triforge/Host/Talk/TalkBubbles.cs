using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;
using Triforge.Presentation.Ui;
using Triforge.ZeldaGame;

namespace Triforge.Host.Talk;

/// <summary>
/// What the players say, in a bubble over the head of each one's Link for a few seconds, edged with their color; who is out of the picture
/// has it at its edge, on their side, with their name.
/// </summary>
internal static class TalkBubbles
{
    private sealed record Bubble(Words Words, string Name, double At)
    {
        public double Life => Words.IsPicture ? 3.5 : 4 + Words.Said.Length * 0.05;
    }

    private const double Comes = 0.12, Goes = 0.3;
    private static readonly Color kPaper = new(250, 244, 224), kInk = new(38, 28, 44), kEdge = new(24, 18, 34);
    private static readonly Dictionary<int, Bubble> s_bubbles = new();   // by the player's color: nobody else has it
    private static readonly Stopwatch s_clock = Stopwatch.StartNew();
    private static readonly List<Rectangle> s_taken = new();
    private static bool s_installed;

    public static void Install()
    {
        if (s_installed)
            return;
        s_installed = true;
        UiScreens.AddHud(Draw, isFixed: true);   // (it goes with the world: in each player's view)
    }

    /// <summary>That player says it now: it takes the place of what they said before.</summary>
    public static void Say(int color, string name, Words words) => s_bubbles[color] = new(words, name, s_clock.Elapsed.TotalSeconds);

    public static void Clear() => s_bubbles.Clear();

    /// <summary>The middle of a player's Link and the top of his head, on the picture drawn.</summary>
    public static (Vector2 Middle, Vector2 Head) Of(UiPainter p, int player)
    {
        var (x, y, z) = player == (Partners.Viewing >= 0 ? Partners.Viewing : Partners.Here) || !Partners.On ? Shown() : (Partners.X(player), Partners.Y(player), (int)(sbyte)Partners.Of(player, 0x24));
        return (Api.Game.World.PointOn(p, x + 8, y - z + 12), Api.Game.World.PointOn(p, x + 8, y - z - 1));
    }

    private static (int X, int Y, int Z) Shown() => Presentation.Hd.HdScene.LinkShown is var l ? (l.X, l.Y, l.Z) : default;

    private static void Draw(UiPainter p)
    {
        double now = s_clock.Elapsed.TotalSeconds;
        foreach (var (color, b) in s_bubbles.ToArray())
            if (now - b.At >= b.Life)
                s_bubbles.Remove(color);
        if (s_bubbles.Count == 0)
            return;
        bool world = ExtZoom.ShowsWorld;
        s_taken.Clear();
        float keep = p.Alpha;
        for (int i = 0; i < Party.Seats.Count; i++)
        {
            var seat = Party.Seats[i];
            if (!s_bubbles.TryGetValue(seat.Color, out var b))
                continue;
            double age = now - b.At;
            p.Alpha = keep * (float)Math.Clamp(Math.Min(age / Comes, (b.Life - age) / Goes), 0, 1);
            var head = world && i < Partners.Count ? Of(p, i).Head : new Vector2(p.GameView.Center.X, p.GameView.Y + 70 * p.S);
            One(p, b, seat.Color, head - new Vector2(0, (float)(Math.Clamp(age / Comes, 0, 1) - 1) * -4 * p.GameScale), known: world);
        }
        p.Alpha = keep;
    }

    private static void One(UiPainter p, Bubble b, int color, Vector2 head, bool known)
    {
        var view = p.GameView;
        float S = p.S, lh = p.LineHeight(UiTextSize.Normal);
        bool away = !known || !view.Contains(head) || head.Y < view.Y + 6 * S;
        // the picture: as big as the game's own pixels, never smaller than can be read
        int picture = Math.Max(1, (int)Math.Round(Math.Max(p.GameScale, 1.5f * S))) * Emojis.Size;
        var lines = b.Words.IsPicture ? new List<string>() : p.Wrap(b.Words.Said, Math.Min(230 * S, view.Width * 0.6f), UiTextSize.Normal);
        if (away && !b.Words.IsPicture)
            lines.Insert(0, b.Name);
        float w = b.Words.IsPicture ? picture : lines.Max(l => p.Measure(l, UiTextSize.Normal).X), h = b.Words.IsPicture ? picture : lines.Count * lh;
        if (away && b.Words.IsPicture)
            (w, h) = (Math.Max(w, p.Measure(b.Name, UiTextSize.Normal).X), h + lh);
        int px = Math.Max(2, (int)Math.Round(p.GameScale)), pad = (int)(6 * S), across = b.Words.IsPicture ? pad : (int)(14 * S), tail = 4 * px;
        var box = new Rectangle((int)(head.X - w / 2) - across, (int)(head.Y - h) - 2 * pad - tail, (int)w + 2 * across, (int)h + 2 * pad);
        int side = (int)(6 * S);
        box.X = Math.Clamp(box.X, view.X + side, Math.Max(view.X + side, view.Right - side - box.Width));
        box.Y = Math.Clamp(box.Y, view.Y + side, Math.Max(view.Y + side, view.Bottom - side - box.Height));
        // two Links side by side: one over the other
        for (int tries = 0; tries < 4 && s_taken.Find(r => r.Intersects(box)) is { Width: > 0 } other; tries++)
            box.Y = other.Y - box.Height - 2 * px >= view.Y + side ? other.Y - box.Height - 2 * px : other.Bottom + 2 * px;
        s_taken.Add(box);

        Paper(p, box, px, PlayerColors.Of(color));
        if (!away && box.Bottom <= head.Y && head.X > box.X + 4 * px && head.X < box.Right - 4 * px)
            for (int i = 0; i < 4; i++)   // the tail, a step for each pixel of the game
            {
                int half = (4 - i) * px, x = (int)head.X, y = box.Bottom + (i - 1) * px;
                p.Fill(new Rectangle(x - half - px, y, 2 * (half + px), px), kEdge);
                if (i < 3)
                    p.Fill(new Rectangle(x - half, y, 2 * half, px), i == 0 ? kPaper : PlayerColors.Of(color));
            }
        float ty = box.Y + pad;
        if (b.Words.IsPicture)
        {
            p.Pixels(Emojis.Size, Emojis.Size, Emojis.All[b.Words.What], new Rectangle(box.Center.X - picture / 2, (int)ty, picture, picture));
            if (away)
                p.TextCentered(b.Name, box.Center.X, ty + picture, kInk);
            return;
        }
        for (int i = 0; i < lines.Count; i++, ty += lh)
            p.TextCentered(lines[i], box.Center.X, ty, away && i == 0 ? Color.Lerp(PlayerColors.Of(color), kInk, 0.35f) : kInk);
    }

    /// <summary>A bubble's paper: its corners cut as the game's pixels are, its edge of that color.</summary>
    public static void Paper(UiPainter p, Rectangle box, int px, Color color, Color? paper = null)
    {
        void Cut(Rectangle r, Color c)
        {
            p.Fill(new Rectangle(r.X + px, r.Y, r.Width - 2 * px, r.Height), c);
            p.Fill(new Rectangle(r.X, r.Y + px, px, r.Height - 2 * px), c);
            p.Fill(new Rectangle(r.Right - px, r.Y + px, px, r.Height - 2 * px), c);
        }
        var outer = box;
        outer.Inflate(px, px);
        Cut(outer, kEdge);
        Cut(box, color);
        var inner = box;
        inner.Inflate(-px, -px);
        p.Fill(inner, paper ?? kPaper);
    }
}
