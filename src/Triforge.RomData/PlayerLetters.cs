using System;
using System.Buffers.Binary;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Triforge.RomData;

/// <summary>
/// The letters of the player's own ROM as fonts (TrueType files made in memory, never kept): its HUD's capitals and its
/// messages' letters, for the launcher's pages when the player chose "The game's" letters. Triforge holds none of them.
/// </summary>
public static class PlayerLetters
{
    /// <summary>The titles' font and the texts'; null: that ROM has none for our alphabet (or it cannot be read).</summary>
    public static (byte[] Titles, byte[] Texts)? Of(byte[] file)
    {
        try
        {
            var rom = new Rom(file);
            if (rom.Version?.Layout is not { OwnText: null } layout)
                return null;
            var titles = Capitals(rom, layout);
            var texts = Texts(rom, rom.Version.Text?.ReadAs ?? rom.Version.Language);
            return titles.Count < 26 || !texts.ContainsKey('e') ? null : (PixelFont.Make("Player Titles", titles, 8, 7), PixelFont.Make("Player Texts", texts, 16, 13));
        }
        catch (Exception e) when (e is InvalidDataException or KeyNotFoundException or IndexOutOfRangeException or ArgumentException)
        {
            return null;
        }
    }

    private const int kHudSheet = 220, kHudA = 0x50;   // (the HUD's tiles, among all the compressed sheets; its letter A)

    private static Dictionary<char, bool[][]> Capitals(Rom rom, RomLayout layout)
    {
        byte[] sheet = Decompress.Run(rom, layout.CompSpritePtrs(rom)[kHudSheet - RomLayout.BgGfxCount], false, out _);
        var all = new Dictionary<char, bool[][]>();
        for (int i = 0; i < 26; i++)
        {
            all[(char)('A' + i)] = all[(char)('a' + i)] = Tile(sheet, kHudA + i);
        }
        return all;
    }

    private static Dictionary<char, bool[][]> Texts(Rom rom, string lang)
    {
        var (tiles, _) = Font.Encode(Font.Decode(rom, lang), lang);
        string[] alphabet = (rom.Version.Text ?? TextLanguages.All[lang]).Alphabet;
        var all = new Dictionary<char, bool[][]>();
        for (int i = 0; i < Math.Min(alphabet.Length, 128); i++)
        {
            string l = alphabet[i] == "[...]" ? "\u2026" : alphabet[i];
            int tile = (i & 0xf) | (i << 1) & 0xe0;   // (a letter is two tiles, one under the other)
            if (l.Length == 1 && l[0] > ' ')
                all.TryAdd(l[0], Tile(tiles, tile).Concat(Tile(tiles, tile + 16)).ToArray());
        }
        foreach (var (c, like) in new[] { ('\u2019', '\''), ('\u2013', '-'), ('\u2014', '-'), ('\u201c', '"'), ('\u201d', '"') })
            if (all.TryGetValue(like, out var its))
                all.TryAdd(c, its);
        // signs the messages do without, as thin as its letters (its foot is the thirteenth row)
        foreach (var (c, rows) in new[]
        {
            (':', "..|..|..|..|..|##|##|..|..|..|..|##|##"), ('\u00b7', "..|..|..|..|..|..|..|##|##"),
            ('/', ".....|.....|....#|....#|...#.|...#.|..#..|..#..|..#..|.#...|.#...|#....|#...."),
            ('+', ".....|.....|.....|.....|.....|..#..|..#..|#####|..#..|..#.."),
            ('%', "......|......|......|##...#|##..#.|....#.|...#..|...#..|..#...|.#....|.#..##|#...##"),
        })
            all.TryAdd(c, rows.Split('|').Select(r => r.Select(d => d == '#').ToArray()).ToArray());
        return all;
    }

    // An 8x8 tile of 2 bits a pixel: what is of the colour 2, the letters' own (the others are their shade).
    private static bool[][] Tile(byte[] tiles, int n) => Enumerable.Range(0, 8).Select(y =>
    {
        int at = n * 16 + y * 2;
        return Enumerable.Range(0, 8).Select(x => (tiles[at] >> (7 - x) & 1) == 0 && (tiles[at + 1] >> (7 - x) & 1) == 1).ToArray();
    }).ToArray();
}

/// <summary>A TrueType font of square pixels, just what a browser asks of one.</summary>
internal static class PixelFont
{
    private const int U = 64;   // a pixel, in the font's units

    /// <param name="letters">Each letter's rows, from the top.</param>
    /// <param name="em">The pixels of the font's size.</param>
    /// <param name="up">How many of them are over the line the letters stand on.</param>
    public static byte[] Make(string name, Dictionary<char, bool[][]> letters, int em, int up)
    {
        var chars = letters.Where(l => l.Value.Any(r => r.Any(on => on))).Select(l => l.Key).Order().ToList();
        int gap = em / 8, space = em * 3 / 8, down = em - up;
        var glyf = new Data();
        var loca = new Data();
        var hmtx = new Data();
        int most = 0, wide = 0;
        // the first two have no picture: the one of a letter it has not, the space
        foreach (int w in new[] { em / 2, space })
        {
            loca.U32(glyf.Length);
            hmtx.U16(w * U).U16(0);
        }
        foreach (char c in chars)
        {
            bool[][] rows = letters[c];
            int left = rows.Min(r => Array.IndexOf(r, true) is >= 0 and var x ? x : 99), right = rows.Max(r => Array.LastIndexOf(r, true));
            // a box for each run of pixels of a row
            var boxes = new List<(int X0, int Y0, int X1, int Y1)>();
            for (int y = 0; y < rows.Length; y++)
                for (int x = 0; x < rows[y].Length; x++)
                    if (rows[y][x])
                    {
                        int from = x;
                        while (x + 1 < rows[y].Length && rows[y][x + 1])
                            x++;
                        boxes.Add(((from - left) * U, (up - y - 1) * U, (x + 1 - left) * U, (up - y) * U));
                    }
            loca.U32(glyf.Length);
            hmtx.U16((right - left + 1 + gap) * U).U16(0);
            wide = Math.Max(wide, right - left + 1 + gap);
            most = Math.Max(most, boxes.Count);
            glyf.U16(boxes.Count).U16(0).U16(boxes.Min(b => b.Y0)).U16(boxes.Max(b => b.X1)).U16(boxes.Max(b => b.Y1));
            for (int i = 0; i < boxes.Count; i++)
                glyf.U16(i * 4 + 3);
            glyf.U16(0);
            for (int i = 0; i < boxes.Count * 4; i++)
                glyf.U8(1);   // on the curve, both coordinates in full
            var corners = boxes.SelectMany(b => new (int X, int Y)[] { (b.X0, b.Y0), (b.X0, b.Y1), (b.X1, b.Y1), (b.X1, b.Y0) }).ToList();
            for (int i = 0; i < corners.Count; i++)
                glyf.U16(corners[i].X - (i > 0 ? corners[i - 1].X : 0));
            for (int i = 0; i < corners.Count; i++)
                glyf.U16(corners[i].Y - (i > 0 ? corners[i - 1].Y : 0));
            glyf.Even();
        }
        loca.U32(glyf.Length);
        int count = chars.Count + 2;

        // which picture each letter has: a range for each letter, the space and the one that never breaks
        var map = chars.Select((c, i) => (Code: (int)c, Glyph: i + 2)).Append((0x20, 1)).Append((0xa0, 1)).OrderBy(m => m.Item1).Append((0xffff, 0)).ToList();
        int half = 1, log = 0;
        while (half * 2 <= map.Count) (half, log) = (half * 2, log + 1);
        var cmap = new Data().U16(0).U16(1).U16(3).U16(1).U32(12)
            .U16(4).U16(16 + map.Count * 8).U16(0).U16(map.Count * 2).U16(half * 2).U16(log).U16((map.Count - half) * 2);
        foreach (var m in map) cmap.U16(m.Item1);
        cmap.U16(0);
        foreach (var m in map) cmap.U16(m.Item1);
        foreach (var m in map) cmap.U16(m.Item1 == 0xffff ? 1 : m.Item2 - m.Item1);
        foreach (var _ in map) cmap.U16(0);

        var names = new[] { (1, name), (2, "Regular"), (4, name), (6, name.Replace(" ", "")) };
        var words = new Data();
        var table = new Data().U16(0).U16(names.Length).U16(6 + names.Length * 12);
        foreach (var (id, text) in names)
        {
            table.U16(3).U16(1).U16(0x409).U16(id).U16(text.Length * 2).U16(words.Length);
            foreach (char c in text) words.U16(c);
        }
        table.Add(words);

        var head = new Data().U32(0x10000).U32(0x10000).U32(0).U32(0x5f0f3cf5).U16(3).U16(em * U).U32(0).U32(0).U32(0).U32(0)
            .U16(0).U16(-down * U).U16(wide * U).U16(up * U).U16(0).U16(8).U16(2).U16(1).U16(0);
        var hhea = new Data().U32(0x10000).U16(up * U).U16(-down * U).U16(0).U16(wide * U).U16(0).U16(0).U16(wide * U).U16(1).U16(0).U16(0)
            .U32(0).U32(0).U16(0).U16(count);
        var maxp = new Data().U32(0x10000).U16(count).U16(most * 4).U16(most).U16(0).U16(0).U16(1).U16(0).U16(0).U16(0).U16(0).U16(0).U16(0).U16(0).U16(0);
        var os2 = new Data().U16(4).U16(em / 2 * U).U16(400).U16(5).U16(0);
        for (int i = 0; i < 10; i++) os2.U16(U);   // (the small letters above and below, the line through)
        os2.U16(0);
        for (int i = 0; i < 10; i++) os2.U8(0);
        os2.U32(0).U32(0).U32(0).U32(0).U32(0x54464f52).U16(0x40).U16(map[0].Item1).U16(chars.Count == 0 ? 0xa0 : Math.Max((int)chars[^1], 0xa0))
            .U16(up * U).U16(-down * U).U16(0).U16(up * U).U16(down * U).U32(1).U32(0).U16(em / 2 * U).U16(up * U).U16(0).U16(32).U16(1);
        var post = new Data().U32(0x30000).U32(0).U16(-U).U16(U).U32(0).U32(0).U32(0).U32(0).U32(0);
        return Whole([("OS/2", os2), ("cmap", cmap), ("glyf", glyf), ("head", head), ("hhea", hhea), ("hmtx", hmtx), ("loca", loca), ("maxp", maxp), ("name", table), ("post", post)]);
    }

    private static byte[] Whole((string Tag, Data Table)[] tables)
    {
        var file = new Data().U32(0x10000).U16(tables.Length).U16(128).U16(3).U16(tables.Length * 16 - 128);
        int at = 12 + tables.Length * 16, head = 0;
        foreach (var (tag, t) in tables)
        {
            foreach (char c in tag) file.U8(c);
            file.U32((int)Sum(t.Bytes())).U32(at).U32(t.Length);
            if (tag == "head") head = at;
            at += t.Length + 3 & ~3;
        }
        foreach (var (_, t) in tables)
        {
            file.Add(t);
            file.Four();
        }
        byte[] all = file.Bytes();
        BinaryPrimitives.WriteUInt32BigEndian(all.AsSpan(head + 8), 0xb1b0afba - Sum(all));
        return all;
    }

    private static uint Sum(byte[] d)
    {
        uint sum = 0;
        for (int i = 0; i < d.Length; i++)
            sum += (uint)d[i] << 24 - i % 4 * 8;
        return sum;
    }

    // Numbers one after the other, the highest byte first.
    private sealed class Data
    {
        private readonly List<byte> _d = new();
        public int Length => _d.Count;
        public byte[] Bytes() => _d.ToArray();
        public Data U8(int v) { _d.Add((byte)v); return this; }
        public Data U16(int v) => U8(v >> 8).U8(v);
        public Data U32(int v) => U16(v >> 16).U16(v);
        public void Add(Data other) => _d.AddRange(other._d);
        public void Even() { if (Length % 2 != 0) U8(0); }
        public void Four() { while (Length % 4 != 0) U8(0); }
    }
}
