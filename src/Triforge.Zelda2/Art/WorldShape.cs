using System.Collections.Concurrent;
using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda2.Art;

// The map in three dimensions (the Diorama): each of its squares given the form of what it is. Mountains rise and come down gently behind, so that nobody
// is ever hidden by them; woods, houses, temples stand on the land; the water lies lower. Made by pieces, as the view comes to them.
internal sealed partial class WorldArt
{
    private const int Part = 128, Edge = 56, Wide = Part + 2 * Edge;
    private const float Water0 = -2.6f, Bed = -9;

    private ConcurrentDictionary<int, Task<(ClassicPlace Place, float[] High)>> _shapes = new();

    /// <summary>The pieces of it about a view (its corner on the map, its size); those one step further are made beside the game.</summary>
    public void Stand(ClassicStage stage, int left, int top, int width, int height)
    {
        static int P(int at) => (int)MathF.Floor(at / (float)Part);
        int x0 = P(left), x1 = P(left + width - 1), y0 = P(top), y1 = P(top + height - 1);
        var wanted = new List<(int X, int Y, Task<(ClassicPlace Place, float[] High)> Shape)>();
        for (int y = y0; y <= y1; y++) for (int x = x0; x <= x1; x++) wanted.Add((x, y, ShapeAt(x, y)));
        foreach (var (x, y, shape) in wanted) stage.Places.Add((shape.Result.Place, x * Part, y * Part, 1));
        int under = 0;
        foreach (var made in _shapes.Values) if (!made.IsCompleted) under++;
        for (int y = y0 - 1; y <= y1 + 1 && under < 4; y++)
            for (int x = x0 - 1; x <= x1 + 1 && under < 4; x++)
                if (!_shapes.ContainsKey(KeyOf(x, y))) { ShapeAt(x, y); under++; }
        if (_shapes.Count <= 96) return;
        foreach (int key in _shapes.Keys)
        {
            int x = (key & 1023) - 512, y = (key >> 10) - 64;
            if (x < x0 - 2 || x > x1 + 2 || y < y0 - 2 || y > y1 + 2) _shapes.TryRemove(key, out _);
        }
    }

    /// <summary>The houses, the temples and the caves there, the middle of each one's foot.</summary>
    public void Hearths(List<(float X, float Z)> to, int left, int top, int width, int height)
    {
        for (int cy = Math.Max(0, top / Square); cy < Math.Min(Down, (top + height) / Square); cy++)
            for (int cx = Math.Max(0, left / Square); cx < Math.Min(Across, (left + width) / Square); cx++)
                if (At(cx, cy) is Land.Town or Land.Palace) to.Add((cx * Square + 8, cy * Square + 15));
    }

    /// <summary>How high the land is at a point of the map that stands.</summary>
    public float HighAt(float x, float y)
    {
        int px = (int)MathF.Floor(x / Part), py = (int)MathF.Floor(y / Part);
        return _shapes.TryGetValue(KeyOf(px, py), out var shape) && shape.IsCompletedSuccessfully ? shape.Result.High[(int)(y - py * Part) / 4 * (Part / 4) + (int)(x - px * Part) / 4] : 0;
    }

    private Task<(ClassicPlace Place, float[] High)> ShapeAt(int px, int py) => _shapes.GetOrAdd(KeyOf(px, py), _ => Task.Run(() => new Form(this, px * Part, py * Part).Make()));

    // (the squares near a piece: what becomes of one of them changes it)
    private static bool Near(int px, int py, int square) =>
        Math.Abs((square % Across + 0.5f) * Square - (px + 0.5f) * Part) < Part / 2 + Edge + Square && Math.Abs((square / Across + 0.5f) * Square - (py + 0.5f) * Part) < Part / 2 + Edge + Square;

    private static readonly uint[] s_planks = [Hex(0x382010), Hex(0x583018), Hex(0x784828), Hex(0x986038), Hex(0xB88050), Hex(0xD8A870), Hex(0xF0D0A0)];
    private static readonly uint[] s_marsh = [Hex(0x1C2C20), Hex(0x2C4030), Hex(0x405840), Hex(0x587050), Hex(0x748860), Hex(0x98A878)];

    // One piece, while it is made.
    private sealed class Form(WorldArt map, int x0, int z0)
    {
        private readonly Land[] _what = new Land[Wide * Wide], _base = new Land[Wide * Wide];
        private readonly float[] _high = new float[Wide * Wide], _rock = new float[Wide * Wide], _pool = new float[Wide * Wide], _fire = new float[Wide * Wide];
        private float[] _about = [];
        private readonly float[] _shade = new float[Part * Part];
        private readonly Shaper _to = new(), _water = new();

        public (ClassicPlace, float[]) Make()
        {
            Array.Fill(_shade, 1f);
            FindHigh();
            Stand();
            var picture = new uint[Part * Part];
            for (int z = 0; z < Part; z++)
                for (int x = 0; x < Part; x++)
                    picture[z * Part + x] = Dim(FloorAt(x + Edge, z + Edge), Sky(x + Edge, z + Edge) * _shade[z * Part + x]);
            picture = Softer(picture);
            Ground();
            Surface();
            var high = new float[Part / 4 * (Part / 4)];
            for (int i = 0; i < high.Length; i++) high[i] = HighAt(i % (Part / 4) * 4 + 2 + Edge, i / (Part / 4) * 4 + 2 + Edge);
            return (_to.Made(picture, Part, Part, x0, z0, _water), high);
        }

        private static uint[] Softer(uint[] of)
        {
            var made = new uint[of.Length];
            for (int z = 0; z < Part; z++)
                for (int x = 0; x < Part; x++)
                {
                    uint up = of[Math.Max(z - 1, 0) * Part + x], down = of[Math.Min(z + 1, Part - 1) * Part + x], left = of[z * Part + Math.Max(x - 1, 0)], right = of[z * Part + Math.Min(x + 1, Part - 1)];
                    made[z * Part + x] = Mix(Mix(Mix(up, down, 0.5f), Mix(left, right, 0.5f), 0.5f), of[z * Part + x], 0.4f);
                }
            return made;
        }

        // ---- how high

        private static void Blur(float[] v, int radius, bool across = true, bool down = true)
        {
            var line = new float[Wide];
            void Go(int start, int step)
            {
                float sum = 0;
                for (int i = -radius; i <= radius; i++) sum += v[start + Math.Clamp(i, 0, Wide - 1) * step];
                for (int i = 0; i < Wide; i++)
                {
                    line[i] = sum / (2 * radius + 1);
                    sum += v[start + Math.Min(i + radius + 1, Wide - 1) * step] - v[start + Math.Max(i - radius, 0) * step];
                }
                for (int i = 0; i < Wide; i++) v[start + i * step] = line[i];
            }
            if (across) for (int i = 0; i < Wide; i++) Go(i * Wide, 1);
            if (down) for (int i = 0; i < Wide; i++) Go(i, Wide);
        }

        private static float Soft(float a, float b, float t) { t = Math.Clamp((t - a) / (b - a), 0, 1); return t * t * (3 - 2 * t); }

        private static int Cell(float at) => (int)MathF.Floor(at / Square);

        // (a cave is an opening in the rock: that stands over the upper part of its square)
        private bool IsRock(int wx, int wz, Land what)
        {
            int cx = Cell(wx), cz = Cell(wz);
            var own = map.At(cx, cz);
            if (own == Land.Cave) return (wz - cz * Square) < 9;
            return own is not (Land.Town or Land.Palace or Land.Bridge) && what == Land.Mountain;
        }

        private bool RoadBy(int cx, int cz) => map.At(cx - 1, cz) == Land.Road || map.At(cx + 1, cz) == Land.Road || map.At(cx, cz - 1) == Land.Road || map.At(cx, cz + 1) == Land.Road;

        private void FindHigh()
        {
            var limit = new float[Wide * Wide];
            var north = new int[Wide * Wide];
            var shoal = new float[Wide * Wide];
            for (int z = 0; z < Wide; z++)
                for (int x = 0; x < Wide; x++)
                {
                    int at = z * Wide + x, wx = x0 + x - Edge, wz = z0 + z - Edge;
                    var (what, bx, by) = map.Bent(wx, wz, 4.5f);
                    if (map.At(Cell(wx), Cell(wz)) == Land.Bridge) what = Land.Water;
                    // (under a house, a stone: the way that goes to it, or the land about it)
                    if (what is Land.Town or Land.Palace or Land.Cave or Land.Rock or Land.Spider)
                        what = RoadBy(Cell(bx), Cell(by)) ? Land.Road : map.GroundAt(Cell(bx), Cell(by));
                    _what[at] = what;
                    _base[at] = what is Land.Grass or Land.Desert or Land.Swamp or Land.Graves ? what : map.GroundAt(Cell(bx), Cell(by));
                    bool rock = IsRock(wx, wz, what);
                    _rock[at] = rock ? 1 : 0;
                    north[at] = rock ? z == 0 ? 40 : Math.Min(north[at - Wide] + 1, 40) : 0;
                    limit[at] = 5 + north[at] * 1.08f;
                    _pool[at] = what is Land.Water or Land.Shallows ? 1 : 0;
                    shoal[at] = what == Land.Shallows ? 1 : 0;
                    _fire[at] = what == Land.Lava ? 1 : 0;
                }
            Blur(_rock, 2); Blur(_rock, 1);
            Blur(limit, 3, down: false); Blur(limit, 2);
            Blur(_pool, 2); Blur(_pool, 2);
            Blur(_fire, 2); Blur(_fire, 1);
            Blur(shoal, 4);
            for (int z = 0; z < Wide; z++)
                for (int x = 0; x < Wide; x++)
                {
                    int at = z * Wide + x, wx = x0 + x - Edge, wz = z0 + z - Edge;
                    float h = 0, up = 0;
                    if (_rock[at] > 0.01f)
                    {
                        float ragged = (Noise(wx / 7f, wz / 7f, 201) - 0.5f) * 0.44f + (Noise(wx / 3f, wz / 3f, 204) - 0.5f) * 0.10f;
                        up = Soft(0.30f, 0.72f, _rock[at] + (_rock[at] < 0.98f ? ragged : 0));
                    }
                    if (up > 0) h = up * Math.Min(Peaks(wx, wz), limit[at]);
                    else if (_pool[at] > 0.01f) h = (Bed + 4.2f * shoal[at]) * Soft(0.28f, 0.85f, _pool[at]);
                    else if (_fire[at] > 0.01f) h = -5 * Soft(0.3f, 0.7f, _fire[at]);
                    _high[at] = h;
                }
            _about = (float[])_high.Clone();
            for (int i = 0; i < 3; i++) Blur(_about, 3);
        }

        // A range: a peak on each square of it, its ridges going down to the next.
        private float Peaks(int wx, int wz)
        {
            float x = wx + (Noise(wx / 6f, wz / 6f, 301) - 0.5f) * 6, z = wz + (Noise(wx / 6f, wz / 6f, 302) - 0.5f) * 6, best = 5 + Noise(wx / 9f, wz / 9f, 303) * 4;
            int cx = Cell(wx), cz = Cell(wz);
            for (int r = cz - 1; r <= cz + 1; r++)
                for (int c = cx - 1; c <= cx + 1; c++)
                {
                    var of = map.At(c, r);
                    if (of is not (Land.Mountain or Land.Cave)) continue;
                    uint h = Chance(c, r, 151 + map._seed);
                    float mx = c * 16 + 8 + (h & 7) - 3.5f, mz = r * 16 + 8 + (h >> 12 & 7) - 3.5f, tall = of == Land.Cave ? 22 : 27 + (h >> 4 & 15);
                    float dx = x - mx, dz = z - mz, d = MathF.Sqrt(dx * dx + dz * dz), turn = MathF.Atan2(dz, dx);
                    float ridge = MathF.Abs(MathF.Sin(turn * 2.5f + (h >> 16 & 15))) * 0.8f;
                    best = Math.Max(best, tall - d * (1.7f + ridge));
                }
            return best;
        }

        private float HighAt(int x, int z) => _high[Math.Clamp(z, 0, Wide - 1) * Wide + Math.Clamp(x, 0, Wide - 1)];

        private float Sky(int x, int z)
        {
            float over = Math.Max(0, _about[Math.Clamp(z, 0, Wide - 1) * Wide + Math.Clamp(x, 0, Wide - 1)] - HighAt(x, z)) / 13;
            return 1 - 0.66f * over / (over + 0.55f);
        }

        // ---- its colours

        private static (uint Base, uint Light, uint Dark) Tones(Land land) => land switch
        {
            Land.Grass => (Hex(0x74BE58), Hex(0x94D468), Hex(0x509840)),
            Land.Swamp => (Hex(0x5E7E50), Hex(0x78905C), Hex(0x3C5A44)),
            Land.Graves => (Hex(0x9C9080), Hex(0xB4A890), Hex(0x787064)),
            _ => (Hex(0xDCBA78), Hex(0xF0D498), Hex(0xBE9858)),
        };

        private static uint RockAt(float high, int wx, int wz)
        {
            float t = high / 8.5f + (Noise(wx / 8f, wz / 8f, 231) - 0.5f) * 1.3f;
            int i = Math.Clamp((int)MathF.Floor(t), 0, 3);
            return Mix(s_rock[1 + i], s_rock[2 + i], t - i);
        }

        private uint FloorAt(int x, int z)
        {
            int at = z * Wide + x, wx = x0 + x - Edge, wz = z0 + z - Edge;
            if (_fire[at] > 0.25f && _high[at] < -0.4f)
            {
                float v = Noise(wx / 6f, wz / 5f, 121) * 0.6f + Noise(wx / 2.4f, wz / 2.1f, 122) * 0.4f;
                return v > 0.6f ? Hex(0xFFC850) : v > 0.44f ? LavaColour : v > 0.33f ? Hex(0xD04818) : Hex(0x802010);
            }
            if (_high[at] < -1.2f) return Mix(Hex(0xC8B080), Hex(0x386878), Soft(-2, -8, _high[at]));
            if (_rock[at] > 0.4f && _high[at] > 1) return RockAt(_high[at], wx, wz);
            float broad = Noise(wx / 37f, wz / 29f, 11) * 0.65f + Noise(wx / 11f, wz / 9f, 12) * 0.35f, fine = Noise(wx / 2.1f, wz / 2.1f, 213);
            var land = _base[at];
            var (own, light, dark) = Tones(land);
            uint c = Mix(own, light, Soft(0.45f, 0.8f, broad));
            c = Mix(c, dark, Soft(0.52f, 0.1f, broad) * 0.55f + (fine - 0.5f) * 0.35f);
            switch (land)
            {
                case Land.Desert:
                    float wave = MathF.Sin(wz * 0.5f + Noise(wx / 21f, wz / 17f, 133) * 10);
                    c = Mix(c, wave > 0 ? dark : light, MathF.Abs(wave) * 0.5f);
                    break;
                case Land.Swamp:
                    c = Mix(c, Hex(0x24483C), Soft(0.56f, 0.70f, Noise(wx / 9f, wz / 5f, 134)) * 0.8f);
                    break;
            }
            switch (_what[at])
            {
                case Land.Road:
                {
                    float worn = Noise(wx / 8f, wz / 5f, 112);
                    c = Mix(Mix(Hex(0xC89C5C), Hex(0xE2C084), worn), Hex(0xA07840), (fine - 0.35f) * 0.5f);
                    break;
                }
                case Land.Forest: c = Mix(c, Hex(0x2C5828), 0.55f); break;
                case Land.Mountain or Land.Lava: c = Mix(c, s_rock[2], 0.6f); break;
            }
            // (sand by the water)
            if (_pool[at] > 0.01f) c = Mix(c, Hex(0xE4CC90), Soft(0.01f, 0.14f, _pool[at]));
            return c;
        }

        // ---- the land itself

        private void Ground()
        {
            for (int cz = 0; cz < Part; cz += 16)
                for (int cx = 0; cx < Part; cx += 16)
                {
                    bool level = true;
                    for (int z = 0; z <= 16 && level; z += 2) for (int x = 0; x <= 16 && level; x += 2) level = MathF.Abs(HighAt(cx + Edge + x, cz + Edge + z)) < 0.01f;
                    int step = level ? 8 : 2, n = 16 / step;
                    var at = new int[(n + 1) * (n + 1)];
                    for (int j = 0; j <= n; j++)
                        for (int i = 0; i <= n; i++)
                        {
                            int px = cx + i * step, pz = cz + j * step, mx = px + Edge, mz = pz + Edge, of = mz * Wide + mx;
                            float h = _high[of], dx = HighAt(mx - 2, mz) - HighAt(mx + 2, mz), dz = HighAt(mx, mz - 2) - HighAt(mx, mz + 2);
                            bool rock = _rock[of] > 0.45f && h > 1.5f;
                            var matter = rock ? Matter.Rock : _base[of] is Land.Grass or Land.Swamp && _what[of] != Land.Road && _pool[of] < 0.05f ? Matter.Grass : Matter.Earth;
                            uint stone = RockAt(Math.Max(h, 5), x0 + px, z0 + pz);
                            at[j * (n + 1) + i] = _to.Add(px, h, pz, dx, 4, dz, px, pz, _fire[of] > 0.05f ? Dim(stone, 0.5f) : stone, matter, Sky(mx, mz));
                        }
                    for (int j = 0; j < n; j++)
                        for (int i = 0; i < n; i++)
                        {
                            int a = j * (n + 1) + i;
                            float one = MathF.Abs(_to.Corners[at[a]].Y - _to.Corners[at[a + n + 2]].Y), other = MathF.Abs(_to.Corners[at[a + 1]].Y - _to.Corners[at[a + n + 1]].Y);
                            if (one < other) { _to.Triangle(at[a], at[a + 1], at[a + n + 2]); _to.Triangle(at[a], at[a + n + 2], at[a + n + 1]); }
                            else _to.Square(at[a], at[a + 1], at[a + n + 1], at[a + n + 2]);
                        }
                }
        }

        private void Surface()
        {
            for (int cz = 0; cz < Part; cz += 8)
                for (int cx = 0; cx < Part; cx += 8)
                {
                    float low = 0, wet = 0, hot = 0;
                    for (int z = 0; z <= 8; z += 2)
                        for (int x = 0; x <= 8; x += 2)
                        {
                            int at = (cz + Edge + z) * Wide + cx + Edge + x;
                            (low, wet, hot) = (Math.Min(low, _high[at]), Math.Max(wet, _pool[at]), Math.Max(hot, _fire[at]));
                        }
                    if (hot > 0.25f && low < -1)
                        _to.Flat(cx, -1.5f, cz, (8, 0, 0), (0, 0, 8), (cx, cz, 8, 8), 0xFFFFFFFF, Matter.Pool);
                    if (wet < 0.05f || low > Water0) continue;
                    // (the open sea needs fewer corners than a coast)
                    int step = low < Bed + 0.1f && Even(cx, cz) ? 8 : 4;
                    int P(int x, int z) => _water.Add(x, Water0, z, 0, 1, 0, x, z, 0xFFFFFFFF, Matter.Picture, 0.5f + (Water0 - HighAt(x + Edge, z + Edge)) / 16);
                    for (int z = 0; z < 8; z += step)
                        for (int x = 0; x < 8; x += step)
                            _water.Square(P(cx + x, cz + z), P(cx + x + step, cz + z), P(cx + x, cz + z + step), P(cx + x + step, cz + z + step));
                }
        }

        private bool Even(int cx, int cz)
        {
            float first = HighAt(cx + Edge, cz + Edge);
            for (int z = 0; z <= 8; z += 4) for (int x = 0; x <= 8; x += 4) if (MathF.Abs(HighAt(cx + Edge + x, cz + Edge + z) - first) > 0.05f) return false;
            return true;
        }

        // ---- what stands on it

        private void Under(float x, float z, float size, float dark)
        {
            for (int j = Math.Max(0, (int)(z - size)); j < Math.Min(Part, z + size); j++)
                for (int i = Math.Max(0, (int)(x - size)); i < Math.Min(Part, x + size); i++)
                {
                    float dx = (i + 0.5f - x) / size, dz = (j + 0.5f - z) / (size * 0.8f), d = dx * dx + dz * dz;
                    if (d < 1) _shade[j * Part + i] *= 1 - dark * (1 - d) * (1 - d * 0.5f);
                }
        }

        private void Stand()
        {
            for (int sz = 0; sz < Part / 16; sz++)
                for (int sx = 0; sx < Part / 16; sx++)
                {
                    int cx = Cell(x0) + sx, cz = Cell(z0) + sz, x = sx * 16, z = sz * 16;
                    uint h = Chance(cx, cz, 241);
                    switch (map.At(cx, cz))
                    {
                        case Land.Town: Town(x, z, h); Under(x + 8, z + 9, 16, 0.5f); break;
                        case Land.Palace: Temple(x, z); Under(x + 8, z + 10, 14, 0.5f); break;
                        case Land.Cave: _to.Mouth(x, z, [.. s_rock[..4], s_rock[3], s_rock[4]]); break;
                        case Land.Bridge: Planks(x, z, cx, cz, h); break;
                        case Land.Rock: Boulder(x + 8, z + 9, h); break;
                        case Land.Spider: Spider(x, z); break;
                    }
                }
            Woods();
            Small();
        }

        // (as the picture has them: row after row, each between two of the next)
        private void Woods()
        {
            for (int r = (int)MathF.Floor(z0 / 9f) - 1; r * 9 < z0 + Part + 9; r++)
                for (int q = (int)MathF.Floor(x0 / 14f) - 1; q * 14 < x0 + Part + 14; q++)
                {
                    uint h = Chance(q, r, 141);
                    float mx = q * 14 - (r & 1) * 7 + 7 + (h >> 4 & 3) - 1.5f, mz = r * 9 + 5 + (h >> 6 & 3) - 1.5f, x = mx - x0, z = mz - z0;
                    if (x < 0 || z < 0 || x >= Part || z >= Part || map.At(Cell(mx), Cell(mz)) != Land.Forest) continue;
                    int at = ((int)z + Edge) * Wide + (int)x + Edge;
                    if (_high[at] < -0.5f || _rock[at] > 0.5f) continue;
                    float size = 0.78f + (h >> 8 & 7) * 0.028f;
                    // (a wood has hundreds: each of them is a little simpler than a tree that stands alone)
                    var leaves = (h & 127) == 1 ? s_marsh : s_leaves;
                    float y = Math.Max(0, _high[at]) - 0.5f;
                    _to.Block(x - 1.3f, y - 1, z - 1.3f, 2.6f, 5, 2.6f, s_planks[2], Matter.Plain, 0.3f);
                    _to.Blob(x, y + 9.6f * size, z, 7.9f * size, 8.4f * size, 7.4f * size, Mix(leaves[3], leaves[5], (h >> 12 & 15) / 20f), leaves[1], Matter.Leaves, (int)(h >> 12 & 0xFFFF), 0.11f, 11, 5, -0.62f, 0.5f);
                    Under(x, z + 2, 9, 0.5f);
                }
        }

        private void Small()
        {
            for (int j = (int)MathF.Floor(z0 / 9f); j * 9 < z0 + Part; j++)
                for (int i = (int)MathF.Floor(x0 / 9f); i * 9 < x0 + Part; i++)
                {
                    uint h = Chance(i, j, 261);
                    float wx = i * 9 + (h & 15) * 0.55f, wz = j * 9 + (h >> 4 & 15) * 0.55f, x = wx - x0, z = wz - z0;
                    if (x < 1 || z < 1 || x >= Part - 1 || z >= Part - 1) continue;
                    int at = ((int)z + Edge) * Wide + (int)x + Edge, what = (int)(h >> 8 & 31);
                    if (MathF.Abs(_high[at]) > 0.2f || _rock[at] > 0.1f || _pool[at] > 0.02f || _what[at] != _base[at] || map.At(Cell(wx), Cell(wz)) != _base[at]) continue;
                    float meadow = Noise(wx / 31f, wz / 31f, 262);
                    var (own, light, dark) = Tones(_base[at]);
                    switch (_base[at])
                    {
                        case Land.Grass:
                            if (what == 0) _to.Flower(x, z, h);
                            else if (what < 4 + meadow * 18) _to.Tuft(x, z, h, dark, light);
                            break;
                        case Land.Swamp:
                            if (what < 15) _to.Tuft(x, z, h, Hex(0x30483C), Hex(0x8C9C60));
                            break;
                        case Land.Graves:
                            if (what < 6) Grave(x, z, h);
                            else if (what < 9) Pebble(x, z, h, Hex(0xB0A898), Hex(0x686058));
                            break;
                        default:
                            if (what < 2) Pebble(x, z, h, Hex(0xC8A068), Hex(0x8C6840));
                            else if (what == 2 && meadow > 0.5f) _to.Tuft(x, z, h, Hex(0x908848), Hex(0xB8B068));
                            break;
                    }
                }
        }

        private void Pebble(float x, float z, uint h, uint colour, uint under)
        {
            float size = 0.8f + (h >> 20 & 7) * 0.16f;
            _to.Blob(x, size * 0.3f, z, size * 1.3f, size * 0.9f, size, colour, under, Matter.Plain, (int)(h >> 12 & 255), 0.14f, 6, 3, -0.3f);
        }

        private void Grave(float x, float z, uint h)
        {
            uint stone = Mix(Hex(0xA8A8B0), Hex(0xC0BCB4), (h >> 13 & 7) / 7f);
            float w = 4.4f + (h >> 16 & 3) * 0.3f, tall = 4.2f + (h >> 18 & 3) * 0.5f;
            _to.Block(x - w / 2, -0.5f, z - 0.9f, w, tall, 1.8f, stone, Matter.Plain, 0.4f);
            _to.Blob(x, tall - 0.6f, z, w / 2, w * 0.42f, 0.9f, stone, stone, Matter.Plain, 0, 0, 12, 4, 0);
            _to.Block(x - w / 2 - 0.5f, -0.6f, z + 0.9f, w + 1, 1.1f, 4.5f, Dim(stone, 0.8f), Matter.Plain, 0.4f);
            Under(x, z + 2, 5, 0.4f);
        }

        private void Boulder(float x, float z, uint h)
        {
            uint stone = Mix(s_rock[4], s_rock[5], (h & 7) / 14f), under = s_rock[2];
            float side = (h & 8) != 0 ? 1 : -1;
            _to.Blob(x - side * 1.4f, 4.4f, z, 6.3f, 7.4f, 5.9f, stone, under, Matter.Rock, (int)(h >> 4 & 255), 0.085f, 13, 8, -0.7f);
            _to.Blob(x + side * 4, 2.9f, z + 1.3f, 4.1f, 4.9f, 4.2f, Mix(stone, under, 0.15f), under, Matter.Rock, (int)(h >> 4 & 255) + 3, 0.10f, 11, 7, -0.7f);
            Under(x, z + 1.5f, 12, 0.5f);
        }

        // What lies over the way: the picture of it, given a body.
        private void Spider(int x, int z)
        {
            var inside = new bool[256];
            for (int i = 0; i < 256; i++) inside[i] = s_spider[i >> 4][i & 15] != '.';
            _to.Figure(inside, 16, 16, (px, py) => map.Stamp(s_spider, px, py), x, 0, z + 11, 15, 4.5f, 5);
            Under(x + 8, z + 11, 12, 0.5f);
        }

        private void Planks(float x, float z, int cx, int cz, uint h)
        {
            bool along = map.At(cx - 1, cz) is not (Land.Water or Land.Shallows or Land.Mountain) || map.At(cx + 1, cz) is not (Land.Water or Land.Shallows or Land.Mountain);
            void Block(float a, float y, float b, float la, float tall, float lb, uint c)
            {
                if (along) _to.Block(x + a, y, z + b, la, tall, lb, c, Matter.Plain, 0.35f); else _to.Block(x + b, y, z + a, lb, tall, la, c, Matter.Plain, 0.35f);
            }
            for (int i = 0; i < 4; i++) Block(i * 4 + 0.15f, -1.3f, 1.6f, 3.7f, 2.1f + (h >> i & 1) * 0.25f, 12.8f, s_planks[3 + (h >> i + 4 & 1)]);
            foreach (float side in new[] { 1f, 13.6f })
            {
                Block(0, -1.6f, side, 16, 1.3f, 1.4f, s_planks[1]);
                Block(0, 3.2f, side + 0.2f, 16, 0.9f, 1, s_planks[4]);
                for (int i = 0; i < 2; i++) Block(i * 8 + 3.2f, -8, side, 1.5f, 12.2f, 1.4f, s_planks[2]);
            }
        }

        // A roof of two sides over a house, its ridge from left to right; the wall under its ends goes on up to it.
        private void Roof(float x, float y, float z, float w, float tall, float d, uint colour, uint wall, float over = 0.7f)
        {
            float l = x - over, r = x + w + over, f = z + d + over, b = z - over, m = z + d / 2;
            uint dark = Dim(colour, 0.72f);
            const float t = 0.9f;
            _to.Flat(l, y + tall, m, (r - l, 0, 0), (0, -tall - t * 0.4f, f - m), (0, 0, r - l, tall), colour, Matter.Plain, 1, 0.9f, 0.1f);
            _to.Flat(l, y - t * 0.4f, b, (r - l, 0, 0), (0, tall + t * 0.4f, m - b), (0, 0, r - l, tall), dark, Matter.Plain, 0.9f);
            _to.Flat(l, y - t * 0.4f, f, (r - l, 0, 0), (0, -t, 0), (0, 0, r - l, t), dark, Matter.Plain, 0.8f);
            // (rows of its tiles)
            for (int i = 1; i < 4; i++)
            {
                float k = i / 4f;
                _to.Block(l, y + tall * (1 - k) - 0.25f, m + (f - m) * k - 0.2f, r - l, 0.55f, 0.5f, Dim(colour, 0.84f), Matter.Plain, 0.15f);
            }
            _to.Block(l, y + tall - 0.5f, m - 0.6f, r - l, 1, 1.2f, Dim(colour, 1.15f), Matter.Plain, 0.3f);
            foreach (float side in new[] { x, x + w })
            {
                int n = side == x ? -1 : 1;
                int a1 = _to.Add(side, y, z, n, 0, 0, 0, 0, wall, Matter.Plain, 0.8f), a2 = _to.Add(side, y, z + d, n, 0, 0, 0, 0, wall, Matter.Plain, 0.8f), a3 = _to.Add(side, y + tall, m, n, 0, 0, 0, 0, wall, Matter.Plain, 0.8f);
                _to.Triangle(a1, a2, a3);
            }
        }

        private void Opening(float x, float y, float z, float w, float tall)
        {
            _to.Block(x - 0.35f, y - 0.3f, z - 0.5f, w + 0.7f, tall + 0.65f, 0.75f, s_planks[1], Matter.Plain, 0.15f);
            _to.Flat(x, y + tall, z + 0.3f, (w, 0, 0), (0, -tall, 0), (0, 0, w, tall), 0xFF18100C, Matter.Dark, 0.6f);
        }

        private void House(float x, float z, float w, float d, float tall, float roof, uint colour, bool door)
        {
            uint wall = Hex(0xF0E2C4);
            _to.Block(x - 0.3f, -0.5f, z - 0.3f, w + 0.6f, 1.5f, d + 0.6f, Hex(0x9C9484), Matter.Plain, 0.3f);
            _to.Block(x, 0, z, w, tall, d, wall, Matter.Plain, 0.2f);
            foreach (float side in new[] { x - 0.1f, x + w - 0.7f }) _to.Block(side, 0.8f, z + d - 0.6f, 0.8f, tall - 0.8f, 0.8f, s_planks[2], Matter.Plain, 0.1f);
            if (door) Opening(x + w / 2 - 1.2f, 0.9f, z + d, 2.4f, 4.2f);
            for (int i = 0; i < 2; i++) Opening(x + (i == 0 ? 1.2f : w - 2.8f), 3, z + d, 1.6f, 1.9f);
            Roof(x, tall, z, w, roof, d, colour, wall);
        }

        private void Town(float x, float z, uint h)
        {
            uint red = Hex(0xD0503C), blue = Hex(0x4C7CC8);
            House(x - 2.2f, z - 0.5f, 10.4f, 6.6f, 9, 4.6f, red, true);
            House(x + 10.4f, z + 1.2f, 7.8f, 5.8f, 7.6f, 3.8f, blue, false);
            House(x + 5.2f, z + 9.4f, 9.6f, 5.6f, 7.4f, 3.8f, red, true);
            _to.Block(x - 0.4f, 11.5f, z + 0.9f, 1.6f, 4.4f, 1.6f, Hex(0x9C8C80), Matter.Plain, 0.2f);
            _to.Blob(x + 17.4f, 2.6f, z + 11.4f, 1.9f, 2.5f, 1.9f, s_leaves[4], s_leaves[1], Matter.Leaves, (int)(h & 255), 0.1f, 9, 5, -0.8f);
            _to.Blob(x + 1.2f, 1.6f, z + 12.4f, 1.6f, 1.7f, 1.5f, s_leaves[3], s_leaves[1], Matter.Leaves, (int)(h >> 8 & 255), 0.1f, 9, 5, -0.8f);
        }

        private void Temple(float x, float z)
        {
            uint stone = Hex(0xE4E0E4), low = Hex(0xB8B4BE), dark = Hex(0x8C8A98), roof = Hex(0x8E9CC0);
            _to.Block(x - 1.4f, -0.5f, z + 1.4f, 18.8f, 1.7f, 14.4f, dark, Matter.Plain, 0.3f);
            _to.Block(x - 0.4f, 1, z + 2.2f, 16.8f, 1.2f, 12, low, Matter.Plain, 0.3f);
            // the hall behind its pillars
            _to.Block(x + 1.4f, 2, z + 3, 13.2f, 9.6f, 5.6f, low, Matter.Plain, 0.2f);
            _to.Flat(x + 5.6f, 10.4f, z + 8.75f, (4.8f, 0, 0), (0, -8.3f, 0), (0, 0, 4.8f, 8.3f), 0xFF100C10, Matter.Dark, 0.5f);
            for (int i = 0; i < 4; i++)
            {
                float px = x + 1.1f + i * 4.6f, pz = z + 12;
                _to.Block(px - 1.4f, 2, pz - 1.4f, 2.8f, 0.8f, 2.8f, low, Matter.Plain, 0.2f);
                Pillar(px, 2.7f, pz, 1.05f, 8.6f, stone);
                _to.Block(px - 1.4f, 11, pz - 1.4f, 2.8f, 0.8f, 2.8f, stone, Matter.Plain, 0.2f);
            }
            _to.Block(x - 0.6f, 11.7f, z + 2.6f, 17.2f, 1.7f, 11, stone, Matter.Plain, 0.3f);
            // its gable looks to the front
            float l = x - 1.3f, r = x + 17.3f, f = z + 14.2f, b = z + 2.2f, y = 13.3f, m = x + 8, tall = 4.8f;
            int a1 = _to.Add(l + 0.8f, y, f - 0.6f, 0, 0, 1, 0, 0, stone, Matter.Plain, 0.9f), a2 = _to.Add(r - 0.8f, y, f - 0.6f, 0, 0, 1, 0, 0, stone, Matter.Plain, 0.9f), a3 = _to.Add(m, y + tall - 0.3f, f - 0.6f, 0, 0, 1, 0, 0, stone, Matter.Plain, 1);
            _to.Triangle(a1, a2, a3);
            _to.Flat(l, y, b, (m - l, tall, 0), (0, 0, f - b), (0, 0, 8, 13), roof, Matter.Plain, 1, 1, 0.1f);
            _to.Flat(m, y + tall, b, (r - m, -tall, 0), (0, 0, f - b), (0, 0, 8, 13), roof, Matter.Plain, 1, 1, 0.1f);
            _to.Flat(l, y, f, (m - l, tall, 0), (0, -1.1f, 0), (0, 0, 8, 1), stone, Matter.Plain);
            _to.Flat(m, y + tall, f, (r - m, -tall, 0), (0, -1.1f, 0), (0, 0, 8, 1), stone, Matter.Plain);
            _to.Block(m - 0.5f, y + tall - 0.5f, b, 1, 1, f - b, Dim(roof, 1.15f), Matter.Plain, 0.3f);
        }

        private void Pillar(float x, float y, float z, float r, float tall, uint colour)
        {
            const int around = 8;
            int first = _to.Corners.Count;
            for (int i = 0; i <= around; i++)
            {
                float a = i * MathF.Tau / around, nx = MathF.Cos(a), nz = MathF.Sin(a);
                _to.Add(x + nx * r * 0.86f, y + tall, z + nz * r * 0.86f, nx, 0, nz, 0, 0, colour, Matter.Plain, 0.85f);
                _to.Add(x + nx * r, y, z + nz * r, nx, 0, nz, 0, 0, colour, Matter.Plain, 0.65f);
            }
            for (int i = 0; i < around; i++) _to.Square(first + i * 2, first + i * 2 + 2, first + i * 2 + 1, first + i * 2 + 3);
        }
    }
}
