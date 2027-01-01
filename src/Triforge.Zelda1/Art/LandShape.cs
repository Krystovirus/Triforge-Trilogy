using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda1.Art;

// The land outside in three dimensions (the Diorama): the same squares of the cartridge, each given the form of what it is. A cliff rises where the map
// has one and comes down gently behind, so that nobody is ever hidden by it; trees, stones and gates stand on the ground; the water lies lower.
internal sealed partial class LandArt
{
    public const float WaterLevel = -2.6f;
    private const float Bed = -9;

    private static readonly Earth s_cave = new()
    {
        Base = Hex(0x6E5A48), Tuft = Hex(0x54443A), Light = Hex(0x84705A), Speck = Hex(0x948070), Top = Hex(0x5A4438), TopTuft = Hex(0x46342C),
        Rock = [Hex(0x281C18), Hex(0x402C24), Hex(0x604234), Hex(0x7C5844), Hex(0x9A7258), Hex(0xB89070)], Leaves = s_brown.Leaves,
    };

    private Earth LandAt(int wx, int wy) => Cave ? s_cave : EarthAt(wx, wy);

    /// <summary>Under the earth: stone walls around a floor of dark earth.</summary>
    public bool Cave { get; init; }

    /// <summary>Past the world's end: nobody comes there, it is made with less.</summary>
    public bool Afar { get; init; }

    private float[] _high = [];           // how high the land is at a point

    /// <summary>The place's shape. <paramref name="own"/>: its tiles as they are now; <paramref name="cave"/>: under the earth, its stone walls and its dark floor.</summary>
    public ClassicPlace MakeShape(int room, byte[] own, int col, int row)
    {
        int x0 = col * Wide - Edge, y0 = row * High - Edge;
        Read(Math.Clamp(col, 0, 15), Math.Clamp(row, 0, 7), own);
        if (Cave) for (int i = 0; i < _kind.Length; i++) if (_kind[i] is Kind.Hole) _kind[i] = Kind.Ground;
        FindMass();
        FindHigh(x0, y0);
        var things = new Shaper();
        var water = new Shaper();
        var shade = new float[Wide * High];
        Array.Fill(shade, 1f);
        Stand(things, shade, x0, y0);
        var picture = new uint[Wide * High];
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                int at = (y + Edge) * W + x + Edge;
                float sky = SkyAt(x + Edge, y + Edge) * shade[y * Wide + x];
                picture[y * Wide + x] = Dim(FloorAt(at, x0 + x + Edge, y0 + y + Edge), sky);
            }
        picture = Softer(picture);
        Land(things, x0, y0);
        Surface(water);
        return things.Made(picture, Wide, High, col * Wide, row * High, water);
    }

    // Where one earth meets another, no stairs.
    private static uint[] Softer(uint[] of)
    {
        var made = new uint[of.Length];
        for (int y = 0; y < High; y++)
            for (int x = 0; x < Wide; x++)
            {
                uint up = of[Math.Max(y - 1, 0) * Wide + x], down = of[Math.Min(y + 1, High - 1) * Wide + x], left = of[y * Wide + Math.Max(x - 1, 0)], right = of[y * Wide + Math.Min(x + 1, Wide - 1)];
                made[y * Wide + x] = Mix(Mix(Mix(up, down, 0.5f), Mix(left, right, 0.5f), 0.5f), of[y * Wide + x], 0.34f);
            }
        return made;
    }

    // ---- how high

    private static void Blur(float[] v, int radius, bool across, bool down)
    {
        var line = new float[Math.Max(W, H)];
        void Go(int start, int step, int count)
        {
            float sum = 0;
            for (int i = -radius; i <= radius; i++) sum += v[start + Math.Clamp(i, 0, count - 1) * step];
            for (int i = 0; i < count; i++)
            {
                line[i] = sum / (2 * radius + 1);
                sum += v[start + Math.Min(i + radius + 1, count - 1) * step] - v[start + Math.Max(i - radius, 0) * step];
            }
            for (int i = 0; i < count; i++) v[start + i * step] = line[i];
        }
        if (across) for (int y = 0; y < H; y++) Go(y * W, 1, W);
        if (down) for (int x = 0; x < W; x++) Go(x, W, H);
    }

    private static float Soft(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

    // A cave's mouth is an opening in a cliff where there is one beside it or above.
    private bool InCliff(int at) => _mass[at] || _kind[at] is Kind.Fall || _kind[at] == Kind.Hole && at / W % 16 < 9 && CliffBy(at);   // (the cliff stands back a little behind it)

    private bool CliffBy(int at)
    {
        int cx = at % W / 16 * 16, cy = at / W / 16 * 16;
        bool Is(int x, int y) => (uint)x < W && (uint)y < H && _mass[y * W + x];
        return Is(cx - 2, cy + 4) || Is(cx + 17, cy + 4) || Is(cx + 8, cy - 3);
    }

    private void FindHigh(int x0, int y0)
    {
        var mass = new float[W * H];
        var limit = new float[W * H];
        var pool = new float[W * H];
        var north = new int[W * H];
        for (int i = 0; i < mass.Length; i++)
        {
            bool rock = InCliff(i);
            mass[i] = rock ? 1 : 0;
            north[i] = rock ? i < W ? 40 : Math.Min(north[i - W] + 1, 40) : 0;
            // its back comes down as gently as the eye looks: the ground behind it is always seen
            limit[i] = 6 + north[i] * 0.92f;
            pool[i] = _kind[i] == Kind.Water ? 1 : 0;
        }
        Blur(mass, 2, true, true); Blur(mass, 1, true, true);
        Blur(limit, 3, true, false); Blur(limit, 2, true, true);
        Blur(pool, 2, true, true); Blur(pool, 2, true, true);
        _high = new float[W * H];
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                int at = y * W + x, wx = x0 + x, wy = y0 + y;
                // (its foot goes in and out, as round stones stand in a row)
                float ragged = (Noise(wx / 7f, wy / 7f, 201) - 0.5f) * 0.44f + (Noise(wx / 3f, wy / 3f, 204) - 0.5f) * 0.10f, h = 0;
                float up = Soft(0.30f, 0.72f, mass[at] + (mass[at] is > 0.02f and < 0.98f ? ragged : 0));
                if (up > 0)
                {
                    float top = 25 + (Noise(wx / 46f, wy / 40f, 202) - 0.5f) * 13 + (Noise(wx / 9f, wy / 9f, 203) - 0.5f) * 2.4f;
                    h = up * Math.Min(top, limit[at]);
                }
                else if (pool[at] > 0.01f)
                    h = Bed * Soft(0.28f, 0.85f, pool[at]);
                _high[at] = h;
            }
        _about = (float[])_high.Clone();
        for (int i = 0; i < 3; i++) Blur(_about, 3, true, true);
    }

    private float[] _about = [];          // how high it is around a point

    private float HighAt(int x, int y) => _high[Math.Clamp(y, 0, H - 1) * W + Math.Clamp(x, 0, W - 1)];

    // How much of the sky the ground sees there: less at the foot of what stands beside it.
    private float SkyAt(int x, int y)
    {
        float over = Math.Max(0, _about[Math.Clamp(y, 0, H - 1) * W + Math.Clamp(x, 0, W - 1)] - HighAt(x, y)) / 13;
        return 1 - 0.66f * over / (over + 0.55f);
    }

    private static readonly (int, int)[] s_ways = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (-1, 1), (1, -1), (-1, -1)];

    // The colour of the land seen from above, without what stands on it.
    private uint FloorAt(int at, int wx, int wy)
    {
        var earth = LandAt(wx, wy);
        if (_high[at] < -1.2f) return Mix(Hex(0xB8A878), Hex(0x386878), Soft(-2, -8, _high[at]));
        if (InCliff(at) || _high[at] > 2.5f)
        {
            float n = Noise(wx / 7f, wy / 7f, 211) * 0.6f + Noise(wx / 2.3f, wy / 2.3f, 212) * 0.4f;
            return Mix(earth.TopTuft, earth.Top, Soft(0.25f, 0.75f, n));
        }
        bool sand = _kind[at] == Kind.Sand;
        if (sand) earth = s_brown;
        float broad = Noise(wx / 37f, wy / 29f, 11) * 0.65f + Noise(wx / 11f, wy / 9f, 12) * 0.35f, fine = Noise(wx / 2.1f, wy / 2.1f, 213);
        uint c = Mix(earth.Base, earth.Light, Soft(0.45f, 0.8f, broad));
        c = Mix(c, earth.Tuft, Soft(0.52f, 0.1f, broad) * 0.55f + (fine - 0.5f) * 0.35f);
        if (sand)
        {
            float wave = MathF.Sin(wy * 0.55f + Noise(wx / 19f, wy / 15f, 14) * 9);
            c = Mix(c, wave > 0 ? earth.Tuft : earth.Light, MathF.Abs(wave) * 0.5f);
        }
        return c;
    }

    // ---- the land itself

    private void Land(Shaper to, int x0, int y0)
    {
        for (int cy = 0; cy < High; cy += 16)
            for (int cx = 0; cx < Wide; cx += 16)
            {
                if (IsPit(cx, cy)) { Pit(to, cx, cy); continue; }
                bool level = true;
                float first = _high[(cy + Edge) * W + cx + Edge];
                for (int y = 0; y <= 16 && level; y += 2)
                    for (int x = 0; x <= 16 && level; x += 2)
                        level = MathF.Abs(HighAt(cx + Edge + x, cy + Edge + y) - first) < 0.01f;
                int step = level ? 16 : 2, n = 16 / step;
                var at = new int[(n + 1) * (n + 1)];
                for (int j = 0; j <= n; j++)
                    for (int i = 0; i <= n; i++)
                    {
                        int px = cx + i * step, py = cy + j * step, mx = px + Edge, my = py + Edge, wx = x0 + mx, wy = y0 + my;
                        float h = HighAt(mx, my), dx = HighAt(mx - 2, my) - HighAt(mx + 2, my), dz = HighAt(mx, my - 2) - HighAt(mx, my + 2);
                        if (level) dx = dz = 0;
                        var earth = LandAt(wx, wy);
                        bool sand = _kind[my * W + mx] == Kind.Sand;
                        var matter = earth.Grass && !sand && h > -0.6f ? Matter.Grass : Matter.Earth;
                        float tone = Noise(wx / 17f, wy / 17f, 221);
                        uint stone = Mix(earth.Rock[3], earth.Rock[4], tone);
                        if (!level)   // (where two lands meet, their stones mix over a stretch)
                            for (int q = 0; q < 4; q++)
                            {
                                var by = LandAt(wx + s_ways[q].Item1 * 15, wy + s_ways[q].Item2 * 15);
                                if (by != earth) stone = Mix(stone, Mix(by.Rock[3], by.Rock[4], tone), 0.3f);
                            }
                        at[j * (n + 1) + i] = to.Add(px, h, py, dx, 4, dz, px, py, stone, matter, SkyAt(mx, my));
                    }
                for (int j = 0; j < n; j++)
                    for (int i = 0; i < n; i++)
                    {
                        int a = j * (n + 1) + i;
                        // (the square is cut the way that bends least: an edge stays one)
                        float one = MathF.Abs(to.Corners[at[a]].Y - to.Corners[at[a + n + 2]].Y), other = MathF.Abs(to.Corners[at[a + 1]].Y - to.Corners[at[a + n + 1]].Y);
                        if (one < other) { to.Triangle(at[a], at[a + 1], at[a + n + 2]); to.Triangle(at[a], at[a + n + 2], at[a + n + 1]); }
                        else to.Square(at[a], at[a + 1], at[a + n + 1], at[a + n + 2]);
                    }
            }
    }

    private bool IsPit(int cx, int cy)
    {
        int at = (cy + Edge) * W + cx + Edge;
        return _kind[at] == Kind.Steps;
    }

    // Stairs that go down into the earth, from the left to the right.
    private void Pit(Shaper to, int x, int y)
    {
        const int steps = 5;
        var stone = s_grey.Rock;
        for (int i = 0; i < steps; i++)
        {
            float w = 14f / steps, px = x + 1 + i * w, h = -1.5f - i * 2.4f;
            uint c = Dim(stone[4], 1 - i * 0.17f);
            to.Flat(px, h, y + 1, (w, 0, 0), (0, 0, 14), (px, y + 1, w, 14), c, Matter.Plain, 0.9f - i * 0.16f);
            to.Flat(px, h + 2.4f, y + 1, (0, 0, 14), (0, -2.4f, 0), (px, y + 1, 1, 1), Dim(c, 0.7f), Matter.Plain, 0.8f - i * 0.16f);
        }
        to.Flat(x + 1, 0, y + 1, (14, 0, 0), (0, -14, 0), (x, y, 1, 1), stone[2], Matter.Plain, 0.8f, 0.05f);
        to.Flat(x + 15, 0, y + 1, (0, 0, 14), (0, -14, 0), (x, y, 1, 1), stone[2], Matter.Plain, 0.6f, 0.05f);
        // its stone rim
        uint rim = stone[4];
        to.Block(x - 0.5f, -0.4f, y - 0.5f, 17, 1.6f, 2, rim, Matter.Plain, 0.5f);
        to.Block(x - 0.5f, -0.4f, y + 14.5f, 17, 1.6f, 2, rim, Matter.Plain, 0.5f);
        to.Block(x - 0.5f, -0.4f, y + 1, 2, 1.6f, 14, rim, Matter.Plain, 0.5f);
        to.Block(x + 14.5f, -0.4f, y + 1, 2, 1.6f, 14, rim, Matter.Plain, 0.5f);
    }

    private void Surface(Shaper water)
    {
        for (int cy = 0; cy < High; cy += 8)
            for (int cx = 0; cx < Wide; cx += 8)
            {
                float low = 0;
                for (int y = 0; y <= 8; y += 2) for (int x = 0; x <= 8; x += 2) low = Math.Min(low, HighAt(cx + Edge + x, cy + Edge + y));
                if (low > WaterLevel) continue;
                int P(int x, int y)
                {
                    float deep = WaterLevel - HighAt(x + Edge, y + Edge);
                    return water.Add(x, WaterLevel, y, 0, 1, 0, x, y, 0xFFFFFFFF, Matter.Picture, 0.5f + deep / 16);
                }
                for (int y = 0; y < 8; y += 4)
                    for (int x = 0; x < 8; x += 4)
                        water.Square(P(cx + x, cy + y), P(cx + x + 4, cy + y), P(cx + x, cy + y + 4), P(cx + x + 4, cy + y + 4));
            }
    }

    // ---- what stands on it

    private enum Thing : byte { None, Tree, Stone, Grave, Statue, Gate, Planks, Ladder, Mouth }

    private Thing ThingAt(int cx, int cy)
    {
        if (cx < 0 || cy < 0 || cx + 16 > W || cy + 16 > H) return Thing.None;
        for (int q = 0; q < 4; q++)
        {
            int at = (cy + (q >> 1) * 8) * W + cx + (q & 1) * 8, tile = _tile[at];
            switch (_kind[at])
            {
                case Kind.Tree: return Thing.Tree;
                case Kind.Wood: return tile >= 0x76 ? Thing.Planks : Thing.Ladder;
                case Kind.Hole: return CliffBy(at) ? Thing.Mouth : GateBy(cx, cy) ? Thing.Gate : Thing.None;
                case Kind.Object: return tile switch { >= 0xC8 and <= 0xCB => Thing.Stone, >= 0xBC and <= 0xBF => Thing.Grave, >= 0xC0 and <= 0xC3 => Thing.Statue, >= 0x99 and <= 0xBB or >= 0xE0 and <= 0xE3 => Thing.Gate, _ => Thing.None };
            }
        }
        return Thing.None;
    }

    // (a hole under a gate's face, or beside its pillars)
    private bool GateBy(int cx, int cy)
    {
        bool Is(int x, int y) => (uint)x < W && (uint)y < H && _kind[y * W + x] == Kind.Object && _tile[y * W + x] is >= 0x99 and <= 0xBB or >= 0xE0 and <= 0xE3;
        return Is(cx + 4, cy - 4) || Is(cx - 4, cy + 4) || Is(cx + 20, cy + 4);
    }

    private void Stand(Shaper to, float[] shade, int x0, int y0)
    {
        var done = new bool[Wide / 16 * (High / 16)];
        for (int sy = 0; sy < High / 16; sy++)
            for (int sx = 0; sx < Wide / 16; sx++)
            {
                if (done[sy * 16 + sx]) continue;
                int cx = sx * 16 + Edge, cy = sy * 16 + Edge, wx = x0 + cx, wy = y0 + cy, seed = (int)(Chance(wx >> 4, wy >> 4, 231) & 0xFFFF);
                var earth = LandAt(wx + 8, wy + 8);
                switch (ThingAt(cx, cy))
                {
                    case Thing.Tree: Tree(to, sx * 16 + 8, 0, sy * 16 + 9, 1, earth, seed); Under(shade, sx * 16 + 8, sy * 16 + 11, 10, 0.5f); break;
                    case Thing.Stone: Boulder(to, shade, sx * 16 + 8, sy * 16 + 9, earth, seed); break;
                    case Thing.Grave: Solid(to, shade, sx, sy, 1, 1, Ramp(Hex(0xB0B0B8)), 17, 3.2f); break;
                    case Thing.Statue: Solid(to, shade, sx, sy, 1, 1, Ramp(earth.Grass ? Hex(0x9AA890) : earth.Rock[4]), 20, 4.6f); break;
                    case Thing.Mouth: Mouth(to, sx * 16, sy * 16, earth); break;
                    case Thing.Planks: Planks(to, sx * 16, sy * 16, seed); break;
                    case Thing.Ladder: Rungs(to, sx * 16, sy * 16); break;
                    case Thing.Gate:
                    {
                        // the squares of it that touch: one thing (its places are never cut by a place's edge)
                        int l = sx, r = sx, b = sy;
                        bool Row(int y, int from, int till) { for (int x = from; x <= till; x++) if (ThingAt(x * 16 + Edge, y * 16 + Edge) == Thing.Gate) return true; return false; }
                        for (bool more = true; more;)
                        {
                            more = false;
                            if (l > 0 && Column(l - 1)) { l--; more = true; }
                            if (r < 15 && Column(r + 1)) { r++; more = true; }
                            if (b < 10 && Row(b + 1, l, r)) { b++; more = true; }
                        }
                        bool Column(int x) { for (int y = sy; y <= b; y++) if (!done[y * 16 + x] && ThingAt(x * 16 + Edge, y * 16 + Edge) == Thing.Gate) return true; return false; }
                        for (int y = sy; y <= b; y++) for (int x = l; x <= r; x++) done[y * 16 + x] = true;
                        int wide = r - l + 1, tall = b - sy + 1;
                        Solid(to, shade, l, sy, wide, tall, Ramp(earth.Grass ? Hex(0x8C7850) : earth.Rock[3]), tall * 16 * 1.12f, wide > 1 ? 8 : 5, Thing.Gate);
                        break;
                    }
                }
            }
        Dress(to, shade, x0, y0);
    }

    // The shade of what stands there, on the ground under it.
    private static void Under(float[] shade, float x, float y, float size, float dark)
    {
        for (int j = Math.Max(0, (int)(y - size)); j < Math.Min(High, y + size); j++)
            for (int i = Math.Max(0, (int)(x - size)); i < Math.Min(Wide, x + size); i++)
            {
                float dx = (i + 0.5f - x) / size, dy = (j + 0.5f - y) / (size * 0.8f), d = dx * dx + dy * dy;
                if (d < 1) shade[j * Wide + i] *= 1 - dark * (1 - d) * (1 - d * 0.5f);
            }
    }

    private void Tree(Shaper to, float x, float y, float z, float size, Earth e, int seed)
    {
        float turn = (seed & 15) / 15f - 0.5f, tone = (seed >> 4 & 15) / 15f;
        uint leaf = Mix(e.Leaves[3], e.Leaves[4], tone), under = e.Leaves[1];
        to.Block(x - 1.6f * size, y - 1, z - 1.6f * size, 3.2f * size, 6 * size, 3.2f * size, s_wood[2], Matter.Plain, 0.6f);
        to.Blob(x, y + 10.5f * size, z, 7.7f * size, 7.4f * size, 7.2f * size, leaf, under, Matter.Leaves, seed, 0.085f, Afar ? 8 : 12, Afar ? 4 : 6, -0.7f, 0.5f);
        if (Afar) return;
        // a smaller top, a little aside
        to.Blob(x + turn * 2.4f * size, y + 15.5f * size, z - 1.2f * size, 5f * size, 4.4f * size, 4.6f * size, Mix(leaf, e.Leaves[5], 0.35f), leaf, Matter.Leaves, seed + 7, 0.10f, 9, 4, -0.2f, 0.7f);
    }

    // Two stones leaning on each other.
    private static void Boulder(Shaper to, float[] shade, float x, float y, Earth e, int seed)
    {
        uint stone = e.Grass ? Mix(Hex(0xA8B098), Hex(0xB8B0A0), (seed & 7) / 7f) : Mix(e.Rock[4], e.Rock[5], (seed & 7) / 14f), under = e.Grass ? Hex(0x586050) : e.Rock[2];
        float side = (seed & 8) != 0 ? 1 : -1;
        to.Blob(x - side * 1.6f, 4.4f, y, 5.9f, 7.2f, 5.6f, stone, under, Matter.Rock, seed, 0.085f, 13, 8, -0.7f);
        to.Blob(x + side * 3.9f, 2.9f, y + 1.3f, 4.1f, 4.9f, 4.2f, Mix(stone, under, 0.15f), under, Matter.Rock, seed + 3, 0.10f, 11, 7, -0.7f);
        Under(shade, x, y + 1.5f, 12, 0.5f);
    }

    // A thing of the cartridge's own drawing (a stone, a grave, a statue, a gate), given its body.
    private void Solid(Shaper to, float[] shade, int sx, int sy, int wide, int tall, uint[] tones, float high, float thick, Thing of = Thing.None)
    {
        int w = wide * 16, h = tall * 16, ox = sx * 16 + Edge, oy = sy * 16 + Edge;
        const int B = 2;
        int S = Math.Max(w, h) + 2 * B;
        var closed = new bool[S * S];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int at = (oy + y) * W + ox + x;
                closed[(y + B) * S + x + B] = Shape(ox + x, oy + y) && (of == Thing.None || ThingAt((ox + x) / 16 * 16, (oy + y) / 16 * 16) == Thing.Gate) || _kind[at] == Kind.Hole;
            }
        Close(closed, S);
        var inside = new bool[w * h];
        int foot = 0;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                if (inside[y * w + x] = closed[(y + B) * S + x + B]) foot = y + 1;
        if (foot == 0) return;
        bool wood = of == Thing.Gate;
        for (int y = 4; y < h; y += 8) for (int x = 4; x < w; x += 8) if (_kind[(oy + y) * W + ox + x] == Kind.Object && _tile[(oy + y) * W + ox + x] >= 0xB0) wood = false;
        var other = wood ? Ramp(s_wood[5]) : Ramp(Hex(0x7080A8));
        uint Of(int x, int y)
        {
            int at = (oy + y) * W + ox + x;
            if (_kind[at] == Kind.Hole) return 0;
            int p = _point[at];
            float grain = (Noise((ox + x) / 1.7f, (oy + y) / 1.7f, 241) - 0.5f) * 1.2f;
            return (p == 3 ? other : tones)[Math.Clamp((int)MathF.Round((p == 2 ? 5 : p == 0 ? 0.6f : 3.4f) + grain), 0, 6)];
        }
        var part = new bool[w * foot];
        Array.Copy(inside, part, part.Length);
        to.Figure(part, w, foot, Of, sx * 16, 0, sy * 16 + foot - thick * 0.6f - 0.5f, high * foot / h, thick, wide > 1 ? 6 : 5);
        for (int i = 0; i < wide; i++) Under(shade, (sx + i) * 16 + 8, sy * 16 + foot - 2, 12, 0.5f);
    }

    // A cave's mouth: dark, in a frame of stones, at the cliff's foot.
    private void Mouth(Shaper to, float x, float y, Earth e)
    {
        float z = y + 13.2f;
        const int n = 10;
        const float r = 6.4f, straight = 8.5f;
        var dark = 0xFF0A0808;
        // the arch's own line, from its left foot over the top to its right foot
        (float X, float Y) Line(float t, float size)
        {
            float a = MathF.PI * (1 - t);
            return (x + 8 + MathF.Cos(a) * size, straight + MathF.Sin(a) * size);
        }
        int mid = to.Add(x + 8, straight, z, 0, 0, 1, x + 8, y, dark, Matter.Dark, 0);
        int last = to.Add(x + 8 - r, -1, z, 0, 0, 1, x, y, dark, Matter.Dark, 0);
        for (int i = 0; i <= n; i++) { var (px, py) = Line(i / (float)n, r); int p = to.Add(px, py, z, 0, 0, 1, px, y, dark, Matter.Dark, 0); to.Triangle(mid, last, p); last = p; }
        int foot = to.Add(x + 8 + r, -1, z, 0, 0, 1, x, y, dark, Matter.Dark, 0);
        to.Triangle(mid, last, foot);
        to.Triangle(mid, foot, to.Add(x + 8 - r, -1, z, 0, 0, 1, x, y, dark, Matter.Dark, 0));
        // its stones
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f;
            var (px, py) = Line(t, r + 1.5f);
            to.Blob(px, py, z + 0.6f, 2.1f, 2.0f, 2.2f, e.Rock[i % 2 == 0 ? 4 : 5], e.Rock[3], Matter.Rock, i * 7 + (int)x, 0.12f, 8, 5, -1, 0);
        }
        for (int s = 0; s < 2; s++)
            for (int i = 0; i < 2; i++)
                to.Blob(x + 8 + (s == 0 ? -1 : 1) * (r + 1.6f), 2 + i * 4, z + 0.7f, 2.2f, 2.4f, 2.3f, e.Rock[i == 0 ? 3 : 4], e.Rock[2], Matter.Rock, i * 11 + s + (int)y, 0.12f, 8, 5, -1, 0);
    }

    private static void Planks(Shaper to, float x, float y, int seed)
    {
        for (int i = 0; i < 4; i++)
            to.Block(x + i * 4 + 0.15f, -1.2f, y - 0.2f, 3.7f, 2.2f + (seed >> i & 1) * 0.35f, 16.4f, s_wood[3 + (seed >> i + 4 & 1)], Matter.Plain, 0.5f);
        for (int i = 0; i < 2; i++)
            to.Block(x + 2 + i * 10, -9, y + 1, 2, 8, 2, s_wood[1], Matter.Plain, 0.4f);
    }

    private static void Rungs(Shaper to, float x, float y)
    {
        for (int i = 0; i < 4; i++) to.Block(x + 1, -1, y + i * 4 + 0.3f, 14, 2.1f, 3.1f, s_wood[3 + (i & 1)], Matter.Plain, 0.5f);
        to.Block(x - 0.3f, -1, y, 1.8f, 3, 16, s_wood[4], Matter.Plain, 0.5f);
        to.Block(x + 14.5f, -1, y, 1.8f, 3, 16, s_wood[4], Matter.Plain, 0.5f);
    }

    // Woods and boulders on the cliffs; tufts, flowers and pebbles below.
    private void Dress(Shaper to, float[] shade, int x0, int y0)
    {
        int gx0 = x0 + Edge, gy0 = y0 + Edge;
        for (int cy = gy0 / 11 - 1; cy <= (gy0 + High) / 11 + 1; cy++)
            for (int cx = gx0 / 13 - 1; cx <= (gx0 + Wide) / 13 + 1; cx++)
            {
                uint h = Chance(cx, cy, 251);
                float wx = cx * 13 + (cy & 1) * 6.5f + (h & 7) * 0.6f, wy = cy * 11 + (h >> 3 & 7) * 0.6f;
                int x = (int)wx - gx0, y = (int)wy - gy0;
                if (x < 0 || y < 0 || x >= Wide || y >= High) continue;
                int at = (y + Edge) * W + x + Edge;
                if (!_mass[at]) continue;
                // (as large as the land about it bears: none hangs over the edge, none hides who walks behind)
                float own = _high[at], least = own;
                for (int i = 0; i < 8; i++) least = Math.Min(least, HighAt(x + Edge + s_ways[i].Item1 * 7, y + Edge + s_ways[i].Item2 * 7));
                if (least < 14 || _north[at] < 17) continue;
                var e = LandAt((int)wx, (int)wy);
                int seed = (int)(h >> 8 & 0xFFFF);
                if (e.Grass)
                {
                    if ((h >> 6 & 7) == 0) continue;
                    float size = Math.Min(1, (_north[at] - 8) / 22f) * (0.72f + (h >> 24 & 7) * 0.035f);
                    Tree(to, wx - gx0, own - 1.5f, wy - gy0, size, e, seed);
                    Under(shade, wx - gx0, wy - gy0 + 2, 8 * size, 0.45f);
                }
                else if ((h >> 6 & 7) < 3)
                {
                    float size = 2.2f + (h >> 24 & 7) * 0.5f;
                    to.Blob(wx - gx0, own + size * 0.35f, wy - gy0, size * 1.2f, size, size, e.Rock[4], e.Rock[2], Matter.Rock, seed, 0.14f, 10, 6, -0.6f);
                    Under(shade, wx - gx0, wy - gy0 + 1, size * 2, 0.5f);
                }
            }
        for (int cy = gy0 / 9 - 1; cy <= (gy0 + High) / 9 + 1; cy++)
            for (int cx = gx0 / 9 - 1; cx <= (gx0 + Wide) / 9 + 1; cx++)
            {
                uint h = Chance(cx, cy, 261);
                float wx = cx * 9 + (h & 15) * 0.55f, wy = cy * 9 + (h >> 4 & 15) * 0.55f, x = wx - gx0, z = wy - gy0;
                if (x < 1 || z < 1 || x >= Wide - 1 || z >= High - 1) continue;
                int at = ((int)z + Edge) * W + (int)x + Edge;
                if (Afar || _kind[at] != Kind.Ground || _mass[at] || MathF.Abs(_high[at]) > 0.3f || ThingAt(((int)x + Edge) / 16 * 16, ((int)z + Edge) / 16 * 16) != Thing.None) continue;
                var e = LandAt((int)wx, (int)wy);
                int what = (int)(h >> 8 & 31);
                float meadow = Noise(wx / 31f, wy / 31f, 262);
                if (e.Grass)
                {
                    if (what == 0) Flower(to, x, z, h);
                    else if (what < 5 + meadow * 20) Tuft(to, x, z, h, e.Tuft, e.Light);
                }
                else if (what < 4)
                {
                    float size = 0.7f + (h >> 20 & 7) * 0.13f;
                    to.Blob(x, size * 0.3f, z, size * 1.3f, size * 0.9f, size, Mix(e.Rock[4], e.Base, 0.4f), e.Rock[2], Matter.Plain, (int)(h >> 12 & 255), 0.14f, 6, 3, -0.3f);
                }
                else if (what < 7 && meadow > 0.5f) Tuft(to, x, z, h, Mix(e.Tuft, Hex(0x788040), 0.5f), Mix(e.Light, Hex(0xA8A860), 0.4f));
            }
    }

    private static void Tuft(Shaper to, float x, float z, uint h, uint low, uint high)
    {
        int n = 4 + (int)(h >> 16 & 3);
        for (int i = 0; i < n; i++)
        {
            uint c = Chance((int)h, i, 263);
            float bx = x + (c & 7) * 0.42f - 1.5f, bz = z + (c >> 3 & 7) * 0.3f - 1, tall = 2.2f + (c >> 6 & 7) * 0.28f, lean = ((c >> 9 & 7) - 3.5f) * 0.35f, w = 0.42f;
            int a = to.Add(bx - w, 0, bz, 0, 1, 0.25f, x, z, low, Matter.Leaves, 0.7f), b = to.Add(bx + w, 0, bz, 0, 1, 0.25f, x, z, low, Matter.Leaves, 0.7f);
            to.Triangle(a, b, to.Add(bx + lean, tall, bz - 0.3f, 0, 1, 0.25f, x, z, high, Matter.Leaves, 1, 1));
        }
    }

    private static void Flower(Shaper to, float x, float z, uint h)
    {
        Tuft(to, x, z, h, Hex(0x58A860), Hex(0x78C878));
        uint petal = (h >> 16 & 3) switch { 0 => Hex(0xF8F0F8), 1 => Hex(0xF8E070), 2 => Hex(0xF0A8C8), _ => Hex(0xF8F8F0) };
        for (int i = 0; i < 3; i++)
        {
            float fx = x + i * 1.7f - 1.7f, fz = z + (h >> i & 1) * 1.1f, y = 2.4f + (h >> i + 3 & 1) * 0.6f;
            to.Blob(fx, y, fz, 0.72f, 0.34f, 0.66f, petal, petal, Matter.Plain, i, 0, 5, 2, -0.2f, 0.8f);
            to.Blob(fx, y + 0.22f, fz, 0.28f, 0.28f, 0.28f, Hex(0xF0B030), Hex(0xD09020), Matter.Plain, i, 0, 4, 2, 0, 0.8f);
        }
    }
}
