using System.Runtime.InteropServices;

namespace Triforge.Classic;

/// <summary>Builds the shape of a place (<see cref="ClassicPlace"/>) out of simple forms: land, blocks, round tops, and pictures given a body.</summary>
public sealed partial class Shaper
{
    public readonly List<Corner> Corners = new();
    public readonly List<int> Indices = new();

    public int Add(float x, float y, float z, float nx, float ny, float nz, float u, float v, uint colour, Matter matter, float sky = 1, float sway = 0, float shine = 0)
    {
        float n = MathF.Sqrt(nx * nx + ny * ny + nz * nz);
        if (n > 0) { nx /= n; ny /= n; nz /= n; } else ny = 1;
        Corners.Add(new Corner
        {
            X = x, Y = y, Z = z, NormalX = nx, NormalY = ny, NormalZ = nz, U = u, V = v, Colour = colour,
            Matter = (byte)((int)matter * 16), Sky = Byte(sky), Sway = Byte(sway), Shine = Byte(shine),
        });
        return Corners.Count - 1;
    }

    private static byte Byte(float v) => (byte)Math.Clamp(v * 255 + 0.5f, 0, 255);

    public void Triangle(int a, int b, int c) { Indices.Add(a); Indices.Add(b); Indices.Add(c); }
    public void Square(int a, int b, int c, int d) { Triangle(a, b, c); Triangle(c, b, d); }

    /// <summary>A flat piece: its corner and its two sides; the picture's rectangle on it.</summary>
    public void Flat(float x, float y, float z, (float X, float Y, float Z) across, (float X, float Y, float Z) down, (float U, float V, float W, float H) picture, uint colour, Matter matter,
        float sky = 1, float skyBelow = -1, float shine = 0)
    {
        float nx = down.Y * across.Z - down.Z * across.Y, ny = down.Z * across.X - down.X * across.Z, nz = down.X * across.Y - down.Y * across.X;
        int P(float s, float t) => Add(x + across.X * s + down.X * t, y + across.Y * s + down.Y * t, z + across.Z * s + down.Z * t, nx, ny, nz, picture.U + picture.W * s, picture.V + picture.H * t, colour, matter,
            skyBelow < 0 ? sky : sky + (skyBelow - sky) * t, 0, shine);
        Square(P(0, 0), P(1, 0), P(0, 1), P(1, 1));
    }

    /// <summary>A block with its edges broken: from <paramref name="x"/>, <paramref name="z"/>, standing on <paramref name="y"/>. Its top shows the picture where <paramref name="top"/> says so.</summary>
    public void Block(float x, float y, float z, float w, float h, float d, uint colour, Matter matter, float edge = 1, (float U, float V)? top = null, float shine = 0, float footSky = 0.55f)
    {
        float e = Math.Min(edge, Math.Min(w, Math.Min(d, h)) / 2.01f);
        // rings of four corners: foot, under the edge, the top's edge; each side with its own corners, so that its light is its own
        (float U, float V) At(float px, float pz) => top is { } t ? (t.U + px - x, t.V + pz - z) : (px, pz);
        var topMatter = top != null ? Matter.Picture : matter;
        uint topColour = top != null ? 0xFFFFFFFF : colour;
        for (int s = 0; s < 4; s++)
        {
            var (nx, nz) = s switch { 0 => (0f, 1f), 1 => (1f, 0f), 2 => (0f, -1f), _ => (-1f, 0f) };
            var (ax, az) = s switch { 0 => (x, z + d), 1 => (x + w, z + d), 2 => (x + w, z), _ => (x, z) };
            var (bx, bz) = s switch { 0 => (x + w, z + d), 1 => (x + w, z), 2 => (x, z), _ => (x, z + d) };
            float along = s is 0 or 2 ? w : d;
            int a = Add(ax, y, az, nx, 0, nz, 0, h, colour, matter, footSky, 0, shine), b = Add(bx, y, bz, nx, 0, nz, along, h, colour, matter, footSky, 0, shine);
            int c = Add(ax, y + h - e, az, nx, 0.15f, nz, 0, e, colour, matter, 0.95f, 0, shine), f = Add(bx, y + h - e, bz, nx, 0.15f, nz, along, e, colour, matter, 0.95f, 0, shine);
            Square(c, f, a, b);
            float ix = -nx * e, iz = -nz * e;
            (float X, float Z) side = (MathF.Sign(bx - ax) * e, MathF.Sign(bz - az) * e);
            var (u1, v1) = At(ax, az); var (u2, v2) = At(bx, bz);
            var (u3, v3) = At(ax + ix + side.X, az + iz + side.Z); var (u4, v4) = At(bx + ix - side.X, bz + iz - side.Z);
            Square(Add(ax + ix + side.X, y + h, az + iz + side.Z, nx * 0.6f, 1, nz * 0.6f, u3, v3, topColour, topMatter, 1, 0, shine), Add(bx + ix - side.X, y + h, bz + iz - side.Z, nx * 0.6f, 1, nz * 0.6f, u4, v4, topColour, topMatter, 1, 0, shine),
                Add(ax, y + h - e, az, nx, 0.7f, nz, u1, v1, topColour, topMatter, 1, 0, shine), Add(bx, y + h - e, bz, nx, 0.7f, nz, u2, v2, topColour, topMatter, 1, 0, shine));
        }
        var (u, v) = At(x + e, z + e);
        Flat(x + e, y + h, z + e, (w - 2 * e, 0, 0), (0, 0, d - 2 * e), (u, v, w - 2 * e, d - 2 * e), topColour, topMatter, 1, 1, shine);
    }

    /// <summary>A round thing with a rough skin (a tree's leaves, a boulder): its middle, its size three ways; the shade gathers under it.</summary>
    public void Blob(float x, float y, float z, float w, float h, float d, uint colour, uint under, Matter matter, int seed, float rough, int around = 12, int rings = 7, float from = -0.75f, float sway = 0, float shine = 0)
    {
        int first = Corners.Count;
        float turn = Paint.Chance(seed, 1, 90) % 628 / 100f;
        float R(float a, float p)
        {
            // lobes, and a little chance
            float l = MathF.Sin(a * 3 + turn) * MathF.Cos(p * 3.1f + turn * 2) * 0.55f + MathF.Sin(a * 5 - turn * 3 + p * 4) * 0.45f;
            return 1 + l * rough;
        }
        for (int r = 0; r <= rings; r++)
        {
            float p = MathF.PI / 2 - r / (float)rings * (MathF.PI / 2 - from * MathF.PI / 2), cy = MathF.Sin(p), cr = MathF.Cos(p);
            for (int s = 0; s <= around; s++)
            {
                float a = s % around * MathF.Tau / around + (r & 1) * MathF.PI / around, k = r == 0 ? 1 : R(a, p);
                float px = MathF.Cos(a) * cr, pz = MathF.Sin(a) * cr, up = (cy + 1) / 2;
                Add(x + px * w * k, y + cy * h * k, z + pz * d * k, px / w, cy / h, pz / d, x + px * w, z + pz * d, Paint.Mix(under, colour, Math.Clamp(up * 1.5f - 0.2f, 0, 1)), matter, 0.35f + 0.65f * up, sway * up, shine);
            }
        }
        for (int r = 0; r < rings; r++)
            for (int s = 0; s < around; s++)
            {
                int a = first + r * (around + 1) + s;
                Square(a, a + 1, a + around + 1, a + around + 2);
            }
    }

    /// <summary>
    /// A picture given a body: it stands upright at its foot, as thick in its middle as it is wide, round toward its outline; flat where it stands.
    /// <paramref name="inside"/>: its points, width x height; <paramref name="colour"/>: a point's own (0: dark and hollow).
    /// </summary>
    public void Figure(bool[] inside, int width, int height, Func<int, int, uint> colour, float x, float footY, float footZ, float tall, float thick, int round, float shine = 0.25f)
    {
        // how far each point's corner is from the outside; what is under its foot counts as it
        int w = width + 1, h = height + 1;
        var far = new float[w * h];
        for (int cy = 0; cy < h; cy++)
            for (int cx = 0; cx < w; cx++)
            {
                float least = round;
                for (int dy = -round; dy < round; dy++)
                    for (int dx = -round; dx < round; dx++)
                    {
                        int px = cx + dx, py = cy + dy;
                        if (py >= height) py = height - 1;
                        bool isIn = (uint)px < (uint)width && py >= 0 && inside[py * width + px];
                        if (isIn) continue;
                        float ex = dx < 0 ? dx + 1 : dx, ey = dy < 0 ? dy + 1 : dy, e = MathF.Sqrt(ex * ex + ey * ey);
                        if (e < least) least = e;
                    }
                float t = least / round;
                far[cy * w + cx] = MathF.Sqrt(Math.Max(0, 1 - (1 - t) * (1 - t))) * thick;
            }
        // (the outline's corners go between their neighbours: its stairs become a line)
        var at = new (float X, float Y)[w * h];
        bool Full(int px, int py) => (uint)px < (uint)width && py >= 0 && inside[Math.Min(py, height - 1) * width + px];
        bool Rim(int cx, int cy) { int n = (Full(cx - 1, cy - 1) ? 1 : 0) + (Full(cx, cy - 1) ? 1 : 0) + (Full(cx - 1, cy) ? 1 : 0) + (Full(cx, cy) ? 1 : 0); return n is > 0 and < 4; }
        for (int cy = 0; cy < h; cy++) for (int cx = 0; cx < w; cx++) at[cy * w + cx] = (cx, cy);
        for (int pass = 0; pass < 3; pass++)
        {
            var was = ((float X, float Y)[])at.Clone();
            for (int cy = 0; cy < h; cy++)
                for (int cx = 0; cx < w; cx++)
                {
                    if (!Rim(cx, cy)) continue;
                    float sx = 0, sy = 0; int n = 0;
                    void With(int nx, int ny, bool edge) { if (edge && (uint)nx < (uint)w && (uint)ny < (uint)h) { sx += was[ny * w + nx].X; sy += was[ny * w + nx].Y; n++; } }
                    With(cx + 1, cy, Full(cx, cy - 1) != Full(cx, cy)); With(cx - 1, cy, Full(cx - 1, cy - 1) != Full(cx - 1, cy));
                    With(cx, cy + 1, Full(cx - 1, cy) != Full(cx, cy)); With(cx, cy - 1, Full(cx - 1, cy - 1) != Full(cx, cy - 1));
                    if (n == 2) at[cy * w + cx] = (was[cy * w + cx].X * 0.5f + sx / 4, cy == h - 1 ? cy : was[cy * w + cx].Y * 0.5f + sy / 4);
                }
        }
        float Deep(int cx, int cy) => far[Math.Clamp(cy, 0, h - 1) * w + Math.Clamp(cx, 0, w - 1)];
        float step = tall / height;
        for (int py = 0; py < height; py++)
            for (int px = 0; px < width; px++)
            {
                if (!inside[py * width + px]) continue;
                uint c = colour(px, py);
                bool hollow = c == 0;
                int P(int cx, int cy)
                {
                    float d = Deep(cx, cy), nx = Deep(cx - 1, cy) - Deep(cx + 1, cy), ny = Deep(cx, cy + 1) - Deep(cx, cy - 1);
                    if (cy >= h - 1) ny = 0;
                    if (hollow) d = Math.Min(d, 0.6f);
                    var own = at[cy * w + cx];
                    float up = (height - own.Y) * step;
                    return Add(x + own.X, footY + up, footZ + d, nx * 0.5f, 0.12f + ny * 0.5f, 1, cx, cy, hollow ? 0xFF100C0E : c, hollow ? Matter.Dark : Matter.Plain, 0.5f + 0.5f * Math.Min(1, up / 7), 0, hollow ? 0 : shine);
                }
                Square(P(px, py), P(px + 1, py), P(px, py + 1), P(px + 1, py + 1));
                // (its back: the same, turned away; only the sun and the water see it)
                if (!hollow && (px % 2 == 0 && py % 2 == 0))
                {
                    int bw = Math.Min(2, width - px), bh = Math.Min(2, height - py);
                    int B(int cx, int cy) => Add(x + cx, footY + (height - cy) * step, footZ - Deep(cx, cy) * 0.8f, 0, 0.2f, -1, cx, cy, c, Matter.Plain, 0.6f);
                    Square(B(px, py), B(px + bw, py), B(px, py + bh), B(px + bw, py + bh));
                }
            }
    }

    public ClassicPlace Made(uint[] picture, int width, int height, int worldX, int worldY, Shaper? water = null) => new()
    {
        Picture = picture, PictureWidth = width, PictureHeight = height, Corners = Corners.ToArray(), Indices = Indices.ToArray(), WorldX = worldX, WorldY = worldY,
        Water = water?.Corners.ToArray() ?? [], WaterIndices = water?.Indices.ToArray() ?? [],
    };
}
