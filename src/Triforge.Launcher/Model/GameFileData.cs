using System;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text;

namespace Triforge.Launcher.Model;

/// <summary>
/// The bytes of a game file (0x500) as the cartridge's save memory holds them, and a profile's three in its saves\sram.dat (each twice:
/// its copy 0xF00 further). What the launcher reads from an emulator and what the save editor changes go through here.
/// <para>A game file ends with a word that makes its 0x280 words add up to 0x5A5A, and has a mark at 0x3E5. The mark is not the same
/// everywhere: 0x55AA in the game and in Triforge; 0x9210 in Parallel Worlds' own ROM; the Japanese ROMs have theirs at 0x3E1 (a name of 4
/// letters, not 6), all that follows it 4 bytes earlier, up to the deaths.</para>
/// </summary>
public static class GameFileData
{
    public const int Size = 0x500, Copies = 0xF00, MemorySize = 0x2000;
    public const int NameAt = 0x3D9, MarkAt = 0x3E5, DeathsAt = 0x405, SumAt = 0x4FE;
    private const int kJapaneseMarkAt = 0x3E1;
    private const ushort kMark = 0x55AA, kParallelWorldsMark = 0x9210;

    /// <summary>Whose game file it is, by its mark.</summary>
    public enum Kind { Usual, Japanese, ParallelWorlds }

    public static ushort Word(ReadOnlySpan<byte> s, int at) => (ushort)(s[at] | s[at + 1] << 8);

    public static void SetWord(Span<byte> s, int at, int value) => (s[at], s[at + 1]) = ((byte)value, (byte)(value >> 8));

    /// <summary>Its sum is right (Intro_CheckCksum).</summary>
    public static bool SumIsRight(ReadOnlySpan<byte> file)
    {
        ushort sum = 0;
        for (int i = 0; i < Size; i += 2)
            sum += Word(file, i);
        return sum == 0x5A5A;
    }

    public static void FixSum(Span<byte> file)
    {
        ushort sum = 0;
        for (int i = 0; i < SumAt; i += 2)
            sum += Word(file, i);
        SetWord(file, SumAt, 0x5A5A - sum);
    }

    /// <summary>Whose it is; null: these bytes are no game file (the mark, hearts that can be, a name made of the font's tiles).</summary>
    public static Kind? KindOf(ReadOnlySpan<byte> file)
    {
        int most = file[0x36C], now = file[0x36D];
        if (most < 8 || most > 0xA0 || (most & 7) != 0 || now > most)
            return null;
        Kind? kind = Word(file, MarkAt) switch
        {
            kMark => Kind.Usual,
            kParallelWorldsMark => Kind.ParallelWorlds,
            _ => Word(file, kJapaneseMarkAt) == kMark ? Kind.Japanese : null,
        };
        for (int i = 0; i < (kind == Kind.Japanese ? 4 : 6); i++)
            if (Word(file, NameAt + 2 * i) > 0x3FF)
                return null;
        return kind;
    }

    /// <summary>A game file as Triforge keeps it: the usual mark and places, its sum right.</summary>
    public static byte[] ToTriforge(ReadOnlySpan<byte> file, Kind kind)
    {
        byte[] f = file[..Size].ToArray();
        if (kind == Kind.Japanese)   // from the mark to the deaths, 4 bytes further; the name's two letters more: none
        {
            file[kJapaneseMarkAt..(DeathsAt + 2 - 4)].CopyTo(f.AsSpan(MarkAt));
            f.AsSpan(kJapaneseMarkAt, 4).Clear();
        }
        SetWord(f, MarkAt, kMark);
        FixSum(f);
        return f;
    }

    /// <summary>The same the other way: as that game's own ROM reads it, for an emulator.</summary>
    public static byte[] FromTriforge(ReadOnlySpan<byte> file, Kind kind)
    {
        byte[] f = file[..Size].ToArray();
        if (kind == Kind.Japanese)
        {
            file[MarkAt..(DeathsAt + 2)].CopyTo(f.AsSpan(kJapaneseMarkAt));
            f.AsSpan(DeathsAt + 2 - 4, 4).Clear();
        }
        else if (kind == Kind.ParallelWorlds)
            SetWord(f, MarkAt, kParallelWorldsMark);
        if (kind != Kind.ParallelWorlds)   // (Triforge's larger purse: the original shows three figures)
            foreach (int at in new[] { 0x360, 0x362 })
                SetWord(f, at, Math.Min((int)Word(f, at), 999));
        FixSum(f);
        return f;
    }

    /// <summary>What a mod's data notes of the game file it was written with (the game's SaveMods.Mark).</summary>
    public static string MarkOf(ReadOnlySpan<byte> file)
    {
        byte[] saved = file[..SumAt].ToArray();
        Array.Clear(saved, NameAt, 12);
        return Convert.ToHexString(SHA256.HashData(saved))[..16];
    }

    // ------------------------------------------------------------------ a profile's three

    /// <summary>The profile's save memory (empty when it has none yet).</summary>
    public static byte[] ReadMemory(string savesFolder)
    {
        var memory = new byte[MemorySize];
        string path = Path.Combine(savesFolder, "sram.dat");
        if (!File.Exists(path))
            return memory;
        byte[] was = File.ReadAllBytes(path);
        if (was.Length < MemorySize)
            throw new InvalidDataException("The game files of this profile cannot be read.");
        Array.Copy(was, memory, MemorySize);
        return memory;
    }

    public static void WriteMemory(string savesFolder, byte[] memory)
    {
        Directory.CreateDirectory(savesFolder);
        string path = Path.Combine(savesFolder, "sram.dat"), next = path + ".new";
        File.WriteAllBytes(next, memory);
        File.Move(next, path, true);   // (whole, or not at all)
    }

    /// <summary>Game file 1-3 of a save memory, from its copy when it is damaged as the game does; null: empty.</summary>
    public static byte[] Of(byte[] memory, int slot)
    {
        foreach (int at in new[] { (slot - 1) * Size, (slot - 1) * Size + Copies })
            if (SumIsRight(memory.AsSpan(at, Size)) && Word(memory, at + MarkAt) == kMark)
                return memory.AsSpan(at, Size).ToArray();
        return null;
    }

    /// <summary>Puts it in the save memory, with its copy.</summary>
    public static void Put(byte[] memory, int slot, byte[] file)
    {
        file.CopyTo(memory, (slot - 1) * Size);
        file.CopyTo(memory, (slot - 1) * Size + Copies);
    }

    // ------------------------------------------------------------------ the name

    // The USA's letters by their code; a few are drawn by another tile than their code's (Text_FilterPlayerNameCharacters, the other way).
    private const string kLetters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789!?-.,";
    private const int kBlank = 0xA9;

    /// <summary>The letters a name may have.</summary>
    public static string Letters => kLetters;

    /// <summary>Its name, in the USA's letters.</summary>
    public static string NameOf(ReadOnlySpan<byte> file)
    {
        var sb = new StringBuilder();
        for (int i = 0; i < 6; i++)
        {
            int a = Word(file, NameAt + 2 * i), c = a & 0xF | (a >> 1) & 0xF0;
            if (c >= 0x5F)
                c = c >= 0x76 ? c - 0x42 : c == 0x5F ? 8 : c == 0x60 ? 0x22 : c == 0x61 ? 0x3E : c;
            sb.Append(c < kLetters.Length ? kLetters[c] : ' ');
        }
        return sb.ToString().TrimEnd();
    }

    /// <summary>Writes its name in the USA's tiles (what has no tile: a blank).</summary>
    public static void SetName(Span<byte> file, string name)
    {
        for (int i = 0; i < 6; i++)
        {
            int c = i < name.Length ? kLetters.IndexOf(name[i]) : -1;
            int code = c switch { 8 => 0x5F, 0x22 => 0x60, 0x3E => 0x61, >= 0x34 => c + 0x42, _ => c };
            SetWord(file, NameAt + 2 * i, c < 0 ? kBlank : code & 0xF | (code & 0xF0) << 1);
        }
    }

    /// <summary>
    /// Notes in saves\names.lang whose letters a file's name is in (the game's NameLanguages): with <paramref name="letters"/>, the game
    /// writes the name again in those of the version it plays.
    /// </summary>
    public static void NoteName(string savesFolder, int slot, string language, string letters)
    {
        string path = Path.Combine(savesFolder, "names.lang");
        var lines = File.Exists(path) ? File.ReadAllLines(path).Where(l => l.Length != 0 && !l.StartsWith(slot + " ", StringComparison.Ordinal)).ToList() : new();
        string line = $"{slot} {language}";
        if (letters != null)
            line += " " + string.Join(",", letters.PadRight(6)[..6].Select(c => ((int)c).ToString("x4")));
        lines.Add(line);
        Directory.CreateDirectory(savesFolder);
        File.WriteAllText(path, string.Join("\n", lines.OrderBy(l => l, StringComparer.Ordinal)) + "\n");
    }
}
