using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda2.Art;

// The towns' houses, gates, rooms and what stands by them: the place's squares say where a wall, a window, a door, a roof is, and here each is built, of bricks,
// logs, plaster, tiles and planks. The colours are still those of the place (the strip under its picture), only the wood and the iron have their own.
internal sealed partial class SideForm
{
    private const float House = -25, Deep = 40, Overhang = 3.2f;

    /// <summary>It is of a town.</summary>
    public bool Town { get; init; }
    /// <summary>A room of it, under a roof.</summary>
    public bool Room { get; init; }

    private enum Of : byte { None, Brick, Stone, Log, Plaster }

    private static readonly uint[] s_wood = [Hex(0x2C1A10), Hex(0x4A2E1C), Hex(0x6A4428), Hex(0x8C5E38), Hex(0xAE7C4C), Hex(0xCCA070)];
    private static readonly uint s_iron = Hex(0x383840), s_gold = Hex(0xD8A838);

    // what a square is of

    private static bool IsRoof(int code) => code is 0x84 or 0x85 or 0xCF or 0xD0 or 0x57 or 0x58 or 0x52;
    private static bool IsHalf(int code) => code is 0x81 or 0x4F or 0x83 or 0xCE;
    private static bool IsGate(int code) => code is >= 0xC0 and <= 0xC3 or >= 0xC7 and <= 0xCA or 0xD6 or >= 0xE5 and <= 0xE8;

    private static Of MadeOf(int code) => code switch
    {
        0x80 or 0x81 or 0xCB or 0xCC or 0x8D or 0x8E or 0x8F or 0x90 => Of.Brick, 0x4E or 0x4F => Of.Stone, 0x82 or 0x83 => Of.Log, 0xCD or 0xCE => Of.Plaster, _ => Of.None,
    };

    private static bool IsOpening(int code) => code is 0x86 or 0x87 or 0x88 or 0xD1 or 0xD2 or 0x89 or 0x8A or 0x8B or 0x8C or 0x91;
    private static bool IsFurniture(int code) => code is >= 0x46 and <= 0x4D;
    private static bool IsWall(int code) => MadeOf(code) != Of.None || IsOpening(code) || IsFurniture(code);

    // What is built here is not drawn.
    private bool Built(int code) => Things[code] != Thing.None || Town && (IsWall(code) || IsRoof(code) || IsGate(code) || code is 0x42 or 0x45 or 0xE9 or 0xEA or 0x51 or 0x56 or 0x5A or >= 0x46 and <= 0x4D or 0xD3 or >= 0xD7 and <= 0xDD or 0xE3 or 0xE4);

    // (a window, a door is in the wall it is beside)
    private int WallCode(int c, int r)
    {
        int code = Code(c, r);
        if (MadeOf(code) != Of.None) return code;
        for (int n = 1; n < 6; n++)
        {
            if (MadeOf(Code(c - n, r)) != Of.None) return Code(c - n, r);
            if (MadeOf(Code(c + n, r)) != Of.None) return Code(c + n, r);
        }
        return 0xCD;
    }

    // ---- corners that take their colour from the place's

    private float _tones = Painted;
    private const float Painted = High + 12, Stony = High + 20;

    private int T(float x, float line, float z, float nx, float ny, float nz, int group, float tone, float light, float sky, float shine = 0.06f) =>
        _to.Add(x, High - line, z, nx, ny, nz, (group * 8 + Math.Clamp(tone, 0, 7)) * 4 + 2, _tones, Dim(0xFFFFFFFF, Math.Min(light, 1)), Matter.Picture, sky, 0, shine);

    private void Tinted(int first, int group, int tone)
    {
        for (int i = first; i < _to.Corners.Count; i++) { var c = _to.Corners[i]; (c.U, c.V) = ((group * 8 + tone) * 4 + 2, _tones); _to.Corners[i] = c; }
    }

    // (a box: its left, the line of its top, its back)
    private void Box(float x, float line, float z, float w, float h, float d, int group, int tone, float light, float edge = 0.5f)
    {
        int first = _to.Corners.Count;
        _to.Block(x, High - line - h, z, w, h, d, Dim(0xFFFFFFFF, light), Matter.Picture, edge, null, 0.08f, 0.75f);
        Tinted(first, group, tone);
    }

    private void Wood(float x, float line, float z, float w, float h, float d, int tone, float light = 1, float edge = 0.4f) =>
        _to.Block(x, High - line - h, z, w, h, d, Dim(s_wood[tone], light), Matter.Plain, edge, null, 0.08f, 0.75f);

    private void Plane((float X, float Line, float Z) a, (float X, float Line, float Z) b, (float X, float Line, float Z) c, (float X, float Line, float Z) d, int group, float tone, float light, float sky, float skyBelow = -1)
    {
        float ax = b.X - a.X, ay = a.Line - b.Line, az = b.Z - a.Z, bx = c.X - a.X, by = a.Line - c.Line, bz = c.Z - a.Z;
        float nx = by * az - bz * ay, ny = bz * ax - bx * az, nz = bx * ay - by * ax;
        if (skyBelow < 0) skyBelow = sky;
        _to.Square(T(a.X, a.Line, a.Z, nx, ny, nz, group, tone, light, sky), T(b.X, b.Line, b.Z, nx, ny, nz, group, tone, light, sky), T(c.X, c.Line, c.Z, nx, ny, nz, group, tone, light, skyBelow), T(d.X, d.Line, d.Z, nx, ny, nz, group, tone, light, skyBelow));
    }

    private uint GlassColour => _glass != 0 ? _glass : Room ? Hex(0xC4DCF4) : Hex(0x2C4868);

    private void Pane(float x, float line, float z, float w, float h) =>
        _to.Flat(x, High - line, z, (w, 0, 0), (0, -h, 0), (0, 0, w, h), GlassColour, Matter.Glass, 0.9f, 0.7f, 1);

    private void Dark(float x, float line, float z, float w, float h) =>
        _to.Flat(x, High - line, z, (w, 0, 0), (0, -h, 0), (0, 0, w, h), 0xFF100C0C, Matter.Dark, 0.4f);

    // ---- a square of a town

    private void Build(int c, int r)
    {
        int code = Code(c, r);
        if (!Built(code)) return;
        float x = c * Square, line = r * Square;
        uint h = Chance(c, r, 501);
        if (IsGate(code)) { _tones = Stony; Gate(c, r, code); _tones = Painted; return; }
        if (IsRoof(code)) { if (!IsRoof(Code(c, r + 1))) Roof(c, r); return; }
        if (IsWall(code))
        {
            if (MadeOf(WallCode(c, r)) == Of.Stone) _tones = Stony;
            if (code is not (0x8C or 0x91)) Wall(c, r);
            int over = Code(c, r - 1);
            switch (code)
            {
                case 0x87 or 0xD1: Window(x, line, 29, true, code == 0x87, h); break;
                case 0x86: if (over != 0x86) { int n = 1; while (Code(c, r + n) == 0x86) n++; Window(x, line, n * 16 - 1, false, false, h); } break;
                case 0x89: _tones = Painted; Door(x, line); break;
                case 0x8C: Doorway(x, line, c, r); break;
                case 0x8F or 0x8D: if (over == 0xCC && Code(c - 1, r) != 0x8F && Code(c - 1, r) != 0x8D) Hearth(x, line); break;
            }
            _tones = Painted;
            if (!IsFurniture(code)) return;
        }
        switch (code)
        {
            case 0xE9 or 0xEA: if (Code(c, r - 1) is not (0xE9 or 0xEA)) Floor(x, line); break;
            case 0x45: Bush(x, line, h); break;
            case 0x51: Rail(x, line); break;
            case 0x56: Bridge(x, line, h); break;
            case 0x5A: if (Code(c - 1, r) != 0x5A) Chimney(x, line, Code(c + 1, r) == 0x5A ? 32 : 16); break;
            case 0xDC: Cross(x, line, h); break;
            case 0xDD: GoldCross(x, line); break;
            case 0xE3: Sign(x, line); break;
            case 0xD7: Fountain(c, line); break;
            case 0x46 or 0x47 or 0x48: if (Code(c - 1, r) is not (0x46 or 0x47 or 0x48)) { int n = 1; while (Code(c + n, r) is 0x46 or 0x47 or 0x48) n++; Bench(x, line, n * 16); } break;
            case 0x4A: Chair(x, line, Code(c + 1, r) == 0x4C); break;
            case 0x4C: Table(x, line); break;
        }
    }

    // (a wall stands on that)
    private bool Grounded(int c, int r) => Is(c, r) == What.Solid || Code(c, r) is 0xE9 or 0xEA;

    // A floor of boards, from the front to the wall; a beam under their ends, and the dark of the cellar.
    private void Floor(float x, float line)
    {
        for (int i = 0; i < 3; i++)
        {
            uint h = Chance((int)x + i, 9, 641);
            float w = 16 / 3f, cut = -12 - (h & 15) * 1.1f;
            Wood(x + i * w + 0.12f, line, cut + 0.15f, w - 0.24f, 2.4f, Front + 1 - cut, 3 + (int)(h >> 4 & 1), 0.84f + (h >> 5 & 7) / 46f, 0.3f);
            Wood(x + i * w + 0.12f, line, _back, w - 0.24f, 2.4f, cut - _back - 0.15f, 3 + (int)(h >> 8 & 1), 0.80f + (h >> 9 & 7) / 46f, 0.3f);
        }
        Wood(x, line + 2.4f, Front - 5, 16, 5, 4.4f, 2, 0.9f, 0.6f);
        Wood(x + 5, line + 7.4f, Front - 5, 5, 40, 4, 1, 0.8f);
        _to.Flat(x, High - line - 7, Front - 9, (16, 0, 0), (0, -60, 0), (0, 0, 1, 1), Hex(0x2C2420), Matter.Plain, 0.4f, 0.1f);
    }

    // ---- walls

    private float Face(int c, int r) => !float.IsNaN(_faceNow) ? _faceNow : Code(c, r) is 0xCC or >= 0x8D and <= 0x90 ? -24 : Room ? -38 : House;

    private void Wall(int c, int r)
    {
        int code = Code(c, r), wall = WallCode(c, r), group = wall >> 6;
        var of = MadeOf(wall);
        float x0 = c * Square, line = r * Square, x1 = x0 + (IsHalf(code) ? 12 : Square), z = Face(c, r), back = Room ? z - 8 : z - Deep;
        bool Same(int oc, int or) => IsWall(Code(oc, or)) && Face(oc, or) >= z;
        bool L = !Same(c - 1, r) || IsHalf(Code(c - 1, r)), R = IsHalf(code) || !Same(c + 1, r), U = !Same(c, r - 1) && !IsRoof(Code(c, r - 1)) && !(Room && r <= 1);
        // (its corner is shaded a little at the foot, and under the roof)
        float SkyAt(float at) => Math.Min(1, 0.62f + (Grounded(c, r + 1) ? (line + 16 - at) / 40 : 0.4f)) * (IsRoof(Code(c, r - 1)) ? 0.55f + 0.45f * Math.Clamp((at - line) / 12, 0, 1) : 1);
        switch (of)
        {
            case Of.Brick: Brickwork(x0, x1, line, z, group, SkyAt, L, R); break;
            case Of.Log: Logs(x0, x1, line, z, group, SkyAt, L, R); break;
            case Of.Stone: Rubble(x0, x1, _ => line, _ => line + Square, z, group, 4, SkyAt); break;
            default: Plaster(c, r, x0, x1, line, z, group, SkyAt, L, R); break;
        }
        // its sides, course by course
        for (int side = 0; side < 2; side++)
        {
            if (!(side == 0 ? L : R)) continue;
            float x = side == 0 ? x0 : x1, course = of == Of.Log ? 8 : 4;
            for (float y = line; y < line + 15.9f; y += course)
                for (int k = 0; k < 4; k++)
                {
                    float za = z - k * (z - back) / 4, zb = z - (k + 1) * (z - back) / 4;
                    uint h = Chance((int)(x + k * 77), (int)y, 511);
                    float light = 0.80f + (h & 15) / 80f;
                    if (side == 0) Plane((x, y, zb), (x, y, za), (x, y + course, zb), (x, y + course, za), group, of == Of.Plaster ? 5.5f : 4, light, 0.8f - k * 0.1f);
                    else Plane((x, y, za), (x, y, zb), (x, y + course, za), (x, y + course, zb), group, of == Of.Plaster ? 5.5f : 4, light, 0.8f - k * 0.1f);
                }
        }
        if (!U) return;
        // (nothing is over it: its top, with a row of stones along the edge)
        Plane((x0, line, back), (x1, line, back), (x0, line, z), (x1, line, z), group, 4, 0.9f, 1);
        for (float a = x0; a < x1 - 0.5f; a += 8)
        {
            uint h = Chance((int)a, r, 512);
            float w = Math.Min(8, x1 - a), tall = 2.4f + (h & 7) * 0.14f;
            Box(a + 0.15f - (L && a == x0 ? 1.2f : 0), line - tall + 0.8f, z - 5, w - 0.3f + (L && a == x0 ? 1.2f : 0) + (R && a + 8 >= x1 ? 1.2f : 0), tall, 6.4f, group, 5, 0.86f + (h >> 4 & 7) / 50f, 0.6f);
        }
    }

    private void Brick(float l, float r, float t, float b, float z, int group, float tone, float light, float sky, bool cutL = false, bool cutR = false)
    {
        const float e = 0.55f;
        float foot = z - 1.1f, il = l + (cutL ? 0 : e), ir = r - (cutR ? 0 : e);
        _to.Square(T(il, t + e, z, 0, 0, 1, group, tone, light, sky), T(ir, t + e, z, 0, 0, 1, group, tone, light, sky), T(il, b - e, z, 0, 0, 1, group, tone, light, sky), T(ir, b - e, z, 0, 0, 1, group, tone, light, sky));
        _to.Square(T(l, t, foot, 0, 1, 0.5f, group, tone, light, sky), T(r, t, foot, 0, 1, 0.5f, group, tone, light, sky), T(il, t + e, z, 0, 1, 1, group, tone, light, sky), T(ir, t + e, z, 0, 1, 1, group, tone, light, sky));
        _to.Square(T(il, b - e, z, 0, -1, 1, group, tone, light, sky), T(ir, b - e, z, 0, -1, 1, group, tone, light, sky), T(l, b, foot, 0, -1, 0.5f, group, tone, light, sky * 0.6f), T(r, b, foot, 0, -1, 0.5f, group, tone, light, sky * 0.6f));
        if (!cutL) _to.Square(T(l, t, foot, -1, 0, 0.5f, group, tone, light, sky), T(il, t + e, z, -1, 0, 1, group, tone, light, sky), T(l, b, foot, -1, 0, 0.5f, group, tone, light, sky), T(il, b - e, z, -1, 0, 1, group, tone, light, sky));
        if (!cutR) _to.Square(T(ir, t + e, z, 1, 0, 1, group, tone, light, sky), T(r, t, foot, 1, 0, 0.5f, group, tone, light, sky), T(ir, b - e, z, 1, 0, 1, group, tone, light, sky), T(r, b, foot, 1, 0, 0.5f, group, tone, light, sky));
    }

    private void Brickwork(float x0, float x1, float line, float z, int group, Func<float, float> sky, bool L, bool R)
    {
        Plane((x0, line, z - 1), (x1, line, z - 1), (x0, line + 16, z - 1), (x1, line + 16, z - 1), group, 2, 0.75f, 0.6f);
        for (int row = 0; row < 4; row++)
        {
            float t = line + row * 4;
            int which = (int)MathF.Floor(t / 4);
            for (float left = MathF.Floor((x0 - 4) / 8) * 8 + (which & 1) * 4; left < x1; left += 8)
            {
                float a = Math.Max(x0, left), b = Math.Min(x1, left + 8);
                if (b - a < 0.6f) continue;
                uint h = Chance((int)left, which, 521);
                float tone = (h & 31) == 0 ? 3 : (h >> 5 & 7) == 0 ? 5 : 4, light = 0.80f + (h >> 8 & 31) / 31f * 0.18f;
                Brick(a + (a == left ? 0.25f : 0), b - (b == left + 8 ? 0.25f : 0), t + 0.2f, t + 3.85f, z + (h >> 16 & 15) / 30f, group, tone, light, sky(t + 2), a != left && !L, b != left + 8 && !R);
            }
        }
    }

    private void Logs(float x0, float x1, float line, float z, int group, Func<float, float> sky, bool L, bool R)
    {
        const int around = 6;
        float l = x0 - (L ? 3.4f : 0), r = x1 + (R ? 3.4f : 0);
        for (int n = 0; n < 2; n++)
        {
            float mid = line + 4 + n * 8;
            uint h = Chance((int)MathF.Floor(x0 / 64), (int)mid, 531);
            int steps = (int)MathF.Ceiling((r - l) / 4);
            for (int i = 0; i <= steps; i++)
            {
                float x = Math.Min(l + i * 4, r);
                for (int k = 0; k <= around; k++)
                {
                    float a = MathF.PI * k / around - MathF.PI / 2, grain = Noise(x / 13f, mid * 3 + k * 1.7f, 532), size = 4.1f + (Noise(x / 19f, mid, 533) - 0.5f) * 0.5f;
                    T(x, mid + MathF.Sin(a) * size, z - 2 + MathF.Cos(a) * size, 0, -MathF.Sin(a), MathF.Cos(a), group, 3.6f + grain * 1.6f, 0.72f + grain * 0.24f + (h & 15) / 120f, sky(mid) * (k < around / 2 ? 1 : 1 - 0.14f * (k - around / 2)));
                }
                if (i == 0) continue;
                int b = _to.Corners.Count - 2 * (around + 1);
                for (int k = 0; k < around; k++) _to.Square(b + k, b + around + 1 + k, b + k + 1, b + around + 2 + k);
            }
            foreach (float end in new[] { L ? l : float.NaN, R ? r : float.NaN })
            {
                if (float.IsNaN(end)) continue;
                float way = end == l ? -1 : 1;
                int middle = T(end + way * 0.3f, mid, z - 2, way, 0, 0.2f, group, 6, 0.95f, 0.9f), last = -1;
                for (int k = 0; k <= 10; k++)
                {
                    float a = k * MathF.Tau / 10;
                    int p = T(end, mid + MathF.Sin(a) * 4.1f, z - 2 + MathF.Cos(a) * 4.1f, way, 0, 0.2f, group, 4, 0.85f, 0.8f);
                    if (last >= 0) _to.Triangle(middle, last, p);
                    last = p;
                }
            }
        }
    }

    // Stones of all sizes, between two lines of a square.
    private void Rubble(float x0, float x1, Func<float, float> top, Func<float, float> bottom, float z, int group, float tone, Func<float, float> sky, float wide = 11, float tall = 7)
    {
        const int n = 12;
        (float Out, float Tone, float Light) At(float x, float y)
        {
            var (edge, _, _, which) = SideLand.Stone(x + Noise(x / 7f, y / 7f, 541) * 3, y + Noise(x / 6f, y / 6f, 542) * 2, wide, tall, 543);
            float round = Dome(edge, 0.30f);
            return (round * (1.5f + (which & 7) * 0.12f), edge < 0.07f ? 2 : tone + ((which >> 3 & 7) == 0 ? 1 : (which >> 3 & 7) == 1 ? -1 : 0), (0.64f + 0.26f * round) * (0.90f + (which >> 6 & 15) / 130f));
        }
        for (int i = 0; i <= n; i++)
            for (int j = 0; j <= n; j++)
            {
                float x = x0 + (x1 - x0) * i / n, a = top(x), b = bottom(x), y = a + (b - a) * j / n;
                var (o, t, light) = At(x, y);
                float nx = At(x - 0.7f, y).Out - At(x + 0.7f, y).Out, ny = At(x, y + 0.7f).Out - At(x, y - 0.7f).Out;
                T(x, y, z - 1 + o, nx, ny, 3f, group, t, light, sky(y));
            }
        int first = _to.Corners.Count - (n + 1) * (n + 1);
        for (int i = 0; i < n; i++)
            for (int j = 0; j < n; j++)
                if (bottom(x0 + (x1 - x0) * (i + 0.5f) / n) - top(x0 + (x1 - x0) * (i + 0.5f) / n) > 0.05f)
                    _to.Square(first + i * (n + 1) + j, first + (i + 1) * (n + 1) + j, first + i * (n + 1) + j + 1, first + (i + 1) * (n + 1) + j + 1);
    }

    private void Plaster(int c, int r, float x0, float x1, float line, float z, int group, Func<float, float> sky, bool L, bool R)
    {
        const int n = 4;
        float Out(float x, float y) => (Noise(x / 9f, y / 7f, 551) - 0.5f) * 0.9f + (Noise(x / 3f, y / 3f, 552) - 0.5f) * 0.3f;
        for (int j = 0; j <= n; j++)
            for (int i = 0; i <= n; i++)
            {
                float x = x0 + (x1 - x0) * i / n, y = line + 16f * j / n;
                T(x, y, z + Out(x, y), Out(x - 1, y) - Out(x + 1, y), Out(x, y + 1) - Out(x, y - 1), 2, group, 5.6f + Noise(x / 17f, y / 13f, 553), 0.90f + 0.10f * Noise(x / 11f, y / 9f, 554), sky(y));
            }
        int first = _to.Corners.Count - (n + 1) * (n + 1);
        for (int j = 0; j < n; j++) for (int i = 0; i < n; i++) _to.Square(first + j * (n + 1) + i, first + j * (n + 1) + i + 1, first + (j + 1) * (n + 1) + i, first + (j + 1) * (n + 1) + i + 1);
        bool opening = IsOpening(Code(c, r));
        // (here and there it has fallen off: its bricks show)
        if (!opening)
            for (int k = 0; k < 8; k++)
            {
                float t = line + k / 2 * 4, left = x0 + (k & 1) * 8 + (((int)MathF.Floor(t / 4) & 1) != 0 ? 2 : 0);
                if (left + 7 > x1 || Noise(left / 23f, t / 15f, 555) < 0.70f) continue;
                Brick(left + 0.2f, left + 7.4f, t + 0.2f, t + 3.8f, z + 0.9f, group, 4, 0.82f + (Chance((int)left, (int)t, 556) & 15) / 100f, sky(t));
            }
        // its foot of stones
        if (Grounded(c, r + 1) && !(Code(c, r) is 0x8B))
            for (float a = x0; a < x1 - 1; a += 5.34f)
                Box(a + 0.1f, line + 11.6f + (Chance((int)a, 1, 557) & 3) * 0.3f, z - 1, Math.Min(5.1f, x1 - a), 4.4f, 2.6f, group, 3 + (int)(Chance((int)a, 2, 557) & 1), 0.85f, 0.7f);
        bool roofed = false;
        for (int n2 = r - 1; n2 >= 0 && !roofed; n2--) { int o = Code(c, n2); if (IsRoof(o)) roofed = true; else if (!IsWall(o)) break; }
        if (!roofed) return;
        // the timber at its corners, and along each floor
        if (L) Wood(x0 - 0.6f, line, z - 1, 3, 16, 2.6f, 2, 0.94f);
        if (R) Wood(x1 - 2.4f, line, z - 1, 3, 16, 2.6f, 2, 0.94f);
        if (!opening && !IsRoof(Code(c, r - 1)) && Code(c, r - 1) is 0xCD or 0xCE && IsWindowRow(c, r + 1)) Wood(x0, line + 11, z - 0.8f, x1 - x0, 2.4f, 2.2f, 2, 0.9f);
    }

    // (a floor begins under that row: windows are in the one under it)
    private bool IsWindowRow(int c, int r)
    {
        for (int n = -7; n <= 7; n++) if (Code(c + n, r) is 0xD1 or 0x87 or 0x89) return Code(c + n, r - 1) is 0xCD && r >= 7;
        return false;
    }

    // ---- what is in them

    // (a frame round an opening, its upper end an arch or not)
    private void Frame(float x, float line, float w, float h, float z, bool arch, float thick, float deep, Action<float, float, float, float, float, float> box)
    {
        float top = arch ? line + w * 0.42f : line;
        box(x - thick, top, z, thick, line + h - top, deep);
        box(x + w, top, z, thick, line + h - top, deep);
        if (!arch) { box(x - thick, line - thick, z, w + 2 * thick, thick, deep); return; }
        const int n = 7;
        float mid = x + w / 2, rx = w / 2, ry = w * 0.42f;
        for (int i = 0; i < n; i++)
        {
            (float X, float Y) On(float k, float more) { float a = MathF.PI * (1 - k); return (mid + MathF.Cos(a) * (rx + more), top - MathF.Sin(a) * (ry + more)); }
            var (a0, b0, a1, b1) = (On(i / (float)n, 0), On(i / (float)n, thick), On((i + 1) / (float)n, 0), On((i + 1) / (float)n, thick));
            Prism(a0, a1, b0, b1, z, deep, _frameColour, i % 2 == 0 ? 1 : 0.9f);
        }
    }

    private uint _frameColour;

    // A piece of four corners (its picture's points), as thick as that.
    private void Prism((float X, float Y) a, (float X, float Y) b, (float X, float Y) c, (float X, float Y) d, float z, float deep, uint colour, float light)
    {
        uint own = Dim(colour, light);
        int V((float X, float Y) p, float pz, float nx, float ny, float nz) => _to.Add(p.X, High - p.Y, pz, nx, ny, nz, 0, 0, own, Matter.Plain, 0.9f, 0, 0.08f);
        float f = z + deep;
        _to.Square(V(c, f, 0, 0, 1), V(d, f, 0, 0, 1), V(a, f, 0, 0, 1), V(b, f, 0, 0, 1));
        void Side((float X, float Y) p, (float X, float Y) q)
        {
            float nx = -(q.Y - p.Y), ny = -(q.X - p.X);
            _to.Square(V(p, f, nx, ny, 0), V(q, f, nx, ny, 0), V(p, z, nx, ny, 0), V(q, z, nx, ny, 0));
        }
        Side(d, c); Side(a, b);
    }

    // (glass, or the dark, under an arch)
    private void Filled(float x, float line, float w, float h, float z, bool arch, bool glass)
    {
        float top = arch ? line + w * 0.42f : line;
        if (glass) Pane(x, top, z, w, line + h - top); else Dark(x, top, z, w, line + h - top);
        if (!arch) return;
        uint colour = glass ? GlassColour : 0xFF100C0C;
        var matter = glass ? Matter.Glass : Matter.Dark;
        int mid = _to.Add(x + w / 2, High - top, z, 0, 0, 1, 0, 0, colour, matter, 0.8f, 0, 1), last = -1;
        for (int i = 0; i <= 10; i++)
        {
            float a = MathF.PI * i / 10;
            int p = _to.Add(x + w / 2 - MathF.Cos(a) * w / 2, High - top + MathF.Sin(a) * w * 0.42f, z, 0, 0, 1, 0, 0, colour, matter, 0.8f, 0, 1);
            if (last >= 0) _to.Triangle(mid, last, p);
            last = p;
        }
    }

    private void Window(float x, float line, float tall, bool arch, bool lattice, uint h)
    {
        int c = (int)(x / 16), r = (int)(line / 16);
        float z = Face(c, r) + (MadeOf(WallCode(c, r)) == Of.Stone ? 0.9f : 0), l = x + 3.4f, w = 9.2f, t = line + 3.4f, high = tall - 6;
        _frameColour = s_wood[lattice ? 3 : 4];
        Filled(l, t, w, high, z + 0.9f, arch, true);
        Frame(l, t, w, high, z - 0.5f, arch, 1.5f, 2.9f, (bx, by, bz, bw, bh, bd) => _to.Block(bx, High - by - bh, bz, bw, bh, bd, _frameColour, Matter.Plain, 0.35f, null, 0.08f, 0.8f));
        float from = arch ? t + w * 0.42f : t, till = t + high;
        if (lattice)
        {
            // leads across it, one way and the other
            for (int way = -1; way <= 1; way += 2)
                for (float k = -w; k < till - from + w; k += 4.6f)
                {
                    float xa = l, ya = way > 0 ? from + k : from + k + w, xb = l + w, yb = way > 0 ? from + k + w : from + k;
                    Cut(ref xa, ref ya, xb, yb, from, till); Cut(ref xb, ref yb, xa, ya, from, till);
                    if (MathF.Abs(xb - xa) > 0.5f) Prism((xa, ya + 0.3f), (xb, yb + 0.3f), (xa, ya - 0.3f), (xb, yb - 0.3f), z + 0.9f, 0.5f, s_iron, 1);
                }
        }
        else
        {
            Wood(x + 7.5f, arch ? t + 0.8f : t, z + 0.7f, 1, till - t - (arch ? 0.8f : 0), 1, 4, 0.95f, 0.2f);
            for (int i = 1; i < (high > 20 ? 3 : 2); i++) Wood(l, t + high * i / (high > 20 ? 3 : 2) + (arch ? 1 : 0), z + 0.7f, w, 0.9f, 1, 4, 0.95f, 0.2f);
        }
        // its sill; before some, a box of flowers
        Wood(l - 2.4f, till + 0.2f, z - 1, w + 4.8f, 1.6f, 5, lattice ? 3 : 4);
        if (Room || Inside(_behind) || (h & 3) != 0) return;
        Wood(l - 1.4f, till - 2.6f, z + 1.6f, w + 2.8f, 3.2f, 3.2f, 2);
        for (int i = 0; i < 5; i++)
        {
            uint f = Chance((int)x + i, (int)line, 561);
            float fx = l - 0.2f + i * w / 4.2f, fy = till - 3.4f - (f & 3) * 0.4f;
            _to.Blob(fx, High - fy, z + 3.2f, 1.7f, 1.5f, 1.6f, Hex(0x58A048), Hex(0x285028), Matter.Plain, (int)f, 0.15f, 6, 4, -1, 0.2f);
            _to.Blob(fx + 0.3f, High - fy + 1.4f, z + 4, 0.95f, 0.8f, 0.9f, (f >> 4 & 3) switch { 0 => Hex(0xE85050), 1 => Hex(0xF0C040), 2 => Hex(0xF090B0), _ => Hex(0xF4F0E8) }, Hex(0xB06040), Matter.Plain, (int)f, 0, 6, 3, -1, 0.2f);
        }
    }

    private static void Cut(ref float x, ref float y, float ox, float oy, float from, float till)
    {
        float to = Math.Clamp(y, from, till);
        if (to == y) return;
        if (MathF.Abs(oy - y) < 0.01f || (oy < from && y < from) || (oy > till && y > till)) { x = ox; y = Math.Clamp(oy, from, till); return; }
        x += (ox - x) * (to - y) / (oy - y);
        y = to;
    }

    private void Door(float x, float line)
    {
        int c = (int)(x / 16), r = (int)(line / 16), group = Code(c, r + 1) >> 6;
        float z = Face(c, r) + (MadeOf(WallCode(c, r)) == Of.Stone ? 1.2f : 0), l = x + 2.6f, w = 10.8f, t = line + 5, high = 42.4f;
        _frameColour = s_wood[1];
        Frame(l, t, w, high, z - 0.5f, true, 1.8f, 3.6f, (bx, by, bz, bw, bh, bd) => _to.Block(bx, High - by - bh, bz, bw, bh, bd, s_wood[1], Matter.Plain, 0.4f, null, 0.08f, 0.8f));
        // its planks, painted in the town's colour
        const int planks = 4;
        for (int i = 0; i < planks; i++)
        {
            float a = l + i * w / planks, mid = (i + 0.5f) / planks * 2 - 1, top = t + w * 0.42f * (1 - MathF.Sqrt(1 - mid * mid));
            Box(a + 0.1f, top, z - 0.2f, w / planks - 0.2f, t + high - top, 1.5f, group, 4, 0.78f + (Chance((int)x + i, 3, 571) & 7) / 50f, 0.35f);
        }
        foreach (float at in new[] { 11f, 32f }) _to.Block(l + 0.2f, High - t - at - 1.8f, z + 1.1f, w - 1.6f, 1.8f, 0.8f, s_iron, Matter.Plain, 0.2f, null, 0.5f);
        _to.Blob(l + w - 2.2f, High - t - 23, z + 2, 0.85f, 0.85f, 0.85f, s_gold, Dim(s_gold, 0.6f), Matter.Plain, 0, 0, 8, 5, -1, 0, 1);
        Box(x, line + 46.3f, z, 16, 2.2f, 8, WallCode(c, r + 2) >> 6, 3, 0.85f, 0.6f);
    }

    // An open door: one sees into the dark of the house.
    private void Doorway(float x, float line, int c, int r)
    {
        float z = Face(c, r), t = line + 4.4f, till = line + 48, back = z - 13;
        int wall = WallCode(c, r), group = wall >> 6;
        _frameColour = s_wood[1];
        float l = x + 2.2f, w = 11.6f;
        // the wall over its arch and beside it
        Plane((x, line, z), (x + 16, line, z), (x, line + 6, z), (x + 16, line + 6, z), group, MadeOf(wall) == Of.Plaster ? 5.6f : 4, 0.85f, 0.7f);
        Plane((x, line, z), (l, line, z), (x, till, z), (l, till, z), group, 4, 0.8f, 0.7f);
        Plane((l + w, line, z), (x + 16, line, z), (l + w, till, z), (x + 16, till, z), group, 4, 0.8f, 0.7f);
        Frame(l, t, w, till - t, z - 1, true, 2, 4.2f, (bx, by, bz, bw, bh, bd) => _to.Block(bx, High - by - bh, bz, bw, bh, bd, s_wood[2], Matter.Plain, 0.4f, null, 0.08f, 0.8f));
        // (the corners beside the arch)
        float spring = t + w * 0.42f;
        for (int side = 0; side < 2; side++)
        {
            int corner = T(side == 0 ? l : l + w, t, z, 0, 0, 1, group, 4, 0.8f, 0.7f), last = -1;
            for (int i = 0; i <= 5; i++)
            {
                float a = MathF.PI / 2 * i / 5;
                int p = T(x + 8 + (side == 0 ? -1 : 1) * MathF.Cos(a) * w / 2, spring - MathF.Sin(a) * w * 0.42f, z, 0, 0, 1, group, 4, 0.8f, 0.7f);
                if (last >= 0) _to.Triangle(corner, last, p);
                last = p;
            }
        }
        Plane((l, t, back), (l, t, z), (l, till, back), (l, till, z), group, 3, 0.7f, 0.35f);
        Plane((l + w, t, z), (l + w, t, back), (l + w, till, z), (l + w, till, back), group, 3, 0.7f, 0.35f);
        Dark(l, t, back, w, till - t);
        // its leaf, turned inward
        _to.Flat(l + 0.6f, High - t - 3, z - 0.5f, (3.4f, 0, -11.5f), (0, t + 3 - till, 0), (0, 0, 1, 1), s_wood[2], Matter.Plain, 0.45f);
        Box(x - 0.5f, till - 1.6f, z - 1, 17, 2.2f, 9, group, 3, 0.85f, 0.6f);
    }

    // ---- roofs

    private void Roof(int c, int r)
    {
        int first = r;
        while (first > 0 && IsRoof(Code(c, first - 1))) first--;
        bool L = !IsRoof(Code(c - 1, r)), R = !IsRoof(Code(c + 1, r));
        int code = Code(c, r), group = code >> 6;
        bool scales = code is 0x85 or 0x84, slate = code is 0xD0 or 0xCF;
        float x0 = c * Square, x1 = x0 + Square, a = x0 - (L ? Overhang : 0), b = x1 + (R ? Overhang - 2 : 0);
        float top = first * Square + 1, eave = r * Square + 12, zf = House + 7.5f, zr = House - 17, zb = House - Deep - 3;
        int courses = Math.Max(4, (int)MathF.Round((eave - top) / (slate ? 3.8f : 4.6f)));
        float across = slate ? 4 : 16f / 3, bulge = code is 0x52 or 0x57 or 0x58 ? 1.3f : 0;
        float ny = zf - zr, nz = eave - top, len = MathF.Sqrt(ny * ny + nz * nz);
        (ny, nz) = (ny / len, nz / len);
        for (int k = 0; k < courses; k++)
        {
            // (0: at the eave)
            float s0 = (k - 0.15f) / courses, s1 = (k + 1) / (float)courses;
            float l0 = eave + (top - eave) * s0, l1 = eave + (top - eave) * s1, z0 = zf + (zr - zf) * s0, z1 = zf + (zr - zf) * s1;
            float shift = (k & 1) * across / 2;
            for (float left = MathF.Floor((a - shift) / across) * across + shift; left < b; left += across)
            {
                float l = Math.Max(a, left), m = Math.Min(b, left + across);
                if (m - l < 0.3f) continue;
                uint h = Chance((int)(left * 3), (int)(top * 7) + k, 581);
                float light = 0.74f + (h & 31) / 31f * 0.24f, tone = (h >> 5 & 15) == 0 ? 3 : (h >> 5 & 7) == 1 ? 5 : 4, lift = 1.15f + (h >> 9 & 7) * 0.05f, sky = 0.94f;
                float gap = 0.18f, el = l + (l == left ? gap : 0), er = m - (m == left + across ? gap : 0);
                // a tile: raised at its lower edge, which is round on some roofs; its thickness shows
                int P(float x, float s, float up, float nx, float sk)
                {
                    float li = l0 + (l1 - l0) * s, zz = z0 + (z1 - z0) * s;
                    return T(x, li - up * ny, zz + up * nz, nx, ny, nz, group, tone, light, sk);
                }
                const int parts = 4;
                int start = _to.Corners.Count;
                for (int i = 0; i <= parts; i++)
                {
                    float t = i / (float)parts, x = el + (er - el) * t, u = (x - left) / across * 2 - 1, round = scales ? u * u * 0.34f : 0, hump = bulge * MathF.Sqrt(Math.Max(0, 1 - u * u)), lean = bulge > 0 ? u * 0.8f : u * 0.12f;
                    P(x, 1.15f, 0.15f + hump, lean, sky); P(x, round, lift + hump, lean, sky);
                    float li = l0 + (l1 - l0) * round, zz = z0 + (z1 - z0) * round;
                    T(x, li - hump * ny + 0.1f, zz + hump * nz, lean, -0.6f, 0.8f, group, Math.Max(1, tone - 2), light * 0.8f, 0.5f);
                }
                for (int i = 0; i < parts; i++)
                {
                    int q = start + i * 3;
                    _to.Square(q, q + 3, q + 1, q + 4);
                    _to.Square(q + 1, q + 4, q + 2, q + 5);
                }
            }
        }
        // its other side, its ridge
        Plane((a, top, zr), (b, top, zr), (a, eave, zb), (b, eave, zb), group, 3, 0.8f, 0.9f);
        for (float q = a; q < b - 0.5f; q += 6.4f)
        {
            float w = Math.Min(6.1f, b - q);
            int from = _to.Corners.Count;
            for (int i = 0; i <= 6; i++)
            {
                float t = MathF.PI * i / 6, li = top + 0.6f - MathF.Sin(t) * 2.2f, zz = zr - MathF.Cos(t) * 2.4f;
                float light = 0.84f + (Chance((int)q, 5, 582) & 7) / 60f;
                T(q, li, zz, 0, MathF.Sin(t), -MathF.Cos(t), group, 4, light, 1); T(q + w, li, zz, 0, MathF.Sin(t), -MathF.Cos(t), group, 4, light, 1);
            }
            for (int i = 0; i < 6; i++) _to.Square(from + i * 2, from + i * 2 + 1, from + i * 2 + 2, from + i * 2 + 3);
        }
        // under it: the board along the eave, the rafters' ends, the dark above the wall
        Wood(a, eave - 0.3f, zf - 1.6f, b - a, 2, 1.3f, 1);
        _to.Flat(a, High - eave - 1.4f, zf - 0.6f, (b - a, 0, 0), (0, 0.6f, House - zf - 1), (0, 0, 1, 1), Dim(s_wood[1], 0.7f), Matter.Plain, 0.35f);
        for (int i = 0; i < 2; i++) Wood(x0 + 2.5f + i * 8, eave + 1, House - 1, 1.8f, 1.9f, 6.5f, 2, 0.9f, 0.3f);
        bool wall = IsWall(Code(c, r + 1));
        if (wall) _to.Flat(x0, High - eave + 9, House + 0.2f, (16, 0, 0), (0, -14, 0), (0, 0, 1, 1), Dim(s_wood[1], 0.75f), Matter.Plain, 0.35f);
        // its two ends: the gable's wall, the boards along it
        foreach (int side in new[] { L ? -1 : 0, R ? 1 : 0 })
        {
            if (side == 0) continue;
            float o = side < 0 ? a : b;
            // (the wall under it may end before the roof does)
            int w = c;
            for (int n = 0; n < 3 && !IsWall(Code(w, r + 1)); n++) w -= side;
            if (IsWall(Code(w, r + 1)))
            {
                float e = side < 0 ? w * Square : w * Square + (IsHalf(Code(w, r + 1)) ? 12 : Square), foot = (r + 1) * Square, zw = House - Deep;
                float Under(float zz) => zz > zr ? eave + (top - eave) * (zf - zz) / (zf - zr) : eave + (top - eave) * (zz - zb) / (zr - zb);
                int of = WallCode(w, r + 1) >> 6;
                int V5(float li, float zz, float sk) => T(e, li, zz, side, 0, 0, of, 4, 0.8f, sk);
                int g1 = V5(foot, House, 0.8f), g2 = V5(foot, zw, 0.5f), g3 = V5(Under(zw) + 1.4f, zw, 0.5f), g4 = V5(top + 1.6f, zr, 0.7f), g5 = V5(Under(House) + 1.4f, House, 0.7f);
                _to.Triangle(g1, g2, g3); _to.Triangle(g1, g3, g4); _to.Triangle(g1, g4, g5);
            }
            int V(float li, float zz, float dy) => _to.Add(o, High - li - dy, zz, side, 0.2f, 0.3f, 0, 0, s_wood[2], Matter.Plain, 0.9f);
            _to.Square(V(eave, zf, 0), V(top, zr, 0), V(eave, zf, 2.6f), V(top, zr, 2.6f));
            _to.Square(V(top, zr, 0), V(eave, zb, 0), V(top, zr, 2.6f), V(eave, zb, 2.6f));
        }
    }

    private void Chimney(float x, float line, float w)
    {
        float l = x + w / 2 - 6.5f, z = House - 21;
        int group = 1;
        for (int k = 0; k < 5; k++)
            for (int i = 0; i < 2; i++)
            {
                uint h = Chance((int)x + i, k, 591);
                float split = (k & 1) == 0 ? 5 : 8, a = i == 0 ? 0 : split, b = i == 0 ? split : 13;
                Box(l + a + 0.1f, line - 1 + k * 4, z, b - a - 0.2f, 3.8f, 10, group, 4, 0.78f + (h & 15) / 80f, 0.4f);
            }
        Box(l - 1.2f, line - 3.6f, z - 1, 15.4f, 2.8f, 12, group, 3, 0.85f, 0.6f);
        Box(l + 2.5f, line - 6.6f, z + 2.5f, 3.6f, 3.4f, 4, group, 5, 0.8f, 0.5f);
        Box(l + 7.6f, line - 7.4f, z + 2.5f, 3.6f, 4.2f, 4, group, 5, 0.8f, 0.5f);
    }

    // ---- the gates: a gable of stones, an arch to go through

    private void Gate(int c, int r, int code)
    {
        float x0 = c * Square, x1 = x0 + Square, line = r * Square, z = Room ? -33 : House, back = z - (Room ? 7 : 15);
        int group = 3;
        // where its stones begin and end, along the square
        Func<float, float> none = _ => line, all = _ => line + Square, top = none, bottom = all;
        switch (code)
        {
            case 0xC0 or 0xE7: top = x => line + (x - x0); break;
            case 0xC7 or 0xE5: top = x => line + (x1 - x); break;
            case 0xC3: bottom = x => line + 1 + (x - x0) / 2; break;
            case 0xC2: bottom = x => line + 9 + (x - x0) / 2; break;
            case 0xCA: bottom = x => line + 1 + (x1 - x) / 2; break;
            case 0xC9: bottom = x => line + 9 + (x1 - x) / 2; break;
        }
        bool open = code == 0xD6, arch = code is 0xC2 or 0xC3 or 0xC9 or 0xCA;
        if (!open) Rubble(x0, x1, top, bottom, z, group, code >= 0xE5 ? 3.6f : 4, at => Math.Min(1, 0.7f + (176 - at) / 120), 13, 8.5f);
        if (open || arch)
        {
            float from = arch ? Math.Min(bottom(x0), bottom(x1)) : line;
            Dark(x0, from, back, 16, line + 16 - from);
            // the stones of the way through
            if (arch) Plane((x0, bottom(x0), back), (x1, bottom(x1), back), (x0, bottom(x0), z), (x1, bottom(x1), z), group, 2, 0.6f, 0.3f);
            if (open && IsGate(Code(c - 1, r)) && Code(c - 1, r) != 0xD6) Plane((x0, line, back), (x0, line, z), (x0, line + 16, back), (x0, line + 16, z), group, 3, 0.7f, 0.35f, 0.3f);
            if (open && IsGate(Code(c + 1, r)) && Code(c + 1, r) != 0xD6) Plane((x1, line, z), (x1, line, back), (x1, line + 16, z), (x1, line + 16, back), group, 3, 0.7f, 0.35f, 0.3f);
        }
        // the stones round the opening stand out of it
        void Stone(float ax, float ay, float bx, float by, float thick, float tone, uint h)
        {
            float dx = bx - ax, dy = by - ay, l = MathF.Sqrt(dx * dx + dy * dy), nx = dy / l * thick, ny = -dx / l * thick;
            if (ny > 0) (nx, ny) = (-nx, -ny);
            float f = z + 2.2f, light = 0.80f + (h & 15) / 90f;
            (ax, ay, bx, by) = (ax + dx * 0.03f, ay + dy * 0.03f, bx - dx * 0.03f, by - dy * 0.03f);
            (float X, float Line, float Z) A = (ax, ay, f), B = (bx, by, f), C = (ax + nx, ay + ny, f), D = (bx + nx, by + ny, f);
            Plane(C, D, A, B, group, tone, light, 0.95f);
            Plane((ax + nx, ay + ny, z - 2), (bx + nx, by + ny, z - 2), C, D, group, tone, light, 1);
            Plane(A, B, (ax, ay, z - 2), (bx, by, z - 2), group, tone - 1, light, 0.4f);
        }
        if (arch) for (int i = 0; i < 2; i++) Stone(x0 + i * 8, bottom(x0 + i * 8), x0 + i * 8 + 8, bottom(x0 + i * 8 + 8), 4.2f, 5, Chance(c * 2 + i, r, 601));
        if (!open && !arch && code is 0xC1 or 0xC8)
        {
            bool left = Code(c + 1, r) is 0xD6 or 0xC9, right = Code(c - 1, r) is 0xD6 or 0xC2;
            if (left || right)
                for (int i = 0; i < 2; i++)
                {
                    uint h = Chance(c * 2 + i, r, 602);
                    float w = 4.4f + ((i + r) & 1) * 1.8f;
                    if (Code(c + (left ? 1 : -1), r) == 0xD6) Box(left ? x1 - w : x0, line + i * 8 + 0.15f, z - 2, w, 7.7f, 4.4f, group, 5, 0.80f + (h & 15) / 90f, 0.7f);
                }
        }
        // its roof goes back from the gable, a row of flat stones along its edge
        if (code is not (0xC0 or 0xC7 or 0xE5 or 0xE7)) return;
        bool down = code is 0xC0 or 0xE7;
        float ya = down ? line : line + 16, yb = down ? line + 16 : line;
        for (int i = 0; i < 2; i++)
        {
            float k0 = i / 2f, k1 = (i + 1) / 2f;
            Stone(x0 + 16 * k0, ya + (yb - ya) * k0, x0 + 16 * k1, ya + (yb - ya) * k1, 3, 5, Chance(c * 2 + i, r, 603));
        }
        for (int i = 0; i < 4; i++)
        {
            float k0 = i / 4f, k1 = (i + 1) / 4f;
            Plane((x0 + 16 * k0, ya + (yb - ya) * k0 - 1.5f, z - (Room ? 10 : Deep)), (x0 + 16 * k1, ya + (yb - ya) * k1 - 1.5f, z - (Room ? 10 : Deep)), (x0 + 16 * k0, ya + (yb - ya) * k0 - 1.5f, z - 1), (x0 + 16 * k1, ya + (yb - ya) * k1 - 1.5f, z - 1), group, 3, 0.76f + (i & 1) * 0.08f, 0.9f);
        }
    }

    // ---- what stands by the way

    private void Bush(float x, float line, uint h)
    {
        int group = 1, first = _to.Corners.Count;
        for (int i = 0; i < 4; i++)
        {
            uint q = Chance((int)x + i, (int)line, 611);
            float size = i == 0 ? 7.2f : 4.2f + (q & 7) * 0.16f, bx = x + 8 + (i == 0 ? 0 : (i - 2) * 4.2f), by = i == 0 ? 8 : 4.4f + (q >> 3 & 3) * 0.5f, bz = -24 + (i == 0 ? 0 : i == 2 ? 4.6f : 1.6f);
            _to.Blob(bx, High - line - 16 + by, bz, size, size * 1.02f, size, Dim(0xFFFFFFFF, 0.92f), Dim(0xFFFFFFFF, 0.40f), Matter.Leaves, (int)q, 0.11f, 11, 7, -1, 0.10f);
        }
        Tinted(first, group, 5);
    }

    private void Rail(float x, float line)
    {
        // on each side of the bridge: a post on every half square, a rope between them
        foreach (float z in new[] { 2.4f, -27f })
        {
            for (int i = 0; i < 2; i++)
            {
                float px = x + 4 + i * 8;
                Wood(px - 0.9f, line + 6.4f, z - 0.9f, 1.8f, 10.6f, 1.8f, 3, 0.95f);
                _to.Blob(px, High - line - 6.2f, z, 1.25f, 0.9f, 1.25f, s_wood[4], s_wood[2], Matter.Plain, i, 0, 8, 4, -1);
                for (int k = 0; k < 4; k++)
                {
                    float a = k / 4f, b = (k + 1) / 4f;
                    static float Sag(float t) => 8.6f + 9 * t * (1 - t);
                    float ya = line + Sag(a), yb = line + Sag(b), xa = px + a * 8, xb = px + b * 8;
                    Prism((xa, ya + 0.5f), (xb, yb + 0.5f), (xa, ya - 0.5f), (xb, yb - 0.5f), z - 0.4f, 0.8f, Hex(0xC8B080), 0.95f);
                }
            }
        }
    }

    private void Bridge(float x, float line, uint h, bool piles = true)
    {
        for (int i = 0; i < 4; i++)
            Wood(x + i * 4 + 0.15f, line + (h >> i & 1) * 0.35f, -30, 3.7f, 2.4f, 34.4f, 3 + (int)(h >> i + 4 & 1), 0.86f + (h >> i * 2 + 8 & 3) / 28f);
        foreach (float z in new[] { 1.4f, -27.5f }) Wood(x, line + 2.3f, z, 16, 2.6f, 2.2f, 2, 0.9f);
        // its piles in the water
        if (piles && ((int)(x / 16) & 1) == 0) foreach (float z in new[] { 1.2f, -27f }) Wood(x + 6.6f, line + 3, z, 2.8f, 30, 2.8f, 1, 0.9f);
    }

    private void Cross(float x, float line, uint h)
    {
        uint stone = Mix(Hex(0xB8B8C0), Hex(0xCCC8C0), (h & 7) / 7f);
        void B(float a, float l, float w, float t, float d) => _to.Block(x + a, High - line - l - t, -24 - d / 2, w, t, d, stone, Matter.Plain, 0.5f, null, 0.05f, 0.7f);
        B(6.5f, 1.4f, 3, 14.4f, 2.6f); B(3, 4.4f, 10, 2.9f, 2.6f); B(4.6f, 13.6f, 6.8f, 2.6f, 5);
        _to.Blob(x + 8, High - line - 16, -19, 5.6f, 1.6f, 4, Hex(0x6C8048), Hex(0x3C3424), Matter.Plain, (int)h, 0.1f, 12, 5, 0);
    }

    private void GoldCross(float x, float line)
    {
        void B(float a, float l, float w, float t) => _to.Block(x + a, High - line - l - t, House - 8, w, t, 2, s_gold, Matter.Plain, 0.4f, null, 0.9f, 0.9f);
        B(6.9f, 0.6f, 2.2f, 14.6f); B(3.2f, 4, 9.6f, 2.2f);
        _to.Blob(x + 8, High - line - 14.6f, House - 7, 2.6f, 2.2f, 2.6f, s_gold, Dim(s_gold, 0.6f), Matter.Plain, 0, 0, 12, 7, -1, 0, 0.9f);
    }

    private void Sign(float x, float line)
    {
        float z = -24;
        Wood(x + 6.9f, line + 5, z - 1.1f, 2.2f, 27, 2.2f, 2);
        Wood(x + 0.4f, line + 4.2f, z + 1, 15.2f, 4.9f, 1.5f, 4, 0.96f);
        Wood(x + 0.8f, line + 9.3f, z + 1, 14.2f, 4.9f, 1.5f, 4, 0.88f);
        foreach (float a in new[] { 2.2f, 12.8f }) _to.Block(x + a, High - line - 13, z + 2.4f, 0.9f, 7.6f, 0.4f, s_iron, Matter.Plain, 0.1f);
        // (what is written on it)
        for (int i = 0; i < 2; i++) for (int k = 0; k < 4; k++) if ((i * 3 + k) % 5 != 4) _to.Block(x + 4 + k * 2.1f, High - line - 7.1f - i * 5.1f, z + 2.5f, 1.3f, 0.9f, 0.2f, s_wood[0], Matter.Plain, 0.05f);
    }

    // A basin of stone, a bowl in its middle the water falls from.
    private void Fountain(int c, float line)
    {
        int last = c;
        while (Code(last + 1, (int)(line / 16)) is >= 0xD8 and <= 0xDB) last++;
        float x0 = c * Square + 1, x1 = (last + 1) * Square - 1, mid = (x0 + x1) / 2, rx = (x1 - x0) / 2, rz = 12, z = -32, foot = High - line - 16;
        uint stone = Hex(0xD0CCD0), low = Hex(0x9C98A4);
        void Ring(float r, float tall, float from, float thick, uint colour, float squash)
        {
            const int n = 28;
            for (int i = 0; i < n; i++)
            {
                float a = i * MathF.Tau / n, b = (i + 0.96f) * MathF.Tau / n;
                int V(float t, float size, float y, float nx, float ny, float sky) => _to.Add(mid + MathF.Cos(t) * size, y, z + MathF.Sin(t) * size * squash, MathF.Cos(t) * nx, ny, MathF.Sin(t) * nx, 0, 0, Dim(colour, 0.92f + (Chance(i, (int)r, 621) & 7) / 60f), Matter.Plain, sky, 0, 0.1f);
                _to.Square(V(a, r, from + tall, 1, 0.3f, 1), V(b, r, from + tall, 1, 0.3f, 1), V(a, r, from, 1, 0, 0.6f), V(b, r, from, 1, 0, 0.6f));
                _to.Square(V(a, r - thick, from + tall, 0, 1, 1), V(b, r - thick, from + tall, 0, 1, 1), V(a, r, from + tall, 0, 1, 1), V(b, r, from + tall, 0, 1, 1));
                _to.Square(V(a, r - thick, from, -1, 0, 0.5f), V(b, r - thick, from, -1, 0, 0.5f), V(a, r - thick, from + tall, -1, 0, 0.9f), V(b, r - thick, from + tall, -1, 0, 0.9f));
            }
        }
        void Water(float r, float y, float squash)
        {
            int middle = _to.Add(mid, y, z, 0, 1, 0, 0, 0, Hex(0x58A8E0), Matter.Flow, 1), before = -1;
            for (int i = 0; i <= 20; i++) { float a = i * MathF.Tau / 20; int p = _to.Add(mid + MathF.Cos(a) * r, y, z + MathF.Sin(a) * r * squash, 0, 1, 0, 0, 0, Hex(0x58A8E0), Matter.Flow, 1); if (before >= 0) _to.Triangle(middle, before, p); before = p; }
        }
        float s = rz / rx;
        Ring(rx, 2, foot - 0.5f, rx, low, s); Ring(rx - 2, 8, foot, 3.2f, stone, s); Water(rx - 4, foot + 6.2f, s);
        _to.Blob(mid, foot + 9, z, 3.4f, 9, 3.2f, stone, low, Matter.Plain, 0, 0, 12, 8, -1, 0, 0.1f);
        Ring(10.5f, 2.6f, foot + 16, 2, stone, 0.8f); _to.Blob(mid, foot + 17, z, 9.5f, 4.4f, 7.6f, stone, low, Matter.Plain, 0, 0, 16, 6, -1, 0, 0.1f); Water(8.8f, foot + 17.8f, 0.8f);
        _to.Blob(mid, foot + 21, z, 2, 6, 2, stone, low, Matter.Plain, 0, 0, 10, 8, -1, 0, 0.1f);
        _to.Blob(mid, foot + 27, z, 2.6f, 2.6f, 2.6f, stone, low, Matter.Plain, 0, 0, 12, 7, -1, 0, 0.1f);
        // the water that falls over the bowl's rim
        for (int i = 0; i < 9; i++)
        {
            float a = i * MathF.Tau / 9 + 0.3f, px = mid + MathF.Cos(a) * 10.8f, pz = z + MathF.Sin(a) * 8.8f, w = 1.1f;
            int V(float dx, float y, float o) => _to.Add(px + dx + MathF.Cos(a) * o, y, pz + MathF.Sin(a) * o, 0, 0, 1, 0, 0, Hex(0x90D0F0), Matter.Flow, 0.9f);
            _to.Square(V(-w, foot + 18.6f, -0.6f), V(w, foot + 18.6f, -0.6f), V(-w, foot + 6, 1.8f), V(w, foot + 6, 1.8f));
        }
    }

    // ---- in the rooms

    private void Hearth(float x, float line)
    {
        // (an opening in the chimney's foot, a fire in it)
        float z = -24, l = x + 5;
        Dark(l, line + 2, z + 1, 22, 30);
        Box(l - 3, line - 3, z - 1, 28, 4, 5, 3, 5, 0.9f, 0.6f);
        for (int i = 0; i < 3; i++) Wood(l + 3 + i * 5, line + 27 - (i & 1) * 2, z + 1, 7, 2.6f, 2.6f, 1);
    }

    private void Bench(float x, float line, float w)
    {
        // a long table of planks
        for (int i = 0; i < 3; i++) Wood(x + 0.5f, line + 3, -31 + i * 4.4f, w - 1, 2.4f, 4.2f, 4, 0.9f + i * 0.04f);
        for (float a = x + 3; a < x + w; a += (w - 9) / Math.Max(1, MathF.Round(w / 32))) foreach (float z in new[] { -30.4f, -20.6f }) Wood(a, line + 5.3f, z, 2.6f, 10.8f, 2.2f, 2);
        Wood(x + 4, line + 11, -25.5f, w - 8, 1.8f, 1.8f, 2);
        // on it: a jug, bowls
        _to.Blob(x + w * 0.3f, High - line - 0.4f, -25, 2, 3, 2, Hex(0xB86848), Hex(0x6C3828), Matter.Plain, 1, 0, 12, 7, -1, 0, 0.4f);
        _to.Blob(x + w * 0.62f, High - line - 2.4f, -24, 2.6f, 1.4f, 2.4f, Hex(0xD8CCB0), Hex(0x8C8070), Matter.Plain, 2, 0, 12, 5, -1, 0, 0.3f);
    }

    private void Chair(float x, float line, bool left)
    {
        float seat = left ? x + 2 : x + 3, back = left ? seat : seat + 9;
        Wood(seat, line + 8.5f, -28, 11, 1.8f, 9, 4);
        foreach (float z in new[] { -28f, -20.8f }) { Wood(seat + 0.3f, line + 10, z, 1.8f, 6, 1.8f, 3); Wood(seat + 8.9f, line + 10, z, 1.8f, 6, 1.8f, 3); Wood(back + (left ? 0.3f : -0.1f), line - 5, z, 1.8f, 14, 1.8f, 3); }
        for (int i = 0; i < 3; i++) Wood(back + (left ? 0.5f : 0.1f), line - 4 + i * 4, -27, 1.3f, 2.2f, 7, 4);
    }

    private void Table(float x, float line)
    {
        // (two squares wide; a cloth over it)
        Box(x - 1, line - 16.5f + 14, -33, 34, 1.6f, 16, 1, 6, 0.95f, 0.5f);
        for (int i = 0; i < 9; i++) Box(x - 1 + i * 34 / 9f, line - 1.4f, -17.6f, 34 / 9f - 0.1f, 6.4f - (i & 1) * 1.2f, 0.8f, 1, i % 2 == 0 ? 6 : 3, 0.92f, 0.3f);
        foreach (float a in new[] { 2f, 27.4f }) foreach (float z in new[] { -31f, -20f }) Wood(x + a, line, z, 2.6f, 16, 2.6f, 2);
        _to.Blob(x + 11, High - line + 4.6f, -25, 2.1f, 3, 2.1f, Hex(0x5888A8), Hex(0x2C4860), Matter.Plain, 1, 0, 12, 7, -1, 0, 0.5f);
        _to.Blob(x + 21, High - line + 3, -24, 3, 1.6f, 2.8f, Hex(0xE0D0A8), Hex(0x907850), Matter.Plain, 2, 0, 12, 5, -1, 0, 0.3f);
    }

    // The room's own wall behind, where nothing stands before it: plaster between posts, the beams of its ceiling.
    private void RoomWall(int first)
    {
        float x0 = first * Square;
        for (int c = first; c < first + Across; c++)
        {
            float x = c * Square;
            for (int r = -Above; r < Rows; r++)
            {
                float y = r * Square;
                int V(float px, float py) => _to.Add(px, High - py, _back + (Noise(px / 9f, py / 9f, 631) - 0.5f) * 1.4f, 0, 0, 1, 0, 0, Mix(Hex(0x9A8468), Hex(0xB49C7C), Noise(px / 21f, py / 17f, 632)), Matter.Plain, 0.5f);
                _to.Square(V(x, y), V(x + 16, y), V(x, y + 16), V(x + 16, y + 16));
            }
            if ((c % 4 + 4) % 4 == 0) Wood(x + 6, -32, _back, 4.5f, High + 32, 4, 2, 0.8f);
            // (over the two rows of its ceiling: beams from the front to the back)
            if ((c & 1) == 0) Wood(x + 5.5f, 24, _back, 5, 6, Front - _back - 4, 2, 0.85f, 0.7f);
            Wood(x, 20, _back, 16, 4.5f, Front - _back - 3, 3, 0.62f + ((c * 7 & 3) * 0.04f), 0.3f);
            Wood(x, 30, _back + 1, 16, 4, 5, 2, 0.8f);
        }
    }
}
