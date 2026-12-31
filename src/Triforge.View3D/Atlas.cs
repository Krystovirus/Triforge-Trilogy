namespace Triforge.View3D;

/// <summary>What a tile of the ground is a part of (<see cref="Ground.What"/>).</summary>
internal enum What : byte
{
    Unknown, Nothing,
    // the ground one walks on
    Grass, TallGrass, Floor, Carpet, Grate, Plate, Spikes, Belt, Ice,
    // ways up and down
    Cliff, Ledge, Stairs, Ladder,
    // water, and what one falls into
    Deep, Shallow, Shore, Waterfall, Swamp, Pit, HoleBelow,
    // what grows
    Tree, Hedge, Bush,
    // what was built outside
    HouseWall, Gate, Sign, Statue, Column, Well,
    // a room's walls: the top one seen from the front, the bottom one from behind, the sides', the dark above them all; what hangs on them; ways through
    WallFront, WallBack, WallSide, WallSlant, WallCorner, WallTop, WallColumn, WallMoving, WallDecor, WallTorch, Curtain, Rail, DoorWay, DoorShut, PitEdge,
    // what stands or lies by itself
    Rock, BigRock, Pot, Skull, Chest, BigChest, Platform, Block, SpikeBlock, Barrier, Peg, Torch, Table, Counter, Chair, Bench, Bed, Shelf, Stove, Basin, Altar, Cage, Crystal, Machine, Pipe, Track, Furniture,
    // only seen, not there: a shadow or a light the game lays over the picture
    Shade, LightBeam,
    // left behind: what a pot stood on, the ground where a bush or a stone was
    PotPlate,
}

/// <summary>
/// The 3D view: what the game's tiles are. In a room a tile is known by the object that laid it (Atlas.Rooms.cs); outside, and
/// where that is not known (a mod's place), by the game's number for how it is walked on. (Outside its block, the number of its
/// 16 x 16 picture, would tell more: <see cref="Ground.Block"/>.) Numbers only: none of the game's pictures are in here.
/// </summary>
internal static partial class Atlas
{
    /// <summary>Fills <see cref="Ground.What"/>; called when the ground's kinds, blocks or its place changed.</summary>
    public static void Name(Ground g)
    {
        if (g.Indoors) NameRoom(g);
        else System.Array.Clear(g.What);
        for (int t = 0; t < Ground.Tiles; t++)
            if (g.Shown[t] == 0) g.What[t] = What.Nothing;
            else if (g.What[t] == What.Unknown) g.What[t] = g.Indoors ? ByKindInside(g.Kind[t]) : ByKindOutside(g.Kind[t]);
    }

    /// <summary>It stands on the floor by itself: there is floor under it.</summary>
    public static bool Stands(What w) => w is >= What.Rock and <= What.Furniture and not What.Track;

    /// <summary>What can be lifted or pushed away: when it is gone its tiles still are its piece's.</summary>
    private static bool Moves(What w) => w is What.Pot or What.Skull or What.Rock or What.BigRock or What.Peg or What.Block;

    /// <summary>Outside: the block the game puts where a bush, a sign or a stone was once it is lifted (0: this is none of them).</summary>
    public static int BareBlock(int block) => block switch
    {
        0x36 => 0xdc7,                  // a bush
        0x72a => 0xdc8,                 // the Dark World's
        0x20f or 0x239 => 0xdca,        // a stone, a heavy one
        0x101 => 0xdc6,                 // a sign
        _ => 0,
    };

    private static What ByKindOutside(byte k) => k switch
    {
        0x48 or 0x00 => What.Grass,
        0x40 => What.TallGrass,
        0x08 => What.Deep,
        0x09 => What.Shallow,
        0x0a => What.Swamp,
        0x20 => What.Pit,
        0x22 => What.Stairs,
        >= 0x28 and <= 0x2f => What.Ledge,
        >= 0x10 and <= 0x1b => What.Cliff,
        0x27 => What.Tree,
        0x42 or 0x43 or 0x44 => What.Hedge,
        0x50 or 0x51 => What.Bush,
        0x52 or 0x53 => What.Rock,
        0x55 or 0x56 => What.BigRock,
        0x54 => What.Sign,
        _ => What.Unknown,
    };

    private static What ByKindInside(byte k) => k switch
    {
        0x00 => What.Floor,
        0x08 => What.Deep,
        0x09 => What.Shallow,
        0x0d => What.Spikes,
        0x0e => What.Ice,
        0x1c => What.HoleBelow,
        0x20 => What.Pit,
        0x04 => What.WallFront,
        0x1d or 0x1e or 0x1f or 0x3d or 0x3e or 0x3f or 0x22 => What.Stairs,
        >= 0x28 and <= 0x2b => What.Ledge,
        >= 0x58 and <= 0x5d => What.Chest,
        >= 0x70 and <= 0x7f => What.Pot,
        >= 0x80 and <= 0x8f => What.DoorWay,
        >= 0xf0 => What.DoorShut,
        _ => What.Unknown,
    };
}
