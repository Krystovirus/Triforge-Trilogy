using System;
using System.Threading.Tasks;
using Triforge.Classic;

namespace Triforge.Zelda2.Art;

internal sealed class SideLand
{
	public enum Kind : byte
	{
		Tile,
		Gone,
		Rock,
		Grass,
		Fringe,
		Leaves,
		Trunk,
		Sand,
		Earth,
		Bricks,
		WaterTop,
		Water
	}

	private const int Beyond = 256;

	private const int Across = 1536;

	private const int Down = 208;

	private const int Squares = 832;

	private const byte Empty = 0;

	private const byte Soil = 128;

	public const int Tones = 64;

	private readonly byte[] _points = new byte[319488];

	private readonly byte[] _codes = new byte[832];

	private readonly byte[] _open = new byte[319488];

	private readonly Kind[] _kinds = new Kind[256];

	private readonly Kind[] _at = new Kind[1248];

	private int _from = -1;

	private int _to;

	private int _bank = -1;

	private readonly uint[][] _ramps = new uint[5][]
	{
		new uint[64],
		new uint[64],
		new uint[64],
		new uint[64],
		new uint[64]
	};

	private readonly byte[] _colours = new byte[16];

	private static readonly (int Code, Kind What)[] s_fields = new(int, Kind)[17]
	{
		(66, Kind.Gone),
		(82, Kind.Rock),
		(83, Kind.Rock),
		(85, Kind.Rock),
		(144, Kind.Grass),
		(132, Kind.Fringe),
		(140, Kind.Leaves),
		(141, Kind.Leaves),
		(75, Kind.Trunk),
		(91, Kind.Trunk),
		(92, Kind.Trunk),
		(143, Kind.Sand),
		(128, Kind.WaterTop),
		(137, Kind.Water),
		(194, Kind.Gone),
		(195, Kind.Gone),
		(196, Kind.Gone)
	};

	private static readonly (int Code, Kind What)[] s_towns = new(int, Kind)[6]
	{
		(146, Kind.WaterTop),
		(83, Kind.Grass),
		(84, Kind.Grass),
		(196, Kind.Gone),
		(197, Kind.Gone),
		(198, Kind.Gone)
	};

	private static readonly (int Code, Kind What)[] s_palaces = new(int, Kind)[7]
	{
		(75, Kind.Bricks),
		(133, Kind.Earth),
		(131, Kind.WaterTop),
		(132, Kind.Water),
		(194, Kind.Gone),
		(195, Kind.Gone),
		(196, Kind.Gone)
	};

	public void Take(int bank, byte[] pictures, byte[] west)
	{
		if (bank == _bank)
		{
			return;
		}
		_bank = bank;
		Array.Clear(_kinds);
		Array.Clear(_codes);
		_from = -1;
		(int, Kind)[] array;
		switch (bank)
		{
		case 1:
		case 2:
			array = s_fields;
			break;
		case 3:
			array = s_towns;
			break;
		case 4:
			array = s_palaces;
			break;
		default:
			array = Array.Empty<(int, Kind)>();
			break;
		}
		(int, Kind)[] array2 = array;
		for (int i = 0; i < array2.Length; i++)
		{
			var (num, kind) = array2[i];
			if (bank != 2)
			{
				_kinds[num] = kind;
				continue;
			}
			for (int j = num & 0xC0; j < (num & 0xC0) + 64; j++)
			{
				if (((ReadOnlySpan<byte>)pictures.AsSpan(j * 4, 4)).SequenceEqual((ReadOnlySpan<byte>)west.AsSpan(num * 4, 4)))
				{
					_kinds[j] = kind;
				}
			}
		}
	}

	public Kind Of(int code)
	{
		return _kinds[code];
	}

	public void Update(Screen.Place place)
	{
		bool flag = _from != place.From || _to != place.To;
		int num = 96;
		int num2 = -1;
		for (int i = 0; i < 832; i++)
		{
			if (_codes[i] != place.Squares[i])
			{
				_codes[i] = place.Squares[i];
				int num3 = i / 208 * 256 + i % 16 * 16;
				if (num3 >= place.From && num3 < place.To)
				{
					int num4 = (num3 - place.From + 256) / 16;
					num = Math.Min(num, (num4 != 16) ? num4 : 0);
					num2 = Math.Max(num2, (num3 + 16 == place.To) ? 95 : num4);
				}
			}
		}
		int to;
		int from;
		if (flag)
		{
			from = place.From;
			to = place.To;
			_from = from;
			_to = to;
			num = 0;
			num2 = 95;
		}
		if (num2 < 0)
		{
			return;
		}
		for (int j = 0; j < 13; j++)
		{
			for (int k = 0; k < 96; k++)
			{
				_at[j * 96 + k] = _kinds[place.At(k * 16 - 256 + _from, j)];
			}
		}
		int num5 = Math.Max(0, num - 3) * 16;
		num2 = Math.Min(96, num2 + 4) * 16;
		num = num5;
		Depths(num, num2);
		to = num;
		from = num2;
		int right = from;
		int left = to;
		Parallel.For(0, 208, delegate(int y)
		{
			for (int l = left; l < right; l++)
			{
				_points[y * 1536 + l] = Point(l, y);
			}
		});
	}

	private Kind At(int x, int y)
	{
		return _at[(y >> 4) * 96 + (x >> 4)];
	}

	private static bool Solid(Kind k)
	{
		switch (k)
		{
		case Kind.Rock:
		case Kind.Grass:
		case Kind.Leaves:
		case Kind.Sand:
		case Kind.Earth:
		case Kind.Bricks:
			return true;
		default:
			return false;
		}
	}

	private void Depths(int from, int to)
	{
		for (int i = 0; i < 208; i++)
		{
			for (int j = from; j < to; j++)
			{
				int num = 60;
				if (!Solid(At(j, i)))
				{
					num = 0;
				}
				else
				{
					if (i > 0)
					{
						num = Math.Min(num, _open[(i - 1) * 1536 + j] + 1);
					}
					if (j > from)
					{
						num = Math.Min(num, _open[i * 1536 + j - 1] + 1);
					}
				}
				_open[i * 1536 + j] = (byte)num;
			}
		}
		for (int num2 = 207; num2 >= 0; num2--)
		{
			for (int num3 = to - 1; num3 >= from; num3--)
			{
				int num4 = _open[num2 * 1536 + num3];
				if (num2 < 207)
				{
					num4 = Math.Min(num4, _open[(num2 + 1) * 1536 + num3] + 1);
				}
				if (num3 < to - 1)
				{
					num4 = Math.Min(num4, _open[num2 * 1536 + num3 + 1] + 1);
				}
				_open[num2 * 1536 + num3] = (byte)num4;
			}
		}
	}

	private bool Free(int x, int y)
	{
		if ((uint)y < 208u && (uint)x < 1536u)
		{
			return _open[y * 1536 + x] == 0;
		}
		return false;
	}

	private int Up(int x, int y, int most)
	{
		for (int i = 1; i <= most; i++)
		{
			if (y - i < 0)
			{
				return most + 1;
			}
			if (_open[(y - i) * 1536 + x] == 0)
			{
				return i;
			}
		}
		return most + 1;
	}

	private byte Point(int x, int y)
	{
		return At(x, y) switch
		{
			Kind.Rock => Rock(x, y), 
			Kind.Grass => Grass(x, y), 
			Kind.Fringe => Fringe(x, y), 
			Kind.Leaves => Leaves(x, y), 
			Kind.Trunk => Trunk(x, y), 
			Kind.Sand => Sand(x, y), 
			Kind.Bricks => Bricks(x, y), 
			Kind.Earth => Earth(x, y), 
			_ => 0, 
		};
	}

	private static byte Tone(float v, bool soil = false)
	{
		return (byte)((soil ? 128u : 0u) | (uint)(1 + Math.Clamp((int)(v * 63f + 0.5f), 0, 63)));
	}

	private static (float Edge, float Dx, float Dy, int Which) Stone(float x, float y, float w, float h, int seed)
	{
		float num = x / w;
		float num2 = y / h;
		int num3 = (int)MathF.Floor(num);
		int num4 = (int)MathF.Floor(num2);
		float num5 = 99f;
		float num6 = 99f;
		float item = 0f;
		float item2 = 0f;
		uint num7 = 0u;
		for (int i = -1; i <= 1; i++)
		{
			for (int j = -1; j <= 1; j++)
			{
				uint num8 = Paint.Chance(num3 + j, num4 + i, seed);
				float num9 = num - ((float)(num3 + j) + 0.15f + (float)(num8 & 0xFFu) / 364f);
				float num10 = num2 - ((float)(num4 + i) + 0.15f + (float)((num8 >> 8) & 0xFFu) / 364f);
				float num11 = num9 * num9 + num10 * num10;
				if (num11 < num5)
				{
					float num12 = num5;
					num7 = num8;
					item2 = num10;
					item = num9;
					num5 = num11;
					num6 = num12;
				}
				else if (num11 < num6)
				{
					num6 = num11;
				}
			}
		}
		return (Edge: MathF.Sqrt(num6) - MathF.Sqrt(num5), Dx: item, Dy: item2, Which: (int)(num7 >> 16));
	}

	private static float Deep(int depth, float from, float over, float least)
	{
		return 1f - Math.Clamp(((float)depth - from) / over, 0f, 1f) * (1f - least);
	}

	private byte Rock(int x, int y)
	{
		int num = _open[y * 1536 + x];
		int num2 = Up(x, y, 4);
		float num3 = Paint.Noise((float)x / 5f, (float)y / 5f, 301);
		if (num2 > 4 && num <= 3 && (float)num <= num3 * 4.4f - 1f)
		{
			return 0;
		}
		float x2 = (float)x + Paint.Noise((float)x / 13f, (float)y / 13f, 302) * 8f;
		float y2 = (float)y + Paint.Noise((float)x / 11f, (float)y / 11f, 303) * 6f;
		(float Edge, float Dx, float Dy, int Which) tuple = Stone(x2, y2, 21f, 15f, 304);
		float item = tuple.Edge;
		float item2 = tuple.Dx;
		float item3 = tuple.Dy;
		int item4 = tuple.Which;
		float num4 = 0.56f - item2 * 0.26f - item3 * 0.46f + (float)((item4 & 0xF) - 7) / 90f + (Paint.Noise((float)x / 2.3f, (float)y / 2.3f, 305) - 0.5f) * 0.14f;
		if (item < 0.1f)
		{
			num4 = 0.13f;
		}
		else if (item < 0.2f)
		{
			num4 -= 0.13f;
		}
		num4 *= Deep(num, 6f, 44f, 0.42f);
		if (num2 == 1)
		{
			num4 = 0.96f - num3 * 0.12f;
		}
		else if (num2 == 2)
		{
			num4 = 0.8f;
		}
		else if (num2 <= 4)
		{
			num4 = Math.Max(num4, 0.62f);
		}
		else if (num <= 2)
		{
			num4 = ((Free(x - 1, y) || Free(x - 2, y)) ? 0.72f : 0.24f);
		}
		return Tone(num4);
	}

	private byte Grass(int x, int y)
	{
		int num = Up(x, y, 24);
		float num2 = 6f + Paint.Noise((float)x / 6f, 0.5f, 311) * 6f + (float)(Paint.Chance(x >> 1, 7, 312) % 5);
		if ((float)num <= num2)
		{
			float num3 = (float)(Paint.Chance(x, num >> 2, 313) & 7u) / 28f;
			float num4 = 0.86f - (float)num / num2 * 0.52f + num3 - 0.1f;
			if (num == 1)
			{
				num4 = 0.78f + num3;
			}
			return Tone(((float)num >= num2 - 1.5f) ? 0.16f : num4);
		}
		(float Edge, float Dx, float Dy, int Which) tuple = Stone((float)x + Paint.Noise((float)x / 9f, (float)y / 9f, 314) * 5f, y, 15f, 11f, 315);
		float item = tuple.Dx;
		float item2 = tuple.Dy;
		int item3 = tuple.Which;
		float num5 = 0.44f + (Paint.Noise((float)x / 7f, (float)y / 4f, 316) - 0.5f) * 0.24f + (Paint.Noise((float)x / 2f, (float)y / 2f, 317) - 0.5f) * 0.12f;
		if (item3 % 4 == 0)
		{
			float num6 = item * item + item2 * item2 * 1.4f;
			if (num6 < 0.075f)
			{
				num5 = 0.74f - item * 0.5f - item2 * 0.8f;
			}
			else if (num6 < 0.12f)
			{
				num5 = 0.18f;
			}
		}
		if ((float)num < num2 + 4f)
		{
			num5 *= 0.62f;
		}
		return Tone(num5 * Deep(num, 14f, 60f, 0.7f), true);
	}

	private byte Fringe(int x, int y)
	{
		int num = y & 0xF;
		float num2 = 10f - Paint.Noise((float)x / 11f, 1.5f, 321) * 9f - Paint.Noise((float)x / 4f, 2.5f, 322) * 3f + (float)(Paint.Chance(x, 3, 323) % 3);
		if ((float)num < num2)
		{
			return 0;
		}
		(float Edge, float Dx, float Dy, int Which) tuple = Stone(x, y, 7f, 6f, 324);
		float item = tuple.Edge;
		float item2 = tuple.Dx;
		float item3 = tuple.Dy;
		int item4 = tuple.Which;
		float num3 = 0.34f - item2 * 0.2f - item3 * 0.3f + (float)(item4 & 7) / 60f;
		if (item < 0.12f)
		{
			num3 -= 0.16f;
		}
		if ((float)num < num2 + 1.5f)
		{
			num3 += 0.24f;
		}
		return Tone(num3 * (1.05f - (float)num / 38f));
	}

	private byte Leaves(int x, int y)
	{
		int num = _open[y * 1536 + x];
		int num2 = Up(x, y, 3);
		(float Edge, float Dx, float Dy, int Which) tuple = Stone((float)x + Paint.Noise((float)x / 8f, (float)y / 8f, 331) * 4f, y, 13f, 11f, 332);
		float item = tuple.Edge;
		float item2 = tuple.Dx;
		float item3 = tuple.Dy;
		int item4 = tuple.Which;
		float num3 = item2 * item2 + item3 * item3;
		if (num <= 6 && num2 > 3 && num3 > 0.1f + (float)num * 0.03f + (float)(item4 & 7) / 90f)
		{
			return 0;
		}
		(float Edge, float Dx, float Dy, int Which) tuple2 = Stone((float)x + Paint.Noise((float)x / 3f, (float)y / 3f, 334) * 2f, y, 4.2f, 3.2f, 333);
		float item5 = tuple2.Edge;
		float item6 = tuple2.Dx;
		float item7 = tuple2.Dy;
		int item8 = tuple2.Which;
		float num4 = 0.5f - item2 * 0.3f - item3 * 0.5f - item6 * 0.12f - item7 * 0.34f + (float)((item8 & 0xF) - 7) / 38f;
		if (item5 < 0.2f)
		{
			num4 -= 0.16f;
		}
		if (item < 0.08f)
		{
			num4 -= 0.1f;
		}
		num4 *= Deep(num, 10f, 46f, 0.4f);
		if (num2 <= 2)
		{
			num4 += 0.2f;
		}
		return Tone(num4);
	}

	private byte Trunk(int x, int y)
	{
		int val = ((y + 16 >= 208 || At(x, y + 16) != Kind.Trunk) ? Math.Max(0, (y & 0xF) - 9) : 0);
		int val2 = ((y >= 16 && At(x, y - 16) == Kind.Leaves) ? Math.Max(0, 5 - (y & 0xF)) : 0);
		float num = ((float)(x & 0xF) - 7.5f) / (5.6f + (float)Math.Max(val, val2) * 0.4f);
		if (MathF.Abs(num) > 1f)
		{
			return 0;
		}
		float num2 = Paint.Noise(((float)x + Paint.Noise((float)x / 5f, (float)y / 9f, 336) * 4f) / 1.6f, (float)y / 11f, 335);
		float num3 = 0.56f - num * 0.3f + (num2 - 0.5f) * 0.5f;
		if (num2 < 0.3f)
		{
			num3 -= 0.12f;
		}
		if (MathF.Abs(num) > 0.84f)
		{
			num3 = 0.14f;
		}
		return Tone(num3, true);
	}

	private byte Sand(int x, int y)
	{
		int num = Up(x, y, 60);
		float num2 = MathF.Sin((float)x / 17f + Paint.Noise((float)x / 40f, (float)y / 9f, 341) * 9f + (float)y / 3.1f) * 0.5f + 0.5f;
		float num3 = 0.6f + (num2 - 0.5f) * 0.16f + (Paint.Noise((float)x / 1.7f, (float)y / 1.7f, 342) - 0.5f) * 0.1f;
		if (Paint.Chance(x, y, 343) % 90 == 0)
		{
			num3 += 0.2f;
		}
		num3 *= Deep(num, 8f, 56f, 0.66f);
		if (num <= 2)
		{
			num3 = 0.94f;
		}
		else if (num == 3)
		{
			num3 = 0.8f;
		}
		return Tone(num3);
	}

	private byte Earth(int x, int y)
	{
		int num = Up(x, y, 40);
		(float Edge, float Dx, float Dy, int Which) tuple = Stone((float)x + Paint.Noise((float)x / 10f, (float)y / 10f, 351) * 7f, y, 18f, 9f, 352);
		float item = tuple.Edge;
		float item2 = tuple.Dx;
		float item3 = tuple.Dy;
		int item4 = tuple.Which;
		float num2 = 0.5f - item2 * 0.16f - item3 * 0.34f + (float)((item4 & 0xF) - 7) / 80f + (Paint.Noise((float)x / 2f, (float)y / 2f, 353) - 0.5f) * 0.12f;
		if (item < 0.1f)
		{
			num2 = 0.18f;
		}
		num2 *= Deep(num, 8f, 34f, 0.55f);
		switch (num)
		{
		case 1:
			num2 = 0.92f;
			break;
		case 2:
			num2 = 0.76f;
			break;
		case 3:
			num2 = 0.3f;
			break;
		}
		return Tone(num2);
	}

	private byte Bricks(int x, int y)
	{
		int num = _open[y * 1536 + x];
		int num2 = Up(x, y, 2);
		int num3 = y >> 3;
		int num4 = x + (num3 & 1) * 8;
		int num5 = num4 >> 4;
		int num6 = num4 & 0xF;
		int num7 = y & 7;
		uint num8 = Paint.Chance(num5, num3, 371);
		float num9 = 0.62f + (float)(int)((num8 & 0xF) - 7) / 60f - (float)(num7 - 3) * 0.022f + (Paint.Noise((float)x / 2.4f, (float)y / 2.4f, 372) - 0.5f) * 0.16f + (Paint.Noise((float)x / 26f, (float)y / 19f, 373) - 0.5f) * 0.18f;
		if (num7 == 7 || num6 == 15)
		{
			num9 = 0.16f;
		}
		else if (num7 == 0 || num6 == 0)
		{
			num9 += 0.15f;
		}
		else if (num7 == 6 || num6 == 14)
		{
			num9 -= 0.14f;
		}
		if (num8 % 9 == 0 && num6 + num7 < 4)
		{
			num9 = 0.2f;
		}
		if (num8 % 7 == 1 && Math.Abs(num6 - 7 - (int)(Paint.Chance(num7, num5, 374) % 3)) < 1 && num7 < 6)
		{
			num9 -= 0.3f;
		}
		num9 *= Deep(num, 10f, 50f, 0.6f);
		if (num2 == 1)
		{
			num9 = 0.96f;
		}
		else if (num == 1)
		{
			num9 = (Free(x - 1, y) ? 0.8f : 0.2f);
		}
		return Tone(num9);
	}

	public void Colours(ReadOnlySpan<byte> colours)
	{
		if (_ramps[4][1] != 0 && colours.Slice(0, 16).SequenceEqual(_colours))
		{
			return;
		}
		colours.Slice(0, 16).CopyTo(_colours);
		for (int i = 0; i < 4; i++)
		{
			uint[] array = new uint[3]
			{
				Tame(Shown(colours[i * 4 + 1])),
				Tame(Shown(colours[i * 4 + 2])),
				Tame(Shown(colours[i * 4 + 3]))
			};
			Array.Sort(array, (uint a, uint b) => Light(a).CompareTo(Light(b)));
			if (Light(array[0]) < 26)
			{
				array[0] = Paint.Mix(array[0], array[1], 0.4f);
			}
			Fill(_ramps[i], Paint.Mix(4278190080u, array[0], 0.3f), array[0], array[1], array[2]);
		}
		Fill(_ramps[4], Paint.Hex(1839120u), Paint.Hex(4993056u), Paint.Hex(8673338u), Paint.Hex(12620904u));
	}

	private static uint Shown(int colour)
	{
		return ClassicColours.Swapped[colour];
	}

	private static int Light(uint c)
	{
		return (int)((c & 0xFF) * 3 + ((c >> 8) & 0xFF) * 6 + ((c >> 16) & 0xFF)) >> 3;
	}

	private static uint Tame(uint c)
	{
		int num = Light(c);
		return Paint.Mix(Paint.Mix(c, 0xFF000000u | (uint)((num << 16) | (num << 8) | num), 0.24f), 4280823864u, 0.08f);
	}

	private static void Fill(uint[] ramp, uint a, uint b, uint c, uint d)
	{
		for (int i = 0; i < 64; i++)
		{
			float num = MathF.Round((float)i / 63f * 13f) / 13f * 3f;
			ramp[i] = ((num < 1f) ? Paint.Mix(a, b, num) : ((num < 2f) ? Paint.Mix(b, c, num - 1f) : Paint.Mix(c, d, num - 2f)));
		}
	}

	public uint ColourAt(int x, int y, int code)
	{
		byte b = _points[y * 1536 + Math.Clamp(x - _from + 256, 0, 1535)];
		if (b != 0)
		{
			return _ramps[(b >= 128) ? 4 : (code >> 6)][(b & 0x7F) - 1];
		}
		return 0u;
	}

	public uint WaterAt(int x, int y, int code, bool top, uint frame, out bool burns)
	{
		uint[] array = _ramps[code >> 6];
		uint num = array[40];
		burns = (num & 0xFF) > 110 && (num & 0xFF) > ((num >> 16) & 0xFF) * 3 / 2;
		float num2 = (float)frame / (burns ? 70f : 34f);
		float num3 = y & 0xF;
		float num4 = (top ? (3f + MathF.Sin((float)x / 11f + num2) * 1.4f + MathF.Sin((float)x / 5f - num2 * 1.7f) * 0.8f) : (-99f));
		if (top && num3 < num4)
		{
			return 0u;
		}
		float num5 = (burns ? 0.5f : 0.62f) + (Paint.Noise((float)x / 12f + num2 * 0.5f, (float)y / 4f - num2 * 0.15f, 361) - 0.5f) * 0.5f + (Paint.Noise((float)x / 5f - num2 * 0.6f, (float)y / 2.5f, 362) - 0.5f) * 0.22f;
		if (top && num3 < num4 + 1.4f)
		{
			num5 = 0.97f;
		}
		else if (top && num3 < num4 + 3f)
		{
			num5 += 0.18f;
		}
		else if (!top)
		{
			num5 -= 0.12f + num3 / 90f;
		}
		return array[Math.Clamp((int)(num5 * 63f), 0, 63)];
	}
}
