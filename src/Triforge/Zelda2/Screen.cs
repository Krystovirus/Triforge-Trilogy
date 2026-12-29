using System;
using Triforge.Classic;
using Triforge.Zelda2.Art;

namespace Triforge.Zelda2;

public sealed class Screen
{
	private struct Part
	{
		public int X;

		public int Y;

		public int Control;

		public bool Straight;
	}

	internal enum Sides
	{
		More,
		Turned,
		Nothing
	}

	internal sealed class Look
	{
		public SideArt.Behind Behind;

		public Action<ClassicPicture>? Ground;

		public uint Frame;

		public bool OnMap;

		public Sides Past;

		public Place? Place;

		public SideLand? Land;

		public byte[]? Left;

		public byte[]? Right;

		public int Moved;
	}

	internal sealed class Place
	{
		public byte[] Squares = Array.Empty<byte>();

		public int From;

		public int To;

		public int View;

		public readonly byte[] Pictures = new byte[1024];

		public const int Down = 13;

		public const int Top = 32;

		public const int Screens = 4;

		public byte At(int x, int row)
		{
			x = Math.Clamp(x, From, To - 1);
			return Squares[(x >> 8) * 16 * 13 + row * 16 + ((x >> 4) & 0xF)];
		}
	}

	private readonly byte[] _chr;

	private readonly byte[] _squares = new byte[2048];

	private readonly byte[] _colours = new byte[32];

	private readonly byte[] _sprites = new byte[256];

	internal int Mirroring;

	internal bool Halves;

	internal int LowPictures;

	internal int HighPictures;

	private int _control;

	private int _show;

	private int _address;

	private int _asked;

	private bool _second;

	private byte _held;

	private Part _top;

	private Part _under;

	private bool _split;

	private const int Flame = 82;

	private const int FireBall = 206;

	internal bool CallsFrames => (_control & 0x80) != 0;

	private int SplitLine => Math.Min(240, _sprites[0] + 1 + Tall);

	private int Tall
	{
		get
		{
			if ((_top.Control & 0x20) == 0)
			{
				return 8;
			}
			return 16;
		}
	}

	internal int ScrollX
	{
		get
		{
			if (!_split)
			{
				return _top.X + (_top.Control & 1) * 256;
			}
			return _under.X + (_under.Control & 1) * 256;
		}
	}

	internal int ScrollY
	{
		get
		{
			if (!_split || !_under.Straight)
			{
				return _top.Y;
			}
			return _under.Y;
		}
	}

	internal bool HasCounters => _split;

	internal int BackColour => _colours[0];

	internal ReadOnlySpan<byte> Colours => _colours;

	internal Screen(byte[] chr)
	{
		_chr = chr;
	}

	internal void Reset()
	{
		Array.Clear(_squares);
		Array.Clear(_colours);
		Array.Clear(_sprites);
		_control = 0;
		_show = 0;
		_address = 0;
		_asked = 0;
		_second = false;
		_split = false;
		_top = default(Part);
		_under = default(Part);
	}

	internal void State(Zelda2Code.Held held)
	{
		held.Bytes(_squares);
		held.Bytes(_colours);
		held.Bytes(_sprites);
		held.Number(ref Mirroring);
		held.Flag(ref Halves);
		held.Number(ref LowPictures);
		held.Number(ref HighPictures);
		held.Number(ref _control);
		held.Number(ref _show);
		held.Number(ref _address);
		held.Number(ref _asked);
		held.Flag(ref _second);
		held.Byte(ref _held);
		held.Flag(ref _split);
		StateOf(held, ref _top);
		StateOf(held, ref _under);
	}

	private static void StateOf(Zelda2Code.Held held, ref Part part)
	{
		held.Number(ref part.X);
		held.Number(ref part.Y);
		held.Number(ref part.Control);
		held.Flag(ref part.Straight);
	}

	internal void BeginFrame()
	{
		if (_split)
		{
			_top.X = _under.X;
			_top.Control = _under.Control;
		}
		_split = false;
	}

	internal void TakeSprites(ReadOnlySpan<byte> from)
	{
		from.CopyTo(_sprites);
	}

	internal byte Read(int which)
	{
		switch (which)
		{
		case 2:
			_second = false;
			return 128;
		default:
			return 0;
		case 7:
		{
			byte result = _held;
			int num = _address & 0x3FFF;
			_held = ((num < 8192) ? _chr[Picture(num)] : _squares[Square(num)]);
			if (num >= 16128)
			{
				result = _colours[Colour(num)];
			}
			Along();
			return result;
		}
		}
	}

	internal byte AfterCounters()
	{
		_second = false;
		if (!_split)
		{
			_split = true;
			_under = _top;
			_under.Straight = false;
		}
		return 192;
	}

	internal void Write(int which, byte v)
	{
		ref Part reference = ref _split ? ref _under : ref _top;
		switch (which)
		{
		case 0:
			_control = (reference.Control = v);
			break;
		case 1:
			_show = v;
			break;
		case 5:
			if (!_second)
			{
				reference.X = v;
			}
			else if (!_split)
			{
				reference.Y = v;
			}
			_second = !_second;
			break;
		case 6:
			if (!_second)
			{
				_asked = v;
				_second = true;
				break;
			}
			_address = ((_asked << 8) & 0x3F00) | v;
			_second = false;
			if (_split)
			{
				reference.Control = (reference.Control & -4) | ((_address >> 10) & 3);
				reference.X = ((_address & 0x1F) << 3) | (reference.X & 7);
				reference.Y = (((_address >> 5) & 0x1F) << 3) | ((_address >> 12) & 3);
				reference.Straight = true;
			}
			break;
		case 7:
		{
			int num = _address & 0x3FFF;
			if (num >= 16128)
			{
				_colours[Colour(num)] = (byte)(v & 0x3Fu);
			}
			else if (num >= 8192)
			{
				_squares[Square(num)] = v;
			}
			Along();
			break;
		}
		case 2:
		case 3:
		case 4:
			break;
		}
	}

	private void Along()
	{
		_address = (_address + (((_control & 4) == 0) ? 1 : 32)) & 0x7FFF;
	}

	private static int Colour(int at)
	{
		if (((uint)at & 3u) != 0)
		{
			return at & 0x1F;
		}
		return at & 0xF;
	}

	private int Square(int at)
	{
		return Mirroring switch
		{
			0 => at & 0x3FF, 
			1 => 0x400 | (at & 0x3FF), 
			2 => at & 0x7FF, 
			_ => ((at & 0x800) >> 1) | (at & 0x3FF), 
		};
	}

	private int Picture(int at)
	{
		return (Halves ? ((((at < 4096) ? LowPictures : HighPictures) << 12) | (at & 0xFFF)) : (((LowPictures & 0x1E) << 12) | at)) % _chr.Length;
	}

	internal int SquareAt(int x, int y)
	{
		return _squares[Square(0x2000 | ((x & 0x100) << 2) | ((y >> 3) % 30 << 5) | ((x >> 3) & 0x1F))];
	}

	internal bool IsBlank(int square)
	{
		int num = Picture(((_top.Control & 0x10) << 8) | (square << 4));
		for (int i = 0; i < 16; i++)
		{
			if (_chr[num + i] != 0)
			{
				return false;
			}
		}
		return true;
	}

	internal int SpriteX(int n)
	{
		return _sprites[n * 4 + 3];
	}

	internal int SpriteY(int n)
	{
		return _sprites[n * 4];
	}

	internal void Draw(ClassicPicture picture, Look look)
	{
		picture.Unclip();
		picture.Into = ClassicLayer.Ground;
		picture.Fill(ClassicColours.All[_colours[0]]);
		look.Ground?.Invoke(picture);
		Span<uint> to = stackalloc uint[picture.Width];
		Span<bool> solid = stackalloc bool[picture.Width];
		int num = (_split ? SplitLine : 240);
		for (int i = 0; i < 240; i++)
		{
			ref Part reference = ref i < num ? ref _top : ref _under;
			solid.Clear();
			int from = ((i < num || !reference.Straight) ? (_top.Y + i) : (reference.Y + i - num));
			int num2 = i * picture.Width;
			if (look.Behind != 0 && look.Ground == null)
			{
				SideArt.Line(look.Behind, to, picture.Side, i, ScrollX, look.Frame);
				picture.Into = ClassicLayer.Ground;
				for (int j = 0; j < to.Length; j++)
				{
					picture.Put(num2 + j, to[j], false);
				}
			}
			if (((uint)_show & 8u) != 0 && (look.Ground == null || (_split && i < num)))
			{
				Line(picture, i, from, in reference, solid, _split && i < num, look);
			}
			if (look.Place != null && ((uint)_show & 8u) != 0 && i >= num)
			{
				Beyond(picture, i, look.Place, reference.Control, solid, look);
			}
			if ((_show & 0x10) == 0)
			{
				continue;
			}
			Sprites(picture, i, solid, look.OnMap, _sprites, _split ? 1 : 0, 0, 0, 256);
			if (i >= num)
			{
				if (look.Left != null)
				{
					Sprites(picture, i, solid, false, look.Left, 0, -picture.Side - look.Moved, -picture.Side, 0);
				}
				if (look.Right != null)
				{
					Sprites(picture, i, solid, false, look.Right, 0, picture.Side - look.Moved, 256, 256 + picture.Side);
				}
			}
		}
	}

	private void Line(ClassicPicture picture, int y, int from, in Part part, Span<bool> solid, bool counters, Look look)
	{
		int num = (part.Control >> 1) & 1;
		while (from >= 240)
		{
			from -= 240;
			num ^= 1;
		}
		int num2 = (part.Control & 0x10) << 8;
		int width = picture.Width;
		int num3 = y * width;
		int num4 = ((counters || look.Place != null) ? picture.Side : 0);
		int num5 = ((counters || look.Place != null) ? (picture.Side + 256) : width);
		for (int i = num4; i < num5; i++)
		{
			int num6 = i - picture.Side;
			if ((uint)num6 > 255u && look.Past != 0 && !counters)
			{
				if (look.Past == Sides.Nothing)
				{
					continue;
				}
				num6 = ((num6 < 0) ? (-1 - num6) : (511 - num6));
			}
			int num7 = (num6 + part.X + (part.Control & 1) * 256) & 0x1FF;
			int num8 = 0x2000 | (num << 11) | ((num7 & 0x100) << 2);
			int num9 = (num7 >> 3) & 0x1F;
			int num10 = from >> 3;
			int num11 = _squares[Square(num8 | (num10 << 5) | num9)];
			if (!counters && look.Land != null)
			{
				Place place = look.Place;
				if (place != null)
				{
					int num12 = y - 32;
					if (num12 >= 0 && num12 < 208)
					{
						int num13 = i - picture.Side + place.View;
						int num14 = place.At(num13, y - 32 >> 4);
						if (look.Land.Of(num14) != 0 && place.Pictures[(num14 << 2) | ((num13 >> 2) & 2) | ((y >> 3) & 1)] == num11)
						{
							solid[i] = Painted(picture, num3 + i, num13, y - 32, num14, look);
							continue;
						}
					}
				}
			}
			int num15 = num2 | (num11 << 4) | (from & 7);
			int num16 = 7 - (num7 & 7);
			int num17 = ((_chr[Picture(num15)] >> num16) & 1) | (((_chr[Picture(num15 | 8)] >> num16) & 1) << 1);
			if (num17 != 0)
			{
				int num18 = (_squares[Square(num8 | 0x3C0 | (num10 >> 2 << 3) | (num9 >> 2))] >> (((num10 & 2) << 1) | (num9 & 2))) & 3;
				uint c = ClassicColours.Swapped[_colours[(num18 << 2) | num17]];
				picture.Into = ((!counters) ? ClassicLayer.Ground : ClassicLayer.Sign);
				picture.Put(num3 + i, c, true);
				solid[i] = true;
			}
		}
	}

	private static bool Painted(ClassicPicture picture, int at, int x, int y, int code, Look look)
	{
		SideLand.Kind kind = look.Land.Of(code);
		bool burns = false;
		bool flag = kind - 10 <= SideLand.Kind.Gone;
		uint num = (flag ? look.Land.WaterAt(x, y, code, kind == SideLand.Kind.WaterTop, look.Frame, out burns) : ((kind != SideLand.Kind.Gone) ? look.Land.ColourAt(x, y, code) : 0u));
		if (num == 0)
		{
			return false;
		}
		picture.Into = ((!burns) ? ClassicLayer.Ground : ClassicLayer.Fire);
		picture.Put(at, num, false);
		return true;
	}

	private bool Burning(int tile)
	{
		return tile switch
		{
			206 => ((ReadOnlySpan<byte>)_chr.AsSpan(Picture(3296), 16)).SequenceEqual((ReadOnlySpan<byte>)_chr.AsSpan(3296, 16)), 
			82 => true, 
			_ => false, 
		};
	}

	private void Beyond(ClassicPicture picture, int y, Place place, int control, Span<bool> solid, Look look)
	{
		int num = y - 32 >> 4;
		if ((uint)num >= 13u)
		{
			return;
		}
		int num2 = (control & 0x10) << 8;
		int num3 = y * picture.Width;
		int side = picture.Side;
		for (int i = 0; i < picture.Width; i++)
		{
			if (i == side)
			{
				i += 256;
			}
			if (i >= picture.Width)
			{
				break;
			}
			int num4 = i - side + place.View;
			int num5 = place.At(num4, num);
			int num6 = place.Pictures[(num5 << 2) | ((num4 >> 2) & 2) | ((y >> 3) & 1)];
			int num7 = num2 | (num6 << 4) | (y & 7);
			if (look.Land != null && look.Land.Of(num5) != 0)
			{
				solid[i] = Painted(picture, num3 + i, num4, y - 32, num5, look);
				continue;
			}
			int num8 = 7 - (num4 & 7);
			int num9 = ((_chr[Picture(num7)] >> num8) & 1) | (((_chr[Picture(num7 | 8)] >> num8) & 1) << 1);
			if (num9 != 0)
			{
				picture.Into = ClassicLayer.Ground;
				picture.Put(num3 + i, ClassicColours.Swapped[_colours[(num5 >> 6 << 2) | num9]], true);
				solid[i] = true;
			}
		}
	}

	private void Sprites(ClassicPicture picture, int y, Span<bool> solid, bool map, byte[] sprites, int first, int along, int from, int to)
	{
		int tall = Tall;
		int width = picture.Width;
		picture.Into = ClassicLayer.Being;
		for (int num = 63; num >= first; num--)
		{
			int num2 = y - sprites[num * 4] - 1;
			if ((uint)num2 < (uint)tall)
			{
				int num3 = sprites[num * 4 + 1];
				int num4 = sprites[num * 4 + 2];
				int num5 = sprites[num * 4 + 3];
				if (!map || num5 < 248)
				{
					if (((uint)num4 & 0x80u) != 0)
					{
						num2 = tall - 1 - num2;
					}
					int num6 = ((tall == 16) ? (((num3 & 1) << 12) | (((num3 & 0xFE) | (num2 >> 3)) << 4) | (num2 & 7)) : (((_top.Control & 8) << 9) | (num3 << 4) | num2));
					int num7 = _chr[Picture(num6)];
					int num8 = _chr[Picture(num6 | 8)];
					picture.Into = ((tall == 16 && Burning(num3)) ? ClassicLayer.Fire : ClassicLayer.Being);
					for (int i = 0; i < 8; i++)
					{
						if (num5 + i + along >= from && num5 + i + along < to)
						{
							int num9 = ((((uint)num4 & 0x40u) != 0) ? i : (7 - i));
							int num10 = ((num7 >> num9) & 1) | (((num8 >> num9) & 1) << 1);
							int num11 = num5 + i + along + picture.Side;
							if (num10 != 0 && ((num4 & 0x20) == 0 || !solid[num11]))
							{
								picture.Put(y * width + num11, ClassicColours.Swapped[_colours[0x10 | ((num4 & 3) << 2) | num10]], true);
							}
						}
					}
				}
			}
		}
	}
}
