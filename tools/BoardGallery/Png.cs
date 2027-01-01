using System.Buffers.Binary;
using System.IO.Compression;

/// <summary>Plain PNG files, 8 bits a color with the alpha: enough for the pictures of this tool.</summary>
internal static class Png
{
    public static (int W, int H, uint[] Pixels) Read(string file)
    {
        var all = File.ReadAllBytes(file).AsSpan();
        int w = BinaryPrimitives.ReadInt32BigEndian(all[16..]), h = BinaryPrimitives.ReadInt32BigEndian(all[20..]);
        if (all[24] != 8 || all[25] != 6 || all[28] != 0)
            throw new InvalidDataException(file + ": only 8 bits RGBA");
        using var packed = new MemoryStream();
        for (int at = 8; at < all.Length;)
        {
            int size = BinaryPrimitives.ReadInt32BigEndian(all[at..]);
            if (all.Slice(at + 4, 4).SequenceEqual("IDAT"u8))
                packed.Write(all.Slice(at + 8, size));
            at += size + 12;
        }
        packed.Position = 0;
        using var inflate = new ZLibStream(packed, CompressionMode.Decompress);
        var raw = new byte[(w * 4 + 1) * h];
        inflate.ReadExactly(raw);
        var to = new uint[w * h];
        var row = new byte[w * 4];
        var above = new byte[w * 4];
        for (int y = 0; y < h; y++, (above, row) = (row, above))
        {
            int from = y * (w * 4 + 1), kind = raw[from++];
            for (int x = 0; x < w * 4; x++)
            {
                int a = x >= 4 ? row[x - 4] : 0, b = above[x], c = x >= 4 ? above[x - 4] : 0, p = a + b - c, pa = Math.Abs(p - a), pb = Math.Abs(p - b), pc = Math.Abs(p - c);
                row[x] = (byte)(raw[from + x] + kind switch { 1 => a, 2 => b, 3 => (a + b) / 2, 4 => pa <= pb && pa <= pc ? a : pb <= pc ? b : c, _ => 0 });
            }
            for (int x = 0; x < w; x++)
                to[y * w + x] = BitConverter.ToUInt32(row, x * 4);
        }
        return (w, h, to);
    }

    /// <summary>Pixels whose colors are times their alpha.</summary>
    public static void Write(string file, int w, int h, uint[] pixels)
    {
        var raw = new byte[(w * 4 + 1) * h];
        for (int y = 0, at = 0; y < h; y++)
        {
            at++;
            for (int x = 0; x < w; x++, at += 4)
            {
                uint c = pixels[y * w + x], a = c >> 24;
                for (int k = 0; k < 3; k++)
                    raw[at + k] = a == 0 ? (byte)0 : (byte)Math.Min(255, (c >> k * 8 & 255) * 255 / a);
                raw[at + 3] = (byte)a;
            }
        }
        using var to = File.Create(file);
        to.Write([137, 80, 78, 71, 13, 10, 26, 10]);
        var head = new byte[13];
        BinaryPrimitives.WriteInt32BigEndian(head, w);
        BinaryPrimitives.WriteInt32BigEndian(head.AsSpan(4), h);
        (head[8], head[9]) = (8, 6);
        Chunk("IHDR"u8, head);
        using var packed = new MemoryStream();
        using (var deflate = new ZLibStream(packed, CompressionLevel.Fastest, true))
            deflate.Write(raw);
        Chunk("IDAT"u8, packed.ToArray());
        Chunk("IEND"u8, []);

        void Chunk(ReadOnlySpan<byte> name, byte[] data)
        {
            var whole = new byte[data.Length + 12];
            BinaryPrimitives.WriteInt32BigEndian(whole, data.Length);
            name.CopyTo(whole.AsSpan(4));
            data.CopyTo(whole, 8);
            BinaryPrimitives.WriteUInt32BigEndian(whole.AsSpan(data.Length + 8), Crc(whole.AsSpan(4, data.Length + 4)));
            to.Write(whole);
        }
    }

    private static uint Crc(ReadOnlySpan<byte> data)
    {
        uint c = 0xffffffff;
        foreach (byte b in data)
        {
            c ^= b;
            for (int k = 0; k < 8; k++)
                c = (c & 1) != 0 ? 0xedb88320 ^ c >> 1 : c >> 1;
        }
        return ~c;
    }
}
