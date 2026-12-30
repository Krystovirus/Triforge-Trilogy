using System;
using Triforge.ZeldaGame;

namespace Triforge.Api;

/// <summary>
/// A room drawn by the game's own code from a definition, away from the screen (<see cref="GraphicsRegistry.RoomDrawing(RoomDefinition)"/>):
/// its tiles on both layers, what each one does, and their pictures in the room's graphics and colors. No sprite, no lamp, and nothing of
/// the room loaded now changes. To show a room before Link comes, to make a picture of a room of one's own, or to paint one another way.
/// Made on the game's thread (an event, a mod's Load); afterwards it can be read on any thread.
/// <code>
/// using System.Threading.Tasks;
///
/// // a room without its second layer's objects, as a picture made aside of the game
/// var room = Game.World.Rooms[RoomId.EasternPalace1FEntrance].Original;
/// room.Objects[1].Clear();
/// var drawing = Game.Graphics.RoomDrawing(room);
/// Task&lt;ModImage&gt; picture = Task.Run(() =&gt; drawing.Picture());
/// </code>
/// </summary>
public sealed class RoomDrawing
{
    /// <summary>How many 8 x 8 tiles a room is across and down: 64.</summary>
    public const int Tiles = 64;

    private readonly ushort[] _main, _upper, _vram, _colors;
    private readonly byte[] _kinds;
    private readonly TileRegistry.RoomPieceLooks _looks;
    private readonly TileLook.Source _own;

    internal RoomDrawing((ushort[] main, ushort[] upper, byte[] attr) drawn, (ushort[] vram, ushort[] cgram) look, TileRegistry.RoomPieceLooks looks, TileLook.Source own)
    {
        (_looks, _own) = (looks, own);
        (_main, _upper, _kinds) = drawn;
        (_vram, _colors) = look;
    }

    // Its pots and hammer pegs (TilePatch.OfRoom).
    internal System.Collections.Generic.List<ZeldaGame.RoomPieces.Loose> Loose { get; init; } = new();

    private static int Index(int x, int y) => (uint)x < Tiles && (uint)y < Tiles ? y * Tiles + x
        : throw new ArgumentOutOfRangeException(nameof(x), $"tile {x}, {y}: a room has {Tiles} x {Tiles}");

    /// <summary>
    /// The tile at (x, y), in 8 x 8 tiles from the room's top left, as the console writes one: its number in the room's graphics (bits 0-9),
    /// its palette (10-12), in front of the sprites (13), turned left to right (14), upside down (15). For <see cref="DrawTile"/>.
    /// </summary>
    /// <param name="x">Tiles from the left, 0-63.</param>
    /// <param name="y">Tiles from the top, 0-63.</param>
    /// <param name="upper">The second layer's instead of the main one's (the floor and the walls).</param>
    public ushort TileAt(int x, int y, bool upper = false) => (upper ? _upper : _main)[Index(x, y)];

    /// <summary>The look the piece that draws this tile has of its own (<see cref="RoomObject.Look"/>); null: the room's.</summary>
    public TileLook LookAt(int x, int y, bool upper = false) => _looks?.At(Index(x, y) + (upper ? 4096 : 0), TileAt(x, y, upper))?.In(_own);

    /// <summary>What the main layer's tile at (x, y) does: a floor, a wall, a pit... (a value the enum has no name for is the game's own).</summary>
    public TileBehavior BehaviorAt(int x, int y) => (TileBehavior)_kinds[Index(x, y)];

    /// <summary>
    /// Draws a tile (<see cref="TileAt"/>, or one of the same form) into pixels (0xAABBGGRR): 8 x 8 of them from <paramref name="at"/>, rows
    /// <paramref name="stride"/> apart. What the tile leaves see-through stays as it was.
    /// </summary>
    public void DrawTile(ushort tile, uint[] pixels, int at = 0, int stride = 8) => GraphicsRegistry.Char(_vram, _colors, tile, pixels, at, stride);

    /// <summary>A part of the room, the second layer over the main one, in 8 x 8 tiles from its top left (left out: the whole room, 512 x 512 pixels).</summary>
    public ModImage Picture(int x = 0, int y = 0, int width = Tiles, int height = Tiles) =>
        new(width * 8, height * 8, Pixels(x, y, width, height, true, true));

    /// <summary>
    /// The pixels (0xAABBGGRR) of a part of the room, in 8 x 8 tiles from its top left: <c>width * 8</c> a row. One layer alone is see-through
    /// where it shows nothing; both together have the black under them.
    /// </summary>
    public uint[] Pixels(int x, int y, int width, int height, bool main, bool upper)
    {
        if (x < 0 || y < 0 || width < 1 || height < 1 || x + width > Tiles || y + height > Tiles)
            throw new ArgumentOutOfRangeException(nameof(width), $"a part of the room's {Tiles} x {Tiles} tiles");
        int stride = width * 8;
        var px = new uint[stride * height * 8];
        if (main && upper)
            Array.Fill(px, 0xff000000u);
        for (int ty = 0; ty < height; ty++)
            for (int tx = 0; tx < width; tx++)
            {
                int from = (y + ty) * Tiles + x + tx, at = ty * 8 * stride + tx * 8;
                if (main) Draw(false);
                if (upper) Draw(true);

                void Draw(bool second)
                {
                    ushort tile = (second ? _upper : _main)[from];
                    if (_looks != null && LookAt(x + tx, y + ty, second) is { } look)
                    {
                        if (look.IsOfArea && !second)
                            for (int i = 0; i < 64; i++) px[at + (i >> 3) * stride + (i & 7)] = GraphicsRegistry.Rgba((ushort)(look.Ground & 0x7fff));
                        look.DrawTile(tile, px, at, stride);
                    }
                    else DrawTile(tile, px, at, stride);
                }
            }
        return px;
    }

    /// <summary>A lamp in the room's look, 16 x 16, burning or not (a drawing has none: the game puts them in as the room is entered).</summary>
    public ModImage Lamp(bool lit)
    {
        const int kUnlit = 0xec2, kLit = 0xeca;   // (four tiles, a column after the other)
        var px = new uint[256];
        for (int i = 0; i < 4; i++)
            DrawTile(Assets.GetAssetU16(Assets.kPredefinedTileData_idx, ((lit ? kLit : kUnlit) >> 1) + i), px, (i & 1) * 128 + (i >> 1) * 8, 16);
        return new ModImage(16, 16, px);
    }
}
