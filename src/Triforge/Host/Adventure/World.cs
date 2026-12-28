using System;
using System.IO;

namespace Triforge.Host.Adventure;

// Layout references: z2rs, overworld_map.rs and extract_tables.rs. File offsets include iNES.
internal sealed class World
{
    internal const int Width = 64;
    internal readonly byte[][] Maps = new byte[4][];
    internal readonly byte[] Tiles = new byte[16*16*16];
    // 8x16 frames assembled once from the overworld CHR page.
    internal readonly byte[] Player = new byte[4 * 8 * 16];
    internal int Frame => Dx != 0 ? (Remaining is > 0 and <= 8 ? 0 : 1) : Dy < 0 ? 2 : 3;
    internal bool Mirror => Dx != 0 ? Dx < 0 : Remaining is > 0 and <= 8;
    internal int Region { get; private set; }
    internal int X { get; private set; }
    internal int Y { get; private set; }
    internal int Height => Maps[Region].Length / Width;
    internal int Remaining { get; private set; }
    internal int Dx { get; private set; }
    internal int Dy { get; private set; }
    internal int PixelX => X * 16 - Remaining * Dx;
    internal int PixelY => Y * 16 - Remaining * Dy;
    bool odd;
    readonly (int x,int y)[] starts = new (int,int)[4];

    internal World(byte[] file)
    {
        if (RomData.Cartridge.Read(file)?.Game != RomData.Cartridge.Second)
            throw new InvalidDataException("This is not a supported Adventure of Link cartridge.");
        var blocks = new[] { (0x506c,801,75,0x462f), (0x665c,743,60,0x610c),
                             (0x9056,794,75,0x862f), (0xa65c,743,60,0xa10c) };
        for (int i=0; i<blocks.Length; i++)
        {
            var (offset, size, rows, areas) = blocks[i];
            var map = Maps[i] = DecodeMap(file.AsSpan(offset, size), rows);
            int x = file[areas + 63] & 63, y = (file[areas] & 127) - 30;
            if (y < 0 || y >= rows || !Passable(map[y*Width+x]))
            {
                int at = Array.FindIndex(map,v => v == 2);
                if (at < 0) throw new InvalidDataException("Map has no entry.");
                (x,y) = (at % Width,at / Width);
            }
            starts[i] = (x,y);
        }
        // Decode the original 2x2 terrain mappings and both bitplanes once, not every frame.
        for (int i=0; i<16; i++)
        for (int y=0; y<16; y++)
        for (int x=0; x<16; x++)
        {
            int tile = file[0x7b3 + 4*i + 2*(x/8) + y/8];
            int line = 0x20010 + 17*4096 + 16*tile + y%8;
            int shift = 7-(x%8);
            Tiles[256*i+16*y+x] = (byte)(((file[line]>>shift)&1) | (((file[line+8]>>shift)&1)<<1));
        }
        for (int i = 0; i < Player.Length; i++)
        {
            int line = 0x20010 + 17 * 4096 + 0x74 * 16 + (i / 64) * 16 + (i / 8) % 8;
            int shift = 7 - i % 8;
            Player[i] = (byte)(((file[line] >> shift) & 1) | (((file[line + 8] >> shift) & 1) << 1));
        }
        Visit(0);
    }

    internal static byte[] DecodeMap(ReadOnlySpan<byte> encoded, int rows)
    {
        var map = new byte[Width * rows];
        int pos = 0;
        foreach (byte value in encoded)
        {
            int count = 1 + (value >> 4);
            if (pos + count > map.Length) throw new InvalidDataException("Map overflow.");
            map.AsSpan(pos,count).Fill((byte)(value & 15));
            pos += count;
        }
        if (pos != map.Length) throw new InvalidDataException("Truncated map.");
        return map;
    }

    internal void Visit(int index)
    {
        Region = index;
        (X,Y) = starts[index];
        Dx = Dy = Remaining = 0;
    }

    // Before boots, flute or hammer. The viewer can switch regions for inspection.
    static bool Passable(byte tile) => tile < 11;
    internal bool Walkable(int x,int y) => x >= 0 && x < Width && y >= 0 && y < Height && Passable(Maps[Region][y*Width+x]);
    internal void Tick(int dx, int dy)
    {
        odd = !odd;
        if (Remaining > 0)
        {
            if (Maps[Region][Y*Width+X] != 7 || odd) Remaining--;
            return;
        }
        if (dx != 0) dy=0;
        if ((dx|dy)==0 || dx is < -1 or > 1 || dy is < -1 or > 1 || !Walkable(X+dx,Y+dy)) return;
        X += Dx = dx;
        Y += Dy = dy;
        Remaining = 15;
    }

    internal byte[] Snapshot() => new byte[] { 1, (byte)Region, (byte)X, (byte)Y };
    internal bool Restore(byte[] position)
    {
        if (position.Length != 4 || position[0]!=1 || position[1]>=4) return false;
        int previous = Region;
        Region = position[1];
        if (!Walkable(position[2],position[3])) { Region=previous; return false; }
        X=position[2]; Y=position[3]; Dx=Dy=Remaining=0;
        return true;
    }
}
