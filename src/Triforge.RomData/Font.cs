using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.RomData;

/// <summary>
/// The dialogue's font of a ROM (sprite_sheets.py: decode_font, then encode_font_from_png): its letters drawn into a
/// picture with each letter's width marked above it, then read back from that picture as the game's 2-bit tiles and
/// the widths. The picture stays in memory (the tool's font*.png).
/// </summary>
internal static class Font
{
    /// <summary>kFontTypes: the letters' address, their count, the widths' address and count.</summary>
    private static readonly Dictionary<string, (int Addr, int Count, int WidthAddr, int WidthCount)> kFontTypes = new()
    {
        ["us"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pw"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pr"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["de"] = (0xCC6E8, 256, 0x8CDECF, 112),
        ["fr"] = (0xCC6E8, 256, 0x8CDEAF, 112),
        ["fr-c"] = (0xCD078, 256, 0x8CE83F, 112),
        ["en"] = (0x8E8000, 256, 0x8ECAFF, 102),
        ["es"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pl"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["pt"] = (0x8e8000, 256, 0x8ECADF, 121),
        ["redux"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["nl"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["sv"] = (0x8e8000, 256, 0x8ECADF, 99),
        ["ru"] = (0x8e8000, 256, 0x8ECADF, 99),
    };

    private const int W = 128 + 15;

    // The Portuguese translation's letters: the tiles of each one's two halves, its width.
    private const int kPortugueseLetters = 0x8EFC09, kPortugueseCount = 121;

    // The first of a letter's two tiles in the game's font (the second 16 further).
    private static int TileOf(int letter) => (letter & 0xf) | (letter << 1) & 0xe0;

    /// <summary>
    /// A file screen's stripes (VRAM uploads) with the tiles of the font as <see cref="Decode"/> puts it in order: the Portuguese
    /// translation keeps its letters' halves anywhere in its own.
    /// </summary>
    public static byte[] InOrder(Rom rom, byte[] stripes)
    {
        if (rom.Version?.Text?.ReadAs != "pt")
            return stripes;
        int[] placeOf = PortugueseOrder(rom).PlaceOf;
        byte[] d = (byte[])stripes.Clone();
        foreach (int at in TextTiles(d))
            d[at] = (byte)placeOf[d[at]];
        return d;
    }

    /// <summary>The files' numbers in the window of the file to copy to (the code's own: 1, 2, 3, then their lower halves), put in order;
    /// null: where the code has them.</summary>
    public static byte[] FileNumbers(Rom rom) => rom.Version?.Text?.ReadAs != "pt" ? null
        : new[] { 0xe7, 0xe8, 0xe9, 0xf7, 0xf8, 0xf9 }.Select(t => PortugueseOrder(rom).PlaceOf[t]).SelectMany(t => new byte[] { (byte)t, 0x18 }).ToArray();

    // Where the stripes to the text's layer have a tile of the font.
    private static IEnumerable<int> TextTiles(byte[] d)
    {
        for (int p = 0; p + 4 <= d.Length && (d[p] & 0x80) == 0;)
        {
            bool text = d[p] is >= 0x60 and < 0x68;
            int length = (d[p + 2] & 0x40) != 0 ? 2 : ((d[p + 2] << 8 | d[p + 3]) & 0x3fff) + 1;
            p += 4;
            for (int k = 0; text && k + 1 < length && p + k + 1 < d.Length; k += 2)
                if ((d[p + k + 1] & 3) == 0)
                    yield return p + k;
            p += length;
        }
    }

    // The Portuguese translation's font put in the game's order: which of its tiles is at each place, and the place that has the picture
    // of each of its tiles. The file screens have a few letters of their own: in the places after the last letter.
    private static (int[] TileAt, int[] PlaceOf) PortugueseOrder(Rom rom)
    {
        byte[] w = rom.GetBytes(kPortugueseLetters, kPortugueseCount * 3);
        var its = kFontTypes["pt"];
        byte[] font = rom.GetBytes(rom.Version?.Text is { Letters: not 0 and var at } ? at : its.Addr, its.Count * 16);
        int[] tileAt = Enumerable.Range(0, its.Count).ToArray(), placeOf = Enumerable.Range(0, its.Count).ToArray();
        for (int i = 0; i < kPortugueseCount; i++)
            (tileAt[TileOf(i)], tileAt[TileOf(i) | 0x10]) = (w[i * 3], w[i * 3 + 1]);
        bool Same(int a, int b) => font.AsSpan(a * 16, 16).SequenceEqual(font.AsSpan(b * 16, 16));
        var free = new Queue<int>(Enumerable.Range(kPortugueseCount, 128 - kPortugueseCount).SelectMany(i => new[] { TileOf(i), TileOf(i) | 0x10 }));
        foreach (int tile in FileScreens(rom).SelectMany(d => TextTiles(d).Select(t => (int)d[t])).Distinct().Order())
        {
            int place = Same(tileAt[tile], tile) ? tile : Array.FindIndex(tileAt, t => Same(t, tile));
            if (place < 0 && free.TryDequeue(out place))
                tileAt[place] = tile;
            if (place >= 0)
                placeOf[tile] = place;
        }
        return (tileAt, placeOf);
    }

    private static List<byte[]> FileScreens(Rom rom)
    {
        var L = rom.Version.Layout;
        var part = rom.Reading;
        rom.Reading = GameParts.Screens;
        var all = L.BgTilemaps(rom).Select(at => GameDataBuilder.ReadStripes(rom, at))
            .Concat((L.CodeTables ?? []).Where(t => RomLayout.IsFileScreen(t.Name)).Select(t => rom.GetBytes(t.Addr, t.Count))).ToList();
        rom.Reading = part;
        return all;
    }

    /// <summary>The font's picture (decode_font), as indices.</summary>
    public static byte[] Decode(Rom rom, string lang)
    {
        var ft = kFontTypes[lang];
        if (rom.Version?.Text is { Letters: not 0 } its)
            ft = (its.Letters, ft.Count, its.Widths, ft.WidthCount);
        byte[] widths;
        var remapper = new Dictionary<int, int>();
        if (lang == "pt")
        {
            widths = Enumerable.Range(0, kPortugueseCount).Select(i => (byte)rom.GetByte(kPortugueseLetters + i * 3 + 2)).ToArray();
            // get_pt_remapper
            int[] tileAt = PortugueseOrder(rom).TileAt;
            for (int i = 0; i < tileAt.Length; i++)
                remapper[i] = tileAt[i];
        }
        else
            widths = rom.GetBytes(ft.WidthAddr, ft.WidthCount);
        int hi = ft.Count / 32;
        int h = hi * 17;
        byte[] data = rom.GetBytes(ft.Addr, ft.Count * 16);
        var dst = new byte[W * h];
        for (int i = 0; i < ft.Count; i++)
        {
            int x = i % 16, y = i / 16;
            const int palBase = 6 * 16;
            int baseOffs = x * 9 + (y * 8 + (y >> 1)) * W;
            int offs = (remapper.TryGetValue(i, out int r) ? r : i) * 16;
            int toffs = baseOffs + W;
            for (int yy = 0; yy < 8; yy++)
            {
                int d0 = data[offs + yy * 2], d1 = data[offs + yy * 2 + 1];
                for (int xx = 0; xx < 8; xx++)
                {
                    int t = ((d0 >> xx) & 1) * 1 + ((d1 >> xx) & 1) * 2;
                    dst[toffs + yy * W + (7 - xx)] = (byte)(t + palBase);
                }
            }
            if ((y & 1) == 0)
            {
                int j = (y >> 1) * 16 + x;
                if (j < widths.Length)
                {
                    int at = baseOffs + widths[j] - 1;
                    dst[at < 0 ? at + dst.Length : at] = 255;   // (Python's negative index)
                }
            }
        }
        return dst;
    }

    /// <summary>The font read back from its picture (encode_font_from_png): the 2-bit tiles and the widths.</summary>
    public static (byte[] Data, byte[] Widths) Encode(byte[] fontData, string lang)
    {
        var dst = new byte[256 * 16];
        var widths = new List<byte>();
        for (int i = 0; i < 256; i++)
        {
            int x = i % 16, y = i / 16;
            int baseOffs = x * 9 + (y * 8 + (y >> 1)) * W;
            if ((y & 1) == 0)
            {
                int k = 0;
                for (; k < 8; k++)
                    if (fontData[baseOffs + k] == 255)
                        break;
                widths.Add((byte)(k == 8 ? 8 : k + 1));
            }
            int offs = baseOffs + W, toffs = i * 16;
            for (int yy = 0; yy < 8; yy++)
            {
                int d0 = 0, d1 = 0;
                for (int xx = 0; xx < 8; xx++)
                {
                    int pixel = fontData[offs + yy * W + 7 - xx];
                    d0 |= (pixel & 1) << xx;
                    d1 |= ((pixel >> 1) & 1) << xx;
                }
                dst[toffs + yy * 2 + 0] = (byte)d0;
                dst[toffs + yy * 2 + 1] = (byte)d1;
            }
        }
        int charsPerLang = kFontTypes[lang].WidthCount;
        return (dst, widths.GetRange(0, System.Math.Min(charsPerLang, widths.Count)).ToArray());
    }
}
