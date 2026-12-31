using System;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Extended overworld tilemap (port customisation). The SNES streams the map into a 512x512 VRAM tilemap just
/// ahead of the 256x224 screen, so the widescreen / 240-line space outside it shows stale or wrapped tiles.
/// The whole area is in WRAM as map16 (dung_bg2 at 0x2000, 64x64 entries); the PPU asks this class for the
/// tilemap entries outside the SNES screen and gets them from that buffer. During an area scroll transition the
/// old area's buffer is kept in a copy, so both areas show right while the screen slides.
/// </summary>
public static class OwExtTilemap
{
    private struct AreaKey
    {
        public bool Valid;
        public int BaseX, BaseY, MaskX, MaskY;   // overworld_offset_* (base_x and mask_x in 8-pixel units)

        public bool Contains(int wx, int wy)
        {
            int cx = (wx >> 3) - BaseX, cy = wy - BaseY;
            return Valid && cx >= 0 && cx < MaskX + 2 && cy >= 0 && cy < MaskY + 16;
        }

        public int Map16Offset(int wx, int wy) =>
            ((wy - BaseY) & MaskY) << 3 | (((wx >> 3) - BaseX) & MaskX);
    }

    private static AreaKey cur, prev;
    private static bool pending;
    private static readonly byte[] prevMap = new byte[0x2000];
    private static readonly Ppu.TileSource source = Lookup;

    /// <summary>Overworld_DecompressAndDrawAllQuadrants is about to overwrite the area buffer.</summary>
    public static void OnAreaDecompress()
    {
        if (!GameHost.PortAdditions)
            return;
        if (cur.Valid)
        {
            prev = cur;   // otherwise BeginFrame already saved the old area when the offsets switched
            Buffer.BlockCopy(Ram.g_ram, 0x2000, prevMap, 0, 0x2000);
        }
        cur.Valid = false;
        pending = true;   // the offsets of the new area are read at the next overworld frame
    }

    /// <summary>
    /// The overworld modules: 9, and 11 for the special areas (Zora's Domain, under the bridge, the Master Sword's
    /// grove: Module09_Overworld run as module 11).
    /// </summary>
    public static bool IsOverworld(int module) => module == 9 || module == 11;

    /// <summary>Called before the PPU draws the frame.</summary>
    public static void BeginFrame(Ppu ppu)
    {
        int mod = Ram.main_module_index == 14 ? Ram.saved_module_for_menu : Ram.main_module_index;
        // The circle that closes on a door outdoors or opens past it (Beardmo), a hole Link falls into, his death (and the
        // land that comes back with a fairy), the game left: the open world's picture still. The video memory's tilemap
        // may be another area's there, the open world drawing without it.
        if (mod is 0x0f or 0x10 or 0x11 or 0x12 or 0x17 && OpenWorld.Active)
            mod = 9;
        bool overworld = IsOverworld(mod) && !ZeldaRtl.XMapShown && !ZeldaRtl.FluteMapShown;
        if (!GameHost.PortAdditions || !IsOverworld(mod))
        {
            if (!IsOverworld(mod) && mod != 8 && mod != 10 && mod != 14)
                cur.Valid = prev.Valid = false;   // WRAM 0x2000 is reused indoors
            ppu.extTileSource = null;
            ppu.extCoreToo = false;
            ppu.extBankSource = null;
            ppu.extSkyBank = null;
            ppu.extGroundTiles = null;
            ppu.placedOverlay = null;
            return;
        }
        var key = new AreaKey
        {
            Valid = true,
            BaseX = Ram.overworld_offset_base_x, BaseY = Ram.overworld_offset_base_y,
            MaskX = Ram.overworld_offset_mask_x, MaskY = Ram.overworld_offset_mask_y,
        };
        if (pending)
        {
            cur = key;
            pending = false;
        }
        bool curOk = cur.Valid && cur.BaseX == key.BaseX && cur.BaseY == key.BaseY && cur.MaskX == key.MaskX && cur.MaskY == key.MaskY;
        if (!curOk && cur.Valid)
        {
            // Area switch before the new map is decompressed: the buffer still holds the old area.
            prev = cur;
            Buffer.BlockCopy(Ram.g_ram, 0x2000, prevMap, 0, 0x2000);
            cur.Valid = false;
        }
        if (!cur.Valid && overworld && IsOverworld(Ram.main_module_index) && Ram.submodule_index == 0)
            cur = key;   // playing in the area (e.g. after loading a saved state): the buffer is this area's map
        bool open = overworld && OpenWorld.Shown;   // the open world: every BG2 tile from the world's map, the view may show the neighbours
        ppu.extTileSource = overworld && (cur.Valid || prev.Valid || open) ? source : null;
        // (several players: the game loads what its camera comes to step by step, and theirs goes from one Link to another)
        ppu.extCoreToo = open || Partners.On && ppu.extTileSource != null;
        ppu.extWorldX = Ram.BG2HOFS_copy2;
        ppu.extWorldY = Ram.BG2VOFS_copy2;
        OpenWorld.BeforeDraw(ppu);   // the neighbours drawn with their own graphics (the PPU's banks)
    }

    /// <summary>
    /// The map16 at a world position of the overworld area whose map is loaded, -1 past it. As a transition begins, the
    /// game's area number is the next one's already and the buffer still holds the area left: read by that number, the
    /// old area's houses were found in the next one. Nothing is known until its own map is there. (Link outdoors only.)
    /// </summary>
    public static int Map16At(int wx, int wy)
    {
        // The game's own offsets, at the moments they are those of the map there: BeginFrame may not have seen it yet (a saved
        // state just loaded) or have forgotten it. At any other moment, as the area changes, those it kept.
        bool fits = pending || Ram.main_module_index switch   // (pending: just decompressed)
        {
            9 or 11 => Ram.submodule_index == 0,   // Link plays in the area
            14 => IsOverworld(Ram.saved_module_for_menu) && Ram.submodule_index != 10,   // the menu or a text over it (not the flute's map, 10)
            6 or 0x0f or 0x11 or 0x12 or 0x17 => true,   // left by a door, a hole, a death or save and quit: the room's map is not there yet
            _ => false,
        };
        var at = !fits ? cur : new AreaKey { Valid = true, BaseX = Ram.overworld_offset_base_x, BaseY = Ram.overworld_offset_base_y,
                                             MaskX = Ram.overworld_offset_mask_x, MaskY = Ram.overworld_offset_mask_y };
        return at.Contains(wx, wy) ? BitConverter.ToUInt16(Ram.g_ram, 0x2000 + at.Map16Offset(wx, wy)) : -1;
    }

    /// <summary>The map16 tile of what a mod shows beyond the area's own map (a region's neighbors), by its world position; -1: nothing. Null: no such view.</summary>
    internal static Func<int, int, int> Beyond;

    /// <summary>
    /// Tile attribute (the game's 8x8 behavior: 0x08 deep water, 0x09 shallow water...) at a world position of
    /// the current or previous overworld area, or -1 when unknown. Same data as the game's own tile detection.
    /// </summary>
    public static int TileAttr(int wx, int wy)
    {
        int tile = SmallTile(wx, wy);
        return tile < 0 ? -1 : Assets.GetAssetU8(Assets.kMap8DataToTileAttr_idx, tile);
    }

    /// <summary>
    /// The water a picture shows at a world position: 2 deep, 1 shallow, 0 none, -1 when unknown, and <see cref="kNotWater"/> for what is
    /// drawn with the water's colors and is no water. The behavior alone does not tell: a waterfall's tiles are walls to the game, or
    /// shallow water where a way goes in behind it, and the clouds under Death Mountain are the water's own animated tiles.
    /// </summary>
    public static int WaterShown(int wx, int wy)
    {
        int tile = SmallTile(wx, wy);
        if (tile < 0)
            return -1;
        if (IsFall(tile))
            return kNotWater;
        int water = Assets.GetAssetU8(Assets.kMap8DataToTileAttr_idx, tile) switch { 0x08 => 2, 0x09 => 1, _ => 0 };
        return water != 0 && Overworld.CloudsForWater ? kNotWater : water;
    }

    /// <summary>What <see cref="WaterShown"/> gives for a waterfall and for the mountain's clouds.</summary>
    public const int kNotWater = 3;

    // The falls' 8x8 tiles: the way in behind one, its lip, its shadow, the falling water and the foam at its foot, its slanted sides.
    // (The dark mountain draws its clouds with some of them.)
    private static bool IsFall(int tile) =>
        tile is 0x1c6 or 0x1c7 or >= 0x1ca and <= 0x1cd or 0x1e5 or 0x1e6 or >= 0x1f4 and <= 0x1f6;

    // The 8x8 tile at a world position, -1 when unknown: as Overworld_GetTileAttributeAtLocation (the game's tile detection).
    private static int SmallTile(int wx, int wy)
    {
        int m16;
        if (OpenWorld.TryReadPicture(wx, wy, out ushort open))
            m16 = open;   // the open world: the whole world's map
        else if (OwBigArea.TryReadWorld(wx, wy, out ushort big))
            m16 = big;   // a mod's area larger than the WRAM buffer: its whole map
        else if (cur.Contains(wx, wy))
            m16 = BitConverter.ToUInt16(Ram.g_ram, 0x2000 + cur.Map16Offset(wx, wy));
        else if (Beyond != null)
        {
            m16 = Beyond(wx, wy);
            if (m16 < 0) return -1;
        }
        else if (prev.Contains(wx, wy))
            m16 = BitConverter.ToUInt16(prevMap, prev.Map16Offset(wx, wy));
        else
            return -1;
        if (m16 * 8 >= Assets.GetAssetSize(Assets.kMap16ToMap8_idx))
            return -1;   // the area buffer holds something else while the area changes: nothing known there
        return Assets.GetAssetU16(Assets.kMap16ToMap8_idx, m16 * 4 + ((wy & 8) >> 2) + ((wx >> 3) & 1)) & 0x1ff;
    }

    /// <summary>True while the extended tilemap knows the overworld map (outdoors, area loaded).</summary>
    public static bool Active => GameHost.PortAdditions && (cur.Valid || prev.Valid);

    private static int Lookup(int wx, int wy)
    {
        int m16;
        if (OpenWorld.TryReadPicture(wx, wy, out ushort open))
            m16 = open;   // the open world: the whole world's map
        else if (OwBigArea.TryReadWorld(wx, wy, out ushort big))
            m16 = big;   // a mod's area larger than the WRAM buffer: its whole map
        else if (cur.Contains(wx, wy))
            m16 = BitConverter.ToUInt16(Ram.g_ram, 0x2000 + cur.Map16Offset(wx, wy));
        else if (prev.Contains(wx, wy))
            m16 = BitConverter.ToUInt16(prevMap, prev.Map16Offset(wx, wy));
        else
            return -1;
        if (m16 * 8 >= Assets.GetAssetSize(Assets.kMap16ToMap8_idx))
            return -1;   // the area buffer holds something else while the area changes: nothing known there
        return Assets.GetAssetU16(Assets.kMap16ToMap8_idx, m16 * 4 + ((wy & 8) >> 2) + ((wx >> 3) & 1));
    }
}
