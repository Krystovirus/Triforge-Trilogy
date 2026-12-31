using System;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Hd;
using Triforge.Snes;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.View3D;

/// <summary>
/// The 3D view: the ground around the camera as the game has it, read and never written. A window of 8 x 8 tiles in the
/// world: what each tile shows (the game's own picture of it, the open world's or a mod's) and what it is (floor, wall,
/// water, pit...). A room is read whole; outdoors the window follows the camera in steps of 64 pixels.
/// Everything built from it (<see cref="Shape"/>) reads this object alone, never the game's memory.
/// </summary>
internal sealed class Ground
{
    public const int Columns = 96, Rows = 80, Width = Columns * 8, Height = Rows * 8, Tiles = Columns * Rows;

    /// <summary>World pixel of the window's top left.</summary>
    public int Left, Top;
    public bool Indoors;
    /// <summary>The place: a room's number, or 0x10000 + the area's for the land outside.</summary>
    public int Place = -1;
    /// <summary>What the game draws where nothing is, and between the leaves of the trees (RGBA).</summary>
    public uint Backdrop;
    /// <summary>
    /// RGBA, a pixel each; A 0 where the game shows nothing. Four pictures of the window under each other: what shows (the two
    /// layers together); in a room each layer by itself (<see cref="Sheet.Row"/>); and what would show if nothing stood there
    /// (<see cref="BareRow"/>: the plate under a pot, the floor under a table, the ground under a bush).
    /// </summary>
    public readonly uint[] Pixels = new uint[Width * Height * 4];
    public const int BareRow = Height * 3;
    /// <summary>The ground knows what lies under the thing on this tile (elsewhere that picture is what shows).</summary>
    public readonly bool[] Bare = new bool[Tiles];
    /// <summary>The rows of tiles in <see cref="Pixels"/> that changed since somebody cleared them (<see cref="Skin"/>).</summary>
    public readonly bool[] Changed = new bool[Rows * 4];
    /// <summary>The game's number for what each tile is.</summary>
    public readonly byte[] Kind = new byte[Tiles];
    /// <summary>How each tile shows: <see cref="Below"/>, <see cref="Above"/>...</summary>
    public readonly byte[] Shown = new byte[Tiles];
    public const byte Here = 1, Above = 2, Below = 4;   // the ground is there; the layer above has something; what shows is the floor below
    /// <summary>Outside: the game's number of the 16 x 16 block a tile is a quarter of (map16; -1 where it has none, and in a room).</summary>
    public readonly int[] Block = new int[Tiles];
    /// <summary>What each tile is a part of (<see cref="Atlas"/>).</summary>
    public readonly What[] What = new What[Tiles];
    /// <summary>One of a room's two layers by itself.</summary>
    public sealed class Sheet(int row)
    {
        /// <summary>Where its picture begins in <see cref="Pixels"/>: add it to a texture coordinate's row.</summary>
        public readonly int Row = row;
        public readonly bool[] Here = new bool[Tiles];
        public readonly byte[] Kind = new byte[Tiles];
        public readonly int[] Entry = new int[Tiles];
        /// <summary>The room's piece that laid it (<see cref="Room"/>.All; -1: nobody knows).</summary>
        public readonly int[] Piece = new int[Tiles];
        public readonly What[] What = new What[Tiles];
    }
    /// <summary>In a room: the layer Link mostly walks on, and the other one.</summary>
    public readonly Sheet Main = new(Height), Second = new(Height * 2);
    /// <summary>How the second layer lies: not there, over the main one (bridges, arches, rails), or a floor below seen through its holes.</summary>
    public Lies SecondLies;
    public enum Lies { Nowhere, Above, Below }
    /// <summary>The pieces the room is made of.</summary>
    public readonly Pieces Room = new();
    /// <summary>Grows each time the pictures, or what the tiles are, changed.</summary>
    public int PixelVersion, ShapeVersion;

    private readonly ushort[] _low = new ushort[64], _high = new ushort[64], _one = new ushort[64], _under = new ushort[64];
    private readonly ulong[] _was = new ulong[Tiles];

    public static int At(int x, int y) => y * Columns + x;
    public static bool Inside(int x, int y) => (uint)x < Columns && (uint)y < Rows;

    /// <summary>Reads what changed since the last picture.</summary>
    public void Read()
    {
        var ppu = ZeldaRtl.Env.ppu;
        bool indoors = player_is_indoors != 0;
        int camX = BG2HOFS_copy2, camY = BG2VOFS_copy2, left, top, place;
        if (indoors)
        {
            (left, top) = ((camX + 128 & ~0x1ff) - 128, (camY + 112 & ~0x1ff) - 64);
            place = dungeon_room_index;
        }
        else
        {
            (left, top) = ((camX + 128 & ~63) - Width / 2, (camY + 112 & ~63) - Height / 2);
            place = 0x10000 + overworld_area_index;
        }
        bool moved = left != Left || top != Top || indoors != Indoors || indoors && place != Place;
        if (indoors && (!Indoors || place != Place)) Room.Read(place);
        (Left, Top, Place, Indoors) = (left, top, place, indoors);
        uint back = Rgba((ushort)(ppu.cgram[0] | 0x8000));
        bool pixels = moved || back != Backdrop, shape = moved;
        Backdrop = back;
        // The layer above the ground (BG1): over it, or, where the game only lets it show through the holes (the sub
        // screen's), a floor below.
        bool upper = indoors && (TM_copy & 1) != 0, below = indoors && !upper && (TS_copy & 1) != 0;
        var lies = upper ? Lies.Above : below ? Lies.Below : Lies.Nowhere;
        shape |= lies != SecondLies;
        SecondLies = lies;
        for (int ty = 0; ty < Rows; ty++)
            for (int tx = 0; tx < Columns; tx++)
            {
                int wx = left + tx * 8, wy = top + ty * 8, at = At(tx, ty), block = -1;
                bool inside = !indoors || (uint)(tx * 8 - 128) < 512 && (uint)(ty * 8 - 64) < 512;
                byte kind = 0, shown = 0;
                Array.Clear(_low);
                Array.Clear(_high);
                if (inside && wx >= 0 && wy >= 0)
                {
                    int attr = indoors ? RoomTiles.Attr(wx, wy, 0) : OwExtTilemap.TileAttr(wx, wy);
                    if (!indoors) block = OwExtTilemap.Map16At(wx, wy);
                    kind = (byte)(attr < 0 ? 0 : attr);
                    if (attr >= 0 && ppu.TileColorsAt(1, wx, wy, _low, out _)) shown |= Here;
                    if (upper && ppu.TileColorsAt(0, wx, wy, _high, out _) && Any(_high)) shown |= Above;
                    if (below && !Any(_low) && ppu.TileColorsAt(0, wx, wy, _low, out _))
                    {
                        kind = (byte)RoomTiles.Attr(wx, wy, 0x1000);
                        shown = Below;
                    }
                }
                if (indoors) shape |= Apart(ppu, wx, wy, at, inside, upper || below);
                int bare = shown == 0 ? -1 : indoors ? BareWord(at, shown) : Atlas.BareBlock(block) is > 0 and var b
                    ? Assets.GetAssetU16(Assets.kMap16ToMap8_idx, b * 4 + ((wy & 8) >> 2) + (wx >> 3 & 1)) : -1;
                ulong sum = 1469598103934665603UL ^ kind ^ (uint)(bare + 1) << 8;
                int first = ty * 8 * Width + tx * 8;
                for (int i = 0; i < 64; i++)
                {
                    ushort c = _high[i] != 0 ? _high[i] : _low[i];
                    sum = (sum ^ c) * 1099511628211UL;
                }
                if (Kind[at] != kind || Shown[at] != shown || Block[at] != block || Bare[at] != bare >= 0)
                {
                    (Kind[at], Shown[at], Block[at], Bare[at]) = (kind, shown, block, bare >= 0);
                    shape = true;
                }
                if (!moved && _was[at] == sum)
                    continue;
                _was[at] = sum;
                pixels = Changed[ty] = Changed[BareRow / 8 + ty] = true;
                if (bare >= 0) ppu.GroundColors(bare, wx, wy, _under);
                for (int i = 0; i < 64; i++)
                {
                    int p = first + (i >> 3) * Width + (i & 7);
                    ushort c = _high[i] != 0 ? _high[i] : _low[i];
                    Pixels[p] = Rgba(c);
                    Pixels[p + BareRow * Width] = Rgba(bare < 0 ? c : _under[i] != 0 ? _under[i] : (shown & Above) != 0 ? _low[i] : (ushort)0);
                }
            }
        if (pixels) PixelVersion++;
        if (!shape) return;
        Atlas.Name(this);
        ShapeVersion++;
    }

    // The word under what stands on a room's tile (-1: nothing stands there, or nobody knows).
    private int BareWord(int at, byte shown)
    {
        bool second = (shown & (Above | Below)) != 0;
        var s = second ? Second : Main;
        if (s.Piece[at] < 0 || !Atlas.Stands(Room.All[s.Piece[at]].What)) return -1;
        ushort w = Room.Bare[(second ? Pieces.Size : 0) + (at / Columns - 8) * 64 + at % Columns - 16];
        return w != 0xffff ? w : second && Main.Here[at] ? Main.Entry[at] : -1;
    }

    // The room's two layers, each by itself. True: what a tile is has changed.
    private bool Apart(Ppu ppu, int wx, int wy, int at, bool inside, bool second)
    {
        bool changed = false;
        int room = inside ? (at / Columns - 8) * 64 + at % Columns - 16 : -1;
        for (int k = 0; k < 2; k++)
        {
            var s = k == 0 ? Main : Second;
            Array.Clear(_one);
            int entry = -1;
            bool here = inside && (k == 0 || second) && ppu.TileColorsAt(1 - k, wx, wy, _one, out entry) && Any(_one);
            byte kind = here ? (byte)Math.Max(0, RoomTiles.Attr(wx, wy, k * 0x1000)) : (byte)0;
            int piece = here ? Room.At(k * Pieces.Size + room, entry) : -1;
            if (s.Here[at] != here || s.Kind[at] != kind || s.Piece[at] != piece)
            {
                (s.Here[at], s.Kind[at], s.Piece[at]) = (here, kind, piece);
                changed = true;
            }
            s.Entry[at] = entry;
            int first = (s.Row + at / Columns * 8) * Width + at % Columns * 8;
            bool same = true;
            for (int i = 0; i < 64; i++)
            {
                uint c = Rgba(_one[i]);
                ref uint p = ref Pixels[first + (i >> 3) * Width + (i & 7)];
                if (p != c) (p, same) = (c, false);
            }
            if (!same) Changed[s.Row / 8 + at / Columns] = true;
        }
        return changed;
    }

    /// <summary>Which 16 x 16 square of the world a tile lies in: two tiles of the same one are the same block's.</summary>
    public int BlockOf(int tile) => (tile / Columns + (Top >> 3) >> 1) * 4096 + (tile % Columns + (Left >> 3) >> 1);

    private static uint Rgba(ushort c)
    {
        uint r = (uint)c & 31, g = (uint)c >> 5 & 31, b = (uint)c >> 10 & 31;
        return c == 0 ? 0u : 0xff000000 | (b << 3 | b >> 2) << 16 | (g << 3 | g >> 2) << 8 | (r << 3 | r >> 2);
    }

    private static bool Any(ushort[] colors)
    {
        foreach (ushort c in colors)
            if (c != 0) return true;
        return false;
    }

    /// <summary>A tile's picture has holes: what is behind it shows (between leaves, round a pot).</summary>
    public bool Holes(int tile)
    {
        int at = tile / Columns * 8 * Width + tile % Columns * 8;
        for (int y = 0; y < 8; y++)
            for (int x = 0; x < 8; x++)
                if (Pixels[at + y * Width + x] == 0) return true;
        return false;
    }
}
