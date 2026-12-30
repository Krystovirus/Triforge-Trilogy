using System;
using System.IO;
using System.Security.Cryptography;

namespace Triforge.RomData;

/// <summary>
/// A ROM of the game as the asset tool reads it (util.py, LoadedRom): a copier's 512-byte header taken away, known by
/// its SHA-1 (<see cref="RomVersions"/>), read at the SNES's own addresses (LoROM: bank &amp; 0x7f, 32 KB a bank).
/// </summary>
public sealed class Rom
{
    private readonly byte[] _rom;

    /// <summary>The ROM's SHA-1, upper-case hexadecimal (of the ROM without a copier's header).</summary>
    public string Sha1 { get; }

    /// <summary>Which version of the game it is; null when it is none the tool knows.</summary>
    public RomVersion Version { get; internal set; }

    /// <summary>The ROM's size, without a copier's header.</summary>
    public int Length => _rom.Length;

    /// <summary>The ROM a hack's patch was put on (<see cref="Patched"/>); null for a ROM as it is.</summary>
    public Rom Base { get; private init; }

    /// <summary>The file is a patch <see cref="Patched"/> can put on a ROM.</summary>
    public static bool IsPatch(ReadOnlySpan<byte> file) => Ips.Is(file) || Ups.Is(file) || Bps.Is(file);

    /// <summary>The ends of these files' names.</summary>
    public static readonly string[] PatchExtensions = { ".ips", ".ups", ".bps" };

    /// <summary>A hack of the game: <paramref name="original"/> with its patch (IPS, UPS or BPS) put on it, in memory.</summary>
    public static Rom Patched(Rom original, byte[] patch) =>
        new(Apply(original._rom, patch)) { Base = original };

    internal static byte[] Apply(byte[] file, byte[] patch) =>
        Ups.Is(patch) ? Ups.Apply(file, patch) : Bps.Is(patch) ? Bps.Apply(file, patch) : Ips.Apply(file, patch);

    /// <summary>A ROM made from another, its version to be said by who made it (<see cref="PatchedGame"/>).</summary>
    internal static Rom From(byte[] rom, Rom original) => new(rom) { Base = original };

    // Which part of the game each byte is read for, while its data is made (null: not looked at).
    private GameParts[] _readFor;

    /// <summary>What is being read now (GameDataBuilder says it).</summary>
    internal GameParts Reading { get; set; }

    /// <summary>What each byte of the ROM is read for while <paramref name="make"/> makes the game's data.</summary>
    internal GameParts[] ReadFor(Action make)
    {
        var seen = _readFor = new GameParts[_rom.Length];
        try { make(); }
        finally { _readFor = null; }
        return seen;
    }

    /// <summary>Its bytes, without a copier's header.</summary>
    public byte[] ToArray() => (byte[])_rom.Clone();

    public Rom(byte[] file)
    {
        byte[] rom = file;
        // Remove the SMC header? (a ROM is whole 32 KB banks: a translation may be larger than 1 MB, 1.5 MB)
        if ((rom.Length & 0x7fff) == 0x200)
            rom = rom.AsSpan(0x200).ToArray();
        string hash = Convert.ToHexString(SHA1.HashData(rom));
        RomVersion version = RomVersions.Find(hash);
        // Workaround for swedish rom with broken size
        if (version?.Language == "sv" && rom.Length == 0x10083b)
            rom = rom.AsSpan(0x200).ToArray();
        _rom = rom;
        Sha1 = hash;
        Version = version;
    }

    public static Rom Load(string path) => new(File.ReadAllBytes(path));

    /// <summary>The parts read from the ROM the patch was put on, in place of this one (what of it cannot be read).</summary>
    internal GameParts FromBase { get; set; }

    /// <summary>How many things of a changed game were read that the game itself never holds: a few in the places a hack does not use,
    /// a great many when its patch was made for another version.</summary>
    internal int Odd { get; set; }

    /// <summary>Where an address is in the ROM's bytes.</summary>
    internal int Offset(int ea) => ((ea >> 16) & 0x7f) * 0x8000 + (ea & 0x7fff);

    public byte GetByte(int ea)
    {
        if ((FromBase & Reading) != 0)
            return Base.GetByte(ea);
        if ((ea & 0x8000) == 0)
            throw new InvalidDataException($"Not a ROM address: 0x{ea:x}");
        int i = Offset(ea);
        if ((uint)i >= (uint)_rom.Length)
            throw new InvalidDataException($"Address 0x{ea:x} is past the end of the ROM.");
        if (_readFor != null)
            _readFor[i] |= Reading;
        return _rom[i];
    }

    public int GetWord(int ea) => GetByte(ea) + GetByte(ea + 1) * 256;

    public int Get24(int ea) => GetByte(ea) + GetByte(ea + 1) * 256 + GetByte(ea + 2) * 65536;

    public int GetInt8(int ea) => (sbyte)GetByte(ea);

    public int GetInt16(int ea) => (short)GetWord(ea);

    /// <summary>n bytes from addr, skipping the lower half of each bank.</summary>
    public byte[] GetBytes(int addr, int n)
    {
        var r = new byte[n];
        for (int i = 0; i < n; i++)
        {
            r[i] = GetByte(addr);
            addr += 1;
            if ((addr & 0x8000) == 0)
                addr += 0x8000;
        }
        return r;
    }

    /// <summary>n words from addr, skipping the lower half of each bank.</summary>
    public int[] GetWords(int addr, int n)
    {
        var r = new int[n];
        for (int i = 0; i < n; i++)
        {
            r[i] = GetWord(addr);
            addr += 2;
            if ((addr & 0x8000) == 0)
                addr += 0x8000;
        }
        return r;
    }
}
