using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Numerics;

namespace Triforge.RomData;

/// <summary>
/// The game made from the player's ROM (any version as it was sold: RomVersion.Sold) and a patch Triforge does not know (a
/// translation, other letters, colours, maps, music). Triforge plays the game's data, not a ROM's program: what the patch changes in the data is taken, part by part; a part
/// that cannot be read stays the original's; what it changes in the program is not played, and the player is told
/// (<see cref="Changed"/>, <see cref="NotRead"/>, <see cref="ChangesProgram"/>).
/// </summary>
public sealed partial class PatchedGame
{
    /// <summary>The ROM with its patch.</summary>
    public Rom Rom { get; private init; }
    /// <summary>zelda3_assets.dat and zelda3_assets.tables.</summary>
    public byte[] Data { get; private init; }
    public byte[] Tables { get; private init; }
    /// <summary>The parts of the game the patch changes, taken.</summary>
    public GameParts Changed { get; private init; }
    /// <summary>The parts it changes in a way Triforge cannot read: the original's are played.</summary>
    public GameParts NotRead { get; private init; }
    /// <summary>What stopped the reading of each of them (tools/RomData/RomDataCheck shows it).</summary>
    public IReadOnlyList<string> Why { get; private init; }
    /// <summary>What was read that the game itself never holds (<see cref="Rom.Odd"/>).</summary>
    public int Odd => Rom.Odd;
    /// <summary>It also changes the game's program (how it works): that is not played.</summary>
    public bool ChangesProgram { get; private init; }
    /// <summary>What it changes that is no data Triforge reads: where in the ROM's file, how many bytes.</summary>
    public IReadOnlyList<(int At, int Length)> Program { get; private init; }

    /// <summary>
    /// That patch put on a version's ROM; <paramref name="name"/>: its name, for the player. InvalidDataException with what to tell the
    /// player: not a patch of this ROM, or nothing in it Triforge plays.
    /// </summary>
    public static PatchedGame Make(Rom original, byte[] patch, string name, Action<double, string> progress = null) =>
        Make(original, Put(original, patch), name, progress);

    /// <summary>The same from the ROM already patched (kept by the launcher), and the version's as it was sold.</summary>
    public static PatchedGame Make(Rom original, Rom patched, string name, Action<double, string> progress = null)
    {
        if (original.Version is not { Sold: true })
            throw new InvalidDataException("A patch needs an unmodified version of A Link to the Past.");
        byte[] bytes = patched.ToArray();
        if (bytes.AsSpan().SequenceEqual(original.ToArray()))
            throw new InvalidDataException("This patch changes nothing in this version of A Link to the Past.");
        var notRead = GameParts.None;
        var why = new List<string>();
        while (true)
        {
            Rom rom = Rom.From(bytes, original);
            byte[] data = null, tables = null;
            GameParts[] readFor;
            try
            {
                rom.Version = RomVersions.Modified(rom, name, notRead);
                rom.FromBase = notRead;
                readFor = rom.ReadFor(() =>
                {
                    data = GameDataBuilder.Build(rom, null, progress);
                    tables = GameDataBuilder.BuildTables(rom);
                });
            }
            catch (Exception ex) when (ex is InvalidDataException or NotSupportedException or IndexOutOfRangeException or KeyNotFoundException or ArgumentException or OverflowException or NullReferenceException)
            {
                // that part is not kept as the game's: the original's, and again
                var part = rom.Reading;
                if (part == GameParts.None || (notRead & part) != 0)
                    throw new InvalidDataException("The game's data could not be made from this patch: " + ex.Message);
                notRead |= part;
                why.Add($"{part}: {ex.Message} {ex.StackTrace?.Split('\n').FirstOrDefault(l => l.Contains("Triforge.RomData"))?.Trim()}");
                continue;
            }
            return Told(original, rom, bytes, data, tables, readFor, notRead, why);
        }
    }

    private static PatchedGame Told(Rom original, Rom rom, byte[] bytes, byte[] data, byte[] tables, GameParts[] readFor, GameParts notRead, List<string> why)
    {
        byte[] own = original.ToArray();
        GameParts[] ownRead = OriginalReadFor(original);
        var changed = GameParts.None;
        var program = new List<(int At, int Length)>();
        foreach (string name in rom.Version.Layout.PatchedTables)
            changed |= RomLayout.PartOfTable(name);
        foreach (int operand in RomVersions.Modified(Rom.From(own, original), null, GameParts.None).Layout.Followed)
            for (int k = 0, at = rom.Offset(operand); k < 3; k++)
                readFor[at + k] |= GameParts.All;
        for (int i = 0; i < bytes.Length; i++)
        {
            if (i < own.Length && bytes[i] == own[i])
                continue;
            if (readFor[i] != GameParts.None)
                changed |= (readFor[i] == GameParts.All ? GameParts.None : readFor[i]) & ~GameParts.Screens;   // (its tables, above)
            else if (i < own.Length && ownRead[i] == GameParts.None && (i is < 0x7fb0 or >= 0x8000) && !Free(own, i))
            {
                if (program.Count > 0 && i - (program[^1].At + program[^1].Length) < 16)
                    program[^1] = (program[^1].At, i - program[^1].At + 1);
                else
                    program.Add((i, 1));
            }
        }
        // (a few bytes beside data: what is left of a table made shorter, not the program)
        program.RemoveAll(p => p.Length < 16 && Enumerable.Range(1, 16).Any(k => p.At >= k && readFor[p.At - k] != GameParts.None && readFor[p.At - k] != GameParts.All));
        changed &= ~notRead;
        // The right version leaves one part at most that cannot be read (its texts, its end). Without the world, or three parts, it is
        // another version's, or a game kept its own way: half of one game and half of another would be no game.
        if (notRead != GameParts.None && (changed == GameParts.None || (notRead & GameParts.World) != 0 || BitOperations.PopCount((uint)notRead) >= 3))
            throw new InvalidDataException("Triforge could not read most of what this patch changes. It may be made for another version of the game: its page says which one. Add that ROM first, then this file.");
        if (changed == GameParts.None)
            throw new InvalidDataException("This patch only changes the game's program: how the game works. Triforge has a program of its own, so there is nothing of this patch it can play.");
        return new PatchedGame { Rom = rom, Data = data, Tables = tables, Changed = changed, NotRead = notRead, Why = why, ChangesProgram = program.Count > 0, Program = program };
    }

    // What the original's bytes are read for: data there, so what a patch leaves of it in place of its own, shorter, is no program.
    private static GameParts[] OriginalReadFor(Rom original)
    {
        var rom = Rom.From(original.ToArray(), original);
        rom.Version = original.Version;
        GameParts[] read = rom.ReadFor(() => GameDataBuilder.Build(rom));
        foreach (var (at, length) in RomLayout.TablesAt(rom).Concat(TextLanguages.TextAt(rom)))
            for (int k = 0; k < length; k++)
                read[at + k] |= GameParts.Screens;
        return read;
    }

    /// <summary>
    /// The version a patch is made for, among the player's (the one asked for first), and that ROM with the patch on it. A UPS or a
    /// BPS patch goes on that one alone; an IPS does not say: it is the version on which the most of it can be read, the first when
    /// another does no better. InvalidDataException with what to tell the player: it goes on none of them.
    /// </summary>
    public static (Rom Original, Rom Patched) For(IReadOnlyList<Rom> originals, byte[] patch)
    {
        var tried = new List<(Rom Original, Rom Patched, int Lost, double Fits, int Misfits, int Program)>();
        InvalidDataException refused = null;
        RomVersion says = MadeFor(patch);   // (the versions are all as long: put on another, it would make a broken game without a word)
        foreach (var original in originals.Where(o => says == null || o.Sha1 == says.Sha1))
            try
            {
                Rom patched = Put(original, patch);
                if (!Ips.Is(patch))
                    return (original, patched);
                byte[] own = original.ToArray();
                double fits = Ips.Fits(Ips.IsForHeaded(own, patch) ? [.. new byte[0x200], .. own] : own, patch, out int misfits);
                var (lost, program) = Lost(original, patched);
                if (tried.Count == 0 && lost == 0 && misfits == 0)
                    return (original, patched);
                tried.Add((original, patched, lost, fits, misfits, program));
            }
            catch (InvalidDataException ex) { refused ??= ex; }
        if (tried.Count == 0)
            throw says != null && originals.All(o => o.Sha1 != says.Sha1)
                ? new InvalidDataException($"This patch is made for the {says.Label} version of A Link to the Past: add that ROM first, then this file.") : refused;
        // (the parts that cannot be read; the pieces that do not begin and end with a change; what is written over the program)
        bool Better(int a, int b) => tried[a].Lost != tried[b].Lost ? tried[a].Lost < tried[b].Lost
            : Math.Abs(tried[a].Fits - tried[b].Fits) > 0.01 || Math.Min(tried[a].Misfits, tried[b].Misfits) == 0 && Math.Max(tried[a].Misfits, tried[b].Misfits) > 2 ? tried[a].Fits > tried[b].Fits
            : tried[a].Program + 16 + tried[b].Program / 10 < tried[b].Program;
        int first = 0;
        for (int i = 1; i < tried.Count; i++)
            if (Better(i, first)) first = i;
        var best = tried[first];
        return (best.Original, best.Patched);
    }

    /// <summary>The version a ROM someone patched already was made from, among the player's; null: none of them.</summary>
    public static Rom BaseOf(IReadOnlyList<Rom> originals, Rom patched) =>
        originals.Select(o => (Rom: o, Kept: Kept(o, patched))).Where(o => o.Kept > 0.5).OrderBy(o => Lost(o.Rom, patched).Parts).ThenByDescending(o => o.Kept).FirstOrDefault().Rom;

    // How many parts of the game cannot be read with the patch on that version (more than all of them: nothing of it can be played), and
    // how many bytes of its program it changes.
    private static (int Parts, int Program) Lost(Rom original, Rom patched)
    {
        try
        {
            var game = Make(original, patched, null);
            return (BitOperations.PopCount((uint)game.NotRead), game.Program.Sum(p => p.Length));
        }
        catch (InvalidDataException) { return (32, 0); }
    }

    /// <summary>How much of a version's ROM is in that one still (1: all of it): a ROM that is this version with something changed has
    /// more than half of it.</summary>
    private static double Kept(Rom original, Rom rom)
    {
        byte[] a = original.ToArray(), b = rom.ToArray();
        if (b.Length < a.Length)
            return 0;
        int same = 0;
        for (int i = 0; i < a.Length; i++)
            if (a[i] == b[i]) same++;
        return same / (double)a.Length;
    }

    /// <summary>The version a patch says it is made for (a UPS or a BPS one holds the CRC-32 of its ROM); null: it does not say, or it is
    /// none Triforge knows.</summary>
    public static RomVersion MadeFor(byte[] patch)
    {
        if (!Ups.Is(patch) && !Bps.Is(patch) || patch.Length < 16)
            return null;
        uint crc = BitConverter.ToUInt32(patch, patch.Length - 12);
        return RomVersions.All.FirstOrDefault(v => v.Sold && v.Crc32 == crc);
    }

    // The original ROM's empty places: 16 of the same byte (0x00 or 0xFF) around.
    private static bool Free(byte[] own, int i)
    {
        byte b = own[i];
        if (b is not (0 or 0xff))
            return false;
        int from = i, to = i;
        while (from > 0 && own[from - 1] == b && i - from < 32) from--;
        while (to < own.Length - 1 && own[to + 1] == b && to - i < 32) to++;
        return to - from >= 32;
    }

    /// <summary>
    /// The patch on the ROM as it is, or on the ROM with a copier's header of 512 bytes, which some patches are made for: the lengths a
    /// UPS or a BPS patch gives say which; for an IPS, see <see cref="Ips.IsForHeaded"/>. InvalidDataException with what to tell the
    /// player when it is for another game.
    /// </summary>
    private static Rom Put(Rom on, byte[] patch)
    {
        byte[] plain = on.ToArray(), headed = new byte[plain.Length + 0x200];
        plain.CopyTo(headed, 0x200);
        if (Ips.Is(patch))
        {
            try { return new Rom(Ips.IsForHeaded(plain, patch) ? Ips.Apply(headed, patch)[0x200..] : Ips.Apply(plain, patch)); }
            catch (Exception ex) when (ex is InvalidDataException or IndexOutOfRangeException or ArgumentException) { throw new InvalidDataException("This patch is damaged: download it again."); }
        }
        try { return new Rom(Rom.Apply(plain, patch)); }
        catch (InvalidDataException) { }
        byte[] r;
        try { r = Rom.Apply(headed, patch); }
        catch (InvalidDataException) { throw new InvalidDataException("This patch is for another version of the game, or it is damaged."); }
        return new Rom(r[0x200..]);
    }
}
