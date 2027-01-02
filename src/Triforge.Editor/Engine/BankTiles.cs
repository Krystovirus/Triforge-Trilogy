namespace Triforge.Editor.Engine;

/// <summary>
/// The pieces of a bank (a lake's or a cliff's) and how they go together: two may meet where the game's maps put them
/// side by side, or where both edges are the same plain ground or water.
/// </summary>
internal sealed class BankTiles
{
    internal const int Rock = 0, Wet = 1, High = 2, Low = 3, Either = 4, Kinds = 5;
    internal bool Lake { get; private init; }
    /// <summary>The map16 tile of each piece (at most 128). Grass that may lie above or below a cliff is two pieces.</summary>
    internal int[] Tile { get; private init; }
    /// <summary>How much of each of a piece's 16 parts (4 x 4 pixels) is what: [piece][part * Kinds + kind], of the whole tile.</summary>
    internal float[][] Share { get; private init; }
    /// <summary>The pieces that may lie well inside: with water, or with nothing of the ground below the cliff.</summary>
    internal bool[] Inner { get; private init; }
    /// <summary>The pieces that may lie right, below, left and above of each: two words of bits at [(side * Count + piece) * 2].</summary>
    internal ulong[] May { get; private init; }
    /// <summary>The same without the joins known only by their edges, and without those of maps drawn otherwise too.</summary>
    internal ulong[] Meant { get; private init; }
    internal ulong[] Sure { get; private init; }
    /// <summary>Open water or the ground above, and the ground around.</summary>
    internal int Fill { get; private init; }
    internal int Ground { get; private init; }
    internal int Count => Tile.Length;
    internal IEnumerable<int> PiecesOf(int tile) => Enumerable.Range(0, Count).Where(i => Tile[i] == tile);

    internal static BankTiles Of(bool lake, int[] tiles, Func<int, uint[]> plain, Func<int, uint[]> here, HashSet<(int, int, int)> pairs, HashSet<(int, int, int)> meant)
    {
        var tile = new List<int>();
        var kinds = new List<byte[]>();
        foreach (int t in tiles)
        {
            var k = Read(plain(t));
            if (!lake && k.Contains((byte)Either))
            {
                tile.Add(t); kinds.Add(k.Select(v => v == Either ? (byte)High : v).ToArray());
                tile.Add(t); kinds.Add(k.Select(v => v == Either ? (byte)Low : v).ToArray());
            }
            else { tile.Add(t); kinds.Add(k); }
        }
        int n = tile.Count;
        int fill = lake ? tile.IndexOf(NativeTiles.Water[0]) : tile.IndexOf(NativeTiles.Grass), ground = lake ? tile.IndexOf(NativeTiles.Grass) : fill + 1;
        if (fill < 0 || ground < 0 || n < 24 || n > 128 || !lake && (kinds[fill][0] != High || tile[ground] != NativeTiles.Grass)) return null;
        static int At(int side, int i) => side switch { 0 => i * 16 + 15, 1 => 240 + i, 2 => i * 16, _ => i };
        var pictures = tile.Select(here).ToArray();
        string Edge(int p, int side) => string.Join(",", Enumerable.Range(0, 16).Select(i => pictures[p][At(side, i)]));
        uint? Plain(int p, int side)
        {
            uint c = pictures[p][At(side, 0)];
            return Enumerable.Range(1, 15).All(i => pictures[p][At(side, i)] == c) ? c : null;
        }
        int Level(int p, int side)   // the grass along an edge: above, below, or none
        {
            int r = 0;
            for (int i = 0; i < 16; i++) { int k = kinds[p][At(side, i)]; if (k == High) r |= 1; else if (k == Low) r |= 2; }
            return r;
        }
        var edges = new string[n, 4]; var flat = new uint?[n, 4]; var level = new int[n, 4];
        for (int p = 0; p < n; p++) for (int s = 0; s < 4; s++) { edges[p, s] = Edge(p, s); flat[p, s] = Plain(p, s); level[p, s] = Level(p, s); }
        var first = new Dictionary<int, int>();
        for (int p = 0; p < n; p++) first.TryAdd(tile[p], p);
        var seen = new HashSet<(string, string, int)>();
        foreach (var (a, b, side) in pairs) seen.Add((edges[first[a], side], edges[first[b], side + 2], side));
        var may = new ulong[n * 8]; var mean = new ulong[n * 8]; var sure = new ulong[n * 8];
        void Set(ulong[] to, int a, int b, int side)
        {
            to[(side * n + a) * 2 + (b >> 6)] |= 1UL << (b & 63);
            to[((side + 2) * n + b) * 2 + (a >> 6)] |= 1UL << (a & 63);
        }
        for (int a = 0; a < n; a++)
            for (int b = 0; b < n; b++)
                for (int side = 0; side < 2; side++)
                {
                    if (!lake && (level[a, side] | level[b, side + 2]) == 3) continue;
                    var u = flat[a, side]; var v = flat[b, side + 2];
                    bool known = pairs.Contains((tile[a], tile[b], side)) || u != null && u == v;
                    bool likely = known || meant.Contains((tile[a], tile[b], side));
                    if (!likely && (u != null || v != null || !seen.Contains((edges[a, side], edges[b, side + 2], side)))) continue;
                    Set(may, a, b, side);
                    if (likely) Set(mean, a, b, side);
                    if (known) Set(sure, a, b, side);
                }
        return new BankTiles
        {
            Lake = lake, Tile = tile.ToArray(), Fill = fill, Ground = ground, May = may, Meant = mean, Sure = sure,
            Inner = kinds.Select(k => lake ? k.Contains((byte)Wet) : !k.Contains((byte)Low)).ToArray(),
            Share = kinds.Select(k =>
            {
                var r = new float[16 * Kinds];
                for (int i = 0; i < 256; i++) r[((i >> 6) * 4 + (i >> 2 & 3)) * Kinds + k[i]] += 1 / 256f;
                return r;
            }).ToArray(),
        };
    }

    // Grass is above where the light rim of the rock runs along it, else below.
    private static byte[] Read(uint[] px)
    {
        const uint grass = 74 | 156 << 8 | 74 << 16, shade = 49 | 115 << 8 | 49 << 16, rim = 139 | 123 << 8 | 74 << 16;
        var k = new byte[256];
        bool Green(int i) => (px[i] & 0xffffff) is grass or shade;
        for (int i = 0; i < 256; i++) if ((int)(px[i] >> 16 & 255) > (int)(px[i] & 255) + 40) k[i] = Wet;
        var done = new bool[256];
        static IEnumerable<int> Near(int i)
        {
            if ((i & 15) > 0) yield return i - 1;
            if ((i & 15) < 15) yield return i + 1;
            if (i > 15) yield return i - 16;
            if (i < 240) yield return i + 16;
        }
        for (int s = 0; s < 256; s++)
        {
            if (done[s] || !Green(s)) continue;
            var patch = new List<int> { s }; done[s] = true;
            for (int j = 0; j < patch.Count; j++)
                foreach (int i in Near(patch[j])) if (!done[i] && Green(i)) { done[i] = true; patch.Add(i); }
            var around = patch.SelectMany(Near).Where(i => !Green(i) && k[i] != Wet).Distinct().ToArray();
            byte kind = (byte)(around.Length == 0 ? Either : around.Count(i => (px[i] & 0xffffff) == rim) * 2 > around.Length ? High : Low);
            foreach (int i in patch) k[i] = kind;
        }
        return k;
    }
}
