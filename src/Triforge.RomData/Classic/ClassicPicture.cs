using System;
using System.Collections.Generic;

namespace Triforge.Classic;

public sealed class ClassicPicture
{
	public const int NesWidth = 256;

	public const int NesHeight = 240;

	private bool[] _plain = new bool[61440];

	private uint[] _flat = new uint[61440];

	private uint[] _signs = new uint[61440];

	private bool[] _shape = new bool[61440];

	private int _left;

	private int _top;

	private int _right = 256;

	private int _bottom = 240;

	private static readonly sbyte[] s_grain = MakeGrain();

	private static readonly Dictionary<uint, uint[]> s_soft = new Dictionary<uint, uint[]>();

	private static readonly Dictionary<uint, uint[]> s_ramps = new Dictionary<uint, uint[]>();

	public int Side { get; private set; }

	public int Width => 256 + 2 * Side;

	public int Height => 240;

	public uint[] Pixels { get; private set; } = new uint[61440];


	public ClassicLayer Into { get; set; } = ClassicLayer.Ground;


	public ClassicLayer[] Layers { get; private set; } = new ClassicLayer[61440];


	public uint[] Beings { get; private set; } = new uint[61440];


	public int WorldX { get; set; }

	public int WorldY { get; set; }

	public bool Modern { get; set; }

	public void Shape(int side)
	{
		if (side != Side)
		{
			Side = side;
			Pixels = new uint[Width * Height];
			Layers = new ClassicLayer[Pixels.Length];
			Beings = new uint[Pixels.Length];
			_signs = new uint[Pixels.Length];
			_shape = new bool[Pixels.Length];
			_plain = new bool[Pixels.Length];
			_flat = new uint[Pixels.Length];
			Unclip();
		}
	}

	public void Clip(int x, int y, int width, int height)
	{
		_left = Math.Clamp(x + Side, 0, Width);
		_right = Math.Clamp(x + Side + width, 0, Width);
		_top = Math.Clamp(y, 0, Height);
		_bottom = Math.Clamp(y + height, 0, Height);
	}

	public void Unclip()
	{
		int width = Width;
		int height = Height;
		_left = 0;
		_top = 0;
		_right = width;
		_bottom = height;
	}

	public void Fill(uint argb)
	{
		for (int i = _top; i < _bottom; i++)
		{
			if (_right <= _left)
			{
				break;
			}
			Pixels.AsSpan(i * Width + _left, _right - _left).Fill(Swapped(argb));
			Layers.AsSpan(i * Width + _left, _right - _left).Fill(ClassicLayer.None);
			Beings.AsSpan(i * Width + _left, _right - _left).Clear();
			_signs.AsSpan(i * Width + _left, _right - _left).Clear();
			_plain.AsSpan(i * Width + _left, _right - _left).Clear();
		}
	}

	public void Draw(byte[] points, int stride, int fromX, int fromY, int width, int height, int x, int y, ReadOnlySpan<uint> palette, bool flipX, bool flipY, bool solid)
	{
		x += Side;
		int num = Math.Max(0, _left - x);
		int num2 = Math.Min(width, _right - x);
		Span<uint> span = stackalloc uint[4];
		for (int i = 0; i < 4; i++)
		{
			span[i] = Swapped(palette[i]);
		}
		for (int j = Math.Max(0, _top - y); j < height && y + j < _bottom; j++)
		{
			int num3 = (fromY + (flipY ? (height - 1 - j) : j)) * stride;
			int num4 = (y + j) * Width + x;
			if (num3 < 0 || num3 + stride > points.Length)
			{
				continue;
			}
			for (int k = num; k < num2; k++)
			{
				int num5 = fromX + (flipX ? (width - 1 - k) : k);
				if ((uint)num5 < (uint)stride)
				{
					int num6 = points[num3 + num5];
					if (num6 != 0 || solid)
					{
						Put(num4 + k, span[num6], true);
					}
				}
			}
		}
	}

	public void Lay(uint[] picture, int width, int height, int x, int y, bool grey = false)
	{
		x += Side;
		int num = Math.Max(0, _left - x);
		int num2 = Math.Min(width, _right - x);
		for (int i = Math.Max(0, _top - y); i < height && y + i < _bottom; i++)
		{
			for (int j = num; j < num2; j++)
			{
				uint num3 = picture[i * width + j];
				if (num3 != 0)
				{
					if (grey)
					{
						uint num4 = (num3 & 0xFF) * 77 + ((num3 >> 8) & 0xFF) * 150 + ((num3 >> 16) & 0xFF) * 29 >> 8;
						num3 = 0xFF000000u | (num4 << 16) | (num4 << 8) | num4;
					}
					Put((y + i) * Width + x + j, num3, false);
				}
			}
		}
	}

	public void Put(int at, uint c, bool plain)
	{
		switch (Into)
		{
		case ClassicLayer.Being:
		case ClassicLayer.Fire:
			Beings[at] = c;
			Layers[at] = Into;
			break;
		case ClassicLayer.Sign:
			_signs[at] = c;
			break;
		default:
			Pixels[at] = c;
			Layers[at] = Into;
			Beings[at] = (_signs[at] = 0u);
			_plain[at] = plain;
			break;
		}
	}

	public void Finish()
	{
		if (Modern)
		{
			Grain();
			Round();
		}
		int w = Width;
		for (int i = 0; i < Pixels.Length; i++)
		{
			if (Beings[i] != 0)
			{
				Pixels[i] = Beings[i];
			}
		}
		if (Modern)
		{
			int y;
			for (y = 0; y < Height; y++)
			{
				int x;
				for (x = 0; x < w; x++)
				{
					int at = y * w + x;
					if (_signs[at] == 0 && Layers[at] != 0 && (Sign(-1, 0) || Sign(1, 0) || Sign(0, -1) || Sign(0, 1) || Sign(-1, -1)))
					{
						Pixels[at] = Paint.Dim(Pixels[at], 0.22f);
						Layers[at] = ClassicLayer.Sign;
					}
					bool Sign(int dx, int dy)
					{
						bool flag = (uint)(x + dx) < (uint)w && (uint)(y + dy) < (uint)Height;
						if (flag)
						{
							uint num = _signs[at + dy * w + dx];
							bool flag2 = ((num == 0 || num == 4278190080u) ? true : false);
							flag = !flag2;
						}
						return flag;
					}
				}
			}
		}
		for (int j = 0; j < Pixels.Length; j++)
		{
			if (_signs[j] != 0 && (!Modern || _signs[j] != 4278190080u || Layers[j] == ClassicLayer.None))
			{
				Pixels[j] = _signs[j];
				Layers[j] = ClassicLayer.Sign;
				Beings[j] = 0u;
			}
		}
	}

	private static sbyte[] MakeGrain()
	{
		sbyte[] array = new sbyte[4096];
		int y;
		for (y = 0; y < 64; y++)
		{
			int x;
			for (x = 0; x < 64; x++)
			{
				float num = (Round(9f, 81) - 0.5f) * 1.5f + (Round(2.4f, 82) - 0.5f) * 1.5f;
				array[y * 64 + x] = (sbyte)((num > 0.42f) ? 1 : ((num < -0.42f) ? (-1) : 0));
			}
			float Round(float size, int what)
			{
				float num2 = (float)x / 64f;
				float num3 = (float)y / 64f;
				float k = 64f / size;
				return A(num2, num3) * (1f - num2) * (1f - num3) + A(num2 + 1f, num3) * num2 * (1f - num3) + A(num2, num3 + 1f) * (1f - num2) * num3 + A(num2 + 1f, num3 + 1f) * num2 * num3;
				float A(float i, float j)
				{
					return Paint.Noise(i * k, j * k, what);
				}
			}
		}
		return array;
	}

	private void Grain()
	{
		int width = Width;
		int height = Height;
		Array.Copy(Pixels, _flat, Pixels.Length);
		uint num = 0u;
		uint[] array = Array.Empty<uint>();
		for (int i = 0; i < height; i++)
		{
			int num2 = ((i + WorldY) & 0x3F) * 64;
			for (int j = 0; j < width; j++)
			{
				int num3 = i * width + j;
				if (!_plain[num3])
				{
					continue;
				}
				uint num4 = _flat[num3];
				bool num5 = num4 == 4278190080u;
				uint num6 = ((i > 0) ? _flat[num3 - width] : num4);
				uint num7 = ((i < height - 1) ? _flat[num3 + width] : num4);
				uint num8 = ((j > 0) ? _flat[num3 - 1] : num4);
				uint num9 = ((j < width - 1) ? _flat[num3 + 1] : num4);
				if (num5)
				{
					uint num10 = ((num6 != num4) ? num6 : ((num8 != num4) ? num8 : ((num7 != num4) ? num7 : ((num9 != num4) ? num9 : num4))));
					if (num10 != num4)
					{
						if (num10 != num)
						{
							array = SoftRamp(num = num10);
						}
						Pixels[num3] = array[0];
					}
					continue;
				}
				if (num4 != num)
				{
					array = SoftRamp(num = num4);
				}
				int num11 = 3 + s_grain[num2 + ((j - Side + WorldX) & 0x3F)];
				int num12 = Light(num4);
				if ((num6 != num4 && Light(num6) < num12) || (num8 != num4 && Light(num8) < num12))
				{
					num11++;
				}
				if ((num7 != num4 && Light(num7) < num12) || (num9 != num4 && Light(num9) < num12))
				{
					num11--;
				}
				Pixels[num3] = array[Math.Clamp(num11, 1, 5)];
			}
		}
	}

	private static int Light(uint c)
	{
		return (int)((c & 0xFF) * 3 + ((c >> 8) & 0xFF) * 6 + ((c >> 16) & 0xFF));
	}

	private static uint[] SoftRamp(uint c)
	{
		if (s_soft.TryGetValue(c, out uint[] value))
		{
			return value;
		}
		int num = Light(c) / 10;
		uint b = Paint.Rgb(num, num, num);
		uint num2 = Paint.Mix(c, b, 0.24f);
		uint[] array = Paint.Ramp(num2);
		value = new uint[7];
		for (int i = 0; i < value.Length; i++)
		{
			value[i] = ((i == 0) ? array[0] : Paint.Mix(num2, array[i], 0.62f));
		}
		return s_soft[c] = value;
	}

	private static uint[] RampOf(uint c)
	{
		if (!s_ramps.TryGetValue(c, out uint[] value))
		{
			value = (s_ramps[c] = Paint.Ramp(c));
		}
		return value;
	}

	private void Round()
	{
		int width = Width;
		int height = Height;
		int num = width;
		int num2 = -1;
		int num3 = height;
		int num4 = -1;
		for (int i = 0; i < height; i++)
		{
			for (int j = 0; j < width; j++)
			{
				int num5 = i * width + j;
				if (_shape[num5] = Beings[num5] != 0 && Layers[num5] == ClassicLayer.Being)
				{
					int num6 = Math.Min(num, j);
					int num7 = Math.Max(num2, j);
					int num8 = Math.Min(num3, i);
					num4 = Math.Max(num4, i);
					num3 = num8;
					num2 = num7;
					num = num6;
				}
			}
		}
		if (num2 < 0)
		{
			return;
		}
		int num9 = Math.Max(0, num - 1);
		int num10 = Math.Min(width - 1, num2 + 1);
		int num11 = Math.Max(0, num3 - 1);
		num4 = Math.Min(height - 1, num4 + 1);
		num3 = num11;
		num2 = num10;
		num = num9;
		int rw = num2 - num + 1;
		int rh = num4 - num3 + 1;
		bool[] part = new bool[rw * rh];
		for (int k = 0; k < rh; k++)
		{
			Array.Copy(_shape, (num3 + k) * width + num, part, k * rw, rw);
		}
		float[] array = Paint.Relief(part, rw, rh, 5);
		uint[] array2 = new uint[rw * rh];
		int y;
		for (y = 0; y < rh; y++)
		{
			int x;
			for (x = 0; x < rw; x++)
			{
				int a = y * rw + x;
				int num12 = (num3 + y) * width + num + x;
				if (!part[a])
				{
					if (Beings[num12] == 0 && (In(-1, 0) || In(1, 0) || In(0, -1) || In(0, 1)))
					{
						int num13 = (In(0, -1) ? (num12 - width) : (In(0, 1) ? (num12 + width) : (In(-1, 0) ? (num12 - 1) : (num12 + 1))));
						array2[a] = RampOf(Beings[num13])[0];
					}
					continue;
				}
				uint num14 = Beings[num12];
				float num15 = ((In(0, -1) && Beings[num12 - width] != num14) ? (-0.7f) : 0f);
				if (In(0, 1) && Beings[num12 + width] != num14)
				{
					num15 += 0.35f;
				}
				if (In(1, 0) && Beings[num12 + 1] != num14)
				{
					num15 -= 0.3f;
				}
				array2[a] = RampOf(num14)[Math.Clamp((int)MathF.Round(3.2f + array[a] * 2.2f + num15), 1, 6)];
				bool In(int dx, int dy)
				{
					if ((uint)(x + dx) < (uint)rw && (uint)(y + dy) < (uint)rh)
					{
						return part[a + dy * rw + dx];
					}
					return false;
				}
			}
		}
		for (int l = 0; l < rh; l++)
		{
			for (int m = 0; m < rw; m++)
			{
				uint num16 = array2[l * rw + m];
				if (num16 != 0)
				{
					int num17 = (num3 + l) * width + num + m;
					Beings[num17] = num16;
					Layers[num17] = ClassicLayer.Being;
				}
			}
		}
	}

	public void Dim(int x, int y, int width, int height, int keep)
	{
		for (int i = Math.Max(0, y); i < Math.Min(Height, y + height); i++)
		{
			for (int j = Math.Max(0, x + Side); j < Math.Min(Width, x + Side + width); j++)
			{
				uint num = Pixels[i * Width + j];
				Pixels[i * Width + j] = 0xFF000000u | (((uint)((int)(num & 0xFF00FF) * keep) >> 8) & 0xFF00FFu) | ((((num >> 8) & 0xFF) * (uint)keep) & 0xFF00u);
			}
		}
	}

	private static uint Swapped(uint argb)
	{
		return 0xFF000000u | ((argb & 0xFF) << 16) | (argb & 0xFF00u) | ((argb >> 16) & 0xFFu);
	}
}
