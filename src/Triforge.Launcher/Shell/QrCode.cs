using System;
using System.Text;

namespace Triforge.Launcher.Shell;

/// <summary>
/// An address as the square picture a phone's camera reads (a QR code, ISO/IEC 18004): of one size only, 29 squares a side
/// (version 3, its error correction M), enough for forty-two characters.
/// </summary>
internal static class QrCode
{
    private const int kSide = 29, kData = 44, kCheck = 26;
    public const int Most = kData - 2;

    /// <summary>The rows of the picture, "1" where it is dark; null when the text is too long for it.</summary>
    public static string[] Of(string text)
    {
        byte[] bytes = Encoding.UTF8.GetBytes(text);
        if (bytes.Length > Most)
            return null;
        var words = new byte[kData + kCheck];
        // four bits that say "bytes", eight for how many, then the bytes: all of it half a byte further
        words[0] = (byte)(0x40 | bytes.Length >> 4);
        words[1] = (byte)(bytes.Length << 4);
        for (int i = 0; i < bytes.Length; i++)
        {
            words[i + 1] |= (byte)(bytes[i] >> 4);
            words[i + 2] = (byte)(bytes[i] << 4);
        }
        for (int i = bytes.Length + 2, n = 0; i < kData; i++, n++)
            words[i] = (byte)(n % 2 == 0 ? 0xec : 0x11);
        Check(words);

        var best = Draw(words, 0);
        int least = Trouble(best);
        for (int mask = 1; mask < 8; mask++)
            if (Draw(words, mask) is var other && Trouble(other) is var trouble && trouble < least)
                (best, least) = (other, trouble);
        var rows = new string[kSide];
        for (int y = 0; y < kSide; y++)
        {
            var row = new char[kSide];
            for (int x = 0; x < kSide; x++)
                row[x] = best[x, y] ? '1' : '0';
            rows[y] = new string(row);
        }
        return rows;
    }

    // ---- what lets a reader put right the squares it reads wrong (Reed-Solomon, in the field of 256 elements)

    private static byte Times(int a, int b)
    {
        int r = 0;
        for (; b != 0; b >>= 1, a = a << 1 ^ (a >> 7) * 0x11d)
            if ((b & 1) != 0)
                r ^= a;
        return (byte)r;
    }

    private static void Check(byte[] words)
    {
        var by = new byte[kCheck];   // the polynomial they are divided by, its first factor left out
        by[^1] = 1;
        for (int i = 0, root = 1; i < kCheck; i++, root = Times(root, 2))
            for (int j = 0; j < kCheck; j++)
                by[j] = (byte)(Times(by[j], root) ^ (j + 1 < kCheck ? by[j + 1] : 0));
        var left = new byte[kCheck];
        for (int i = 0; i < kData; i++)
        {
            byte first = (byte)(words[i] ^ left[0]);
            Array.Copy(left, 1, left, 0, kCheck - 1);
            left[^1] = 0;
            for (int j = 0; j < kCheck; j++)
                left[j] ^= Times(by[j], first);
        }
        left.CopyTo(words, kData);
    }

    // ---- the picture

    private static bool[,] Draw(byte[] words, int mask)
    {
        var dark = new bool[kSide, kSide];
        var kept = new bool[kSide, kSide];   // (not for the words)
        void Put(int x, int y, bool on)
        {
            if ((uint)x < kSide && (uint)y < kSide)
                (dark[x, y], kept[x, y]) = (on, true);
        }
        for (int i = 0; i < kSide; i++)
        {
            Put(6, i, i % 2 == 0);
            Put(i, 6, i % 2 == 0);
        }
        // the squares of three corners, the small one of the fourth
        foreach (var (cx, cy) in new[] { (3, 3), (kSide - 4, 3), (3, kSide - 4) })
            for (int dy = -4; dy <= 4; dy++)
                for (int dx = -4; dx <= 4; dx++)
                    Put(cx + dx, cy + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) is not (2 or 4));
        for (int dy = -2; dy <= 2; dy++)
            for (int dx = -2; dx <= 2; dx++)
                Put(kSide - 7 + dx, kSide - 7 + dy, Math.Max(Math.Abs(dx), Math.Abs(dy)) != 1);
        // the correction and the mask, twice (M is 0)
        int left = mask;
        for (int i = 0; i < 10; i++)
            left = left << 1 ^ (left >> 9) * 0x537;
        int kind = (mask << 10 | left) ^ 0x5412;
        for (int i = 0; i < 15; i++)
        {
            bool on = (kind >> i & 1) != 0;
            Put(8, i < 6 ? i : i < 8 ? i + 1 : kSide - 15 + i, on);
            Put(i < 8 ? kSide - 1 - i : i == 8 ? 7 : 14 - i, 8, on);
        }
        Put(8, kSide - 8, true);
        // the words, two columns at a time from the right, up then down
        int bit = 0;
        for (int right = kSide - 1; right > 0; right -= 2)
        {
            if (right == 6)
                right--;
            bool up = (right + 1 & 2) == 0;
            for (int i = 0; i < kSide; i++)
                for (int x = right; x > right - 2; x--)
                {
                    int y = up ? kSide - 1 - i : i;
                    if (kept[x, y])
                        continue;
                    bool on = bit < words.Length * 8 && (words[bit >> 3] >> 7 - (bit & 7) & 1) != 0;
                    bit++;
                    dark[x, y] = on ^ mask switch
                    {
                        0 => (x + y) % 2 == 0, 1 => y % 2 == 0, 2 => x % 3 == 0, 3 => (x + y) % 3 == 0, 4 => (x / 3 + y / 2) % 2 == 0,
                        5 => x * y % 2 + x * y % 3 == 0, 6 => (x * y % 2 + x * y % 3) % 2 == 0, _ => ((x + y) % 2 + x * y % 3) % 2 == 0,
                    };
                }
        }
        return dark;
    }

    // How hard it is to read: long lines and squares of one color, too much of one of them.
    private static int Trouble(bool[,] dark)
    {
        int trouble = 0, on = 0;
        for (int a = 0; a < kSide; a++)
            for (int way = 0; way < 2; way++)
            {
                bool At(int b) => way == 0 ? dark[b, a] : dark[a, b];
                for (int b = 0, run = 0; b < kSide; b++)
                {
                    run = b > 0 && At(b) == At(b - 1) ? run + 1 : 1;
                    trouble += run == 5 ? 3 : run > 5 ? 1 : 0;
                }
            }
        for (int y = 0; y < kSide; y++)
            for (int x = 0; x < kSide; x++)
            {
                on += dark[x, y] ? 1 : 0;
                if (x > 0 && y > 0 && dark[x, y] == dark[x - 1, y] && dark[x, y] == dark[x, y - 1] && dark[x, y] == dark[x - 1, y - 1])
                    trouble += 3;
            }
        return trouble + Math.Abs(on * 20 - kSide * kSide * 10) / (kSide * kSide) * 10;
    }
}
