using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Port customisation, the open world (docs/dev/open-world.md; a game file's "Open world" option,
/// <see cref="Features.kFeatures0_OpenWorld"/>): in the Light and Dark World no screen transition between two areas
/// that look alike - the view goes on into the next area and Link walks in without stopping.
/// <para>
/// The game's own map buffer (dung_bg2) and every variable naming "the area" stay exactly the C's: they are the area
/// Link stands in. Next to it this class keeps the whole world's map (each area built by the game's own code when an
/// area loads), and the screen draws from it (<see cref="OwExtTilemap"/>, the PPU asking it for every BG2 tile), so
/// the view can show the neighbours. The camera may go where every cell it shows looks like Link's area
/// (<see cref="SetCameraBounds"/>: the game's camera bounds, ow_scroll_vars0, widened); the tile lookups past the area
/// read this map. When Link steps into a neighbour that looks alike, the area changes as the C's transition changes it
/// (<see cref="SwitchArea"/>) but with no freeze, no slide and no new map. Toward an area that does not look alike the
/// C's transition runs as always.
/// </para>
/// Off (no port additions, the option off, a mod's world, the special areas 0x80+): nothing here runs, the game is the C;
/// turned off on the way, the view and the area's map are first put back as the C has them (<see cref="BackToOneArea"/>).
/// </summary>
public static partial class OpenWorld
{
    private const int kCells = 8, kTiles = kCells * 32;   // a world: 8 x 8 cells of 32 x 32 tiles of 16 pixels
    /// <summary>Two areas look alike when at most this many thousandths of the pixels differ (IWorldRules.AreaLookDifference).</summary>
    public const int kLookAlike = 50;

    private static readonly ushort[] s_map = new ushort[kTiles * kTiles];   // the world's map16, 256 x 256
    private static int s_world = -1;          // the world s_map holds (0 Light, 0x40 Dark), -1 none
    private static int s_liveArea = -1;       // the area whose map is dung_bg2 (the rest is s_map's)
    private static bool s_building, s_switching;
    private static readonly bool[] s_dirty = new bool[64];   // an area's part of s_map holds its live changes (cut bushes...)
    private static int s_musicIn = -1;        // frames before the new area's song starts (as Overworld_FinalizeEntryOntoScreen)
    // The song that fades out at an area's edge to come back with the next area's recording of it (0: none), the open world on or off:
    // Overworld.OverworldTransition_SongByRules. Here for the states (PortState) to keep it.
    internal static byte SongGoesOn;
    private static bool s_songByWoods;        // ... Link having crossed the woods' edge: by the rules of the C's other transition

    /// <summary>A fade between two areas that do not look alike runs (the C's mosaic transition, without its mosaic).</summary>
    public static bool PlainFade;

    /// <summary>The option is on for the game file being played (port additions on, the game's own world).</summary>
    public static bool Enabled => Chosen && GameHost.InModWorld == null;

    /// <summary>The option alone, whatever world Link is in.</summary>
    public static bool Chosen => GameHost.PortAdditions && (Features.enhanced_features0 & Features.kFeatures0_OpenWorld) != 0;

    /// <summary>On, outdoors in the Light or Dark World, with the world's map built.</summary>
    public static bool Active => Holds(overworld_area_index);

    /// <summary>The same for the picture: also while the mirror takes Link away, until the world he leaves is hidden.</summary>
    public static bool Shown => Holds(Overworld.ShownArea);

    private static bool Holds(int area) => Enabled && player_is_indoors == 0 && area < 0x80 && s_world == (area & 0x40);

    // ---- Areas ----

    private static int AreaOfCell(int world, int cell) => Overworld.GameAreaHead(cell) | world;
    private static bool IsBig(int area) => Assets.GetAssetU8(Assets.kOverworldMapIsSmall_idx, area & 0x3f) == 0;
    private static int AreaX(int area) => (area & 7) * 512;
    private static int AreaY(int area) => (area >> 3 & 7) * 512;
    private static int AreaSize(int area) => IsBig(area) ? 1024 : 512;

    /// <summary>The overlay an area has (Overworld_LoadOverlays2): two areas with different ones join only where LooksAlike says so.</summary>
    private static int OverlayKind(int area)
    {
        int a = area & 0x7f;
        if (ParallelWorlds.On) return ParallelWorlds.Overlay(a) is 0x96 ? 0 : 0x100 + ParallelWorlds.Overlay(a);
        if ((a & 0x3f) == 0) return 1;                      // the woods' fog / canopy
        if (a is 3 or 5 or 7) return 2;                     // Death Mountain's clouds
        if (a is 0x43 or 0x45 or 0x47) return 3;            // the dark one's
        if (a == 0x70) return 4;                            // the swamp's
        return 0;
    }

    /// <summary>Link in <paramref name="from"/> may see <paramref name="seen"/> (and walk into it with no transition).</summary>
    public static bool LooksAlike(int from, int seen)
    {
        from &= 0x7f;
        seen &= 0x7f;
        if (from == seen)
            return true;
        if (ParallelWorlds.On && (ParallelWorlds.IsMaze(from) || ParallelWorlds.IsMaze(seen)))
            return false;   // (its rule is in the C's transition)
        if (ParallelWorlds.On && PwBorders.AreApart(from, seen))
            return false;
        // Each area is drawn with its own graphics and colors (its bank; its colors meet Link's area's in a gradient,
        // BankBlendAt): only an overlay is one for the whole picture. The woods' and the swamp's end at their border
        // (OwOverlay), but in the story's rain, which falls everywhere.
        int a = OverlayKind(from), b = OverlayKind(seen);
        return (from & 0x40) == (seen & 0x40) && (a == b || EndsAtBorder(a) && EndsAtBorder(b) && !OwOverlay.IsRainEverywhere);

        // The mountain's clouds cannot: they lie behind the ground, seen through its holes.
        static bool EndsAtBorder(int kind) => kind is 0 or 1 or 4;
    }

    // ---- The world's map ----

    /// <summary>
    /// After the game built an area's map into dung_bg2 (Overworld_DrawQuadrantsAndOverlays, Overworld_LoadAndBuildScreen):
    /// a load of the game's (an exit, the flute, the mirror, a C transition, a saved game) builds the whole world's
    /// map again, fresh as the C has every area it loads; the open world's own switch keeps the rest of the world.
    /// </summary>
    public static void OnAreaMapBuilt()
    {
        if (s_building)
            return;
        if (!Enabled || overworld_area_index >= 0x80)
        {
            if (s_world >= 0)
                ForgetSprites();
            s_world = -1;
            s_liveArea = -1;
            return;
        }
        int area = overworld_area_index;
        if (!s_switching)
        {
            BuildWorld(area & 0x40);
            Array.Clear(s_dirty);
            ForgetSprites();
        }
        s_liveArea = area;
        StoreLive();
    }

    /// <summary>
    /// A saved state was loaded: the world's map (not in the state) built again for the place it puts Link in, and the
    /// other areas' sprites known as theirs again (<paramref name="sprites"/>, <see cref="SaveSprites"/>'s; null in an older state).
    /// </summary>
    public static void AfterStateLoad(byte[] sprites = null)
    {
        s_world = -1;
        s_liveArea = -1;
        Array.Clear(s_dirty);
        ForgetSprites();
        s_stateLoaded = true;
        if (GameHost.PortAdditions && GameHost.InModWorld == null && player_is_indoors == 0 && overworld_area_index < 0x80)
            RestoreSprites(sprites);
        if (!Enabled || player_is_indoors != 0 || overworld_area_index >= 0x80)
            return;
        int area = overworld_area_index;
        BuildWorld(area & 0x40);
        // the state's own map of the area may be from before its borders were mended
        foreach (var (x, y, tile) in OwBorders.Of(area))
            if (s_map[((AreaY(area) >> 4) + y) * kTiles + (AreaX(area) >> 4) + x] == tile)
                Set_dung_bg2(y * 64 + x, tile);
        s_liveArea = area;
        StoreLive();
    }

    // Every area of a world built by the game's own code into dung_bg2 and copied into s_map (dung_bg2 and the area
    // variables put back after).
    private static void BuildWorld(int world)
    {
        OwWalls.Forget();
        s_world = world;
        Array.Clear(s_lists);
        for (int cell = 0; cell < 64; cell++)
            if (Overworld.GameAreaHead(cell) == cell)
                BuildArea(cell | world);
        BuildBanks(world);
    }

    private static readonly byte[] s_saveBg2 = new byte[0x2000];

    private static void BuildArea(int area)
    {
        Buffer.BlockCopy(g_ram, 0x2000, s_saveBg2, 0, 0x2000);
        byte si = g_ram[0x8A], ai = g_ram[0x40A];
        s_building = true;
        try
        {
            g_ram[0x8A] = g_ram[0x40A] = (byte)area;
            Overworld.Overworld_DecompressAndDrawOneQuadrant(0x2000, area);
            Overworld.Overworld_DecompressAndDrawOneQuadrant(0x2040, area + 1);
            Overworld.Overworld_DecompressAndDrawOneQuadrant(0x3000, area + 8);
            Overworld.Overworld_DecompressAndDrawOneQuadrant(0x3040, area + 9);
            OwBorders.Mend(area);
            GameHost.World.OnOverworldDecoded(area);
            Overworld.Overworld_HandleOverlaysAndBombDoors();
            CopyFromBg2(area);
        }
        finally
        {
            s_building = false;
            g_ram[0x8A] = si;
            g_ram[0x40A] = ai;
            Buffer.BlockCopy(s_saveBg2, 0, g_ram, 0x2000, 0x2000);
        }
    }

    // dung_bg2 (64 x 64 map16, the area at its top left) -> the area's part of s_map.
    private static void CopyFromBg2(int area)
    {
        int n = AreaSize(area) >> 4, x0 = AreaX(area) >> 4, y0 = AreaY(area) >> 4;
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
                s_map[(y0 + r) * kTiles + x0 + c] = OwBorders.ShowFromOutside(area, c, r, Get_dung_bg2(r * 64 + c));
    }

    private static void CopyToBg2(int area)
    {
        int n = AreaSize(area) >> 4, x0 = AreaX(area) >> 4, y0 = AreaY(area) >> 4;
        for (int r = 0; r < n; r++)
            for (int c = 0; c < n; c++)
                Set_dung_bg2(r * 64 + c, OwBorders.ShowFromInside(area, c, r, s_map[(y0 + r) * kTiles + x0 + c]));
    }

    // The live area's map (what the game changed: cut bushes, bombed doors...) into s_map.
    private static void StoreLive()
    {
        if (s_liveArea >= 0)
            CopyFromBg2(s_liveArea);
    }

    /// <summary>The map16 at world pixel (wx, wy) of the world Link is in: the live area's from dung_bg2, the others' from the world's map.</summary>
    public static bool TryRead(int wx, int wy, out ushort m16)
    {
        m16 = 0;
        if (s_world < 0 || !Enabled || player_is_indoors != 0 || (uint)wx >= kCells * 512 || (uint)wy >= kCells * 512)
            return false;
        int la = s_liveArea;
        if (la >= 0)
        {
            int ax = wx - AreaX(la), ay = wy - AreaY(la), size = AreaSize(la);
            if ((uint)ax < (uint)size && (uint)ay < (uint)size)
            {
                m16 = Get_dung_bg2((ay >> 4) * 64 + (ax >> 4));
                return true;
            }
        }
        m16 = s_map[(wy >> 4) * kTiles + (wx >> 4)];
        return true;
    }

    /// <summary>The same as the picture shows it: another tile in a few places (<see cref="OwBorders.Picture"/>).</summary>
    public static bool TryReadPicture(int wx, int wy, out ushort m16)
    {
        if (!TryRead(wx, wy, out m16))
            return false;
        if (s_liveArea >= 0)
            m16 = OwBorders.Picture(s_liveArea, wx >> 4, wy >> 4, m16);
        return true;
    }

    /// <summary>A tile lookup of the game's (x in 8-pixel units, y in pixels) past the live area: the world's map (the game's buffer would wrap).</summary>
    public static bool TryReadOutside(int x8, int y, out ushort m16)
    {
        m16 = 0;
        if (!Active || s_liveArea < 0)
            return false;
        int wx = x8 << 3, la = s_liveArea, size = AreaSize(la);
        if ((uint)(wx - AreaX(la)) < (uint)size && (uint)(y - AreaY(la)) < (uint)size)
            return false;
        if (ParallelWorlds.On && IsLeftToTheTransition(la, wx, y))
            return false;
        return TryRead(wx, y, out m16);
    }

    // ---- Parallel Worlds: ground at a border that stops Link ----
    // Some of its areas end in front of a solid row of the next one: its transition carries Link over it. On foot he would stop
    // there, or after a jump down a cliff be shut in. So the transition runs there, and until it does the ground past the border
    // is what the console reads.

    private const int kCarried = 32;   // how far into the next area the transition takes his body

    // The transition slides the view to the next area's edge and ends as it comes to just there: from past it, or from a few
    // pixels beside the edge of the area he leaves, it never would. The view may stand there, as the two areas are one to walk
    // through. It is put back once the screen is dark.

    /// <summary>How far the view is from where the console has it: in the area Link stands in, at the edge he leaves it by.</summary>
    private static (int Dx, int Dy) ToInside(int way, bool isSmall)
    {
        int area = AreaOfCell(overworld_area_index & 0x40, (link_y_coord >> 9 & 7) * 8 + (link_x_coord >> 9 & 7)), size = AreaSize(area);
        // (a maze puts Link and the view one area back as he leaves, off the map from its first column: then an area is where he is)
        int left = isSmall ? link_x_coord & ~511 : AreaX(area), top = isSmall ? link_y_coord & ~511 : AreaY(area);
        if (isSmall) size = 512;
        int right = left + size - 0x100, bottom = top + size - 0xe2;
        return ((way == 2 ? left : way == 3 ? right : Math.Clamp((int)BG2HOFS_copy2, left, right)) - BG2HOFS_copy2,
            (way == 0 ? top : way == 1 ? bottom : Math.Clamp((int)BG2VOFS_copy2, top, bottom)) - BG2VOFS_copy2);
    }

    /// <summary>A transition begins: where the map goes on loading from, as with the view inside Link's area.</summary>
    public static void LoadFromInside(int way)
    {
        if (!Active || !ParallelWorlds.On)
            return;
        var far = ToInside(way, overworld_area_is_big == 0);
        if (far == (0, 0))
            return;
        int area = overworld_area_index;
        map16_load_src_off = (ushort)((BG2VOFS_copy2 + far.Dy - AreaY(area) >> 4) * 0x80 + (BG2HOFS_copy2 + far.Dx - AreaX(area) >> 4) * 2);
        map16_load_var2 = (ushort)(((map16_load_src_off - 0x400) & 0xf80) >> 7);
        map16_load_dst_off = (ushort)(((map16_load_src_off - 0x10) & 0x3e) >> 1);
    }

    /// <summary>The transition's fade is over, Link still in the area he leaves: the view inside it.</summary>
    public static void ViewInside()
    {
        if (!Enabled || !ParallelWorlds.On || GameHost.InModWorld != null || player_is_indoors != 0 || overworld_area_index >= 0x80 || overworld_screen_index >= 0x80)
            return;
        var (dx, dy) = ToInside(overworld_screen_transition, overworld_area_is_big_backup == 0);
        MoveCamera(dx, dy);
        camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low + dx);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_hi + dx);
        camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low + dy);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_hi + dy);
    }

    /// <summary>The ground at (<paramref name="wx"/>, <paramref name="y"/>), past Link's area, is the C's to read.</summary>
    private static bool IsLeftToTheTransition(int area, int wx, int y)
    {
        int cx = wx >> 9, cy = y >> 9;
        if ((uint)cx >= kCells || (uint)cy >= kCells)
            return false;
        if (!LooksAlike(area, AreaOfCell(area & 0x40, cy * 8 + cx)))
            return true;
        int lx = link_x_coord >> 9, ly = link_y_coord >> 9;
        if (Math.Abs(wx - link_x_coord - 8) > kCarried || Math.Abs(y - link_y_coord - 12) > kCarried || (cx != lx) == (cy != ly))
            return false;
        return IsShut(cx - lx, cy - ly);
    }

    /// <summary>Link cannot walk from where he is as far into the cell beside his as the C's transition would take him.</summary>
    private static bool IsShut(int dx, int dy)
    {
        int left = link_x_coord, top = link_y_coord + 8;
        for (int i = 4; i < kCarried; i += 8)
        {
            int x = dx > 0 ? (left | 511) + 1 + i : (left & ~511) - 1 - i, y = dy > 0 ? (link_y_coord | 511) + 1 + i : (link_y_coord & ~511) - 1 - i;
            bool shut = dx != 0 ? Stops(x, top) || Stops(x, top + 7) || Stops(x, top + 15)
                                : Stops(left, y) || Stops(left + 7, y) || Stops(left + 15, y);
            if (shut)
                return true;
        }
        return false;

        static bool Stops(int x, int y)
        {
            if (!TryRead(x, y, out ushort m16))
                return false;
            int tile = Assets.GetAssetU16(Assets.kMap16ToMap8_idx, m16 * 4 | (y & 8) >> 2 | x >> 3 & 1);
            return LinkMoving.KindOf(Assets.GetAssetU8(Assets.kMap8DataToTileAttr_idx, tile & 0x1ff), false) is not (LinkMoving.Kind.Floor or LinkMoving.Kind.Slope or LinkMoving.Kind.Water);
        }
    }

    /// <summary>
    /// What Link walks on at the mouths of the woods' three tunnels, in both worlds: their first 8 pixels are solid, since the
    /// game's transition carried Link over them. These two tiles are nowhere else.
    /// </summary>
    public static byte TunnelAttr(int m16, int wy, byte attr) =>
        m16 is 0x32b or 0x32c && attr == 2 && Active && wy >> 3 == 1024 >> 3 ? (byte)0 : attr;

    // ---- The camera ----

    /// <summary>
    /// Each frame before the camera moves (Module09_00_PlayerControl): the game's camera bounds (ow_scroll_vars0) made
    /// as wide as the cells that look like Link's area allow - along each axis, for the rows / columns the view shows
    /// on the other one, so no cell drawn with the wrong graphics ever shows (a corner one included).
    /// </summary>
    public static void SetCameraBounds()
    {
        OwWalls.Undo();
        if (!Active)
        {
            BackToOneArea();
            return;
        }
        TickMusic();
        OwOverlay.Tick();
        RegrowUnseen();
        LoadNeighbours();
        SetBounds();
    }

    /// <summary>
    /// The same while the screen is still dark, the game having just loaded the place Link comes out at. The game keeps the
    /// view inside the area it loads: stopped against an edge of it, it leaves Link far from the middle, and he would walk
    /// on into the next area with next to nothing to see ahead of him. The view goes on to him as when he walks.
    /// </summary>
    public static void SetCameraAtLoad()
    {
        SetCameraBounds();
        if (!Active)
            return;
        int area = overworld_area_index, last = AreaSize(area);
        int x = link_x_coord + 8, left = AreaX(area), right = left + last - 0x100;
        int y = link_y_coord + 12, top = AreaY(area), bottom = top + last - 0xe2;
        // One way after the other: the columns the view may show depend on its rows, and the reverse.
        Follow(BG2HOFS_copy2 == left && x <= camera_x_coord_scroll_low ? -1 : BG2HOFS_copy2 == right && x >= camera_x_coord_scroll_hi ? 1 : 0, 0);
        Follow(0, BG2VOFS_copy2 == top && y <= camera_y_coord_scroll_low ? -1 : BG2VOFS_copy2 == bottom && y >= camera_y_coord_scroll_hi ? 1 : 0);
        OwWalls.ApplyAtLoad();
    }

    // The game's own camera that way, until Link is in the middle or a bound stops it (never more than half a screen away).
    private static void Follow(int dx, int dy)
    {
        if (dx == 0 && dy == 0)
            return;
        byte vx = link_x_vel, vy = link_y_vel, my = byte_7E069E[0], mx = byte_7E069E[1];
        link_x_vel = (byte)(dx * 127);
        link_y_vel = (byte)(dy * 127);
        Overworld.Overworld_OperateCameraScroll();
        link_x_vel = vx;
        link_y_vel = vy;
        byte_7E069E[0] = my;
        byte_7E069E[1] = mx;
        overworld_screen_trans_dir_bits2 = 0;   // (no row of the map to load: the picture takes them from the world's)
        SetBounds();
    }

    private static void SetBounds()
    {
        int area = overworld_area_index, world = area & 0x40;
        int cx = BG2HOFS_copy2, cy = BG2VOFS_copy2;
        // The rows and columns the SNES screen covers. The wide picture's side and bottom bands need no check: the
        // game stops them at the camera bounds (ZeldaRtl.ComputeSideSpace), which only take cells that look alike.
        int r0 = Math.Max(cy, 0) >> 9, r1 = Math.Min(cy + 0xe1, kCells * 512 - 1) >> 9;
        int c0 = Math.Max(cx, 0) >> 9, c1 = Math.Min(cx + 0xff, kCells * 512 - 1) >> 9;
        bool ColOk(int c) => (uint)c < kCells && CellsOk(world, area, c, c, r0, r1);
        bool RowOk(int r) => (uint)r < kCells && CellsOk(world, area, c0, c1, r, r);
        int ax = AreaX(area) >> 9, ay = AreaY(area) >> 9, an = AreaSize(area) >> 9;
        int left = ax, right = ax + an - 1, top = ay, bottom = ay + an - 1;
        while (ColOk(left - 1)) left--;
        while (ColOk(right + 1)) right++;
        while (RowOk(top - 1)) top--;
        while (RowOk(bottom + 1)) bottom++;
        ushort xs = (ushort)(left * 512), xe = (ushort)((right + 1) * 512 - 0x100);
        ushort ys = (ushort)(top * 512), ye = (ushort)((bottom + 1) * 512 - 0xe2);
        // The game stops the camera when it equals a bound: one outside them (a C transition into an area the view
        // was already past) is brought inside first.
        if (cx < xs) MoveCamera(xs - cx, 0);
        else if (cx > xe) MoveCamera(xe - cx, 0);
        if (cy < ys) MoveCamera(0, ys - cy);
        else if (cy > ye) MoveCamera(0, ye - cy);
        (s_rangeLeft, s_rangeRight, s_rangeTop, s_rangeBottom) = (xs, xe, ys, ye);
        WriteU16(0x600, ys);
        WriteU16(0x602, ye);
        WriteU16(0x604, xs);
        WriteU16(0x606, xe);
    }

    private static int s_rangeLeft, s_rangeRight, s_rangeTop, s_rangeBottom;

    /// <summary>
    /// Where the camera's scroll may be outdoors: the game's bounds, and in the open world those of the land, without the walls the
    /// player's own picture keeps to (<see cref="OwWalls"/>): from farther away both sides of one show.
    /// </summary>
    public static (int Left, int Right, int Top, int Bottom) CameraRange =>
        Active && s_rangeRight != 0 && BG2HOFS_copy2 >= s_rangeLeft && BG2HOFS_copy2 <= s_rangeRight && BG2VOFS_copy2 >= s_rangeTop && BG2VOFS_copy2 <= s_rangeBottom
            ? (s_rangeLeft, s_rangeRight, s_rangeTop, s_rangeBottom)
            : (BitConverter.ToUInt16(g_ram, 0x604), BitConverter.ToUInt16(g_ram, 0x606), BitConverter.ToUInt16(g_ram, 0x600), BitConverter.ToUInt16(g_ram, 0x602));

    /// <summary>After the camera moved: the picture kept from showing two areas across a border Link cannot walk over (<see cref="OwWalls"/>).</summary>
    public static void KeepToWalls()
    {
        if (Active)
            OwWalls.Apply();
    }

    private static bool CellsOk(int world, int area, int c0, int c1, int r0, int r1)
    {
        for (int r = r0; r <= r1; r++)
            for (int c = c0; c <= c1; c++)
                if ((uint)r >= kCells || (uint)c >= kCells || !LooksAlike(area, AreaOfCell(world, r * 8 + c)))
                    return false;
        return true;
    }

    /// <summary>
    /// The highest place of the background behind the Pyramid of Power and Hyrule Castle (BG1's scroll): the top of
    /// their area, where the C's view stops, or the view's own once it goes above it: the sky stays behind the pyramid.
    /// </summary>
    public static ushort SkyTop => Shown && BG2VOFS_copy2 < 0x600 ? BG2VOFS_copy2 : (ushort)0x600;

    private static void MoveCamera(int dx, int dy)
    {
        BG2HOFS_copy2 = (ushort)(BG2HOFS_copy2 + dx);
        BG1HOFS_copy2 = (ushort)(BG1HOFS_copy2 + dx);
        BG2VOFS_copy2 = (ushort)(BG2VOFS_copy2 + dy);
        BG1VOFS_copy2 = (ushort)(BG1VOFS_copy2 + dy);
    }

    // ---- The option turned off on the way ----

    private static bool s_stateLoaded;   // a saved state was loaded: maybe one saved in the open world

    /// <summary>
    /// What the game keeps for the area Link is in is that area's: the camera bounds, the view inside them, the place in
    /// the area's map the next row and column are loaded from (two tiles of play: a turn back may keep them one apart).
    /// </summary>
    public static bool FitsArea() =>
        FitsArea(overworld_area_index, BG2HOFS_copy2, BG2VOFS_copy2, map16_load_src_off)
        && BitConverter.ToUInt16(g_ram, 0x600) == AreaY(overworld_area_index)
        && BitConverter.ToUInt16(g_ram, 0x602) == AreaY(overworld_area_index) + AreaSize(overworld_area_index) - 0xe2
        && BitConverter.ToUInt16(g_ram, 0x604) == AreaX(overworld_area_index)
        && BitConverter.ToUInt16(g_ram, 0x606) == AreaX(overworld_area_index) + AreaSize(overworld_area_index) - 0x100;

    /// <summary>The same for a view at (cx, cy) whose rows and columns load from <paramref name="src"/> (map16_load_src_off).</summary>
    public static bool FitsArea(int area, int cx, int cy, ushort src)
    {
        int x = cx - AreaX(area), y = cy - AreaY(area), size = AreaSize(area);
        if (x < 0 || y < 0 || x > size - 0x100 || y > size - 0xe2)
            return false;
        int row = (short)src >> 7, col = (src & 0x7f) >> 1;
        return Math.Abs(row - (y >> 4)) <= 2 && Math.Abs(col - (x >> 4)) <= 2;
    }

    /// <summary>
    /// The option was turned off while Link was out in the open world, or in a house entered from it (or a state saved
    /// there goes on without it): the view may stand past Link's area, and the tilemap and the place it goes on loading
    /// from may be another area's (the open world draws without them). A transition of the game's slides the view until
    /// it comes to the next area's edge: from past it, it never would. All of it is put back as the game has it for the
    /// area Link is in.
    /// </summary>
    private static void BackToOneArea()
    {
        if (!GameHost.PortAdditions || Enabled || GameHost.InModWorld != null || player_is_indoors != 0 || overworld_area_index >= 0x80)
            return;
        // While Link walks around: only when the world's map was in use up to now, or a state was just loaded.
        bool walking = main_module_index == 9 && submodule_index == 0;
        bool wasOn = s_world >= 0, stateLoaded = s_stateLoaded;
        if (walking)
            s_stateLoaded = false;
        if (walking && !wasOn && !stateLoaded || !wasOn && FitsArea())
            return;

        int area = overworld_area_index;
        if (s_musicIn > 0)
        {
            s_musicIn = 1;   // the song of the area he had just walked into
            TickMusic();
        }
        // The other areas' sprites go (what Link carries or threw, and loot, are his area's now)
        for (int k = 0; k < kSlots; k++)
        {
            if (s_home[k] < 0 || s_home[k] == area || sprite_state[k] is 0 or 10 || sprite_type[k] == 0xec || IsLoot(sprite_type[k]))
                continue;
            s_home[k] = -1;
            sprite_state[k] = 0;
        }
        ForgetSprites();
        Array.Clear(s_dirty);
        s_world = -1;
        s_liveArea = -1;

        // The view: inside the area, where it starts to follow Link moved with it
        int size = AreaSize(area), x0 = AreaX(area), y0 = AreaY(area);
        Overworld.Overworld_SetCameraBoundaries(size > 512 ? 1 : 0, area & 0x3f);
        // (those remembered as he jumped in the water too: drowning puts them back)
        room_scroll_vars_y_vofs1_cached = BitConverter.ToUInt16(g_ram, 0x600);
        room_scroll_vars_y_vofs2_cached = BitConverter.ToUInt16(g_ram, 0x604);
        room_scroll_vars_x_vofs1_cached = BitConverter.ToUInt16(g_ram, 0x608);
        room_scroll_vars_x_vofs2_cached = BitConverter.ToUInt16(g_ram, 0x60c);
        int dx = Math.Clamp((int)BG2HOFS_copy2, x0, x0 + size - 0x100) - BG2HOFS_copy2;
        int dy = Math.Clamp((int)BG2VOFS_copy2, y0, y0 + size - 0xe2) - BG2VOFS_copy2;
        MoveCamera(dx, dy);
        camera_x_coord_scroll_low = (ushort)(camera_x_coord_scroll_low + dx);
        camera_x_coord_scroll_hi = (ushort)(camera_x_coord_scroll_hi + dx);
        camera_y_coord_scroll_low = (ushort)(camera_y_coord_scroll_low + dy);
        camera_y_coord_scroll_hi = (ushort)(camera_y_coord_scroll_hi + dy);

        // Where the map goes on loading from (as LoadOverworldFromDungeon), and the pixels walked since the last row / column
        int x = BG2HOFS_copy2 - x0, y = BG2VOFS_copy2 - y0;
        map16_load_src_off = (ushort)((y >> 4) * 0x80 + (x >> 4) * 2);
        map16_load_var2 = (ushort)(((map16_load_src_off - 0x400) & 0xf80) >> 7);
        map16_load_dst_off = (ushort)(((map16_load_src_off - 0x10) & 0x3e) >> 1);
        overworld_unk1 = (ushort)(y & 15);
        overworld_unk1_neg = (ushort)-(y & 15);
        overworld_unk3 = (ushort)(x & 15);
        overworld_unk3_neg = (ushort)-(x & 15);
        overworld_screen_trans_dir_bits2 = 0;

        // The area's tilemap drawn again, at once (the screen stays lit)
        byte sub = submodule_index, light = INIDISP_copy, nmi = nmi_subroutine_index, hold = nmi_disable_core_updates;
        Overworld.Overworld_LoadAmbientOverlayFalse();
        Nmi.NMI_UpdateSubscreenOverlay();
        submodule_index = sub;
        INIDISP_copy = light;
        nmi_subroutine_index = nmi;
        nmi_disable_core_updates = hold;
    }

    private static void WriteU16(int a, ushort v)
    {
        g_ram[a] = (byte)v;
        g_ram[a + 1] = (byte)(v >> 8);
    }

    // ---- Enemies ----

    /// <summary>
    /// A sprite at screen offset (rx, ry) from the BG2 scroll is out of Link's sight: past the visible picture (its
    /// wide bands <paramref name="xl"/> / <paramref name="xr"/> / <paramref name="yt"/> / <paramref name="yb"/>
    /// included) by more than a sprite's size.
    /// </summary>
    public static bool OffView(int rx, int ry, int xl, int xr, int yt, int yb) =>
        rx < -xl - 0x20 || rx >= 0x100 + xr + 0x10 || ry < -yt - 0x20 || ry >= 0xe0 + yb + 0x10;

    // Which of an area's sprites are loaded (the game's overworld_sprite_was_loaded, 0x200 bytes, for the area Link is
    // in) kept for the areas he left while their sprites may still be there (frozen out of the view), and the area a
    // live sprite came from when it is not Link's (-1: Link's, the game's table).
    private const int kLoadedBytes = 0x200;
    private static readonly byte[][] s_loadedOf = new byte[128][];
    private static readonly int[] s_home = NewHomes();

    private const int kSlots = 256;   // the game's 16 and the extra ones (ExtSpriteSlots)
    private static int SlotEnd => ExtSpriteSlots.First + ExtSpriteSlots.Count;

    private static int[] NewHomes()
    {
        var a = new int[kSlots];
        Array.Fill(a, -1);
        return a;
    }

    /// <summary>
    /// The area sprite <paramref name="k"/> belongs to, what it asks and keeps done being in that area's flags: Link's, but for one of a
    /// neighbour in the picture. Its code is the C's, which takes Link's area as its own.
    /// </summary>
    internal static byte AreaOf(int k) => Active && (uint)k < kSlots && s_home[k] >= 0 ? (byte)s_home[k] : (byte)overworld_screen_index;

    private static void ForgetSprites()
    {
        Array.Clear(s_loadedOf);
        Array.Fill(s_home, -1);
    }

    /// <summary>
    /// For a saved state: the area of each slot's sprite (2 bytes a slot, 0xffff: Link's area), then the kept tables, each
    /// after its area's number. Null when every sprite is of Link's area.
    /// </summary>
    public static byte[] SaveSprites()
    {
        if (!Active)
            return null;
        using var m = new System.IO.MemoryStream();
        foreach (int home in s_home)
        {
            m.WriteByte((byte)home);
            m.WriteByte((byte)(home >> 8));
        }
        bool any = Array.Exists(s_home, h => h >= 0);
        for (int area = 0; area < s_loadedOf.Length; area++)
            if (s_loadedOf[area] is { } table && Array.Exists(table, b => b != 0))
            {
                m.WriteByte((byte)area);
                m.Write(table, 0, kLoadedBytes);
                any = true;
            }
        return any ? m.ToArray() : null;
    }

    // Without it the sprites of the areas around, which are in the state, would be loaded again next to themselves.
    private static void RestoreSprites(byte[] a)
    {
        const int homes = kSlots * 2, part = 1 + kLoadedBytes;
        if (a != null && a.Length >= homes && (a.Length - homes) % part == 0)
        {
            for (int k = 0; k < kSlots; k++)
                s_home[k] = BitConverter.ToInt16(a, k * 2) is var h && h is >= 0 and < 128 ? h : -1;
            for (int at = homes; at < a.Length; at += part)
                s_loadedOf[a[at] & 0x7f] = a[(at + 1)..(at + part)];
            return;
        }
        // An older state (or one with no such sprite): a sprite is of the area whose list has it, the nearest one it could
        // have left from (it may have walked over a border since).
        int live = overworld_area_index, world = live & 0x40;
        Array.Clear(s_lists);
        for (int k = 0; k < SlotEnd; k++)
        {
            ushort blk = sprite_N_word[k];
            if (sprite_state[k] == 0 || blk == 0xffff || k >= ExtSpriteSlots.First && ExtSpriteSlots.IsGame[k] == 0)
                continue;
            int x = Sprite.Sprite_GetX(k), y = Sprite.Sprite_GetY(k), home = live, nearest = int.MaxValue;
            for (int cell = 0; cell < kCells * kCells; cell++)
            {
                int area = cell | world;
                if (Overworld.GameAreaHead(cell) != cell || !LooksAlike(live, area))
                    continue;
                foreach (var s in ListOf(area))
                    if (s.Blk == blk && s.Type == sprite_type[k] && Math.Abs(s.X - x) + Math.Abs(s.Y - y) is var far && far < nearest)
                        (home, nearest) = (area, far);
            }
            if (home == live)
                continue;
            s_home[k] = home;
            (s_loadedOf[home & 0x7f] ??= new byte[kLoadedBytes])[blk >> 3] |= (byte)(0x80 >> (blk & 7));
        }
    }

    /// <summary>Overworld_LoadProximaSpriteIfAlive put an area sprite in slot <paramref name="k"/>: it is Link's area's.</summary>
    public static void OnSpriteLoaded(int k)
    {
        if ((uint)k < kSlots)
            s_home[k] = -1;
    }

    /// <summary>
    /// Sprite_KillSelf for a sprite of an area Link left (open world): its loaded flag cleared in that area's kept table,
    /// not in the game's (Link's area's). True when done so.
    /// </summary>
    public static bool UnloadElsewhere(int k, ushort blk)
    {
        if ((uint)k >= kSlots || s_home[k] < 0)
            return false;
        int home = s_home[k];
        s_home[k] = -1;
        if (blk != 0xffff && s_loadedOf[home] is { } t && (blk >> 3) < kLoadedBytes)
            t[blk >> 3] &= (byte)~(0x80 >> (blk & 7));
        return true;
    }

    // The sprites when Link walks from area `from` into `to`: `from`'s table kept, the sprites of areas `to` cannot see
    // removed (they come back fresh, as the C's do), `to`'s table put back as it was left, then its sprites loaded.
    private static void SwitchSprites(int from, int to)
    {
        if (from >= 0)
            Buffer.BlockCopy(g_ram, overworld_sprite_was_loaded_offset, s_loadedOf[from & 0x7f] ??= new byte[kLoadedBytes], 0, kLoadedBytes);
        for (int k = 0; k < SlotEnd; k++)
        {
            if (k == 16)
                k = ExtSpriteSlots.First;
            if (k >= SlotEnd)
                break;
            if (sprite_state[k] == 0 || sprite_type[k] == 0x6c)
            {
                s_home[k] = -1;   // (the mirror's portal belongs to no area)
                continue;
            }
            if (s_home[k] < 0)
                s_home[k] = from;   // (a sprite the game spawned - a drop, a soldier called in - is its area's too)
            // The game's sprites live in their area only (their code takes Link's area as theirs: a race's judge, a
            // villager...): those of other areas out of the view go (they come back fresh, as the C's do when Link comes
            // back); those in the view go on (nothing vanishes before Link's eyes).
            if (s_home[k] != to && !InView(Sprite.Sprite_GetX(k), Sprite.Sprite_GetY(k)))
            {
                UnloadElsewhere(k, sprite_N_word[k]);
                sprite_state[k] = 0;
            }
        }
        if (s_loadedOf[to & 0x7f] is { } kept)
            Buffer.BlockCopy(kept, 0, g_ram, overworld_sprite_was_loaded_offset, kLoadedBytes);
        else
            Array.Clear(g_ram, overworld_sprite_was_loaded_offset, kLoadedBytes);
        for (int k = 0; k < kSlots; k++)
            if (s_home[k] == to)
                s_home[k] = -1;   // back in their area: the game's table is theirs again
        // The list of where the area's sprites stand, emptied first as Sprite_ResetAll_noDisable does (else the area
        // left's would be loaded again as the new one's, at the same places in it); the count it keeps too.
        Array.Clear(g_ram, sprite_where_in_overworld_offset, 0x1000);
        byte_7E0FFD = 0;
        Sprite.Overworld_LoadSprites();
        Sprite.Sprite_ActivateAllProxima();
    }

    // An area out of the view again: its kept table and its frozen sprites go (fresh when Link comes back).
    private static void ForgetArea(int area)
    {
        s_loadedOf[area & 0x7f] = null;
        for (int k = 0; k < kSlots; k++)
        {
            if (s_home[k] != area)
                continue;
            if (sprite_state[k] != 0 && InView(Sprite.Sprite_GetX(k), Sprite.Sprite_GetY(k)))
                continue;   // one that followed Link into the view stays (its flag in a table no longer kept)
            s_home[k] = -1;
            sprite_state[k] = 0;
        }
    }

    /// <summary>
    /// A sprite of another area than Link's that is that area's own thing: something to take (a heart piece, a mushroom, a key),
    /// the way in behind the waterfall, what is pulled or struck. It is drawn, its code held as the game holds every sprite during
    /// its own transitions (flag_unk1): it reads and writes what the game keeps of Link's area, so nothing of it happens while Link
    /// is in another one. Everything else lives as Link's area's do: people, enemies and what they shoot (an arrow stopped in
    /// the air would hurt Link there for ever), animals, a chimney's smoke, what an enemy dropped, what Link carries or threw.
    /// </summary>
    public static bool HeldForeign(int k)
    {
        if (!Active || (uint)k >= kSlots || s_home[k] < 0 || s_home[k] == s_liveArea || sprite_state[k] is 0 or 10)   // (10: carried)
            return false;
        return sprite_type[k] is >= 0xe4 and <= 0xeb or 0x37 or >= 0x04 and <= 0x07 or 0x1c or 0x1e;
    }

    /// <summary>Two slots' sprites exchanged (ExtSpriteSlots.SwapSlots): each keeps its area.</summary>
    internal static void SlotsSwapped(int a, int b)
    {
        if ((uint)a < kSlots && (uint)b < kSlots)
            (s_home[a], s_home[b]) = (s_home[b], s_home[a]);
    }

    /// <summary>
    /// After a slot's turn: empty again, it is no area's. What takes it next (the stone Link lifts, a soldier called in)
    /// is of Link's area, not of the one the last sprite came from: held as that area's own things are (<see cref="HeldForeign"/>),
    /// a prize could never be taken, nor a big stone thrown.
    /// </summary>
    public static void ForgetIfGone(int k)
    {
        if ((uint)k < kSlots && sprite_state[k] == 0)
            s_home[k] = -1;
    }

    /// <summary>For the tests: a sprite's area (-1: Link's) and whether it draws with its area's bank.</summary>
    public static string Describe(int k) =>
        (uint)k < kSlots ? $"home {s_home[k]:x} n {sprite_N_word[k]:x} bank {(SpriteBank(k) != null ? "yes" : "no")} gfx {(s_home[k] >= 0 ? Get_overworld_sprite_gfx(s_home[k]) : sprite_graphics_index):x}/{sprite_graphics_index:x}" : "";

    // A world place in the visible picture (its wide bands too) or near it.
    private static bool InView(int x, int y)
    {
        var (x0, x1, y0, y1) = Seen();
        return x >= x0 - 0x40 && x < x1 + 0x40 && y >= y0 - 0x40 && y < y1 + 0x40;
    }

    // What the picture can show, its wide bands too (a larger one, a mod's camera farther away: as many rows above).
    private static (int X0, int X1, int Y0, int Y1) Seen()
    {
        if (Partners.Seen is { } all)
            return (all.Left, all.Right, all.Top, all.Bottom);   // (several players: all their views)
        var ppu = ZeldaRtl.Env.ppu;
        int wide = ppu != null ? ppu.extraLeftRight : 0, tall = ppu != null ? ppu.extraBottomMax : 0;
        return (BG2HOFS_copy2 - wide, BG2HOFS_copy2 + 256 + wide, BG2VOFS_copy2 - (ppu is { Grown: true } ? tall : 0), BG2VOFS_copy2 + 224 + tall);
    }

    // Two areas within a cell of each other (sideways or diagonally) that may show together.
    private static bool Near(int a, int b)
    {
        if (!LooksAlike(a, b))
            return false;
        int ax0 = AreaX(a), ay0 = AreaY(a), ax1 = ax0 + AreaSize(a), ay1 = ay0 + AreaSize(a);
        int bx0 = AreaX(b), by0 = AreaY(b), bx1 = bx0 + AreaSize(b), by1 = by0 + AreaSize(b);
        return bx0 <= ax1 && bx1 >= ax0 && by0 <= ay1 && by1 >= ay0;
    }

    /// <summary>The API's extra sprite slot for one of the game's types (ModSpriteRunner.AllocGameSlot), null without it.</summary>
    public static Func<int> AllocExtSlot;

    /// <summary>Overworld_AllocSprite found no free slot of the game's 16: an extra one (the open world has no 16-sprite limit).</summary>
    public static int AllocBeyond16() => Active && AllocExtSlot != null ? AllocExtSlot() : -1;

    // ---- The neighbours' sprites ----
    // The game keeps the sprite list of Link's area only (sprite_where_in_overworld). The areas the view reaches into
    // have theirs read here (the same data, Overworld_LoadSprites' way), and a sprite of theirs comes in as Link's
    // area's do, when the view nears its place (Sprite_Overworld_ProximityMotivatedLoad's margins), its loaded flag in
    // that area's kept table.

    private static readonly (ushort Blk, int X, int Y, byte Type)[][] s_lists = new (ushort, int, int, byte)[128][];

    private static (ushort Blk, int X, int Y, byte Type)[] ListOf(int area)
    {
        if (s_lists[area & 0x7f] is { } known)
            return known;
        var list = new System.Collections.Generic.List<(ushort, int, int, byte)>();
        byte[] src = Assets.GetAssetPtr(Assets.kOverworldSprites_idx);
        int p = Overworld.GetOverworldSpritePtr(area);
        for (; src[p] != 0xff; p += 3)
        {
            byte ty = src[p], tx = src[p + 1], type = src[p + 2];
            if (type >= 0xf3 || GameHost.World.HidesGameSprite(area, tx, ty))
                continue;   // overlords come with Link's area only; a sprite a mod took away
            ushort blk = (ushort)(((tx >> 4) + ((ty >> 4) << 2)) << 8 | (tx & 0xf) | (ty & 0xf) << 4);
            list.Add((blk, AreaX(area) + tx * 16, AreaY(area) + ty * 16, type));
        }
        if (GameHost.World.ExtraSpritesIn(area) is { } extra)
            foreach (var (px, py, pt) in extra)
            {
                if (pt >= 0xf3)
                    continue;
                ushort blk = (ushort)(((px >> 4) + ((py >> 4) << 2)) << 8 | (px & 0xf) | (py & 0xf) << 4);
                list.Add((blk, AreaX(area) + px * 16, AreaY(area) + py * 16, (byte)pt));
            }
        return s_lists[area & 0x7f] = list.ToArray();
    }

    private static void LoadNeighbours()
    {
        int live = s_liveArea, world = live & 0x40;
        var (vx0, vx1, vy0, vy1) = Seen();
        (vx0, vx1, vy0, vy1) = (vx0 - 0x30, vx1 + 0x30, vy0 - 0x30, vy1 + 0x30);
        var seen = new System.Collections.Generic.HashSet<int>();
        for (int cy = Math.Max(vy0, 0) >> 9; cy <= Math.Min(vy1, kCells * 512 - 1) >> 9; cy++)
            for (int cx = Math.Max(vx0, 0) >> 9; cx <= Math.Min(vx1, kCells * 512 - 1) >> 9; cx++)
            {
                int area = AreaOfCell(world, cy * 8 + cx);
                if (area == live || !LooksAlike(live, area) || !seen.Add(area))
                    continue;
                var table = s_loadedOf[area & 0x7f] ??= new byte[kLoadedBytes];
                foreach (var (blk, x, y, type) in ListOf(area))
                {
                    if (x < vx0 || x >= vx1 || y < vy0 || y >= vy1)
                        continue;
                    byte mask = (byte)(0x80 >> (blk & 7));
                    if ((table[blk >> 3] & mask) != 0 || !GameHost.World.SpriteLoadsNow(type, x, y))
                        continue;
                    int k = Sprite.AllocAreaSprite((byte)(type + 1));
                    if (k < 0)
                        return;
                    table[blk >> 3] |= mask;
                    s_home[k] = area;
                    sprite_N_word[k] = blk;
                    sprite_type[k] = type;
                    sprite_state[k] = 8;
                    sprite_x_lo[k] = (byte)x;
                    sprite_x_hi[k] = (byte)(x >> 8);
                    sprite_y_lo[k] = (byte)y;
                    sprite_y_hi[k] = (byte)(y >> 8);
                    sprite_floor[k] = 0;
                    sprite_subtype[k] = 0;
                    sprite_die_action[k] = 0;
                }
            }
    }

    // ---- The areas' graphics (the PPU's banks) ----

    private static readonly Triforge.Snes.Ppu.AreaBank[] s_banks = new Triforge.Snes.Ppu.AreaBank[64];
    private static byte[] s_ramCopy = Array.Empty<byte>();
    /// <summary>The game's memory as it was while the areas around were last drawn; null: none drawn yet.</summary>
    internal static byte[] RamCopy => s_ramCopy.Length == 0 ? null : s_ramCopy;
    private static readonly ushort[] s_spriteColors = new ushort[128];   // the sprites' colors the banks' rows were made with
    private static bool s_newBanks;

    // An area's background tiles, sprite set and colors, as the game loads them when Link enters it (its own code run
    // on the RAM, the RAM put back after; the video memory is not touched).
    private static Triforge.Snes.Ppu.AreaBank BuildBank(int area)
    {
        if (s_ramCopy.Length != g_ram.Length)
            s_ramCopy = new byte[g_ram.Length];
        Buffer.BlockCopy(g_ram, 0, s_ramCopy, 0, g_ram.Length);
        var bank = new Triforge.Snes.Ppu.AreaBank();
        try
        {
            g_ram[0x8A] = g_ram[0x40A] = (byte)area;
            Overworld.Overworld_LoadGFXAndScreenSize();
            // What the area's set leaves (its 0s) is its world's, never what is in memory: the world is built while the
            // mirror, a portal or Agahnim takes Link there, with the other world's or a room's graphics still in it
            // (Beardmo: past a border, the trees and the enemies were those of the other world).
            LoadGfx.LoadMainAuxGFX();
            LoadGfx.LoadTransAuxGFX();
            LoadGfx.PrepTransAuxGfx();
            for (int i = 0; i < Triforge.Snes.Ppu.AreaBank.BgWords; i++)
                bank.BgChars[i] = (ushort)(g_ram[0x10000 + i * 2] | g_ram[0x10001 + i * 2] << 8);
            LoadGfx.LoadNewSpriteGFXSet();
            for (int i = 0; i < Triforge.Snes.Ppu.AreaBank.ObjWords; i++)
                bank.ObjChars[i] = (ushort)(g_ram[0x10000 + i * 2] | g_ram[0x10001 + i * 2] << 8);
            bank.ObjLeft = LoadGfx.SpriteSheetsLeft(sprite_graphics_index);
            // The colors the area's palettes leave (the C keeps those of the area before: kOwBgPalInfo's -1) are
            // marked: they follow the game's own (Ppu.AreaBank.Kept on the ground, FollowSpriteColors)
            for (int i = 0; i < 256; i++)
                Set_aux_palette_buffer(i, 0xffff);
            Overworld.LoadOwnPalettes(Overworld.BgPaletteOf(area), Get_overworld_sprite_palettes(area));
            for (int i = 0; i < 256; i++)
            {
                ushort v = Get_aux_palette_buffer(i);
                bank.Kept[i] = v == 0xffff;
                bank.Colors[i] = (ushort)((bank.Kept[i] ? BitConverter.ToUInt16(s_ramCopy, 0xC300 + i * 2) : v) & 0x7fff);
            }
        }
        finally
        {
            Buffer.BlockCopy(s_ramCopy, 0, g_ram, 0, g_ram.Length);
        }
        return bank;
    }

    // Banks by what makes them (the world, the aux tiles, the background colors, the sprite set and colors): areas that
    // share them share one, kept from one area load to the next.
    private static readonly System.Collections.Generic.Dictionary<(int, int, int, int, int), Triforge.Snes.Ppu.AreaBank> s_bankCache = new();

    private static void BuildBanks(int world)
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        int built = 0;
        for (int cell = 0; cell < 64; cell++)
        {
            if (Overworld.GameAreaHead(cell) != cell)
                continue;
            int area = cell | world;
            var key = (world, (int)Overworld.AuxThemeOf(area), (int)Overworld.BgPaletteOf(area), (int)Get_overworld_sprite_gfx(area), (int)Get_overworld_sprite_palettes(area));
            if (!s_bankCache.TryGetValue(key, out var bank))
            {
                s_bankCache[key] = bank = BuildBank(area);
                built++;
            }
            s_banks[cell] = bank;
        }
        s_sharedWith = null;
        s_newBanks = true;
        if (built != 0)
            Triforge.Diagnostics.GameLog.Log($"openworld: {built} area banks made in {sw.ElapsedMilliseconds} ms");
    }

    /// <summary>
    /// A state put back (<see cref="PortState"/>, the game's memory before it): the areas' pictures are not in it. They are
    /// taken again for its world (made if they never were), and its sprites of other areas draw with them.
    /// </summary>
    internal static void AfterRestore()
    {
        if (s_world >= 0)
            BuildBanks(s_world);
        ExtSpriteSlots.TakeBanks();
    }

    /// <summary>The PPU's bank for the BG2 tile at a world place: null in Link's area (the video memory's), else its area's.</summary>
    public static Triforge.Snes.Ppu.AreaBank BankAt(int wx, int wy)
    {
        if (s_world < 0 || (uint)wx >= kCells * 512 || (uint)wy >= kCells * 512)
            return null;
        int area = AreaOfCell(s_world, (wy >> 9) * 8 + (wx >> 9));
        return area == s_liveArea && WoodsBlendAt(wx, wy) == 0 ? null : s_banks[area & 0x3f];
    }

    private static bool SameSpriteSet(int a, int b) =>
        Get_overworld_sprite_gfx(a) == Get_overworld_sprite_gfx(b) && Get_overworld_sprite_palettes(a) == Get_overworld_sprite_palettes(b);

    /// <summary>The bank a sprite draws with: its area's when that area's sprite set is not the one in video memory, else null.</summary>
    public static Triforge.Snes.Ppu.AreaBank SpriteBank(int k)
    {
        if (!Shown || (uint)k >= kSlots || s_home[k] < 0 || s_world < 0 || sprite_state[k] == 0)
            return null;
        int home = s_home[k];
        int loaded = Active ? sprite_graphics_index : Get_overworld_sprite_gfx(s_liveArea);   // (the mirror: the index is the other world's already)
        if (Get_overworld_sprite_gfx(home) == loaded && Get_overworld_sprite_palettes(home) == Get_overworld_sprite_palettes(s_visitFrom >= 0 ? s_visitFrom : s_liveArea))
            return null;   // its sprite set is the one in video memory
        return s_banks[home & 0x3f];
    }

    private static readonly Triforge.Snes.Ppu.BankSource s_bankSource = BankAt;
    private static readonly Triforge.Snes.Ppu.BankBlendSource s_bankBlend = BankBlendAt;

    // The band past Link's area where a neighbour's ground goes from the colors the game shows (Link's area's, as the C
    // draws the next area while it slides) to its own: no hard line where two areas' colors meet. Only the pictures both
    // areas have (Ppu.AreaBank.Shared).
    private const int kBlendBand = 128;

    /// <summary>How much the ground at a world place takes the colors of Link's area (0-256): all at its border, none past the band.</summary>
    public static int BankBlendAt(int wx, int wy)
    {
        if (s_liveArea < 0)
            return 0;
        if (WoodsBlendAt(wx, wy) is > 0 and int woods)
            return -woods;
        int cell = s_liveArea & 0x3f, size = AreaSize(s_liveArea);
        int x0 = (cell & 7) * 512, y0 = (cell >> 3) * 512;
        int d = Math.Max(Math.Max(x0 - wx, wx - (x0 + size - 1)), Math.Max(y0 - wy, wy - (y0 + size - 1)));
        return d >= kBlendBand ? 0 : d <= 0 ? 256 : 256 - d * 256 / kBlendBand;
    }

    private static Triforge.Snes.Ppu.AreaBank s_sharedWith;   // the bank of Link's area the others' Shared are for

    // The palettes the trees and the ground under them have in the Skull Woods, and in the Dark World around them.
    public const int kSkullWoodsRow = 7, kDarkWorldRow = 4;

    // How much a place beside the Skull Woods' border takes of the colors across it (0-256): half at the border, on both sides.
    private static int WoodsBlendAt(int wx, int wy)
    {
        const int kWoods = 1024;
        if (s_world != 0x40 || s_banks[0] == null || s_banks[2] == null || ParallelWorlds.On)
            return 0;
        int d = Math.Max(wx, wy) - kWoods;
        d = d >= 0 ? d : -d - 1;
        return d >= kBlendBand ? 0 : 128 - d * 128 / kBlendBand;
    }

    /// <summary>A tree's tilemap entry for a world place: in the Skull Woods with the palette the trees have there.</summary>
    public static int TreeEntry(int entry, int wx, int wy) =>
        s_world == 0x40 && !ParallelWorlds.On && wx < 1024 && wy < 1024 && (entry >> 10 & 7) == kDarkWorldRow ? entry & ~0x1c00 | kSkullWoodsRow << 10 : entry;

    // The Skull Woods' trees and those around them: the same pictures in two palettes.
    private static void FindWoodsTiles()
    {
        var skull = s_world == 0x40 ? s_banks[0] : null;
        var outside = skull != null ? s_banks[2] : null;
        foreach (var bank in s_banks)
        {
            if (bank == null)
                continue;
            bank.Next = bank == skull ? outside : skull;
            bank.NextRows[kSkullWoodsRow] = bank == skull ? kDarkWorldRow : kSkullWoodsRow;
            bank.NextRows[kDarkWorldRow] = bank != skull && skull != null ? kSkullWoodsRow : kDarkWorldRow;
            for (int t = 0; t < bank.SharedWithNext.Length; t++)
                bank.SharedWithNext[t] = bank.Next != null && bank.BgChars.AsSpan(t * 16, 16).SequenceEqual(bank.Next.BgChars.AsSpan(t * 16, 16));
        }
    }

    private static void FindSharedTiles(Triforge.Snes.Ppu.AreaBank live)
    {
        if (live == s_sharedWith)
            return;
        s_sharedWith = live;
        FindWoodsTiles();
        foreach (var bank in s_banks)
            if (bank != null)
                for (int t = 0; t < bank.Shared.Length; t++)
                    bank.Shared[t] = bank.BgChars.AsSpan(t * 16, 16).SequenceEqual(live.BgChars.AsSpan(t * 16, 16));
    }

    // The sprites' colors an area does not set (those its whole world shares, Link's) are the game's present ones, before
    // its fades: when the banks were made, the mirror was perhaps still showing the other world's.
    private static void FollowSpriteColors()
    {
        var now = PaletteFade.Wanted[0x80..];
        if (!s_newBanks && now.SequenceEqual(s_spriteColors))
            return;
        s_newBanks = false;
        now.CopyTo(s_spriteColors);
        foreach (var bank in s_banks)
        {
            if (bank == null)
                continue;
            for (int i = 0; i < 128; i++)
                if (bank.Kept[0x80 + i])
                    bank.Colors[0x80 + i] = now[i];
            bank.MakeRows();
        }
    }

    /// <summary>
    /// Before the PPU draws (OwExtTilemap.BeginFrame): the neighbours drawn with their own graphics. Their colors follow
    /// what the game does to its own this frame (a fade, a mod's tint): PaletteFade.
    /// </summary>
    public static void BeforeDraw(Triforge.Snes.Ppu ppu)
    {
        bool on = Shown && s_liveArea >= 0 && s_banks[s_liveArea & 0x3f] != null;
        if (on)
        {
            FindSharedTiles(s_banks[s_liveArea & 0x3f]);
            FollowSpriteColors();
            foreach (var bank in s_banks)
                if (bank != null)
                    bank.IsLive = bank == s_banks[s_liveArea & 0x3f];
        }
        ppu.extBankSource = on ? s_bankSource : null;
        ppu.extBankBlend = on ? s_bankBlend : null;
        // The pyramid's area shows its sky where its map has nothing, its neighbours the ground's color. The game does one
        // of the two for the whole picture, by the area Link is in: the other one here.
        ppu.extBankGround = on && s_liveArea == kPyramid && !ParallelWorlds.On
            ? GameHost.World.GroundColor(VersionTables.Word("kSetFixedCol_Dark", 0x2A32)) : -1;
        ppu.extSkyBank = null;   // (in the game's own world a river shows there instead: OwBorders.ShowSky)
        if (on && OwLayout.Custom && s_liveArea != kPyramid && LooksAlike(s_liveArea, kPyramid) && (byte)overlay_index == 0x96)
        {
            // the view as this picture shows it (between two frames of the game: the smooth motion's)
            int x = BG2HOFS_copy2 + ((ppu.bgLayer[1].hScroll - BG2HOFS_copy2 << 22) >> 22);
            int y = BG2VOFS_copy2 + ((ppu.bgLayer[1].vScroll - BG2VOFS_copy2 << 22) >> 22);
            ppu.extSkyBank = s_banks[kPyramid & 0x3f];
            ppu.extSkyLeft = AreaX(kPyramid);
            ppu.extSkyTop = AreaY(kPyramid);
            ppu.extSkySize = AreaSize(kPyramid);
            // (as Overworld_SetFixedColAndScroll places it for the view, and above the area's top as SkyTop)
            ppu.extSkyX = x - (x - 0x778 >> 1);
            ppu.extSkyY = y < 0x600 ? y : Math.Min(0x600 + (y - 0x600 >> 1), 0x6c0);
        }
        OwBlends.BeforeDraw(ppu, on);   // (after the banks: it takes its colors from them)
        OwOverlay.BeforeDraw(ppu, on, s_banks[0], s_banks[0x30]);
    }

    private const int kPyramid = 0x5b;

    /// <summary>What enemies, bushes and pots drop (hearts, rupees, bombs, magic, arrows, a fairy): their time runs on off the view.</summary>
    public static bool IsLoot(byte type) => type >= 0xd8 && type <= 0xe3;

    /// <summary>
    /// The man of the digging game while it is played: he ends it once the time is up, wherever Link digs (the C has him
    /// active on the whole field, 80 pixels under the picture included).
    /// </summary>
    public static bool KeepsTheTime(int k) => is_archer_or_shovel_game == 1 && sprite_type[k] == 0xd5;

    // ---- Crossing a border ----

    /// <summary>
    /// OverworldHandleTransitions' start: Link stands in a cell of another area that looks like his: the area changes
    /// with no transition (true: nothing more to do this frame).
    /// </summary>
    public static bool HandleTransitions()
    {
        if (!Active)
            return false;
        // The cell the game takes as Link's (current_area_of_player: his top left), so its edge test and this agree.
        int cx = link_x_coord >> 9, cy = link_y_coord >> 9;
        if ((uint)cx >= kCells || (uint)cy >= kCells)
            return false;
        int area = overworld_area_index, to = AreaOfCell(area & 0x40, cy * 8 + cx);
        if (to == area || !LooksAlike(area, to))
            return false;
        if (Partners.OthersTurn)
            return true;   // (another player walks on: the game's area stays the followed one's, Visits)
        SwitchArea(to);
        return true;
    }

    /// <summary>The area Link has just walked on into with no transition (-1: none; whoever acts on it puts it back).</summary>
    public static int WalkedInto = -1;

    /// <summary>OverworldHandleTransitions' edge test toward <paramref name="pushedCell"/>: no C transition into an area that looks alike (Link walks on into it).</summary>
    public static bool OpenToward(int pushedCell)
    {
        if (!Active)
            return false;
        int area = overworld_area_index, to = AreaOfCell(area & 0x40, pushedCell & 0x3f);
        if (to == area)
            return true;   // never a transition into the area Link is in
        if (!LooksAlike(area, to))
            return false;
        int cell = (link_y_coord >> 9) * 8 + (link_x_coord >> 9), step = pushedCell - cell;
        return !ParallelWorlds.On || !IsShut(step is 1 or -1 ? step : 0, step is 8 or -8 ? step / 8 : 0);
    }

    /// <summary>
    /// Link walked into area <paramref name="to"/>: what the C's transition sets (OverworldHandleTransitions,
    /// Module09_LoadAuxGFX, the NMI's tile uploads, Module09_LoadNewMapAndGFX, Module09_LoadNewSprites,
    /// Overworld_FinalizeEntryOntoScreen), done at once with Link going on and the view where it is.
    /// </summary>
    private static void SwitchArea(int to)
    {
        int from = s_liveArea;
        CrossedTo = to;
        StoreLive();
        s_dirty[s_liveArea & 0x3f] = true;   // its changes stay while it shows; regrown once out of the view
        // Not Dungeon_ResetTorchBackgroundAndPlayerInner, which the C's transition begins with: Link walks on, so his
        // dash, his bombs, his boomerang, his block... go on with him. Only what belongs to the area left ends.
        is_archer_or_shovel_game = 0;
        tagalong_event_flags = 0;
        word_7E04C8 = 0;   // (Module09_LoadNewMapAndGFX's) the hammer pegs' count: after a wrong one, Turtle Rock never opened again
        // (OverworldScrollTransition's) what waits for Link to have been elsewhere: the witch's powder, the smiths' sword, the maze race
        flag_overworld_area_did_change = 1;
        if (GameFaults.Corrected(GameFaults.RaceSharesItsFlag)) SpriteMain.RaceLeft = 1;
        WalkedInto = to;
        byte oldScreen = (byte)overworld_screen_index;
        if (oldScreen == 0x2a)
            sound_effect_ambient = 0x80;
        g_ram[0x8A] = (byte)to;    // BYTE(overworld_screen_index)
        g_ram[0x40A] = (byte)to;   // BYTE(overworld_area_index)
        // The woods are entered and left by the C's other transition (the picture breaks up), which has rules of its own for the music.
        bool byWoods = (oldScreen & 0x3f) == 0 || (to & 0x3f) == 0;
        if (Overworld.MusicByRules)   // (a version with no song list, or a mod that chooses by the place)
        {
            Overworld.OverworldTransition_SongByRules(oldScreen, (byte)to);
            if (byWoods)
                Overworld.MosaicTransition_FadeSongByRules(always: true);
            if (byWoods || music_control == 0xf1)
                (s_musicIn, s_songByWoods) = (kSongLeaves, byWoods);
        }
        else
        {
            byte music = Get_overworld_music(to);
            bool hears = !GameHost.IsBunnyWorld(savegame_is_darkworld != 0) || GameHost.StoryAnswer(GameHost.kStoryMoonPearl, link_item_moon_pearl != 0);
            if (hears && (music & 0xf0) == 0)
                sound_effect_ambient = 5;
            if ((hears || byWoods) && !Audio.ZeldaIsPlayingMusicTrack((byte)(music & 0xf)))
            {
                music_control = 0xf1;
                s_musicIn = kSongLeaves;
            }
        }
        Overworld.Overworld_LoadGFXAndScreenSize();
        Overworld.Overworld_LoadPalettes(Overworld.BgPaletteOf(to), Get_overworld_sprite_palettes(to));
        LoadGfx.Overworld_CopyPalettesToCache();

        // Module09_LoadAuxGFX and the NMI's two uploads of the background tiles
        Overworld.FloodgateFills();
        LoadGfx.LoadTransAuxGFX();
        LoadGfx.PrepTransAuxGfx();
        Nmi.NMI_UpdateBGChar3and4();
        Nmi.NMI_UpdateBGChar5and6();

        // The area's map: the game's own build (fresh), or the world's map's when it still shows its changes
        s_switching = true;
        try
        {
            if (s_dirty[to & 0x3f])
            {
                CopyToBg2(to);
                s_liveArea = to;
            }
            else
            {
                Overworld.Overworld_DecompressAndDrawAllQuadrants();
                Overworld.Overworld_HandleOverlaysAndBombDoors();
                OnAreaMapBuilt();
            }
        }
        finally
        {
            s_switching = false;
        }
        s_liveArea = to;
        s_dirty[to & 0x3f] = false;
        num_memorized_tiles = 0;
        OwOverlay.OnSwitchArea(from, to);
        if (from == OwBorders.kPyramid && !ParallelWorlds.On)
            OwOverlay.ShowSky(false);

        // The sprites' tiles (LoadNewSpriteGFXSet, then Graphics_IncrementalVRAMUpload's 16 parts at once)
        LoadGfx.LoadNewSpriteGFXSet();
        while (incremental_counter_for_vram < 16)
        {
            LoadGfx.Graphics_IncrementalVRAMUpload();
            Nmi.UploadIncremental();
        }
        // The new area's sprites; those of the area left stay as they are while they may be seen
        SwitchSprites(from, to);
        // (Module09_LoadNewSprites') the color of the ground, and the background behind the pyramid's area: on with it, off
        // past it. The rain of the beginning goes on, and an overlay both areas have (the mountain's clouds) as it is.
        if (OverlayKind(to) == 0 && !GameHost.StoryAnswer(GameHost.kStoryRain, GameHost.Story.WorldStep() < 2))
            Overworld.Overworld_SetFixedColAndScroll();

        Overworld.Overworld_SetCameraBoundaries(overworld_area_is_big != 0 ? 1 : 0, to & 0x3f);
        SetCameraBounds();
        OwWalls.Apply(again: true);
        // As the C's transition ends: the man whose sign Link took and Kiki go no further (no door opens with them)
        Tagalong.Follower_Disable();
    }

    private const int kSongLeaves = 48;   // the frames the song of the area left fades out for

    private static void TickMusic()
    {
        if (s_musicIn < 0 || --s_musicIn > 0)
            return;
        s_musicIn = -1;
        byte before = music_control;
        if (Overworld.MusicByRules)   // (a version with no song list, or a mod that chooses by the place)
        {
            if (s_songByWoods)
            {
                last_music_control = music_unk1;   // (as Module09_FadeBackInFromMosaic)
                Overworld.MosaicTransition_SongByRules();
            }
            else if (music_unk1 == 0xf1)
                music_control = Overworld.SongAfterEdge();
        }
        else
        {
            byte m = Get_overworld_music((byte)overworld_screen_index);
            sound_effect_ambient = (byte)(m >> 4);
            if (music_unk1 == 0xf1)
                music_control = (byte)(m & 0xf);
        }
        // no change of picture hides its first notes: it comes up from silence, as the other one left
        if (music_unk1 == 0xf1 && music_control != before && music_control is not 0 and < 0xf0)
            AudioMix.RaiseSong(music_control);
    }

    // An area left with its changes (cut bushes...) gets its fresh map back once the view no longer shows it, as the
    // C's areas are fresh each time Link comes back. One a frame.
    private static void RegrowUnseen()
    {
        int world = overworld_area_index & 0x40;
        var (vx0, vx1, vy0, vy1) = Seen();
        for (int h = 0; h < 64; h++)
        {
            int area = h | world;
            if (!s_dirty[h] || area == s_liveArea)
                continue;
            int x = AreaX(area), y = AreaY(area), n = AreaSize(area);
            if (x < vx1 && x + n > vx0 && y < vy1 && y + n > vy0)
                continue;
            s_dirty[h] = false;
            BuildArea(area);
            ForgetArea(area);
            return;
        }
    }
}
