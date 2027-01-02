using Triforge.Classic;
using static Triforge.Classic.Paint;

namespace Triforge.Zelda1.Art;

/// <summary>What is around a room in an open dungeon, a bit for each side (right, left, down, up): a room one sees, and an open way into it.</summary>
internal readonly record struct RoomSides(byte Beside, byte Ways)
{
    public bool Has(int side) => (Beside >> side & 1) != 0;
    public bool Through(int side) => (Ways >> side & 1) != 0;
}

/// <summary>A dungeon's room in three dimensions (the Diorama): its floor, its four walls that lean back, its open doors with the way behind them, its blocks and statues.</summary>
internal static class RoomShape
{
    private const int Wide = World.TileMapWidth, High = World.TileMapHeight;
    private const int In = 32;                                   // how wide the walls are on the picture
    private const float Half = 9.5f;                             // of a way's width
    private const float Sill = 9, Rises = 0.72f;                 // (the wall before a way through it is low, or one would not see who goes there; from there on it comes up to the corner)
    private const float Tall = 31, Low = 19, Lean = 13, LeanSouth = 21;
    public const byte Block = 0xB0, StatueA = 0x94, StatueB = 0xB4, Stairs = 0x70, Water = 0xF4, Void = 0x24, Hollow = 0xF3, Ladder = 0x6F;

    /// <param name="picture">the room as it is drawn, without who is in it (256 x 176)</param>
    /// <param name="tiles">its tiles</param>
    /// <param name="open">its doors (right, left, down, up) that one can go through now</param>
    public static ClassicPlace Make(uint[] picture, byte[] tiles, bool[] open, int worldX, int worldY, RoomSides sides = default)
    {
        var to = new Shaper();
        var water = new Shaper();
        // (the console's colours are paint: on stone in real light they are quieter)
        picture = Array.ConvertAll(picture, Quiet);
        uint stone = Middle(picture, 8, 8, 24, 8);
        Floor(to, water, picture, tiles, stone);
        uint ground = Dim(Middle(picture, 112, 72, 32, 32), 0.9f);
        if ((ground & 255) + (ground >> 8 & 255) + (ground >> 16 & 255) < 120) ground = Dim(stone, 0.8f);   // (a floor of nothing but dark)
        Walls(to, picture, open, sides, ground);
        // what is on top of the walls: their stone, as far as the room goes, into the dark
        uint rim = Dim(stone, 0.80f), end = Dim(stone, 0.10f);
        float l = In - Lean, r = Wide - In + Lean, t = In - Lean, b = High - In + LeanSouth;
        void Rim((float X, float Z) a, (float X, float Z) b, (float X, float Z) outA, (float X, float Z) outB, float ya, float yb, int side)
        {
            bool on = sides.Has(side);   // (it goes on into the next room's)
            if (on)
            {
                // flagstones, two rows of them to the border, each a little another colour, a dark joint around
                (float X, float Y, float Z) At(float s, float k)
                {
                    float ix = a.X + (b.X - a.X) * s, iz = a.Z + (b.Z - a.Z) * s, ox = outA.X + (outB.X - outA.X) * s, oz = outA.Z + (outB.Z - outA.Z) * s;
                    return (ix + (ox - ix) * k, ya + (yb - ya) * s, iz + (oz - iz) * k);
                }
                void Stone(float s0, float s1, float k0, float k1, float down, uint c)
                {
                    int V(float s, float k) { var (x, y, z) = At(s, k); return to.Add(x, y - down, z, 0, 1, 0, 0, 0, c, Matter.Plain, down > 0 ? 0.35f : 1); }
                    to.Square(V(s0, k0), V(s1, k0), V(s0, k1), V(s1, k1));
                }
                float length = Math.Abs(b.X - a.X) + Math.Abs(b.Z - a.Z), deep = Math.Abs(outA.X - a.X) < 1 ? Math.Abs(outA.Z - a.Z) : Math.Abs(outA.X - a.X);
                Stone(0, 1, 0, 1, 0.9f, Dim(stone, 0.34f));
                for (int row = 0; row < 2; row++)
                {
                    int n = Math.Max(1, (int)MathF.Round(length / (row == 0 ? 15 : 19)));
                    for (int i = 0; i < n; i++)
                    {
                        uint what = Chance((int)(a.X + a.Z * 3) + i, side * 2 + row, 411);
                        float js = 0.5f / length, jk = 0.5f / deep;
                        Stone(i / (float)n + js, (i + 1f) / n - js, row * 0.5f + jk, row * 0.5f + 0.5f - jk, 0, Dim(stone, 0.62f + (what & 255) / 255f * 0.16f));
                    }
                }
                return;
            }
            const int steps = 4;
            int la = 0, lb = 0;
            for (int i = 0; i <= steps; i++)
            {
                float k = i / (float)steps;
                uint c = Mix(rim, end, k);
                int pa = to.Add(a.X + (outA.X - a.X) * k, ya, a.Z + (outA.Z - a.Z) * k, 0, 1, 0, 0, 0, c, Matter.Plain, 1 - 0.8f * k), pb = to.Add(b.X + (outB.X - b.X) * k, yb, b.Z + (outB.Z - b.Z) * k, 0, 1, 0, 0, 0, c, Matter.Plain, 1 - 0.8f * k);
                if (i > 0) to.Square(la, lb, pa, pb);
                (la, lb) = (pa, pb);
            }
        }
        // (the side walls come down to the one before the eye: Walls)
        float half = (High / 2f + (High / 2f - In + LeanSouth) * 0.5f);
        const float mx = Wide / 2f, mz = High / 2f;
        // (cut where one goes through)
        void Along(float z, float edge, float y, int side)
        {
            if (!sides.Through(side)) { Rim((l, z), (r, z), (0, edge), (Wide, edge), y, y, side); return; }
            Rim((l, z), (mx - Half, z), (0, edge), (mx - Half, edge), y, y, side);
            Rim((mx + Half, z), (r, z), (mx + Half, edge), (Wide, edge), y, y, side);
        }
        void Aside(float x, float edge, int side)
        {
            if (!sides.Through(side)) Rim((x, t), (x, half), (edge, 0), (edge, half), Tall, Tall, side);
            else
            {
                Rim((x, t), (x, mz - Half), (edge, 0), (edge, mz - Half), Tall, Tall, side);
                float up = mz + Rises * (b - mz);
                Rim((x, mz + Half), (x, up), (edge, mz + Half), (edge, up), Sill, Sill, side);
                Rim((x, up), (x, b), (edge, up), (edge, High), Sill, Low, side);
                return;
            }
            Rim((x, half), (x, b), (edge, half), (edge, High), Tall, Low, side);
        }
        Along(t, 0, Tall, 3);
        Aside(l, 0, 1);
        Aside(r, Wide, 0);
        Along(b, High, Low, 2);
        if (!sides.Has(2)) to.Flat(0, Low, High, (Wide, 0, 0), (0, -Low - 4, 0), (0, 0, 1, 1), 0xFF000000, Matter.Dark, 0);
        return to.Made(picture, Wide, High, worldX, worldY, water);
    }

    internal static uint Quiet(uint c)
    {
        int light = (int)((c & 255) * 0.30f + (c >> 8 & 255) * 0.55f + (c >> 16 & 255) * 0.15f);
        return Mix(c, Rgb(Math.Min(255, light + 10), light, Math.Max(0, light - 4)), 0.34f);
    }

    internal static uint Middle(uint[] picture, int x, int y, int w, int h)
    {
        long r = 0, g = 0, b = 0; int n = 0;
        for (int j = y; j < y + h; j++)
            for (int i = x; i < x + w; i++)
            {
                uint c = picture[j * Wide + i];
                if ((c & 0xFFFFFF) == 0) continue;
                r += c & 255; g += c >> 8 & 255; b += c >> 16 & 255; n++;
            }
        return n == 0 ? Rgb(60, 60, 70) : Rgb((int)(r / n), (int)(g / n), (int)(b / n));
    }

    private static byte At(byte[] tiles, int cx, int cy) => tiles[cy / 8 * World.Columns + cx / 8];

    private static void Floor(Shaper to, Shaper water, uint[] picture, byte[] tiles, uint stone)
    {
        bool Is(int cx, int cy, byte tile) => cx is >= In and < Wide - In && cy is >= In and < High - In && At(tiles, cx, cy) == tile;
        // the shade at the foot of the walls and around the blocks
        var shade = new float[Wide * High];
        for (int y = In; y < High - In; y++)
            for (int x = In; x < Wide - In; x++)
            {
                float d = Math.Min(Math.Min(x - In, Wide - In - 1 - x), Math.Min(y - In, High - In - 1 - y)), s = 1 - 0.42f * MathF.Exp(-d / 5f);
                int cx = x & ~15, cy = y & ~15;
                for (int j = -1; j <= 1; j++)
                    for (int i = -1; i <= 1; i++)
                    {
                        int bx = cx + i * 16, by = cy + j * 16;
                        if ((i, j) == (0, 0) || !(Is(bx, by, Block) || Is(bx, by, StatueA) || Is(bx, by, StatueB))) continue;
                        float ex = Math.Max(0, Math.Max(bx - x, x - bx - 15)), ey = Math.Max(0, Math.Max(by - y, y - by - 15));
                        s *= 1 - 0.4f * MathF.Exp(-MathF.Sqrt(ex * ex + ey * ey) / 3.5f);
                    }
                shade[y * Wide + x] = s;
            }
        for (int cy = In; cy < High - In; cy += 16)
            for (int cx = In; cx < Wide - In; cx += 16)
            {
                byte tile = At(tiles, cx, cy);
                switch (tile)
                {
                    case Block:
                        to.Block(cx, 0, cy, 16, 11, 16, Middle(picture, cx + 2, cy + 2, 12, 12), Matter.Plain, 1.6f, (cx, cy), 0.15f);
                        continue;
                    case Water:
                    {
                        bool L = Is(cx - 16, cy, Water), R = Is(cx + 16, cy, Water), U = Is(cx, cy - 16, Water), D = Is(cx, cy + 16, Water);
                        uint wall = Dim(stone, 0.75f);
                        to.Flat(cx, -10, cy, (16, 0, 0), (0, 0, 16), (cx, cy, 16, 16), Dim(stone, 0.35f), Matter.Plain, 0.5f);
                        if (!U) to.Flat(cx, 0, cy, (16, 0, 0), (0, -10, 0), (cx, cy, 16, 10), wall, Matter.Plain, 0.9f, 0.3f);
                        if (!L) to.Flat(cx, 0, cy + 16, (0, 0, -16), (0, -10, 0), (cx, cy, 16, 10), wall, Matter.Plain, 0.9f, 0.3f);
                        if (!R) to.Flat(cx + 16, 0, cy, (0, 0, 16), (0, -10, 0), (cx, cy, 16, 10), wall, Matter.Plain, 0.9f, 0.3f);
                        int P(int x, int y)
                        {
                            float d = Math.Min(Math.Min(L ? 16 : x, R ? 16 : 16 - x), Math.Min(U ? 16 : y, D ? 16 : 16 - y));
                            return water.Add(cx + x, LandArt.WaterLevel, cy + y, 0, 1, 0, cx + x, cy + y, 0xFFFFFFFF, Matter.Picture, 0.56f + Math.Min(d, 8) / 20);
                        }
                        for (int y = 0; y < 16; y += 4) for (int x = 0; x < 16; x += 4) water.Square(P(x, y), P(x + 4, y), P(x, y + 4), P(x + 4, y + 4));
                        continue;
                    }
                    case Void:
                        to.Flat(cx, -0.5f, cy, (16, 0, 0), (0, 0, 16), (cx, cy, 16, 16), 0xFF050506, Matter.Dark, 0);
                        continue;
                    case Stairs:
                        Down(to, cx, cy, stone);
                        continue;
                    case StatueA or StatueB:
                        Statue(to, picture, cx, cy, Middle(picture, cx + 3, cy + 3, 10, 10));
                        break;
                }
                for (int y = cy; y < cy + 16; y++)
                    for (int x = cx; x < cx + 16; x++) picture[y * Wide + x] = Dim(tile is StatueA or StatueB ? Dim(stone, 0.8f) : picture[y * Wide + x], shade[y * Wide + x]);
                to.Flat(cx, 0, cy, (16, 0, 0), (0, 0, 16), (cx, cy, 16, 16), 0xFFFFFFFF, Matter.Picture, 1, 1, 0.2f);
            }
    }

    private static void Down(Shaper to, int x, int y, uint stone)
    {
        const int steps = 5;
        for (int i = 0; i < steps; i++)
        {
            float w = 16f / steps, px = x + i * w, h = -i * 2.6f;
            to.Flat(px, h, y, (w, 0, 0), (0, 0, 16), (px, y, w, 16), Dim(stone, 1.25f - i * 0.2f), Matter.Plain, 1 - i * 0.17f);
            to.Flat(px + w, h, y, (0, 0, 16), (0, -2.6f, 0), (px, y, 1, 1), Dim(stone, 0.6f), Matter.Plain, 0.8f - i * 0.16f);
        }
        to.Flat(x, 0, y, (16, 0, 0), (0, -14, 0), (x, y, 16, 14), Dim(stone, 0.8f), Matter.Plain, 0.9f, 0.05f);
    }

    // A statue of the cartridge's own drawing, on its square stone.
    private static void Statue(Shaper to, uint[] picture, int x, int y, uint stone)
    {
        to.Block(x + 0.6f, 0, y + 2.5f, 14.8f, 3.2f, 13, Dim(stone, 0.8f), Matter.Plain, 0.9f);
        const int S = 16;
        var inside = new bool[S * S];
        // its floor is what its corners are of
        uint floor = picture[y * Wide + x];
        for (int j = 0; j < S; j++)
            for (int i = 0; i < S; i++) inside[j * S + i] = Far(picture[(y + j) * Wide + x + i], floor) > 40 || i is > 3 and < 12 && j > 3;
        // (carved of one stone: what the picture draws with its colours is light and shade)
        var tones = Ramp(Mix(stone, Rgb(150, 150, 156), 0.35f));
        uint Of(int i, int j)
        {
            uint c = picture[(y + j) * Wide + x + i];
            float light = ((c & 255) * 0.3f + (c >> 8 & 255) * 0.55f + (c >> 16 & 255) * 0.15f) / 255;
            return tones[Math.Clamp((int)MathF.Round(1.6f + light * 5.2f), 1, 6)];
        }
        to.Figure(inside, S, S, Of, x, 3, y + 9.5f, 20, 4.2f, 5, 0.3f);
    }

    private static int Far(uint a, uint b) => Math.Abs((int)(a & 255) - (int)(b & 255)) + Math.Abs((int)(a >> 8 & 255) - (int)(b >> 8 & 255)) + Math.Abs((int)(a >> 16 & 255) - (int)(b >> 16 & 255));

    // ---- the walls: the picture's own, stood up; each leans back a little, the one before the eye most
    private static void Walls(Shaper to, uint[] picture, bool[] open, RoomSides sides, uint ground)
    {
        for (int side = 0; side < 4; side++)
        {
            bool flat = side >= 2;      // (2: the one below, 3: the one above)
            int length = flat ? Wide : High, mid = length / 2;
            float lean = side == 2 ? LeanSouth : Lean, tall = side == 2 ? Low : Tall;
            // a point of the wall: along it from its middle (-1 to 1), and how high (0 to 1)
            (float X, float Y, float Z, float U, float V) P(float s, float t)
            {
                float inner = mid - In, along = mid + s * (inner + In * t), out_ = In - In * t;
                float mine = mid + s * (inner + (flat ? Lean : s > 0 ? LeanSouth : Lean) * t), back = In - lean * t;
                float y = flat ? tall * t : tall * t;
                // (the side walls come down to the height of the one before the eye)
                if (!flat && s > 0) y = (sides.Through(side) ? Sill + (Low - Sill) * Math.Max(0, (s - Rises) / (1 - Rises)) : Tall + (Low - Tall) * Math.Max(0, s * 2 - 1)) * t;
                return side switch
                {
                    0 => (Wide - back, y, mine, Wide - out_, along),
                    1 => (back, y, mine, out_, along),
                    2 => (mine, y, High - back, along, High - out_),
                    _ => (mine, y, back, along, out_),
                };
            }
            var (nx, nz) = side switch { 0 => (-1f, 0f), 1 => (1f, 0f), 2 => (0f, -1f), _ => (0f, 1f) };
            float ny = lean / tall;
            bool way = open[side], through = way && sides.Through(side);
            int n = length / 4, m = 16;
            for (int i = 0; i < n; i++)
                for (int j = 0; j < m; j++)
                {
                    float s0 = i * 2f / n - 1, s1 = (i + 1) * 2f / n - 1, t0 = j / (float)m, t1 = (j + 1) / (float)m;
                    var c = P((s0 + s1) / 2, (t0 + t1) / 2);
                    float off = MathF.Abs((flat ? c.U : c.V) - mid);
                    if (way && off < 9 && (through || t1 <= 0.64f)) continue;   // the way through
                    int A(float s, float t)
                    {
                        var p = P(s, t);
                        return to.Add(p.X, p.Y, p.Z, nx, ny, nz, Math.Clamp(p.U, 0.5f, Wide - 0.5f), Math.Clamp(p.V, 0.5f, High - 0.5f), 0xFFFFFFFF, Matter.Picture, 0.55f + 0.45f * Math.Min(1, t * 2.5f), 0, 0.15f);
                    }
                    to.Square(A(s0, t1), A(s1, t1), A(s0, t0), A(s1, t0));
                }
            if (!way) continue;
            if (through)
            {
                // cut through the wall, open above: its floor goes on into the next room's, its sides are of the wall's stone
                uint foot = Dim(Middle(picture, 8, 8, 24, 8), 0.55f), head = Dim(Middle(picture, 8, 8, 24, 8), 0.85f);
                int R(float a, float y, float d, float ux, float uy, float uz, uint c, float sky)
                {
                    float back = In - d, l = mid + a;
                    var (x, z) = side switch { 0 => (Wide - back, l), 1 => (back, l), 2 => (l, High - back), _ => (l, back) };
                    return to.Add(x, y, z, ux, uy, uz, x, z, c, Matter.Plain, sky);
                }
                for (int i = 0; i < 4; i++)
                {
                    float d0 = i * In / 4f, d1 = (i + 1) * In / 4f, m0 = 1 - 0.3f * MathF.Min(1, d0 / 16), m1 = 1 - 0.3f * MathF.Min(1, d1 / 16);
                    int c0 = R(0, 0, d0, 0, 1, 0, Dim(ground, m0), 0.9f), c1 = R(0, 0, d1, 0, 1, 0, Dim(ground, m1), 0.9f);
                    foreach (int s in new[] { -1, 1 })
                    {
                        float e = s * Half;
                        to.Square(R(e, 0, d0, 0, 1, 0, Dim(ground, m0 * 0.66f), 0.55f), c0, R(e, 0, d1, 0, 1, 0, Dim(ground, m1 * 0.66f), 0.55f), c1);
                        // (the wall leans back: its edge starts further in above)
                        float top = !flat && s > 0 ? Sill : tall, y0 = top * Math.Min(1, d0 / lean), y1 = top * Math.Min(1, d1 / lean);
                        float ux = flat ? -s : 0, uz = flat ? 0 : -s;
                        to.Square(R(e, y0, d0, ux, 0.1f, uz, head, 0.9f), R(e, y1, d1, ux, 0.1f, uz, head, 0.9f), R(e, 0, d0, ux, 0.1f, uz, foot, 0.5f), R(e, 0, d1, ux, 0.1f, uz, foot, 0.5f));
                    }
                }
                continue;
            }
            // the way behind an open door: its floor, its sides and its roof, into the dark
            const float half = 9.5f, deep = 32;
            float roof = tall * 0.62f;
            uint near = Dim(Middle(picture, 8, 8, 24, 8), 0.55f), end = 0xFF020203;
            void Strip((float A, float Y) from, (float A, float Y) till, float ux, float uy, float uz)
            {
                int Q((float A, float Y) p, float d, uint c, float sky)
                {
                    float a = mid + p.A, back = In - d;
                    var (x, z) = side switch { 0 => (Wide - back, a), 1 => (back, a), 2 => (a, High - back), _ => (a, back) };
                    return to.Add(x, p.Y, z, ux, uy, uz, x, z, c, Matter.Plain, sky);
                }
                int a0 = Q(from, 0, near, 0.7f), b0 = Q(till, 0, near, 0.7f), a1 = Q(from, deep * 0.5f, Dim(near, 0.35f), 0.25f), b1 = Q(till, deep * 0.5f, Dim(near, 0.35f), 0.25f), a2 = Q(from, deep, end, 0), b2 = Q(till, deep, end, 0);
                to.Square(a0, b0, a1, b1); to.Square(a1, b1, a2, b2);
            }
            Strip((-half, 0), (half, 0), 0, 1, 0);
            Strip((-half, 0), (-half, roof), flat ? 1 : 0, 0.2f, flat ? 0 : 1);
            Strip((half, 0), (half, roof), flat ? -1 : 0, 0.2f, flat ? 0 : -1);
            Strip((-half, roof), (half, roof), 0, -1, 0);
        }
    }
}
