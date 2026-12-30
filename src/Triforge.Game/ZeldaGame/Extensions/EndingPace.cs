using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port: the time the console took to load each scene of the ending, its screen black. The port loads one at once, so the
/// scenes ran ahead of their song, which was cut 17 seconds before its end. The times were measured on the original game's own
/// code, in processor cycles: about a second for a scene outdoors, less for one indoors.
/// </summary>
internal static class EndingPace
{
    // In frames of the game: a scene outdoors, one indoors, the staff's names. (PAL: a frame lasts longer.)
    private static readonly byte[] kNtsc = { 60, 47, 43 }, kPal = { 50, 39, 36 };
    private const int kNames = 32, kWaiting = 0x80;

    /// <summary>Whether the screen stays black this frame. subsubmodule_index counts, 0 again when the scene is to be loaded.</summary>
    public static bool Waits()
    {
        if (submodule_index > kNames || (submodule_index & 1) != 0 || !GameHost.PortAdditions)
            return false;
        if (subsubmodule_index == 0 && !GameHost.Story.CreditsAreFast())
        {
            LoadGfx.EnableForceBlank();
            byte[] times = GameCode.Has(CodeDifference.CreditsScrollPalCadence) ? kPal : kNtsc;
            subsubmodule_index = (byte)(kWaiting + times[submodule_index == kNames ? 2 : IsIndoors(submodule_index >> 1) ? 1 : 0]);
        }
        if (subsubmodule_index <= kWaiting)
            return false;
        if (--subsubmodule_index != kWaiting)
            return true;
        subsubmodule_index = 0;
        return false;
    }

    private static bool IsIndoors(int scene) => scene is 1 or 10 or 11;
}
