using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (options "Mirrored Light World", "Mirrored Dark World", "Mirrored dungeons"): the world seen as in a mirror, its left on
/// the right. The game itself knows nothing of it: its finished picture is turned around before the HUD and the texts go over it
/// (Presentation, Hd.Lens; the maps in Host/Rendering), left and right are swapped on the way in (<see cref="Buttons"/>), and so are
/// the sides its sounds come from.
/// </summary>
public static class MirrorWorld
{
    /// <summary>What is mirrored, together in <see cref="Config.MirroredWorlds"/>.</summary>
    public const int LightWorld = 1, DarkWorld = 2, Dungeons = 4;

    /// <summary>Another adventure on this engine, with lands and maps of its own: never mirrored.</summary>
    public static bool Never { get; set; }

    private const int kRight = 1 << 7, kLeft = 1 << 6;   // (the joypad's, as the game frame takes them)
    private const byte kNoPalace = 0xff;

    /// <summary>The place Link is in is one of those mirrored. A house and a cave are of the world they are in.</summary>
    public static bool Here
    {
        get
        {
            int asked = Config.Instance.MirroredWorlds;
            if (asked == 0 || Never || !GameHost.PortAdditions)
                return false;
            // (from a world to the other: the one Link leaves until all is white, as Agahnim's tower when he is sent from it)
            bool sent = main_module_index == 0x15;
            bool dungeon = sent ? submodule_index < 2 || submodule_index < 4 && overworld_map_state < 8
                : player_is_indoors != 0 && (byte)cur_palace_index_x2 != kNoPalace;
            bool dark = savegame_is_darkworld != 0 != Overworld.MirrorLeaves;
            return (asked & (dungeon ? Dungeons : dark ? DarkWorld : LightWorld)) != 0;
        }
    }

    /// <summary>The world is on the screen, mirrored. (Link's end too, its letters turned back: <see cref="Readable"/>.)</summary>
    public static bool World => Here && (ExtZoom.ShowsWorld || main_module_index == 0x12);

    /// <summary>The world's map is on the screen, mirrored as the world is.</summary>
    public static bool Map => Here && (ZeldaRtl.XMapShown || ZeldaRtl.FluteMapShown);

    /// <summary>The player's buttons for the game: left is right where the picture is mirrored. (Not in the items' menu, nor on
    /// the flute's map, where they go from a place to the next.)</summary>
    public static int Buttons(int held)
    {
        const int kMessaging = 0x0e, kItems = 1;
        if ((held & (kLeft | kRight)) is 0 or (kLeft | kRight) || main_module_index == kMessaging && submodule_index == kItems
            || !World && !(Map && !ZeldaRtl.FluteMapShown))
            return held;
        return held ^ (kLeft | kRight);
    }

    /// <summary>Where to draw letters and digits made of sprites, in the picture that is to be turned around, for them to be read as ever.</summary>
    internal static (int X, byte Flags) Readable(int x, int width, byte flags) => World || Map ? (256 - x - width, (byte)(flags ^ 0x40)) : (x, flags);
}
