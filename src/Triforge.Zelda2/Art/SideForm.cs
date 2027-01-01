using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda2.Art;

/// <summary>
/// A place seen from its side in three dimensions (the Diorama): what is solid for the game comes forward, its stones, bricks and leaves standing out of it; what is
/// only drawn (a pillar, a house, a tree's trunk) is round before the wall or the sky behind. Made by pieces of eight squares, each again when a square of it changes.
/// </summary>
internal sealed partial class SideForm
{
    public const int Across = 8, Square = 16, Rows = Screen.Place.Down, High = Rows * Square, Beyond = 256, Strip = 24;
    public const float Front = 5, InBack = -46, OutBack = -78;
    private const int Step = 4, Above = 3, Below = 3;

    private readonly Screen.Place _place;
    private readonly SideLand _land;
    private readonly Func<int, bool> _solid, _blank;
    private readonly Func<int, int, bool> _drawn;      // a point of the place's picture is not empty
    private readonly SideArt.Behind _behind;
    private readonly float _back;
    private readonly int _from, _wide;

    public SideForm(Screen.Place place, SideLand land, Func<int, bool> solid, Func<int, bool> blank, Func<int, int, bool> drawn, SideArt.Behind behind)
    {
        (_place, _land, _solid, _blank, _drawn, _behind) = (place, land, solid, blank, drawn, behind);
        (_from, _wide) = (place.From, place.To - place.From + 2 * Beyond);
        _back = Inside(behind) ? InBack : OutBack;
        Level = WaterLevel();
        // (before bushes they go by the edge; where it is bare, along its middle)
        bool bushes = false;
        for (int r = 0; r < Rows && !bushes; r++) for (int x = place.From; x < place.To; x += Square) if (land.Of(place.At(x, r)) == SideLand.Kind.Fringe) { bushes = true; break; }
        Along = bushes ? -5 : -13;
    }

    /// <summary>One more, to make another piece at the same time.</summary>
    public SideForm Another() { var one = (SideForm)MemberwiseClone(); return one; }

    /// <summary>The height of its water; null: it has none.</summary>
    public float? Level { get; }

    /// <summary>How deep in it its people go along.</summary>
    public float Along { get; }

    public static bool Inside(SideArt.Behind behind) => behind is SideArt.Behind.Wall or SideArt.Behind.Rock or SideArt.Behind.Flat;

    private enum What : byte { Open, Solid, Water }

    private int Code(int c, int r)
    {
        int x = c * Square;
        // (a town's gate is cut by the picture's edge: past it, its other half; then, in a room, the same rooms again, and outside the open land)
        if (Town && (x < _place.From || x >= _place.To) && IsGate(_place.At(x, 8)))
        {
            bool left = x < _place.From;
            int past = (left ? _place.From / Square - 1 - c : c - _place.To / Square) + 1;
            if (past > 3 && !Room) past = 4;
            x = left ? _place.From + (past - 1) * Square : _place.To - past * Square;
            int code = _place.At(x, Math.Clamp(r, 0, Rows - 1));
            if (past > 3 && !Room && Is(code) == What.Open) return 0x40;
            return code switch { 0xC0 => 0xC7, 0xC1 => 0xC8, 0xC2 => 0xC9, 0xC3 => 0xCA, 0xC7 => 0xC0, 0xC8 => 0xC1, 0xC9 => 0xC2, 0xCA => 0xC3, 0xE5 => 0xE7, 0xE7 => 0xE5, 0xE6 => 0xE8, 0xE8 => 0xE6, 0x81 => 0x80, 0x4F => 0x4E, 0x83 => 0x82, 0xCE => 0xCD, _ => code };
        }
        return _place.At(x, Math.Clamp(r, 0, Rows - 1));
    }
    private SideLand.Kind Kind(int c, int r) => _land.Of(Code(c, r));

    private What Is(int c, int r) => Is(Code(c, r));

    private What Is(int code)
    {
        if (Built(code)) return What.Open;
        var kind = _land.Of(code);
        if (kind is SideLand.Kind.Water or SideLand.Kind.WaterTop) return What.Water;
        if (kind is SideLand.Kind.Gone or SideLand.Kind.Trunk or SideLand.Kind.Fringe) return What.Open;
        if (kind == SideLand.Kind.Tile) return _solid(code) && !_blank(code) ? What.Solid : What.Open;
        return What.Solid;
    }

    // ---- a piece

    private Shaper _to = new(), _water = new();

    private float U(float x) => Math.Clamp(x - _from + Beyond, 0.5f, _wide - 0.5f);

    private int P(float x, float y, float z, float nx, float ny, float nz, float u, float v, Matter matter, float sky, uint tint = 0xFFFFFFFF, float shine = 0.1f) =>
        _to.Add(x, High - y, z, nx, ny, nz, U(u), Math.Clamp(v, 0.5f, High - 0.5f), tint, matter, sky, 0, shine);

    /// <param name="first">its first column of squares</param>
    public ClassicPlace Make(int first, ClassicSheet sheet)
    {
        (_to, _water) = (new Shaper(), new Shaper());
        for (int c = first; c < first + Across; c++)
            for (int r = -Above; r < Rows + Below; r++)
                switch (Is(c, r))
                {
                    case What.Solid: if (Kind(c, r) == SideLand.Kind.Leaves) Crown(c, r); else Solid(c, r); break;
                    case What.Water: Pool(c, r); break;
                }
        for (int c = first; c < first + Across; c++)
            for (int r = 0; r < Rows; r++) if (Kind(c, r) == SideLand.Kind.Fringe) Bushes(c, r);
        if (Town) for (int c = first; c < first + Across; c++) for (int r = 0; r < Rows; r++) Build(c, r);
        else for (int c = first; c < first + Across; c++) for (int r = 0; r < Rows; r++) Put(c, r);
        Drawn(first);
        if (Room) RoomWall(first); else if (Inside(_behind)) Wall(first);
        var made = _to.Made([], sheet.Width, sheet.Height, 0, 0, _water);
        (made.FromSide, made.Besides, made.Sheet) = (true, 0, sheet);
        (made.Left, made.Right) = (first * Square, (first + Across) * Square);
        return made;
    }

    // ---- what is solid

    private static float Dome(float edge, float most) { float t = Math.Clamp(edge / most, 0, 1); return MathF.Sqrt(1 - (1 - t) * (1 - t)); }

    // How far the ground stands out at a point, by what it is of.
    private float Out(SideLand.Kind kind, float x, float y, int r)
    {
        switch (kind)
        {
            case SideLand.Kind.Rock:
            {
                float wx = x - _from + Beyond, sx = wx + Noise(wx / 13f, y / 13f, 302) * 8, sy = y + Noise(wx / 11f, y / 11f, 303) * 6;
                var (edge, _, _, which) = SideLand.Stone(sx, sy, 21, 15, 304);
                return -2.6f + Dome(edge, 0.34f) * (2.4f + (which & 15) * 0.13f);
            }
            case SideLand.Kind.Leaves:
            {
                float wx = x - _from + Beyond;
                var (edge, dx, dy, which) = SideLand.Stone(wx + Noise(wx / 8f, y / 8f, 331) * 4, y, 13, 11, 332);
                return -5f + Dome(1 - (dx * dx + dy * dy) * 1.5f, 1) * (6.5f + (which & 7) * 0.5f) + (Noise(x / 31f, y / 23f, 338) - 0.5f) * 9;
            }
            case SideLand.Kind.Grass:
                return (Noise(x / 7f, y / 6f, 316) - 0.5f) * 2.2f;
            case SideLand.Kind.Sand:
                return (Noise(x / 24f, y / 9f, 339) - 0.5f) * 2;
            default: return 0;
        }
    }

    private void Solid(int c, int r)
    {
        var kind = Kind(c, r);
        bool L = Is(c - 1, r) != What.Solid, R = Is(c + 1, r) != What.Solid, U = r > -Above && Is(c, r - 1) != What.Solid, D = r < Rows + Below - 1 && Is(c, r + 1) != What.Solid;
        if (r < 0) U = false;
        if (r >= Rows) D = false;
        float x0 = c * Square, y0 = r * Square;
        bool bricks = kind == SideLand.Kind.Bricks;
        // its front: the edges toward what is open are round
        float Edge(float x, float y)
        {
            float d = 99;
            if (L) d = Math.Min(d, x - x0);
            if (R) d = Math.Min(d, x0 + Square - x);
            if (U) d = Math.Min(d, (y - y0) * 1.6f);
            if (D) d = Math.Min(d, y0 + Square - y);
            // (a corner of something open beside it)
            if (!L && !U && Is(c - 1, r - 1) != What.Solid && r > 0) d = Math.Min(d, MathF.Max(x - x0, y - y0));
            if (!R && !U && Is(c + 1, r - 1) != What.Solid && r > 0) d = Math.Min(d, MathF.Max(x0 + Square - x, y - y0));
            if (!L && !D && Is(c - 1, r + 1) != What.Solid && r < Rows - 1) d = Math.Min(d, MathF.Max(x - x0, y0 + Square - y));
            if (!R && !D && Is(c + 1, r + 1) != What.Solid && r < Rows - 1) d = Math.Min(d, MathF.Max(x0 + Square - x, y0 + Square - y));
            return d;
        }
        float soft = kind is SideLand.Kind.Tile or SideLand.Kind.Bricks ? 1.4f : kind == SideLand.Kind.Leaves ? 9 : 3.4f;
        float Z(float x, float y)
        {
            float d = Edge(x, y), round = d >= 5 ? 0 : (1 - Dome(d, 5)) * soft;
            return Front + Out(kind, x, y, r) * Math.Clamp(0.25f + d / 5, 0, 1) - round;
        }
        float v0 = Math.Clamp(y0, 0, High - Square);
        if (bricks) Bricks(x0, y0, v0);
        else
        {
            int n = Square / Step;
            var at = new int[(n + 1) * (n + 1)];
            for (int j = 0; j <= n; j++)
                for (int i = 0; i <= n; i++)
                {
                    float x = x0 + i * Step, y = y0 + j * Step, nx = Z(x - 1.5f, y) - Z(x + 1.5f, y), ny = Z(x, y + 1.5f) - Z(x, y - 1.5f);
                    at[j * (n + 1) + i] = P(x, y, Z(x, y), nx, ny, 3, x, y - y0 + v0, Matter.Picture, 0.9f);
                }
            for (int j = 0; j < n; j++)
                for (int i = 0; i < n; i++) _to.Square(at[j * (n + 1) + i], at[j * (n + 1) + i + 1], at[(j + 1) * (n + 1) + i], at[(j + 1) * (n + 1) + i + 1]);
        }
        // its sides, going back
        float back = kind == SideLand.Kind.Leaves ? -26 : _back;
        int deep = U ? 8 : 4;
        for (int side = 0; side < 4; side++)
        {
            if (!(side switch { 0 => L, 1 => R, 2 => U, _ => D })) continue;
            var (nx, ny) = side switch { 0 => (-1f, 0f), 1 => (1f, 0f), 2 => (0f, 1f), _ => (0f, -1f) };
            bool lawn = kind == SideLand.Kind.Grass && side == 2;
            for (int i = 0; i < Square; i += Step)
                for (int k = 0; k < deep; k++)
                {
                    int S(float a, float t)
                    {
                        float x = side switch { 0 => x0, 1 => x0 + Square, _ => x0 + a }, y = side switch { 2 => y0, 3 => y0 + Square, _ => y0 + a };
                        float from = bricks ? Front - 2 : Z(x, y), z = from + (back - from) * t * t * 0.55f + (back - from) * t * 0.45f;
                        // (as it goes back, its picture goes on from the front's edge: inward)
                        float into = Math.Abs(z - from), fold = MathF.Abs((into * 0.8f + 3) % 24 - 12) + 1.5f;
                        float u = side switch { 0 => x + fold, 1 => x - fold, _ => x }, v = side switch { 2 => lawn ? y0 + 1.5f + (Chance((int)x, (int)z, 381) & 1) : y0 + fold, 3 => y0 + Square - fold, _ => y };
                        float sky = side switch { 2 => 1, 3 => 0.35f, _ => 0.7f } * (Inside(_behind) ? 1 - 0.55f * t : 1 - 0.2f * t);
                        float bump = side == 2 && kind is SideLand.Kind.Rock or SideLand.Kind.Grass or SideLand.Kind.Sand && t > 0.05f ? (Noise(x / 9f, z / 9f, 382) - 0.45f) * Math.Min(1.6f, into / 9) : 0;
                        return P(x, y - bump, z, nx, ny, 0, u, Math.Clamp(v, 0.5f, High - 0.5f), lawn ? Matter.Grass : Matter.Picture, sky, 0xFFFFFFFF, side == 2 && kind is SideLand.Kind.Earth or SideLand.Kind.Tile ? 0.35f : 0.05f);
                    }
                    float t0 = k / (float)deep, t1 = (k + 1) / (float)deep;
                    _to.Square(S(i, t0), S(i + Step, t0), S(i, t1), S(i + Step, t1));
                }
        }
        if (U && kind == SideLand.Kind.Grass) Blades(c, r);
    }

    // A square of bricks, each a stone of its own: cut where the painting has them.
    private void Bricks(float x0, float y0, float v0)
    {
        for (int row = 0; row < 2; row++)
        {
            float line = y0 + row * 8, v = v0 + row * 8;
            int shift = ((int)MathF.Floor(line / 8) & 1) * 8;
            for (float x = x0; x < x0 + Square;)
            {
                float on = x - _from + Beyond + shift, begin = MathF.Floor(on / 16) * 16, left = x - (on - begin), a = Math.Max(x0, left), b = Math.Min(x0 + Square, left + 16);
                uint h = Chance((int)(begin / 16), (int)MathF.Floor(line / 8), 391);
                float z = Front - 0.4f + (h & 255) / 255f * 1.3f, foot = Front - 2.2f, lean = ((h >> 8 & 255) / 255f - 0.5f) * 0.2f;
                float l = a + (a == left ? 0.3f : 0), r = b - (b == left + 16 ? 1.0f : 0), t = line + 0.2f, d = line + 7.1f;
                const float e = 0.9f;
                float il = l + (a == left ? e : 0), ir = r - (b == left + 16 ? e : 0);
                int F(float x_, float y_, float z_, float nx, float ny, float nz, float sky) => P(x_, y_, z_, nx, ny, nz, x_, v + Math.Clamp(y_ - line, 0.5f, 6.6f), Matter.Picture, sky);
                _to.Square(F(il, t + e, z, lean, 0, 1, 1), F(ir, t + e, z, lean, 0, 1, 1), F(il, d - e, z, lean, 0, 1, 0.95f), F(ir, d - e, z, lean, 0, 1, 0.95f));
                _to.Square(F(l, t, foot, 0, 1, 0.5f, 0.6f), F(r, t, foot, 0, 1, 0.5f, 0.6f), F(il, t + e, z, 0, 1, 0.9f, 1), F(ir, t + e, z, 0, 1, 0.9f, 1));
                _to.Square(F(il, d - e, z, 0, -1, 0.9f, 0.9f), F(ir, d - e, z, 0, -1, 0.9f, 0.9f), F(l, d, foot, 0, -1, 0.5f, 0.4f), F(r, d, foot, 0, -1, 0.5f, 0.4f));
                if (a == left) _to.Square(F(l, t, foot, -1, 0, 0.5f, 0.5f), F(il, t + e, z, -1, 0, 0.9f, 1), F(l, d, foot, -1, 0, 0.5f, 0.5f), F(il, d - e, z, -1, 0, 0.9f, 0.9f));
                if (b == left + 16) _to.Square(F(ir, t + e, z, 1, 0, 0.9f, 1), F(r, t, foot, 1, 0, 0.5f, 0.5f), F(ir, d - e, z, 1, 0, 0.9f, 0.9f), F(r, d, foot, 1, 0, 0.5f, 0.5f));
                x = b;
            }
            int M(float x, float y) => P(x, y, Front - 2.1f, 0, 0, 1, x, v + 7.4f, Matter.Picture, 0.55f);
            _to.Square(M(x0, line), M(x0 + Square, line), M(x0, line + 8), M(x0 + Square, line + 8));
        }
    }

    // ---- leaves: round masses of them, one over the other

    private void Leafy(float x, float line, float z, float size, int group, float light, int seed)
    {
        int first = _to.Corners.Count;
        uint top = Dim(0xFFFFFFFF, light), under = Dim(0xFFFFFFFF, light * 0.42f);
        _to.Blob(x, High - line, z, size, size * 0.86f, size, top, under, Matter.Leaves, seed, 0.11f, 10, 6, -1, 0.10f);
        float u = (group * 8 + 5) * 4 + 2;
        for (int i = first; i < _to.Corners.Count; i++) { var c = _to.Corners[i]; (c.U, c.V) = (u, High + 4); _to.Corners[i] = c; }
    }

    private void Crown(int c, int r)
    {
        bool Leaf(int dc, int dr) => Is(c + dc, r + dr) == What.Solid && Kind(c + dc, r + dr) == SideLand.Kind.Leaves;
        bool edge = !Leaf(-1, 0) || !Leaf(1, 0) || r > 0 && !Leaf(0, -1) || !Leaf(0, 1) || !Leaf(-1, 1) || !Leaf(1, 1);
        int group = Code(c, r) >> 6;
        for (int i = 0; i < (edge ? 4 : 3); i++)
        {
            uint h = Chance(c * 7 + i, r, 421);
            float x = (c + 0.5f) * Square + ((h & 255) / 255f - 0.5f) * 13, y = (r + 0.5f) * Square + ((h >> 8 & 255) / 255f - 0.5f) * 12, size = 10.5f + (h >> 16 & 15) / 3.6f;
            Leafy(x, y, i switch { 0 => -1, 1 => -11, 2 => -21, _ => -30 } + ((h >> 20 & 15) - 7) / 2.5f, size, group, i == 0 ? 0.90f + (h >> 24 & 15) / 50f : 0.78f, (int)h);
        }
        if (edge) return;
        // (deep in it, the dark between them)
        int D(float x, float y) => _to.Add(x, High - y, -15, 0, 0, 1, (group * 8 + 1) * 4 + 2, High + 4, 0xFFFFFFFF, Matter.Picture, 0.3f);
        float x0 = c * Square, y0 = r * Square;
        _to.Square(D(x0, y0), D(x0 + Square, y0), D(x0, y0 + Square), D(x0 + Square, y0 + Square));
    }

    private void Bushes(int c, int r)
    {
        for (int i = 0; i < 5; i++)
        {
            uint h = Chance(c * 11 + i, r, 431);
            float x = c * Square + (i % 3 + 0.5f) * 5.3f + ((h & 255) / 255f - 0.5f) * 5, size = 4.6f + (h >> 8 & 15) / 5f;
            Leafy(x, (r + 1) * Square - size * 0.62f, i < 3 ? -16 - (h >> 12 & 7) : -26 - (h >> 12 & 7), size, Code(c, r) >> 6, 0.72f + (h >> 20 & 15) / 60f, (int)h);
        }
    }

    // Blades of grass along the edge of the ground, and here and there behind.
    private void Blades(int c, int r)
    {
        float y0 = r * Square;
        for (int i = 0; i < 26; i++)
        {
            uint h = Chance(c * 31 + i, r, 401);
            float x = c * Square + (h & 255) / 16f, z = i < 12 ? Front - 1.2f - (h >> 8 & 15) / 8f : _back * 0.9f + (Front - _back * 0.9f) * (h >> 8 & 255) / 255f, tall = 2.2f + (h >> 16 & 15) / 5f, lean = ((h >> 20 & 15) - 7) / 6f, w = 0.55f;
            uint tint = Dim(0xFFFFFFFF, 0.75f + (h >> 24 & 15) / 40f);
            int a = _to.Add(x - w, High - y0 - 0.5f, z, 0, 1, 0.5f, U(x), y0 + 3, tint, Matter.Grass, 0.7f), b = _to.Add(x + w, High - y0 - 0.5f, z, 0, 1, 0.5f, U(x), y0 + 3, tint, Matter.Grass, 0.7f);
            int top = _to.Add(x + lean, High - y0 + tall, z + 0.3f, 0, 1, 0.5f, U(x), y0 + 1.5f, tint, Matter.Grass, 1, 0.35f);
            _to.Triangle(a, b, top);
        }
    }

    // ---- water, or what burns in the depths

    private void Pool(int c, int r)
    {
        var kind = Kind(c, r);
        bool top = kind == SideLand.Kind.WaterTop && r >= 0 || r > 0 && Is(c, r - 1) != What.Water;
        float x0 = c * Square, y0 = r * Square + (top ? 4 : 0), y1 = r * Square + Square;
        int group = Code(c, r) >> 6;
        float u = (group * 8 + 5) * 4 + 2;
        int F(float x, float y, float z, float ny, float nz, float sky) => _to.Add(x, High - y, z, 0, ny, nz, u, High + 4, 0xFFFFFFFF, Matter.Pool, sky);
        _to.Square(F(x0, y0, Front - 1, 0, 1, 1), F(x0 + Square, y0, Front - 1, 0, 1, 1), F(x0, y1, Front - 1, 0, 1, 0.7f), F(x0 + Square, y1, Front - 1, 0, 1, 0.7f));
        if (!top) return;
        const int deep = 5;
        uint tone = _land.ToneOf(group, 40);
        // (what burns mirrors nothing: it shines)
        if ((tone & 255) > 110 && (tone & 255) > (tone >> 16 & 255) * 3 / 2)
        {
            int B(float x, float z) => _to.Add(x, High - y0, z, 0, 1, 0, u, High + 4, 0xFFFFFFFF, Matter.Pool, 1);
            _to.Square(B(x0, Front - 1), B(x0 + Square, Front - 1), B(x0, _back), B(x0 + Square, _back));
            return;
        }
        for (int i = 0; i < Square; i += 8)
            for (int k = 0; k < deep; k++)
            {
                int W(float a, int d) => _water.Add(x0 + a, High - y0, Front - 1 + (_back - Front) * d / deep, 0, 1, 0, u, High + 4, 0xFFFFFFFF, Matter.Pool, 1);
                _water.Square(W(i, k), W(i + 8, k), W(i, k + 1), W(i + 8, k + 1));
            }
    }

    private float? WaterLevel()
    {
        for (int r = 1; r < Rows; r++)
            for (int x = _place.From; x < _place.To; x += Square)
                if (Is(x / Square, r) == What.Water && Is(x / Square, r - 1) != What.Water) return High - r * Square - 4;
        return null;
    }

    // ---- what is only drawn: round toward its outline

    private void Drawn(int first)
    {
        const int reach = 9;
        int x0 = first * Square, w = Across * Square + 2 * reach, h = High + 2 * reach;
        var far = new float[w * h];
        bool any = false;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int px = x0 + x - reach, py = Math.Clamp(y - reach, 0, High - 1);
                bool there = Is(px >> 4, py >> 4) == What.Open && _drawn(px, py) && !Built(Code(px >> 4, py >> 4)) || Is(px >> 4, py >> 4) == What.Solid;
                far[y * w + x] = there ? 99 : 0;
                any |= there;
            }
        if (!any) return;
        for (int y = 1; y < h; y++) for (int x = 1; x < w - 1; x++) { ref float f = ref far[y * w + x]; f = Math.Min(f, Math.Min(Math.Min(far[y * w + x - 1], far[(y - 1) * w + x]) + 1, Math.Min(far[(y - 1) * w + x - 1], far[(y - 1) * w + x + 1]) + 1.41f)); }
        for (int y = h - 2; y >= 0; y--) for (int x = w - 2; x >= 1; x--) { ref float f = ref far[y * w + x]; f = Math.Min(f, Math.Min(Math.Min(far[y * w + x + 1], far[(y + 1) * w + x]) + 1, Math.Min(far[(y + 1) * w + x + 1], far[(y + 1) * w + x - 1]) + 1.41f)); }
        float At(int x, int y)
        {
            int cx = Math.Clamp(x - x0 + reach, 0, w - 1), cy = Math.Clamp(y + reach, 0, h - 1);
            return Dome(far[cy * w + cx], 8);
        }
        const int step = 2;
        var made = new Dictionary<(int, int, bool), int>();
        for (int y = 0; y < High; y += step)
            for (int x = x0; x < x0 + Across * Square; x += step)
            {
                if (Town && (x < _place.From || x >= _place.To)) continue;      // (past its ends its picture is the last of it again: what is built there is enough)
                if (Is(x >> 4, y >> 4) != What.Open || Built(Code(x >> 4, y >> 4))) continue;
                if (!_drawn(x, y) && !_drawn(x + 1, y) && !_drawn(x, y + 1) && !_drawn(x + 1, y + 1)) continue;
                if (Kind(x >> 4, y >> 4) == SideLand.Kind.Fringe) continue;
                const bool low = false;
                int V(int vx, int vy)
                {
                    if (made.TryGetValue((vx, vy, low), out int had)) return had;
                    float thick = low ? 7 : 8, z = (low ? -10 : Inside(_behind) ? -30 : -28) + At(vx, vy) * thick + (low ? (Noise(vx / 5f, vy / 4f, 383) - 0.5f) * 5 : 0);
                    float nx = (At(vx - 2, vy) - At(vx + 2, vy)) * thick, ny = (At(vx, vy + 2) - At(vx, vy - 2)) * thick;
                    return made[(vx, vy, low)] = P(vx, vy, z, nx, ny, 4, vx, vy, Matter.Picture, 0.85f);
                }
                _to.Square(V(x, y), V(x + step, y), V(x, y + step), V(x + step, y + step));
            }
    }

    // ---- the wall behind all, where one is inside

    private static readonly uint[] s_stone = [Hex(0x2A2834), Hex(0x343240)], s_rock = [Hex(0x2C2430), Hex(0x3A3038)];

    private void Wall(int first)
    {
        float x0 = first * Square;
        if (_behind == SideArt.Behind.Wall)
        {
            for (int row = -6; row < Rows * 2; row++)
                for (int n = 0; n < Across + 1; n++)
                {
                    float left = x0 + n * 16 - (row & 1) * 8, a = Math.Max(x0, left), b = Math.Min(x0 + Across * Square, left + 16), y = row * 8;
                    if (b <= a) continue;
                    uint h = Chance((int)(left / 8) + 4096, row, 411);
                    uint c = Dim(Mix(s_stone[0], s_stone[1], (h & 255) / 255f), 0.8f + (h >> 8 & 255) / 255f * 0.45f);
                    float z = _back + (h >> 16 & 255) / 255f * 1.2f;
                    int F(float x, float y_, float z_, float nx, float ny, uint col, float sky) => _to.Add(x, High - y_, z_, nx, ny, 1, 1, High + 4, col, Matter.Plain, sky);
                    float l = a + (a == left ? 0.5f : 0), r = b - (b == left + 16 ? 0.5f : 0);
                    int p = F(l + 0.6f, y + 1.1f, z + 1.4f, 0, 0, c, 0.6f), q = F(r - 0.6f, y + 1.1f, z + 1.4f, 0, 0, c, 0.6f), s = F(l + 0.6f, y + 6.9f, z + 1.4f, 0, 0, c, 0.55f), t = F(r - 0.6f, y + 6.9f, z + 1.4f, 0, 0, c, 0.55f);
                    uint dark = Dim(c, 0.25f);
                    int p2 = F(a, y, _back, -1, 1, dark, 0.3f), q2 = F(b, y, _back, 1, 1, dark, 0.3f), s2 = F(a, y + 8, _back, -1, -1, dark, 0.3f), t2 = F(b, y + 8, _back, 1, -1, dark, 0.3f);
                    _to.Square(p, q, s, t); _to.Square(p2, q2, p, q); _to.Square(s, t, s2, t2); _to.Square(p2, p, s2, s); _to.Square(q, q2, t, t2);
                }
            return;
        }
        float Rough(float x, float y) => (Noise(x / 23f, y / 17f, 412) - 0.5f) * 15 + (Noise(x / 8f, y / 6f, 413) - 0.5f) * 6;
        const int step = 8;
        int across = Across * Square / step + 1;
        var last = new int[across];
        for (int y = -Above * Square; y <= High; y += step)
        {
            var line = new int[across];
            for (int i = 0; i < across; i++)
            {
                float x = x0 + i * step;
                uint c = Dim(Mix(s_rock[0], s_rock[1], Noise(x / 15f, y / 11f, 414)), 0.8f + 0.5f * Noise(x / 6f, y / 5f, 415));
                line[i] = _to.Add(x, High - y, _back + Rough(x, y), Rough(x - 3, y) - Rough(x + 3, y), Rough(x, y + 3) - Rough(x, y - 3), 6, 1, High + 4, c, Matter.Plain, 0.55f);
                if (y > -Above * Square && i > 0) _to.Square(last[i - 1], last[i], line[i - 1], line[i]);
            }
            last = line;
        }
    }
}
