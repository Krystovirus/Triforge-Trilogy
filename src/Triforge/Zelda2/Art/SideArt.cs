using System;
using System.Runtime.CompilerServices;
using System.Threading.Tasks;
using Triforge.Classic;

namespace Triforge.Zelda2.Art;

internal static class SideArt
{
	public enum Behind
	{
		Flat,
		Sky,
		Night,
		Title,
		Wood,
		Rock,
		Wall
	}

	private sealed class Layer
	{
		private readonly int _width;
		private readonly int _top;
		private readonly int _bottom;
		private readonly Lazy<uint[]> _points;

		public Layer(int width, int top, int bottom, Func<int, int, uint> point)
		{
			_width = width;
			_top = top;
			_bottom = bottom;
			Func<int, int, uint> point2 = point;
			_points = new Lazy<uint[]>(delegate
			{
				uint[] made = new uint[_width * (_bottom - _top)];
				Parallel.For(_top, _bottom, delegate(int y)
				{
					for (int i = 0; i < _width; i++)
					{
						made[(y - _top) * _width + i] = point2(i, y);
					}
				});
				return made;
			});
		}

		public void Ready()
		{
			_ = _points.Value;
		}

		public void Lay(Span<uint> to, int y, int from)
		{
			if (y < _top || y >= _bottom)
			{
				return;
			}
			Span<uint> span = _points.Value.AsSpan((y - _top) * _width, _width);
			int num = (from % _width + _width) % _width;
			for (int i = 0; i < to.Length; i++)
			{
				uint num2 = span[num];
				if (num2 != 0)
				{
					to[i] = num2;
				}
				if (++num == _width)
				{
					num = 0;
				}
			}
		}
	}

	private static readonly uint[] s_sky = new uint[7]
	{
		Paint.Hex(3963096u),
		Paint.Hex(5016804u),
		Paint.Hex(6332652u),
		Paint.Hex(7910642u),
		Paint.Hex(9750774u),
		Paint.Hex(11589880u),
		Paint.Hex(13428984u)
	};

	private static readonly uint[] s_cloud = new uint[4]
	{
		Paint.Hex(11061488u),
		Paint.Hex(13163768u),
		Paint.Hex(15003900u),
		Paint.Hex(16777215u)
	};

	private static readonly uint[] s_far = new uint[2]
	{
		Paint.Hex(8958172u),
		Paint.Hex(8168656u)
	};

	private static readonly uint[] s_near = new uint[2]
	{
		Paint.Hex(7383192u),
		Paint.Hex(6330504u)
	};

	private static readonly uint[] s_rock = new uint[4]
	{
		Paint.Hex(789008u),
		Paint.Hex(1314840u),
		Paint.Hex(1841186u),
		Paint.Hex(2498604u)
	};

	private static readonly uint[] s_wall = new uint[4]
	{
		Paint.Hex(657938u),
		Paint.Hex(1315870u),
		Paint.Hex(1842216u),
		Paint.Hex(2500148u)
	};

	private const int Wide = 1280;

	private const int Before = 160;

	private static readonly Layer s_cloudsFar = new Layer(1024, 0, 101, (int x, int y) => Cloud(x, y, 26, 100, 221, 1));

	private static readonly Layer s_cloudsNear = new Layer(1024, 0, 129, (int x, int y) => Cloud(x, y, 40, 128, 222, 0));

	private static readonly Layer s_hillsFar = new Layer(1280, 96, 240, delegate(int x, int y)
	{
		float num2 = FarHill(x, y);
		return (num2 > 0f) ? s_far[(num2 > 7f + Paint.Noise((float)x / 7f, (float)y / 7f, 227) * 12f) ? 1u : 0u] : 0u;
	});

	private static readonly Layer s_hillsNear = new Layer(1280, 140, 240, delegate(int x, int y)
	{
		float num = NearHill(x, y);
		return (num > 0f) ? s_near[(num > 5f + Paint.Noise((float)x / 5f, (float)y / 5f, 228) * 9f) ? 1u : 0u] : 0u;
	});

	private static readonly Layer s_darkFar = new Layer(1280, 96, 240, (int x, int y) => (FarHill(x, y) > 0f) ? Paint.Hex(1581120u) : 0u);

	private static readonly Layer s_darkNear = new Layer(1280, 140, 240, (int x, int y) => (NearHill(x, y) > 0f) ? Paint.Hex(1054768u) : 0u);

	private static readonly Layer s_moon = new Layer(64, 30, 94, (int x, int y) => Moon(x - 32, y - 62));

	private static readonly Layer s_stone = new Layer(1280, 0, 240, Stone);

	private static readonly Layer s_trunksFar = new Layer(1280, 0, 240, (int x, int y) => Trunk(x, y, 0));

	private static readonly Layer s_trunks = new Layer(1280, 0, 240, (int x, int y) => Trunk(x, y, 1));

	private static readonly Layer s_trunksNear = new Layer(1280, 0, 240, (int x, int y) => Trunk(x, y, 2));

	private static readonly uint[] s_dusk = new uint[6]
	{
		Paint.Hex(526360u),
		Paint.Hex(790568u),
		Paint.Hex(1054776u),
		Paint.Hex(1582152u),
		Paint.Hex(2372696u),
		Paint.Hex(3163240u)
	};

	private static readonly uint[] s_wood = new uint[3]
	{
		Paint.Hex(1850420u),
		Paint.Hex(1322024u),
		Paint.Hex(925728u)
	};

	public static void Ready()
	{
		Layer[] array = new Layer[11]
		{
			s_cloudsFar, s_cloudsNear, s_hillsFar, s_hillsNear, s_stone, s_darkFar, s_darkNear, s_moon, s_trunksFar, s_trunks,
			s_trunksNear
		};
		for (int i = 0; i < array.Length; i++)
		{
			array[i].Ready();
		}
	}

	public static void Line(Behind what, Span<uint> to, int side, int y, int scroll, uint frame)
	{
		switch (what)
		{
		case Behind.Sky:
			Fade(to, side, y, (float)(y - 8) / 190f, s_sky);
			s_cloudsFar.Lay(to, y, (int)((float)scroll * 0.1f + (float)frame * 0.012f) - side);
			s_cloudsNear.Lay(to, y, (int)((float)scroll * 0.22f + (float)frame * 0.03f) - side);
			s_hillsFar.Lay(to, y, (int)((float)scroll * 0.3f) - side + 160);
			s_hillsNear.Lay(to, y, (int)((float)scroll * 0.48f) - side + 160);
			break;
		case Behind.Title:
		{
			if (y >= 144)
			{
				to.Fill(4278190080u);
				break;
			}
			Fade(to, side, y, (float)(y - 4) / 170f, s_dusk);
			for (int j = 0; j < to.Length; j++)
			{
				uint num6 = Paint.Chance(j - side, y, 231);
				if (num6 % 397 == 0)
				{
					to[j] = ((((num6 >> 12) & 0x3F) > ((frame >> 2) & 0x3F)) ? Paint.Hex(13687039u) : Paint.Hex(6844568u));
				}
			}
			break;
		}
		case Behind.Night:
		{
			Fade(to, side, y, (float)(y - 8) / 180f, s_dusk);
			if (y < 150)
			{
				for (int k = 0; k < to.Length; k++)
				{
					uint num7 = Paint.Chance(k - side + scroll / 20, y, 231);
					if (num7 % 311 == 0)
					{
						to[k] = ((((num7 >> 12) & 0x3F) > ((frame >> 2) & 0x3F)) ? Paint.Hex(15790335u) : Paint.Hex(8949944u));
					}
				}
			}
			int num8 = 196 - scroll / 40 - 32 + side;
			int num9 = Math.Clamp(num8, 0, to.Length);
			int num10 = Math.Clamp(num8 + 64, 0, to.Length);
			if (num10 > num9)
			{
				Layer layer = s_moon;
				int num11 = num9;
				layer.Lay(to.Slice(num11, num10 - num11), y, num9 - num8);
			}
			s_darkFar.Lay(to, y, (int)((float)scroll * 0.3f) - side + 160);
			s_darkNear.Lay(to, y, (int)((float)scroll * 0.48f) - side + 160);
			break;
		}
		case Behind.Wood:
			to.Fill(Paint.Mix(Paint.Hex(793628u), Paint.Hex(2906184u), Math.Clamp((float)(y - 40) / 170f, 0f, 1f)));
			s_trunksFar.Lay(to, y, (int)((float)scroll * 0.25f) - side + 160);
			s_trunks.Lay(to, y, (int)((float)scroll * 0.42f) - side + 160);
			s_trunksNear.Lay(to, y, (int)((float)scroll * 0.59f) - side + 160);
			break;
		case Behind.Rock:
			s_stone.Lay(to, y, (int)((float)scroll * 0.6f) - side + 160);
			break;
		case Behind.Wall:
		{
			int num = y >> 3;
			int num2 = y & 7;
			for (int i = 0; i < to.Length; i++)
			{
				int num3 = i - side + scroll * 6 / 10 + (num & 1) * 8;
				int x = num3 >> 4;
				int num4 = num3 & 0xF;
				int num5 = ((num2 != 7 && num4 != 15) ? ((num2 != 0 && num4 != 0) ? 1 : 2) : 0);
				if (num5 != 0 && Paint.Chance(x, num, 211) % 5 == 0)
				{
					num5++;
				}
				to[i] = s_wall[num5];
			}
			break;
		}
		}
	}

	private static void Fade(Span<uint> to, int side, int y, float down, uint[] colours)
	{
		down = Math.Clamp(down, 0f, 1f) * (float)(colours.Length - 1);
		int num = (int)down;
		float num2 = down - (float)num;
		uint num3 = colours[num];
		uint value = colours[Math.Min(num + 1, colours.Length - 1)];
		if (num2 <= 0.5f)
		{
			to.Fill(num3);
			return;
		}
		to.Fill(value);
		if (!(num2 > 0.78f))
		{
			for (int i = ((side + y) & 1) ^ 1; i < to.Length; i += 2)
			{
				to[i] = num3;
			}
		}
	}

	private static float FarHill(int x, int y)
	{
		return (float)y - (158f - Paint.Noise((float)x / 60f, 0.5f, 223) * 46f - Paint.Noise((float)x / 17f, 1.5f, 224) * 9f);
	}

	private static float NearHill(int x, int y)
	{
		return (float)y - (186f - Paint.Noise((float)x / 44f, 2.5f, 225) * 34f - Paint.Noise((float)x / 9f, 3.5f, 226) * 5f);
	}

	private static uint Stone(int x, int y)
	{
		float num = Paint.Noise((float)x / 19f, (float)y / 13f, 201) * 0.6f + Paint.Noise((float)x / 6f, (float)y / 4.5f, 202) * 0.4f;
		float num2 = Paint.Noise((float)x / 19f - 0.12f, (float)y / 13f - 0.16f, 201) * 0.6f + Paint.Noise((float)x / 6f - 0.2f, (float)y / 4.5f - 0.3f, 202) * 0.4f;
		return s_rock[Math.Clamp((int)(1.4f + (num - num2) * 9f + (num - 0.5f) * 2f), 0, 3)];
	}

	private static uint Moon(int dx, int dy)
	{
		int num = dx * dx + dy * dy;
		if (num < 289)
		{
			if (!(Paint.Noise((float)dx / 6f, (float)dy / 6f, 232) > 0.62f))
			{
				return Paint.Hex(16052440u);
			}
			return Paint.Hex(13684920u);
		}
		if (num >= 676 || ((uint)(dx + dy) & (true ? 1u : 0u)) != 0)
		{
			return 0u;
		}
		return Paint.Hex(4212316u);
	}

	private static uint Trunk(int x, int y, int row)
	{
		float num = 23 + row * 15;
		int num2 = (int)((float)x / num);
		uint num3 = Paint.Chance(num2, row, 241);
		float num4 = ((float)num2 + 0.25f + (float)(num3 & 0x3Fu) / 128f) * num;
		float num5 = 2f + (float)row * 1.6f + (float)((num3 >> 6) & 3u) * 0.6f + MathF.Max(0f, y - 188) * 0.14f;
		float num6 = (float)x - num4 + MathF.Sin((float)y / 31f + (float)num2) * 1.5f;
		if (!(MathF.Abs(num6) >= num5))
		{
			if (!(num6 < (0f - num5) * 0.4f))
			{
				return s_wood[row];
			}
			return Paint.Mix(s_wood[row], Paint.Hex(5013608u), 0.16f);
		}
		return 0u;
	}

	private static uint Cloud(int x, int y, int size, int lowest, int seed, int dim)
	{
		float num = Math.Clamp((float)(x - 864) / 160f, 0f, 1f);
		float num2 = Whole(x) * (1f - num) + ((num > 0f) ? (Whole(x - 1024) * num) : 0f);
		float num3 = 0.66f + Math.Max(0f, (float)(y - lowest + 26) / 26f) * 0.3f;
		if (num2 < num3)
		{
			return 0u;
		}
		float num4 = At(x, y + 5) * (1f - num) + ((num > 0f) ? (At(x - 1024, y + 5) * num) : 0f);
		int num5 = ((num2 > num3 + 0.09f) ? 3 : ((!(num2 > num3 + 0.045f)) ? 1 : 2));
		if (num4 < 0.36f)
		{
			num5--;
		}
		return s_cloud[Math.Clamp(num5 - dim, 0, 3)];
		float At(float at, float down)
		{
			return Paint.Noise(at / (float)size, down / ((float)size * 0.42f), seed) * 0.62f;
		}
		float Whole(float at)
		{
			return At(at, y) + Paint.Noise(at / ((float)size * 0.3f), (float)y / ((float)size * 0.16f), seed + 9) * 0.38f;
		}
	}
}
