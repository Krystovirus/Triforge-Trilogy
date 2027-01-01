using System;
using System.IO;
using System.IO.Compression;
using System.Runtime.InteropServices;
using Triforge.Diagnostics;
using Triforge.Presentation.Hd;
using Triforge.ZeldaGame;

namespace Triforge.Host;

/// <summary>
/// --TF_TITLESCENE=&lt;file&gt;, with <see cref="TitleClip"/>: what the launcher's home page draws its moving scene from (its ui/scene.js), made on the
/// player's own computer from their own ROM. The title's picture of the lake and the castle, without its letters, is read from the picture unit;
/// the castle, which ends at the console's edge, is gone on with to the right, for a wide window. Kept packed: the lake, 544 x 224, then the noise
/// the clouds and the water are made of, 258 x 258, 4 bytes a dot. A file with nothing in it: this game's title is not the usual one.
/// </summary>
internal static class TitleView
{
    private const int kOld = 256, kWide = 544, kHigh = 224, kFirstLine = 1, kLake = 1;

    public static void Write()
    {
        if (LaunchArgs.Get("TF_TITLESCENE") is not { Length: > 0 } file)
            return;
        file = Path.GetFullPath(file);
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(file));
            using (var stream = new FileStream(file + ".tmp", FileMode.Create))
                if (IsUsual(Read()) is { } lake)
                {
                    using var packed = new GZipStream(stream, CompressionLevel.Optimal);
                    packed.Write(MemoryMarshal.AsBytes<uint>(TitleCastle.Widen(lake, kHigh)));
                    packed.Write(MemoryMarshal.AsBytes<uint>(EnhNoise.Build()));
                }
            File.Move(file + ".tmp", file, overwrite: true);
            GameLog.Log($"title scene written: {file}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { GameLog.Log("title scene: " + ex.Message); }
    }

    // The second background by itself, in the colors the title has once it is lit: 0xAABBGGRR, 0 where it has none.
    private static uint[] Read()
    {
        var ppu = ZeldaRtl.Env.ppu;
        var bg = ppu.bgLayer[kLake];
        var into = new uint[kOld * kHigh];
        for (int i = 0; i < into.Length; i++)
        {
            int x = i % kOld + bg.hScroll, y = i / kOld + kFirstLine + bg.vScroll, column = x >> 3 & 63, row = y >> 3 & 63;
            int at = bg.tilemapAdr + (row & 31) * 32 + (column & 31) + (bg.tilemapWider && column > 31 ? 0x400 : 0) + (bg.tilemapHigher && row > 31 ? bg.tilemapWider ? 0x800 : 0x400 : 0);
            int entry = ppu.vram[at & 0x7FFF], line = (entry & 0x8000) != 0 ? 7 - (y & 7) : y & 7, bit = (entry & 0x4000) != 0 ? x & 7 : 7 - (x & 7);
            int from = bg.tileAdr + (entry & 0x3FF) * 16 + line, low = ppu.vram[from & 0x7FFF] >> bit, high = ppu.vram[from + 8 & 0x7FFF] >> bit;
            int color = low & 1 | (low >> 8 & 1) << 1 | (high & 1) << 2 | (high >> 8 & 1) << 3;
            if (color != 0)
                into[i] = Rgba(Ram.Get_aux_palette_buffer((entry >> 10 & 7) * 16 + color));
        }
        return into;
    }

    private static uint Rgba(int c)
    {
        static uint wide(int v) => (uint)((v & 31) << 3 | (v & 31) >> 2);
        return 0xFF000000 | wide(c >> 10) << 16 | wide(c >> 5) << 8 | wide(c);
    }

    // The picture, when it is the one the scene is made for: warm stone from light to dark where the castle is, a cool sky and lake, green
    // woods along the shore. Null: another title (a hack's own).
    private static uint[] IsUsual(uint[] lake)
    {
        var (light, plain, shade, dark, sky, water) = TitleCastle.ColorsOf(lake);
        bool isStone(uint c) => Red(c) > Blue(c) * 1.12;
        int woods = 0;
        for (int x = 0; x < 200; x++)
            for (int y = 107; y < 119; y++)
                if (Green(lake[y * kOld + x]) > Blue(lake[y * kOld + x]) * 1.25)
                    woods++;
        return isStone(light) && isStone(plain) && isStone(shade) && !isStone(sky) && !isStone(water) && Red(light) > Red(plain) && Red(plain) > Red(shade)
            && Red(shade) > Red(dark) && woods > 600 ? lake : null;
    }

    private static int Red(uint c) => (int)(c & 255);
    private static int Green(uint c) => (int)(c >> 8 & 255);
    private static int Blue(uint c) => (int)(c >> 16 & 255);
}
