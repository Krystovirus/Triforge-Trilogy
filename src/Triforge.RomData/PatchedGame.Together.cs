using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;

namespace Triforge.RomData;

public sealed partial class PatchedGame
{
    /// <summary>One of several patches on the same version: its name for the player, the data and the tables made with it alone.</summary>
    public sealed record Layer(string Name, byte[] Data, byte[] Tables);

    /// <summary>What of a patch is not played, another above it having its own: <see cref="What"/> (Link, Texts, Pictures, Colors, Music, Rules,
    /// Screens, Ending), of the patch <see cref="Of"/>, the one of <see cref="By"/> in its place.</summary>
    public sealed record Hidden(string Of, string What, string By);

    /// <summary>Two patches that both change the places of the game (its world, its dungeons): one of them at a time.</summary>
    public sealed class PlacesException(string one, string other) : InvalidOperationException($"“{one}” and “{other}” both change the game's places: only one of them can be on.")
    {
        public string One { get; } = one;
        public string Other { get; } = other;
    }

    // Link's look goes as a whole: his pictures and their colors.
    private static readonly string[] kLink = { "kLinkGraphics", "kPalette_ArmorAndGloves", "kPalette_Sword", "kPalette_Shield" };
    // What is read together: all of it from the same patch.
    private static readonly string[][] kWhole =
    {
        new[] { "kDialogue", "kDialogueMap" }, new[] { "kEnding_Credits_Text", "kEnding_Credits_Offs", "kEnding_MapData" }, new[] { "kEnding0_Offs", "kEnding0_Data" },
        new[] { "kOverworldMapGfx", "kLightOverworldTilemap", "kDarkOverworldTilemap" },
    };

    /// <summary>
    /// Several patches of one version together: each one made alone (<see cref="Make(Rom, Rom, string, Action{double, string})"/>), then what each changes in the game put side
    /// by side, picture by picture, letter by letter; what two of them change is the first one's (<paramref name="topFirst"/>). Nothing of the
    /// ROM's places matters then: two patches that write in the same free place of a ROM go together. <see cref="PlacesException"/>: two that change
    /// the game's places their own way.
    /// </summary>
    public static (byte[] Data, byte[] Tables, IReadOnlyList<Hidden> Hidden) Together(Rom original, IReadOnlyList<Layer> topFirst)
    {
        var (data, tables) = Unpatched(original);
        var merged = new Merged(GameDataBuilder.Read(data), ReadTables(tables), topFirst);
        return merged.Make(tables);
    }

    // The version's data read as a patched one's is.
    private static (byte[] Data, byte[] Tables) Unpatched(Rom original)
    {
        var rom = Rom.From(original.ToArray(), original);
        rom.Version = RomVersions.Modified(rom, null, GameParts.None);
        byte[] data = null, tables = null;
        rom.ReadFor(() =>
        {
            data = GameDataBuilder.Build(rom);
            tables = GameDataBuilder.BuildTables(rom);
        });
        return (data, tables);
    }

    // zelda3_assets.tables' tables, as GameDataBuilder.BuildTables writes them.
    private static List<(string Name, byte[] Data)> ReadTables(byte[] file)
    {
        var list = new List<(string, byte[])>();
        if (file == null)
            return list;
        using var r = new BinaryReader(new MemoryStream(file, TablesAt(file), file.Length - TablesAt(file)));
        for (int n = r.ReadInt32(); n > 0; n--)
        {
            string name = Encoding.UTF8.GetString(r.ReadBytes(r.ReadByte()));
            list.Add((name, r.ReadBytes(r.ReadInt32())));
        }
        return list;
    }

    // Where the tables begin in that file: after its mark, its version, its language, its code's revision.
    private static int TablesAt(byte[] file)
    {
        int at = 5;
        for (int k = 0; k < 2; k++)
            at += 1 + file[at];
        return at;
    }

    private sealed class Merged(IReadOnlyList<(string Name, byte[] Data)> original, List<(string Name, byte[] Data)> originalTables, IReadOnlyList<Layer> topFirst)
    {
        private readonly List<Dictionary<string, byte[]>> _data = topFirst.Select(l => GameDataBuilder.Read(l.Data).ToDictionary(a => a.Name, a => a.Data)).ToList();
        private readonly List<List<(string Name, byte[] Data)>> _tables = topFirst.Select(l => ReadTables(l.Tables)).ToList();
        private readonly Dictionary<string, byte[]> _original = original.ToDictionary(a => a.Name, a => a.Data);
        private readonly List<Hidden> _hidden = new();

        public (byte[] Data, byte[] Tables, IReadOnlyList<Hidden> Hidden) Make(byte[] tables)
        {
            var result = new Dictionary<string, byte[]>(_original);
            int link = _data.FindIndex(d => Changes(d, "kLinkGraphics"));
            foreach (string[] group in kWhole.Append(link >= 0 ? kLink : []))
                if (First(group) is var first and >= 0)
                {
                    if (group == kLink)
                        first = link;
                    foreach (string name in group)
                        result[name] = _data[first][name];
                    // (other colors above his look: on it. Not a translation's, whose few colors are for the look he had)
                    for (int above = first - 1; group == kLink && above >= 0; above--)
                        foreach (string name in group.Skip(1).Where(_ => !Changes(_data[above], "kDialogue")))
                            Over(result, name, _data[above][name]);
                    foreach (int other in Enumerable.Range(first + 1, _data.Count - first - 1).Where(i => Changes(_data[i], group[0])))
                        Hide(other, group == kLink ? "Link" : PartName(group[0]), first);
                }
            var whole = kWhole.SelectMany(g => g).Concat(link >= 0 ? kLink : []).ToHashSet();
            foreach (var (name, own) in original.Where(a => !whole.Contains(a.Name)))
                result[name] = Of(name, own);
            var file = new AssetFile();
            foreach (var (name, _) in original)
                file.Uint8(name, result[name]);
            return (file.Write(), Tables(tables), _hidden);
        }

        // What a patch changes of a table, over what it is already.
        private void Over(Dictionary<string, byte[]> result, string name, byte[] its)
        {
            byte[] own = _original[name], r = (byte[])result[name].Clone();
            if (its.Length != own.Length || r.Length != own.Length)
                return;
            for (int at = 0; at + 2 <= own.Length; at += 2)
                if (!its.AsSpan(at, 2).SequenceEqual(own.AsSpan(at, 2)))
                    its.AsSpan(at, 2).CopyTo(r.AsSpan(at));
            result[name] = r;
        }

        private bool Changes(Dictionary<string, byte[]> data, string name) => !data[name].AsSpan().SequenceEqual(_original[name]);

        // The first patch that changes one of these; -1: none.
        private int First(string[] group) => _data.FindIndex(d => group.Any(name => Changes(d, name)));

        // One block of the game: the version's own, or that of the patches that change it.
        private byte[] Of(string name, byte[] own)
        {
            int[] by = Enumerable.Range(0, _data.Count).Where(i => Changes(_data[i], name)).ToArray();
            if (by.Length == 0)
                return own;
            if (by.Length == 1)
                return _data[by[0]][name];
            // (the letters go with the words: the patch whose texts are played comes first)
            if (name == "kDialogueFont" && First(kWhole[0]) is var words and >= 0)
                by = by.OrderByDescending(i => i == words).ToArray();
            byte[][] its = by.Select(i => _data[i][name]).ToArray();
            string part = PartName(name);
            byte[] both = name switch
            {
                "kSprGfx" or "kBgGfx" => Sheets(own, its, name == "kSprGfx" ? 12 : 0, by, part),
                "kDialogueFont" => Letters(own, its),
                _ when part == null => Places(own, its, by),
                _ when part == "Colors" => Colors(own, its, by),
                _ => null,
            };
            if (both != null)
                return both;
            for (int k = 1; k < by.Length; k++)
                if (!its[k].AsSpan().SequenceEqual(its[0]))
                    Hide(by[k], part, by[0]);
            return its[0];
        }

        private void Hide(int of, string what, int by)
        {
            if (what != null && !_hidden.Any(h => h.Of == topFirst[of].Name && h.What == what))
                _hidden.Add(new Hidden(topFirst[of].Name, what, topFirst[by].Name));
        }

        // What a block is for the player; null: the game's places.
        private static string PartName(string name)
        {
            bool Is(params string[] first) => first.Any(f => name.StartsWith(f, StringComparison.Ordinal));
            return Is("kSoundBank") ? "Music" : Is("kEnemyDamage", "kGenerated") ? "Rules" : Is("kDialogue") ? "Texts" : Is("kEnding") ? "Ending"
                : Is("kPalette", "kHudPal", "kOverworldMapPalette") ? "Colors" : Is("kBgTilemap") ? "Screens"
                : Is("kSprGfx", "kBgGfx", "kLinkGraphics", "kOverworldMapGfx") ? "Pictures" : null;
        }

        // The places of the game: together when they are not the same ones.
        private byte[] Places(byte[] own, byte[][] its, int[] by)
        {
            byte[] both = Words(own, its, out _, out int[,] lost);
            for (int k = 1; k < its.Length; k++)
                for (int above = 0; above < k; above++)
                    if (both == null || lost[k, above] > 0)
                        throw new PlacesException(topFirst[by[above]].Name, topFirst[by[k]].Name);
            return both;
        }

        private byte[] Colors(byte[] own, byte[][] its, int[] by)
        {
            byte[] both = Words(own, its, out int[] changed, out int[,] lost);
            if (both != null)
                HideLost(changed, lost, by, "Colors");
            return both;
        }

        // Told for those that lose more than a few of what they change, by the one that takes the most of it.
        private void HideLost(int[] changed, int[,] lost, int[] by, string part)
        {
            for (int k = 1; k < by.Length; k++)
            {
                int[] each = Enumerable.Range(0, k).Select(above => lost[k, above]).ToArray();
                if (each.Sum() * 5 > changed[k])
                    Hide(by[k], part, by[Array.IndexOf(each, each.Max())]);
            }
        }

        // Tables as long as the version's, word by word, the first one that changes it; null: one of another length. For each patch, how many
        // it changes, and how many of them another way than each one above it (lost).
        private static byte[] Words(byte[] own, byte[][] its, out int[] changed, out int[,] lost)
        {
            (changed, lost) = (new int[its.Length], new int[its.Length, its.Length]);
            if (its.Any(b => b.Length != own.Length))
                return null;
            byte[] r = (byte[])own.Clone();
            for (int at = 0; at < own.Length; at += 2)
            {
                int n = Math.Min(2, own.Length - at);
                int taken = -1;
                for (int k = 0; k < its.Length; k++)
                {
                    var word = its[k].AsSpan(at, n);
                    if (word.SequenceEqual(own.AsSpan(at, n)))
                        continue;
                    changed[k]++;
                    if (taken < 0)
                    {
                        word.CopyTo(r.AsSpan(at));
                        taken = k;
                    }
                    else if (!word.SequenceEqual(r.AsSpan(at, n)))
                        lost[k, taken]++;
                }
            }
            return r;
        }

        // The sheets of pictures, one of 8 x 8 pixels at a time.
        private byte[] Sheets(byte[] own, byte[][] its, int plain, int[] by, string part)
        {
            var sheets = Unpack(own);
            var others = its.Select(Unpack).ToArray();
            var (changed, lost) = (new int[its.Length], new int[its.Length, its.Length]);
            for (int i = 0; i < sheets.Count; i++)
            {
                byte[] Plain(byte[] sheet) => i < plain ? sheet : Decompress.Run(p => sheet[p], 0, false, out _);
                byte[] base_ = Plain(sheets[i]);
                byte[][] each = others.Select(o => o[i].AsSpan().SequenceEqual(sheets[i]) ? base_ : Plain(o[i])).ToArray();
                if (each.All(e => e.AsSpan().SequenceEqual(base_)))
                    continue;
                int odd = Array.FindIndex(each, e => e.Length != base_.Length);
                if (odd >= 0)
                {
                    int first = Array.FindIndex(each, e => !e.AsSpan().SequenceEqual(base_));
                    sheets[i] = others[first][i];
                    continue;
                }
                byte[] r = (byte[])base_.Clone();
                int size = r.Length == 0x600 ? 24 : 16;
                for (int at = 0; at + size <= r.Length; at += size)
                {
                    int taken = -1;
                    for (int k = 0; k < each.Length; k++)
                    {
                        var tile = each[k].AsSpan(at, size);
                        if (tile.SequenceEqual(base_.AsSpan(at, size)))
                            continue;
                        changed[k]++;
                        if (taken < 0)
                        {
                            tile.CopyTo(r.AsSpan(at));
                            taken = k;
                        }
                        else if (!tile.SequenceEqual(r.AsSpan(at, size)))
                            lost[k, taken]++;
                    }
                }
                sheets[i] = i < plain ? r : Stored(r);
            }
            HideLost(changed, lost, by, part);
            return AssetFile.PackArrays(sheets);
        }

        // The letters: each one's two halves and its width go together.
        private static byte[] Letters(byte[] own, byte[][] its)
        {
            var r = Unpack(Unpack(own)[0]);
            var others = its.Select(f => Unpack(Unpack(f)[0])).ToArray();
            byte[] font = r[0], widths = r[1], base_ = (byte[])font.Clone(), itsWidths = (byte[])widths.Clone();
            if (Unpack(own).Count != 1 || font.Length != 0x1000 || others.Any(o => o.Count != 2 || o[0].Length != font.Length || o[1].Length != widths.Length))
                return null;
            for (int letter = 0; letter < 128; letter++)
            {
                int tile = ((letter & 0xf) | (letter << 1) & 0xe0) * 16;
                foreach (var o in others)
                    if (!o[0].AsSpan(tile, 16).SequenceEqual(base_.AsSpan(tile, 16)) || !o[0].AsSpan(tile + 0x100, 16).SequenceEqual(base_.AsSpan(tile + 0x100, 16))
                        || letter < widths.Length && o[1][letter] != itsWidths[letter])
                    {
                        o[0].AsSpan(tile, 16).CopyTo(font.AsSpan(tile));
                        o[0].AsSpan(tile + 0x100, 16).CopyTo(font.AsSpan(tile + 0x100));
                        if (letter < widths.Length)
                            widths[letter] = o[1][letter];
                        break;
                    }
            }
            return AssetFile.PackArrays(new[] { AssetFile.PackArrays(new[] { font, widths }) });
        }

        // The tables of the game's code, each the first patch's that changes it.
        private byte[] Tables(byte[] file)
        {
            if (file == null)
                return null;
            var names = originalTables.Select(t => t.Name).Concat(_tables.SelectMany(t => t.Select(x => x.Name))).Distinct().ToList();
            var all = new List<(string Name, byte[] Data)>();
            static byte[] In(List<(string Name, byte[] Data)> tables, string name) => tables.FirstOrDefault(t => t.Name == name).Data;
            static bool Same(byte[] a, byte[] b) => a == null ? b == null : b != null && a.AsSpan().SequenceEqual(b);
            foreach (string name in names)
            {
                byte[] own = In(originalTables, name);
                int[] by = Enumerable.Range(0, _tables.Count).Where(i => !Same(In(_tables[i], name), own)).ToArray();
                byte[] its = by.Length == 0 ? own : In(_tables[by[0]], name);
                if (its != null)
                    all.Add((name, its));
            }
            var ms = new MemoryStream();
            var w = new BinaryWriter(ms);
            w.Write(file, 0, TablesAt(file));
            w.Write(all.Count);
            foreach (var (name, data) in all)
            {
                byte[] n = Encoding.UTF8.GetBytes(name);
                w.Write((byte)n.Length);
                w.Write(n);
                w.Write(data.Length);
                w.Write(data);
            }
            w.Flush();
            return ms.ToArray();
        }
    }

    // AssetFile.PackArrays read back.
    private static List<byte[]> Unpack(byte[] packed)
    {
        int count = BitConverter.ToUInt16(packed, packed.Length - 2), size = count >= 8192 ? 4 : 2;
        count = (count >= 8192 ? count - 8192 : count) + 1;
        int body = (count - 1) * size, end = packed.Length - 2;
        int At(int i) => i == 0 ? body : i == count ? end : body + (size == 4 ? BitConverter.ToInt32(packed, (i - 1) * 4) : BitConverter.ToUInt16(packed, (i - 1) * 2));
        return Enumerable.Range(0, count).Select(i => packed[At(i)..At(i + 1)]).ToList();
    }

    // A sheet as the game's decompression reads it, nothing made shorter: runs of bytes as they are.
    private static byte[] Stored(byte[] sheet)
    {
        var r = new List<byte>(sheet.Length + 8);
        for (int at = 0; at < sheet.Length; at += 0x400)
        {
            int n = Math.Min(0x400, sheet.Length - at) - 1;
            r.Add((byte)(0xe0 | n >> 8));
            r.Add((byte)n);
            r.AddRange(sheet.AsSpan(at, n + 1).ToArray());
        }
        r.Add(0xff);
        return r.ToArray();
    }
}
