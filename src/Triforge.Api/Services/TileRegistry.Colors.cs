using System;
using System.Collections.Generic;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

using Triforge.Modding;

namespace Triforge.Api;

// The scenery's tiles as they are shown: read, and given other colors than their palettes hold.
public sealed partial class TileRegistry
{
    private readonly List<TileRecolor> s_recolors = new();

    // What the picture may show past the console's screen on each side, and past what a line's own scroll moves (water, heat).
    private const int kPast = 16;

    /// <summary>
    /// The tile shown at world pixel (x, y) of the place Link is in, as the game, the open world or a mod's picture has it (what
    /// a <see cref="TileRecolor"/> makes of it apart): its picture and its colors now. Null where nothing is shown (past the
    /// areas that are loaded, no such layer, a map or the title on the screen). Best asked from Game.Events.Frame.Ended.
    /// </summary>
    /// <param name="x">World pixels, as Game.Link.X.</param>
    /// <param name="y">World pixels, as Game.Link.Y.</param>
    /// <param name="layer">The ground (Ground, GroundHigh: whichever is there) or the layer over it (Upper, Top).</param>
    public ShownTile ShownAt(int x, int y, TileLayer layer = TileLayer.Ground)
    {
        var tile = new ShownTile();
        return ReadShown(x, y, tile, layer) ? tile : null;
    }

    /// <summary>
    /// The same into a tile there is already (from <see cref="ShownAt"/>), for a mod that reads hundreds each frame. False where
    /// nothing is shown: the tile then holds nothing to go by.
    /// </summary>
    public bool ReadShown(int x, int y, ShownTile into, TileLayer layer = TileLayer.Ground)
    {
        ArgumentNullException.ThrowIfNull(into);
        return IsSceneryShown && Read(ZeldaRtl.Env.ppu, layer >= TileLayer.Upper ? 0 : 1, x & ~7, y & ~7, into);
    }

    /// <summary>
    /// Gives the scenery other colors wherever <paramref name="where"/> says so (null: everywhere): every copy of a tile, an area,
    /// a room. The game's own graphics are drawn, animated as they are, each color through <paramref name="color"/>.
    /// <code>
    /// // the bushes red, the grass around them as it is
    /// Game.World.Tiles.Recolor(c => Recolor.Green(c) > Recolor.Red(c) && Recolor.Green(c) < 140 ? Recolor.Rgb(Recolor.Green(c) + 60, Recolor.Red(c), 40) : c,
    ///                          t => t.MapTile == OverworldTile.Bush);
    /// </code>
    /// </summary>
    /// <param name="color">A color (0xAABBGGRR) in, the one to show out; one with alpha 0 is not drawn. Asked once for each color
    /// (<see cref="TileRecolor.Refresh"/>).</param>
    /// <param name="where">Asked for each tile of each picture: to be quick, and the tile not to be kept.</param>
    public TileRecolor Recolor(Func<uint, uint> color, Func<ShownTile, bool> where = null)
    {
        ArgumentNullException.ThrowIfNull(color);
        return Add(new TileRecolor(color, null, where));
    }

    /// <summary>
    /// The same pixel by pixel: <paramref name="paint"/> gets each tile shown that <paramref name="where"/> takes, in each picture,
    /// and sets the pixels it wants others (<see cref="ShownTile.this[int, int]"/>).
    /// </summary>
    public TileRecolor RecolorTiles(Action<ShownTile> paint, Func<ShownTile, bool> where = null)
    {
        ArgumentNullException.ThrowIfNull(paint);
        return Add(new TileRecolor(null, paint, where));
    }

    /// <summary>
    /// Other colors for a rectangle outdoors, in world pixels (as Game.Link.X / Y) of a world (null: the game's overworld;
    /// <paramref name="darkWorld"/>: its Dark World side).
    /// </summary>
    public TileRecolor RecolorOutdoors(ModWorld world, int x, int y, int width, int height, Func<uint, uint> color, bool darkWorld = false)
    {
        ArgumentNullException.ThrowIfNull(color);
        return Add(new TileRecolor(color, null, null) { HasPlace = true, World = world, IsDark = darkWorld, Left = x, Top = y, Right = x + width, Bottom = y + height });
    }

    /// <summary>Other colors for a rectangle of a room, in the room's pixels (0-511), on both its layers.</summary>
    public TileRecolor RecolorInRoom(RoomId room, int x, int y, int width, int height, Func<uint, uint> color)
    {
        ArgumentNullException.ThrowIfNull(color);
        int left = RoomRegistry.Instance.WorldX((int)room, x), top = RoomRegistry.Instance.WorldY((int)room, y);
        return Add(new TileRecolor(color, null, null) { HasPlace = true, Room = (int)room, Left = left, Top = top, Right = left + width, Bottom = top + height });
    }

    private TileRecolor Add(TileRecolor recolor)
    {
        s_recolors.Add(recolor);
        return recolor;
    }

    internal void Remove(TileRecolor recolor) => s_recolors.Remove(recolor);

    // A place's backgrounds are on the screen: not the title, the file select, the intro, nor a map.
    private static bool IsSceneryShown =>
        main_module_index is >= 0x06 and <= 0x13 or 0x15 or 0x16 or 0x18 && (ZeldaRtl.Env.ppu.mode & 7) == 1
        && !ZeldaRtl.DungeonMapShown && !ZeldaRtl.XMapShown && !ZeldaRtl.FluteMapShown;

    private bool Read(Ppu ppu, int layer, int x, int y, ShownTile tile)
    {
        tile.MoveTo(ppu, x, y);
        if (!ppu.ReadTile(layer, x, y, BG2HOFS_copy2, BG2VOFS_copy2, tile.Read))
            return false;
        tile.Layer = (layer, tile.Read.High) switch { (0, false) => TileLayer.Upper, (0, true) => TileLayer.Top, (_, true) => TileLayer.GroundHigh, _ => TileLayer.Ground };
        if (player_is_indoors != 0)
            tile.Room = (RoomId)RoomAt(x, y);
        else
        {
            tile.World = ModWorldRegistry.Instance.Current;
            tile.IsDarkWorld = tile.World == null && savegame_is_darkworld != 0;
            tile.IsOverlay = layer == 0 && !tile.IsPicture;
            if (layer == 1 && (tile.Read.Empty != 0 || !ppu.IsPictureBehind))   // (through the tile of another area near by, its own ground)
                tile.BehindColor = tile.Read.Empty == 0 ? (ushort)(ppu.WantedColor(tile.Read, 0) | 0x8000)
                    : ppu.bankFade == null ? tile.Read.Empty : (ushort)(ppu.bankFade.Before(tile.Read.Empty) | 0x8000);
        }
        return true;
    }

    // The room a place indoors is in: Link's, the one he comes from while the view scrolls, a part of a big room.
    private int RoomAt(int x, int y)
    {
        int room = dungeon_room_index;
        if (IsIn(room))
            return room;
        if (DungBigRoom.Active)
            foreach (int part in DungBigRoom.ActiveParts)
                if (IsIn(part))
                    return part;
        return s_roomBefore >= 0 && IsIn(s_roomBefore) ? s_roomBefore : room;

        bool IsIn(int r) => (uint)(x - RoomRegistry.Instance.WorldX(r, 0)) < 512 && (uint)(y - RoomRegistry.Instance.WorldY(r, 0)) < 512;
    }

    // ---- The picture ----

    private readonly ShownTile s_shown = new();
    private readonly Dictionary<long, Ppu.ExtBgTile>[] s_recolored = { new(), new(), new() };
    private readonly Ppu.ExtBgTile[] s_overlay = new Ppu.ExtBgTile[64 * 64];
    private readonly List<Ppu.ExtBgTile> s_made = new();
    private int s_madeUsed;

    // Just before the lines are drawn, for each picture (several for one frame of the game with the motion smoothing): the
    // tiles in view that a mod gives other colors, made from what the game shows at this very moment.
    internal void BeforeLines(Ppu ppu)
    {
        ppu.extRecolored = null;
        ppu.overlayRecolored = null;
        if (!s_recolors.Exists(r => r.On) || !IsSceneryShown)
            return;
        PlaceLayers(ppu);
        s_madeUsed = 0;
        ppu.KeepReadTiles(true);
        bool any = false, indoors = player_is_indoors != 0, overlays = s_recolors.Exists(r => r.On && r.Overlays);
        for (int part = 0; part < 3; part++)
        {
            var made = s_recolored[part];
            made.Clear();
            // The third part: the mods' tiles over the land on a screen without BG1, on the ground's scroll.
            bool isOnGround = part == 2;
            int layer = part == 1 ? 1 : 0, plane = isOnGround ? 1 : layer;
            if (isOnGround ? !ppu.HasColorTilesOnly : layer == 0 && !ppu.IsShown(0))
                continue;
            var pictures = ppu.extBgTiles?[layer];
            // Outdoors BG1 holds a picture over the land: only the mods' tiles are of the land there.
            bool onlyPictures = isOnGround || layer == 0 && !indoors && (!overlays || ppu.IsGameOverlayReplaced);
            if (onlyPictures && (pictures == null || pictures.Count == 0))
                continue;
            var (shiftX, shiftY) = plane == 0 ? (ppu.bg1ShiftX, ppu.bg1ShiftY) : (ppu.viewShiftX, ppu.viewShiftY);
            int left = ppu.extBgWorldX[plane] + ((ppu.bgLayer[plane].hScroll - ppu.extBgWorldX[plane] << 22) >> 22) + shiftX - ppu.extraLeftRight - kPast;
            int top = ppu.extBgWorldY[plane] + ((ppu.bgLayer[plane].vScroll - ppu.extBgWorldY[plane] << 22) >> 22) - shiftY - kPast;
            int right = left + 256 + 2 * (ppu.extraLeftRight + kPast), bottom = top + ppu.roomLines + 2 * kPast;
            for (int y = top & ~7; y < bottom; y += 8)
                for (int x = left & ~7; x < right; x += 8)
                {
                    long key = Ppu.ExtBgKey(x >> 3, y >> 3);
                    if (onlyPictures && !pictures.ContainsKey(key) || !IsMeant(x, y) || !Read(ppu, layer, x, y, s_shown) || !Change())
                        continue;
                    var tile = Next();
                    tile.High = s_shown.Read.High;
                    tile.Empty = s_shown.Read.Empty;
                    tile.BehindAt = s_shown.BehindAt;
                    tile.Behind = ppu.bankFade == null || s_shown.BehindAt == 0 ? s_shown.BehindColor : (ushort)(ppu.bankFade.Of(s_shown.BehindColor) | 0x8000);
                    s_shown.Read.Shown.CopyTo(tile.Pixels, 0);
                    made[key] = tile;
                    any = true;
                }
        }
        if (any)
            ppu.extRecolored = s_recolored;
        ppu.KeepReadTiles(false);
        if (overlays && !indoors && ppu.IsOverlayLaid)
            Overlay();

        // The fog, the canopy and the rain where the wide picture lays them itself: tiles of a picture of 512 x 512 that repeats.
        void Overlay()
        {
            Array.Clear(s_overlay);
            var (left, top) = ppu.OverlayPlace(-ppu.extraLeftRight, 0);
            int across = Math.Min(64, (256 + 2 * ppu.extraLeftRight >> 3) + 2), down = Math.Min(64, ppu.roomLines / 8 + 2);
            for (int ty = 0; ty < down; ty++)
                for (int tx = 0; tx < across; tx++)
                {
                    int px = (left & ~7) + tx * 8 & 511, py = (top & ~7) + ty * 8 & 511;
                    s_shown.MoveTo(ppu, px, py);
                    ppu.ReadOverlayTile(px, py, s_shown.Read);
                    (s_shown.Layer, s_shown.IsOverlay) = (TileLayer.Upper, true);
                    if (!Change())
                        continue;
                    var tile = Next();
                    (tile.High, tile.Empty, tile.BehindAt) = (false, 0, 0);
                    s_shown.Read.Shown.CopyTo(tile.Pixels, 0);
                    s_overlay[py >> 3 << 6 | px >> 3] = tile;
                    ppu.overlayRecolored = s_overlay;
                }
        }

        bool IsMeant(int x, int y)
        {
            foreach (var recolor in s_recolors)
                if (recolor.On && recolor.IsNear(x, y))
                    return true;
            return false;
        }

        // The mods' functions see the colors before the game's fade, which is played on what they answer.
        bool Change()
        {
            var read = s_shown.Read;
            read.Wanted.CopyTo(s_before, 0);
            foreach (var recolor in s_recolors)
                if (recolor.On)
                    recolor.Apply(s_shown);
            if (!s_shown.Changed)
                return false;
            var fade = read.Source == Ppu.TileOrigin.Picture && !s_shown.FadesWithPlace ? null : ppu.bankFade;
            for (int i = 0; i < 64; i++)
                if (read.Wanted[i] != s_before[i])
                    read.Shown[i] = fade == null || read.Wanted[i] == 0 ? read.Wanted[i] : (ushort)(fade.Of(read.Wanted[i]) | 0x8000);
            return true;
        }
    }

    private readonly ushort[] s_before = new ushort[64];

    private Ppu.ExtBgTile Next()
    {
        if (s_madeUsed == s_made.Count)
            s_made.Add(new Ppu.ExtBgTile { Pixels = new ushort[64] });
        return s_made[s_madeUsed++];
    }
}
