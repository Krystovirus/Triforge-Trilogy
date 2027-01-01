using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda2.Art;

// What stands in the fields and the palaces: pillars, curtains, steps, stumps, reeds, stones, built as the towns are.
internal sealed partial class SideForm
{
    public enum Thing : byte
    {
        None, Nothing, Column, Capital, Curtain, CurtainEnd, Carpet, Ashlar, Marble, CactusTop, Cactus, CactusArm, Trunk, StumpTop, Broken, Rail, Bridge, Lintel, MenhirTop, Menhir,
        Reed, Reeds, Thicket, Pebble, Tomb, Cross, Leaning, Cube, Bars, Carved, Stained, StainedFoot, Tablet, TabletPart, Marker, MarkerPart,
    }

    private static readonly (int Code, Thing What)[] s_fieldThings =
        [(0x46, Thing.CactusTop), (0x47, Thing.Cactus), (0x48, Thing.CactusTop), (0x49, Thing.CactusArm), (0x4B, Thing.Trunk), (0x4C, Thing.Broken), (0x5B, Thing.StumpTop), (0x5C, Thing.Trunk), (0x4D, Thing.Rail), (0x5D, Thing.Bridge),
         (0x50, Thing.Carpet), (0x8B, Thing.Ashlar), (0x56, Thing.Lintel), (0x57, Thing.Lintel), (0x58, Thing.Lintel), (0x59, Thing.MenhirTop), (0x5A, Thing.Menhir), (0x81, Thing.Reed), (0x82, Thing.Reeds), (0x83, Thing.Thicket),
         (0x85, Thing.Column), (0x86, Thing.Capital), (0x8A, Thing.Pebble), (0xC0, Thing.Curtain), (0xC1, Thing.CurtainEnd), (0xC5, Thing.Tomb), (0xC6, Thing.Cross), (0xC7, Thing.Leaning), (0xC9, Thing.Marble)],
        s_palaceThings =
        [(0x42, Thing.Nothing), (0x43, Thing.Capital), (0x44, Thing.Column), (0x4C, Thing.Cube), (0x4E, Thing.Bars), (0x80, Thing.Stained), (0x81, Thing.StainedFoot), (0xC0, Thing.Marker), (0xC1, Thing.MarkerPart), (0xC5, Thing.Tablet),
         (0xC6, Thing.TabletPart), (0xC7, Thing.TabletPart), (0xC8, Thing.TabletPart), (0xC9, Thing.TabletPart), (0xCA, Thing.TabletPart), (0xCB, Thing.TabletPart), (0xCC, Thing.TabletPart), (0xCD, Thing.TabletPart), (0xCE, Thing.TabletPart),
         (0xCF, Thing.Curtain), (0xD0, Thing.CurtainEnd), (0xD1, Thing.Carved)],
        // (the great palace has squares of its own)
        s_greatThings = [(0x42, Thing.Nothing), (0x45, Thing.Rail), (0x46, Thing.Capital), (0x47, Thing.Column), (0x4E, Thing.Cube), (0x4F, Thing.Bridge), (0x50, Thing.Bars), (0x80, Thing.Stained), (0x81, Thing.StainedFoot), (0xC0, Thing.Curtain), (0xC1, Thing.CurtainEnd), (0xC6, Thing.Carved)];

    /// <summary>What each square of a bank of places is; <paramref name="west"/>: the pictures of the west's fields, whose squares the east has with other numbers.</summary>
    public static Thing[] ThingsOf(int bank, byte[] pictures, byte[] west)
    {
        var things = new Thing[256];
        foreach (var (code, what) in bank switch { 1 or 2 => s_fieldThings, 4 => s_palaceThings, 5 => s_greatThings, _ => [] })
        {
            if (bank != 2) { things[code] = what; continue; }
            for (int other = code & 0xC0; other < (code & 0xC0) + 64; other++)
                if (pictures.AsSpan(other * 4, 4).SequenceEqual(west.AsSpan(code * 4, 4))) things[other] = what;
        }
        return things;
    }

    public Thing[] Things { get; init; } = new Thing[256];

    private Thing ThingAt(int c, int r) => Things[Code(c, r)];

    private void Put(int c, int r)
    {
        int code = Code(c, r), group = code >> 6;
        var what = Things[code];
        if (what is Thing.None or Thing.Nothing) return;
        float x = c * Square, line = r * Square;
        uint h = Chance(c, r, 701);
        switch (what)
        {
            case Thing.Column or Thing.Capital: _tones = Stony; Column(c, r, x, line, group, what == Thing.Capital); break;
            case Thing.Curtain: break;
            case Thing.CurtainEnd: Curtain(c, r, x, line, group); break;
            case Thing.Ashlar: _tones = Stony; Ashlar(c, r, x, line, group); break;
            case Thing.Carpet: Carpet(c, r, x, line, group); break;
            case Thing.Marble: if (ThingAt(c, r - 1) != Thing.Marble) Marble(c, x, line, group); break;
            case Thing.CactusTop or Thing.Cactus or Thing.CactusArm: Cactus(c, r, x, line, group, what, h); break;
            case Thing.Trunk or Thing.StumpTop or Thing.Broken: Stem(c, r, x, line, group, what); break;
            case Thing.Rail: Rail(x, line); break;
            case Thing.Bridge: Bridge(x, line, h, Is(c, r + 1) == What.Water || Is(c, r + 2) == What.Water); break;
            case Thing.MenhirTop: Rough(x + 8, line + 17, -25, 6.6f, 17.5f, 5.6f, h); break;
            case Thing.Lintel: Rough(x + 8, line + 9.5f, -25, 11, 7, 7, h); break;
            case Thing.Reed or Thing.Reeds or Thing.Thicket: Reeds(c, r, x, line, group, what); break;
            case Thing.Pebble: for (int i = 0; i < 2; i++) _to.Blob(x + 6 + i * 5, High - line - 15.5f, -8 - i * 9, 2.8f - i, 1.8f, 2.4f, Hex(0xC8A478), Hex(0x80603C), Matter.Plain, (int)h + i, 0.12f, 8, 5, -0.3f); break;
            case Thing.Tomb: Tomb(x, line, h); break;
            case Thing.Cross: Cross(x, line, h); break;
            case Thing.Leaning: LeaningCross(x, line, h); break;
            case Thing.Cube: _tones = Stony; Box(x + 0.15f, line + 0.15f, _back, 15.7f, 15.7f, Front - _back + (h & 7) * 0.06f, group, 4, 0.82f + (h >> 3 & 15) / 110f, 1.1f); break;
            case Thing.Bars: _tones = Stony; for (int i = 0; i < 2; i++) Box(x + i * 8 + 0.3f, line + (h >> i & 1) * 0.3f, _back, 7.4f, 13.5f, Front - _back, group, 4, 0.84f + (h >> i * 3 + 4 & 7) / 60f, 1.3f); break;
            case Thing.Carved: _tones = Stony; Carved(x, line, group, h); break;
            case Thing.Stained:
                _glass = Hex(0xF06848);
                _faceNow = _back + 1.8f;
                Window(x, line, 29, true, false, 1);
                (_glass, _faceNow) = (0, float.NaN);
                break;
            case Thing.Marker: _tones = Stony; Marker(x, line, group); break;
            case Thing.Tablet: _tones = Stony; Tablet(c, r, x, line, group); break;
        }
        _tones = Painted;
    }

    // (what a window has for glass, and where its wall is, when it is not a house's)
    private uint _glass;
    private float _faceNow = float.NaN;

    // ---- pillars and what hangs between them

    // (a ring of corners round a line that goes up, joined to the one before it)
    private void Ring(ref int before, int around, float x, float line, float z, Func<float, float> size, float lean, int group, float tone, float light, float sky)
    {
        int first = _to.Corners.Count;
        for (int i = 0; i <= around; i++)
        {
            float a = i * MathF.Tau / around, r = size(a), nx = MathF.Cos(a) + (size(a - 0.1f) - size(a + 0.1f)) * -MathF.Sin(a) * 1.5f, nz = MathF.Sin(a) + (size(a - 0.1f) - size(a + 0.1f)) * MathF.Cos(a) * 1.5f;
            T(x + MathF.Cos(a) * r, line, z + MathF.Sin(a) * r, nx, lean, nz, group, tone, light, sky);
        }
        if (before >= 0) for (int i = 0; i < around; i++) _to.Square(before + i, before + i + 1, first + i, first + i + 1);
        before = first;
    }

    private float Standing => Inside(_behind) ? _back + 15 : -28;

    private void Column(int c, int r, float x, float line, int group, bool capital)
    {
        bool Of(int or) => ThingAt(c, or) is Thing.Column or Thing.Capital;
        float z = Standing, mid = x + 8, top = capital ? line + 9 : line, bottom = Of(r + 1) ? line + 16 : line + 13;
        float Fluted(float a) => 5.1f - 0.55f * MathF.Abs(MathF.Cos(a * 7));
        float Sky(float y) => Of(r + 1) ? 0.9f : 0.9f - 0.25f * Math.Clamp((y - line) / 16, 0, 1);
        int ring = -1;
        for (int i = 0; i <= 3; i++)
        {
            float y = top + (bottom - top) * i / 3;
            Ring(ref ring, 42, mid, y, z, Fluted, 0, group, 4.6f, 0.90f + (Noise(mid, y / 5, 711) - 0.5f) * 0.14f, Sky(y));
        }
        if (!Of(r + 1))
        {
            // its foot: two rings on a square stone
            ring = -1;
            foreach (var (y, s, l) in new[] { (11.4f, 5.2f, 0.9f), (12f, 6.6f, 0.5f), (13f, 7f, 0f), (14f, 6.6f, -0.5f) }) Ring(ref ring, 20, mid, line + y, z, _ => s, l, group, 5, 0.92f, 0.8f);
            Box(x + 0.4f, line + 13.6f, z - 7.6f, 15.2f, 2.6f, 15.2f, group, 4, 0.88f, 0.5f);
        }
        if (!capital) return;
        ring = -1;
        foreach (var (y, s, l) in new[] { (10.4f, 5f, 0f), (9.8f, 5.8f, 0.4f), (9f, 5.8f, -0.3f), (8.2f, 5.2f, -0.4f), (5.4f, 6.6f, -0.7f), (4.4f, 7.4f, -0.6f) }) Ring(ref ring, 24, mid, line + y, z, _ => s, l, group, 5, 0.92f, 0.85f);
        // leaves round it, a square stone on it
        for (int i = 0; i < 8; i++)
        {
            float a = (i + 0.5f) * MathF.Tau / 8;
            int first = _to.Corners.Count;
            _to.Blob(mid + MathF.Cos(a) * 6.3f, High - line - 6.4f, z + MathF.Sin(a) * 6.3f, 1.7f, 2.4f, 1.7f, 0xFFF4F4F4, 0xFF909090, Matter.Picture, i, 0, 7, 5, -1);
            Tinted(first, group, 5);
        }
        Box(x - 0.2f, line + 0.2f, z - 8.2f, 16.4f, 4, 16.4f, group, 5, 0.92f, 0.7f);
    }

    private void Curtain(int c, int r, float x, float line, int group)
    {
        int first = r;
        while (ThingAt(c, first - 1) == Thing.Curtain && first > 0) first--;
        bool L = ThingAt(c - 1, r) != Thing.CurtainEnd, R = ThingAt(c + 1, r) != Thing.CurtainEnd;
        float top = first * Square, z0 = Standing - 1, high = line + 13 - top;
        const int n = 8, m = 10;
        // it hangs in two swags from one pillar to the next, its folds the deeper the lower
        float Hem(float px) => 2.6f * MathF.Abs(MathF.Sin(px * MathF.PI / 8));
        (float Y, float Z, float Tone) At(float px, float t)
        {
            float y = top + high * t + Hem(px) * t, folds = MathF.Sin(px * MathF.PI / 4 + 0.6f) * (0.7f + 1.5f * t), swag = MathF.Sin((t * 4.2f + MathF.Cos(px * MathF.PI / 8) * 0.35f) * MathF.Tau) * 0.75f * (0.3f + t);
            return (y, z0 + folds + swag, 3.6f + folds * 0.5f + swag * 0.9f);
        }
        int start = _to.Corners.Count;
        for (int j = 0; j <= m; j++)
            for (int i = 0; i <= n; i++)
            {
                float px = x + 2f * i, t = j / (float)m;
                var (y, z, tone) = At(px, t);
                float nx = At(px - 0.8f, t).Z - At(px + 0.8f, t).Z, ny = At(px, t + 0.04f).Z - At(px, t - 0.04f).Z;
                T(px, y, z, nx, ny, 1.7f, group, tone, 0.94f, 0.55f + 0.4f * t, 0.25f);
            }
        for (int j = 0; j < m; j++) for (int i = 0; i < n; i++) _to.Square(start + j * (n + 1) + i, start + j * (n + 1) + i + 1, start + (j + 1) * (n + 1) + i, start + (j + 1) * (n + 1) + i + 1);
        // a gold fringe along its hem; the rod it hangs from
        for (float a = x; a < x + 15.9f; a += 1.6f)
        {
            var (y, z, _) = At(a + 0.8f, 1);
            _to.Block(a + 0.1f, High - y - 2.2f, z - 0.4f, 1.3f, 2.6f, 0.9f, s_gold, Matter.Plain, 0.2f, null, 0.5f, 0.8f);
        }
        _to.Block(x - (L ? 1 : 0), High - top - 1.6f, z0 - 0.6f, 16 + (L ? 1 : 0) + (R ? 1 : 0), 1.5f, 1.5f, s_gold, Matter.Plain, 0.4f, null, 0.7f, 0.8f);
    }

    // ---- the temple's stones, its steps

    // (a step further back for each that is under it)
    private float StepBack(int c, int r)
    {
        int under = 0;
        while (r + under + 1 < Rows && ThingAt(c, r + under + 1) is Thing.Ashlar or Thing.Carpet) under++;
        return -17 - under * 6.5f;
    }

    private void Ashlar(int c, int r, float x, float line, int group)
    {
        bool high = r < 5;
        float front = high ? -15 : StepBack(c, r), back = high ? -42 : -46;
        for (int row = 0; row < 2; row++)
            for (float left = MathF.Floor((x - 6) / 12) * 12 + ((r * 2 + row) & 1) * 6; left < x + 16; left += 12)
            {
                float a = Math.Max(x, left), b = Math.Min(x + 16, left + 12);
                if (b - a < 0.5f) continue;
                uint h = Chance((int)left, r * 2 + row, 721);
                Box(a + (a == left ? 0.12f : 0), line + row * 8 + 0.12f, back, b - a - (a == left ? 0.12f : 0) - (b == left + 12 ? 0.12f : 0), 7.76f, front - back + (h & 7) * 0.07f, group, 5, 0.80f + (h >> 3 & 15) / 90f, a == left && b == left + 12 ? 0.8f : 0.35f);
            }
        if (!high || ThingAt(c, r + 1) == Thing.Ashlar) return;
        // a cornice under them
        Box(x, line + 13.5f, back, 16, 2.8f, front - back + 2.4f, group, 5, 0.94f, 0.7f);
        Box(x + 2.5f, line + 16, back, 4, 2, front - back + 1, group, 4, 0.9f, 0.5f);
        Box(x + 10.5f, line + 16, back, 4, 2, front - back + 1, group, 4, 0.9f, 0.5f);
    }

    private void Carpet(int c, int r, float x, float line, int group)
    {
        float front = StepBack(c, r);
        bool L = ThingAt(c - 1, r) != Thing.Carpet, R = ThingAt(c + 1, r) != Thing.Carpet;
        Box(x, line, -46, 16, 16, front + 46.7f, group, 4, 0.92f, 0.9f);
        // its edges, of gold
        if (L) _to.Block(x + 1, High - line - 16, -45, 1.3f, 16.25f, front + 45.95f, s_gold, Matter.Plain, 0.3f, null, 0.4f, 0.8f);
        if (R) _to.Block(x + 13.7f, High - line - 16, -45, 1.3f, 16.25f, front + 45.95f, s_gold, Matter.Plain, 0.3f, null, 0.4f, 0.8f);
    }

    private void Marble(int c, float x, float line, int group)
    {
        for (int k = 0; k < 6; k++)
        {
            float z = Front - (k + 1) * 13;
            uint h = Chance(c, k, 731);
            Box(x + 0.1f, line + 0.05f * (h & 3), z + 0.1f, 15.8f, 3, 12.8f, group, ((c + k) & 1) == 0 ? 5 : 2, 0.86f + (h >> 3 & 7) / 60f, 0.35f);
        }
        // its front: a band, large stones under it
        Box(x, line + 3.2f, Front - 6, 16, 2.6f, 5, group, 5, 0.9f, 0.5f);
        for (int row = 0; row < 3; row++)
        {
            uint h = Chance(c, row, 732);
            float y = line + 6 + row * 10;
            if ((row + c & 1) == 0) Box(x + 0.15f, y, Front - 9, 15.7f, 9.7f, 7, group, 3, 0.82f + (h & 7) / 50f, 1);
            else for (int i = 0; i < 2; i++) Box(x + i * 8 + 0.15f, y, Front - 9, 7.7f, 9.7f, 7, group, 3, 0.80f + (h >> i * 3 & 7) / 50f, 1);
        }
    }

    private void Carved(float x, float line, int group, uint h)
    {
        Box(x + 0.1f, line + 0.1f, _back, 15.8f, 15.8f, Front - _back - 1, group, 4, 0.84f, 0.8f);
        float z = Front - 1.6f;
        // a frame on it, a square in that, five studs
        Box(x + 0.6f, line + 0.6f, z, 14.8f, 2.2f, 2, group, 5, 0.94f); Box(x + 0.6f, line + 13.2f, z, 14.8f, 2.2f, 2, group, 5, 0.88f);
        Box(x + 0.6f, line + 2.8f, z, 2.2f, 10.4f, 2, group, 5, 0.92f); Box(x + 13.2f, line + 2.8f, z, 2.2f, 10.4f, 2, group, 5, 0.88f);
        Box(x + 4.4f, line + 4.4f, z, 7.2f, 7.2f, 1.7f, group, 5, 0.9f, 0.8f);
        foreach (var (dx, dy) in new[] { (0f, 0f), (-2f, -2f), (2f, -2f), (-2f, 2f), (2f, 2f) })
        {
            int first = _to.Corners.Count;
            _to.Blob(x + 8 + dx, High - line - 8 - dy, z + 1.6f, 0.8f, 0.8f, 0.8f, 0xFFFFFFFF, 0xFFB0B0B0, Matter.Picture, 0, 0, 7, 4, -1, 0, 0.3f);
            Tinted(first, group, 6);
        }
    }

    // ---- what grows

    private void Stem(int c, int r, float x, float line, int group, Thing what)
    {
        bool Of(int or) => ThingAt(c, or) is Thing.Trunk or Thing.StumpTop or Thing.Broken;
        bool foot = !Of(r + 1), crown = what == Thing.Trunk && !Of(r - 1);
        float mid = x + 8, z = -27, top = what == Thing.StumpTop ? line + 2 : what == Thing.Broken ? line + 5 : crown ? line - 9 : line, bottom = line + 16 + (foot ? 1 : 0);
        int seed = (int)(Chance(c, 0, 741) & 255);
        float Size(float a, float y)
        {
            float down = foot ? Math.Clamp((y - line - 6) / 11, 0, 1) : 0, roots = down * down * (1.6f + 2.8f * MathF.Max(0, MathF.Sin(a * 4 + seed)));
            return 5.5f + MathF.Sin(a * 3 + seed + y / 21) * 0.45f + MathF.Sin(a * 9 + seed * 2 + MathF.Sin(y / 9) * 0.8f) * 0.34f + roots;
        }
        const int n = 6, around = 30;
        int ring = -1;
        for (int i = 0; i <= n; i++)
        {
            float y = top + (bottom - top) * i / n;
            int first = _to.Corners.Count;
            Ring(ref ring, around, mid, y, z, a => Size(a, y), foot && i > n / 2 ? 0.35f : 0, group, 4, 0.9f, crown && y < line + 2 ? 0.4f : foot ? 0.95f - 0.3f * i / n : 0.9f);
            // (bark: dark in its furrows; where it broke, an edge of splinters)
            for (int k = first; k < _to.Corners.Count; k++)
            {
                var corner = _to.Corners[k];
                float a = (k - first) * MathF.Tau / around, furrow = MathF.Sin(a * 9 + seed * 2 + MathF.Sin(y / 9) * 0.8f);
                corner.Colour = Dim(0xFFFFFFFF, 0.74f + 0.20f * furrow * 0.9f + 0.06f);
                if (what == Thing.Broken && i == 0) corner.Y += 5.5f * Noise(a * 2.2f, seed, 742) + 3.4f * MathF.Max(0, MathF.Cos(a - 2.4f));
                _to.Corners[k] = corner;
            }
        }
        if (what == Thing.Trunk) return;
        // the wood inside it, its rings
        for (int q = 0; q < 4; q++)
        {
            float s0 = 1 - q / 4f, s1 = 1 - (q + 1) / 4f, y = top + (what == Thing.Broken ? 1.5f : 0);
            for (int i = 0; i < around; i++)
            {
                float a = i * MathF.Tau / around, b = (i + 1) * MathF.Tau / around;
                int V(float t, float s) => _to.Add(mid + MathF.Cos(t) * Size(t, y) * s, High - y + (q == 0 ? 0 : 0.1f), z + MathF.Sin(t) * Size(t, y) * s, 0, 1, 0.1f, 0, 0, Dim(s_wood[q % 2 == 0 ? 5 : 4], what == Thing.Broken ? 0.6f : 0.95f), Matter.Plain, 1);
                _to.Square(V(a, s0), V(b, s0), V(a, s1), V(b, s1));
            }
        }
        if (what != Thing.StumpTop) return;
        // a mushroom or two on its side
        if ((seed & 1) == 0)
            for (int i = 0; i < 2; i++)
            {
                _to.Blob(mid + 5.5f, High - line - 9 - i * 3.6f, z + 4, 2.4f - i * 0.5f, 0.9f, 2, Hex(0xE8C890), Hex(0x8C6440), Matter.Plain, i, 0.06f, 10, 4, -0.4f);
            }
    }

    private void Cactus(int c, int r, float x, float line, int group, Thing what, uint h)
    {
        bool top = what == Thing.CactusTop, foot = ThingAt(c, r + 1) is not (Thing.Cactus or Thing.CactusArm);
        float mid = x + 7, z = -25;
        void Limb(float ax, float from, float till, float az, float size, bool dome)
        {
            float Ribs(float a) => size * (1 - 0.09f * MathF.Abs(MathF.Cos(a * 5)));
            int ring = -1;
            if (dome) for (int i = 0; i <= 4; i++) { float t = MathF.PI / 2 * (1 - i / 4f), s = MathF.Cos(t); Ring(ref ring, 30, ax, from + size * (1 - MathF.Sin(t)), az, a => Ribs(a) * Math.Max(0.02f, s), MathF.Sin(t), group, 5.4f, 0.95f, 1); }
            for (int i = dome ? 1 : 0; i <= 3; i++) Ring(ref ring, 30, ax, (dome ? from + size : from) + (till - from - (dome ? size : 0)) * i / 3, az, Ribs, 0, group, 5, 0.9f, 0.9f);
        }
        Limb(mid, top ? line + 1 : line, line + 16 + (foot ? 1 : 0), z, 4.4f, top);
        if (what == Thing.CactusArm || top && (h & 1) == 0 && !foot)
        {
            float side = what == Thing.CactusArm ? 1 : -1;
            for (int i = 0; i < 4; i++) { int f = _to.Corners.Count; _to.Blob(mid + side * (3 + i * 1.9f), High - line - 10 + i * 0.3f, z, 2.3f, 2.3f, 2.3f, 0xFFF0F0F0, 0xFF909090, Matter.Picture, 0, 0, 10, 7, -1); Tinted(f, group, 5); }
            Limb(mid + side * 8.6f, line - (what == Thing.CactusArm ? 1 : -3), line + 11, z, 2.4f, true);
        }
        if (!top) return;
        _to.Blob(mid, High - line + 0.2f, z + 0.6f, 1.9f, 1.3f, 1.9f, Hex(0xF078A0), Hex(0xB04068), Matter.Plain, (int)h, 0.2f, 9, 5, -0.5f);
        _to.Blob(mid, High - line + 1.2f, z + 0.8f, 0.7f, 0.5f, 0.7f, Hex(0xF8D850), Hex(0xC89828), Matter.Plain, 0, 0, 6, 4, -1);
    }

    private void Reeds(int c, int r, float x, float line, int group, Thing what)
    {
        int n = what switch { Thing.Reed => 7, Thing.Reeds => 15, _ => 30 };
        for (int i = 0; i < n; i++)
        {
            uint h = Chance(c * 53 + i, r, 751);
            float px = x + (h & 255) / 16f, z = -6 - (h >> 8 & 255) / 255f * 30, tall = (what == Thing.Thicket ? 10 : 8) + (h >> 16 & 15) * 0.55f, lean = ((h >> 20 & 15) - 7) * 0.55f, w = 0.75f + (h >> 24 & 3) * 0.12f, tone = 3.4f + (h >> 26 & 7) * 0.4f;
            const int parts = 3;
            int last = -1;
            for (int k = 0; k <= parts; k++)
            {
                float t = k / (float)parts, by = lean * t * t, half = w * (1 - t * 0.9f);
                int A(float side) => _to.Add(px + by + side * half, High - line - 16 + tall * t, z + t * t * 1.5f, side * 0.5f, 0.35f, 1, (group * 8 + Math.Clamp(tone - 1.6f + 1.6f * t, 0, 7)) * 4 + 2, Painted, 0xFFFFFFFF, Matter.Picture, 0.55f + 0.45f * t, t * 0.9f);
                int p = A(-1);
                A(1);
                if (last >= 0) _to.Square(last, last + 1, p, p + 1);
                last = p;
            }
        }
    }

    // ---- stones

    private void Rough(float x, float line, float z, float w, float h, float d, uint seed)
    {
        uint stone = Mix(Hex(0x8C8C94), Hex(0xA4A098), (seed & 15) / 15f);
        // (nearly a block: its corners are worn)
        int first = _to.Corners.Count;
        _to.Blob(x, High - line, z, w, h, d, stone, Hex(0x50505C), Matter.Rock, (int)(seed >> 4 & 255), 0.05f, 16, 12, -1);
        for (int i = first; i < _to.Corners.Count; i++)
        {
            var c = _to.Corners[i];
            float dx = (c.X - x) / w, dy = (c.Y - (High - line)) / h, dz = (c.Z - z) / d, most = MathF.Pow(MathF.Pow(MathF.Abs(dx), 4) + MathF.Pow(MathF.Abs(dy), 4) + MathF.Pow(MathF.Abs(dz), 4), 0.25f), grow = most < 0.001f ? 1 : MathF.Min(1.28f, 1 / most) * 0.9f;
            (c.X, c.Y, c.Z) = (x + dx * w * grow, High - line + dy * h * grow, z + dz * d * grow);
            _to.Corners[i] = c;
        }
    }

    private void Tomb(float x, float line, uint h)
    {
        uint stone = Mix(Hex(0x9C9CA4), Hex(0xB4B0A8), (h & 7) / 7f), dark = Dim(stone, 0.62f);
        float foot = High - line - 16, z = -25;
        _to.Block(x + 0.6f, foot - 1, z - 4, 14.8f, 3.4f, 9, dark, Matter.Plain, 0.6f, null, 0.05f, 0.7f);
        _to.Block(x + 2, foot + 2, z - 2.5f, 12, 7.6f, 5, stone, Matter.Plain, 0.5f, null, 0.05f, 0.7f);
        // its round head
        const int n = 14;
        int mid = _to.Add(x + 8, foot + 9.5f, z + 2.5f, 0, 0, 1, 0, 0, stone, Matter.Plain, 1), last = -1;
        for (int i = 0; i <= n; i++)
        {
            float a = MathF.PI * i / n, px = x + 8 - MathF.Cos(a) * 6, py = foot + 9.5f + MathF.Sin(a) * 5.6f;
            int p = _to.Add(px, py, z + 2.5f, 0, 0, 1, 0, 0, stone, Matter.Plain, 1);
            if (last >= 0)
            {
                _to.Triangle(mid, last, p);
                float b = MathF.PI * (i - 1) / n;
                int V(float t, float pz) => _to.Add(x + 8 - MathF.Cos(t) * 6, foot + 9.5f + MathF.Sin(t) * 5.6f, pz, -MathF.Cos(t), MathF.Sin(t), 0, 0, 0, stone, Matter.Plain, 1);
                _to.Square(V(b, z + 2.5f), V(a, z + 2.5f), V(b, z - 2.5f), V(a, z - 2.5f));
            }
            last = p;
        }
        // what is cut into it
        _to.Block(x + 7.4f, foot + 7.4f, z + 2.3f, 1.2f, 5.4f, 0.5f, dark, Matter.Plain, 0.1f);
        _to.Block(x + 5.8f, foot + 10.2f, z + 2.3f, 4.4f, 1.2f, 0.5f, dark, Matter.Plain, 0.1f);
        for (int i = 0; i < 2; i++) _to.Block(x + 4.4f + i, foot + 5.6f - i * 1.8f, z + 2.3f, 7.2f - i * 2, 0.8f, 0.45f, dark, Matter.Plain, 0.1f);
        // moss on one shoulder
        if ((h >> 4 & 1) == 0) _to.Blob(x + 4.2f, foot + 13.4f, z, 3, 1, 2.6f, Hex(0x6C8C48), Hex(0x3C5430), Matter.Plain, (int)h, 0.16f, 10, 4, -0.3f);
    }

    private void LeaningCross(float x, float line, uint h)
    {
        uint stone = Hex(0xBCB8BC);
        float foot = line + 16, z = -24;
        (float X, float Y) At(float along, float up) { const float lean = 0.42f; return (x + 8 + along * MathF.Cos(lean) + up * MathF.Sin(lean), foot - up * MathF.Cos(lean) + along * MathF.Sin(lean)); }
        Prism(At(-1.5f, -1), At(1.5f, -1), At(-1.5f, 13.6f), At(1.5f, 13.6f), z - 1.3f, 2.6f, stone, 0.95f);
        Prism(At(-4.8f, 7.6f), At(-1.5f, 7.6f), At(-4.8f, 10.4f), At(-1.5f, 10.4f), z - 1.3f, 2.6f, stone, 0.9f);
        Prism(At(1.5f, 7.6f), At(4.8f, 7.6f), At(1.5f, 10.4f), At(4.8f, 10.4f), z - 1.3f, 2.6f, stone, 0.98f);
        _to.Blob(x + 8, High - foot, z + 2, 6, 1.9f, 4.6f, Hex(0x6C8048), Hex(0x3C3424), Matter.Plain, (int)h, 0.1f, 12, 5, 0);
    }

    // The altar at a palace's end: a tall stone between two small ones.
    private void Marker(float x, float line, int group)
    {
        float z = _back + 8;
        Box(x + 1.4f, line + 7, z, 13.2f, 25, 9, group, 4, 0.9f, 1);
        int first = _to.Corners.Count;
        _to.Blob(x + 8, High - line - 7.4f, z + 4.5f, 6.6f, 6, 4.5f, 0xFFF0F0F0, 0xFFA0A0A0, Matter.Picture, 0, 0, 18, 8, 0);
        Tinted(first, group, 4);
        Box(x + 3.6f, line + 10, z + 8.4f, 8.8f, 18, 1.2f, group, 3, 0.8f, 0.4f);
    }

    private void Tablet(int c, int r, float x, float line, int group)
    {
        int rows = 1;
        while (ThingAt(c, r + rows) == Thing.TabletPart) rows++;
        float z = _back + 6, foot = line + rows * 16;
        Box(x + 1.5f, line + 14, z, 29, foot - line - 14, 12, group, 4, 0.92f, 1.4f);
        int first = _to.Corners.Count;
        _to.Blob(x + 16, High - line - 14.5f, z + 6, 14.5f, 13, 6, 0xFFF0F0F0, 0xFFA0A0A0, Matter.Picture, 0, 0, 26, 10, 0);
        Tinted(first, group, 4);
        // a panel cut into it; a sign of gold on that
        Box(x + 5, line + 17, z + 11.4f, 22, foot - line - 22, 1.2f, group, 3, 0.8f, 0.6f);
        void Gold(float a, float l, float w, float h) => _to.Block(x + a, High - l - h, z + 12.3f, w, h, 1, s_gold, Matter.Plain, 0.3f, null, 0.8f, 0.9f);
        Gold(15, line + 24, 2, foot - line - 34); Gold(10.5f, line + 32, 11, 2);
        _to.Blob(x + 16, High - line - 24, z + 13, 2.8f, 2.8f, 1.4f, Hex(0x70E0F0), Hex(0x2870A0), Matter.Plain, 0, 0, 14, 8, -1, 0, 1);
    }
}
