using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the bushes, pots, rocks... a mod brought from another place (TileRegistry.SetPatch): the game's tables know nothing of them, so where
/// Link cuts, lifts, bombs or runs into something the game asks here first. Places are world pixels, on a level of a room (0 the upper one,
/// 1 the lower). Where a mod's tiles cover the game's, nothing under them answers.
/// </summary>
internal interface ILooseThings
{
    /// <summary>A mod's tiles are there, doing what they do in their own place: the game's own there are covered.</summary>
    bool Covers(int x, int y, int level);
    /// <summary>What lies there (<see cref="Breakables"/>); 0: nothing that breaks.</summary>
    int KindAt(int x, int y, int level);
    /// <summary>Link's sword, hammer, powder or shovel is on that tile: what it did there (its behavior), or -1 where no mod's tile is.</summary>
    int Tool(int x, int y, int level);
    /// <summary>What Link could lift there: its behavior (0x50-0x56), 0 nothing of a mod's tiles that are there, -1 none is there.</summary>
    int LiftableAt(int x, int y, int level);
    /// <summary>Link lifts it: as <see cref="LiftableAt"/>, with its place.</summary>
    int Lift(int x, int y, int level, ref Point16U pt);
    /// <summary>Link runs into it: as <see cref="Lift"/>.</summary>
    int Dash(int x, int y, int level, ref Point16U pt);
    /// <summary>A blast is there.</summary>
    void Blast(int x, int y, int level);
    /// <summary>It is broken there, its pieces flying (<see cref="Breakables.Break"/>).</summary>
    bool Break(int x, int y, int level, bool rocks);
    /// <summary>Link lifts a thing of the game's there: it keeps the look it has.</summary>
    void GameLifted(int x, int y, int level);
    /// <summary>The thing just lifted is that sprite now.</summary>
    void Lifted(int sprite);
    /// <summary>What was lifted or broken as that sprite came from a room (a pot) or from outdoors (a bush); null: from where Link is.</summary>
    bool? CameFromRoom(int sprite);
    /// <summary>A pushed block slides (its place on the screen): true when it is drawn.</summary>
    bool DrawBlock(int slot, int x, int y);
}

/// <summary>Where the game finds them (null: no mod brought any).</summary>
internal static class LooseThings
{
    public static ILooseThings Here;

    /// <summary>It breaks as things indoors do.</summary>
    public static bool IsIndoors(int sprite) => Here?.CameFromRoom(sprite) ?? player_is_indoors != 0;

    public static int Level => link_is_on_lower_level != 0 ? 1 : 0;

    /// <summary>A room's pixel, as the game counts them (0-511), in the world: beside Link.</summary>
    public static int WorldX(int x) => player_is_indoors != 0 ? link_x_coord & 0xfe00 | x & 0x1ff : x;
    public static int WorldY(int y) => player_is_indoors != 0 ? link_y_coord & 0xfe00 | y & 0x1ff : y;

    /// <summary>A blast's nine places, as Overworld_BombTiles32x32 goes through them.</summary>
    public static void Blast(int x, int y)
    {
        for (int j = 0; j < 3; j++)
            for (int i = 0; i < 3; i++)
                Here.Blast((x - 23 & ~7) + i * 16, (y - 20 & ~7) + j * 16, Level);
    }
}
