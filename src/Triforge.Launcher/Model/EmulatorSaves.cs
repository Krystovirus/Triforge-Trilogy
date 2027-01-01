using System;
using System.Collections.Generic;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Text;

namespace Triforge.Launcher.Model;

/// <summary>
/// The games of A Link to the Past in a file an emulator wrote. Nothing is asked of whose file it is: the game files are looked for in
/// its bytes, by their sum and their mark, so a battery save (.srm, .sav: 8 KB, or longer) and the save states that hold the memory as it is
/// (Snes9x, bsnes, RetroArch...) are read the same way. What is packed is unpacked first: .zip, .gz, RetroArch's own (RZIP), and the
/// zlib parts inside a state (Mesen).
/// <para>In a state, the game being played is found too, as it was at that moment: it is in the work memory, where the game keeps a
/// file's bytes without their sum.</para>
/// </summary>
public static class EmulatorSaves
{
    /// <summary>The most a file may weigh, and what is unpacked from one.</summary>
    public const long Most = 32L * 1024 * 1024;
    private const int kMostUnpacked = 64 * 1024 * 1024;

    /// <summary>The kinds of files offered in the system's file window.</summary>
    public static readonly string[] Patterns =
        { "*.srm", "*.sav", "*.sram", "*.zip", "*.gz", "*.state*", "*.00?", "*.0??", "*.frz", "*.sfz", "*.bst", "*.bsz", "*.mss", "*.zs?", "*.oops", "*.auto", "*.entry" };

    public sealed class Found
    {
        /// <summary>The game file as Triforge keeps it.</summary>
        public byte[] Bytes { get; init; }
        public GameFileData.Kind Kind { get; init; }
        /// <summary>Its place on the emulator's file select (1-3); 0: not known.</summary>
        public int Slot { get; init; }
        /// <summary>The game being played as a save state was made, not the one last saved.</summary>
        public bool Playing { get; init; }
    }

    public sealed class Result
    {
        public List<Found> Games { get; } = new();
        /// <summary>It looks like a randomizer's: its own name is written after the save memory.</summary>
        public bool Randomizer { get; set; }
    }

    /// <summary>The games in that file; throws, with a text for the player, when there is none.</summary>
    public static Result Read(byte[] file)
    {
        var result = new Result();
        int room = kMostUnpacked;
        foreach (byte[] data in Unpacked(file, 0))
            if ((room -= data.Length) >= 0)
                Look(data, result);
        if (result.Games.Count == 0)   // (slow to look at: only when nothing was found as it is)
            foreach (byte[] data in PackedInside(file, room))
                Look(data, result);
        if (result.Games.Count == 0)
            throw new InvalidDataException(file.Length is >= 0x80000 and <= 0x400200 && (file.Length & 0x7FFF) is 0 or 0x200
                ? "This is a ROM, not a save. The save is a file beside it, often with the same name and .srm at its end."
                : "No saved game of A Link to the Past was found in this file. It reads the Super Nintendo game's saves (.srm, .sav) and most save states; the Game Boy Advance version's are of another kind.");
        return result;
    }

    // ------------------------------------------------------------------ unpacking

    private static IEnumerable<byte[]> Unpacked(byte[] file, int depth)
    {
        if (depth < 3 && file.Length > 4)
        {
            if (file[0] == 'P' && file[1] == 'K' && file[2] == 3)
            {
                using var zip = new ZipArchive(new MemoryStream(file), ZipArchiveMode.Read);
                foreach (var e in zip.Entries.Where(e => e.Length is >= GameFileData.Size and <= Most).Take(64))
                    foreach (byte[] data in Unpacked(ModInfo.ReadEntry(e, Most), depth + 1))
                        yield return data;
                yield break;
            }
            byte[] inside = file[0] == 0x1F && file[1] == 0x8B ? Inflate(new GZipStream(new MemoryStream(file), CompressionMode.Decompress), (int)Most)
                : file.AsSpan().StartsWith("#RZIPv"u8) ? FromRetroArch(file) : null;
            if (inside != null)
            {
                foreach (byte[] data in Unpacked(inside, depth + 1))
                    yield return data;
                yield break;
            }
        }
        yield return file;
    }

    // RetroArch's compressed files: "#RZIPv", a version, "#", the size of a piece (4 bytes), the whole's (8), then each piece: its size, zlib.
    private static byte[] FromRetroArch(byte[] file)
    {
        var all = new MemoryStream();
        for (int at = 20; at + 4 <= file.Length;)
        {
            int size = BitConverter.ToInt32(file, at);
            at += 4;
            if (size <= 0 || size > file.Length - at || all.Length > Most)
                break;
            byte[] piece = Inflate(new ZLibStream(new MemoryStream(file, at, size), CompressionMode.Decompress), (int)Most);
            if (piece == null)
                break;
            all.Write(piece);
            at += size;
        }
        return all.ToArray();
    }

    // The parts of a file packed by zlib, wherever they begin.
    private static IEnumerable<byte[]> PackedInside(byte[] file, int room)
    {
        for (int at = 0, tries = 0; at + 2 < file.Length && tries < 4000 && room > 0; at++)
        {
            if (file[at] != 0x78 || (file[at] << 8 | file[at + 1]) % 31 != 0 || (file[at + 1] & 0x20) != 0)
                continue;
            tries++;
            byte[] data = Inflate(new ZLibStream(new MemoryStream(file, at, file.Length - at), CompressionMode.Decompress), Math.Min(room, (int)Most));
            if (data == null || data.Length < GameFileData.Size)
                continue;
            room -= data.Length;
            yield return data;
        }
    }

    private static byte[] Inflate(Stream packed, int most)
    {
        using (packed)
        {
            var all = new MemoryStream();
            byte[] buffer = new byte[65536];
            try
            {
                for (int n; (n = packed.Read(buffer, 0, buffer.Length)) > 0;)
                {
                    if (all.Length + n > most)
                        return null;
                    all.Write(buffer, 0, n);
                }
            }
            catch (InvalidDataException) { }   // (cut short: what was read is looked at all the same)
            return all.Length == 0 ? null : all.ToArray();
        }
    }

    // ------------------------------------------------------------------ looking

    private static void Look(byte[] data, Result result)
    {
        if (data.Length < GameFileData.Size)
            return;
        var at = new List<int>();
        // the sum of the words before each place, on even and on odd addresses: a game file's is the difference of two
        var sums = new ushort[data.Length + 1];
        for (int i = 2; i <= data.Length; i++)
            sums[i] = (ushort)(sums[i - 2] + (data[i - 2] | data[i - 1] << 8));
        for (int i = 0; i + GameFileData.Size <= data.Length; i++)
            if ((ushort)(sums[i + GameFileData.Size] - sums[i]) == 0x5A5A && GameFileData.KindOf(data.AsSpan(i, GameFileData.Size)) != null)
                at.Add(i);

        // where the save memory begins: its game files are 0x500 apart, their copies 0xF00 further
        int start = data.Length is 0x2000 or 0x4000 or 0x8000 or 0x10000 or 0x20000 ? 0 : -1;
        foreach (int i in at)
        {
            byte[] file = GameFileData.ToTriforge(data.AsSpan(i, GameFileData.Size), GameFileData.KindOf(data.AsSpan(i, GameFileData.Size)).Value);
            int from = start >= 0 ? i - start : -1;
            int slot = from >= 0 && from % GameFileData.Size == 0 && from / GameFileData.Size < 6 ? from / GameFileData.Size % 3 + 1 : 0;
            bool isCopy = slot != 0 ? from >= GameFileData.Copies && at.Contains(i - GameFileData.Copies) : at.Contains(i - GameFileData.Copies);
            if (!isCopy && !result.Games.Any(g => g.Bytes.AsSpan().SequenceEqual(file)))   // (the first copy counts, as for the game)
                result.Games.Add(new Found { Bytes = file, Kind = GameFileData.KindOf(data.AsSpan(i, GameFileData.Size)).Value, Slot = slot });
        }
        if (start == 0 && data.Length >= 0x2010 && data.AsSpan(0x2000, 8).ToArray().All(b => b is >= 0x20 and < 0x7F) && char.IsAsciiLetterUpper((char)data[0x2000]))
            result.Randomizer = true;
        if (data.Length > 0x20000)
            LookInWorkMemory(data, at, result);
    }

    // The game being played: the same mark and name in the work memory at 0xF000, its module one where a game is played.
    private static void LookInWorkMemory(byte[] data, List<int> saved, Result result)
    {
        for (int i = 0xF000; i + 0x20000 - 0xF000 <= data.Length; i++)
        {
            if (data[i + GameFileData.MarkAt] is not (0xAA or 0x10) && data[i + GameFileData.MarkAt - 4] != 0xAA)
                continue;
            var file = data.AsSpan(i, GameFileData.Size);
            if (GameFileData.KindOf(file) is not { } kind || saved.Contains(i))
                continue;
            var memory = data.AsSpan(i - 0xF000, 0x20000);
            int module = memory[0x10];
            if (module is not (7 or 9 or 0xB or 0xE or 0xF or 0x12))
                continue;
            byte[] now = file.ToArray();
            // as the game's own "save and quit" leaves it (the game's GameSave): the keys of the dungeon he is in, the world he begins in, those
            // who do not wait for him
            int dungeon = memory[0x40C];
            if (dungeon < 0x20)
                now[0x37C + ((dungeon == 2 ? 0 : dungeon) >> 1)] = now[0x36F];
            if (now[0x3C5] < 3)
                now[0x3CA] = 0;
            if (now[0x3CC] is 6 or 9 or 10 or 13)
                now[0x3CC] = 0;
            now[0x36D] = Math.Max(now[0x36D], Math.Min(now[0x36C], (byte)24));
            now = GameFileData.ToTriforge(now, kind);
            if (!result.Games.Any(g => g.Bytes.AsSpan().SequenceEqual(now)))
                result.Games.Insert(0, new Found { Bytes = now, Kind = kind, Playing = true });
            return;
        }
    }
}
