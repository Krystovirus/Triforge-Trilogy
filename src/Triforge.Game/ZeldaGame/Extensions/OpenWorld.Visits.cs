using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port (the open world with several players): the game holds one area's map, the one the followed Link is in. Another player may walk on
/// into the next one: for his turn, the map and the few values the game reads its places from are that area's, then the first one's again.
/// What he does there (a bush lifted, a door) is done there; the graphics, the music and the sprites stay the followed one's area's.
/// </summary>
public static partial class OpenWorld
{
    /// <summary>The area the followed Link last walked on into with no transition (-1: none since the others last came to him).</summary>
    public static int CrossedTo = -1;

    private static int s_visitFrom = -1;   // the area put aside (-1: none); never between two frames
    private static readonly byte[] s_visitMap = new byte[0x2000];
    private static readonly (int From, int To)[] kOfArea = { (0x8A, 0x8B), (0x40A, 0x40B), (0x4AC, 0x4AE), (0x708, 0x710), (0x712, 0x714), (0x716, 0x718) };
    private static readonly byte[] s_visitValues = new byte[0x20];

    private static void CopyValues(bool toGame)
    {
        int at = 0;
        foreach (var (from, to) in kOfArea)
            for (int a = from; a < to; a++, at++)
                if (toGame) g_ram[a] = s_visitValues[at];
                else s_visitValues[at] = g_ram[a];
    }

    /// <summary>The area at a place of the world, when it is another one than the game's and one may walk on into it; else -1.</summary>
    private static int OtherAreaAt(int x, int y)
    {
        int cx = x >> 9, cy = y >> 9, area = overworld_area_index;
        if (!Active || s_liveArea < 0 || (uint)cx >= kCells || (uint)cy >= kCells)
            return -1;
        int to = AreaOfCell(area & 0x40, cy * 8 + cx);
        return to != area && LooksAlike(area, to) ? to : -1;
    }

    /// <summary>One who is not the followed Link may stay where he is, the followed one having walked on.</summary>
    public static bool MayStay(int x, int y) => Active && ((uint)(x >> 9) < kCells && (uint)(y >> 9) < kCells)
        && LooksAlike(overworld_area_index, AreaOfCell(overworld_area_index & 0x40, (y >> 9) * 8 + (x >> 9)));

    /// <summary>The game's area is the one at that place, until <see cref="EndVisit"/>. False: it is already, or cannot be.</summary>
    public static bool BeginVisit(int x, int y)
    {
        int to = s_visitFrom >= 0 ? -1 : OtherAreaAt(x, y);
        if (to < 0)
            return false;
        s_visitFrom = s_liveArea;
        StoreLive();
        Buffer.BlockCopy(g_ram, 0x2000, s_visitMap, 0, 0x2000);
        CopyValues(toGame: false);
        g_ram[0x8A] = g_ram[0x40A] = (byte)to;
        num_memorized_tiles = 0;
        bool small = Overworld.KOverworldMapIsSmall(to & 0x3f) != 0;
        g_ram[0x712] = (byte)(small ? 0 : 0x20);
        g_ram[0x717] = (byte)(small ? 1 : 3);
        int mask = small ? 0x1f0 : 0x3f0;
        (overworld_offset_base_y, overworld_offset_base_x) = (Overworld.OffsetBaseY(to & 0xbf), (ushort)(Overworld.OffsetBaseX(to & 0xbf) >> 3));
        (overworld_offset_mask_y, overworld_offset_mask_x) = ((ushort)mask, (ushort)(mask >> 3));
        CopyToBg2(to);
        s_liveArea = to;
        return true;
    }

    /// <summary>The followed Link's area again.</summary>
    public static void EndVisit()
    {
        if (s_visitFrom < 0)
            return;
        s_dirty[s_liveArea & 0x3f] = true;   // (what was changed there stays while it is seen)
        StoreLive();
        Buffer.BlockCopy(s_visitMap, 0, g_ram, 0x2000, 0x2000);
        CopyValues(toGame: true);
        (s_liveArea, s_visitFrom) = (s_visitFrom, -1);
    }

    /// <summary>
    /// The one who visits goes on from there and takes everybody with him (a door, the edge of the land, a menu): the area is the game's
    /// for good, graphics and all.
    /// </summary>
    public static void Settle()
    {
        if (s_visitFrom < 0)
            return;
        int to = s_liveArea;
        EndVisit();
        SwitchArea(to);
    }

    /// <summary>
    /// Where a camera that shows the Links of that box may go, from (<paramref name="x"/>, <paramref name="y"/>) where it would stand: the
    /// land that may be seen from there (as <see cref="SetCameraBounds"/> finds it for the game's own).
    /// </summary>
    public static (int Left, int Right, int Top, int Bottom) RangeFor(int x, int y, int left, int right, int top, int bottom)
    {
        int area = overworld_area_index, world = area & 0x40;
        static int Cell(int at) => Math.Clamp(at, 0, kCells * 512 - 1) >> 9;
        int c0 = Cell(left), c1 = Cell(right), r0 = Cell(top), r1 = Cell(bottom);
        // the rows and the columns the picture covers there, as far as they can be seen from theirs
        int rows0 = r0, rows1 = r1, cols0 = c0, cols1 = c1;
        while (rows0 > Cell(y) && CellsOk(world, area, c0, c1, rows0 - 1, rows0 - 1)) rows0--;
        while (rows1 < Cell(y + 0xe1) && CellsOk(world, area, c0, c1, rows1 + 1, rows1 + 1)) rows1++;
        while (cols0 > Cell(x) && CellsOk(world, area, cols0 - 1, cols0 - 1, r0, r1)) cols0--;
        while (cols1 < Cell(x + 0xff) && CellsOk(world, area, cols1 + 1, cols1 + 1, r0, r1)) cols1++;
        int l = c0, r = c1, t = r0, b = r1;
        while (CellsOk(world, area, l - 1, l - 1, rows0, rows1)) l--;
        while (CellsOk(world, area, r + 1, r + 1, rows0, rows1)) r++;
        while (CellsOk(world, area, cols0, cols1, t - 1, t - 1)) t--;
        while (CellsOk(world, area, cols0, cols1, b + 1, b + 1)) b++;
        return (l * 512, (r + 1) * 512 - 0x100, t * 512, (b + 1) * 512 - 0xe2);
    }
}
