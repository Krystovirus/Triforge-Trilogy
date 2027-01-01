using static Triforge.Classic.Paint;

namespace Triforge.Classic;

// What grows and stands on a land seen from above.
public sealed partial class Shaper
{
    /// <summary>A tree; its leaves' tones, from the darkest.</summary>
    public void Tree(float x, float y, float z, float size, uint[] leaves, uint wood, int seed, bool afar = false)
    {
        float turn = (seed & 15) / 15f - 0.5f, tone = (seed >> 4 & 15) / 15f;
        uint leaf = Mix(leaves[3], leaves[4], tone), under = leaves[1];
        Block(x - 1.6f * size, y - 1, z - 1.6f * size, 3.2f * size, 6 * size, 3.2f * size, wood, Matter.Plain, 0.6f);
        Blob(x, y + 10.5f * size, z, 7.7f * size, 7.4f * size, 7.2f * size, leaf, under, Matter.Leaves, seed, 0.085f, afar ? 8 : 12, afar ? 4 : 6, -0.7f, 0.5f);
        if (afar) return;
        // a smaller top, a little aside
        Blob(x + turn * 2.4f * size, y + 15.5f * size, z - 1.2f * size, 5f * size, 4.4f * size, 4.6f * size, Mix(leaf, leaves[5], 0.35f), leaf, Matter.Leaves, seed + 7, 0.10f, 9, 4, -0.2f, 0.7f);
    }

    /// <summary>A cave's mouth, in the square whose corner that is.</summary>
    // A cave's mouth: dark, in a frame of stones, at the cliff's foot.
    public void Mouth(float x, float y, uint[] rock)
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
        int mid = Add(x + 8, straight, z, 0, 0, 1, x + 8, y, dark, Matter.Dark, 0);
        int last = Add(x + 8 - r, -1, z, 0, 0, 1, x, y, dark, Matter.Dark, 0);
        for (int i = 0; i <= n; i++) { var (px, py) = Line(i / (float)n, r); int p = Add(px, py, z, 0, 0, 1, px, y, dark, Matter.Dark, 0); Triangle(mid, last, p); last = p; }
        int foot = Add(x + 8 + r, -1, z, 0, 0, 1, x, y, dark, Matter.Dark, 0);
        Triangle(mid, last, foot);
        Triangle(mid, foot, Add(x + 8 - r, -1, z, 0, 0, 1, x, y, dark, Matter.Dark, 0));
        // its stones
        for (int i = 0; i < 9; i++)
        {
            float t = i / 8f;
            var (px, py) = Line(t, r + 1.5f);
            Blob(px, py, z + 0.6f, 2.1f, 2.0f, 2.2f, rock[i % 2 == 0 ? 4 : 5], rock[3], Matter.Rock, i * 7 + (int)x, 0.12f, 8, 5, -1, 0);
        }
        for (int s = 0; s < 2; s++)
            for (int i = 0; i < 2; i++)
                Blob(x + 8 + (s == 0 ? -1 : 1) * (r + 1.6f), 2 + i * 4, z + 0.7f, 2.2f, 2.4f, 2.3f, rock[i == 0 ? 3 : 4], rock[2], Matter.Rock, i * 11 + s + (int)y, 0.12f, 8, 5, -1, 0);
    }

    public void Tuft(float x, float z, uint h, uint low, uint high)
    {
        int n = 4 + (int)(h >> 16 & 3);
        for (int i = 0; i < n; i++)
        {
            uint c = Chance((int)h, i, 263);
            float bx = x + (c & 7) * 0.42f - 1.5f, bz = z + (c >> 3 & 7) * 0.3f - 1, tall = 2.2f + (c >> 6 & 7) * 0.28f, lean = ((c >> 9 & 7) - 3.5f) * 0.35f, w = 0.42f;
            int a = Add(bx - w, 0, bz, 0, 1, 0.25f, x, z, low, Matter.Leaves, 0.7f), b = Add(bx + w, 0, bz, 0, 1, 0.25f, x, z, low, Matter.Leaves, 0.7f);
            Triangle(a, b, Add(bx + lean, tall, bz - 0.3f, 0, 1, 0.25f, x, z, high, Matter.Leaves, 1, 1));
        }
    }

    public void Flower(float x, float z, uint h)
    {
        Tuft(x, z, h, Hex(0x58A860), Hex(0x78C878));
        uint petal = (h >> 16 & 3) switch { 0 => Hex(0xF8F0F8), 1 => Hex(0xF8E070), 2 => Hex(0xF0A8C8), _ => Hex(0xF8F8F0) };
        for (int i = 0; i < 3; i++)
        {
            float fx = x + i * 1.7f - 1.7f, fz = z + (h >> i & 1) * 1.1f, y = 2.4f + (h >> i + 3 & 1) * 0.6f;
            Blob(fx, y, fz, 0.72f, 0.34f, 0.66f, petal, petal, Matter.Plain, i, 0, 5, 2, -0.2f, 0.8f);
            Blob(fx, y + 0.22f, fz, 0.28f, 0.28f, 0.28f, Hex(0xF0B030), Hex(0xD09020), Matter.Plain, i, 0, 4, 2, 0, 0.8f);
        }
    }
}
