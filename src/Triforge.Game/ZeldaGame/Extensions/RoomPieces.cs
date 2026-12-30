using System;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.ZeldaGame;

/// <summary>
/// Which piece of a room drew each of its tiles (Dungeon.DrawRoomApart), what it drew there and what was there before it. A piece is known
/// by where it is in the room's data; <see cref="kFloor1"/>, <see cref="kFloor2"/> and <see cref="kLayout"/> are the room's own.
/// The tiles: 4096 of the main layer, then 4096 of the second.
/// </summary>
internal sealed class RoomPieces
{
    public const int kFloor1 = -1, kFloor2 = -2, kLayout = -3, Tiles = 8192;
    private const ushort kNotDrawn = 0xffff;   // (no tile of a room is written so)

    public readonly int[] Piece = new int[Tiles], PieceUnder = new int[Tiles];
    public readonly ushort[] Drawn = new ushort[Tiles], Under = new ushort[Tiles];
    private readonly ushort[] _before = new ushort[Tiles], _alone = new ushort[Tiles];
    private readonly byte[] _ram = new byte[g_ram.Length];

    /// <summary>A pot, a hammer peg...: its first tile, its state (0x1111 a pot, 0x4040 a peg), the four tiles it leaves (by row).</summary>
    internal readonly record struct Loose(int Tile, ushort State, ushort[] Under);

    public void FloorsDrawn()
    {
        Read(Drawn);
        for (int t = 0; t < Tiles; t++)
            (Piece[t], PieceUnder[t], Under[t]) = (t < 4096 ? kFloor1 : kFloor2, 0, kNotDrawn);
    }

    // Drawn twice: first where nothing is, for the tiles that it draws the same as they were.
    public void Draw(int piece, Action draw)
    {
        Read(_before);
        Buffer.BlockCopy(g_ram, 0, _ram, 0, _ram.Length);
        Array.Fill(g_ram, (byte)0xff, dung_bg2_offset, Tiles * 2);
        draw();
        Read(_alone);
        Buffer.BlockCopy(_ram, 0, g_ram, 0, _ram.Length);
        draw();
        Read(Drawn);
        for (int t = 0; t < Tiles; t++)
            if (Drawn[t] != _before[t] || _alone[t] != kNotDrawn)
                (PieceUnder[t], Under[t], Piece[t]) = (Piece[t], _before[t], piece);
    }

    private static void Read(ushort[] into) => Buffer.BlockCopy(g_ram, dung_bg2_offset, into, 0, Tiles * 2);
}
