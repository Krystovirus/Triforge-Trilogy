using System;
using System.Collections.Generic;
using Triforge.Classic;

namespace Triforge.Zelda1.Art;

internal sealed class LandArt
{
	private enum Kind : byte
	{
		Ground,
		Sand,
		Wall,
		Object,
		Tree,
		Water,
		Fall,
		Wood,
		Steps,
		Hole
	}

	private sealed class Earth
	{
		public uint Base;

		public uint Tuft;

		public uint Light;

		public uint Speck;

		public uint Top;

		public uint TopTuft;

		public uint[] Rock = Array.Empty<uint>();

		public uint[] Leaves = Array.Empty<uint>();

		public uint[] Stone = Array.Empty<uint>();

		public uint[] Wood = Array.Empty<uint>();

		public bool Grass;
	}

	public const int Wide = 256;

	public const int High = 176;

	private const int Edge = 32;

	private const int W = 320;

	private const int H = 240;

	private static readonly Kind[] s_kinds = MakeKinds();

	public static readonly uint WaterColour = Paint.Hex(3705056u);

	private static readonly Earth s_green = new Earth
	{
		Grass = true,
		Base = Paint.Hex(7915640u),
		Tuft = Paint.Hex(5810272u),
		Light = Paint.Hex(9492616u),
		Speck = Paint.Hex(15268064u),
		Top = Paint.Hex(5810272u),
		TopTuft = Paint.Hex(4229200u),
		Rock = new uint[6]
		{
			Paint.Hex(3682344u),
			Paint.Hex(5785648u),
			Paint.Hex(7888960u),
			Paint.Hex(9992272u),
			Paint.Hex(12097632u),
			Paint.Hex(14205056u)
		},
		Leaves = new uint[7]
		{
			Paint.Hex(1062944u),
			Paint.Hex(1595432u),
			Paint.Hex(2652216u),
			Paint.Hex(4233288u),
			Paint.Hex(6862936u),
			Paint.Hex(10016880u),
			Paint.Hex(13168800u)
		}
	};

	private static readonly Earth s_brown = new Earth
	{
		Base = Paint.Hex(14203000u),
		Tuft = Paint.Hex(12096600u),
		Light = Paint.Hex(15256720u),
		Speck = Paint.Hex(10516544u),
		Top = Paint.Hex(12093520u),
		TopTuft = Paint.Hex(9988152u),
		Rock = new uint[6]
		{
			Paint.Hex(3678232u),
			Paint.Hex(6303776u),
			Paint.Hex(8931368u),
			Paint.Hex(11034680u),
			Paint.Hex(13140048u),
			Paint.Hex(15249528u)
		},
		Leaves = new uint[7]
		{
			Paint.Hex(1058840u),
			Paint.Hex(2115616u),
			Paint.Hex(3696680u),
			Paint.Hex(5802032u),
			Paint.Hex(8431680u),
			Paint.Hex(11585632u),
			Paint.Hex(14213264u)
		}
	};

	private static readonly Earth s_grey = new Earth
	{
		Base = Paint.Hex(13156528u),
		Tuft = Paint.Hex(10524816u),
		Light = Paint.Hex(14472904u),
		Speck = Paint.Hex(8945784u),
		Top = Paint.Hex(11051160u),
		TopTuft = Paint.Hex(8945784u),
		Rock = new uint[6]
		{
			Paint.Hex(2631728u),
			Paint.Hex(4737104u),
			Paint.Hex(6842480u),
			Paint.Hex(8947856u),
			Paint.Hex(11579576u),
			Paint.Hex(14737632u)
		},
		Leaves = new uint[7]
		{
			Paint.Hex(2629664u),
			Paint.Hex(4732976u),
			Paint.Hex(6838344u),
			Paint.Hex(8943712u),
			Paint.Hex(11049080u),
			Paint.Hex(13154456u),
			Paint.Hex(14735552u)
		}
	};

	private static readonly uint[] s_wood = new uint[7]
	{
		Paint.Hex(3678224u),
		Paint.Hex(5779480u),
		Paint.Hex(7882792u),
		Paint.Hex(9986104u),
		Paint.Hex(12091472u),
		Paint.Hex(14198896u),
		Paint.Hex(15782048u)
	};

	private static readonly uint[] s_water = new uint[6]
	{
		Paint.Hex(1591456u),
		Paint.Hex(2119864u),
		Paint.Hex(3174608u),
		Paint.Hex(4755688u),
		Paint.Hex(7911672u),
		Paint.Hex(12116223u)
	};

	private readonly Func<int, byte[]?> _tilesOf;

	private readonly Func<int, int> _paletteOf;

	private readonly byte[] _points;

	private readonly int _stride;

	private readonly byte[] _tile = new byte[76800];

	private readonly byte[] _point = new byte[76800];

	private readonly Kind[] _kind = new Kind[76800];

	private readonly bool[] _mass = new bool[76800];

	private readonly bool[] _thing = new bool[76800];

	private readonly byte[] _south = new byte[76800];

	private readonly byte[] _north = new byte[76800];

	private readonly byte[] _west = new byte[76800];

	private readonly byte[] _east = new byte[76800];

	private static readonly string[] s_none = Array.Empty<string>();

	private static readonly string[] s_tuft = new string[3] { "d..d..d", ".d.d.d.", ".dd.dd." };

	private static readonly string[] s_flower = new string[4] { ".s...", "sys..", ".s.d.", "..dd." };

	private static readonly string[] s_pebble = new string[3] { ".ll..", "ldds.", ".ss.." };

	private static readonly string[] s_dent = new string[2] { "ddd....", "...dd.." };

	private static Kind[] MakeKinds()
	{
		Kind[] i = new Kind[256];
		Are(0, 255, Kind.Object);
		i[38] = Kind.Ground;
		Are(120, 131, Kind.Water);
		Are(132, 135, Kind.Sand);
		Are(141, 152, Kind.Water);
		Are(136, 140, Kind.Fall);
		Are(116, 119, Kind.Wood);
		Are(112, 115, Kind.Steps);
		Are(196, 199, Kind.Tree);
		Are(204, 223, Kind.Wall);
		i[36] = (i[243] = Kind.Hole);
		return i;
		void Are(int from, int to, Kind kind)
		{
			for (int j = from; j <= to; j++)
			{
				i[j] = kind;
			}
		}
	}

	public static bool WholeWater(int tile)
	{
		bool flag;
		switch (tile)
		{
		case 136:
		case 138:
		case 140:
		case 143:
		case 144:
		case 147:
		case 149:
		case 150:
			flag = true;
			break;
		default:
			flag = false;
			break;
		}
		if (flag)
		{
			return s_kinds[tile] == Kind.Water;
		}
		return false;
	}

	public static uint MapColour(int tile, int palette)
	{
		Earth earth = EarthOf(palette);
		switch (s_kinds[tile])
		{
		case Kind.Water:
		case Kind.Fall:
			return Paint.Hex(3172552u);
		case Kind.Wall:
			return earth.Grass ? earth.Leaves[2] : earth.Rock[2];
		case Kind.Tree:
			return earth.Leaves[3];
		case Kind.Sand:
			return Paint.Hex(14731400u);
		case Kind.Wood:
			return s_wood[3];
		default:
			return earth.Base;
		}
	}

	private static Earth EarthOf(int palette)
	{
		return palette switch
		{
			2 => s_green, 
			3 => s_brown, 
			_ => s_grey, 
		};
	}

	public LandArt(Func<int, byte[]?> tilesOf, Func<int, int> paletteOf, byte[] points, int stride)
	{
		_tilesOf = tilesOf;
		_paletteOf = paletteOf;
		_points = points;
		_stride = stride;
	}

	public uint[] Make(int room, byte[] own)
	{
		int num = room & 0xF;
		int num2 = room >> 4;
		int num3 = num * 256 - 32;
		int num4 = num2 * 176 - 32;
		Read(num, num2, own);
		FindMass();
		uint[] array = new uint[45056];
		for (int i = 32; i < 208; i++)
		{
			for (int j = 32; j < 288; j++)
			{
				array[(i - 32) * 256 + j - 32] = At(j, i, num3 + j, num4 + i);
			}
		}
		Things(array, num3, num4);
		return array;
	}

	private void Read(int col, int row, byte[] own)
	{
		for (int i = -4; i < 26; i++)
		{
			for (int j = -4; j < 36; j++)
			{
				int num = col + ((j < 0) ? (-1) : ((j >= 32) ? 1 : 0));
				int num2 = row + ((i < 0) ? (-1) : ((i >= 22) ? 1 : 0));
				object obj = ((num == col && num2 == row) ? ((object)own) : ((object)((num >= 0 && num < 16 && num2 >= 0 && num2 < 8) ? _tilesOf((num2 << 4) | num) : null)));
				int num3 = ((obj == null) ? Math.Clamp(j, 0, 31) : (j & 0x1F));
				int num4 = ((obj == null) ? Math.Clamp(i, 0, 21) : ((i + 22) % 22));
				if (obj == null)
				{
					obj = own;
				}
				byte b = ((byte[])obj)[num4 * 32 + num3];
				Kind kind = s_kinds[b];
				for (int k = 0; k < 8; k++)
				{
					for (int l = 0; l < 8; l++)
					{
						int num5 = (i * 8 + k + 32) * 320 + j * 8 + l + 32;
						byte b2 = _points[((b >> 4) * 8 + k) * _stride + (b & 0xF) * 8 + l];
						ref byte reference = ref _tile[num5];
						ref byte reference2 = ref _point[num5];
						byte b3 = b;
						byte b4 = b2;
						reference = b3;
						reference2 = b4;
						_kind[num5] = ((b2 != 2 || kind != Kind.Water) ? kind : Kind.Ground);
					}
				}
			}
		}
	}

	private void FindMass()
	{
		for (int i = 0; i < _mass.Length; i++)
		{
			_mass[i] = _kind[i] == Kind.Wall && _point[i] != 2;
		}
		bool[] array = new bool[76800];
		int y;
		for (y = 0; y < 240; y++)
		{
			int x;
			for (x = 0; x < 320; x++)
			{
				int num = y * 320 + x;
				if (_mass[num] || _kind[num] != Kind.Wall)
				{
					array[num] = _mass[num];
					continue;
				}
				int num2 = (Seen(1, 0) ? 1 : 0) + (Seen(-1, 0) ? 1 : 0) + (Seen(0, 1) ? 1 : 0) + (Seen(0, -1) ? 1 : 0);
				array[num] = num2 >= 3;
			}
			bool Seen(int dx, int dy)
			{
				for (int n = 1; n <= 5; n++)
				{
					int num11 = x + dx * n;
					int num12 = y + dy * n;
					if ((uint)num11 >= 320u || (uint)num12 >= 240u)
					{
						return true;
					}
					if (_mass[num12 * 320 + num11])
					{
						return true;
					}
					if (_kind[num12 * 320 + num11] != Kind.Wall)
					{
						return false;
					}
				}
				return false;
			}
		}
		array.CopyTo(_mass, 0);
		for (int j = 0; j < 320; j++)
		{
			int num3 = 60;
			for (int num4 = 239; num4 >= 0; num4--)
			{
				int num5 = num4 * 320 + j;
				num3 = (Rock(num5) ? Math.Min(num3 + 1, 60) : 0);
				_south[num5] = (byte)num3;
			}
			num3 = 60;
			for (int k = 0; k < 240; k++)
			{
				int num6 = k * 320 + j;
				num3 = (Rock(num6) ? Math.Min(num3 + 1, 60) : 0);
				_north[num6] = (byte)num3;
			}
		}
		for (int l = 0; l < 240; l++)
		{
			int num7 = 60;
			for (int m = 0; m < 320; m++)
			{
				int num8 = l * 320 + m;
				num7 = (Rock(num8) ? Math.Min(num7 + 1, 60) : 0);
				_west[num8] = (byte)num7;
			}
			num7 = 60;
			for (int num9 = 319; num9 >= 0; num9--)
			{
				int num10 = l * 320 + num9;
				num7 = (Rock(num10) ? Math.Min(num7 + 1, 60) : 0);
				_east[num10] = (byte)num7;
			}
		}
	}

	private bool Rock(int at)
	{
		if (!_mass[at])
		{
			return _kind[at] == Kind.Hole;
		}
		return true;
	}

	private Earth EarthAt(int wx, int wy)
	{
		float num = (Paint.Noise((float)wx / 13f, (float)wy / 13f, 1) - 0.5f) * 34f;
		float num2 = (Paint.Noise((float)wx / 13f, (float)wy / 13f, 2) - 0.5f) * 34f;
		int num3 = Math.Clamp((int)MathF.Floor(((float)wx + num) / 256f), 0, 15);
		int num4 = Math.Clamp((int)MathF.Floor(((float)wy + num2) / 176f), 0, 7);
		return EarthOf(_paletteOf((num4 << 4) | num3));
	}

	private uint At(int x, int y, int wx, int wy)
	{
		int num = y * 320 + x;
		Earth e = EarthAt(wx, wy);
		switch (_kind[num])
		{
		case Kind.Water:
			_ = _point[num];
			return WaterColour;
		case Kind.Fall:
		{
			float num3 = Paint.Noise((float)wx / 1.6f, (float)wy / 11f, 5);
			return s_water[Math.Clamp((int)(1f + num3 * 5f), 0, 5)];
		}
		case Kind.Hole:
			return Mouth(num, wx, wy, e);
		default:
		{
			if (_mass[num])
			{
				return Cliff(num, wx, wy, e);
			}
			uint num2 = Ground(wx, wy, e, _kind[num] == Kind.Sand);
			for (int i = 1; i <= 4; i++)
			{
				if (num - i * 320 >= 0 && _mass[num - i * 320])
				{
					num2 = Paint.Dim(num2, 0.62f + 0.09f * (float)i);
					break;
				}
				if (x - i >= 0 && _mass[num - i])
				{
					num2 = Paint.Dim(num2, 0.7f + 0.07f * (float)i);
					break;
				}
			}
			return num2;
		}
		}
	}

	private uint Mouth(int at, int wx, int wy, Earth e)
	{
		int num = wx & 0xF;
		int num2 = wy & 0xF;
		float num3 = ((float)num - 7.5f) / 7f;
		float num4 = ((num2 < 8) ? ((float)(num2 - 8) / 7.2f) : 0f);
		float num5 = num3 * num3 + num4 * num4;
		if (num5 > 1f)
		{
			if (!(num5 > 1.35f))
			{
				if ((Paint.Chance(wx / 3, wy / 3, 71) & (true ? 1u : 0u)) != 0)
				{
					return e.Rock[5];
				}
				return e.Rock[4];
			}
			return e.Rock[2];
		}
		if (num5 > 0.74f)
		{
			return e.Rock[0];
		}
		if (_south[at] > 2)
		{
			if (_south[at] > 4)
			{
				return Paint.Rgb(10, 8, 14);
			}
			return Paint.Rgb(26, 20, 24);
		}
		return Paint.Rgb(44, 34, 34);
	}

	private static uint Ground(int wx, int wy, Earth e, bool sand)
	{
		if (sand)
		{
			e = s_brown;
		}
		uint num = ((Paint.Noise((float)wx / 37f, (float)wy / 29f, 11) * 0.65f + Paint.Noise((float)wx / 11f, (float)wy / 9f, 12) * 0.35f > 0.63f) ? e.Light : e.Base);
		if (sand)
		{
			float num2 = MathF.Sin((float)wy * 0.55f + Paint.Noise((float)wx / 19f, (float)wy / 15f, 14) * 9f);
			if (!(num2 > 0.82f))
			{
				if (!(num2 < -0.7f))
				{
					return num;
				}
				return e.Light;
			}
			return e.Tuft;
		}
		int num3 = wx / 12;
		int num4 = wy / 10;
		uint num5 = Paint.Chance(num3, num4, 21);
		int num6 = wx - num3 * 12 - 1 - (int)((num5 >> 8) & 3);
		int num7 = wy - num4 * 10 - 1 - (int)((num5 >> 12) & 3);
		bool flag = ((num6 < 0 || num6 > 6) ? true : false);
		bool flag2 = flag;
		if (!flag2)
		{
			bool flag3 = ((num7 < 0 || num7 > 4) ? true : false);
			flag2 = flag3;
		}
		if (flag2)
		{
			return num;
		}
		int num8 = (int)(num5 & 0x1F);
		string[] array = ((!e.Grass) ? ((num8 < 6) ? s_pebble : ((num8 < 11) ? s_dent : s_none)) : ((num8 < 13) ? s_tuft : ((num8 == 13) ? s_flower : s_none)));
		return ((num7 < array.Length && num6 < array[num7].Length) ? array[num7][num6] : '.') switch
		{
			'd' => e.Tuft, 
			'l' => e.Light, 
			's' => e.Speck, 
			'y' => Paint.Hex(16308288u), 
			_ => num, 
		};
	}

	private uint Cliff(int at, int wx, int wy, Earth e)
	{
		int num = _south[at];
		int num2 = _north[at];
		int num3 = _west[at];
		int val = _east[at];
		int val2 = num + num2 - 1;
		int num4 = Math.Min(22, Math.Max(12, val2));
		uint[] rock = e.Rock;
		float num5 = Paint.Noise((float)wx / 3.1f, (float)wy / 9f, 31);
		float num6 = Paint.Noise((float)wx / 6f, (float)wy / 23f, 32) * 5f;
		int num7 = Math.Min(num3, val);
		if (num <= num4)
		{
			if (num == 1 || num7 == 1)
			{
				return rock[0];
			}
			if (num <= 3)
			{
				return rock[1];
			}
			float num8 = (float)num / (float)num4;
			if (num >= num4 - 1 && num2 > 3)
			{
				return rock[5];
			}
			if (num >= num4 - 3 && num2 > 2)
			{
				return rock[4];
			}
			float num9 = MathF.Abs(((float)wx + num6 * 1.4f) / 8f % 1f - 0.5f) * 2f;
			float num10 = MathF.Sin(((float)num + num6) * 0.95f);
			float num11 = 1.2f + num8 * 1.6f + (num9 - 0.45f) * 1.7f + num10 * 0.45f + (num5 - 0.5f) * 1.3f;
			if (num9 < 0.16f)
			{
				num11 = Math.Min(num11, 1f);
			}
			if (num2 == 1)
			{
				return rock[0];
			}
			return rock[Math.Clamp((int)MathF.Round(num11), 1, 4)];
		}
		int num12 = Math.Min(num2, num7);
		if (num12 == 1)
		{
			return rock[0];
		}
		if (num12 <= 3)
		{
			if (num3 > 3 && num2 > 3)
			{
				return rock[2];
			}
			return rock[4];
		}
		switch (num12)
		{
		case 4:
			if (num3 > 4 && num2 > 4)
			{
				return rock[1];
			}
			return rock[3];
		case 5:
			return e.TopTuft;
		default:
			return Top(wx, wy, e, num - num4, num12);
		}
	}

	private static uint Top(int wx, int wy, Earth e, int fromLip, int near)
	{
		if (fromLip <= 1)
		{
			return e.TopTuft;
		}
		uint num = 0u;
		int num2 = int.MinValue;
		int num3 = (int)MathF.Floor((float)wy / 11f);
		for (int i = num3 - 1; i <= num3 + 1; i++)
		{
			int num4 = (i & 1) * 8;
			int num5 = (int)MathF.Floor((float)(wx + num4) / 16f);
			uint num6 = Paint.Chance(num5, i, 41);
			if ((num6 & 7) >= (e.Grass ? 1 : 4))
			{
				float num7 = (float)(num5 * 16 - num4 + 8 + ((num6 >> 4) & 3)) - 1.5f;
				float num8 = (float)(i * 11 + 6 + ((num6 >> 6) & 3)) - 1.5f;
				float num9 = (e.Grass ? 8.4f : (5.2f + (float)((num6 >> 8) & 3u)));
				float num10 = ((float)wx - num7) / num9;
				float num11 = ((float)wy - num8) / (num9 * 0.88f);
				float num12 = num10 * num10 + num11 * num11;
				if (!(num12 > 1f) && !(num8 < (float)num2) && near >= 6 && fromLip >= 3)
				{
					num2 = (int)num8;
					uint[] array = (e.Grass ? e.Leaves : e.Rock);
					float num13 = (0f - num10) * 0.55f - num11 * 0.75f + (1f - num12) * 0.55f + (Paint.Noise((float)wx / 2.2f, (float)wy / 1.9f, 42) - 0.5f) * 1.1f;
					num = ((num12 > 0.86f) ? array[0] : array[Math.Clamp((int)MathF.Round((e.Grass ? 2.3f : 2f) + num13 * 1.9f), 1, e.Grass ? 4 : 4)]);
				}
			}
		}
		if (num != 0)
		{
			return num;
		}
		if (!(Paint.Noise((float)wx / 3f, (float)wy / 3f, 43) > 0.62f))
		{
			return e.Top;
		}
		return e.TopTuft;
	}

	private void Things(uint[] picture, int x0, int y0)
	{
		bool[] array = new bool[400];
		for (int i = 0; i < 11; i++)
		{
			for (int j = 0; j < 16; j++)
			{
				int num = 32 + j * 16;
				int num2 = 32 + i * 16;
				int num3 = num2 * 320 + num;
				Kind kind = Kind.Ground;
				for (int k = 0; k < 4; k++)
				{
					Kind kind2 = _kind[num3 + (k & 1) * 8 + (k >> 1) * 8 * 320];
					if ((kind2 - 3 <= Kind.Sand || kind2 - 7 <= Kind.Sand) ? true : false)
					{
						kind = kind2;
					}
				}
				if (kind == Kind.Ground)
				{
					continue;
				}
				Earth earth = EarthAt(x0 + num + 8, y0 + num2 + 8);
				if (kind - 7 <= Kind.Sand)
				{
					Flat(picture, j, i, num3, kind, x0, y0);
					continue;
				}
				Array.Clear(array);
				for (int l = 0; l < 16; l++)
				{
					for (int m = 0; m < 16; m++)
					{
						array[(l + 2) * 20 + m + 2] = Shape(num + m, num2 + l);
					}
				}
				Close(array, 20);
				float[] array2 = Paint.Relief(array, 20, 20, (kind == Kind.Tree) ? 7 : 4);
				uint[] array3 = ((kind == Kind.Tree) ? earth.Leaves : (earth.Grass ? Paint.Ramp(Paint.Hex(7903336u)) : Paint.Ramp(earth.Rock[3])));
				uint[] array4 = Paint.Ramp(Paint.Hex(5798080u));
				for (int n = 0; n < 16; n++)
				{
					for (int num4 = 0; num4 < 16; num4++)
					{
						int num5 = num3 + n * 320 + num4;
						int num6 = (i * 16 + n) * 256 + j * 16 + num4;
						int num7 = (n + 2) * 20 + num4 + 2;
						if (!array[num7])
						{
							if (array[num7 - 1] || array[num7 - 20] || array[num7 - 20 - 1] || array[num7 - 40 - 1])
							{
								picture[num6] = Paint.Dim(picture[num6], 0.66f);
							}
							continue;
						}
						int num8 = _point[num5];
						int num9 = x0 + num + num4;
						int num10 = y0 + num2 + n;
						bool flag = !array[num7 - 1] || !array[num7 + 1] || !array[num7 - 20] || !array[num7 + 20];
						if (kind == Kind.Tree)
						{
							float num11 = (Paint.Noise((float)num9 / 1.7f, (float)num10 / 1.5f, 51) - 0.5f) * 2.6f;
							picture[num6] = (flag ? array3[0] : array3[Math.Clamp((int)MathF.Round(2.6f + array2[num7] * 2.4f + num11), 1, 6)]);
							continue;
						}
						uint[] array5 = ((num8 == 3) ? array4 : array3);
						float x = 3f + array2[num7] * 1.7f + num8 switch
						{
							0 => -2.2f, 
							2 => 2f, 
							_ => 0f, 
						};
						picture[num6] = ((flag && num8 != 2) ? array3[0] : array5[Math.Clamp((int)MathF.Round(x), 0, 6)]);
					}
				}
			}
		}
	}

	private bool Shape(int x, int y)
	{
		Kind kind = _kind[y * 320 + x];
		if (kind - 3 <= Kind.Sand)
		{
			return _point[y * 320 + x] != 2;
		}
		return false;
	}

	private static void Close(bool[] inside, int size)
	{
		bool[] inside2 = inside;
		bool[] open = new bool[inside2.Length];
		Stack<int> line = new Stack<int>();
		line.Push(0);
		open[0] = true;
		while (line.Count > 0)
		{
			int num = line.Pop();
			int num2 = num % size;
			int num3 = num / size;
			Go(num2 - 1, num3);
			Go(num2 + 1, num3);
			Go(num2, num3 - 1);
			Go(num2, num3 + 1);
		}
		for (int k = 0; k < inside2.Length; k++)
		{
			inside2[k] = !open[k];
		}
		void Go(int i, int j)
		{
			if ((uint)i < (uint)size && (uint)j < (uint)size && !open[j * size + i] && !inside2[j * size + i])
			{
				open[j * size + i] = true;
				line.Push(j * size + i);
			}
		}
	}

	private void Flat(uint[] picture, int sx, int sy, int first, Kind kind, int x0, int y0)
	{
		for (int i = 0; i < 16; i++)
		{
			for (int j = 0; j < 16; j++)
			{
				int num = first + i * 320 + j;
				int num2 = (sy * 16 + i) * 256 + sx * 16 + j;
				int num3 = _tile[num];
				int num4 = x0 + 32 + sx * 16 + j;
				int num5 = y0 + 32 + sy * 16 + i;
				if (_kind[num] != kind)
				{
					continue;
				}
				float num6 = Paint.Noise((float)num4 / 7f, (float)num5 / 1.3f, 61) * 1.6f;
				bool flag;
				if (kind == Kind.Steps)
				{
					int num7 = i / 4;
					flag = ((j == 0 || j == 15) ? true : false);
					bool flag2 = flag || i == 0;
					picture[num2] = (flag2 ? Paint.Hex(2629656u) : Paint.Dim((i % 4 == 0) ? Paint.Hex(14733488u) : ((i % 4 == 3) ? Paint.Hex(5785656u) : Paint.Hex(11049080u)), 1f - (float)num7 * 0.22f));
					continue;
				}
				if (num3 >= 118)
				{
					bool flag3 = j % 8 == 7 || i == 15;
					picture[num2] = (flag3 ? s_wood[0] : s_wood[Math.Clamp((int)(2f + ((j % 8 == 0) ? 1.6f : 0f) + Paint.Noise((float)num4 / 1.2f, (float)num5 / 8f, 62) * 1.8f), 1, 5)]);
					continue;
				}
				flag = ((j < 2 || j > 13) ? true : false);
				bool num8 = flag;
				int num9 = num2;
				uint num10;
				if (num8)
				{
					flag = ((j == 0 || j == 14) ? true : false);
					num10 = s_wood[(!flag) ? 1 : 5];
				}
				else
				{
					num10 = ((i % 4 == 3) ? s_wood[0] : s_wood[Math.Clamp((int)(2f + ((i % 4 == 0) ? 1.5f : 0f) + num6), 1, 5)]);
				}
				picture[num9] = num10;
			}
		}
	}
}
