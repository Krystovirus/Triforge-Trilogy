using System;
using Triforge.Classic;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1.Render;

internal sealed class TileImage : IDisposable, INamedThing
{
	private readonly byte[] _points;

	private readonly int _width;

	public string KeptName { get; }

	public (byte[] Points, int Stride) Sheet => (Points: _points, Stride: _width);

	public TileImage(Asset asset)
	{
		KeptName = asset.Filename;
		byte[] array = asset.ReadAllBytes();
		_width = BitConverter.ToInt32(array, 0);
		_points = array[8..];
	}

	public void Draw(int fromX, int fromY, int width, int height, int x, int y, ReadOnlySpan<uint> palette, DrawingFlags flags)
	{
		Graphics.Picture.Draw(_points, _width, fromX, fromY, width, height, x, y, palette, (flags & DrawingFlags.FlipHorizontal) != 0, (flags & DrawingFlags.FlipVertical) != 0, (flags & DrawingFlags.NoTransparency) != 0);
	}

	public void Dispose()
	{
	}
}
