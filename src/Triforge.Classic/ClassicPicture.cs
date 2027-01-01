namespace Triforge.Classic;

/// <summary>What a point of the picture is of. Sky: what is far behind a place seen from its side.</summary>
public enum ClassicLayer : byte { None, Ground, Being, Fire, Sign, Sky }

/// <summary>
/// The picture a game draws into: the NES's 256 x 240, with as many columns more on each side as the player's screen has the
/// room for. Column 0 is the NES's own first one: the sides are at negative columns and from 256.
/// </summary>
public sealed class ClassicPicture
{
    public const int NesWidth = 256, NesHeight = 240;

    /// <summary>Columns more on each side.</summary>
    public int Side { get; private set; }
    public int Width => NesWidth + 2 * Side;
    public int Height => NesHeight;
    /// <summary>The colours, line by line: 0xAABBGGRR, as a texture takes them.</summary>
    public uint[] Pixels { get; private set; } = new uint[NesWidth * NesHeight];

    /// <summary>What is being drawn: each is kept apart until <see cref="Finish"/>.</summary>
    public ClassicLayer Into { get; set; } = ClassicLayer.Ground;
    /// <summary>What drew each point of the finished picture.</summary>
    public ClassicLayer[] Layers { get; private set; } = new ClassicLayer[NesWidth * NesHeight];
    /// <summary>The creatures and the things alone, as they show; 0: none there.</summary>
    public uint[] Beings { get; private set; } = new uint[NesWidth * NesHeight];
    /// <summary>Where the NES's first point is in the world: the stone's grain stays on it as the picture goes along.</summary>
    public int WorldX { get; set; }
    public int WorldY { get; set; }
    private bool[] _plain = new bool[NesWidth * NesHeight];   // drawn from the original's own tiles: to be given its grain and its edges
    private uint[] _flat = new uint[NesWidth * NesHeight];
    private uint[] _signs = new uint[NesWidth * NesHeight];   // the counters and the texts
    private bool[] _shape = new bool[NesWidth * NesHeight];
    /// <summary>The creatures are given a relief and an outline, the counters a shade: the new pictures' look.</summary>
    public bool Modern { get; set; }

    // ---- the creatures one by one, for a world in three dimensions

    /// <summary>The creatures are kept apart too (<see cref="Cards"/>).</summary>
    public bool KeepCards { get; set; }
    public readonly List<ClassicCard> Cards = new();
    private ClassicCard? _standing, _loose;

    /// <summary>What is drawn until <see cref="Stood"/> is one creature, and stands on that line of the picture (null: where its picture ends); <paramref name="cut"/>: nothing of it shows from that line on.</summary>
    public void Stands(float? foot, int cut = int.MaxValue, bool lies = false, float deep = 0)
    {
        if (!KeepCards) return;
        _loose = null;
        Cards.Add(_standing = new ClassicCard { Foot = foot, Cut = cut, Lies = lies, Deep = deep });
    }

    /// <summary>A creature is being drawn, apart from the others.</summary>
    public bool OneStands => KeepCards && _standing != null && _loose == null;

    public void Stood() => _standing = _loose = null;

    private void EndLoose()
    {
        if (_loose != null) _standing = _loose = null;
    }

    private void MakeCards()
    {
        foreach (var card in Cards)
        {
            int left = Width, right = -1, top = Height, bottom = -1;
            foreach (var (at, _) in card.Points)
            {
                int x = at % Width, y = at / Width;
                (left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
            }
            if (right < 0) continue;
            left--; top--;
            int w = right - left + 2, h = bottom - top + 2;
            var of = new uint[w * h];
            foreach (var (at, c) in card.Points)
                if (at / Width < card.Cut) of[(at / Width - top) * w + at % Width - left] = c;
            if (Modern && !card.Burns)
            {
                var part = new bool[of.Length];
                for (int i = 0; i < part.Length; i++) part[i] = of[i] != 0;
                var made = Rounded(of, part, w, h);
                for (int i = 0; i < made.Length; i++) if (made[i] != 0) of[i] = made[i];
            }
            (card.Pixels, card.Width, card.Height) = (of, w, h);
            card.X = left - Side;
            card.FootZ = card.Foot ?? bottom + 1;
            card.Rise = card.FootZ - (bottom + 2);
        }
        Cards.RemoveAll(c => c.Width == 0);
    }

    /// <summary>The counters and the texts alone, over nothing (0: nothing there), as they show over the world; above <paramref name="curtain"/> the picture as it is, its dark a little thin.</summary>
    public void OverWorld(uint[] to, int curtain)
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                int at = y * Width + x;
                uint c = y < curtain ? Layers[at] == ClassicLayer.None || Pixels[at] == 0xFF000000 ? 0xEE000000 : Pixels[at] : _signs[at] is not (0 or 0xFF000000) ? _signs[at] : 0;
                if (c == 0 && y >= curtain)
                {
                    // a dark edge: read over any ground
                    bool Sign(int dx, int dy) => (uint)(x + dx) < (uint)Width && (uint)(y + dy) < (uint)Height && _signs[at + dy * Width + dx] is not (0 or 0xFF000000);
                    if (Sign(-1, 0) || Sign(1, 0) || Sign(0, -1) || Sign(0, 1) || Sign(-1, -1)) c = 0xB8000000;
                }
                to[at] = c;
            }
    }

    private int _left, _top, _right = NesWidth, _bottom = NesHeight;   // (in the picture's own columns)

    public void Shape(int side)
    {
        if (side == Side)
            return;
        Side = side;
        Pixels = new uint[Width * Height];
        Layers = new ClassicLayer[Pixels.Length];
        Beings = new uint[Pixels.Length];
        _signs = new uint[Pixels.Length];
        _shape = new bool[Pixels.Length];
        _plain = new bool[Pixels.Length];
        _flat = new uint[Pixels.Length];
        Unclip();
    }

    /// <summary>Nothing is drawn outside that rectangle (the NES's columns) until <see cref="Unclip"/>.</summary>
    public void Clip(int x, int y, int width, int height)
    {
        _left = Math.Clamp(x + Side, 0, Width);
        _right = Math.Clamp(x + Side + width, 0, Width);
        _top = Math.Clamp(y, 0, Height);
        _bottom = Math.Clamp(y + height, 0, Height);
    }

    public void Unclip() => (_left, _top, _right, _bottom) = (0, 0, Width, Height);

    /// <summary>One colour everywhere in the clip.</summary>
    public void Fill(uint argb)
    {
        for (int y = _top; y < _bottom && _right > _left; y++)
        {
            Pixels.AsSpan(y * Width + _left, _right - _left).Fill(Swapped(argb));
            Layers.AsSpan(y * Width + _left, _right - _left).Fill(ClassicLayer.None);
            Beings.AsSpan(y * Width + _left, _right - _left).Clear();
            _signs.AsSpan(y * Width + _left, _right - _left).Clear();
            _plain.AsSpan(y * Width + _left, _right - _left).Clear();
        }
    }

    /// <summary>
    /// A part of a sheet of points (0 to 3, colours of a palette of four, as 0xAARRGGBB). Colour 0 shows what is under it,
    /// unless <paramref name="solid"/>.
    /// </summary>
    public void Draw(byte[] points, int stride, int fromX, int fromY, int width, int height, int x, int y,
        ReadOnlySpan<uint> palette, bool flipX, bool flipY, bool solid)
    {
        EndLoose();
        x += Side;
        int first = Math.Max(0, _left - x), last = Math.Min(width, _right - x);
        Span<uint> colours = stackalloc uint[4];
        for (int i = 0; i < 4; i++)
            colours[i] = Swapped(palette[i]);
        for (int j = Math.Max(0, _top - y); j < height && y + j < _bottom; j++)
        {
            int row = (fromY + (flipY ? height - 1 - j : j)) * stride, to = (y + j) * Width + x;
            if (row < 0 || row + stride > points.Length)
                continue;
            for (int i = first; i < last; i++)
            {
                int at = fromX + (flipX ? width - 1 - i : i);
                if ((uint)at >= (uint)stride)
                    continue;
                int p = points[row + at];
                if (p != 0 || solid)
                    Put(to + i, colours[p], true);
            }
        }
    }

    /// <summary>A picture ready made (0xAABBGGRR, 0: nothing there), as it is.</summary>
    public void Lay(uint[] picture, int width, int height, int x, int y, bool grey = false)
    {
        EndLoose();
        x += Side;
        int first = Math.Max(0, _left - x), last = Math.Min(width, _right - x);
        for (int j = Math.Max(0, _top - y); j < height && y + j < _bottom; j++)
            for (int i = first; i < last; i++)
            {
                uint c = picture[j * width + i];
                if (c == 0) continue;
                if (grey) { uint light = ((c & 255) * 77 + (c >> 8 & 255) * 150 + (c >> 16 & 255) * 29) >> 8; c = 0xFF000000 | light << 16 | light << 8 | light; }
                Put((y + j) * Width + x + i, c, false);
            }
    }

    /// <summary>A point of <see cref="Into"/>, at that place of the picture (its own columns); <paramref name="plain"/>: of the original's flat tiles, to be grained.</summary>
    public void Put(int at, uint c, bool plain)
    {
        switch (Into)
        {
            case ClassicLayer.Being or ClassicLayer.Fire:
                if (KeepCards)
                {
                    if (_standing == null) Cards.Add(_standing = _loose = new ClassicCard());
                    _standing.Points.Add((at, c));
                    _standing.Burns |= Into == ClassicLayer.Fire;
                }
                Beings[at] = c;
                Layers[at] = Into;
                break;
            case ClassicLayer.Sign:
                _signs[at] = c;
                break;
            default:
                Pixels[at] = c;
                Layers[at] = Into;
                Beings[at] = _signs[at] = 0;
                _plain[at] = plain;
                break;
        }
    }

    /// <summary>All of it is drawn: the creatures go on the ground, the counters on both.</summary>
    /// <param name="signsOnly">the world itself is shown otherwise: only what stands over it is made ready</param>
    public void Finish(bool signsOnly = false)
    {
        Stood();
        if (KeepCards) MakeCards();
        if (signsOnly) return;
        if (Modern)
        {
            Grain();
            Round();
        }
        int w = Width;
        for (int i = 0; i < Pixels.Length; i++)
            if (Beings[i] != 0) Pixels[i] = Beings[i];
        if (Modern)
            for (int y = 0; y < Height; y++)
                for (int x = 0; x < w; x++)
                {
                    // a dark edge around each sign: read over any ground
                    int at = y * w + x;
                    if (_signs[at] != 0 || Layers[at] == ClassicLayer.None) continue;
                    bool Sign(int dx, int dy) => (uint)(x + dx) < (uint)w && (uint)(y + dy) < (uint)Height && _signs[at + dy * w + dx] is not (0 or 0xFF000000);
                    if (Sign(-1, 0) || Sign(1, 0) || Sign(0, -1) || Sign(0, 1) || Sign(-1, -1)) { Pixels[at] = Paint.Dim(Pixels[at], 0.22f); Layers[at] = ClassicLayer.Sign; }
                }
        for (int i = 0; i < Pixels.Length; i++)
            if (_signs[i] != 0 && !(Modern && _signs[i] == 0xFF000000 && Layers[i] != ClassicLayer.None)) { Pixels[i] = _signs[i]; Layers[i] = ClassicLayer.Sign; Beings[i] = 0; }
    }

    private static readonly sbyte[] s_grain = MakeGrain();

    // 64 x 64 points of worn stone, the same at its two ends
    private static sbyte[] MakeGrain()
    {
        var g = new sbyte[64 * 64];
        for (int y = 0; y < 64; y++)
            for (int x = 0; x < 64; x++)
            {
                float Round(float size, int what)
                {
                    float fx = x / 64f, fy = y / 64f, n = 64 / size;
                    float A(float i, float j) => Paint.Noise(i * n, j * n, what);
                    return A(fx, fy) * (1 - fx) * (1 - fy) + A(fx + 1, fy) * fx * (1 - fy) + A(fx, fy + 1) * (1 - fx) * fy + A(fx + 1, fy + 1) * fx * fy;   // (its ends meet)
                }
                float v = (Round(9, 81) - 0.5f) * 1.5f + (Round(2.4f, 82) - 0.5f) * 1.5f;
                g[y * 64 + x] = (sbyte)(v > 0.42f ? 1 : v < -0.42f ? -1 : 0);
            }
        return g;
    }

    // The original's tiles: their flat colours softened and grained, the edges their lines draw lit from the upper left.
    private void Grain()
    {
        int w = Width, h = Height;
        Array.Copy(Pixels, _flat, Pixels.Length);
        uint last = 0;
        uint[] ramp = [];
        for (int y = 0; y < h; y++)
        {
            int grainY = (y + WorldY & 63) * 64;
            for (int x = 0; x < w; x++)
            {
                int at = y * w + x;
                if (!_plain[at]) continue;
                uint c = _flat[at];
                bool black = c == 0xFF000000;
                uint up = y > 0 ? _flat[at - w] : c, down = y < h - 1 ? _flat[at + w] : c, left = x > 0 ? _flat[at - 1] : c, right = x < w - 1 ? _flat[at + 1] : c;
                if (black)
                {
                    // a drawn line is the dark of its stone; the dark itself stays
                    uint near = up != c ? up : left != c ? left : down != c ? down : right != c ? right : c;
                    if (near == c) continue;
                    if (near != last) ramp = SoftRamp(last = near);
                    Pixels[at] = ramp[0];
                    continue;
                }
                if (c != last) ramp = SoftRamp(last = c);
                int tone = 3 + s_grain[grainY + (x - Side + WorldX & 63)], own = Light(c);
                if (up != c && Light(up) < own || left != c && Light(left) < own) tone++;
                if (down != c && Light(down) < own || right != c && Light(right) < own) tone--;
                Pixels[at] = ramp[Math.Clamp(tone, 1, 5)];
            }
        }
    }

    private static int Light(uint c) => (int)((c & 255) * 3 + (c >> 8 & 255) * 6 + (c >> 16 & 255));

    private static readonly Dictionary<uint, uint[]> s_soft = new();

    // The console's bare colours a little quieter, and closer tones than a creature's.
    private static uint[] SoftRamp(uint c)
    {
        if (s_soft.TryGetValue(c, out var ramp)) return ramp;
        int light = Light(c) / 10;
        uint grey = Paint.Rgb(light, light, light), quiet = Paint.Mix(c, grey, 0.24f);
        var wide = Paint.Ramp(quiet);
        ramp = new uint[Paint.Tones];
        for (int i = 0; i < ramp.Length; i++) ramp[i] = i == 0 ? wide[0] : Paint.Mix(quiet, wide[i], 0.62f);
        return s_soft[c] = ramp;
    }

    private static readonly Dictionary<uint, uint[]> s_ramps = new();

    private static uint[] RampOf(uint c)
    {
        if (!s_ramps.TryGetValue(c, out var ramp))
            s_ramps[c] = ramp = Paint.Ramp(c);
        return ramp;
    }

    // The creatures' flat colours get tones by their shape, lit from the upper left, and a thin dark outline around them.
    private void Round()
    {
        int w = Width, h = Height, left = w, right = -1, top = h, bottom = -1;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int at = y * w + x;
                if (_shape[at] = Beings[at] != 0 && Layers[at] == ClassicLayer.Being)
                    (left, right, top, bottom) = (Math.Min(left, x), Math.Max(right, x), Math.Min(top, y), Math.Max(bottom, y));
            }
        if (right < 0) return;
        (left, right, top, bottom) = (Math.Max(0, left - 1), Math.Min(w - 1, right + 1), Math.Max(0, top - 1), Math.Min(h - 1, bottom + 1));
        int rw = right - left + 1, rh = bottom - top + 1;
        var part = new bool[rw * rh];
        for (int y = 0; y < rh; y++)
            Array.Copy(_shape, (top + y) * w + left, part, y * rw, rw);
        var of = new uint[rw * rh];
        for (int y = 0; y < rh; y++)
            Array.Copy(Beings, (top + y) * w + left, of, y * rw, rw);
        var made = Rounded(of, part, rw, rh);
        for (int y = 0; y < rh; y++)
            for (int x = 0; x < rw; x++)
                if (made[y * rw + x] is not 0 and var c)
                {
                    int at = (top + y) * w + left + x;
                    Beings[at] = c;
                    Layers[at] = ClassicLayer.Being;
                }
    }

    // The same for a picture of its own: what changes of it (0: nothing there).
    private static uint[] Rounded(uint[] of, bool[] part, int rw, int rh)
    {
        var light = Paint.Relief(part, rw, rh, 5);
        var made = new uint[rw * rh];
        for (int y = 0; y < rh; y++)
            for (int x = 0; x < rw; x++)
            {
                int a = y * rw + x;
                bool In(int dx, int dy) => (uint)(x + dx) < (uint)rw && (uint)(y + dy) < (uint)rh && part[a + dy * rw + dx];
                if (!part[a])
                {
                    if (of[a] == 0 && (In(-1, 0) || In(1, 0) || In(0, -1) || In(0, 1)))
                    {
                        int from = In(0, -1) ? a - rw : In(0, 1) ? a + rw : In(-1, 0) ? a - 1 : a + 1;
                        made[a] = RampOf(of[from])[0];
                    }
                    continue;
                }
                uint c = of[a];
                // a fold where a colour meets another: darker under it, lighter over it
                float fold = In(0, -1) && of[a - rw] != c ? -0.7f : 0;
                if (In(0, 1) && of[a + rw] != c) fold += 0.35f;
                if (In(1, 0) && of[a + 1] != c) fold -= 0.3f;
                made[a] = RampOf(c)[Math.Clamp((int)MathF.Round(3.2f + light[a] * 2.2f + fold), 1, 6)];
            }
        return made;
    }

    /// <summary>What is drawn in these columns (the NES's), dimmed: <paramref name="keep"/> of 256 parts of its light stay.</summary>
    public void Dim(int x, int y, int width, int height, int keep)
    {
        for (int j = Math.Max(0, y); j < Math.Min(Height, y + height); j++)
            for (int i = Math.Max(0, x + Side); i < Math.Min(Width, x + Side + width); i++)
            {
                uint c = Pixels[j * Width + i];
                Pixels[j * Width + i] = 0xff000000 | ((c & 0xff00ff) * (uint)keep >> 8 & 0xff00ff) | ((c >> 8 & 0xff) * (uint)keep & 0xff00);
            }
    }

    /// <summary>A part of the picture in red alone, at that light (of 256).</summary>
    public void Redden(int x, int y, int width, int height, int light)
    {
        for (int j = Math.Max(0, y); j < Math.Min(Height, y + height); j++)
            for (int i = Math.Max(0, x + Side); i < Math.Min(Width, x + Side + width); i++)
            {
                uint c = Pixels[j * Width + i];
                uint grey = ((c & 0xff) * 77 + (c >> 8 & 0xff) * 150 + (c >> 16 & 0xff) * 29 >> 8) * (uint)light >> 8;
                Pixels[j * Width + i] = 0xff000000 | grey / 8 << 16 | grey / 5 << 8 | Math.Min(grey * 5 / 4, 255);
            }
    }

    private static uint Swapped(uint argb) => 0xff000000 | (argb & 0xff) << 16 | argb & 0xff00 | argb >> 16 & 0xff;
}
