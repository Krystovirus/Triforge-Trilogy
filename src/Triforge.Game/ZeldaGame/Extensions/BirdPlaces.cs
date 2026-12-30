namespace Triforge.ZeldaGame;

/// <summary>
/// Port (option "Flute's place 1 on Spectacle Rock", <see cref="Features.kFeatures0_BirdOnSpectacleRock"/>): the first of the
/// flute's eight places is the top of Spectacle Rock, no longer the foot of the mountain's cliff. A place a mod or the GD Editor
/// gave it stays.
/// </summary>
internal static class BirdPlaces
{
    // the place as the game's table has it: its area, the view, where Link stands, where the camera begins to follow him
    private const int kArea = 3, kGameX = 1656, kGameY = 808, kX = 1912, kY = 336;

    private static bool OnTheRock(int row) => row == 0 && (Features.enhanced_features0 & Features.kFeatures0_BirdOnSpectacleRock) != 0
        && Of(Assets.kBirdTravel_ScreenIndex_idx, 0) == kArea && Of(Assets.kBirdTravel_LinkXCoord_idx, 0) == kGameX && Of(Assets.kBirdTravel_LinkYCoord_idx, 0) == kGameY;

    private static ushort Of(int table, int row) => Assets.GetAssetU16(table, row);

    /// <summary>A number of a place's row, in one of the game's tables kBirdTravel_*.</summary>
    public static ushort Get(int table, int row) => (ushort)(!OnTheRock(row) ? Of(table, row) : table switch
    {
        Assets.kBirdTravel_ScrollX_idx => 1778,
        Assets.kBirdTravel_ScrollY_idx => 258,
        Assets.kBirdTravel_LinkXCoord_idx => kX,
        Assets.kBirdTravel_LinkYCoord_idx => kY,
        Assets.kBirdTravel_CameraXScroll_idx => kX + 7,
        Assets.kBirdTravel_CameraYScroll_idx => kY + 19,
        Assets.kBirdTravel_Map16LoadSrcOff_idx => 2078,
        _ => Of(table, row),
    });

    /// <summary>Its mark on the flute's map, in pixels of the world; null: the game's.</summary>
    public static (int X, int Y)? Mark(int row) => OnTheRock(row) ? (kX + 8, kY + 32) : null;
}
