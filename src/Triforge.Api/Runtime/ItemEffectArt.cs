using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>Original four-frame pixel effects. Colors are packed RGBA, as used by ModImage.</summary>
internal static class ItemEffectArt
{
    internal sealed record Motif(string Id, string Name, uint Ink, uint Body, uint Spark, string Mask);
    private static uint Rgba(int rgb) => 0xff000000u | (uint)(rgb >> 16) | ((uint)rgb & 0x00ff00u) | ((uint)rgb & 0xffu) << 16;
    private static Motif Art(string id, int ink, int body, int spark, string mask) =>
        new(id, char.ToUpperInvariant(id[0]) + id[1..], Rgba(ink), Rgba(body), Rgba(spark), mask.Replace("/", ""));

    public static readonly Motif[] All =
    {
        Art("fire",     0xac382c, 0xff833b, 0xffed94, "....1.../...12.../...21.1./.1.22.2./.122322./.123321./..23321./...111.."),
        Art("water",    0x215a95, 0x45b9ed, 0xb8f6ff, "....1.../...12.../...221../..22321./.123222./.132222./..22221./...111.."),
        Art("ice",      0x457eb6, 0x8ce3f2, 0xf0ffff, ".....11./....321./...3221./..33221./.13322../..1222../...12.../...1...."),
        Art("earth",    0x613f34, 0xb37a45, 0xe6bf71, "......../....11../...1221./..122321/.1232221/12221221/.111221./...11..."),
        Art("stone",    0x42465e, 0x8594a5, 0xd7e4df, "......../..1111../.133221./13222221/12221221/.2211121/.112221./..1111.."),
        Art("lightning",0x8454b5, 0xffd94e, 0xfffdbe, "....123./...123../..123.../.123321./...232../..231.../.21...../1......."),
        Art("poison",   0x643079, 0xb958d4, 0xe3ffa2, "...11.../..1321../...21.../.....11./..11.32./.132121./.12221../..111..."),
        Art("grass",    0x2b6d48, 0x71c64d, 0xd8ef88, "......13/.1...132/.12.132./..2132../..232..1/..221.21/..12121./...11..."),
        Art("gold",     0x945521, 0xe6a837, 0xffed87, "......../...11.../..1321../.132221./.232211./..2211../...11.../........"),
        Art("light",    0xc18e51, 0xffeaa4, 0xffffed, "...1..1./...2..../..232.../1233321./..232.../...2..../.1.1..../........"),
        Art("darkness", 0x332349, 0x8957ac, 0xd5a0e4, "....111./..132.../.132..../.32...../.32...../.232..1./..23221./...111.."),
        Art("sand",     0x916745, 0xdcb471, 0xffe3aa, "......../..3...2./.....1../.2..32../..12321./.122122./..21.1../........"),
        Art("wind",     0x368687, 0x89ded2, 0xe9fff0, "......../...1221./..23..2./.23.212./.2..12../..221.../....2231/........"),
        Art("flowers",  0xa63f72, 0xf48cb7, 0xffda71, "......../..22.22./..32132./.2213121/.232332./..21221./...21.../........"),
        Art("mushroom", 0x634476, 0xc27ba5, 0xf3e5ab, "......../...11.../..23221./.2323221/12222221/...331../...321../..111..."),
        Art("smoke",    0x59516d, 0x9b8da6, 0xd9d3df, "....11../...1321./..12221./.13221../.222..../..221.../....21../.....1.."),
        Art("magic",    0x554588, 0x9c82dc, 0xe3dcff, "...1..../...2..../..232.../.232321./..232.../...2..../...1..../........"),
    };

    public static Motif Find(string id) => All.FirstOrDefault(m => string.Equals(m.Id, id, StringComparison.OrdinalIgnoreCase)) ?? All[0];
    internal static Motif Colors(ItemEffect effect)
    {
        var motif = Find(effect.Element);
        if (!effect.UseSpriteColors || effect.Picture != CastPicture.Custom || !TryStrip(effect.SpriteStrip, out var pixels)) return motif;
        return Palette(pixels) is { } palette ? motif with { Ink = palette.Ink, Body = palette.Body, Spark = palette.Spark } : motif;
    }

    internal static (uint Ink, uint Body, uint Spark)? Palette(uint[] pixels)
    {
        static int Light(uint c) => 299 * (int)(c & 255) + 587 * (int)(c >> 8 & 255) + 114 * (int)(c >> 16 & 255);
        var colors = pixels.Where(c => c >> 24 >= 128).Select(c => c | 0xff000000u).GroupBy(c => c)
            .OrderBy(g => Light(g.Key)).ThenBy(g => g.Key).ToArray();
        if (colors.Length == 0) return null;
        // Reserve the lightest color for the glint and favor a frequent midtone for the body of the trail.
        var body = colors.Length < 3 ? colors[0] : colors.Skip(1).Take(colors.Length - 2).MaxBy(g => g.Count());
        return (colors[0].Key, body.Key, colors[^1].Key);
    }
    // The element shapes the moving beam core and the wake as well as the tip.
    internal static double Drift(string id, int step, int age)
    {
        double t = age / 7.0 - step * 0.65;
        return id switch
        {
            "fire" => Math.Sin(t * 2.8) * Math.Abs(Math.Cos(t)),
            "water" => Math.Sin(t),
            "ice" => ((step + age / 9) % 3 - 1) * 0.65,
            "earth" => Math.Abs(Math.Sin(t * 0.8)) * 1.25,
            "stone" => (step % 3 - 1) * 0.7,
            "lightning" => ((step + age / 3) % 2 == 0 ? 1 : -1) * (0.6 + step % 3 * 0.25),
            "poison" => -Math.Abs(Math.Sin(1.3 * t)),
            "grass" => Math.Sin(1.7 * t) * (step % 2 == 0 ? 0.45 : 1),
            "gold" => Math.Cos(step * 2.4 + age / 12.0) * 0.65,
            "light" => Math.Sin(step * Math.PI / 2) * 0.35,
            "darkness" => Math.Sin(t * 0.55) * Math.Cos(step * 1.7),
            "sand" => Math.Sin(step * 3.7 + age / 4.0) * 0.75,
            "wind" => Math.Sin(t * 1.4) * 1.3,
            "flowers" => Math.Sin(t) * Math.Cos(t * 2),
            "mushroom" => Math.Sin(t * 0.7) * (0.6 + step % 3 * 0.35),
            "smoke" => Math.Sin(t * 0.6) + Math.Cos(t * 0.9) * 0.35,
            _ => Math.Sin(t * 1.5),
        };
    }

    internal const int Size = 16;
    public static uint[] Frame(Motif motif, CastPicture style, int frame)
    {
        var result = new uint[Size * Size];
        int phase = frame & 3;
        if (style == CastPicture.Bullet)
        {
            for (int y = 3; y < 13; y++)
                for (int x = 3; x < 13; x++)
                {
                    int d = (2 * x - 15) * (2 * x - 15) + (2 * y - 15) * (2 * y - 15);
                    if (d < 94) result[y * Size + x] = d > 59 ? motif.Ink : x + y < 13 + phase % 2 ? motif.Spark : motif.Body;
                }
            return result;
        }
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
            {
                char kind = motif.Mask[y * 8 + x];
                if (kind == '.') continue;
                uint color = kind == '1' ? motif.Ink : kind == '3' ? motif.Spark : motif.Body;
                int dx = 2 * x, dy = 2 * y;
                if (y < 4 && phase % 2 != 0) dx = Math.Clamp(dx + (phase == 1 ? 1 : -1), 0, 14);
                if (kind == '2' && (3 * x + y + phase) % 11 == 0) color = motif.Spark;
                result[dy * Size + dx] = result[dy * Size + dx + 1] = result[(dy + 1) * Size + dx] = result[(dy + 1) * Size + dx + 1] = color;
            }
        return result;
    }

    public static bool TryStrip(string saved, out uint[] pixels)
    {
        pixels = null;
        const int bytesPerFrame = Size * Size * 4;
        if (string.IsNullOrEmpty(saved) || saved.Length > (8 * bytesPerFrame + 2) / 3 * 4) return false;
        byte[] bytes;
        try { bytes = Convert.FromBase64String(saved); } catch (FormatException) { return false; }
        if (bytes.Length == 0 || bytes.Length % bytesPerFrame != 0 || bytes.Length > 8 * bytesPerFrame) return false;
        pixels = new uint[bytes.Length / 4];
        for (int i = 0; i < pixels.Length; i++) pixels[i] = System.Buffers.Binary.BinaryPrimitives.ReadUInt32LittleEndian(bytes.AsSpan(i * 4));
        return true;
    }

    public static string PackStrip(uint[] pixels)
    {
        var bytes = new byte[pixels.Length * 4];
        for (int i = 0; i < pixels.Length; i++) System.Buffers.Binary.BinaryPrimitives.WriteUInt32LittleEndian(bytes.AsSpan(i * 4), pixels[i]);
        return Convert.ToBase64String(bytes);
    }

    public static uint[] InventoryFrame(ItemEffect effect)
    {
        if (effect.Picture != CastPicture.Custom || !TryStrip(effect.SpriteStrip, out var strip))
            return Frame(Find(effect.Element), effect.Picture, 0);
        var result = new uint[Size * Size];
        int width = strip.Length / Size;
        for (int row = 0; row < Size; row++) Array.Copy(strip, row * width, result, row * Size, Size);
        return result;
    }

    public static (uint[] Pixels, int Frames) Strip(ItemEffect effect)
    {
        if (effect.Picture == CastPicture.Custom && TryStrip(effect.SpriteStrip, out var custom)) return (custom, custom.Length / (Size * Size));
        var strip = new uint[Size * Size * 4];
        for (int f = 0; f < 4; f++)
        {
            var frame = Frame(Find(effect.Element), effect.Picture, f);
            for (int y = 0; y < Size; y++) Array.Copy(frame, y * Size, strip, y * Size * 4 + f * Size, Size);
        }
        return (strip, 4);
    }
}
