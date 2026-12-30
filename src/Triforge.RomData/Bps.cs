using System;
using System.IO;

namespace Triforge.RomData;

/// <summary>
/// A BPS patch: the kind most translations are given as today. "BPS1", the lengths of the file it is for, of the one it makes and of
/// a note, then pieces (how many bytes, and where from: the first file at the same place, the patch itself, the first file or the one
/// being made from another place), then three checksums of 4 bytes, not looked at here. Its numbers are a UPS patch's.
/// </summary>
public static class Bps
{
    private const int kChecksums = 12;

    /// <summary>The file is a BPS patch ("BPS1" at its start).</summary>
    public static bool Is(ReadOnlySpan<byte> file) => file.StartsWith("BPS1"u8);

    /// <summary>The length of the file it is for, or -1.</summary>
    internal static long LengthBefore(byte[] patch)
    {
        int p = 4;
        try { return Is(patch) ? Number(patch, ref p) : -1; }
        catch (InvalidDataException) { return -1; }
    }

    private static long Number(byte[] patch, ref int p)
    {
        long v = 0;
        for (int shift = 0; shift < 35; shift += 7)
        {
            if (p >= patch.Length - kChecksums)
                throw new InvalidDataException("The BPS patch ends too early.");
            byte b = patch[p++];
            v += (long)(b & 0x7f) << shift;
            if ((b & 0x80) != 0)
                return v;
            v += 1L << shift + 7;
        }
        throw new InvalidDataException("The BPS patch is damaged.");
    }

    public static byte[] Apply(byte[] rom, byte[] patch)
    {
        if (!Is(patch))
            throw new InvalidDataException("This is not a BPS patch.");
        int p = 4, end = patch.Length - kChecksums;
        if (Number(patch, ref p) != rom.Length)
            throw new InvalidDataException("This BPS patch is for another file.");
        long length = Number(patch, ref p), note = Number(patch, ref p);
        if (length > Ips.LongestRom)
            throw new InvalidDataException("This BPS patch makes a file too long to be a ROM.");
        if (note > end - p)
            throw new InvalidDataException("The BPS patch ends too early.");
        p += (int)note;
        byte[] r = new byte[length];
        long at = 0, before = 0, made = 0;
        while (p < end)
        {
            long n = Number(patch, ref p);
            int kind = (int)(n & 3);
            long count = (n >> 2) + 1;
            if (at + count > length)
                throw new InvalidDataException("The BPS patch is damaged.");
            if (kind >= 2)
            {
                long move = Number(patch, ref p);
                move = (move & 1) != 0 ? -(move >> 1) : move >> 1;
                if (kind == 2) before += move; else made += move;
            }
            for (; count > 0; count--, at++)
                r[at] = kind switch
                {
                    0 => At(rom, at),
                    1 => p < end ? patch[p++] : throw new InvalidDataException("The BPS patch ends too early."),
                    2 => At(rom, before++),
                    _ => made < at ? At(r, made++) : throw new InvalidDataException("The BPS patch is damaged."),
                };
        }
        return r;
    }

    private static byte At(byte[] file, long at) =>
        at >= 0 && at < file.Length ? file[at] : throw new InvalidDataException("The BPS patch is damaged.");
}
