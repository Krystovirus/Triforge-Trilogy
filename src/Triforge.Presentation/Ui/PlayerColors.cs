using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Input;

namespace Triforge.Presentation.Ui;

/// <summary>The players' colors: the tunic of each one's Link, on this computer or in a game played together (Api.PlayerColor's numbers).</summary>
internal static class PlayerColors
{
    public const int Count = 8;

    /// <summary>Those given one after the other to the players who come in: green, red, blue, purple, then the others.</summary>
    public static readonly int[] InOrder = { 0, 2, 1, 4, 3, 5, 6, 7 };

    private static readonly uint[] kTunic =
    {
        0, 0xffd06838, 0xff3030e0, 0xff20b8e8, 0xffc04898, 0xffa070f0, 0xffb0b030, 0xffe0e0e0,
    };   // 0xAABBGGRR (green: the game's own)

    /// <summary>Its color on a screen.</summary>
    public static Color Of(int color) => color == 0 ? new Color(0x4f, 0xb8, 0x4a) : new Color(kTunic[color]);

    /// <summary>The same for words, light enough on a dark panel.</summary>
    public static Color Text(int color) => Color.Lerp(Of(color), Color.White, 0.35f);

    public static string NameOf(int color) => EngineTexts.PlayersColors[color].Text;

    /// <summary>The first color nobody has.</summary>
    public static int Free(IEnumerable<Party.Seat> seats) => InOrder.First(c => !seats.Any(s => s.Color == c));

    /// <summary>The next color nobody has, one way or the other.</summary>
    public static int Next(IReadOnlyList<Party.Seat> seats, Party.Seat of, int way)
    {
        int at = Array.IndexOf(InOrder, of.Color);
        do at = (at + way + Count) % Count;
        while (seats.Any(s => s != of && s.Color == InOrder[at]));
        return InOrder[at];
    }

    /// <summary>A color of a picture of Link (0xAABBGGRR) in the player's: the tunic's greens take its hue, as light as they were.</summary>
    public static uint Tint(uint c, int color)
    {
        if (color == 0)
            return c;
        int r = (int)(c & 0xff), g = (int)(c >> 8 & 0xff), b = (int)(c >> 16 & 0xff);
        if (g <= r + 12 || g <= b + 12)
            return c;
        uint t = kTunic[color];
        double light = g / 255.0 * 1.15;
        int tr = (int)Math.Min(255, (t & 0xff) * light), tg = (int)Math.Min(255, (t >> 8 & 0xff) * light), tb = (int)Math.Min(255, (t >> 16 & 0xff) * light);
        return 0xff000000u | (uint)tb << 16 | (uint)tg << 8 | (uint)tr;
    }
}
