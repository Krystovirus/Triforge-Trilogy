using System.Collections.Concurrent;
using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda2.Art;

/// <summary>The kinds of land of the map, in the cartridge's own numbers.</summary>
public enum Land : byte { Town, Cave, Palace, Bridge, Desert, Grass, Forest, Swamp, Graves, Road, Lava, Mountain, Water, Shallows, Rock, Spider }

/// <summary>
/// The map Link walks on between two places, painted anew: the cartridge says which land is on each of its squares, and coasts that wind, mountains
/// one before the other, woods, roads and roofs are worked out here. Painted by pieces, as the view comes to them, and kept.
/// </summary>
internal sealed partial class WorldArt
{
    public const int Across = 64, Down = 75, Square = 16;
    private const int Piece = 64;

    private readonly Land[] _land, _ground = new Land[Across * Down];
    private readonly ConcurrentDictionary<int, uint[]> _pieces = new();
    private Task _ahead = Task.CompletedTask;
    private readonly byte[] _prg;
    private readonly int _seed;

    /// <summary>Another number when a square changed.</summary>
    public int Version { get; private init; }

    /// <summary>Which of the game's four it is: 0 the west, 1 its mountain, 2 the east, 3 the island of the maze.</summary>
    public int Id { get; init; }

    /// <param name="at">where the map begins in the cartridge's program: runs of squares, how many less one and which land</param>
    public WorldArt(byte[] prg, int at, int seed) : this(prg, Read(prg.AsSpan(at))!, seed) { }

    private WorldArt(byte[] prg, Land[] land, int seed)
    {
        (_prg, _seed, _land) = (prg, seed, land);
        FindGround();
    }

    /// <summary>The size the game keeps the map it is on with, in its own memory.</summary>
    public const int Kept = 0x380;

    private static Land[]? Read(ReadOnlySpan<byte> from)
    {
        var land = new Land[Across * Down];
        int n = 0;
        for (int at = 0; n < land.Length && at < from.Length; at++)
            for (int k = from[at] >> 4; k >= 0 && n < land.Length; k--)
                land[n++] = (Land)(from[at] & 15);
        return n == land.Length ? land : null;
    }

    private byte[] _taken = [];

    /// <summary>The map as the game has it now: a stone broken, a palace turned to stone, a town found. This one while nothing is another; else a new one, with what is painted of it far from there.</summary>
    public WorldArt Now(ReadOnlySpan<byte> kept)
    {
        if (kept.SequenceEqual(_taken)) return this;
        _taken = kept.ToArray();
        if (Read(kept) is not { } land) return this;
        var other = new List<int>();
        for (int i = 0; i < land.Length; i++) if (land[i] != _land[i]) other.Add(i);
        // (many: it is not this map, another is being brought in)
        if (other.Count is 0 or > 64) return this;
        var made = new WorldArt(_prg, land, _seed) { Id = Id, Version = Version + 1, _taken = _taken };
        for (int i = 0; i < land.Length; i++) if (land[i] == _land[i] && made._ground[i] != _ground[i]) other.Add(i);
        foreach (var (key, piece) in _pieces)
        {
            int px = (key & 1023) - 512, py = (key >> 10) - 64;
            bool near = false;
            foreach (int i in other)
                near |= Math.Abs((i % Across + 0.5f) * Square - (px + 0.5f) * Piece) < Piece / 2 + Square * 3 && Math.Abs((i / Across + 0.5f) * Square - (py + 0.5f) * Piece) < Piece / 2 + Square * 3;
            if (!near) made._pieces[key] = piece;
        }
        foreach (var (key, shape) in _shapes)
            if (!other.Exists(i => Near((key & 1023) - 512, (key >> 10) - 64, i))) made._shapes[key] = shape;
        return made;
    }

    // Past the map's edges, what is there goes on.
    private Land At(int cx, int cy) => _land[Math.Clamp(cy, 0, Down - 1) * Across + Math.Clamp(cx, 0, Across - 1)];
    private Land GroundAt(int cx, int cy) => _ground[Math.Clamp(cy, 0, Down - 1) * Across + Math.Clamp(cx, 0, Across - 1)];

    public Land LandOf(int cx, int cy) => At(cx, cy);

    // What the ground is under a mountain, a wood, a roof: that of the nearest open land.
    private void FindGround()
    {
        var line = new Queue<int>();
        Array.Fill(_ground, (Land)255);
        for (int i = 0; i < _land.Length; i++)
            if (_land[i] is Land.Grass or Land.Desert or Land.Swamp or Land.Graves) { _ground[i] = _land[i]; line.Enqueue(i); }
        while (line.Count > 0)
        {
            int i = line.Dequeue(), x = i % Across, y = i / Across;
            foreach (var (dx, dy) in new[] { (1, 0), (-1, 0), (0, 1), (0, -1) })
                if ((uint)(x + dx) < Across && (uint)(y + dy) < Down && _ground[(y + dy) * Across + x + dx] == (Land)255)
                {
                    _ground[(y + dy) * Across + x + dx] = _ground[i];
                    line.Enqueue((y + dy) * Across + x + dx);
                }
        }
        for (int i = 0; i < _ground.Length; i++) if (_ground[i] == (Land)255) _ground[i] = Land.Desert;
    }

    // ---- the picture

    /// <summary>The land at that point of the world on the picture's first column and line, over all of it.</summary>
    public void Draw(ClassicPicture picture, int left, int top)
    {
        picture.Into = ClassicLayer.Ground;
        int x0 = (int)MathF.Floor(left / (float)Piece), y0 = (int)MathF.Floor(top / (float)Piece), x1 = (left + picture.Width - 1 - x0 * Piece) / Piece + x0, y1 = (top + picture.Height - 1 - y0 * Piece) / Piece + y0;
        if (_pieces.Count > 400) _pieces.Clear();
        Missing(x0, y0, x1, y1);
        // what is one piece past the picture is painted while it is not yet seen
        if (_ahead.IsCompleted && Lacks(x0 - 1, y0 - 1, x1 + 1, y1 + 1)) _ahead = Task.Run(() => Missing(x0 - 1, y0 - 1, x1 + 1, y1 + 1));
        for (int py = (int)MathF.Floor(top / (float)Piece); py * Piece < top + picture.Height; py++)
            for (int px = (int)MathF.Floor(left / (float)Piece); px * Piece < left + picture.Width; px++)
                picture.Lay(PieceAt(px, py), Piece, Piece, px * Piece - left - picture.Side, py * Piece - top);
    }

    private static int KeyOf(int px, int py) => (py + 64) * 1024 + px + 512;

    private bool Lacks(int x0, int y0, int x1, int y1)
    {
        for (int py = y0; py <= y1; py++) for (int px = x0; px <= x1; px++) if (!_pieces.ContainsKey(KeyOf(px, py))) return true;
        return false;
    }

    private void Missing(int x0, int y0, int x1, int y1)
    {
        if (!Lacks(x0, y0, x1, y1)) return;
        int wide = x1 - x0 + 1;
        Parallel.For(0, wide * (y1 - y0 + 1), i => PieceAt(x0 + i % wide, y0 + i / wide));
    }

    private uint[] PieceAt(int px, int py)
    {
        int key = KeyOf(px, py);
        if (_pieces.TryGetValue(key, out var made)) return made;
        made = new uint[Piece * Piece];
        for (int y = 0; y < Piece; y++)
            for (int x = 0; x < Piece; x++)
                made[y * Piece + x] = Point(px * Piece + x, py * Piece + y);
        return _pieces[key] = made;
    }

    /// <summary>A small picture of all of it, a point for each four of the world's.</summary>
    public ClassicImage Small(int step)
    {
        int w = Across * Square / step, h = Down * Square / step;
        var image = new ClassicImage(w, h, new uint[w * h]);
        Parallel.For(0, h, y =>
        {
            for (int x = 0; x < w; x++)
            {
                uint c = Point(x * step + step / 2, y * step + step / 2);
                image.Pixels[y * w + x] = c == WaterColour ? WaterOnMap(x * step, y * step) : c;
            }
        });
        return image;
    }

    private static uint WaterOnMap(int x, int y) => Noise(x / 23f, y / 7f, 91) > 0.6f ? Hex(0x4078D0) : Hex(0x3068C0);

    public static readonly uint WaterColour = Hex(0x3080D8), LavaColour = Hex(0xF07820);

    private static readonly uint[] s_leaves = [Hex(0x0C3018), Hex(0x185028), Hex(0x287038), Hex(0x409048), Hex(0x68B058), Hex(0x98D070)];
    private static readonly uint[] s_dead = [Hex(0x201828), Hex(0x383048), Hex(0x505060), Hex(0x707070), Hex(0x909080), Hex(0xB0B098)];
    private static readonly uint[] s_rock = [Hex(0x301C18), Hex(0x583020), Hex(0x805038), Hex(0xA87850), Hex(0xD0A070), Hex(0xF0D0A0), Hex(0xFFF4E0)];
    private static readonly uint[] s_stone = [Hex(0x282830), Hex(0x484850), Hex(0x707078), Hex(0x9898A0), Hex(0xC0C0C8), Hex(0xE8E8F0)];

    // Which land a point is of: the squares' straight edges bent, for a coast, a wood's edge, a path.
    private (Land What, float X, float Y) Bent(int wx, int wy, float much)
    {
        float x = wx + (Noise(wx / 9f, wy / 9f, 101 + _seed) - 0.5f) * much * 2 + (Noise(wx / 3.3f, wy / 3.3f, 103) - 0.5f) * much * 0.7f;
        float y = wy + (Noise(wx / 9f, wy / 9f, 102 + _seed) - 0.5f) * much * 2 + (Noise(wx / 3.3f, wy / 3.3f, 104) - 0.5f) * much * 0.7f;
        return (At((int)MathF.Floor(x / Square), (int)MathF.Floor(y / Square)), x, y);
    }

    /// <summary>There is water at that point: 0 none, 1 where the boots walk, 2 deep.</summary>
    public int Water(int wx, int wy)
    {
        int found = 3;
        foreach (var (dx, dy) in new[] { (0, 0), (-4, -4), (3, -4), (-4, 3), (3, 3) })
        {
            var what = Bent(wx + dx, wy + dy, 4.5f).What;
            if (Point(wx + dx, wy + dy) != WaterColour) return 0;
            found = Math.Min(found, what == Land.Shallows ? 1 : 2);
        }
        return found == 3 ? 0 : found;
    }

    private uint Point(int wx, int wy)
    {
        int cx = (int)MathF.Floor(wx / (float)Square), cy = (int)MathF.Floor(wy / (float)Square);
        var own = At(cx, cy);
        // what stands on its own square
        uint stamp = own switch
        {
            Land.Town => Stamp(s_town, wx, wy), Land.Palace => Stamp(s_palace, wx, wy), Land.Cave => Stamp(s_cave, wx, wy), Land.Rock => Stamp(s_boulder, wx, wy),
            Land.Spider => Stamp(s_spider, wx, wy), _ => 0,
        };
        if (stamp != 0) return stamp;
        if (own == Land.Bridge) return Bridge(wx, wy, cx, cy);
        uint peak = Peak(wx, wy);
        if (peak != 0) return peak;
        if (own == Land.Forest || At(cx, (wy + 8) >> 4) == Land.Forest || At(cx, (wy - 8) >> 4) == Land.Forest || At((wx + 8) >> 4, cy) == Land.Forest || At((wx - 8) >> 4, cy) == Land.Forest)
        {
            uint tree = Wood(wx, wy);
            if (tree != 0) return tree;
        }
        var (what, bx, by) = Bent(wx, wy, 4.5f);
        if (what is Land.Water or Land.Shallows) return WaterColour;
        // the coast: a strip of sand by the water, a dark line where the land falls to it
        for (int n = 1; n <= 4; n++)
            if (Bent(wx, wy + n, 4.5f).What is Land.Water or Land.Shallows || Bent(wx + n, wy, 4.5f).What is Land.Water or Land.Shallows
                || Bent(wx - n, wy, 4.5f).What is Land.Water or Land.Shallows || Bent(wx, wy - n, 4.5f).What is Land.Water or Land.Shallows)
                return n == 1 ? Hex(0xA08048) : n < 4 ? Hex(0xE8D098) : Hex(0xD0B478);
        if (what == Land.Road)
        {
            // worn earth, a little darker at its sides
            float fx = bx / Square - MathF.Floor(bx / Square), fy = by / Square - MathF.Floor(by / Square);
            int rx = (int)MathF.Floor(bx / Square), ry = (int)MathF.Floor(by / Square);
            bool Goes(int dx, int dy) => At(rx + dx, ry + dy) is Land.Road or Land.Bridge or Land.Town or Land.Palace or Land.Cave;
            float side = 1;
            if (!Goes(-1, 0)) side = Math.Min(side, fx * 16);
            if (!Goes(1, 0)) side = Math.Min(side, (1 - fx) * 16);
            if (!Goes(0, -1)) side = Math.Min(side, fy * 16);
            if (!Goes(0, 1)) side = Math.Min(side, (1 - fy) * 16);
            if (side > 0.9f || side >= 1)
            {
                uint h = Chance(wx, wy, 111);
                return side < 1.6f && side < 1 ? Hex(0xA87840) : (h & 63) == 0 ? Hex(0xA87840) : (h & 63) == 1 ? Hex(0xF0D8A0) : Noise(wx / 8f, wy / 5f, 112) > 0.62f ? Hex(0xE0BC80) : Hex(0xD0A868);
            }
            return Hex(0xA87840);
        }
        if (what == Land.Lava)
        {
            float v = Noise(wx / 6f, wy / 5f, 121) * 0.6f + Noise(wx / 2.4f, wy / 2.1f, 122) * 0.4f;
            return v > 0.62f ? Hex(0xFFD860) : v > 0.48f ? LavaColour : v > 0.36f ? Hex(0xC84018) : Hex(0x581810);
        }
        if (what == Land.Mountain)      // between two peaks, their scree
            return s_rock[Math.Clamp((int)(Noise(wx / 3f, wy / 2.5f, 155) * 3.4f), 0, 2)];
        uint c = Open(wx, wy, what is Land.Grass or Land.Desert or Land.Swamp or Land.Graves ? what : GroundAt((int)MathF.Floor(bx / Square), (int)MathF.Floor(by / Square)));
        // the shade a mountain or a wood throws to its right
        for (int n = 1; n <= 4; n++)
            if (Peak(wx - n, wy - 1) != 0 || At((int)MathF.Floor((wx - n) / 16f), cy) == Land.Forest && Bent(wx - n, wy, 4.5f).What == Land.Forest) return Dim(c, 0.74f + n * 0.05f);
        return c;
    }

    // ---- the open land

    private static readonly string[] s_tuft = ["d..d..d", ".d.d.d.", ".dd.dd."], s_flower = [".s...", "sys..", ".s.d."], s_pebble = [".ll..", "ldds.", ".ss.."], s_reed = ["..d.d..", ".d.d.d.", ".d.d.d.", "ddddddd"],
        s_grave = [".kkk.", "klllk", "klmlk", "kmmmk", "kmmmk"];

    private static uint Open(int wx, int wy, Land land)
    {
        var (baseC, light, dark, speck) = land switch
        {
            Land.Grass => (Hex(0x80C870), Hex(0x98D880), Hex(0x60A858), Hex(0xE8F8D0)),
            Land.Swamp => (Hex(0x688858), Hex(0x809868), Hex(0x486848), Hex(0x384838)),
            Land.Graves => (Hex(0xA8A090), Hex(0xBCB4A0), Hex(0x888070), Hex(0x686058)),
            _ => (Hex(0xE0C080), Hex(0xF0D498), Hex(0xC09858), Hex(0xA07840)),
        };
        float broad = Noise(wx / 41f, wy / 31f, 131) * 0.65f + Noise(wx / 11f, wy / 9f, 132) * 0.35f;
        uint c = broad > 0.62f ? light : baseC;
        if (land == Land.Desert)
        {
            float wave = MathF.Sin(wy * 0.5f + Noise(wx / 21f, wy / 17f, 133) * 10);
            if (wave > 0.86f) return dark;
            return wave < -0.75f ? light : c;
        }
        if (land == Land.Swamp && Noise(wx / 9f, wy / 5f, 134) > 0.66f)
            return Noise(wx / 9f, wy / 5f, 134) > 0.72f ? Hex(0x305868) : dark;
        int sx = land == Land.Graves ? 16 : 13, sy = land == Land.Graves ? 14 : 11;
        int cx = (int)MathF.Floor(wx / (float)sx), cy = (int)MathF.Floor(wy / (float)sy);
        uint h = Chance(cx, cy, 135);
        int px = wx - cx * sx - 1 - (int)(h >> 8 & 3), py = wy - cy * sy - 1 - (int)(h >> 12 & 3), kind = (int)(h & 31);
        var what = land switch { Land.Grass => kind < 13 ? s_tuft : kind == 13 ? s_flower : null, Land.Swamp => kind < 14 ? s_reed : null, _ => kind < 11 ? s_grave : kind < 15 ? s_pebble : null };
        char p = what != null && (uint)py < (uint)what.Length && (uint)px < (uint)what[py].Length ? what[py][px] : '.';
        return p switch { 'd' => dark, 'l' => land == Land.Graves ? Hex(0xD8D8D8) : light, 's' => speck, 'y' => Hex(0xF8D840), 'k' => Hex(0x404048), 'm' => Hex(0x9898A0), _ => c };
    }

    // ---- woods and mountains

    private uint Wood(int wx, int wy)
    {
        uint best = 0; float bestY = -1e9f;
        int row = (int)MathF.Floor(wy / 9f);
        for (int r = row - 1; r <= row + 1; r++)
        {
            int shift = (r & 1) * 7, c = (int)MathF.Floor((wx + shift) / 14f);
            for (int q = c - 1; q <= c + 1; q++)
            {
                uint h = Chance(q, r, 141);
                float mx = q * 14 - shift + 7 + (h >> 4 & 3) - 1.5f, my = r * 9 + 5 + (h >> 6 & 3) - 1.5f, size = 7.6f + (h >> 8 & 1);
                if (At((int)MathF.Floor(mx / 16), (int)MathF.Floor(my / 16)) != Land.Forest) continue;
                float dx = (wx - mx) / size, dy = (wy - my) / (size * 0.92f), d = dx * dx + dy * dy;
                if (d > 1 || my < bestY) continue;
                bestY = my;
                float light = -dx * 0.55f - dy * 0.75f + (1 - d) * 0.5f + (Noise(wx / 2.1f, wy / 1.8f, 142) - 0.5f) * 1.2f;
                var tones = (h & 127) == 1 ? s_dead : s_leaves;
                best = d > 0.85f ? tones[0] : tones[Math.Clamp((int)MathF.Round(2.4f + light * 1.9f), 1, 5)];
            }
        }
        return best;
    }

    // The mountains: a peak on each of their squares, those nearer before those behind, lit on the left.
    private uint Peak(int wx, int wy)
    {
        int col = (int)MathF.Floor(wx / 16f), row = (int)MathF.Floor(wy / 16f);
        for (int r = row + 1; r >= row; r--)
        {
            uint best = 0; float nearest = 1e9f;
            for (int c = col - 1; c <= col + 1; c++)
            {
                if (At(c, r) != Land.Mountain) continue;
                uint h = Chance(c, r, 151 + _seed);
                float mx = c * 16 + 8 + (h & 7) - 3.5f, foot = r * 16 + 15.5f, tall = 21 + (h >> 4 & 7), half = 11.5f + (h >> 8 & 1);
                float up = foot - wy, k = 1 - up / tall;
                if (up < 0 || k < 0) continue;
                float ragged = (Noise(wx / 2.5f, wy / 2.5f, 152) - 0.5f) * 2.4f, dx = wx - mx, side = half * k + ragged * 0.6f;
                if (MathF.Abs(dx) > side || side - MathF.Abs(dx) > nearest && best != 0) continue;
                nearest = side - MathF.Abs(dx);
                float ridge = mx + (Noise(wy / 4f, c * 7 + r, 153) - 0.5f) * 7;
                bool lit = wx < ridge;
                float fold = Noise(wx / 3.2f + wy / 5f, wy / 6f, 154);
                int tone = lit ? (fold > 0.6f ? 5 : fold > 0.3f ? 4 : 3) : fold > 0.62f ? 2 : fold > 0.2f ? 1 : 0;
                if (k < 0.22f) tone = lit ? 6 : 4;
                if (MathF.Abs(dx) > side - 1) tone = 0;
                best = s_rock[tone];
            }
            if (best != 0) return best;
        }
        return 0;
    }

    // ---- what men built

    private uint Bridge(int wx, int wy, int cx, int cy)
    {
        bool along = At(cx - 1, cy) is not (Land.Water or Land.Shallows or Land.Mountain) || At(cx + 1, cy) is not (Land.Water or Land.Shallows or Land.Mountain);
        int across = along ? wy & 15 : wx & 15, plank = (along ? wx : wy) & 3;
        if (across is < 2 or > 13) return WaterColour;
        if (across is 2 or 13) return Hex(0x503018);
        if (across is 3 or 12) return Hex(0xD8A868);
        return plank == 3 ? Hex(0x583418) : plank == 0 ? Hex(0xC89058) : Hex(0xA87040);
    }

    private uint Stamp(string[] stamp, int wx, int wy)
    {
        char p = stamp[wy & 15][wx & 15];
        return p switch
        {
            'k' => Hex(0x201820), 'r' => Hex(0xC84838), 'R' => Hex(0x882820), 'o' => Hex(0xF08868), 'w' => Hex(0xF0E0C0), 'W' => Hex(0xC8A888), 'd' => Hex(0x583828), 'y' => Hex(0xF8D868),
            's' => s_stone[3], 'S' => s_stone[1], 't' => s_stone[2], 'l' => s_stone[4], 'L' => s_stone[5], 'b' => Hex(0x0C0810), 'a' => s_rock[3], 'A' => s_rock[2], 'e' => s_rock[4], 'm' => s_rock[1],
            'c' => Hex(0x3860A8), 'C' => Hex(0x70A0E0), _ => 0,
        };
    }

    private static readonly string[] s_town =
    [
        "................", "....kk..........", "...krrk....kk...", "..krorrk..kcck..", ".krorrrRkkcCcck.", "krorrrrRRkCccckk", "kkkkkkkkkkkkkkkk", ".kwwwwWk.kwwWk..",
        ".kwyWdWk.kydWk..", ".kwwWdWkkkwdWk..", ".kkkkkkkkokkkk..", "...kroorrrRk....", "...kkkkkkkkk....", "...kwwyWdWk.....", "...kwwwWdWk.....", "...kkkkkkkk.....",
    ];
    private static readonly string[] s_palace =
    [
        ".......kk.......", ".....kkLlkk.....", "...kkLllssskk...", ".kkLlllssstttkk.", "kLLllllsssttttSk", "kkkkkkkkkkkkkkkk", ".kLsSkkLsSkLsSk.", ".kLsSbbLsSbLsSk.",
        ".kLsSbbLsSbLsSk.", ".kLsSbbLsSbLsSk.", ".kLsSbbLsSbLsSk.", ".kLsSbbLsSbLsSk.", "kkkkkkkkkkkkkkkk", "kLLlllssssttttSk", "kLlllsssstttSSSk", "kkkkkkkkkkkkkkkk",
    ];
    private static readonly string[] s_cave =
    [
        "................", "......kkkk......", "....kkeeaakk....", "...keeaaaaAAk...", "..keeakkkkAAAk..", ".keeakbbbbkAAk..", ".keakbbbbbbkAAk.", "keeakbbbbbbkAAmk",
        "keakbbbbbbbbkAmk", "keakbbbbbbbbkAmk", "keakbbbbbbbbkAmk", "keakbbbbbbbbkAmk", "keakbbbbbbbbkAmk", "kaakbbbbbbbbkmmk", "kkkkbbbbbbbbkkkk", "................",
    ];
    private static readonly string[] s_boulder =
    [
        "................", ".....kkkkkk.....", "...kkeeeaaakk...", "..keeeeaaaaAAk..", ".keeeaaaaaaAAAk.", ".keeaaaaaaAAAmk.", "keeaaaaaaaaAAmmk", "keaaaAAaaaaAAmmk",
        "keaaaaaaAaaAAmmk", "kaaaaaaaaAAAAmmk", "kaaaAaaaaAAAmmmk", ".kaaaaaAAAAmmmk.", ".kAAAAAAAAmmmmk.", "..kkAAAAmmmmkk..", "....kkkkkkkk....", "................",
    ];
    private static readonly string[] s_spider =
    [
        "................", ".kk..........kk.", "k..k.kkkkkk.k..k", "...kkcccccckk...", ".kkkcCCcccccckk.", "k.kcCCcccccccckk", "..kccccccccccc.k", ".kkcyycccyyccckk",
        "k.kcykcccykccck.", "..kcccccccccck.k", ".kkkcckkkkccckk.", "k..kkccccccckk.k", "...k.kkkkkkk.k..", "..kk..k..k..kk..", ".k...kk..kk...k.", "................",
    ];
}
