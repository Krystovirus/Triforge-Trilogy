using System.Collections.Generic;

namespace Triforge.Api;

// The graphics and the colors a TileLook takes from an area or from a room.
public sealed partial class GraphicsRegistry
{
    // What moves in the rooms (water, lava, torches): the 32 pictures the game copies there every few frames, three times over, by main set.
    private readonly Dictionary<int, ushort[]> s_roomMoving = new();
    private readonly Dictionary<TileLook.Source, LookSet> s_sets = new();

    /// <summary>The graphics and the 256 colors of a place.</summary>
    internal sealed class LookSet(ushort[] graphics, ushort[] colors, ushort[] moving, int firstMoving)
    {
        public readonly ushort[] Colors = colors;

        public bool IsMoving(int number) => number >= firstMoving && number < firstMoving + kMoving;

        /// <summary>The number in its palette (0-15) of pixel <paramref name="i"/> (0-63) of a tile, turned as it says.</summary>
        public int NumberAt(int word, int frame, int i)
        {
            int number = word & 0x3ff, x = i & 7, row = (word & 0x8000) != 0 ? 7 - (i >> 3) : i >> 3, bit = (word & 0x4000) != 0 ? x : 7 - x;
            var from = IsMoving(number) ? moving : graphics;
            int at = (from == moving ? (frame * kMoving + number - firstMoving) * 16 : 0x2000 + number * 16 & 0x7fff) + row;
            ushort p01 = from[at], p23 = from[at + 8];
            return p01 >> bit & 1 | (p01 >> 8 + bit & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> 8 + bit & 1) << 3;
        }
    }

    internal LookSet LookOf(TileLook.Source source)
    {
        if (s_sets.TryGetValue(source, out var known))
            return known;
        LookSet set;
        if (source.Kind == TileLook.Kind.Area)
        {
            var (graphics, colors) = Area(source.A);
            set = new LookSet(graphics, colors, Moving(source.A), kFirstMoving);
        }
        else
        {
            var (graphics, colors) = Look(source.A, source.B, source.C);
            set = new LookSet(graphics, colors, s_roomMoving[source.C], 0x1b0);
        }
        return s_sets[source] = set;
    }
}
