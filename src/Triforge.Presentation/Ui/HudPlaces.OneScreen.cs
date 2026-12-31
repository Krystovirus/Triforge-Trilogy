using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The HUD of several players in one picture: each has a corner of it - their item in a box of their color at the picture's side, their
/// hearts beside it, their magic lying under them -, and what belongs to all (rupees, bombs, arrows, keys) is in the middle of the top.
/// </summary>
internal static partial class HudPlaces
{
    private const int kCorner = 10, kBeside = 4;   // from the picture's side to a corner's HUD; between its parts
    private const int kHeartsAcross = 80;

    /// <summary>Several players' HUD is shown in one picture.</summary>
    internal static bool OneScreen => Partners.Together && !HudView.Editing;

    private static readonly HudSpot[] s_corners = new HudSpot[Partners.Most * 3];
    private static HudSpot s_common, s_floor, s_placeName;
    private static (int, float, (Rectangle, int, int), int, bool, Rectangle, Rectangle, Rectangle, int, int) s_cornersFor;

    // What is seen of the lying bar and of the hearts, in their tiles (Parallel Worlds: its bar lies already).
    private static Rectangle BarSeen => Hud.StatusIsHigh ? SeenOf(HudPiece.Magic) : BoxOf(HudPiece.Magic) is { IsEmpty: false } b ? new Rectangle(b.X + kBar.X, b.Y + kBar.Y, kBar.Width + b.Width - 48, kBar.Height) : Rectangle.Empty;

    // As the options ask, as long as two of them hold side by side.
    private static float CornerSize(Rectangle item) =>
        Math.Min(Math.Clamp(Set.HudSize, 50, 175) / 100f, (Picture.Width / 2f - kCorner - kBeside) / (item.Width + kBeside + kHeartsAcross));

    /// <summary>Where a player's own part of the HUD shows: the magic, the item's box, the hearts; the rest, once for all.</summary>
    public static HudSpot SpotOf(int player, HudPiece piece)
    {
        Rectangle item = SeenOf(HudPiece.ItemBox), counters = Counters, name = Hud.StatusIsHigh ? SeenOf(HudPiece.PlaceName) : Rectangle.Empty;
        float size = CornerSize(item);
        bool touch = TouchPad.Shown && TouchPad.Column == 0;
        var now = (Partners.Count, size, View, Side, touch, item, counters, name, BoxOf(HudPiece.Life).X, HeartCount);
        if (s_buttonsMoved || s_cornersFor != now)
        {
            s_buttonsMoved = false;
            s_cornersFor = now;
            LayCorners(size, item, counters, name, touch ? TouchPad.Parts().Select(p => p.Box).ToList() : new List<Rectangle>());
        }
        return piece switch
        {
            HudPiece.Magic => s_corners[player * 3], HudPiece.ItemBox => s_corners[player * 3 + 1], HudPiece.Life => s_corners[player * 3 + 2],
            HudPiece.Floor => s_floor, HudPiece.PlaceName => s_placeName, _ => s_common,
        };
    }

    private static void LayCorners(float size, Rectangle item, Rectangle counters, Rectangle name, List<Rectangle> buttons)
    {
        var pic = Picture;
        var life = BoxOf(HudPiece.Life);
        var hearts = new Rectangle(life.X + 1, life.Y, Math.Clamp(HeartCount, 1, life.IsEmpty ? 10 : life.Width / 8) * 8 - 1, Math.Max(2, HeartRows) * 8);   // (against the box, on either side)
        var bar = BarSeen;
        float high = Math.Max(item.Height, hearts.Height + 3 + bar.Height) * size, wide = (item.Width + kBeside + kHeartsAcross) * size;
        float Even(float v) => size == 1 ? MathF.Round(v) : v;
        HudSpot At(float x, float y, Rectangle seen) => new(size, Even(x) - seen.X * size, Even(y) - seen.Y * size);
        for (int i = 0; i < Partners.Most; i++)
        {
            bool right = (i & 1) != 0;
            float x = right ? pic.Right - kCorner - item.Width * size : pic.X + kCorner, y = i > 1 ? pic.Bottom - kCorner - high : kCorner;
            // (a touch screen's buttons: further into the picture, never under one)
            for (int n = 0; n < pic.Width / 2 && OnButton(buttons, item, At(x, y, item)); n++)
                x += right ? -1 : 1;
            float beside = right ? x - kBeside * size - hearts.Width * size : x + (item.Width + kBeside) * size;
            s_corners[i * 3 + 1] = At(x, y, item);
            s_corners[i * 3 + 2] = At(beside, y, hearts);
            s_corners[i * 3] = At(right ? x - (kBeside + bar.Width) * size : x + (item.Width + kBeside) * size, y + (hearts.Height + 3) * size, bar);
        }
        // what is all's: between the two corners of the top where there is the room, else under them
        bool between = pic.Width - 2 * (kCorner + wide) >= (counters.Width + 2 * kBeside) * size;
        float under = between ? kCorner : kCorner + high + kBeside;
        s_common = At(128 - counters.Width * size / 2, under, counters);
        s_placeName = At(128 - name.Width * size / 2, under + (counters.Height + 2) * size, name);   // (Parallel Worlds)
        s_floor = At(128 - 8 * size, under + (counters.Height + 2) * size, BoxOf(HudPiece.Floor));
    }

    /// <summary>The color of a player's box (BGR555).</summary>
    public static int ColorOf(int player)
    {
        var c = PlayerColors.Of(Party.ColorOf(player));
        return c.R >> 3 | c.G >> 3 << 5 | c.B >> 3 << 10;
    }
}
