using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.ZeldaGame;

namespace Triforge.Host.Rendering;

/// <summary>
/// The HUD at another size than the game's (<see cref="HudSheet"/>), kept from the picture just drawn: its cells one under the
/// other in a texture, for <see cref="ShaderPipeline"/> to draw over the finished picture with the screen's own pixels.
/// </summary>
public sealed class HudLayer
{
    /// <summary>A cell: where it is in the textures; where the game has its first pixel; where it shows; how much of what is under it does.</summary>
    internal readonly record struct Cell(Rectangle In, int X, int Y, HudSpot Spot, float Faint);

    private const int kGap = 4;       // (a filter looks at a pixel's neighbours)
    private const int kStep = 16;     // (a counter wider by a figure: the same textures)

    private readonly GraphicsDevice _gd;
    private readonly TextureRing _colors = new(), _cover = new(), _even = new();
    private uint[] _pixels = Array.Empty<uint>(), _before = Array.Empty<uint>();
    private Point _size;
    private int _sent, _evenSent;
    private readonly List<Cell> _evenCells = new();

    public HudLayer(GraphicsDevice gd) => _gd = gd;

    /// <summary>The picture has its HUD at another size, and it shows.</summary>
    public bool Shown { get; private set; }

    internal readonly List<Cell> Cells = new();

    /// <summary>What is told of the sheet: <see cref="HudSheet.Light"/>, how far it has slid, the picture's side space.</summary>
    internal float Light { get; private set; }
    internal int SlidX { get; private set; }
    internal int SlidY { get; private set; }
    internal int Side { get; private set; }

    /// <summary>Only what is in <see cref="Open"/> shows (<see cref="HudSheet.Cut"/>).</summary>
    internal bool Cut { get; private set; }
    internal readonly List<Rectangle> Open = new();

    /// <summary>Changes with the pixels.</summary>
    internal int Version { get; private set; } = 1;

    /// <summary>How big the HUD is, 1 as the game has it.</summary>
    internal float Size => Cells.Count == 0 ? 1 : Cells[0].Spot.Size;

    /// <summary>The picture was just drawn: what is of its HUD.</summary>
    internal void Take(Snes.Ppu ppu)
    {
        Cells.Clear();
        Open.Clear();
        var sheet = ppu.hudSheet;
        Shown = sheet != null && sheet.Light > 0 && sheet.Cells.Count != 0;
        if (!Shown)
            return;
        (Light, SlidX, SlidY, Side, Cut) = (sheet.Light, sheet.SlidX, sheet.SlidY, ppu.ownLeftRight, sheet.Cut);
        foreach (var (x, y, w, h) in sheet.Open)
            Open.Add(new Rectangle(x, y, w, h));
        int wide = 0, high = kGap;
        foreach (var cell in sheet.Cells)
        {
            Cells.Add(new Cell(new Rectangle(kGap, high, cell.Image.Width, cell.Image.Height), cell.X, cell.Y, cell.Spot, cell.Faint));
            wide = Math.Max(wide, cell.Image.Width + 2 * kGap);
            high += cell.Image.Height + kGap;
        }
        var size = new Point((wide + kStep - 1) / kStep * kStep, (high + kStep - 1) / kStep * kStep);
        (_pixels, _before) = (_before, _pixels);
        if (_pixels.Length != size.X * size.Y)
            _pixels = new uint[size.X * size.Y];
        else
            Array.Clear(_pixels);
        for (int i = 0; i < Cells.Count; i++)
        {
            var (from, to) = (sheet.Cells[i].Image, Cells[i].In);
            for (int y = 0; y < from.Height; y++)
                for (int x = 0; x < from.Width; x++)
                    if (from.Pixels[y * from.Width + x] is var px && (px & 0x8000) != 0)
                        _pixels[(to.Y + y) * size.X + to.X + x] = Full(px) | Full(px >> 5) << 8 | Full(px >> 10) << 16 | 0xff000000u;
        }
        if (size != _size || !_pixels.AsSpan().SequenceEqual(_before))
            Version++;
        _size = size;
    }

    private static uint Full(int five) => (uint)((five & 31) << 3 | (five & 31) >> 2);

    /// <summary>Its colors (on black, nothing there: transparent), and what they cover (white).</summary>
    internal (Texture2D Colors, Texture2D Cover) Textures()
    {
        if (_sent != Version)
        {
            _sent = Version;
            _colors.Next(_gd, _size.X, _size.Y).Send(_pixels);
            var cover = new uint[_pixels.Length];
            for (int i = 0; i < cover.Length; i++)
                cover[i] = _pixels[i] == 0 ? 0xff000000u : 0xffffffffu;
            _cover.Next(_gd, _size.X, _size.Y).Send(cover);
        }
        return (_colors.Now, _cover.Now);
    }

    // ---------------------------------------------------------------- as the console would have it

    /// <summary>
    /// The HUD at its size in the console's own pixels, each the mean of what it holds: for the screens that show the picture beam by
    /// beam (a stroke of the HUD as thick everywhere). Its cells are where they show, at the size of the picture's pixels.
    /// </summary>
    internal (Texture2D Texture, List<Cell> Cells) Even()
    {
        var shown = Cells.ConvertAll(c => c.Spot.Of(c.X, c.Y, c.In.Width, c.In.Height));
        bool same = _evenSent == Version && _evenCells.Count == shown.Count;
        for (int i = 0; same && i < shown.Count; i++)
            same = _evenCells[i].X == shown[i].X && _evenCells[i].Y == shown[i].Y && _evenCells[i].In.Width == shown[i].W && _evenCells[i].In.Height == shown[i].H && _evenCells[i].Faint == Cells[i].Faint;
        if (same)
            return (_even.Now, _evenCells);
        _evenSent = Version;
        _evenCells.Clear();
        int wide = 0, high = kGap;
        for (int i = 0; i < shown.Count; i++)
        {
            var (x, y, w, h) = shown[i];
            _evenCells.Add(new Cell(new Rectangle(kGap, high, w, h), x, y, HudSpot.Usual, Cells[i].Faint));
            (wide, high) = (Math.Max(wide, w + 2 * kGap), high + h + kGap);
        }
        var pixels = new uint[wide * high];
        for (int i = 0; i < shown.Count; i++)
            Mean(Cells[i], _evenCells[i], pixels, wide);
        _even.Next(_gd, wide, high).Send(pixels);
        return (_even.Now, _evenCells);
    }

    private void Mean(Cell cell, Cell to, uint[] pixels, int wide)
    {
        float s = cell.Spot.Size, area = 1 / (s * s);
        for (int y = 0; y < to.In.Height; y++)
        {
            float top = (to.Y + y - cell.Spot.Y) / s - cell.Y, bottom = top + 1 / s;
            for (int x = 0; x < to.In.Width; x++)
            {
                float left = (to.X + x - cell.Spot.X) / s - cell.X, right = left + 1 / s;
                Vector4 sum = Vector4.Zero;
                for (int v = Math.Max(0, (int)MathF.Floor(top)); v < cell.In.Height && v < bottom; v++)
                    for (int u = Math.Max(0, (int)MathF.Floor(left)); u < cell.In.Width && u < right; u++)
                    {
                        float part = (Math.Min(right, u + 1) - Math.Max(left, u)) * (Math.Min(bottom, v + 1) - Math.Max(top, v));
                        sum += new Color(_pixels[(cell.In.Y + v) * _size.X + cell.In.X + u]).ToVector4() * part;
                    }
                pixels[(to.In.Y + y) * wide + to.In.X + x] = new Color(sum / area).PackedValue;
            }
        }
    }
}
