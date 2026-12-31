using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Triforge.Snes;

namespace Triforge.ZeldaGame;

/// <summary>
/// Where something of the HUD shows: what the game has at (x, y) is at (x * Size + X, y * Size + Y), in the game's pixels (the
/// wide sides below 0 and past 256).
/// </summary>
public readonly record struct HudSpot(float Size, float X, float Y)
{
    /// <summary>Where the game has it, as big as the game has it.</summary>
    public static readonly HudSpot Usual = new(1, 0, 0);

    /// <summary>Nowhere: it is not in the picture.</summary>
    public static readonly HudSpot None = default;

    /// <summary>The pixels a box shows on.</summary>
    public (int X, int Y, int W, int H) Of(int x, int y, int w, int h)
    {
        const float hair = 0.01f;   // (what ends on a pixel's edge does not touch the next one)
        int left = (int)MathF.Floor(x * Size + X + hair), top = (int)MathF.Floor(y * Size + Y + hair);
        return (left, top, (int)MathF.Ceiling((x + w) * Size + X - hair) - left, (int)MathF.Ceiling((y + h) * Size + Y - hair) - top);
    }
}

/// <summary>
/// A picture's HUD at another size than the game's: its pieces and the mods' pictures on it, what shows at the same spot
/// together in a cell, laid out there as the game has it. The PPU draws none of it: the program does, over the finished
/// picture, with the screen's own pixels (Host/Rendering/HudLayer).
/// </summary>
public sealed class HudSheet
{
    /// <summary>What shows at one spot: its picture, and where the game has the first pixel of it.</summary>
    public sealed class Cell
    {
        public HudSpot Spot;
        public int X, Y;
        public Ppu.ExtImage Image;

        /// <summary>How much of what is under it shows, 0 to 1.</summary>
        public float Faint;

        internal readonly List<Ppu.ExtObj> Parts = new();   // front to back
        internal Ppu.ExtImage Coarse;                       // as it shows, in the game's pixels
    }

    /// <summary>The cells, the front one first.</summary>
    public readonly List<Cell> Cells = new();
    private readonly Stack<Cell> _free = new();

    /// <summary>How far the game's layer of the HUD has slid (the item menu coming down).</summary>
    public int SlidX, SlidY;

    /// <summary>How bright the picture is, 0 to 1.</summary>
    public float Light;

    /// <summary>The game cuts the layer line by line (the light closing on Link): only what is in <see cref="Open"/> shows.</summary>
    public bool Cut { get; private set; }

    /// <summary>With <see cref="Cut"/>, where the layer shows in the picture (X from -the side space).</summary>
    public readonly List<(int X, int Y, int W, int H)> Open = new();

    internal void Clear()
    {
        foreach (var cell in Cells)
        {
            cell.Parts.Clear();
            _free.Push(cell);
        }
        Cells.Clear();
        Open.Clear();
        Cut = false;
    }

    /// <summary>Something more at that spot, behind what is there already; its place as the game has it.</summary>
    internal void Add(in Ppu.ExtObj part, HudSpot spot)
    {
        var cell = Cells.Find(c => c.Spot == spot);
        if (cell == null)
        {
            cell = _free.TryPop(out var old) ? old : new Cell();
            (cell.Spot, cell.Faint) = (spot, part.Faint / 16f);
            Cells.Add(cell);
        }
        cell.Parts.Add(part);
    }

    /// <summary>All is there: the cells' pictures, in squares of <paramref name="squares"/> pixels (the game's mosaic; 1: none).</summary>
    internal void Compose(int squares)
    {
        foreach (var cell in Cells)
        {
            int left = int.MaxValue, top = int.MaxValue, right = int.MinValue, bottom = int.MinValue;
            foreach (ref var o in CollectionsMarshal.AsSpan(cell.Parts))
            {
                (left, top) = (Math.Min(left, o.X), Math.Min(top, o.Y));
                (right, bottom) = (Math.Max(right, o.X + o.Width), Math.Max(bottom, o.Y + o.Height));
            }
            (cell.X, cell.Y) = (left, top);
            Blank(ref cell.Image, right - left + squares - 1, bottom - top + squares - 1);
            var parts = CollectionsMarshal.AsSpan(cell.Parts);
            for (int n = parts.Length - 1; n >= 0; n--)   // (the front one last)
                Draw(cell, parts[n]);
            if (squares > 1)
                Squares(cell, squares);
        }
    }

    private static void Blank(ref Ppu.ExtImage image, int width, int height)
    {
        if (image == null || image.Width != width || image.Height != height)
            image = new Ppu.ExtImage(width, height, new ushort[width * height]);
        else
            Array.Clear(image.Pixels);
    }

    private static void Draw(Cell cell, in Ppu.ExtObj o)
    {
        for (int y = 0; y < o.Height; y++)
        {
            int from = (o.SrcY + (o.VFlip ? o.Height - 1 - y : y)) * o.Image.Width + o.SrcX;
            int to = (o.Y - cell.Y + y) * cell.Image.Width + o.X - cell.X;
            for (int x = 0; x < o.Width; x++)
            {
                ushort px = o.Image.Pixels[from + (o.HFlip ? o.Width - 1 - x : x)];
                if ((px & 0x8000) != 0)
                    cell.Image.Pixels[to + x] = px;
            }
        }
    }

    // Each square as its first pixel, the squares counted from the picture's corner as the console does. From the last pixel back:
    // the one a pixel becomes is before it, not written yet.
    private void Squares(Cell cell, int m)
    {
        static int Down(int v, int m) => v - (v % m + m) % m;
        var (px, w, h) = (cell.Image.Pixels, cell.Image.Width, cell.Image.Height);
        for (int y = h - 1; y >= 0; y--)
        {
            int row = Down(cell.Y + y - SlidY + 1, m) - 1 + SlidY - cell.Y;
            for (int x = w - 1; x >= 0; x--)
            {
                int column = Down(cell.X + x - SlidX, m) + SlidX - cell.X;
                px[y * w + x] = row < 0 || column < 0 ? (ushort)0 : px[row * w + column];
            }
        }
    }

    /// <summary>
    /// A cell as it shows, in the game's own pixels: for a mod that leaves out of what it draws over the picture what the HUD covers
    /// (it finds it among <see cref="Ppu.hudPieces"/>, as a piece moved).
    /// </summary>
    internal static Ppu.ExtObj Coarse(Cell cell)
    {
        var (x0, y0, w, h) = cell.Spot.Of(cell.X, cell.Y, cell.Image.Width, cell.Image.Height);
        Blank(ref cell.Coarse, w, h);
        for (int y = 0; y < h; y++)
        {
            int row = (int)MathF.Floor((y0 + y + 0.5f - cell.Spot.Y) / cell.Spot.Size) - cell.Y;
            if ((uint)row >= (uint)cell.Image.Height)
                continue;
            for (int x = 0; x < w; x++)
                if ((int)MathF.Floor((x0 + x + 0.5f - cell.Spot.X) / cell.Spot.Size) - cell.X is var column && (uint)column < (uint)cell.Image.Width)
                    cell.Coarse.Pixels[y * w + x] = cell.Image.Pixels[row * cell.Image.Width + column];
        }
        return new Ppu.ExtObj { Image = cell.Coarse, Width = w, Height = h, X = x0, Y = y0, OnlyTold = true };
    }

    /// <summary>What of a line of the picture shows (from 0), between those edges, those of <paramref name="closed"/>'s bits not.</summary>
    internal void CutLine(int line, ReadOnlySpan<short> edges, int count, byte closed)
    {
        Cut = true;
        for (int i = 0; i < count; i++)
        {
            int x = edges[i], w = edges[i + 1] - x;
            if ((closed & (1 << i)) != 0 || w <= 0)
                continue;
            // (as the line above: one box)
            int same = Open.Count - 1;
            while (same >= 0 && Open[same].Y + Open[same].H >= line && (Open[same].X != x || Open[same].W != w))
                same--;
            if (same >= 0 && Open[same].Y + Open[same].H == line)
                Open[same] = Open[same] with { H = Open[same].H + 1 };
            else
                Open.Add((x, line, w, 1));
        }
    }
}
