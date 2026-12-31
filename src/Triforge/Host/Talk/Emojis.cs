using System;
using System.Collections.Generic;

namespace Triforge.Host.Talk;

/// <summary>The little faces and signs the players send each other: 16 x 16 pixels each, drawn here (nothing of the game's, of a font's).</summary>
internal static class Emojis
{
    public const int Size = 16;

    /// <summary>In the order of the ring, eight by eight; what goes on the network is their number: new ones come after.</summary>
    public static readonly uint[][] All =
    {
        // the first ring
        Face("..k..k..", "........", "k......k", ".kwwwwk.", "..kkkk.."),
        Drawn(kHeart),
        Drawn(kThumb),
        Drawn(kHere),
        Drawn(kWonders),
        Face("..k..k..", "......b.", "..kkkk.b", ".k....k.", "........"),
        Upside(Drawn(kThumb)),
        Face("k......k", ".k....k.", "..k..k..", "..kkkk..", ".k....k."),
        // the second one
        Face(".k....k.", "k.k..k.k", "........", ".kkkkkk.", ".krrrrk.", "..kkkk.."),
        Face("..k.....", "..k..kkk", "........", "k.....k.", ".kkkkk.."),
        Drawn(kStar),
        Face("..k..k..", "..k..k..", "........", "...kk...", "..krrk..", "...kk..."),
        Drawn(kNote),
        Face("........", ".kk..kk.", "........", "...kk...", "........", "........"),
        Drawn(kSkull),
        Face("kkkkkkkk", "kwkkkwkk", ".kk..kk.", "........", ".k....k.", "..kkkk.."),
    };

    // A yellow face: its middle, 8 pixels wide, from its fourth row on.
    private static uint[] Face(params string[] middle)
    {
        var px = new uint[Size * Size];
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
            {
                double d = Math.Sqrt((x - 7.5) * (x - 7.5) + (y - 7.5) * (y - 7.5)), lit = Math.Sqrt((x - 5.5) * (x - 5.5) + (y - 4.5) * (y - 4.5));
                px[y * Size + x] = d > 7.9 ? 0 : Color(d > 6.8 ? 'k' : lit < 2.6 ? 'Y' : lit > 7.6 ? 'o' : 'y');
            }
        for (int y = 0; y < middle.Length; y++)
            for (int x = 0; x < 8; x++)
                if (middle[y][x] != '.')
                    px[(y + 5) * Size + x + 4] = Color(middle[y][x]);
        return px;
    }

    private static uint[] Drawn(string rows)
    {
        var px = new uint[Size * Size];
        string[] lines = rows.Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        for (int y = 0; y < Size; y++)
            for (int x = 0; x < Size; x++)
                px[y * Size + x] = Color(lines[y][x]);
        return px;
    }

    private static uint[] Upside(uint[] of)
    {
        var px = new uint[of.Length];
        for (int y = 0; y < Size; y++)
            Array.Copy(of, y * Size, px, (Size - 1 - y) * Size, Size);
        return px;
    }

    private static uint Color(char c) => c switch   // 0xAABBGGRR
    {
        'k' => 0xff1c2038, 'y' => 0xff38c8f8, 'Y' => 0xff98ecff, 'o' => 0xff2090e8, 'w' => 0xffffffff, 'g' => 0xffc0b8b0,
        'r' => 0xff3830e0, 'R' => 0xff9088ff, 'd' => 0xff2018a0, 'b' => 0xfff0a040, 'B' => 0xffffe0a8, _ => 0,
    };

    private const string kHeart = @"
        ................
        ..kkkk....kkkk..
        .krrrrk..krrrrk.
        krRRrrrkkrrrrrrk
        krRrrrrrrrrrrrrk
        krRrrrrrrrrrrrdk
        krrrrrrrrrrrrrdk
        krrrrrrrrrrrrrdk
        .krrrrrrrrrrrdk.
        ..krrrrrrrrrdk..
        ...krrrrrrrdk...
        ....krrrrrdk....
        .....krrrdk.....
        ......krdk......
        .......kk.......
        ................";

    private const string kThumb = @"
        ................
        ........kk......
        .......kYyk.....
        .......kYyk.....
        ......kYyyk.....
        ......kYyyk.....
        .....kYyyk......
        .kkkkYyyykkkkk..
        kbbkYyyyyyyyyok.
        kbbkyyyyyyykkk..
        kbbkyyyyyyyyyok.
        kbbkyyyyyyykkk..
        kbbkyyyyyyyyok..
        kbbkoyyyyyykk...
        .kkkkoooooook...
        .....kkkkkkk....";

    // an arrow that points down, at the one who says it: here
    private const string kHere = @"
        ................
        .....kkkkkk.....
        .....kBbbbk.....
        .....kBbbbk.....
        .....kBbbbk.....
        .....kBbbbk.....
        .....kBbbbk.....
        .kkkkkBbbbkkkkk.
        .kBbbbbbbbbbbbk.
        ..kBbbbbbbbbbk..
        ...kBbbbbbbbk...
        ....kBbbbbbk....
        .....kBbbbk.....
        ......kBbk......
        .......kk.......
        ................";

    private const string kWonders = @"
        .....kkkkkk.....
        ...kkwwwwwwkk...
        ..kwwwkkkkwwwk..
        ..kwwk....kwwk..
        ..kwwk....kwwk..
        ...kk....kwwwk..
        ........kwwwk...
        .......kwwwk....
        ......kwwwk.....
        ......kwwk......
        ......kwwk......
        .......kk.......
        ......kwwk......
        ......kwwk......
        .......kk.......
        ................";

    private const string kStar = @"
        .......kk.......
        ......kYyk......
        ......kYyk......
        .....kYyyyk.....
        .....kYyyyk.....
        kkkkkYyyyyykkkkk
        kYYYYyyyyyyyyyok
        .kYyyyyyyyyyyok.
        ..kYyyyyyyyyok..
        ...kYyyyyyyok...
        ...kYyyyyyyok...
        ..kYyyyyyyyyok..
        ..kYyyyookyyok..
        ..kyyookkkooyk..
        ..kookk..kkook..
        ...kk......kk...";

    private const string kNote = @"
        ................
        .....kkkkkkkkkk.
        .....kBbbbbbbbk.
        .....kBbbbbbbbk.
        .....kbkkkkkkbk.
        .....kbk....kbk.
        .....kbk....kbk.
        .....kbk....kbk.
        .....kbk....kbk.
        ..kkkkbk.kkkkbk.
        .kBbbbbkkBbbbbk.
        kBbbbbbkBbbbbbk.
        kbbbbbbkbbbbbbk.
        kbbbbbk.kbbbbk..
        .kkkkk...kkkk...
        ................";

    private const string kSkull = @"
        ....kkkkkkkk....
        ..kkwwwwwwwwkk..
        .kwwwwwwwwwwwwk.
        .kwwwwwwwwwwwgk.
        kwwwwwwwwwwwwwgk
        kwwkkkwwwwkkkwgk
        kwkkkkkwwkkkkkgk
        kwkkkkkwwkkkkkgk
        kwwkkkwkkwkkkwgk
        .kwwwwwkkwwwwgk.
        ..kkwwwwwwwgkk..
        ...kwkwkkwkwk...
        ...kwkwkkwkwk...
        ...kwwwwwwwgk...
        ....kkkkkkkk....
        ................";
}
