using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

// Coordinates use the room's 8px grid. A shutter is addressed by wall and
// position, never by the transient slot assigned during room loading.
/// <summary>A door of a room that opens once enough of its switches are down (<see cref="EventBook.DoorGroups"/>).</summary>
public sealed class DoorGroup
{
    /// <summary>The room.</summary>
    public int Room { get; set; }
    /// <summary>What the editor calls it.</summary>
    public string Name { get; set; }
    /// <summary>The wall: 0 up, 1 down, 2 left, 3 right.</summary>
    public int Side { get; set; }
    /// <summary>Its place on that wall (0 to 11).</summary>
    public int Position { get; set; }
    /// <summary>How many of the switches must be down.</summary>
    public int Required { get; set; }
    // A stable identity survives renaming. Empty means momentary.
    /// <summary>The door stays open for good under this identity; empty: as long as the switches are down.</summary>
    public Guid CompletionId { get; set; }
    /// <summary>What the game file remembers it by.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public string PuzzleId => CompletionId == Guid.Empty ? $"gd:{Room}:{Side}:{Position}" : CompletionId.ToString("N");
    /// <summary>The switches need something left on them.</summary>
    public bool WeightedPlates { get; set; }
    /// <summary>Another kind of door than a shutter (its type in the room); 0: a shutter.</summary>
    public int KeyType { get; set; }
    /// <summary>Its switches: cells of the room, a bit more for the floor and the kind.</summary>
    public int[] Inputs { get; set; }
    // Bits 0..11 = cell, 12 = lower floor, 13 = pressure switch, 14 = pushed block.
    /// <summary>Everything in it can be used.</summary>
    [System.Text.Json.Serialization.JsonIgnore]
    public bool Valid => KeyType is 0 or 0x1c or 0x1e && Room >= 0 && Side is >= 0 and < 4 && Position is >= 0 and < 12 &&
        Inputs is { Length: > 0 and <= 512 } && Required > 0 && Required <= Inputs.Length &&
        Inputs.All(i => i >= 0 && i < 24576 && (i & 63) < 63 && (i & 4095) < 4032) && Inputs.Distinct().Count() == Inputs.Length;
}
