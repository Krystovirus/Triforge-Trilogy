using System;

namespace Triforge.View3D;

internal static partial class Atlas
{
    // A room's pieces by family and number (docs/MODDING-ROOM-OBJECTS.md): 1-09-20 is 1-09 to 1-20.
    private const string Rooms = """
        WallTop: 1-00 1-60 1-A0 1-A1 1-A2 1-A3 1-C0 1-C2
        WallFront: 1-01 1-03 1-07 1-B6 1-B7 2-3C 3-76 3-77 3-79
        WallBack: 1-02 1-04 1-08
        WallSide: 1-61 1-62 1-63 1-64 1-90
        WallSlant: 1-09-20
        WallCorner: 2-00-17
        WallColumn: 1-05 1-06 1-3E 1-4B 1-65 1-66 1-78 1-7B 1-91
        WallMoving: 1-CD 1-CE
        WallDecor: 1-3A 1-3B 1-51 1-52 1-57-5D 1-76 1-77 1-81-86 1-8F 2-2A 2-2B 3-00 3-50 3-58 3-59 3-63 3-64 3-66-6A
        WallTorch: 1-55 1-56 1-7F 1-80
        Curtain: 1-36 1-37 1-73 1-74 1-B5
        Rail: 1-22 1-2F 1-30 1-5F 1-69 1-6C 1-6D 1-88 1-8A 1-B3 1-B4
        Ledge: 1-8B-8E 1-B0 1-B1
        PitEdge: 1-23-2E 1-67 1-68 1-6A 1-6B 2-18-1B
        Pit: 1-A4 1-C3 3-73
        Shore: 1-3F-46 1-79 1-7A
        Waterfall: 1-47 1-48 3-01 3-02
        Shallow: 1-C8 1-D8 1-DA
        Deep: 1-C9 1-E7
        Floor: 1-49 1-4A 1-6E 1-6F 1-B2 1-C5-C7 1-CB 1-CC 1-CF-D6 1-D9 1-DB 1-E1-E6 2-34 3-12 3-47 3-48 3-4A 3-4F 3-65 3-78 3-7B-7F
        Grass: 1-CA 1-E0 3-62
        Carpet: 1-33-35 1-71 1-72 3-4C
        Grate: 1-70 1-94 1-BA 3-10 3-11 3-6C-6F
        Belt: 1-E8
        Spikes: 1-DF
        SpikeBlock: 1-DE
        Plate: 2-1E 2-1F 3-13
        Track: 1-50 1-7C 3-03-0C 3-0E 3-0F
        Pipe: 1-53 1-54 1-7D 1-7E 3-3A-46
        Stairs: 1-21 2-2D-33 2-38-3B 3-1B-21 3-26-29 3-2B 3-33
        Ladder: 2-35 2-36
        DoorWay: 1-C4 3-14 3-60 3-61 3-74
        Gate: 2-37 3-18
        Platform: 1-C1 1-DC
        Shade: 1-A5-AC 1-D7 3-22-25 3-2A
        LightBeam: 3-70 3-71
        Statue: 1-38 2-1D 2-21 2-25 2-26 3-6B 3-72
        Column: 1-39 1-3D 1-75 1-87
        Pot: 1-95 1-BC 3-2F
        Skull: 3-7A
        Block: 1-5E 1-89
        BigRock: 3-2C 1-DD
        Rock: 1-BB
        Barrier: 1-92 1-93 1-B8 1-B9
        Peg: 1-96 1-BD 3-16
        Chest: 3-19 3-1A 3-75
        BigChest: 3-31 3-32
        Torch: 2-20
        Table: 2-23 3-5A
        Counter: 1-4C-4E
        Chair: 1-3C 2-27
        Bench: 2-3E
        Bed: 2-22 2-28
        Shelf: 1-4F 2-29 3-5C 3-5F
        Stove: 3-4D 3-4E 3-5D
        Basin: 2-24 3-5B
        Well: 2-1C
        Altar: 3-2D
        Cage: 3-0D 3-17 3-5E
        Crystal: 3-15
        Machine: 3-4B
        Furniture: 2-2C 2-3D 2-3F 3-2E 3-30 3-54
        """;

    private static readonly What[] s_pieces = Table();

    private static What[] Table()
    {
        var t = new What[4 * 256];
        foreach (string line in Rooms.Split('\n', StringSplitOptions.RemoveEmptyEntries))
        {
            var w = line.Trim().Split(' ');
            var what = Enum.Parse<What>(w[0].TrimEnd(':'));
            foreach (string ids in w[1..])
            {
                var p = ids.Split('-');
                for (int i = Convert.ToInt32(p[1], 16); i <= Convert.ToInt32(p[^1], 16); i++) t[int.Parse(p[0]) * 256 + i] = what;
            }
        }
        return t;
    }

    /// <summary>What a room's piece is (<see cref="Piece"/>).</summary>
    public static What OfPiece(int family, int id) => family == 0 ? What.Floor : family == 4 ? What.DoorWay : s_pieces[family * 256 + (id & 0xff)];

    // What does something is what it does, whatever laid it; the rest is what laid it, or, where nobody knows, what it is to walk on.
    private static void NameRoom(Ground g)
    {
        foreach (var s in new[] { g.Main, g.Second })
            for (int t = 0; t < Ground.Tiles; t++)
                s.What[t] = !s.Here[t] ? What.Nothing : Inside(s.Kind[t], s.Piece[t] < 0 ? What.Unknown : g.Room.All[s.Piece[t]].What);
        for (int t = 0; t < Ground.Tiles; t++)
            g.What[t] = g.Shown[t] == 0 ? What.Nothing : ((g.Shown[t] & (Ground.Above | Ground.Below)) != 0 ? g.Second : g.Main).What[t];
    }

    private static What Inside(byte kind, What piece) => kind switch
    {
        0x08 or 0x09 or 0x0d or 0x0e or 0x1c or 0x20 or >= 0x58 and <= 0x5d or >= 0x80 and <= 0x8f or >= 0xf0 => piece is What.BigChest or What.Stairs or What.Ladder or What.Gate ? piece : ByKindInside(kind),
        >= 0x70 and <= 0x7f => piece is What.Pot or What.Block or What.BigRock or What.Peg or What.Statue or What.Skull ? piece : What.Pot,
        _ when kind < 0x10 && Moves(piece) => piece == What.Pot ? What.PotPlate : What.Floor,   // (it was lifted, or pushed away)
        _ => piece is What.Unknown or What.Deep or What.Shallow or What.Pit ? ByKindInside(kind) : piece,
    };
}
