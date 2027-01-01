using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;

namespace Triforge.Presentation.Ui;

/// <summary>
/// A picture in all its colors whose pixels are written as the game runs, in parts or whole: one a mod draws itself (a board, a graph, a
/// picture it makes). <see cref="UiPainter.Picture(HdPicture, Rectangle, Rectangle?, float)"/> shows it. Keep it and write in it again
/// rather than make another: it is a texture of the graphics card. Used from the game's own thread.
/// <code>
/// var board = new HdPicture(400, 300);
/// board.Write(new Rectangle(0, 0, 400, 300), pixels, 400);   // 0xAABBGGRR, each color times its alpha
/// ...
/// painter.Picture(board, new Rectangle(20, 20, 400, 300));
/// </code>
/// </summary>
public sealed class HdPicture : IDisposable
{
    private Texture2D _texture;
    private uint[] _whole;       // (written before there is a graphics card's texture, or as the card lost it)
    private uint[] _part = [];

    /// <summary>How the program sends pixels to the card (set by it; null: the library's own way).</summary>
    internal static Action<Texture2D, Rectangle, uint[]> Send { get; set; }

    /// <summary>A picture of that size, all see-through.</summary>
    public HdPicture(int width, int height)
    {
        if (width <= 0 || height <= 0)
            throw new ArgumentException("Bad picture size");
        (Width, Height, _whole) = (width, height, new uint[width * height]);
    }

    /// <summary>Its width, pixels.</summary>
    public int Width { get; }

    /// <summary>Its height, pixels.</summary>
    public int Height { get; }

    /// <summary>It is not to be drawn any more.</summary>
    public bool IsDisposed { get; private set; }

    /// <summary>Writes the pixels of a part of it, those the array has at the same place.</summary>
    /// <param name="part">The part, cut at the picture's edges.</param>
    /// <param name="pixels">0xAABBGGRR, each color times its alpha (see-through white at a half: 0x80808080).</param>
    /// <param name="row">How many pixels of the array make a row of the picture. The array's first is the picture's top left.</param>
    public void Write(Rectangle part, uint[] pixels, int row)
    {
        ArgumentNullException.ThrowIfNull(pixels);
        ObjectDisposedException.ThrowIf(IsDisposed, this);
        part = Rectangle.Intersect(part, new Rectangle(0, 0, Width, Height));
        if (part.IsEmpty)
            return;
        if (row < part.Right || pixels.Length < (part.Bottom - 1) * row + part.Right)
            throw new ArgumentException("The array is smaller than the part written");
        if (_texture is { IsDisposed: false })
        {
            int size = part.Width * part.Height;
            if (_part.Length < size)
                _part = new uint[size];
            for (int y = 0; y < part.Height; y++)
                Array.Copy(pixels, (part.Y + y) * row + part.X, _part, y * part.Width, part.Width);
            if (Send is { } send) send(_texture, part, _part);
            else _texture.SetData(0, part, _part, 0, size);
            return;
        }
        _whole ??= new uint[Width * Height];
        for (int y = 0; y < part.Height; y++)
            Array.Copy(pixels, (part.Y + y) * row + part.X, _whole, (part.Y + y) * Width + part.X, part.Width);
    }

    internal Texture2D On(GraphicsDevice gd)
    {
        if (IsDisposed)
            return null;
        if (_texture is not { IsDisposed: false })
        {
            _texture = new Texture2D(gd, Width, Height, false, SurfaceFormat.Color);
            _texture.SetData(_whole ?? new uint[Width * Height]);
            _whole = null;
        }
        return _texture;
    }

    /// <summary>Gives its memory back: it is not drawn any more.</summary>
    public void Dispose()
    {
        IsDisposed = true;
        _texture?.Dispose();
        (_texture, _whole, _part) = (null, null, []);
    }
}
