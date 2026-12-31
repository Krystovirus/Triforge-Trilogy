using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>Per-item color substitutions, in the game's 15-bit palette. The alpha of each pixel stays intact.</summary>
internal sealed class ItemPalette
{
    public Dictionary<int, int> Colors { get; set; } = new();

    public ItemPalette Copy() => new() { Colors = Colors?.Where(p => p.Key is >= 0 and <= 32767 && p.Value is >= 0 and <= 32767 && p.Key != p.Value)
        .ToDictionary(p => p.Key, p => p.Value) ?? new() };

    internal static int Word(uint c) => (int)((c & 255) >> 3 | ((c >> 8 & 255) >> 3) << 5 | ((c >> 16 & 255) >> 3) << 10);
    internal static uint Rgba(int word) => Triforge.Api.Colors.FromSnes(word);

    internal uint Map(uint color) => color >> 24 != 0 && Colors != null && Colors.TryGetValue(Word(color), out int to)
        ? (color & 0xff000000) | (Rgba(to) & 0xffffff) : color;

    internal ModImage Apply(ModImage picture) => Colors?.Count > 0 ? picture.Recolor(Map) : picture;
}
