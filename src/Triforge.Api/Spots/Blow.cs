using System;
using System.Collections.Generic;

namespace Triforge.Api;

/// <summary>What strikes (<see cref="Blow.Kind"/>); several together say what something answers to (<see cref="SpotKind.HitBy"/>).</summary>
[Flags]
public enum BlowKind
{
    /// <summary>Nothing.</summary>
    None = 0,
    /// <summary>A cut of Link's sword, or the sword held out before him.</summary>
    Sword = 1 << 0,
    /// <summary>The sword's spin.</summary>
    Spin = 1 << 1,
    /// <summary>Link runs into it with the Pegasus Boots.</summary>
    Dash = 1 << 2,
    /// <summary>The sword's beam.</summary>
    SwordBeam = 1 << 3,
    /// <summary>The hammer.</summary>
    Hammer = 1 << 4,
    /// <summary>An arrow.</summary>
    Arrow = 1 << 5,
    /// <summary>A silver arrow.</summary>
    SilverArrow = 1 << 6,
    /// <summary>The boomerang.</summary>
    Boomerang = 1 << 7,
    /// <summary>The hookshot.</summary>
    Hookshot = 1 << 8,
    /// <summary>A bomb as it goes off.</summary>
    Bomb = 1 << 9,
    /// <summary>The Fire Rod's shot.</summary>
    FireRod = 1 << 10,
    /// <summary>The Ice Rod's shot.</summary>
    IceRod = 1 << 11,
    /// <summary>The lamp's flame.</summary>
    Lamp = 1 << 12,
    /// <summary>The Magic Powder.</summary>
    Powder = 1 << 13,
    /// <summary>The Bombos Medallion, as its spell is over.</summary>
    Bombos = 1 << 14,
    /// <summary>The Ether Medallion.</summary>
    Ether = 1 << 15,
    /// <summary>The Quake Medallion.</summary>
    Quake = 1 << 16,
    /// <summary>The shots a block of Somaria bursts into.</summary>
    Somaria = 1 << 17,
    /// <summary>The light round Link of the Cane of Byrna.</summary>
    Byrna = 1 << 18,
    /// <summary>A pot, a bush or a rock Link threw.</summary>
    Thrown = 1 << 19,
    /// <summary>The shovel.</summary>
    Shovel = 1 << 20,
    /// <summary>A <see cref="Triforge.Api.Tool"/> a mod uses (<see cref="Blow.Tool"/>).</summary>
    Tool = 1 << 21,
    /// <summary>A mod's own weapon in Link's hand (<see cref="Blow.Weapon"/>).</summary>
    OwnWeapon = 1 << 22,
    /// <summary>A companion's attack (<see cref="Blow.By"/>).</summary>
    Companion = 1 << 23,

    /// <summary>Everything a sword does.</summary>
    AnySword = Sword | Spin | Dash | SwordBeam,
    /// <summary>Both kinds of arrow.</summary>
    AnyArrow = Arrow | SilverArrow,
    /// <summary>What burns.</summary>
    AnyFire = FireRod | Lamp | Bombos,
    /// <summary>What freezes.</summary>
    AnyIce = IceRod | Ether,
    /// <summary>What flies there.</summary>
    AnyShot = SwordBeam | AnyArrow | Boomerang | Hookshot | FireRod | IceRod | Somaria | Thrown,
    /// <summary>All of them.</summary>
    Any = (1 << 24) - 1,
}

/// <summary>
/// One blow, from its start to its end: a swing of the sword, an arrow in flight, a bomb going off, a mod's tool used once. The same object as long as it lasts, so what
/// it struck is struck once. All there are now: <c>Game.World.Blows</c>; what each strikes: <see cref="EventHub.WorldEvents.Struck"/>.
/// </summary>
public sealed class Blow
{
    internal readonly HashSet<long> Met = new();
    internal bool Seen;
    internal Func<Box, bool> Exactly;

    internal Blow(BlowKind kind, IPlaced by) => (Kind, By) = (kind, by);

    /// <summary>What strikes. The kinds of a tool of the game's used by a mod count too: <see cref="BlowKind.Tool"/> with <see cref="BlowKind.Hammer"/>.</summary>
    public BlowKind Kind { get; internal set; }
    /// <summary>Where it strikes in this frame (world pixels).</summary>
    public Box Area { get; internal set; }
    /// <summary>On which floor of the room.</summary>
    public int Floor { get; internal set; }
    /// <summary>Who strikes: Link, a companion, a sprite...; null: nobody known.</summary>
    public IPlaced By { get; }
    /// <summary>The tool a mod used; null: none.</summary>
    public Tool Tool { get; internal init; }
    /// <summary>The mod's weapon in Link's hand; null: none.</summary>
    public ModWeapon Weapon { get; internal init; }
    /// <summary>How long it has lasted, frames.</summary>
    public int Frames { get; internal set; }

    /// <summary>Is it of one of these kinds?</summary>
    public bool Is(BlowKind kinds) => (Kind & kinds) != 0;

    /// <summary>Does it strike there in this frame?</summary>
    public bool Touches(Box box) => Area.Overlaps(box) && Exactly?.Invoke(box) != false;

    /// <summary>What strikes, in words, for a log.</summary>
    public override string ToString() => $"{Kind} at {Area.X},{Area.Y}";
}

/// <summary>A blow struck something (<see cref="EventHub.WorldEvents.Struck"/>), once for each thing.</summary>
/// <param name="Blow">The blow.</param>
/// <param name="X">Where, x (world pixels): the 16 x 16 tile of the ground, or the thing.</param>
/// <param name="Y">Where, y.</param>
/// <param name="Behavior">What the ground is there.</param>
/// <param name="Sprite">The sprite it struck; null: the ground.</param>
/// <param name="Spot">The spot it struck; null: none.</param>
public readonly record struct StruckArgs(Blow Blow, int X, int Y, TileBehavior? Behavior, Sprite Sprite = null, Spot Spot = null);

/// <summary>A block that Link pushes (<see cref="EventHub.WorldEvents.BlockPushed"/>, <see cref="EventHub.WorldEvents.BlockRested"/>).</summary>
/// <param name="X">Where it is, x (world pixels, its top left).</param>
/// <param name="Y">Where it is, y.</param>
/// <param name="FromX">Where it stood before, x.</param>
/// <param name="FromY">Where it stood before, y.</param>
/// <param name="Fell">It fell into a hole there.</param>
/// <param name="Block">The block itself, told apart from the others (<see cref="RoomThing.Id"/>).</param>
public readonly record struct BlockArgs(int X, int Y, int FromX, int FromY, bool Fell, RoomBlockNow Block = null);

/// <summary>Link stepped onto another tile (<see cref="EventHub.WorldEvents.Stepped"/>).</summary>
/// <param name="X">The 16 x 16 tile under his feet, x (world pixels, its top left).</param>
/// <param name="Y">The tile, y.</param>
/// <param name="FromX">The tile he stepped off, x.</param>
/// <param name="FromY">The tile he stepped off, y.</param>
public readonly record struct SteppedArgs(int X, int Y, int FromX, int FromY);
