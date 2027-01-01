using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda2.Art;

/// <summary>
/// The ground of a place seen from its side painted anew: rock, earth under its grass, the crowns of trees, sand. Where each is comes from the place's own
/// squares, its colours from the place's own palette; only how dark each point is is kept, so it changes with the palette as the original does.
/// </summary>
internal sealed class SideLand
{
    public enum Kind : byte { Tile, Gone, Rock, Grass, Fringe, Leaves, Trunk, Sand, Earth, Bricks, WaterTop, Water }

    // (the ground goes on past the place's two ends, as far as a wide picture shows)
    private const int Beyond = 256, Across = 1024 + 2 * Beyond, Down = 13 * 16, Squares = 4 * 16 * 13;
    private const byte Empty = 0, Soil = 0x80;                       // a point: nothing, or 1 + its tone (0 to 63); Soil: with the earth's own brown
    public const int Tones = 64;

    private readonly byte[] _points = new byte[Across * Down], _codes = new byte[Squares], _open = new byte[Across * Down];
    private readonly Kind[] _kinds = new Kind[256], _at = new Kind[Across / 16 * 13];
    private int _from = -1, _to;
    private int _bank = -1;
    private readonly uint[][] _ramps = [new uint[Tones], new uint[Tones], new uint[Tones], new uint[Tones], new uint[Tones]];
    private readonly byte[] _colours = new byte[16];

    // ---- which square is what

    private static readonly (int Code, Kind What)[] s_fields =
        [(0x42, Kind.Gone), (0x52, Kind.Rock), (0x53, Kind.Rock), (0x55, Kind.Rock), (0x90, Kind.Grass), (0x84, Kind.Fringe), (0x8C, Kind.Leaves), (0x8D, Kind.Leaves), (0x4B, Kind.Trunk), (0x5B, Kind.Trunk), (0x5C, Kind.Trunk), (0x8F, Kind.Sand), (0x80, Kind.WaterTop), (0x89, Kind.Water), (0x87, Kind.Grass), (0x91, Kind.Grass), (0xC2, Kind.Gone), (0xC3, Kind.Gone), (0xC4, Kind.Gone)],
        s_towns = [(0x92, Kind.WaterTop), (0x53, Kind.Grass), (0x54, Kind.Grass), (0xC4, Kind.Gone), (0xC5, Kind.Gone), (0xC6, Kind.Gone)],
        s_palaces = [(0x4B, Kind.Bricks), (0x85, Kind.Earth), (0x83, Kind.WaterTop), (0x84, Kind.Water), (0xC2, Kind.Gone), (0xC3, Kind.Gone), (0xC4, Kind.Gone)],
        s_great = [(0x49, Kind.Bricks), (0x4C, Kind.Bricks), (0x88, Kind.Earth), (0xC2, Kind.Gone), (0xC3, Kind.Gone), (0xC4, Kind.Gone)];

    /// <summary>The squares of the program's bank a place is of; <paramref name="pictures"/>: the four pictures of each square (Screen.Place.Pictures).</summary>
    /// <param name="west">those of the west's fields: the east's are the same ones, some with another number</param>
    public void Take(int bank, byte[] pictures, byte[] west)
    {
        if (bank == _bank) return;
        _bank = bank;
        Array.Clear(_kinds);
        Array.Clear(_codes);
        _from = -1;
        foreach (var (code, what) in bank switch { 1 or 2 => s_fields, 3 => s_towns, 4 => s_palaces, 5 => s_great, _ => [] })
        {
            if (bank != 2) { _kinds[code] = what; continue; }
            for (int other = code & 0xC0; other < (code & 0xC0) + 64; other++)
                if (pictures.AsSpan(other * 4, 4).SequenceEqual(west.AsSpan(code * 4, 4))) _kinds[other] = what;
        }
    }

    public Kind Of(int code) => _kinds[code];

    // ---- the painting

    /// <summary>The place's squares as they are now: what changed of them is painted.</summary>
    public void Update(Screen.Place place)
    {
        bool other = _from != place.From || _to != place.To;
        int from = Across / 16, to = -1;
        for (int i = 0; i < Squares; i++)
            if (_codes[i] != place.Squares[i])
            {
                _codes[i] = place.Squares[i];
                int x = i / 208 * 256 + i % 16 * 16;
                if (x < place.From || x >= place.To) continue;
                int column = (x - place.From + Beyond) / 16;
                from = Math.Min(from, column == Beyond / 16 ? 0 : column); to = Math.Max(to, x + 16 == place.To ? Across / 16 - 1 : column);
            }
        if (other) (_from, _to, from, to) = (place.From, place.To, 0, Across / 16 - 1);
        if (to < 0) return;
        for (int row = 0; row < 13; row++)
            for (int column = 0; column < Across / 16; column++)
                _at[row * (Across / 16) + column] = _kinds[place.At(column * 16 - Beyond + _from, row)];
        (from, to) = (Math.Max(0, from - 3) * 16, Math.Min(Across / 16, to + 4) * 16);
        Depths(from, to);
        var (left, right) = (from, to);
        Parallel.For(0, Down, y => { for (int x = left; x < right; x++) _points[y * Across + x] = Point(x, y); });
    }

    private Kind At(int x, int y) => _at[(y >> 4) * (Across / 16) + (x >> 4)];
    private static bool Solid(Kind k) => k is Kind.Rock or Kind.Bricks or Kind.Grass or Kind.Leaves or Kind.Sand or Kind.Earth;

    // How far each point of the ground is from the open, in points (to 60): two walks over the picture.
    private void Depths(int from, int to)
    {
        for (int y = 0; y < Down; y++)
            for (int x = from; x < to; x++)
            {
                // (past the place's edges the ground goes on)
                int d = 60;
                if (!Solid(At(x, y))) d = 0;
                else
                {
                    if (y > 0) d = Math.Min(d, _open[(y - 1) * Across + x] + 1);
                    if (x > from) d = Math.Min(d, _open[y * Across + x - 1] + 1);
                }
                _open[y * Across + x] = (byte)d;
            }
        for (int y = Down - 1; y >= 0; y--)
            for (int x = to - 1; x >= from; x--)
            {
                int d = _open[y * Across + x];
                if (y < Down - 1) d = Math.Min(d, _open[(y + 1) * Across + x] + 1);
                if (x < to - 1) d = Math.Min(d, _open[y * Across + x + 1] + 1);
                _open[y * Across + x] = (byte)d;
            }
    }

    private bool Free(int x, int y) => (uint)y < Down && (uint)x < Across && _open[y * Across + x] == 0;

    // How far up to the open, to `most`.
    private int Up(int x, int y, int most)
    {
        for (int n = 1; n <= most; n++) { if (y - n < 0) return most + 1; if (_open[(y - n) * Across + x] == 0) return n; }
        return most + 1;
    }

    private byte Point(int x, int y)
    {
        var kind = At(x, y);
        switch (kind)
        {
            case Kind.Rock: return Rock(x, y);
            case Kind.Grass: return Grass(x, y);
            case Kind.Fringe: return Fringe(x, y);
            case Kind.Leaves: return Leaves(x, y);
            case Kind.Trunk: return Trunk(x, y);
            case Kind.Sand: return Sand(x, y);
            case Kind.Bricks: return Bricks(x, y);
            case Kind.Earth: return Earth(x, y);
            default: return Empty;
        }
    }

    private static byte Tone(float v, bool soil = false) => (byte)((soil ? Soil : 0) | 1 + Math.Clamp((int)(v * (Tones - 1) + 0.5f), 0, Tones - 1));

    // Stones: the nearest of the middles strewn over the ground, one in each cell of w x h, and how near the second is.
    internal static (float Edge, float Dx, float Dy, int Which) Stone(float x, float y, float w, float h, int seed)
    {
        float cx = x / w, cy = y / h;
        int ix = (int)MathF.Floor(cx), iy = (int)MathF.Floor(cy);
        float best = 99, second = 99, bx = 0, by = 0;
        uint which = 0;
        for (int j = -1; j <= 1; j++)
            for (int i = -1; i <= 1; i++)
            {
                uint c = Chance(ix + i, iy + j, seed);
                float dx = cx - (ix + i + 0.15f + (c & 255) / 364f), dy = cy - (iy + j + 0.15f + (c >> 8 & 255) / 364f), d = dx * dx + dy * dy;
                if (d < best) (second, best, bx, by, which) = (best, d, dx, dy, c);
                else if (d < second) second = d;
            }
        return (MathF.Sqrt(second) - MathF.Sqrt(best), bx, by, (int)(which >> 16));
    }

    private static float Deep(int depth, float from, float over, float least) => 1 - Math.Clamp((depth - from) / over, 0, 1) * (1 - least);

    private byte Rock(int x, int y)
    {
        int depth = _open[y * Across + x], up = Up(x, y, 4);
        float rough = Noise(x / 5f, y / 5f, 301);
        // (its outline is uneven, but where Link stands it is as flat as the original's)
        if (up > 4 && depth <= 3 && depth <= rough * 4.4f - 1) return Empty;
        float wx = x + Noise(x / 13f, y / 13f, 302) * 8, wy = y + Noise(x / 11f, y / 11f, 303) * 6;
        var (edge, dx, dy, which) = Stone(wx, wy, 21, 15, 304);
        float v = 0.56f - dx * 0.26f - dy * 0.46f + ((which & 15) - 7) / 90f + (Noise(x / 2.3f, y / 2.3f, 305) - 0.5f) * 0.14f;
        if (edge < 0.10f) v = 0.13f; else if (edge < 0.2f) v -= 0.13f;
        v *= Deep(depth, 6, 44, 0.42f);
        if (up == 1) v = 0.96f - rough * 0.12f;
        else if (up == 2) v = 0.8f;
        else if (up <= 4) v = Math.Max(v, 0.62f);
        else if (depth <= 2) v = Free(x - 1, y) || Free(x - 2, y) ? 0.72f : 0.24f;
        return Tone(v);
    }

    private byte Grass(int x, int y)
    {
        int up = Up(x, y, 24);
        float hang = 6 + Noise(x / 6f, 0.5f, 311) * 6 + (Chance(x >> 1, 7, 312) % 5);
        if (up <= hang)
        {
            float blade = (Chance(x, up >> 2, 313) & 7) / 28f, v = 0.86f - up / hang * 0.52f + blade - 0.1f;
            if (up == 1) v = 0.78f + blade;
            return Tone(up >= hang - 1.5f ? 0.16f : v);
        }
        var (edge, dx, dy, which) = Stone(x + Noise(x / 9f, y / 9f, 314) * 5, y, 15, 11, 315);
        float e = 0.44f + (Noise(x / 7f, y / 4f, 316) - 0.5f) * 0.24f + (Noise(x / 2f, y / 2f, 317) - 0.5f) * 0.12f;
        // some stones in the earth
        if (which % 4 == 0)
        {
            float r = dx * dx + dy * dy * 1.4f;
            if (r < 0.075f) e = 0.74f - dx * 0.5f - dy * 0.8f;
            else if (r < 0.12f) e = 0.18f;
        }
        if (up < hang + 4) e *= 0.62f;
        return Tone(e * Deep(up, 14, 60, 0.7f), true);
    }

    // The low bushes in front of the wood, over the ground: a square high.
    private byte Fringe(int x, int y)
    {
        int inside = y & 15;
        float top = 10 - Noise(x / 11f, 1.5f, 321) * 9 - Noise(x / 4f, 2.5f, 322) * 3 + (Chance(x, 3, 323) % 3);
        if (inside < top) return Empty;
        var (edge, dx, dy, which) = Stone(x, y, 7, 6, 324);
        float v = 0.34f - dx * 0.2f - dy * 0.3f + (which & 7) / 60f;
        if (edge < 0.12f) v -= 0.16f;
        if (inside < top + 1.5f) v += 0.24f;
        return Tone(v * (1.05f - inside / 38f));
    }

    private byte Leaves(int x, int y)
    {
        int depth = _open[y * Across + x], up = Up(x, y, 3);
        var (edge, dx, dy, which) = Stone(x + Noise(x / 8f, y / 8f, 331) * 4, y, 13, 11, 332);
        float r = dx * dx + dy * dy;
        if (depth <= 6 && up > 3 && r > 0.1f + depth * 0.03f + (which & 7) / 90f) return Empty;
        var (small, sx, sy, leaf) = Stone(x + Noise(x / 3f, y / 3f, 334) * 2, y, 4.2f, 3.2f, 333);
        float v = 0.50f - dx * 0.3f - dy * 0.5f - sx * 0.12f - sy * 0.34f + ((leaf & 15) - 7) / 38f;
        if (small < 0.2f) v -= 0.16f;
        if (edge < 0.08f) v -= 0.1f;
        v *= Deep(depth, 10, 46, 0.4f);
        if (up <= 2) v += 0.2f;
        return Tone(v);
    }

    private byte Trunk(int x, int y)
    {
        // (it widens where it goes into the ground, and into its crown)
        int foot = y + 16 < Down && At(x, y + 16) is Kind.Trunk ? 0 : Math.Max(0, (y & 15) - 9), head = y >= 16 && At(x, y - 16) == Kind.Leaves ? Math.Max(0, 5 - (y & 15)) : 0;
        float across = ((x & 15) - 7.5f) / (5.6f + Math.Max(foot, head) * 0.4f);
        if (MathF.Abs(across) > 1) return Empty;
        float bark = Noise((x + Noise(x / 5f, y / 9f, 336) * 4) / 1.6f, y / 11f, 335), v = 0.56f - across * 0.3f + (bark - 0.5f) * 0.5f;
        if (bark < 0.3f) v -= 0.12f;
        if (MathF.Abs(across) > 0.84f) v = 0.14f;
        return Tone(v, true);
    }

    private byte Sand(int x, int y)
    {
        int up = Up(x, y, 60);
        float wave = MathF.Sin(x / 17f + Noise(x / 40f, y / 9f, 341) * 9 + y / 3.1f) * 0.5f + 0.5f, v = 0.60f + (wave - 0.5f) * 0.16f + (Noise(x / 1.7f, y / 1.7f, 342) - 0.5f) * 0.1f;
        if (Chance(x, y, 343) % 90 == 0) v += 0.2f;
        v *= Deep(up, 8, 56, 0.66f);
        if (up <= 2) v = 0.94f; else if (up == 3) v = 0.8f;
        return Tone(v);
    }

    private byte Earth(int x, int y)
    {
        int up = Up(x, y, 40);
        float wx = x + Noise(x / 10f, y / 10f, 351) * 7;
        var (edge, dx, dy, which) = Stone(wx, y, 18, 9, 352);
        float v = 0.5f - dx * 0.16f - dy * 0.34f + ((which & 15) - 7) / 80f + (Noise(x / 2f, y / 2f, 353) - 0.5f) * 0.12f;
        if (edge < 0.1f) v = 0.18f;
        v *= Deep(up, 8, 34, 0.55f);
        if (up == 1) v = 0.92f; else if (up == 2) v = 0.76f; else if (up == 3) v = 0.3f;
        return Tone(v);
    }

    private byte Bricks(int x, int y)
    {
        int depth = _open[y * Across + x], up = Up(x, y, 2), row = y >> 3, on = x + (row & 1) * 8, brick = on >> 4, inX = on & 15, inY = y & 7;
        uint which = Chance(brick, row, 371);
        float v = 0.62f + ((int)(which & 15) - 7) / 60f - (inY - 3) * 0.022f + (Noise(x / 2.4f, y / 2.4f, 372) - 0.5f) * 0.16f + (Noise(x / 26f, y / 19f, 373) - 0.5f) * 0.18f;
        if (inY == 7 || inX == 15) v = 0.16f;
        else if (inY == 0 || inX == 0) v += 0.15f;
        else if (inY == 6 || inX == 14) v -= 0.14f;
        // here and there a crack, a corner gone
        if (which % 9 == 0 && inX + inY < 4) v = 0.2f;
        if (which % 7 == 1 && Math.Abs(inX - 7 - (int)(Chance(inY, brick, 374) % 3)) < 1 && inY < 6) v -= 0.3f;
        v *= Deep(depth, 10, 50, 0.6f);
        if (up == 1) v = 0.96f; else if (depth == 1) v = Free(x - 1, y) ? 0.8f : 0.2f;
        return Tone(v);
    }

    // ---- the colours

    /// <summary>The place's sixteen colours of now: the console's numbers.</summary>
    public void Colours(ReadOnlySpan<byte> colours)
    {
        if (_ramps[4][1] != 0 && colours[..16].SequenceEqual(_colours)) return;
        colours[..16].CopyTo(_colours);
        for (int group = 0; group < 4; group++)
        {
            var three = new[] { Tame(Shown(colours[group * 4 + 1])), Tame(Shown(colours[group * 4 + 2])), Tame(Shown(colours[group * 4 + 3])) };
            Array.Sort(three, (a, b) => Light(a).CompareTo(Light(b)));
            if (Light(three[0]) < 26) three[0] = Mix(three[0], three[1], 0.4f);
            Fill(_ramps[group], Mix(0xFF000000, three[0], 0.3f), three[0], three[1], three[2]);
        }
        Fill(_ramps[4], Hex(0x1C1010), Hex(0x4C3020), Hex(0x84583A), Hex(0xC09468));
    }

    private static uint Shown(int colour) => ClassicColours.Swapped[colour];
    private static int Light(uint c) => (int)(c & 255) * 3 + (int)(c >> 8 & 255) * 6 + (int)(c >> 16 & 255) >> 3;

    // The console's colours are very bright ones: a little nearer to those of paint.
    private static uint Tame(uint c)
    {
        int light = Light(c);
        return Mix(Mix(c, 0xFF000000 | (uint)(light << 16 | light << 8 | light), 0.24f), 0xFF283038, 0.08f);
    }

    private static void Fill(uint[] ramp, uint a, uint b, uint c, uint d)
    {
        for (int i = 0; i < Tones; i++)
        {
            // (a few steps, as a painter has them, not a smooth fade)
            float t = MathF.Round(i / (Tones - 1f) * 13) / 13 * 3;
            ramp[i] = t < 1 ? Mix(a, b, t) : t < 2 ? Mix(b, c, t - 1) : Mix(c, d, t - 2);
        }
    }

    /// <summary>The colour of a point of the place (0: nothing there); y from the first of its thirteen rows.</summary>
    public uint ColourAt(int x, int y, int code)
    {
        byte p = _points[y * Across + Math.Clamp(x - _from + Beyond, 0, Across - 1)];
        return p == Empty ? 0 : _ramps[p >= Soil ? 4 : code >> 6][(p & 0x7F) - 1];
    }

    /// <summary>A tone (0 to 63) of one of the place's four groups of colours now; group 4: the earth's.</summary>
    public uint ToneOf(int group, int tone) => _ramps[group][tone];

    /// <summary>The water, or what burns in the palaces' depths: it moves.</summary>
    public uint WaterAt(int x, int y, int code, bool top, uint frame, out bool burns)
    {
        var ramp = _ramps[code >> 6];
        uint tone = ramp[40];
        burns = (tone & 255) > 110 && (tone & 255) > (tone >> 16 & 255) * 3 / 2;
        float t = frame / (burns ? 70f : 34f), inside = y & 15;
        float surface = top ? 3 + MathF.Sin(x / 11f + t) * 1.4f + MathF.Sin(x / 5f - t * 1.7f) * 0.8f : -99;
        if (top && inside < surface) return 0;
        float v = (burns ? 0.5f : 0.62f) + (Noise(x / 12f + t * 0.5f, y / 4f - t * 0.15f, 361) - 0.5f) * 0.5f + (Noise(x / 5f - t * 0.6f, y / 2.5f, 362) - 0.5f) * 0.22f;
        if (top && inside < surface + 1.4f) v = 0.97f;
        else if (top && inside < surface + 3) v += 0.18f;
        else if (!top) v -= 0.12f + inside / 90f;
        return ramp[Math.Clamp((int)(v * (Tones - 1)), 0, Tones - 1)];
    }
}
