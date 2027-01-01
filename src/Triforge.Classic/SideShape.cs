namespace Triforge.Classic;

/// <summary>What a cell (8 x 8 points) of a place seen from its side is.</summary>
public enum SideCell : byte
{
    /// <summary>Nothing: one sees the wall behind it.</summary>
    Open,
    /// <summary>Stone, earth: its front is the picture's.</summary>
    Solid,
    /// <summary>A ladder in the open.</summary>
    Ladder,
}

/// <summary>
/// A place seen from its side in three dimensions, as a doll's house is: what is solid comes forward, what is open goes back to a wall behind it, and who is there
/// walks between the two (at z 0). The game tells what each cell is and gives its picture; the rest is the same for any of them.
/// </summary>
public sealed class SideShape
{
    public const int Cell = 8;
    /// <summary>Where the front of what is solid is, and the wall behind what is open.</summary>
    public const float Front = 5, Back = -30;
    private const float Edge = 1.3f;

    private readonly Shaper _to = new();
    private readonly uint[] _picture;
    private readonly int _columns, _rows, _wide, _high, _besides, _above, _below;
    private readonly Func<int, int, SideCell> _cells;
    private readonly (int X, int Y, int W, int H) _wall;

    /// <summary>What is solid is built of bricks, each a stone of its own: the colour of the one at that cell (asked past the edges too). Null: its front is the picture.</summary>
    public Func<int, int, uint>? Brick;
    /// <summary>The wall behind is rough rock of that colour; 0: the picture's wall.</summary>
    public uint Rock;

    /// <param name="picture">the place as it is drawn, without who is in it</param>
    /// <param name="cells">what the cell of that column and row is; asked past the place's edges too</param>
    /// <param name="wall">a part of the picture that shows the bare wall and can go on and on (with half a part of it more on each side): behind what is open, on the sides of what is solid, past the edges</param>
    /// <param name="besides">how many cells it goes on for on its left and right, above and below</param>
    public SideShape(uint[] picture, int wide, int high, Func<int, int, SideCell> cells, (int X, int Y, int W, int H) wall, int besides, int above, int below)
    {
        (_picture, _wide, _high, _cells, _wall, _besides, _above, _below) = (picture, wide, high, cells, wall, besides, above, below);
        (_columns, _rows) = (wide / Cell, high / Cell);
    }

    private bool Solid(int c, int r) => _cells(c, r) == SideCell.Solid;

    // A corner at a point of the place; its picture: its own where it is seen from the front, else the wall's at that other point (of a piece whose middle is at Mx, My).
    private int P(float x, float line, float z, float nx, float ny, float nz, (float X, float Y, float Mx, float My)? of, float sky)
    {
        var (u, v) = (x, line);
        if (of is { } o)
            (u, v) = (o.X - MathF.Floor((o.Mx - _wall.X) / _wall.W) * _wall.W, o.Y - MathF.Floor((o.My - _wall.Y) / _wall.H) * _wall.H);
        return _to.Add(x, _high - line, z, nx, ny, nz, Math.Clamp(u, 0.02f, _wide - 0.02f), Math.Clamp(v, 0.02f, _high - 0.02f), 0xFFFFFFFF, Matter.Picture, sky, 0, 0.12f);
    }

    public ClassicPlace Make(int worldX, int worldY, uint ladder)
    {
        for (int r = -_above; r < _rows + _below; r++)
            for (int c = -_besides; c < _columns + _besides; c++)
                if (!Solid(c, r)) Hollow(c, r);
                else if (Brick == null) Stone(c, r);
        if (Brick != null) Bricks();
        for (int c = 0; c < _columns; c++)
            for (int r = -_above; r < _rows; r++)
            {
                if (_cells(c, r) != SideCell.Ladder || _cells(c - 1, r) == SideCell.Ladder) continue;
                int w = 1;
                while (_cells(c + w, r) == SideCell.Ladder) w++;
                Ladder(c * Cell, r * Cell, w * Cell, ladder);
            }
        var made = _to.Made(_picture, _wide, _high, worldX, worldY);
        made.FromSide = true;
        made.Besides = _besides * Cell;
        return made;
    }

    // ---- what is solid: its front, whose edges are broken where it ends

    private void Stone(int c, int r)
    {
        float x0 = c * Cell, x1 = x0 + Cell, y0 = r * Cell, y1 = y0 + Cell;
        bool inside = c >= 0 && c < _columns && r >= 0 && r < _rows, L = !Solid(c - 1, r), R = !Solid(c + 1, r), U = !Solid(c, r - 1), D = !Solid(c, r + 1);
        float l = L ? x0 + Edge : x0, e = R ? x1 - Edge : x1, t = U ? y0 + Edge : y0, b = D ? y1 - Edge : y1;
        // (the flat front keeps its own picture; past the edges, the wall's)
        int F(float x, float y, float z, float nx, float ny) => P(x, y, z, nx, ny, 1, inside ? null : (x, y, x0 + Cell / 2f, y0 + Cell / 2f), 1);
        _to.Square(F(l, t, Front, 0, 0), F(e, t, Front, 0, 0), F(l, b, Front, 0, 0), F(e, b, Front, 0, 0));
        const float low = Front - Edge;
        if (U) _to.Square(F(x0, y0, low, 0, 1.2f), F(x1, y0, low, 0, 1.2f), F(l, t, Front, 0, 1.2f), F(e, t, Front, 0, 1.2f));
        if (D) _to.Square(F(l, b, Front, 0, -1.2f), F(e, b, Front, 0, -1.2f), F(x0, y1, low, 0, -1.2f), F(x1, y1, low, 0, -1.2f));
        if (L) _to.Square(F(x0, y0, low, -1.2f, 0), F(l, t, Front, -1.2f, 0), F(x0, y1, low, -1.2f, 0), F(l, b, Front, -1.2f, 0));
        if (R) _to.Square(F(e, t, Front, 1.2f, 0), F(x1, y0, low, 1.2f, 0), F(e, b, Front, 1.2f, 0), F(x1, y1, low, 1.2f, 0));
        // (the corner of an opening, where two such edges meet: the little that is left between them)
        for (int i = 0; i < 4; i++)
        {
            int dx = (i & 1) * 2 - 1, dy = (i & 2) - 1;
            if (!Solid(c + dx, r) || !Solid(c, r + dy) || Solid(c + dx, r + dy)) continue;
            float x = dx < 0 ? x0 : x1, y = dy < 0 ? y0 : y1;
            _to.Triangle(F(x, y, Front, 0, -dy), F(x, y, low, 0, -dy), F(x + dx * Edge, y, Front, 0, -dy));
            _to.Triangle(F(x, y, Front, dx, 0), F(x, y, low, dx, 0), F(x, y + dy * Edge, Front, dx, 0));
        }
    }

    // The same of bricks, two cells long and one high, each row half a brick further; cut where the stone ends. Dark mortar between them.
    private void Bricks()
    {
        for (int r = -_above; r < _rows + _below; r++)
            for (int c = -_besides; c < _columns + _besides; c++)
            {
                if (!Solid(c, r)) continue;
                bool second = (c + r & 1) != 0 && c < _columns + _besides - 1 && Solid(c + 1, r);
                if ((c + r & 1) == 0 && c > -_besides && Solid(c - 1, r)) continue;   // (the second half of the one before)
                uint own = Brick!(c, r), h = Paint.Chance(c, r, 411);
                float tone = (0.84f + (h & 255) / 255f * 0.32f) * Far(c, r), out_ = Front + ((h >> 8 & 255) / 255f - 0.5f) * 1.1f, lean = ((h >> 16 & 255) / 255f - 0.5f) * 0.16f;
                _stones.Add((c * Cell, r * Cell, second ? 2 * Cell : Cell, Paint.Dim(own, tone), out_, lean));
            }
        foreach (var (x, line, w, colour, front, lean) in _stones)
        {
            const float gap = 0.45f, edge = 0.95f, foot = Front - 2.6f;
            float x0 = x + gap, x1 = x + w - gap, y1 = _high - line - gap, y0 = _high - line - Cell + gap;
            uint mortar = Paint.Dim(colour, 0.30f);
            int A(float ax, float ay, float z, float nx, float ny, float nz, uint c, float sky) => _to.Add(ax, ay, z, nx, ny, nz, ax, ay, c, Matter.Plain, sky, 0, 0.18f);
            // its face, its four broken edges, and the mortar round it
            int[] face = [A(x0 + edge, y1 - edge, front, lean, 0.05f, 1, colour, 1), A(x1 - edge, y1 - edge, front, lean, 0.05f, 1, colour, 1), A(x0 + edge, y0 + edge, front, lean, -0.05f, 1, colour, 0.94f), A(x1 - edge, y0 + edge, front, lean, -0.05f, 1, colour, 0.94f)];
            _to.Square(face[0], face[1], face[2], face[3]);
            void Side(float ax, float ay, float bx, float by, float cx, float cy, float dx, float dy, float nx, float ny)
            {
                // (a, b: on the face; c, d: at the brick's foot)
                int a = A(ax, ay, front, nx, ny, 1, colour, 1), b = A(bx, by, front, nx, ny, 1, colour, 1), e = A(cx, cy, front - edge, nx, ny, 0.35f, colour, 0.8f), f = A(dx, dy, front - edge, nx, ny, 0.35f, colour, 0.8f);
                int g = A(cx, cy, foot, nx, ny, 0, mortar, 0.35f), i = A(dx, dy, foot, nx, ny, 0, mortar, 0.35f);
                _to.Square(a, b, e, f);
                _to.Square(e, f, g, i);
            }
            Side(x0 + edge, y1 - edge, x1 - edge, y1 - edge, x0, y1, x1, y1, 0, 1);
            Side(x0 + edge, y0 + edge, x1 - edge, y0 + edge, x0, y0, x1, y0, 0, -1);
            Side(x0 + edge, y1 - edge, x0 + edge, y0 + edge, x0, y1, x0, y0, -1, 0);
            Side(x1 - edge, y1 - edge, x1 - edge, y0 + edge, x1, y1, x1, y0, 1, 0);
            _to.Square(A(x, _high - line, foot, 0, 0, 1, mortar, 0.5f), A(x + w, _high - line, foot, 0, 0, 1, mortar, 0.5f), A(x, _high - line - Cell, foot, 0, 0, 1, mortar, 0.5f), A(x + w, _high - line - Cell, foot, 0, 0, 1, mortar, 0.5f));
        }
    }

    // (past the place's own edges the light goes: one looks at the place)
    private float Far(int c, int r)
    {
        float dx = Math.Max(0, Math.Max(-c, c - _columns + 1)), dy = Math.Max(0, Math.Max(-r, r - _rows + 1));
        return 1 / (1 + 0.018f * (dx * dx + dy * dy * 1.5f) / (1 + 0.10f * (dx + dy)) + 0.05f * (dx + dy));
    }

    private readonly List<(float X, float Line, float W, uint Colour, float Front, float Lean)> _stones = new();

    // How far the rough rock stands out at a point.
    private static float Rough(float x, float y) => (Paint.Noise(x / 17f, y / 13f, 412) - 0.5f) * 12 + (Paint.Noise(x / 7f, y / 5.5f, 413) - 0.5f) * 5.5f;

    // ---- what is open: the wall behind it, and the sides of what is solid around it

    private void Hollow(int c, int r)
    {
        float x0 = c * Cell, y0 = r * Cell;
        int parts = Rock != 0 ? 4 : 2;
        // how much light comes there: less far from the front, less in the corners
        float Sky(float x, float y, float z)
        {
            float s = 0.42f + 0.58f * (z - Back) / (Front - Back);
            for (int dy = -1; dy <= 1; dy++)
                for (int dx = -1; dx <= 1; dx++)
                {
                    int cx = (int)MathF.Floor((x + dx * 3.5f) / Cell), cy = (int)MathF.Floor((y + dy * 3.5f) / Cell);
                    if ((dx, dy) != (0, 0) && Solid(cx, cy)) s -= z < Back + 1 ? 0.045f : 0.02f;
                }
            return Math.Clamp(s, 0.06f, 1);
        }
        float step = Cell / (float)parts;
        for (int j = 0; j < parts; j++)
            for (int i = 0; i < parts; i++)
            {
                int B(int a, int b)
                {
                    float x = x0 + (i + a) * step, y = y0 + (j + b) * step;
                    if (Rock != 0)
                        return _to.Add(x, _high - y, Back + Rough(x, y), Rough(x - 1.5f, y) - Rough(x + 1.5f, y), Rough(x, y + 1.5f) - Rough(x, y - 1.5f), 2.2f, x, y, Paint.Dim(Rock, 0.72f + 0.7f * Paint.Noise(x / 11f, y / 7f, 414)), Matter.Plain, Sky(Math.Clamp(x, x0 + 0.1f, x0 + Cell - 0.1f), Math.Clamp(y, y0 + 0.1f, y0 + Cell - 0.1f), Back));
                    return P(x, y, Back, 0, 0, 1, (x, y, x0 + Cell / 2f, y0 + Cell / 2f), Sky(Math.Clamp(x, x0 + 0.1f, x0 + Cell - 0.1f), Math.Clamp(y, y0 + 0.1f, y0 + Cell - 0.1f), Back));
                }
                _to.Square(B(0, 0), B(1, 0), B(0, 1), B(1, 1));
            }
        float near = Brick != null ? Front - 2.6f : Front - Edge;
        const int deep = 4;
        for (int side = 0; side < 4; side++)
        {
            var (dx, dy) = side switch { 0 => (-1, 0), 1 => (1, 0), 2 => (0, -1), _ => (0, 1) };
            if (!Solid(c + dx, r + dy)) continue;
            if (Brick != null)
            {
                // slabs, going back: each its own, with its edges broken
                uint own = Brick(c + dx, r + dy);
                float at = near + 2.4f;
                for (int k = 0; at > Back - 6; k++)
                {
                    float deepness = 9 + (Paint.Chance(c * 4 + side, r, 420 + k) & 255) / 255f * 2, to = at - deepness;
                    uint tone = Paint.Dim(own, (0.86f + (Paint.Chance(c * 4 + side, r, 430 + k) & 255) / 255f * 0.3f) * (dy < 0 ? 0.7f : 1));
                    Slab(c, r, dx, dy, at, to, tone, z => Sky(x0 + Cell / 2f - dx * 0.5f, y0 + Cell / 2f - dy * 0.5f, z) * (dy < 0 ? 0.5f : dy > 0 ? 1.1f : 0.85f));
                    at = to;
                }
                continue;
            }
            for (int k = 0; k < deep; k++)
            {
                float mid = near + (Back - near) * (k + 0.5f) / deep + 64;
                int S(int a, int d)
                {
                    float z = near + (Back - near) * (k + d) / deep;
                    float x = dx < 0 ? x0 : dx > 0 ? x0 + Cell : x0 + a * Cell, y = dy < 0 ? y0 : dy > 0 ? y0 + Cell : y0 + a * Cell;
                    float sky = Sky(x0 + Cell / 2f - dx * 0.5f, y0 + Cell / 2f - dy * 0.5f, z) * (dy < 0 ? 0.55f : dy > 0 ? 1.1f : 0.85f);
                    // (its bricks run along it, into the depth)
                    return P(x, y, z, -dx, dy, 0, dx != 0 ? (z + 64, y, mid, y0 + Cell / 2f) : (x, z + 64, x0 + Cell / 2f, mid), sky);
                }
                _to.Square(S(0, 0), S(1, 0), S(0, 1), S(1, 1));
            }
        }
    }

    // A slab of the side of what is solid, seen from cell c, r in that direction, from one depth to another.
    private void Slab(int c, int r, int dx, int dy, float from, float to, uint colour, Func<float, float> sky)
    {
        float x0 = c * Cell, top = _high - r * Cell;
        // (a: along it, 0 to 1; up: how much it stands out)
        int A(float a, float z, float up, float na, float nz, uint col)
        {
            float x = dx < 0 ? x0 + up : dx > 0 ? x0 + Cell - up : x0 + a * Cell, y = dy < 0 ? top - up : dy > 0 ? top - Cell + up : top - a * Cell;
            return _to.Add(x, y, z, dx != 0 ? -dx : na, dy != 0 ? dy : -na, nz, x + z, y, col, Matter.Plain, Math.Clamp(sky(z), 0, 1), 0, 0.2f);
        }
        const float e = 0.07f, d = 0.6f, rise = 0.5f;
        uint dark = Paint.Dim(colour, 0.45f);
        int[] o = [A(0, from, 0, -0.8f, 0.8f, dark), A(1, from, 0, 0.8f, 0.8f, dark), A(1, to, 0, 0.8f, -0.8f, dark), A(0, to, 0, -0.8f, -0.8f, dark)];
        int[] n = [A(e, from - d, rise, 0, 0, colour), A(1 - e, from - d, rise, 0, 0, colour), A(1 - e, to + d, rise, 0, 0, colour), A(e, to + d, rise, 0, 0, colour)];
        for (int i = 0; i < 4; i++) _to.Square(o[i], o[(i + 1) % 4], n[i], n[(i + 1) % 4]);
        _to.Square(n[0], n[1], n[3], n[2]);
    }

    // ---- a ladder's cells: two rails, and rungs

    private void Ladder(float x, float line, float width, uint colour)
    {
        float y = _high - line - Cell;
        void Bar(float ax, float ay, float w, float h, float z, float d, float light)
        {
            uint c = Paint.Dim(colour, light);
            _to.Flat(ax, ay + h, z + d, (w, 0, 0), (0, -h, 0), (0, 0, 1, 1), c, Matter.Plain, 0.9f, 0.9f, 0.3f);
            _to.Flat(ax, ay + h, z, (w, 0, 0), (0, 0, d), (0, 0, 1, 1), c, Matter.Plain, 1, 1, 0.3f);
            _to.Flat(ax, ay, z + d, (w, 0, 0), (0, 0, -d), (0, 0, 1, 1), c, Matter.Plain, 0.4f);
            _to.Flat(ax, ay + h, z, (0, 0, d), (0, -h, 0), (0, 0, 1, 1), c, Matter.Plain, 0.7f);
            _to.Flat(ax + w, ay + h, z + d, (0, 0, -d), (0, -h, 0), (0, 0, 1, 1), c, Matter.Plain, 0.7f);
        }
        Bar(x + 0.8f, y, 2, Cell, -9, 2.2f, 0.85f);
        Bar(x + width - 2.8f, y, 2, Cell, -9, 2.2f, 0.85f);
        for (int i = 0; i < 2; i++) Bar(x + 2.4f, y + 1 + i * 4, width - 4.8f, 1.5f, -8.6f, 1.5f, 1.1f);
    }
}
