using Triforge.Snes;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port addition: the inside of Link's hearts in the color the player chose (the options' "Heart color",
/// <see cref="IHostServices.HudHeartColor"/>). Only the picture, nothing of the game's memory: on the HUD the hearts are drawn
/// as a piece of it (<see cref="HudView"/>), because their red is also that of other tiles of the HUD; on the file select, where
/// only the hearts have it, the color itself is changed while the picture is drawn. Hearts a mod gives another of the HUD's
/// colors keep that one. With no color chosen nothing here runs.
/// </summary>
public static class HeartColors
{
    /// <summary>The hearts' red in the colors of the HUD: the first of its second palette.</summary>
    public const int Inside = 5;
    private const int kFull = 0xa0, kLast = 0xa4;   // whole, half, empty, and the two of one being filled

    /// <summary>The color chosen, BGR555; -1: the game's own.</summary>
    public static int Chosen => GameHost.PortAdditions ? GameHost.Services.HudHeartColor : -1;

    /// <summary>The game's own red, BGR555.</summary>
    public static ushort Original => (ushort)(Assets.GetAssetU16(Assets.kHudPalData_idx, Inside) & 0x7fff);

    /// <summary>A tile of the HUD (its number and palette) is a heart in the game's own color.</summary>
    internal static bool Is(ushort tile) => (tile & 0x3ff) is >= kFull and <= kLast && (tile >> 10 & 7) == Inside / 4;

    /// <summary>
    /// A heart (0 whole, 1 half, 2 empty) from the game's data, its inside in a color (BGR555): 8 x 8 pixels, RGBA, 0 where
    /// it has nothing.
    /// </summary>
    public static uint[] Picture(int heart, int inside)
    {
        s_graphics ??= LoadGfx.HudGraphics();
        s_colors ??= LoadGfx.HudColors();
        var px = new uint[64];
        for (int y = 0; y < 8; y++)
        {
            int bits = s_graphics[(kFull + heart) * 8 + y];
            for (int x = 0; x < 8; x++)
                if ((bits >> 7 - x & 1 | (bits >> 15 - x & 1) << 1) is var v and not 0)
                    px[y * 8 + x] = Rgba(v == Inside % 4 ? inside : s_colors[Inside / 4 * 4 + v]);
        }
        return px;
    }

    private static ushort[] s_graphics, s_colors;

    private static uint Rgba(int c)
    {
        uint r = (uint)(c & 31), g = (uint)(c >> 5 & 31), b = (uint)(c >> 10 & 31);
        return 0xff000000 | (b << 3 | b >> 2) << 16 | (g << 3 | g >> 2) << 8 | r << 3 | r >> 2;
    }

    // ---------------------------------------------------------------- the file select, its copy and erase screens

    private static ushort s_red;
    private static bool s_changed;

    /// <summary>A picture begins.</summary>
    internal static void BeginDrawing(Ppu ppu)
    {
        if (main_module_index is < 1 or > 4 || Chosen is not (>= 0 and var color) || (ppu.cgram[Inside] & 0x7fff) != Original)
            return;
        s_red = ppu.cgram[Inside];
        ppu.cgram[Inside] = (ushort)color;
        s_changed = true;
    }

    /// <summary>The picture is drawn: the colors as the game has them.</summary>
    internal static void EndDrawing(Ppu ppu)
    {
        if (!s_changed)
            return;
        ppu.cgram[Inside] = s_red;
        s_changed = false;
    }
}
