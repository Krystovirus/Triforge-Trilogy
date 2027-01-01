using System;
using System.Linq;
using System.Text.Json;
using Triforge.Modding;

namespace Triforge.Api;

/// <summary>A self-contained snapshot of a named native ground stamp. Transparent cells are -1.
/// Commands keep the snapshot, so renaming an editor object or painting its source can't alter the event.</summary>
public sealed record EventTileStamp(string Name, int Look, int[][] Tiles)
{
    /// <summary>The most tiles on a side.</summary>
    public const int MaxSide = 16;
    /// <summary>Its tiles from left to right.</summary>
    public int Width => Tiles?[0]?.Length ?? 0;
    /// <summary>Its tiles from top to bottom.</summary>
    public int Height => Tiles?.Length ?? 0;
    /// <summary>Whether it can be put down: its rows of the same length, its tiles below <paramref name="maxTile"/>.</summary>
    public bool Valid(int maxTile) => Tiles is { Length: > 0 and <= MaxSide } && Tiles[0] is { Length: > 0 and <= MaxSide }
        && Tiles.All(row => row != null && row.Length == Width && row.All(t => t >= -1 && t < maxTile))
        && Tiles.SelectMany(r => r).Any(t => t >= 0) && Look >= 0;
    /// <summary>As the event's command keeps it.</summary>
    public string Encode() => JsonSerializer.Serialize(this);
    /// <summary>What a command keeps, read again; null when it is not one.</summary>
    public static EventTileStamp Decode(string text)
    {
        if (string.IsNullOrEmpty(text) || text.Length > 32000) return null;
        try { var stamp = JsonSerializer.Deserialize<EventTileStamp>(text); return stamp?.Valid(0x10000) == true ? stamp : null; }
        catch (JsonException) { return null; }
    }
}
