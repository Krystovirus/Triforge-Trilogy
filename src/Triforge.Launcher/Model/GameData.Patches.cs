using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SharpCompress.Archives;
using SharpCompress.Common;
using SharpCompress.Readers;
using Triforge.RomData;

namespace Triforge.Launcher.Model;

/// <summary>
/// Patches the player puts on the game (.ips, .ups, .bps, alone or in the .zip, .rar or .7z they were downloaded in): a translation, other
/// pictures, other maps, music. The patch goes on the player's own ROM, the version it is made for, in memory, and makes a game data of its own
/// (Triforge.RomData, PatchedGame). A profile's patches: GameData.PatchList.cs. The original ROM is kept beside the
/// patched one (original.sfc), to make the data again.
/// </summary>
public static partial class GameData
{
    /// <summary>What a game data's patches are and do.</summary>
    public sealed class PatchInfo
    {
        /// <summary>The patches' names, the first one put first.</summary>
        public List<string> Names { get; set; } = new();
        /// <summary>The version they are on, for the player (USA, Europe...).</summary>
        public string On { get; set; }
        /// <summary>The language its dialogue is in, when a patch changed it (Entry.Language stays its version's: how its data is read).</summary>
        public string Language { get; set; }
        /// <summary>The parts of the game it changes (GameParts' names), and those that could not be read (the original's are played).</summary>
        public string[] Changed { get; set; } = Array.Empty<string>();
        public string[] NotRead { get; set; } = Array.Empty<string>();
        /// <summary>How many bytes of the game's program it changes: not played.</summary>
        public int Program { get; set; }
        /// <summary>What of a patch of a profile's list is not played, another one above it changing it too (their ids).</summary>
        public PatchedGame.Hidden[] Hidden { get; set; }
    }

    /// <summary>A file the player gave: the ROM it stands for; for a patched one, the original and the patches' names.</summary>
    private sealed record Given(byte[] Rom, byte[] Original = null, IReadOnlyList<string> Patches = null);

    /// <summary>A file with several patches Triforge does not know: the player says which one (its name).</summary>
    public sealed class SeveralPatchesException(string[] names) : Exception("There are several patches in this file: choose one.")
    {
        public string[] Names { get; } = names;
    }

    /// <summary>The kinds of files a patch is given as: itself, or what it was downloaded in.</summary>
    public static readonly string[] PatchExtensions = [.. Rom.PatchExtensions, ".zip", ".rar", ".7z"];

    private const int kLargestPatch = 0x800000;

    // The ROM a file stands for: itself; or a patch (alone or in the file it was downloaded in) put on the player's own ROM, the one it is
    // made for. InvalidDataException with what to tell the player.
    private static Given RomOf(byte[] file, string name, string pick)
    {
        var originals = Originals(null);
        var read = Read(file, name, pick, originals);
        if (read.Patches == null)
            return new Given(read.Hack ?? file);
        var (its, _, original, rom) = read.Patches[0];
        return new Given(rom.ToArray(), original.ToArray(), new[] { its });
    }

    // What a file holds: the patch chosen in it, put on the version it is made for (the first of those that do as well); or the ROM of a
    // hack Triforge has everything of; neither: a ROM as it is.
    private static (List<(string Name, byte[] Patch, Rom Original, Rom Rom)> Patches, byte[] Hack) Read(byte[] file, string name, string pick, List<Rom> originals)
    {
        var patches = Rom.IsPatch(file) ? new List<(string Name, byte[] Patch)> { (NameOf(name), file) } : IsArchive(file) ? PatchesIn(file) : null;
        if (patches == null)
        {
            // a ROM someone patched already
            if (originals.Count > 0 && file.Length is >= 0x80000 and <= 0x800000 + 0x200 && new Rom(file) is { } rom && rom.Version is not { Supported: true } && PatchedGame.BaseOf(originals, rom) is { } its)
                return (new() { (rom.Version?.Label ?? NameOf(name), Ips.Between(its.ToArray(), rom.ToArray()), its, rom) }, null);
            return (null, null);
        }
        if (originals.Count == 0)
            throw new InvalidDataException("This is a patch: it changes A Link to the Past. Add your own ROM first, the version the patch is made for, then this file.");
        if (originals.Find(o => o.Sha1 == RomVersions.UsaSha1) is { } usa)
            foreach (var (_, patch) in patches)
                try
                {
                    if (Rom.Patched(usa, patch) is { Version: { Hack: not null, Supported: true } } hack)
                        return (null, hack.ToArray());
                }
                catch (InvalidDataException) { }
        if (pick != null)
            patches = patches.Where(p => p.Name == pick).ToList();
        var made = new List<(string Name, byte[] Patch, Rom Original, Rom Rom)>();
        InvalidDataException refused = null;
        foreach (var (its, patch) in patches)
            try
            {
                var (original, rom) = PatchedGame.For(originals, patch);
                if (rom.Length is < 0x80000 or > 0x800000)
                    throw new InvalidDataException("This patch is for another game, or it is damaged.");
                if (rom.Sha1 != original.Sha1 && made.All(m => m.Rom.Sha1 != rom.Sha1))   // (the same patch, for a ROM with a header)
                    made.Add((rom.Version?.Label ?? its, patch, original, rom));
            }
            catch (InvalidDataException ex) { refused = ex; }
        if (made.Count > 1)
            throw new SeveralPatchesException(made.Select(m => m.Name).ToArray());
        if (made.Count == 0)
            throw refused ?? new InvalidDataException("This patch changes nothing in this version of A Link to the Past.");
        return (made, null);
    }

    // The player's ROMs a patch can be put on, as they were sold: the one `on` plays (or was made from) first, then the USA's, which
    // most patches are made for.
    private static List<Rom> Originals(Entry on)
    {
        string first = on == null ? null : on.Patch != null && File.Exists(on.OriginalPath) ? new Rom(File.ReadAllBytes(on.OriginalPath)).Sha1 : on.Edited ? on.Base : on.Sha1;
        return All().Where(e => !e.Edited && e.Patch == null && RomVersions.All.Any(v => v.Sold && v.Sha1 == e.Sha1) && File.Exists(e.RomPath))
            .OrderByDescending(e => e.Sha1 == first).ThenByDescending(e => e.Sha1 == RomVersions.UsaSha1).Select(e => new Rom(File.ReadAllBytes(e.RomPath))).ToList();
    }

    // A patch's name for the player: its file's, without its folder and its end.
    private static string NameOf(string file)
    {
        string name = Path.GetFileNameWithoutExtension((file ?? "").Replace('\\', '/').Split('/')[^1]).Replace('_', ' ').Trim();
        return name.Length == 0 ? "Patch" : name.Length > 48 ? name[..48].TrimEnd() : name;
    }

    // A .zip, a .rar, a .7z.
    private static bool IsArchive(ReadOnlySpan<byte> file) =>
        file.StartsWith("PK\x3\x4"u8) || file.StartsWith("Rar!\x1a\x07"u8) || file.StartsWith((ReadOnlySpan<byte>)[0x37, 0x7a, 0xbc, 0xaf, 0x27, 0x1c]);

    private static List<(string Name, byte[] Patch)> PatchesIn(byte[] file)
    {
        var found = new List<(string Name, byte[] Patch)>();
        static bool Wanted(string name, long length) => length <= kLargestPatch && Rom.PatchExtensions.Any(x => name.EndsWith(x, StringComparison.OrdinalIgnoreCase));
        void Take(string name, long length, Stream from)
        {
            byte[] patch = new byte[length];   // (never more than it said)
            from.ReadExactly(patch);
            if (Rom.IsPatch(patch))
                found.Add((NameOf(name), patch));
        }
        // (a music pack holds a patch too, for a console: it is for the mod that plays its music)
        static void NotMusic(IEnumerable<string> names)
        {
            if (names.Any(n => n.EndsWith(".pcm", StringComparison.OrdinalIgnoreCase)))
                throw new InvalidDataException("This is a music pack, not a patch of the game.");
        }
        try
        {
            if (file[0] == 'P')
            {
                using var zip = new System.IO.Compression.ZipArchive(new MemoryStream(file));
                NotMusic(zip.Entries.Select(e => e.Name));
                foreach (var e in zip.Entries.Where(e => Wanted(e.Name, e.Length)).Take(24))
                    using (var from = e.Open())
                        Take(e.Name, e.Length, from);
            }
            else
            {
                using var archive = ArchiveFactory.Open(new MemoryStream(file), new ReaderOptions());
                var entries = archive.Entries.Where(e => !e.IsDirectory && e.Key != null).ToList();
                NotMusic(entries.Select(e => e.Key));
                if (entries.Any(e => e.IsEncrypted))
                    throw new InvalidDataException("This is a file with a password: unpack it yourself, then give the patch that is in it.");
                var wanted = entries.Where(e => Wanted(e.Key, e.Size)).Take(24).ToList();
                // (files packed together are read from the first to the last. A few MB: a patch comes with little else)
                if (wanted.Count == 0 || entries.Sum(e => Math.Max(0, e.Size)) > 32L * kLargestPatch) { }
                else if (!archive.IsSolid && archive.Type != ArchiveType.SevenZip)
                    foreach (var e in wanted)
                        using (var from = e.OpenEntryStream())
                            Take(e.Key, e.Size, from);
                else
                    using (var reader = archive.ExtractAllEntries())
                        while (found.Count < 24 && reader.MoveToNextEntry())
                            if (!reader.Entry.IsDirectory && reader.Entry.Key is { } key && Wanted(key, reader.Entry.Size))
                                using (var from = reader.OpenEntryStream())
                                    Take(key, reader.Entry.Size, from);
            }
        }
        catch (Exception ex) when (ex is IOException or SharpCompressException or InvalidOperationException or NotSupportedException or ArgumentException or IndexOutOfRangeException or OverflowException
            || ex is InvalidDataException && !ex.Message.StartsWith("This is a", StringComparison.Ordinal))
        {
            throw new InvalidDataException("This file could not be read: it may be damaged. Download it again.");
        }
        if (found.Count == 0)
            throw new InvalidDataException("There is no patch (.ips, .ups or .bps) in this file. If your ROM is in it, take it out first.");
        // two of the same name (one a folder): told apart
        for (int i = 0; i < found.Count; i++)
            if (found.FindIndex(f => f.Name == found[i].Name) is var first && first < i)
                found[i] = ($"{found[i].Name} ({found.Take(i).Count(f => f.Name.StartsWith(found[first].Name, StringComparison.Ordinal)) + 1})", found[i].Patch);
        return found;
    }

    /// <summary>The name a patched game gets at first: its language's, when the patch is a translation; else the patches'.</summary>
    private static string DefaultName(IReadOnlyList<string> patches, string language, RomVersion on) =>
        patches.Count == 1 && language != on.Language && s_languages.TryGetValue(language, out string its) ? $"A Link to the Past ({its})" : $"A Link to the Past + {string.Join(" + ", patches)}";

    private static readonly Dictionary<string, string> s_languages = new()
    {
        ["us"] = "English", ["es"] = "Spanish", ["pt"] = "Portuguese", ["fr"] = "French", ["de"] = "German", ["it"] = "Italian", ["nl"] = "Dutch", ["sv"] = "Swedish", ["pl"] = "Polish", ["fi"] = "Finnish", ["id"] = "Indonesian",
    };

    // The game data of a patched ROM, kept with the original it was made from.
    private static Entry MakePatched(Given g, Action<double, string> progress)
    {
        var original = new Rom(g.Original);
        var on = original.Version;
        var rom = new Rom(g.Rom);
        var before = Read(rom.Sha1);
        var names = before?.Patch?.Names ?? g.Patches;   // (added once with its patch: its names stay)
        string label = LabelOf(on, names);
        var game = PatchedGame.Make(original, rom, label, progress);
        string language = PatchedGame.LanguageOf(original, rom);
        var e = new Entry
        {
            Sha1 = rom.Sha1, Name = string.IsNullOrWhiteSpace(before?.Name) ? DefaultName(names, language, on) : before.Name, Label = label, Language = on.Language,
            Builder = GameDataBuilder.PatchedVersion, Added = before?.Added ?? DateTime.Now,
            Patch = new PatchInfo
            {
                Names = names.ToList(), On = on.Label, Language = language, Changed = Names(game.Changed), NotRead = Names(game.NotRead), Program = game.Program.Sum(p => p.Length),
            },
        };
        Directory.CreateDirectory(e.Folder);
        File.WriteAllBytes(e.OriginalPath, g.Original);
        Write(e, g.Rom, game.Data, game.Tables);
        return e;
    }

    private static string LabelOf(RomVersion on, IReadOnlyList<string> patches) => $"{on.Label} + {string.Join(" + ", patches)}";

    private static string[] Names(GameParts parts) =>
        Enum.GetValues<GameParts>().Where(p => p is not (GameParts.None or GameParts.All) && (parts & p) != 0).Select(p => p.ToString()).ToArray();
}
