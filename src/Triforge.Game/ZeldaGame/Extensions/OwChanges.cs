using System;
using System.Collections.Generic;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// What has changed for good in the areas of the world (the pyramid's hole, a palace opened, a bombed cave), known without Link
/// going there: the world map's picture is drawn with it. What comes back when he leaves (a bush, a rock) is not part of it.
/// </summary>
public static class OwChanges
{
    private const int kTiles = 64;
    private static readonly byte[] s_kept = new byte[kTiles * kTiles * 2];

    /// <summary>An area's changes, as the game file has them: other ones, other tiles.</summary>
    public static int Of(int area) => GameHost.InModWorld == null ? Get_save_ow_event_info((byte)area) & 0x22 : 0;

    /// <summary>The map16 tiles the game lays over an area's own map (0-127, a large one by its top left screen) when Link enters it,
    /// from the area's top left. The memory is left as it was.</summary>
    public static List<(int X, int Y, int Tile)> Tiles(int area)
    {
        const ushort kNone = 0xffff;
        var laid = new List<(int X, int Y, int Tile)>();
        var bg2 = g_ram.AsSpan(0x2000, s_kept.Length);
        ushort screen = overworld_screen_index;
        bg2.CopyTo(s_kept);
        try
        {
            bg2.Fill(0xff);
            overworld_screen_index = (ushort)area;
            Overworld.Overworld_HandleOverlaysAndBombDoors();
            for (int i = 0; i < kTiles * kTiles; i++)
                if (Get_dung_bg2(i) is var t and not kNone)
                    laid.Add((i % kTiles, i / kTiles, t));
        }
        finally
        {
            overworld_screen_index = screen;
            s_kept.CopyTo(bg2);
        }
        return laid;
    }
}
