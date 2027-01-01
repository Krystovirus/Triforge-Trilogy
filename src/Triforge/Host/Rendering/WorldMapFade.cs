using System;
using Triforge.Api;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Assets;

namespace Triforge.Host.Rendering;

/// <summary>
/// The HD world maps' ground where two areas have the same pictures in other colors, with Open world on or off: Death Mountain's rock
/// and the Skull Woods' trees turn into the colors around them over 128 pixels on both sides of the border, half at it. The
/// Skull Woods as the game shows them with it on (<see cref="OpenWorld"/>); Death Mountain only here: in the game its borders are closed.
/// Only on the game's own map: another one (Parallel Worlds, areas of other sizes) has other land in these places.
/// </summary>
internal static class WorldMapFade
{
    private const int kBand = 128, kCell = 512;
    // The palette Death Mountain's rock and ground have, there and around it. (Its trees and water keep their own colors.)
    private const int kRockRow = 2;
    private const int kGround = 0x34;   // the map16 tile of plain ground

    private enum Land : byte { Other, Mountain, SkullWoods }

    private static Land LandOf(int world, int cell) => cell switch
    {
        3 or 4 or 5 or 6 or 7 or 11 or 12 or 13 or 14 => Land.Mountain,
        0 or 1 or 8 or 9 when world != 0 => Land.SkullWoods,
        _ => Land.Other,
    };

    /// <summary>The 16 x 16 colors (0xAABBGGRR) of a map16 tile at a place of the whole world (in tiles) with those across the
    /// border mixed in, or null where it has only its own (everywhere on another map than the game's).
    /// <paramref name="isLaid"/>: a tree laid there (OwBlends), which has
    /// the Skull Woods' colors in them.</summary>
    public static uint[] Pixels(int world, int x, int y, int tile, bool isLaid)
    {
        if (OwLayout.IsOtherMap)
            return null;
        int cell = y / 32 * 8 + x / 32;
        var land = LandOf(world, cell);
        int across = Across(world, land, x * 16 + 8, y * 16 + 8, out int far);
        if (across < 0 || far >= kBand + 16)
            return null;
        bool woods = land == Land.SkullWoods || LandOf(world, across) == Land.SkullWoods;
        bool isInWoods = land == Land.SkullWoods;
        AreaId here = WorldMapArt.AreaOf(world, cell), there = WorldMapArt.AreaOf(world, across);
        var graphics = GraphicsRegistry.Instance;
        var own = isInWoods && isLaid ? graphics.TilePixels(here, tile, false, OpenWorld.kDarkWorldRow, OpenWorld.kSkullWoodsRow)
            : graphics.TilePixels(here, tile, false);
        var other = !woods ? graphics.TilePixels(there, tile, false)
            : isInWoods ? graphics.TilePixels(there, tile, false, OpenWorld.kSkullWoodsRow, OpenWorld.kDarkWorldRow)
            : graphics.TilePixels(there, tile, false, OpenWorld.kDarkWorldRow, OpenWorld.kSkullWoodsRow);
        // On the mountain and around it what is see-through is no rock (the sky, grass), and the plain ground is one color
        // each, in tiles of every kind (around trees, flowers...).
        var solid = woods ? own : graphics.TilePixels(here, tile);
        uint ground = graphics.TilePixels(here, kGround, false)[0], groundAcross = graphics.TilePixels(there, kGround, false)[0];
        var mixed = (uint[])own.Clone();
        for (int q = 0; q < 4; q++)
        {
            int row = GetAssetU16(kMap16ToMap8_idx, (tile & 0xfff) * 4 + q) >> 10 & 7;
            bool isMixed = !woods ? row == kRockRow
                : isInWoods ? row == OpenWorld.kSkullWoodsRow || isLaid && row == OpenWorld.kDarkWorldRow
                : row == OpenWorld.kDarkWorldRow;
            isMixed = isMixed && graphics.IsSamePicture(here, there, tile, q);
            for (int i = 0; i < 64; i++)
            {
                int px = q % 2 * 8 + i % 8, py = q / 2 * 8 + i / 8, at = py * 16 + px;
                bool isGround = !woods && own[at] == ground;
                if (!isGround && (!isMixed || solid[at] == 0 || !woods && IsBlack(own[at])))
                    continue;
                Across(world, land, x * 16 + px, y * 16 + py, out int d);
                if (d < kBand)
                    mixed[at] = Mix(own[at], isGround ? groundAcross : other[at], kBand - d);
            }
        }
        return mixed;
    }

    // The nearest cell of another land beside a pixel's own (-1: none), and how many pixels away it begins (0: right beside).
    private static int Across(int world, Land land, int px, int py, out int distance)
    {
        int cx = px / kCell, cy = py / kCell, nearest = -1;
        distance = int.MaxValue;
        for (int y = Math.Max(cy - 1, 0); y <= Math.Min(cy + 1, 7); y++)
            for (int x = Math.Max(cx - 1, 0); x <= Math.Min(cx + 1, 7); x++)
            {
                if (LandOf(world, y * 8 + x) == land)
                    continue;
                int dx = x < cx ? px - cx * kCell : x > cx ? x * kCell - 1 - px : 0;
                int dy = y < cy ? py - cy * kCell : y > cy ? y * kCell - 1 - py : 0;
                if (Math.Max(dx, dy) < distance)
                    (nearest, distance) = (y * 8 + x, Math.Max(dx, dy));
            }
        return nearest;
    }

    // As good as black: the chasms, which are not alike in every tile, and the outlines.
    private static bool IsBlack(uint color) => (color & 255) < 40 && (color >> 8 & 255) < 40 && (color >> 16 & 255) < 40;

    // Two colors mixed, the second one's part in 256ths.
    private static uint Mix(uint a, uint b, int part)
    {
        uint mixed = 0xff000000;
        for (int shift = 0; shift < 24; shift += 8)
        {
            int from = (int)(a >> shift & 255), to = (int)(b >> shift & 255);
            mixed |= (uint)(from + (to - from) * part / 256) << shift;
        }
        return mixed;
    }
}
