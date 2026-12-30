using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Assets;

namespace Triforge.Api;

// The game's overworld tiles drawn as they look in their own area - with that area's background
// graphics (its main and aux tile sets) and colors (its palettes) - whatever area is loaded now. Everything is
// made apart from the game (its memory, video memory and colors are not touched), from the player's game data, and
// kept once made. For editors: pieces of any area shown and put elsewhere in their own colors (as pictures, see
// Game.World.Tiles.SetPicture).
public sealed partial class GraphicsRegistry
{
    private readonly Dictionary<int, (ushort[] vram, ushort[] cgram)> s_areas = new();
    private readonly Dictionary<(int, int, bool), uint[]> s_tiles = new();

    /// <summary>
    /// The pixels (RGBA 0xAABBGGRR, 16 x 16) of map16 tile <paramref name="tile"/> as game area <paramref name="area"/>
    /// (0x00-0x7F, + 0x40 the Dark World) draws it; <paramref name="transparent"/>: its color 0 (the ground's backdrop)
    /// left out (alpha 0), else the area's backdrop color.
    /// </summary>
    public uint[] TilePixels(AreaId area, int tile, bool transparent = true)
    {
        area = (AreaId)((int)area & 0x7f);
        var key = ((int)area, tile, transparent);
        if (s_tiles.TryGetValue(key, out var known))
            return known;
        return s_tiles[key] = DrawTile((int)area, tile, transparent, -1, -1);
    }

    /// <summary>The tiles drawn so far: whatever was made from the game's pictures was made from these.</summary>
    internal List<(int Look, int Tile)> DrawnTiles() => s_tiles.Keys.Select(k => (k.Item1, k.Item2)).ToList();

    /// <summary>The same, not kept, with one of its palettes changed for another.</summary>
    internal uint[] TilePixels(AreaId area, int tile, bool transparent, int palette, int with) =>
        DrawTile((int)area & 0x7f, tile, transparent, palette, with);

    /// <summary>Whether a quarter (0-3) of a map16 tile has the same picture in two areas, whatever its colors.</summary>
    internal bool IsSamePicture(AreaId a, AreaId b, int tile, int quarter)
    {
        int at = 0x2000 + (GetAssetU16(kMap16ToMap8_idx, (tile & 0xfff) * 4 + quarter) & 0x3ff) * 16;
        return Area((int)a & 0x7f).vram.AsSpan(at, 16).SequenceEqual(Area((int)b & 0x7f).vram.AsSpan(at, 16));
    }

    // What moves (water, flowers): the 32 pictures of 8 x 8 the game copies there every few frames, three times over.
    private const int kFirstMoving = 0x1c0, kMoving = 32;
    private readonly Dictionary<int, ushort[]> s_moving = new();
    private readonly Dictionary<(int, int, int), ushort[]> s_squares = new();

    private ushort[] Moving(int area)
    {
        if (s_moving.TryGetValue(area, out var known))
            return known;
        // (DecompressAnimatedOverworldTiles: 64 tiles of a pack, then 32 of the next)
        var frames = new ushort[3 * kMoving * 16 + 0x200];
        var tmp = new byte[0x1000];
        int pack = area is 0x03 or 0x05 or 0x07 or 0x43 or 0x45 or 0x47 ? 0x58 : 0x5a;
        LoadGfx.Decomp_bg(tmp, 0, pack);
        ThreeToFour(frames, 0, tmp, false);
        var next = new ushort[0x400];
        Array.Clear(tmp);
        LoadGfx.Decomp_bg(tmp, 0, pack + 1);
        ThreeToFour(next, 0, tmp, false);
        Array.Copy(next, 0, frames, 2 * kMoving * 16, kMoving * 16);
        return s_moving[area] = frames;
    }

    // A quarter (0-3) of a map16 tile as the game's maps hold it: its picture's number, its palette, how it is turned.
    private static int Quarter(int tile, int quarter) => GetAssetU16(kMap16ToMap8_idx, (tile & 0xfff) * 4 + quarter);

    /// <summary>A map16 tile has a quarter that moves (water, flowers).</summary>
    internal bool IsMoving(int tile)
    {
        for (int q = 0; q < 4; q++)
            if ((Quarter(tile, q) & 0x3ff) is >= kFirstMoving and < kFirstMoving + kMoving)
                return true;
        return false;
    }

    /// <summary>
    /// An 8 x 8 tile as the game's maps hold it (its picture's number, its palette, how it is turned) as an area shows it: 64 of
    /// the game's colors with bit 15, 0 where its ground is seen through; what moves, at one of its three pictures. Kept once
    /// made: not to be written in.
    /// </summary>
    internal ushort[] AreaSquare(int area, int w, int frame)
    {
        int ch = w & 0x3ff, pal = w >> 10 & 7;
        bool moves = ch is >= kFirstMoving and < kFirstMoving + kMoving;
        var key = (area, w & 0xdfff, moves ? frame : 0);
        if (s_squares.TryGetValue(key, out var known))
            return known;
        var (vram, cg) = Area(area);
        var from = moves ? Moving(area) : vram;
        int at = moves ? (frame * kMoving + ch - kFirstMoving) * 16 : 0x2000 + ch * 16 & 0x7fff;
        var px = new ushort[64];
        for (int y = 0; y < 8; y++)
        {
            int row = (w & 0x8000) != 0 ? 7 - y : y;
            ushort p01 = from[at + row], p23 = from[at + 8 + row];
            for (int x = 0; x < 8; x++)
            {
                int bit = (w & 0x4000) != 0 ? x : 7 - x;
                int i = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                if (i != 0) px[y * 8 + x] = (ushort)(cg[pal * 16 + i] | 0x8000);
            }
        }
        return s_squares[key] = px;
    }

    /// <summary>The color of an area's ground, seen through its tiles (with bit 15).</summary>
    internal ushort AreaGround(int area) => (ushort)(Area(area).cgram[0] | 0x8000);

    /// <summary>A map16 tile looks the same in two areas, what moves in it too.</summary>
    internal bool LooksSame(int a, int b, int tile)
    {
        bool ground = false;
        for (int q = 0; q < 4; q++)
            for (int f = 0; f < 3; f++)
            {
                var one = AreaSquare(a, Quarter(tile, q), f);
                if (!one.AsSpan().SequenceEqual(AreaSquare(b, Quarter(tile, q), f))) return false;
                ground |= Array.IndexOf(one, (ushort)0) >= 0;
            }
        return !ground || AreaGround(a) == AreaGround(b);
    }

    /// <summary>The same as <see cref="TilePixels"/>, its ground drawn, at one of the three pictures of what moves in it.</summary>
    internal uint[] MovingPixels(int area, int tile, int frame)
    {
        var px = new uint[256];
        for (int q = 0; q < 4; q++)
        {
            var square = AreaSquare(area, Quarter(tile, q), frame);
            for (int i = 0; i < 64; i++)
                px[((q >> 1) * 8 + i / 8) * 16 + (q & 1) * 8 + i % 8] = Rgba((ushort)((square[i] != 0 ? square[i] : AreaGround(area)) & 0x7fff));
        }
        return px;
    }

    private uint[] DrawTile(int area, int tile, bool transparent, int palette, int with)
    {
        var (vram, cg) = Area(area);
        var px = new uint[256];
        for (int q = 0; q < 4; q++)
        {
            int w = GetAssetU16(kMap16ToMap8_idx, (tile & 0xfff) * 4 + q);
            int ch = w & 0x3ff, pal = w >> 10 & 7;
            if (pal == palette)
                pal = with;
            bool h = (w & 0x4000) != 0, v = (w & 0x8000) != 0;
            int ox = (q & 1) * 8, oy = (q >> 1) * 8;
            for (int y = 0; y < 8; y++)
            {
                int row = v ? 7 - y : y;
                ushort p01 = vram[(0x2000 + ch * 16 + row) & 0x7fff], p23 = vram[(0x2000 + ch * 16 + 8 + row) & 0x7fff];
                for (int x = 0; x < 8; x++)
                {
                    int bit = h ? x : 7 - x;
                    int i = (p01 >> bit & 1) | (p01 >> (8 + bit) & 1) << 1 | (p23 >> bit & 1) << 2 | (p23 >> (8 + bit) & 1) << 3;
                    if (i == 0 && transparent) continue;
                    px[(oy + y) * 16 + ox + x] = Rgba(i == 0 ? cg[0] : cg[pal * 16 + i]);
                }
            }
        }
        return px;
    }

    /// <summary>The 256 colors (the game's 15-bit BGR) an area draws its background with (a copy).</summary>
    public ushort[] Colors(AreaId area) => (ushort[])Area((int)area & 0x7f).cgram.Clone();

    /// <summary>The tile as a picture (see <see cref="TilePixels"/>).</summary>
    public ModImage Tile(AreaId area, int tile, bool transparent = true) => new(16, 16, TilePixels(area, tile, transparent));

    /// <summary>
    /// A part of a game area as the game's data draws it, whatever is loaded now: its ground and what is built on it, no
    /// sprite. In 16 x 16 tiles from the area's top left (32 x 32, a large one 64 x 64).
    /// </summary>
    public ModImage AreaPicture(AreaId area, int x, int y, int width, int height)
    {
        var tiles = OverworldMap.Instance.KnownAreaMap(area);
        if (x < 0 || y < 0 || width < 1 || height < 1 || x + width > tiles.GetLength(1) || y + height > tiles.GetLength(0))
            throw new ArgumentOutOfRangeException(nameof(width), $"a part of the area's {tiles.GetLength(1)} x {tiles.GetLength(0)} tiles");
        var px = new uint[width * 16 * height * 16];
        for (int ty = 0; ty < height; ty++)
            for (int tx = 0; tx < width; tx++)
            {
                var tile = TilePixels(area, tiles[y + ty, x + tx], false);
                for (int row = 0; row < 16; row++)
                    Array.Copy(tile, row * 16, px, (ty * 16 + row) * width * 16 + tx * 16, 16);
            }
        return new ModImage(width * 16, height * 16, px);
    }

    /// <summary>Eight local background palette rows (RGBA, sixteen colours each), as an area draws them.
    /// Read apart from the live game graphics; the caller owns the arrays.</summary>
    public uint[][] AreaPalette(AreaId area)
    {
        var c = Area((int)area & 0x7f).cgram;
        var rows = new uint[8][];
        for(int p=0;p<8;p++)
        {
            rows[p]=new uint[16];
            for(int i=0;i<16;i++)rows[p][i]=Rgba(c[i==0?0:p*16+i]);
        }
        return rows;
    }

    // A palette of the game's changed: what was drawn from the data is drawn again with it.
    internal void ForgetColors()
    {
        s_areas.Clear();
        s_tiles.Clear();
        s_moving.Clear();
        s_squares.Clear();
        s_looks.Clear();
        s_objects.Clear();
        s_sets.Clear();
        TileLook.ForgetAll();
    }

    internal static uint Rgba(ushort c) =>
        0xff000000u | (uint)(c >> 10 & 31) * 255 / 31 << 16 | (uint)(c >> 5 & 31) * 255 / 31 << 8 | (uint)(c & 31) * 255 / 31;

    // An area's background graphics (as InitializeTilesets loads them for the overworld) and colors (as
    // Overworld_LoadPalettes and Overworld_LoadAreaPalettesEx), made into arrays of their own.
    private (ushort[] vram, ushort[] cgram) Area(int area)
    {
        if (s_areas.TryGetValue(area, out var known))
            return known;
        var vram = new ushort[0x8000];
        var tmp = new byte[0x1000];
        int mti = (area & 0x40) != 0 ? 0x21 : 0x20;
        int ati = GetAssetU8(kOverworldAuxTileThemeIndexes_idx, area);
        int Aux(int i) => LoadGfx.kAuxTilesets[ati, i] != 0 ? LoadGfx.kAuxTilesets[ati, i] : LoadGfx.kMainTilesets[mti, 3 + i];
        (int ofs, int pack, int slot)[] sheets =
        {
            (0x2000, LoadGfx.kMainTilesets[mti, 0], 7), (0x2400, LoadGfx.kMainTilesets[mti, 1], 6), (0x2800, LoadGfx.kMainTilesets[mti, 2], 5),
            (0x2c00, Aux(0), 4), (0x3000, Aux(1), 3), (0x3400, Aux(2), 2), (0x3800, Aux(3), 1), (0x3c00, LoadGfx.kMainTilesets[mti, 7], 0),
        };
        foreach (var (ofs, pack, slot) in sheets)
        {
            Array.Clear(tmp);
            LoadGfx.Decomp_bg(tmp, 0, pack);
            ThreeToFour(vram, ofs, tmp, slot == 7 || slot == 2 || slot == 3 || slot == 4);   // mti >= 0x20, as LoadBackgroundGraphics
        }
        // the animated tiles' first frame over the first half of the last sheet (water, Death Mountain's ponds...), as
        // DecompressAnimatedOverworldTiles makes them (pack 0x58 on Death Mountain, 0x5a elsewhere) and the NMI copies
        // 0x400 bytes of them to VRAM 0x3c00 (frame 0: animated_tile_data_src = 0xa680, the buffer's start)
        {
            var anim = new ushort[0x400];
            Array.Clear(tmp);
            LoadGfx.Decomp_bg(tmp, 0, area is 0x03 or 0x05 or 0x07 or 0x43 or 0x45 or 0x47 ? 0x58 : 0x5a);
            ThreeToFour(anim, 0, tmp, false);
            Array.Copy(anim, 0, vram, 0x3c00, 0x200);
        }
        // colors: the HUD's rows as loaded now, then the area's
        var cg = new ushort[256];
        Array.Copy(ZeldaRtl.Env.ppu.cgram, cg, 32);
        // the backdrop as Overworld_SetFixedColAndScroll sets it: black on Death Mountain and the Pyramid
        cg[0] = (ushort)(area == 0x5b || (area & 0xbf) is 3 or 5 or 7 ? 0 : (area & 0x40) != 0 ? VersionTables.Word("kSetFixedCol_Dark", 0x2A32) : VersionTables.Word("kSetFixedCol_Light", 0x2669));
        int sc = area & 0x3f;
        int mode = (sc == 3 || sc == 5 || sc == 7 ? 2 : 0) + ((area & 0x40) != 0 ? 1 : 0);
        Rows(cg, kPalette_OverworldBgMain_idx, mode * 35, 0x21, 5);
        // an area's aux palettes (Overworld_LoadPalettes); a negative one keeps what was loaded before it: here the
        // other world's twin area's (the way Link usually comes, the warp between the worlds), else the first
        int bg = GetAssetU8(kOverworldBgPalettes_idx, area), tw = GetAssetU8(kOverworldBgPalettes_idx, area ^ 0x40);
        sbyte Pal(int i) => LoadGfx.kOwBgPalInfo[bg * 3 + i] >= 0 ? LoadGfx.kOwBgPalInfo[bg * 3 + i] : LoadGfx.kOwBgPalInfo[tw * 3 + i];
        sbyte d0 = Pal(0), d1 = Pal(1), d2 = Pal(2);
        Rows(cg, kPalette_OverworldBgAux12_idx, Math.Max((int)d0, 0) * 21, 0x29, 3);
        Rows(cg, kPalette_OverworldBgAux12_idx, Math.Max((int)d1, 0) * 21, 0x59, 3);
        Rows(cg, kPalette_OverworldBgAux3_idx, Math.Max((int)d2, 0) * 7, 0x71, 1);
        return s_areas[area] = (vram, cg);
    }

    // Palette_LoadMultiple: rows of 7 colors, 16 apart.
    private void Rows(ushort[] cg, int asset, int src, int dst, int rows)
    {
        for (int r = 0; r < rows; r++, dst += 16, src += 7)
            for (int i = 0; i < 7; i++)
                cg[dst + i] = GetAssetU16(asset, src + i);
    }

    // Do3To4High / Do3To4Low into an array of its own (their bit plane 3 kept in a local table, not in the game's memory).
    internal void ThreeToFour(ushort[] vram, int dst, byte[] src, bool high)
    {
        int s = 0;
        var t = new ushort[8];
        for (int j = 0; j < 64; j++)
        {
            if (high)
            {
                for (int i = 7; i >= 0; i--, s += 2)
                {
                    ushort d = (ushort)(src[s] | src[s + 1] << 8);
                    t[i] = (ushort)((d | (d >> 8)) & 0xff);
                    vram[dst++] = d;
                }
                for (int i = 7; i >= 0; i--, s += 1)
                {
                    byte d = src[s];
                    vram[dst++] = (ushort)(d | ((t[i] | d) << 8));
                }
            }
            else
            {
                for (int i = 0; i < 8; i++, s += 2)
                    vram[dst++] = (ushort)(src[s] | src[s + 1] << 8);
                for (int i = 0; i < 8; i++, s += 1)
                    vram[dst++] = src[s];
            }
        }
    }
}
