using System;

namespace Triforge.ZeldaGame;

// Port (several players in one file): all of them on the maps, the world's and the dungeons', each in their color.
public static partial class Partners
{
    /// <summary>The room that Link is in: the place's, or in a mod's big room the part of it under his feet.</summary>
    public static int RoomOf(int player) => DungBigRoom.PartUnder(X(player) + 8, Y(player) + 12) is >= 0 and var part ? part : RoomStore.Here;

    /// <summary>That Link's mark on a map: nowhere on it for one who watches another, whose mark is there.</summary>
    public static (float X, float Y) MarkAt(int player, float x, float y) => IsSpectator(player) && !LooksAround(player) ? (-9999 - 100 * player, 0) : (x, y);

    /// <summary>Marks that would hide one another on a map, moved apart until each is seen, around where they are.</summary>
    /// <param name="least">how far from one another they are to be</param>
    public static void MoveApart(Span<(float X, float Y)> marks, float least)
    {
        for (int turn = 0; turn < 12; turn++)
        {
            bool still = true;
            for (int i = 0; i < marks.Length; i++)
                for (int j = i + 1; j < marks.Length; j++)
                {
                    float dx = marks[j].X - marks[i].X, dy = marks[j].Y - marks[i].Y, far = MathF.Sqrt(dx * dx + dy * dy);
                    if (far >= least - 0.1f)
                        continue;
                    // (on the very same spot: each its own way)
                    (dx, dy) = far < 0.01f ? (MathF.Cos(j * 2.1f), MathF.Sin(j * 2.1f)) : (dx / far, dy / far);
                    float by = (least - far) / 2;
                    marks[i] = (marks[i].X - dx * by, marks[i].Y - dy * by);
                    marks[j] = (marks[j].X + dx * by, marks[j].Y + dy * by);
                    still = false;
                }
            if (still)
                return;
        }
    }
}
