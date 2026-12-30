using System;
using System.Collections.Generic;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// A piece of scenery to put anywhere, indoors or outdoors (<see cref="TileRegistry.SetPatchInRoom"/>, <see cref="TileRegistry.SetPatch"/>):
/// 8 x 8 tiles of the game's with the look of any place. Cut from a room or an area, or laid tile by tile.
/// <code>
/// var pond = TilePatch.OfArea(AreaId.LakeHylia, 20, 12, 6, 4);             // map tiles of 16 pixels
/// var altar = TilePatch.OfRoom(RoomId.Sanctuary, 24, 8, 16, 12);           // room tiles of 8 pixels
/// var red = altar.With(TileLook.Of(RoomId.Sanctuary).WithPalette(4));      // the same in another of its palettes
/// </code>
/// </summary>
public sealed partial class TilePatch
{
    /// <summary>No tile there (<see cref="this[int, int]"/>).</summary>
    public const int None = -1;

    private readonly int[] _tiles;
    private readonly TileLook[] _looks;

    /// <summary>An empty one, to lay tiles in.</summary>
    /// <param name="look">The place its tiles are of (not <see cref="TileLook.Here"/>, which has no graphics of its own).</param>
    /// <param name="width">In tiles of 8 pixels.</param>
    /// <param name="height">In tiles of 8 pixels.</param>
    public TilePatch(TileLook look, int width, int height)
    {
        Look = Checked(look);
        if (width < 1 || height < 1) throw new ArgumentOutOfRangeException(nameof(width), $"{width} x {height}: at least one tile");
        (Width, Height) = (width, height);
        _tiles = new int[width * height];
        _looks = new TileLook[width * height];
        Array.Fill(_tiles, None);
    }

    /// <summary>Its width, in tiles of 8 pixels.</summary>
    public int Width { get; }
    /// <summary>Its height, in tiles of 8 pixels.</summary>
    public int Height { get; }
    /// <summary>The look its tiles have, all but those laid with another one.</summary>
    public TileLook Look { get; }

    /// <summary>
    /// The tile at a place, as the console writes one: its number in the look's graphics (bits 0-9), its palette (10-12), over Link (13),
    /// turned left to right (14), upside down (15). <see cref="None"/>: the place shows what it has.
    /// </summary>
    public int this[int x, int y]
    {
        get => _tiles[At(x, y)];
        set => _tiles[At(x, y)] = value < 0 ? None : value & 0xffff;
    }

    /// <summary>The look of the tile at a place.</summary>
    public TileLook LookAt(int x, int y) => _looks[At(x, y)] ?? Look;

    /// <summary>Gives one tile a look of its own (null: the patch's).</summary>
    public void SetLook(int x, int y, TileLook look) => _looks[At(x, y)] = look is null ? null : Checked(look);

    /// <summary>Lays a 16 x 16 tile of the overworld's maps, its top left at (x, y): for a patch with the look of an area.</summary>
    public TilePatch Lay(int x, int y, OverworldTile tile)
    {
        for (int q = 0; q < 4; q++)
            this[x + (q & 1), y + (q >> 1)] = WordOf((int)tile, q);
        LayLoose(x, y, (int)tile & 0xfff);
        return this;
    }

    /// <summary>A rectangle of an area as the game's data has it, in its map's tiles of 16 pixels (an area: 32 x 32, a large one 64 x 64).</summary>
    public static TilePatch OfArea(AreaId area, int x, int y, int width, int height)
    {
        var tiles = OverworldMap.Instance.KnownAreaMap(area);
        if (x < 0 || y < 0 || width < 1 || height < 1 || x + width > tiles.GetLength(1) || y + height > tiles.GetLength(0))
            throw new ArgumentOutOfRangeException(nameof(width), $"a part of the area's {tiles.GetLength(1)} x {tiles.GetLength(0)} tiles");
        var patch = new TilePatch(TileLook.Of(area), width * 2, height * 2);
        for (int ty = 0; ty < height; ty++)
            for (int tx = 0; tx < width; tx++)
                patch.Lay(tx * 2, ty * 2, (OverworldTile)tiles[y + ty, x + tx]);
        return patch;
    }

    /// <summary>A rectangle of a room as the game's data draws it, in tiles of 8 pixels (a room: 64 x 64).</summary>
    /// <param name="room">One of the game's, or a mod's as it is defined now.</param>
    /// <param name="x">Tiles from the left.</param>
    /// <param name="y">Tiles from the top.</param>
    /// <param name="width">In tiles.</param>
    /// <param name="height">In tiles.</param>
    /// <param name="upper">The second layer's tiles instead of the main one's (the floor and the walls); those that show nothing are left out.</param>
    public static TilePatch OfRoom(RoomId room, int x, int y, int width, int height, bool upper = false)
    {
        if (x < 0 || y < 0 || width < 1 || height < 1 || x + width > 64 || y + height > 64)
            throw new ArgumentOutOfRangeException(nameof(width), "a part of the room's 64 x 64 tiles");
        return OfRoom(room, RoomRegistry.Instance.AsMade(room), x, y, width, height, upper);
    }

    internal static TilePatch OfRoom(RoomId room, RoomDefinition d, int x, int y, int width, int height, bool upper)
    {
        var drawing = GraphicsRegistry.Instance.RoomDrawing(d);
        var patch = new TilePatch(TileLook.Of(room), width, height);
        for (int ty = 0; ty < height; ty++)
            for (int tx = 0; tx < width; tx++)
            {
                int tile = drawing.TileAt(x + tx, y + ty, upper);
                patch._looks[ty * width + tx] = drawing.LookAt(x + tx, y + ty, upper);
                if (!upper || Array.Exists(patch.LookAt(tx, ty).Square(tile, 0), c => c != 0))
                    patch[tx, ty] = tile;
            }
        foreach (var (tile, state, under) in drawing.Loose)
        {
            int px = (tile & 63) - x, py = (tile >> 6 & 63) - y;
            var kind = (state & 0xf0f0) switch { 0x1010 => LooseKind.Pot, 0x4040 => LooseKind.Peg, _ => (LooseKind?)null };
            if (kind == null || tile >= 4096 != upper || px < 0 || py < 0 || px + 2 > width || py + 2 > height) continue;
            var ground = new TilePatch(TileLook.Of(room), 2, 2);
            for (int q = 0; q < 4; q++) ground[q & 1, q >> 1] = under[q];
            for (int q = 0; q < 4; q++) if (patch._looks[(py + (q >> 1)) * width + px + (q & 1)] is { } own) ground.SetLook(q & 1, q >> 1, own);
            patch.SetLoose(px, py, kind.Value, ground);
        }
        return patch;
    }

    /// <summary>
    /// New tiles drawn by the mod: a picture of any size, in any colors, cut in tiles of 8 pixels (<see cref="TileLook.WithTile"/>). With several frames it moves.
    /// Beside the game's, or over them (<see cref="Paste"/>).
    /// </summary>
    /// <param name="picture">Its frames' sizes are multiples of 8.</param>
    /// <param name="behavior">What they do.</param>
    /// <param name="frameTime">Game frames each frame of the picture shows.</param>
    public static TilePatch OfPicture(ModImage picture, TileBehavior behavior = TileBehavior.Floor, int frameTime = 8)
    {
        ArgumentNullException.ThrowIfNull(picture);
        int width = picture.FrameWidth / 8, height = picture.FrameHeight / 8, count = width * height;
        if (picture.FrameWidth % 8 != 0 || picture.FrameHeight % 8 != 0) throw new ArgumentException($"{picture.FrameWidth} x {picture.FrameHeight}: multiples of 8", nameof(picture));
        const int kFree = 1024 - TileLook.FirstFreeTile;   // (the new tiles one look has room for)
        var none = TileLook.Here;
        TilePatch patch = null;
        for (int first = 0; first < count; first += kFree)
        {
            var tiles = new List<(int, ushort[][])>();
            for (int t = first; t < Math.Min(count, first + kFree); t++)
            {
                var frames = new ushort[Math.Max(1, picture.FrameCount)][];
                for (int f = 0; f < frames.Length; f++) frames[f] = TileLook.Cut(picture, f, t % width * 8, t / width * 8);
                tiles.Add((TileLook.FirstFreeTile + t - first, frames));
            }
            var look = none.WithNew(tiles, behavior, Math.Max(1, frameTime));
            patch ??= new TilePatch(TileLook.Of((AreaId)0), width, height);
            foreach (var (number, frames) in tiles)
            {
                int t = number - TileLook.FirstFreeTile + first;
                if (Array.TrueForAll(frames, f => Array.TrueForAll(f, c => c == 0))) continue;
                patch._tiles[t] = number;
                patch._looks[t] = look;
            }
        }
        return patch;
    }

    /// <summary>One 16 x 16 tile of the overworld's maps with an area's look: a tile to change and to put anywhere.</summary>
    public static TilePatch OfTile(AreaId look, OverworldTile tile) => new TilePatch(TileLook.Of(look), 2, 2).Lay(0, 0, tile);

    /// <summary>Lays another one over this one, its top left at (x, y); where it has no tile this one's stay. What is loose in it stays loose.</summary>
    public TilePatch Paste(TilePatch other, int x, int y)
    {
        ArgumentNullException.ThrowIfNull(other);
        if (x < 0 || y < 0 || x + other.Width > Width || y + other.Height > Height) throw new ArgumentOutOfRangeException(nameof(x), "inside of the patch");
        for (int ty = 0; ty < other.Height; ty++)
            for (int tx = 0; tx < other.Width; tx++)
                if (other[tx, ty] is >= 0 and var tile)
                {
                    this[x + tx, y + ty] = tile;
                    _looks[At(x + tx, y + ty)] = other.LookAt(tx, ty);
                    ClearLoose(x + tx, y + ty);
                }
        foreach (var l in other.LooseOnes)
            _loose[(x + l.X, y + l.Y)] = l with { X = x + l.X, Y = y + l.Y };
        return this;
    }

    /// <summary>The same tiles with another look, all of them.</summary>
    public TilePatch With(TileLook look)
    {
        var patch = new TilePatch(look, Width, Height);
        _tiles.CopyTo(patch._tiles, 0);
        foreach (var l in _loose.Values)
            patch._loose[(l.X, l.Y)] = l with { Under = l.Under?.With(look) };
        return patch;
    }

    /// <summary>What the tile at a place does in its own place: a floor, a wall, water...; null: no tile.</summary>
    public TileBehavior? BehaviorAt(int x, int y) => this[x, y] is >= 0 and var tile ? LookAt(x, y).BehaviorOf(tile) : null;

    /// <summary>It as a picture, see-through where there is no tile.</summary>
    public ModImage Picture()
    {
        var px = new uint[Width * Height * 64];
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
            {
                if (this[x, y] is not (>= 0 and var tile)) continue;
                int at = y * 64 * Width + x * 8;
                if (LookAt(x, y).IsOfArea && !LookAt(x, y).IsOwn(tile))
                    for (int i = 0; i < 64; i++) px[at + (i >> 3) * Width * 8 + (i & 7)] = GraphicsRegistry.Rgba((ushort)(LookAt(x, y).Ground & 0x7fff));
                LookAt(x, y).DrawTile(tile, px, at, Width * 8);
            }
        return new ModImage(Width * 8, Height * 8, px);
    }

    internal void Behave(bool indoors, Action<int, int, TileBehavior> set)
    {
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (this[x, y] is >= 0 and var tile && LookAt(x, y).BehaviorOf(tile, indoors) is { } does)
                    set(x, y, does);
    }

    private static TileLook Checked(TileLook look)
    {
        ArgumentNullException.ThrowIfNull(look);
        return look.IsHere || look.Colors.Kind == TileLook.Kind.Here ? throw new ArgumentException("a patch is of a place: TileLook.Of(...)", nameof(look)) : look;
    }

    private int At(int x, int y) => (uint)x < (uint)Width && (uint)y < (uint)Height ? y * Width + x
        : throw new ArgumentOutOfRangeException(nameof(x), $"tile {x}, {y} of {Width} x {Height}");
}
