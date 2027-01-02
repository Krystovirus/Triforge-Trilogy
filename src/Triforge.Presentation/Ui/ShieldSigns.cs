using System;
using System.Linq;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// A picture at random for a shield: a ground of one or two colors, and a sign on it, the same on its left and on its right, one of
/// those drawn here or a little creature never seen before.
/// </summary>
internal static class ShieldSigns
{
    // The left half of a sign and its middle column (left out on a shield of an even width): 1 its color, 2 its second one.
    private static readonly string[][] kSigns =
    {
        new[] { "0110", "1111", "1111", "0111", "0011", "0001" },           // a heart
        new[] { "0111", "1111", "1211", "1211", "0111", "0121" },           // a skull
        new[] { "0111", "1111", "1211", "1111", "1211", "1122", "0111" },   // a smile
        new[] { "1000", "1100", "1111", "1211", "1111", "0112", "0011" },   // a cat
        new[] { "0011", "0011", "1111", "0111", "0110", "0100" },           // a star
        new[] { "0100", "0010", "0111", "1211", "1111", "1010", "0100" },   // a visitor from far away
        new[] { "1001", "1101", "1111", "1212", "1111" },                   // a crown
        new[] { "0011", "0111", "1122", "0111", "0011" },                   // a flower
        new[] { "0011", "0011", "0111", "1111", "0022", "0022" },           // a tree
        new[] { "0011", "0111", "1122", "1122", "0111", "0011" },           // an eye
        new[] { "0011", "0111", "1211", "1211", "1111", "1111", "1010" },   // a ghost
    };

    /// <summary>A picture for that shield (<see cref="LinkGear.Picture"/>).</summary>
    public static ushort[] AtRandom(GearPiece shield)
    {
        const int side = LinkGear.kSide;
        var chance = Random.Shared;
        float Between(float a, float b) => a + (b - a) * chance.NextSingle();
        ushort Color(float hue, float strong, float light) => (ushort)(0x8000 | LinkLookScreen.Of(hue % 1, strong, light));
        var room = LinkGear.Room(shield, chance.Next(2) == 0);
        var at = Enumerable.Range(0, room.Length).Where(i => room[i]).ToArray();
        int left = at.Min(i => i % side), wide = at.Max(i => i % side) + 1 - left, top = at[0] / side, high = at[^1] / side + 1 - top;

        // one of the two dark, the other light: the sign is always seen
        bool darkGround = chance.Next(2) == 0;
        float hue = chance.NextSingle(), other = hue + Between(0.25f, 0.75f);
        ushort Dark(float h) => Color(h, Between(0.6f, 0.95f), Between(0.3f, 0.5f));
        ushort Light(float h) => Color(h, Between(0.15f, 0.75f), Between(0.9f, 1));
        ushort ground = darkGround ? Dark(hue) : Light(hue), second = darkGround ? Dark(hue + Between(0.08f, 0.3f)) : Light(hue + Between(0.08f, 0.3f));
        ushort sign = darkGround ? Light(other) : Dark(other), detail = darkGround ? Dark(other + 0.5f) : Light(other + 0.5f);

        int way = chance.Next(7), odd = wide & 1;
        bool Second(int x, int y) => way switch
        {
            0 => x * 2 >= wide, 1 => x * 2 >= wide != y * 2 >= high, 2 => (y >> 1 & 1) != 0, 3 => (x + y >> 1 & 1) != 0, 4 => y * 2 >= high, _ => false,
        };
        var picture = new ushort[side * side];
        foreach (int i in at)
            picture[i] = Second(i % side - left, i / side - top) ? second : ground;

        var rows = chance.Next(3) != 0 ? kSigns[chance.Next(kSigns.Length)] : Creature(chance, Math.Min(7, high));
        int half = 3 + odd, from = left + (wide - 6 - odd) / 2, down = top + Math.Max(0, (high - rows.Length) / 2);
        for (int y = 0; y < rows.Length; y++)
            for (int x = 0; x < 6 + odd; x++)
            {
                char c = rows[y][x < half ? x : 5 + odd - x];
                int i = (down + y) * side + from + x;
                if (c != '0' && (uint)i < (uint)room.Length && room[i])
                    picture[i] = c == '1' ? sign : detail;
            }
        return picture;
    }

    // A creature: a body a little more often full near its middle, and two eyes.
    private static string[] Creature(Random chance, int high)
    {
        var rows = new string[high];
        for (int y = 0; y < high; y++)
            rows[y] = string.Concat(Enumerable.Range(0, 4).Select(x => y == 2 ? "1211"[x] : chance.Next(10) < 3 + 2 * x ? '1' : '0'));
        return rows;
    }
}
