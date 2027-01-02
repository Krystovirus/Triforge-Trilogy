using Triforge.Api;
using Triforge.ZeldaGame;

namespace Triforge.Editor.Engine;

/// <summary>
/// The game's own paths, lakes and cliffs: which of its map16 tiles they are made of, which of them a look can draw, and
/// which ones the game's maps put side by side. Only the tiles' numbers are written here; their pictures and their
/// neighbours are read from the game data that is loaded.
/// </summary>
internal static class NativeTiles
{
    /// <summary>The path: its nine pieces (three rows), the four inner corners, the one with pebbles.</summary>
    public static readonly int[] Path = { 158, 159, 380, 169, 198, 377, 173, 165, 172, 163, 511, 452, 164, 171 };
    /// <summary>Open water, and the two with a wave.</summary>
    public static readonly int[] Water = { 717, 726, 740 };
    public const int Grass = 52;

    private static readonly int[] s_lake =
    {
        52, 196, 200, 201, 202, 207, 211, 220, 230, 284, 285, 286, 292, 293, 294, 295, 301, 305, 313, 319, 320, 321, 331, 335,
        336, 337, 339, 342, 347, 348, 352, 353, 355, 360, 361, 364, 365, 366, 373, 374, 376, 383, 486, 487, 489, 490, 491, 493,
        494, 498, 505, 513, 541, 543, 544, 562, 563, 564, 565, 566, 567, 570, 596, 627, 629, 630, 656, 683, 684, 685, 687, 709,
        717, 718, 719, 720, 721, 724, 725, 732, 759, 760, 767, 768, 772, 804, 805, 806, 807, 808, 915, 920, 921, 922, 924, 928,
        933, 934, 1312, 1334, 1528, 1648, 1716, 1719, 1760, 1819, 1871, 1919, 1921, 2405, 2411, 2414, 2416, 2421, 2824, 2825, 2826,
    };
    private static readonly int[] s_cliff =
    {
        52, 196, 200, 201, 202, 204, 206, 207, 211, 212, 213, 219, 220, 227, 230, 301, 305, 319, 320, 336, 337, 339, 342, 347,
        348, 349, 350, 351, 352, 353, 354, 355, 359, 360, 361, 362, 364, 365, 366, 370, 371, 372, 373, 374, 376, 383, 390, 486,
        487, 489, 490, 491, 493, 494, 498, 505, 506, 513, 541, 543, 544, 562, 563, 564, 565, 566, 567, 570, 719, 934, 1312, 1334,
        1528, 1648, 1716, 1719, 1760, 1819, 1919, 1921, 2405, 2411, 2414, 2416, 2421, 2826,
    };
    private static readonly int[] s_all = Path.Concat(Water).Concat(s_lake).Concat(s_cliff).Distinct().ToArray();

    /// <summary>A piece of a lake or cliff (grass is under it, not of it).</summary>
    internal static bool OfBank(int tile) => tile != Grass && (Array.IndexOf(s_lake, tile) >= 0 || Array.IndexOf(s_cliff, tile) >= 0);

    // The game's maps (a large area whole), and the maps that place each of the tiles above, one for each look.
    private static byte[] s_of;
    private static readonly List<(int Area, int Look, int[,] Map)> s_maps = new();
    private static readonly Dictionary<int, List<int>> s_places = new();
    private static readonly Dictionary<(int Look, int Tile, int Other), bool> s_alike = new();
    private static readonly Dictionary<(int Look, bool Lake), BankTiles> s_banks = new();

    private static int LookOf(int area) => Game.World.Overworld.GameAreaLook((AreaId)area);

    // (on the engine's thread)
    private static void Read()
    {
        var data = Assets.GetAssetPtr(Assets.kMap32ToMap16_0_idx);
        if (ReferenceEquals(data, s_of)) return;
        s_of = data;
        s_maps.Clear(); s_places.Clear(); s_alike.Clear(); s_banks.Clear();
        var wanted = s_all.ToHashSet();
        var covered = new HashSet<int>();
        for (int a = 0; a < 0x80; a++)
        {
            if (covered.Contains(a)) continue;
            if (MapCatalog.IsLarge(a)) covered.UnionWith(new[] { a + 1, a + 8, a + 9 });
            var map = GameEngine.AreaMap(a);
            s_maps.Add((a, LookOf(a), map));
            foreach (int t in map.Cast<int>().Where(wanted.Contains).Distinct())
            {
                if (!s_places.TryGetValue(t, out var l)) s_places[t] = l = new();
                if (!l.Any(b => LookOf(b) == LookOf(a) && (b & 0x40) == (a & 0x40))) l.Add(a);
            }
        }
    }

    // Two maps draw a tile with the same picture (its colours are the map's own).
    private static bool Alike(int area, int other, int tile)
    {
        var key = (LookOf(area), tile, LookOf(other));
        if (key.Item1 == key.Item3) return true;
        if (s_alike.TryGetValue(key, out bool known)) return known;
        return s_alike[key] = Enumerable.Range(0, 4).All(q => Game.Graphics.IsSamePicture((AreaId)area, (AreaId)other, tile, q));
    }

    // A map of the same world that draws the tile like this one places it: it is that tile here too.
    private static bool Draws(int area, int tile) =>
        s_places.TryGetValue(tile, out var l) && l.Any(b => (b & 0x40) == (area & 0x40) && Alike(area, b, tile));

    /// <summary>The tiles above that no map of this look places, though its graphics draw them as the maps that do.</summary>
    internal static Dictionary<int, uint[]> Lend(int area, ICollection<int> have)
    {
        var r = new Dictionary<int, uint[]>();
        if (area >= 0x80) return r;
        Read();
        foreach (int t in s_all)
            if (!have.Contains(t) && Draws(area, t)) r[t] = Game.Graphics.TilePixels((AreaId)area, t, false);
        return r;
    }

    /// <summary>The pieces of a lake's or a cliff's bank in this look, or null where the look has no such thing.</summary>
    internal static BankTiles Bank(int area, bool lake)
    {
        if (area >= 0x80) return null;
        Read();
        var key = (LookOf(area), lake);
        if (s_banks.TryGetValue(key, out var known)) return known;
        var tiles = (lake ? s_lake : s_cliff).Where(t => Draws(area, t)).ToArray();
        uint[] Picture(int of, int t) => Game.Graphics.TilePixels((AreaId)of, t, false);
        // Every pair of them that stands side by side on a map which draws both like this one.
        var wanted = tiles.ToHashSet();
        var pairs = new HashSet<(int, int, int)>(); var meant = new HashSet<(int, int, int)>();
        foreach (var (other, _, map) in s_maps)
        {
            bool same = (other & 0x40) == (area & 0x40);
            int h = map.GetLength(0), w = map.GetLength(1);
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    int t = map[y, x];
                    if (!wanted.Contains(t)) continue;
                    for (int side = 0; side < 2; side++)
                    {
                        int v = y + side, u = x + 1 - side;
                        if (v >= h || u >= w || !wanted.Contains(map[v, u])) continue;
                        // (the other world draws them in other colours and rocks: the two are meant for each other all the same)
                        (same && Alike(area, other, t) && Alike(area, other, map[v, u]) ? pairs : meant).Add((t, map[v, u], side));
                    }
                }
        }
        // What is grass, rock and water in a tile is read where the game's colours tell them apart: around Link's house.
        return s_banks[key] = BankTiles.Of(lake, tiles, t => Picture(0x2c, t), t => Picture(area, t), pairs, meant);
    }
}
