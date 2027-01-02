namespace Triforge.Classic;

/// <summary>
/// A place of a game's world in three dimensions, as the Diorama shows it: the game says where the land stands and what is on it, the host draws it.
/// One unit is a point of the NES's picture; x goes east, y up, z south.
/// </summary>
public sealed class ClassicStage
{
    /// <summary>There is a world to show so now (not a title, a menu).</summary>
    public bool Shown;
    /// <summary>The land of the picture, each with where its corner is (the NES's columns, and lines under the counters) and how much of the light it has.</summary>
    public readonly List<(ClassicPlace Place, float X, float Z, float Light)> Places = new();
    /// <summary>The room the picture is of, in the same measure.</summary>
    public float RoomWidth = 256, RoomHeight = 176;
    /// <summary>The line of the picture where the room begins.</summary>
    public int RoomTop = 64;
    /// <summary>Where the hero is.</summary>
    public float HeroX = 128, HeroZ = 88;
    /// <summary>No counters are over its picture.</summary>
    public bool Bare;
    /// <summary>A light over all of it, and its colour (the hero falls: red, then dark).</summary>
    public float Red, Fade = 1;
    /// <summary>A menu covers the picture down to that line; 0: none.</summary>
    public int Curtain;
    /// <summary>The ways out are under a roof: who is in one is hidden by it.</summary>
    public bool Roofed;
    /// <summary>Openings with a fire behind them, seen at night: the middle of each one's foot.</summary>
    public readonly List<(float X, float Z)> Hearths = new();
    /// <summary>Its lamps: where, how far they light, and their colour.</summary>
    public readonly List<(float X, float Y, float Z, float Reach, float R, float G, float B)> Lamps = new();
    /// <summary>It is seen from its side (<see cref="SideShape"/>): a line of the picture is a height, and all go between the front and the wall behind.</summary>
    public bool FromSide;
    /// <summary>Where the picture's first column, and the room's first line, are in the places (as it goes along): these, the lamps and the hearths stay where they are, the eye goes.</summary>
    public float ViewX, ViewZ;
    /// <summary>How far from the room's middle the eye looks: it follows the hero through places that are one (a dungeon without the curtains between its rooms).</summary>
    public float GlideX, GlideZ;
    /// <summary>Its places have each a light of their own; that of its lamps falls in all the same.</summary>
    public bool Lit;
    /// <summary>Who is among trees: where (as <see cref="HeroX"/>), those about him bend aside.</summary>
    public readonly List<(float X, float Z)> Among = new();
    /// <summary>How far back from the front its people go along (less than 0), seen from its side.</summary>
    public float Along;
    /// <summary>What is far behind, a whole picture of the screen, by day and at night; none: nothing.</summary>
    public ClassicSheet? Far, FarAtNight;
    /// <summary>The light out of doors: the time of day's, always that of the night, or a wood's.</summary>
    public ClassicAir Air;
    /// <summary>The height of the water, which mirrors what stands over it.</summary>
    public float WaterLevel = -2.6f;

    public void Clear()
    {
        Shown = false;
        Places.Clear();
        Hearths.Clear();
        Lamps.Clear();
        Among.Clear();
        (GlideX, GlideZ, Lit) = (0, 0, false);
        (Red, Fade, Curtain, Roofed, FromSide, Bare) = (0, 1, 0, false, false, false);
        (Along, ViewX, ViewZ, Far, FarAtNight, Air, WaterLevel) = (0, 0, 0, null, null, ClassicAir.Day, -2.6f);
    }
}

/// <summary>The air of a place seen from its side.</summary>
public enum ClassicAir : byte { Day, Night, Wood, Inside }

/// <summary>A picture that changes: its points, and another number each time they are others.</summary>
public sealed class ClassicSheet(int width, int height)
{
    public readonly int Width = width, Height = height;
    public readonly uint[] Points = new uint[width * height];
    public int Version;
}

/// <summary>Of what a surface is made: how the light falls on it.</summary>
public enum Matter : byte
{
    /// <summary>The place's picture as it is.</summary>
    Picture,
    /// <summary>Grass: the picture, with its blades.</summary>
    Grass,
    /// <summary>Earth, sand: the picture, with its grains.</summary>
    Earth,
    /// <summary>A cliff: its own colour, with the layers of its stone.</summary>
    Rock,
    /// <summary>Leaves: their own colour.</summary>
    Leaves,
    /// <summary>Worked stone, wood, anything smooth: its own colour.</summary>
    Plain,
    /// <summary>The dark inside of something.</summary>
    Dark,
    /// <summary>Water that falls.</summary>
    Flow,
    /// <summary>The front of deep water (or of what burns): of the picture's colour.</summary>
    Pool,
    /// <summary>A window's glass: the sky in it by day, a light behind it at night.</summary>
    Glass,
}

/// <summary>A corner of a place's shape.</summary>
[System.Runtime.InteropServices.StructLayout(System.Runtime.InteropServices.LayoutKind.Sequential, Pack = 1)]
public struct Corner
{
    public float X, Y, Z, NormalX, NormalY, NormalZ;
    /// <summary>Its point of the place's picture.</summary>
    public float U, V;
    /// <summary>Its own colour, 0xAABBGGRR.</summary>
    public uint Colour;
    /// <summary><see cref="Triforge.Classic.Matter"/>; how much of the sky it sees; how much the wind bends it; how it shines.</summary>
    public byte Matter, Sky, Sway, Shine;
}

/// <summary>A place's shape, made once; the host keeps what it makes of it.</summary>
public sealed class ClassicPlace
{
    public required uint[] Picture;
    public required int PictureWidth, PictureHeight;
    public required Corner[] Corners;
    public required int[] Indices;
    /// <summary>The water's surface (Sky: how deep it is there); empty: none.</summary>
    public Corner[] Water = [];
    public int[] WaterIndices = [];
    /// <summary>Where it is in the world, for what goes on from a place to the next.</summary>
    public int WorldX, WorldY;
    /// <summary>It is seen from its side (<see cref="SideShape"/>), and goes on for that much on its left and right.</summary>
    public bool FromSide;
    public int Besides;
    /// <summary>Its first column of points, and the one after its last, where it is a piece of a larger place seen from its side.</summary>
    public int Left, Right;
    /// <summary>Its picture, where several pieces have one, and it can change.</summary>
    public ClassicSheet? Sheet;
}

/// <summary>Someone, or something that moves: a picture that stands in the world.</summary>
public sealed class ClassicCard
{
    public uint[] Pixels = [];
    public int Width, Height;
    /// <summary>Its left edge; the line its foot stands on; how far over that line its picture ends (less than 0: under it).</summary>
    public float X, FootZ, Rise;
    /// <summary>It is fire, or a light.</summary>
    public bool Burns;
    /// <summary>It lies on the ground.</summary>
    public bool Lies;
    /// <summary>Seen from its side: how far behind the others it goes along (less than 0); what stands before it hides it.</summary>
    public float Deep;
    /// <summary>Seen from above: how high the land is he goes over.</summary>
    public float Up;

    // while it is drawn: the points put so far
    internal readonly List<(int At, uint Colour)> Points = new();
    internal float? Foot;
    internal int Cut = int.MaxValue;
}
