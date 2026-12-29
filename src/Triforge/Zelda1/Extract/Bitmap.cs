using System;
using System.Drawing;
using System.Runtime.CompilerServices;

namespace Triforge.Zelda1.Extract;

internal sealed class Bitmap : IDisposable
{
	private readonly int _width;
	private readonly int _height;
	private readonly int[] _colours;

	public int Width => _width;
	public int Height => _height;

	public Bitmap(int width, int height)
	{
		_width = width;
		_height = height;
		_colours = new int[_width * _height];
	}

	public void SetPixel(int x, int y, Color c)
	{
		_colours[y * _width + x] = c.ToArgb();
	}

	public Color GetPixel(int x, int y)
	{
		return Color.FromArgb(_colours[y * _width + x]);
	}

	public void Blacken(int x, int y, int w, int h)
	{
		for (int i = y; i < y + h; i++)
		{
			_colours.AsSpan(i * _width + x, w).Fill(Color.Black.ToArgb());
		}
	}

	public byte[] ToBytes()
	{
		byte[] array = new byte[8 + _colours.Length];
		BitConverter.TryWriteBytes(array.AsSpan(0), _width);
		BitConverter.TryWriteBytes(array.AsSpan(4), _height);
		for (int i = 0; i < _colours.Length; i++)
		{
			array[8 + i] = (byte)(((uint)_colours[i] >> 24 != 0) ? ((byte)((uint)(((_colours[i] >> 16) & 0xFF) / 16) & 3u)) : 0);
		}
		return array;
	}

	public void Dispose()
	{
	}
}
