using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda1.Art;

/// <summary>
/// The land outside, painted anew. The cartridge says what is where (a rock, a tree, the water: its own squares, read as the original reads them); how it
/// looks is worked out here: cliffs with their layers and their lip, grass and earth that change from a place to the next, bushes and stones with
/// their light and their shadow. A place is painted once and kept.
/// </summary>
internal sealed partial class LandArt
{
    public const int Wide = World.TileMapWidth, High = World.TileMapHeight;
    private const int Edge = 32, W = Wide + 2 * Edge, H = High + 2 * Edge;

    private enum Kind : byte { Ground, Sand, Wall, Object, Tree, Water, Fall, Wood, Steps, Hole }

    private static readonly Kind[] s_kinds = MakeKinds();

    private static Kind[] MakeKinds()
    {
        var k = new Kind[256];
        void Are(int from, int to, Kind kind) { for (int i = from; i <= to; i++) k[i] = kind; }
        Are(0, 255, Kind.Object);
        k[0x26] = Kind.Ground;
        Are(0x78, 0x83, Kind.Water); Are(0x84, 0x87, Kind.Sand); Are(0x8D, 0x98, Kind.Water); Are(0x88, 0x8C, Kind.Fall);
        Are(0x74, 0x77, Kind.Wood); Are(0x70, 0x73, Kind.Steps);
        Are(0xC4, 0xC7, Kind.Tree); Are(0xCC, 0xDF, Kind.Wall);
        k[0x24] = k[0xF3] = Kind.Hole;
        return k;
    }

    /// <summary>The water's own colour here; its waves and its light are the shaders'.</summary>
    public static readonly uint WaterColour = Hex(0x3888E0);

    /// <summary>A tile of water, no ground in it.</summary>
    public static bool WholeWater(int tile) => tile is 0x88 or 0x8A or 0x8C or 0x8F or 0x90 or 0x93 or 0x95 or 0x96 && s_kinds[tile] == Kind.Water;

    /// <summary>A tile's colour on a small map.</summary>
    public static uint MapColour(int tile, int palette)
    {
        var e = EarthOf(palette);
        return s_kinds[tile] switch
        {
            Kind.Water or Kind.Fall => Hex(0x3068C8), Kind.Wall => e.Grass ? e.Leaves[2] : e.Rock[2], Kind.Tree => e.Leaves[3], Kind.Sand => Hex(0xE0C888), Kind.Wood => s_wood[3],
            _ => e.Base,
        };
    }

    // The earth of a place: its colours. Which one: the colours the original gives it (GetOuterPalette).
    private sealed class Earth
    {
        public uint Base, Tuft, Light, Speck;          // the ground
        public uint Top, TopTuft;                      // the ground on the cliffs
        public uint[] Rock = [];                       // from the outline to the lip
        public uint[] Leaves = [], Stone = [], Wood = [];
        public bool Grass;
    }

    private static readonly Earth s_green = new()
    {
        Grass = true, Base = Hex(0x78C878), Tuft = Hex(0x58A860), Light = Hex(0x90D888), Speck = Hex(0xE8F8E0),
        Top = Hex(0x58A860), TopTuft = Hex(0x408850),
        Rock = [Hex(0x383028), Hex(0x584830), Hex(0x786040), Hex(0x987850), Hex(0xB89860), Hex(0xD8C080)],
        Leaves = [Hex(0x103820), Hex(0x185828), Hex(0x287838), Hex(0x409848), Hex(0x68B858), Hex(0x98D870), Hex(0xC8F0A0)],
    };
    private static readonly Earth s_brown = new()
    {
        Base = Hex(0xD8B878), Tuft = Hex(0xB89458), Light = Hex(0xE8CC90), Speck = Hex(0xA07840),
        Top = Hex(0xB88850), TopTuft = Hex(0x986838),
        Rock = [Hex(0x382018), Hex(0x603020), Hex(0x884828), Hex(0xA86038), Hex(0xC88050), Hex(0xE8B078)],
        Leaves = [Hex(0x102818), Hex(0x204820), Hex(0x386828), Hex(0x588830), Hex(0x80A840), Hex(0xB0C860), Hex(0xD8E090)],
    };
    private static readonly Earth s_grey = new()
    {
        Base = Hex(0xC8C0B0), Tuft = Hex(0xA09890), Light = Hex(0xDCD6C8), Speck = Hex(0x888078),
        Top = Hex(0xA8A098), TopTuft = Hex(0x888078),
        Rock = [Hex(0x282830), Hex(0x484850), Hex(0x686870), Hex(0x888890), Hex(0xB0B0B8), Hex(0xE0E0E0)],
        Leaves = [Hex(0x282020), Hex(0x483830), Hex(0x685848), Hex(0x887860), Hex(0xA89878), Hex(0xC8B898), Hex(0xE0D8C0)],
    };
    private static readonly uint[] s_wood = [Hex(0x382010), Hex(0x583018), Hex(0x784828), Hex(0x986038), Hex(0xB88050), Hex(0xD8A870), Hex(0xF0D0A0)];
    private static readonly uint[] s_water = [Hex(0x1848A0), Hex(0x2058B8), Hex(0x3070D0), Hex(0x4890E8), Hex(0x78B8F8), Hex(0xB8E0FF)];

    private static Earth EarthOf(int palette) => palette switch { 2 => s_green, 3 => s_brown, _ => s_grey };

    // ---- a place

    private readonly Func<int, byte[]?> _tilesOf;      // a place's tiles (null: outside the world)
    private readonly Func<int, int> _paletteOf;
    private readonly byte[] _points;                   // the cartridge's sheet of tiles, points 0 to 3, 16 tiles across
    private readonly int _stride;

    public LandArt(Func<int, byte[]?> tilesOf, Func<int, int> paletteOf, byte[] points, int stride) => (_tilesOf, _paletteOf, _points, _stride) = (tilesOf, paletteOf, points, stride);

    private readonly byte[] _tile = new byte[W * H], _point = new byte[W * H];
    private readonly Kind[] _kind = new Kind[W * H];
    private readonly bool[] _mass = new bool[W * H], _thing = new bool[W * H];
    private readonly byte[] _south = new byte[W * H], _north = new byte[W * H], _west = new byte[W * H], _east = new byte[W * H];

    /// <summary>The place's picture, 256 x 176. <paramref name="own"/>: its tiles as they are now.</summary>
    public uint[] Make(int room, byte[] own)
    {
        int col = room & 15, row = room >> 4, x0 = col * Wide - Edge, y0 = row * High - Edge;
        Read(col, row, own);
        FindMass();
        var picture = new uint[Wide * High];
        for (int y = Edge; y < Edge + High; y++)
            for (int x = Edge; x < Edge + Wide; x++)
                picture[(y - Edge) * Wide + x - Edge] = At(x, y, x0 + x, y0 + y);
        Things(picture, x0, y0);
        return picture;
    }

    private void Read(int col, int row, byte[] own)
    {
        for (int ty = -Edge / 8; ty < (High + Edge) / 8; ty++)
            for (int tx = -Edge / 8; tx < (Wide + Edge) / 8; tx++)
            {
                int c = col + (tx < 0 ? -1 : tx >= World.Columns ? 1 : 0), r = row + (ty < 0 ? -1 : ty >= World.Rows ? 1 : 0);
                var from = c == col && r == row ? own : c is >= 0 and < 16 && r is >= 0 and < 8 ? _tilesOf(r << 4 | c) : null;
                int inX = from == null ? Math.Clamp(tx, 0, World.Columns - 1) : tx & World.Columns - 1, inY = from == null ? Math.Clamp(ty, 0, World.Rows - 1) : (ty + World.Rows) % World.Rows;
                byte tile = (from ?? own)[inY * World.Columns + inX];
                var kind = s_kinds[tile];
                for (int j = 0; j < 8; j++)
                    for (int i = 0; i < 8; i++)
                    {
                        int at = (ty * 8 + j + Edge) * W + tx * 8 + i + Edge;
                        byte p = _points[((tile >> 4) * 8 + j) * _stride + (tile & 15) * 8 + i];
                        (_tile[at], _point[at]) = (tile, p);
                        // (a tile of the water's edge, of a slope: its light points are the ground)
                        _kind[at] = p == 2 && kind is Kind.Water ? Kind.Ground : kind;
                    }
            }
    }

    // The cliffs: every point of their tiles that is not open ground, their light spots closed; then how far each is from the ground, four ways.
    private void FindMass()
    {
        for (int i = 0; i < _mass.Length; i++) _mass[i] = _kind[i] == Kind.Wall && _point[i] != 2;
        var closed = new bool[W * H];
        const int kReach = 5;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int at = y * W + x;
                if (_mass[at] || _kind[at] != Kind.Wall) { closed[at] = _mass[at]; continue; }
                bool Seen(int dx, int dy)
                {
                    for (int n = 1; n <= kReach; n++)
                    {
                        int i = x + dx * n, j = y + dy * n;
                        if ((uint)i >= W || (uint)j >= H) return true;
                        if (_mass[j * W + i]) return true;
                        if (_kind[j * W + i] != Kind.Wall) return false;
                    }
                    return false;
                }
                int ways = (Seen(1, 0) ? 1 : 0) + (Seen(-1, 0) ? 1 : 0) + (Seen(0, 1) ? 1 : 0) + (Seen(0, -1) ? 1 : 0);
                closed[at] = ways >= 3;
            }
        closed.CopyTo(_mass, 0);
        // (a cave's mouth is in the cliff: the cliff goes on around it)
        for (int x = 0; x < W; x++)
        {
            int d = 60;
            for (int y = H - 1; y >= 0; y--) { int at = y * W + x; d = Rock(at) ? Math.Min(d + 1, 60) : 0; _south[at] = (byte)d; }
            d = 60;
            for (int y = 0; y < H; y++) { int at = y * W + x; d = Rock(at) ? Math.Min(d + 1, 60) : 0; _north[at] = (byte)d; }
        }
        for (int y = 0; y < H; y++)
        {
            int d = 60;
            for (int x = 0; x < W; x++) { int at = y * W + x; d = Rock(at) ? Math.Min(d + 1, 60) : 0; _west[at] = (byte)d; }
            d = 60;
            for (int x = W - 1; x >= 0; x--) { int at = y * W + x; d = Rock(at) ? Math.Min(d + 1, 60) : 0; _east[at] = (byte)d; }
        }
    }

    private bool Rock(int at) => _mass[at] || _kind[at] is Kind.Hole;

    // ---- the ground and the cliffs

    // The earth at a point of the world: its place's, the two mixing in patches where two places meet.
    private Earth EarthAt(int wx, int wy)
    {
        float bendX = (Noise(wx / 13f, wy / 13f, 1) - 0.5f) * 34, bendY = (Noise(wx / 13f, wy / 13f, 2) - 0.5f) * 34;
        int c = Math.Clamp((int)MathF.Floor((wx + bendX) / Wide), 0, 15), r = Math.Clamp((int)MathF.Floor((wy + bendY) / High), 0, 7);
        return EarthOf(_paletteOf(r << 4 | c));
    }

    private uint At(int x, int y, int wx, int wy)
    {
        int at = y * W + x;
        var earth = EarthAt(wx, wy);
        switch (_kind[at])
        {
            case Kind.Water when _point[at] != 0:
            case Kind.Water:
                return WaterColour;
            case Kind.Fall:
            {
                float t = Noise(wx / 1.6f, wy / 11f, 5);
                return s_water[Math.Clamp((int)(1 + t * 5), 0, 5)];
            }
            case Kind.Hole:
                return Mouth(at, wx, wy, earth);
        }
        if (_mass[at])
            return Cliff(at, wx, wy, earth);
        uint c = Ground(wx, wy, earth, _kind[at] == Kind.Sand);
        // a cliff's foot, and the shade it throws to its right
        for (int n = 1; n <= 4; n++)
        {
            if (at - n * W >= 0 && _mass[at - n * W]) { c = Dim(c, 0.62f + 0.09f * n); break; }
            if (x - n >= 0 && _mass[at - n]) { c = Dim(c, 0.70f + 0.07f * n); break; }
        }
        return c;
    }

    // A cave's mouth: an arch in the cliff, its stones around it, dark inside and a little light on its floor.
    private uint Mouth(int at, int wx, int wy, Earth e)
    {
        int i = wx & 15, j = wy & 15;
        float dx = (i - 7.5f) / 7.0f, dy = j < 8 ? (j - 8) / 7.2f : 0, d = dx * dx + dy * dy;
        if (d > 1.0f) return d > 1.35f ? e.Rock[2] : (Chance(wx / 3, wy / 3, 71) & 1) == 0 ? e.Rock[4] : e.Rock[5];
        if (d > 0.74f) return e.Rock[0];
        return _south[at] <= 2 ? Rgb(44, 34, 34) : _south[at] <= 4 ? Rgb(26, 20, 24) : Rgb(10, 8, 14);
    }

    private static uint Ground(int wx, int wy, Earth e, bool sand)
    {
        if (sand) e = s_brown;
        // broad patches a little lighter or darker, in two steps as on a console
        float broad = Noise(wx / 37f, wy / 29f, 11) * 0.65f + Noise(wx / 11f, wy / 9f, 12) * 0.35f;
        uint c = broad > 0.63f ? e.Light : e.Base;
        if (sand)
        {
            float wave = MathF.Sin(wy * 0.55f + Noise(wx / 19f, wy / 15f, 14) * 9);
            return wave > 0.82f ? e.Tuft : wave < -0.7f ? e.Light : c;
        }
        // one small thing in some of the cells of 12 points: a tuft of grass, a flower, a stone
        int cx = wx / 12, cy = wy / 10;
        uint h = Chance(cx, cy, 21);
        int px = wx - cx * 12 - 1 - (int)(h >> 8 & 3), py = wy - cy * 10 - 1 - (int)(h >> 12 & 3);
        if (px is < 0 or > 6 || py is < 0 or > 4) return c;
        int kind = (int)(h & 31);
        string[] what = e.Grass ? kind < 13 ? s_tuft : kind == 13 ? s_flower : s_none : kind < 6 ? s_pebble : kind < 11 ? s_dent : s_none;
        char p = py < what.Length && px < what[py].Length ? what[py][px] : '.';
        return p switch { 'd' => e.Tuft, 'l' => e.Light, 's' => e.Speck, 'y' => Hex(0xF8D840), _ => c };
    }

    private static readonly string[] s_none = [];
    private static readonly string[] s_tuft = ["d..d..d", ".d.d.d.", ".dd.dd."];
    private static readonly string[] s_flower = [".s...", "sys..", ".s.d.", "..dd."];
    private static readonly string[] s_pebble = [".ll..", "ldds.", ".ss.."];
    private static readonly string[] s_dent = ["ddd....", "...dd.."];

    private uint Cliff(int at, int wx, int wy, Earth e)
    {
        int s = _south[at], n = _north[at], west = _west[at], east = _east[at];
        int tall = s + n - 1, face = Math.Min(22, Math.Max(12, tall));      // how high the cliff's face stands
        var k = e.Rock;
        float rough = Noise(wx / 3.1f, wy / 9f, 31), wave = Noise(wx / 6f, wy / 23f, 32) * 5;
        int side = Math.Min(west, east);
        if (s <= face)
        {
            // the face, seen from the front: its foot dark, layers of stone that wave, columns where the water ran, the lip in the light
            if (s == 1 || side == 1) return k[0];
            if (s <= 3) return k[1];
            float up = s / (float)face;
            if (s >= face - 1 && n > 3) return k[5];
            if (s >= face - 3 && n > 2) return k[4];
            float column = MathF.Abs(((wx + wave * 1.4f) / 8f) % 1f - 0.5f) * 2;     // 0 in a crack, 1 between two
            float layer = MathF.Sin((s + wave) * 0.95f);
            float tone = 1.2f + up * 1.6f + (column - 0.45f) * 1.7f + layer * 0.45f + (rough - 0.5f) * 1.3f;
            if (column < 0.16f) tone = Math.Min(tone, 1);
            if (n == 1) return k[0];
            return k[Math.Clamp((int)MathF.Round(tone), 1, 4)];
        }
        // the other edges, seen from above: an outline, the light on the lip, then the grass that hangs over it
        int near = Math.Min(n, side);
        if (near == 1) return k[0];
        if (near <= 3) return west <= 3 || n <= 3 ? k[4] : k[2];
        if (near == 4) return west <= 4 || n <= 4 ? k[3] : k[1];
        if (near == 5) return e.TopTuft;
        return Top(wx, wy, e, s - face, near);
    }

    // On the cliffs: grass and the tops of trees where the land is green, bare stone where it is not.
    private static uint Top(int wx, int wy, Earth e, int fromLip, int near)
    {
        if (fromLip <= 1) return e.TopTuft;
        // round tops, a cell of 16 x 14 points each, every second row half a cell further
        uint best = 0; int bestY = int.MinValue;
        int cy0 = (int)MathF.Floor(wy / 11f);
        for (int cy = cy0 - 1; cy <= cy0 + 1; cy++)
        {
            int shift = (cy & 1) * 8, cx = (int)MathF.Floor((wx + shift) / 16f);
            uint h = Chance(cx, cy, 41);
            if ((h & 7) < (e.Grass ? 1 : 4)) continue;
            float mx = cx * 16 - shift + 8 + (h >> 4 & 3) - 1.5f, my = cy * 11 + 6 + (h >> 6 & 3) - 1.5f, size = e.Grass ? 8.4f : 5.2f + (h >> 8 & 3);
            float dx = (wx - mx) / size, dy = (wy - my) / (size * 0.88f), d = dx * dx + dy * dy;
            // (one that would hang over the edge is not there)
            if (d > 1 || my < bestY || near < 6 || fromLip < 3) continue;
            bestY = (int)my;
            var tones = e.Grass ? e.Leaves : e.Rock;
            float light = -dx * 0.55f - dy * 0.75f + (1 - d) * 0.55f + (Noise(wx / 2.2f, wy / 1.9f, 42) - 0.5f) * 1.1f;
            best = d > 0.86f ? tones[0] : tones[Math.Clamp((int)MathF.Round((e.Grass ? 2.3f : 2.0f) + light * 1.9f), 1, e.Grass ? 4 : 4)];
        }
        if (best != 0) return best;
        return Noise(wx / 3f, wy / 3f, 43) > 0.62f ? e.TopTuft : e.Top;
    }

    // ---- what stands on the ground

    // A bush, a stone, a statue, a grave: the original's own shape given a relief and tones, and its shade on the ground.
    private void Things(uint[] picture, int x0, int y0)
    {
        const int S = 20, B = 2;                       // a square and what is around it
        var inside = new bool[S * S];
        for (int sy = 0; sy < High / 16; sy++)
            for (int sx = 0; sx < Wide / 16; sx++)
            {
                int ox = Edge + sx * 16, oy = Edge + sy * 16, first = oy * W + ox;
                // (the original's squares are 16 x 16; the places' first row of them begins at its first line)
                var kind = Kind.Ground;
                for (int q = 0; q < 4; q++)
                {
                    var one = _kind[first + (q & 1) * 8 + (q >> 1) * 8 * W];
                    if (one is Kind.Object or Kind.Tree or Kind.Wood or Kind.Steps) kind = one;
                }
                if (kind == Kind.Ground) continue;
                var earth = EarthAt(x0 + ox + 8, y0 + oy + 8);
                if (kind is Kind.Wood or Kind.Steps) { Flat(picture, sx, sy, first, kind, x0, y0); continue; }
                Array.Clear(inside);
                for (int j = 0; j < 16; j++)
                    for (int i = 0; i < 16; i++)
                        inside[(j + B) * S + i + B] = Shape(ox + i, oy + j);
                Close(inside, S);
                var light = Relief(inside, S, S, kind == Kind.Tree ? 7 : 4);
                var tones = kind == Kind.Tree ? earth.Leaves : earth.Grass ? Ramp(Hex(0x789868)) : Ramp(earth.Rock[3]);
                var other = Ramp(Hex(0x5878C0));
                for (int j = 0; j < 16; j++)
                    for (int i = 0; i < 16; i++)
                    {
                        int at = first + j * W + i, to = (sy * 16 + j) * Wide + sx * 16 + i, a = (j + B) * S + i + B;
                        if (!inside[a])
                        {
                            // its shade, on the right and under it
                            if (inside[a - 1] || inside[a - S] || inside[a - S - 1] || inside[a - 2 * S - 1]) picture[to] = Dim(picture[to], 0.66f);
                            continue;
                        }
                        int p = _point[at], wx = x0 + ox + i, wy = y0 + oy + j;
                        bool rim = !inside[a - 1] || !inside[a + 1] || !inside[a - S] || !inside[a + S];
                        if (kind == Kind.Tree)
                        {
                            float leaf = (Noise(wx / 1.7f, wy / 1.5f, 51) - 0.5f) * 2.6f;
                            picture[to] = rim ? tones[0] : tones[Math.Clamp((int)MathF.Round(2.6f + light[a] * 2.4f + leaf), 1, 6)];
                            continue;
                        }
                        var ramp = p == 3 ? other : tones;
                        float tone = 3 + light[a] * 1.7f + (p == 2 ? 2 : p == 0 ? -2.2f : 0);
                        picture[to] = rim && p != 2 ? tones[0] : ramp[Math.Clamp((int)MathF.Round(tone), 0, 6)];
                    }
            }
    }

    private bool Shape(int x, int y) => _kind[y * W + x] is Kind.Object or Kind.Tree && _point[y * W + x] != 2;

    // The light spots inside a shape are of it.
    private static void Close(bool[] inside, int size)
    {
        var open = new bool[inside.Length];
        var line = new Stack<int>();
        line.Push(0); open[0] = true;
        while (line.Count > 0)
        {
            int at = line.Pop(), x = at % size, y = at / size;
            void Go(int i, int j) { if ((uint)i < (uint)size && (uint)j < (uint)size && !open[j * size + i] && !inside[j * size + i]) { open[j * size + i] = true; line.Push(j * size + i); } }
            Go(x - 1, y); Go(x + 1, y); Go(x, y - 1); Go(x, y + 1);
        }
        for (int i = 0; i < inside.Length; i++) inside[i] = !open[i];
    }

    private void Flat(uint[] picture, int sx, int sy, int first, Kind kind, int x0, int y0)
    {
        for (int j = 0; j < 16; j++)
            for (int i = 0; i < 16; i++)
            {
                int at = first + j * W + i, to = (sy * 16 + j) * Wide + sx * 16 + i, tile = _tile[at], wx = x0 + Edge + sx * 16 + i, wy = y0 + Edge + sy * 16 + j;
                if (_kind[at] != kind) continue;
                float grain = Noise(wx / 7f, wy / 1.3f, 61) * 1.6f;
                if (kind == Kind.Steps)
                {
                    // going down into the dark
                    int step = j / 4, dark = step;
                    bool edge = i is 0 or 15 || j == 0;
                    picture[to] = edge ? Hex(0x282018) : Dim(j % 4 == 0 ? Hex(0xE0D0B0) : j % 4 == 3 ? Hex(0x584838) : Hex(0xA89878), 1f - dark * 0.22f);
                }
                else if (tile >= 0x76)
                {
                    bool gap = i % 8 == 7 || j == 15;
                    picture[to] = gap ? s_wood[0] : s_wood[Math.Clamp((int)(2 + (i % 8 == 0 ? 1.6f : 0) + Noise(wx / 1.2f, wy / 8f, 62) * 1.8f), 1, 5)];
                }
                else
                {
                    bool rail = i is < 2 or > 13;
                    picture[to] = rail ? s_wood[i is 0 or 14 ? 5 : 1] : j % 4 == 3 ? s_wood[0] : s_wood[Math.Clamp((int)(2 + (j % 4 == 0 ? 1.5f : 0) + grain), 1, 5)];
                }
            }
    }
}
