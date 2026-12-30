using System;
using System.IO;

namespace Triforge.RomData;

/// <summary>
/// An IPS patch: how a hack of the game is given (the player's own ROM, the patch beside it). "PATCH", then records
/// (where: 3 bytes, how many: 2, high byte first, then the bytes; a count of 0: a run, its length 2 bytes and its
/// byte), then "EOF" (and maybe the length the file is cut to).
/// </summary>
public static class Ips
{
    /// <summary>The file is an IPS patch ("PATCH" at its start).</summary>
    public static bool Is(ReadOnlySpan<byte> file) => file.StartsWith("PATCH"u8);

    public static byte[] Apply(byte[] rom, byte[] patch)
    {
        if (patch.Length < 8 || !Is(patch))
            throw new InvalidDataException("This is not an IPS patch.");
        // the records are gone through twice: how long the ROM becomes, then what they write
        int length = rom.Length;
        Walk(patch, (at, count, _, _) => length = Math.Max(length, at + count));
        if (length > LongestRom)
            throw new InvalidDataException("This IPS patch makes a file too long to be a ROM.");
        byte[] r = new byte[length];
        rom.CopyTo(r, 0);
        int cut = Walk(patch, (at, count, from, fill) =>
        {
            if (from < 0)
                r.AsSpan(at, count).Fill(fill);
            else
                patch.AsSpan(from, count).CopyTo(r.AsSpan(at));
        });
        if (cut >= 0 && cut < length)
            Array.Resize(ref r, cut);
        return r;
    }

    /// <summary>The patch that makes the second file of the first one.</summary>
    public static byte[] Between(byte[] rom, byte[] patched)
    {
        var r = new MemoryStream();
        r.Write("PATCH"u8);
        void Number(int v, int n) { while (n-- > 0) r.WriteByte((byte)(v >> n * 8)); }
        bool Changed(int at) => at >= rom.Length || rom[at] != patched[at];
        for (int at = 0; at < patched.Length; at++)
        {
            if (!Changed(at))
                continue;
            int from = at == 0x454f46 ? at - 1 : at, last = at;   // (a record there would be read as the end)
            for (int k = at; k < patched.Length && k - from < 0xffff && k - last < 8; k++)
                if (Changed(k)) last = k;
            Number(from, 3);
            Number(last + 1 - from, 2);
            r.Write(patched, from, last + 1 - from);
            at = last;
        }
        r.Write("EOF"u8);
        if (patched.Length < rom.Length)
            Number(patched.Length, 3);
        return r.ToArray();
    }

    /// <summary>How well a patch fits a file: the share of its pieces that begin and end with a byte they change (a piece is what
    /// differs between the two files it was made from).</summary>
    internal static double Fits(byte[] rom, byte[] patch) => Fits(rom, patch, out _);

    /// <summary>The same; <paramref name="misfits"/>: how many do not.</summary>
    internal static double Fits(byte[] rom, byte[] patch, out int misfits)
    {
        int pieces = 0, fit = 0;
        Walk(patch, (at, count, from, fill) =>
        {
            pieces++;
            bool Changes(int k) => at + k >= rom.Length || rom[at + k] != (from < 0 ? fill : patch[from + k]);
            if (count > 0 && Changes(0) && Changes(count - 1))
                fit++;
        });
        misfits = pieces - fit;
        return pieces == 0 ? 0 : fit / (double)pieces;
    }

    /// <summary>The patch is made for the ROM with a copier's header of 512 bytes before it. A ROM made longer is whole banks of 32 KB: with
    /// the header or without, its length says it. Else, the one the patch fits.</summary>
    internal static bool IsForHeaded(byte[] rom, byte[] patch)
    {
        int length = 0;
        Walk(patch, (at, count, _, _) => length = Math.Max(length, at + count));
        if (length > rom.Length + 0x200 && (length % 0x8000) is 0 or 0x200)
            return length % 0x8000 == 0x200;
        return Fits([.. new byte[0x200], .. rom], patch) > Fits(rom, patch);
    }

    /// <summary>The largest ROM a patch may make: 8 MB, the SNES's largest.</summary>
    internal const int LongestRom = 0x800000;

    // Each record in turn: where it writes, how many bytes, where they are in the patch (-1: a run of the last one). Gives
    // the length the file is cut to, or -1.
    private static int Walk(byte[] patch, Action<int, int, int, byte> record)
    {
        int p = 5;
        int Next(int n)
        {
            if (p + n > patch.Length)
                throw new InvalidDataException("The IPS patch ends too early.");
            int v = 0;
            for (; n > 0; n--)
                v = v << 8 | patch[p++];
            return v;
        }
        while (true)
        {
            int at = Next(3);
            if (at == 0x454f46)   // "EOF"
                break;
            int count = Next(2);
            if (count == 0)
            {
                count = Next(2);
                record(at, count, -1, (byte)Next(1));
                continue;
            }
            if (p + count > patch.Length)
                throw new InvalidDataException("The IPS patch ends too early.");
            record(at, count, p, 0);
            p += count;
        }
        return patch.Length - p == 3 ? Next(3) : -1;
    }
}
