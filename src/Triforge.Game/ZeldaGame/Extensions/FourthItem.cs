using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port, not in zelda3 (the option "Items on L and R"): the item put on X, the fourth one with Y's, may have a button of its own. X is then the
/// map's alone, as without an item on it. The four bits the Super Nintendo's controller leaves at 0 say it: <see cref="Button"/> is held, and
/// <see cref="XIsTheMap"/> comes with X where that button exists. Neither ever comes from the game's own twelve buttons.
/// </summary>
public static class FourthItem
{
    /// <summary>The button of the item put on X (a bit of a frame's inputs, after the twelve).</summary>
    public const int Button = 1 << 12;

    /// <summary>With X: that X is not the item's.</summary>
    public const int XIsTheMap = 1 << 13;

    /// <summary>Every bit a player's buttons may have in a frame's inputs.</summary>
    public const int All = 0x3fff;

    private const int kX = 0x40, kButton = 8, kXIsTheMap = 4;   // (the same, as the game reads them: joypad1L)

    /// <summary>The item put on X is asked for: its own button, or X where it has none.</summary>
    internal static bool IsDown => (joypad1L_last & kButton) != 0 || (joypad1L_last & (kX | kXIsTheMap)) == kX;

    /// <summary>The same, pressed this frame.</summary>
    internal static bool IsPressed => (filtered_joypad_L & kButton) != 0 || (filtered_joypad_L & kX) != 0 && (joypad1L_last & kXIsTheMap) == 0;

    /// <summary>X is pressed this frame for the map, whatever item is on it.</summary>
    internal static bool MapPressed => (filtered_joypad_L & kX) != 0 && (joypad1L_last & kXIsTheMap) != 0;
}
