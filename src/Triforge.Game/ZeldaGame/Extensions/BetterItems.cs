namespace Triforge.ZeldaGame;

/// <summary>
/// Port (option "Keep the better item", <see cref="Features.kFeatures0_KeepBetterItems"/>): a chest, a gift or a found item never puts
/// back a lesser one than Link has (the original game does: his first sword again from his uncle, the wooden bow over the silver
/// arrows, the shovel over the flute).
/// </summary>
internal static class BetterItems
{
    // The items with levels: the bow, the boomerang, the shovel and the flute, the gloves, the sword, the shield, the clothes.
    private static bool HasLevels(int at) => at is 0xf340 or 0xf341 or 0xf34c or 0xf354 or 0xf359 or 0xf35a or 0xf35b;

    /// <summary>What Link has at that place of the save file stays: it is better than what he is given.</summary>
    public static bool Stays(int at, sbyte given)
    {
        if ((Features.enhanced_features0 & Features.kFeatures0_KeepBetterItems) == 0 || !HasLevels(at))
            return false;
        byte has = Ram.g_ram[at];
        return has > given && has != 0xff;   // (0xFF: the sword is at the smiths')
    }
}
