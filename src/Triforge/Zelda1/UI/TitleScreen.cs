using System;
using System.Collections.Generic;
using Triforge.Classic;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal sealed class TitleScreen
{
	private enum Part
	{
		Title,
		Night,
		Rise,
		Read,
		Treasures,
		End
	}

	private static readonly int s_things = At(2, 32895);

	private static readonly int s_letters = At(2, 34687);

	private static readonly int s_marks = At(2, 36479);

	private static readonly int s_titleThings = At(1, 36276);

	private static readonly int s_titleGround = At(1, 38580);

	private static readonly int s_titleMap = At(6, 43113);

	private static readonly int s_storyMap = At(6, 41982);

	private static readonly int s_leaves = At(2, 37102);

	private static readonly int s_lines = At(2, 37214);

	private static readonly int s_left = At(2, 37440);

	private static readonly int s_right = At(2, 37462);

	private static readonly int s_lastTiles = At(2, 37482);

	private static readonly int s_lastHow = At(2, 37506);

	private static readonly int s_texts = At(2, 38061);

	private static readonly int s_titleColours = At(2, 38129);

	private static readonly int s_storyColours = At(2, 38226);

	private static readonly int s_night = At(2, 39273);

	private static readonly int s_nightTimes = At(2, 39785);

	private const int Lines = 175;

	private const int Leaves = 28;

	private const int Rows = 22;

	private readonly Game _game;

	private readonly byte[] _prg;

	private readonly byte[] _points = new byte[8192];

	private readonly byte[] _map = new byte[2048];

	private readonly byte[] _colours = new byte[32];

	private Part _part;

	private int _time;

	private int _frame;

	private int _glow;

	private int _glowTime;

	private int _night;

	private int _nightTime;

	private readonly int[] _waves = new int[3];

	private int _view;

	private int _line;

	private int _text;

	private int _row;

	private int _gone;

	private int _nextTile;

	private int _nextShade;

	private readonly List<(int Item, int X, int Y)> _shown = new List<(int, int, int)>();

	private static readonly byte[] s_glows = new byte[8] { 39, 55, 55, 39, 23, 7, 7, 23 };

	public bool Over { get; private set; }

	private static int At(int bank, int address)
	{
		return (bank << 14) | (address & 0x3FFF);
	}

	public TitleScreen(Game game, byte[] prg)
	{
		_game = game;
		_prg = prg;
		Put(s_things, 1792, 0);
		Put(s_letters, 1792, 4096);
		Put(s_marks, 224, 7968);
		Put(s_titleThings, 2304, 1792);
		Put(s_titleGround, 2080, 5888);
		Begin();
		void Put(int from, int size, int to)
		{
			Array.Copy(prg, from, _points, to, size);
		}
	}

	public static bool IsIn(byte[] prg)
	{
		if (prg.Length >= 131072 && ((ReadOnlySpan<byte>)prg.AsSpan(s_leaves, 4)).SequenceEqual((ReadOnlySpan<byte>)new byte[4] { 119, 202, 194, 208 }))
		{
			return ((ReadOnlySpan<byte>)prg.AsSpan(s_nightTimes, 4)).SequenceEqual((ReadOnlySpan<byte>)new byte[4] { 8, 8, 6, 5 });
		}
		return false;
	}

	private void Begin()
	{
		_part = Part.Title;
		_time = 0;
		_view = 0;
		_night = 0;
		_nightTime = 0;
		_glow = 0;
		_glowTime = 0;
		ref int reference = ref _waves[0];
		ref int reference2 = ref _waves[1];
		ref int reference3 = ref _waves[2];
		reference = 182;
		reference2 = 200;
		reference3 = 216;
		_shown.Clear();
		Array.Fill(_map, (byte)36);
		Array.Clear(_map, 960, 64);
		Array.Clear(_map, 1984, 64);
		Lay(s_titleMap);
		Array.Copy(_prg, s_titleColours, _colours, 0, 32);
		_game.Sound.PlaySong(SongId.Intro, SongStream.MainSong, false);
	}

	private void Lay(int from)
	{
		while (_prg[from] < 128)
		{
			int num = (_prg[from] << 8) | _prg[from + 1];
			int num2 = _prg[from + 2];
			int num3 = num2 & 0x3F;
			if (num3 == 0)
			{
				num3 = 64;
			}
			from += 3;
			for (int i = 0; i < num3; i++)
			{
				_map[Place(num)] = _prg[from];
				num += (((num2 & 0x80) == 0) ? 1 : 32);
				if ((num2 & 0x40) == 0)
				{
					from++;
				}
			}
			if (((uint)num2 & 0x40u) != 0)
			{
				from++;
			}
		}
	}

	private static int Place(int address)
	{
		return ((address & 0x800) >> 1) | (address & 0x3FF);
	}

	public void Frame()
	{
		_frame++;
		if (_game.Input.IsButtonPressing(GameButton.Start) || _game.Input.IsButtonPressing(GameButton.A))
		{
			_game.Sound.StopAll();
			Over = true;
			return;
		}
		switch (_part)
		{
		case Part.Title:
			Fall();
			Glow();
			if (++_time == 512)
			{
				_part = Part.Night;
				_time = 0;
			}
			break;
		case Part.Night:
			Fall();
			if (_nightTime-- <= 0)
			{
				Array.Copy(_prg, s_night + _night * 32, _colours, 0, 32);
				_nightTime = _prg[s_nightTimes + _night] - 1;
				if (++_night == 14)
				{
					Story();
				}
			}
			break;
		case Part.Rise:
			if ((_frame & 1) == 0 && ++_view == 488)
			{
				_part = Part.Read;
				_time = 0;
				_view = 8;
			}
			break;
		case Part.Read:
			if (++_time == 256)
			{
				_part = Part.Treasures;
				_time = 0;
			}
			break;
		case Part.Treasures:
		{
			if (((uint)_frame & (true ? 1u : 0u)) != 0)
			{
				break;
			}
			for (int num = _shown.Count - 1; num >= 0; num--)
			{
				List<(int Item, int X, int Y)> shown = _shown;
				int index = num;
				(int, int, int) value = _shown[num];
				value.Item3 = _shown[num].Y - 1;
				shown[index] = value;
				if (_shown[num].Y <= -16)
				{
					_shown.RemoveAt(num);
				}
			}
			if (++_gone == 1408)
			{
				_part = Part.End;
				_time = 0;
				break;
			}
			_view = (_view + 1) % 480;
			if (_gone % 8 == 0)
			{
				NextLine();
			}
			break;
		}
		default:
			if (++_time == 313)
			{
				Begin();
			}
			break;
		}
	}

	private void Fall()
	{
		for (int i = 0; i < _waves.Length; i++)
		{
			if ((_waves[i] += 2) >= 227)
			{
				_waves[i] = 178;
			}
		}
	}

	private void Glow()
	{
		if (_glowTime-- <= 0)
		{
			_colours[6] = s_glows[_glow];
			_glow = (_glow + 1) % s_glows.Length;
			_glowTime = ((_glow == 0) ? 16 : 6);
		}
	}

	private void Story()
	{
		_part = Part.Rise;
		_time = 0;
		_view = 256;
		_line = 0;
		_text = 0;
		_row = 0;
		_gone = 0;
		_nextTile = 10496;
		_nextShade = 11232;
		Array.Fill(_map, (byte)36);
		Array.Clear(_map, 960, 64);
		Array.Clear(_map, 1984, 64);
		Lay(s_storyMap);
		Array.Copy(_prg, s_storyColours, _colours, 0, 32);
	}

	private void NextLine()
	{
		int num = ((_line < 175) ? _prg[s_lines + _line] : 0);
		if (((uint)num & 0x20u) != 0 && _row < 22)
		{
			int num2 = _prg[s_left + _row];
			int item = _prg[s_right + _row];
			if (num2 >= 48)
			{
				_shown.Add((num2, 104, 239));
			}
			else if (num2 == 27)
			{
				_shown.Add((num2, 120, 239));
			}
			else
			{
				_shown.Add((num2, 68, 239));
				_shown.Add((item, 172, 239));
			}
			_row++;
		}
		int num3 = Place(_nextTile);
		Array.Fill(_map, (byte)36, num3, 32);
		if (((uint)num & 0x80u) != 0)
		{
			int num4 = s_texts + 2 * _text++;
			int num5 = At(2, _prg[num4] | (_prg[num4 + 1] << 8));
			int num6 = _prg[num5++];
			while (_prg[num5] != byte.MaxValue && num6 < 32)
			{
				_map[num3 + num6] = _prg[num5++];
				num6++;
			}
		}
		_nextTile = ((_nextTile == 11168) ? 8192 : ((_nextTile == 9120) ? 10240 : (_nextTile + 32)));
		if (((uint)num & 0x40u) != 0)
		{
			Array.Clear(_map, Place(_nextShade), 8);
			_nextShade = ((_nextShade == 11256) ? 9152 : ((_nextShade == 9208) ? 11200 : (_nextShade + 8)));
		}
		_line++;
	}

	public void Draw(ClassicPicture picture)
	{
		Part part = _part;
		bool flag = (uint)part <= 1u;
		bool flag2 = flag;
		int side = picture.Side;
		int width = picture.Width;
		for (int i = 0; i < 240; i++)
		{
			int num = (flag2 ? i : ((_view + i) % 480));
			int num2 = num / 240 * 1024;
			int num3 = num % 240;
			for (int j = 0; j < width; j++)
			{
				int num4 = j - side;
				flag = ((num4 < 0 || num4 > 255) ? true : false);
				bool flag3 = flag;
				if (flag3)
				{
					if (!flag2)
					{
						continue;
					}
					num4 = ((num4 < 0) ? (-1 - num4) : (511 - num4));
				}
				int num5 = _map[num2 + (num3 >> 3) * 32 + (num4 >> 3)];
				int num6 = (num5 << 4) | 0x1000 | (num3 & 7);
				int num7 = ((_points[num6] >> 7 - (num4 & 7)) & 1) | (((_points[num6 | 8] >> 7 - (num4 & 7)) & 1) << 1);
				int num8 = (_map[num2 + 960 + (num3 >> 5) * 8 + (num4 >> 5)] >> ((((num3 >> 4) & 1) << 2) | (((num4 >> 4) & 1) << 1))) & 3;
				if (flag3 && (num8 != 0 || num5 < 112))
				{
					num7 = 0;
				}
				picture.Into = (flag2 ? ClassicLayer.Ground : ClassicLayer.Sign);
				if (num7 != 0)
				{
					picture.Put(i * width + j, ClassicColours.Swapped[_colours[(num8 << 2) | num7]], flag2);
				}
				else if (flag2)
				{
					picture.Put(i * width + j, Sky(picture, j - side, i), false);
				}
			}
		}
		if (flag2)
		{
			for (int k = 0; k < 4; k++)
			{
				Thing(picture, 162 + k * 2 + (_frame & 8), 0, 80 + k * 8, 168);
				int[] waves = _waves;
				foreach (int num9 in waves)
				{
					Thing(picture, 178 + k * 2 + ((num9 >= 194) ? 16 : ((num9 >= 185) ? 8 : 0)), 0, 80 + k * 8, num9);
				}
			}
			if (_part == Part.Title)
			{
				for (int num10 = 27; num10 >= 0; num10--)
				{
					Thing(picture, _prg[s_leaves + num10 * 4 + 1], _prg[s_leaves + num10 * 4 + 2], _prg[s_leaves + num10 * 4 + 3], _prg[s_leaves + num10 * 4]);
				}
			}
			return;
		}
		part = _part;
		if ((uint)(part - 4) > 1u)
		{
			return;
		}
		for (int m = 0; m < 4; m++)
		{
			Graphics.SetPaletteIndexed((Palette)(4 + m), _colours.AsSpan(16 + m * 4, 4));
		}
		foreach (var (num11, num12, y) in _shown)
		{
			if (num11 < 48)
			{
				GlobalFunctions.DrawItemWide(_game, (ItemId)num11, num12, y);
				continue;
			}
			for (int n = 0; n < 6; n++)
			{
				int num13 = (num11 & 0xF) * 6 + n;
				byte b = _prg[s_lastTiles + num13];
				if (b != 0)
				{
					Thing(picture, b, _prg[s_lastHow + num13], num12 + n * 8, y);
				}
			}
		}
	}

	private void Thing(ClassicPicture picture, int tile, int how, int x, int y)
	{
		picture.Into = ClassicLayer.Being;
		for (int i = 0; i < 16; i++)
		{
			int num = ((((uint)how & 0x80u) != 0) ? (15 - i) : i);
			int num2 = y + 1 + i;
			if ((uint)num2 >= 240u)
			{
				continue;
			}
			int num3 = ((tile & 1) << 12) | (((tile & 0xFE) | (num >> 3)) << 4) | (num & 7);
			for (int j = 0; j < 8; j++)
			{
				int num4 = ((((uint)how & 0x40u) != 0) ? j : (7 - j));
				int num5 = ((_points[num3] >> num4) & 1) | (((_points[num3 | 8] >> num4) & 1) << 1);
				if (num5 != 0 && x + j < 256)
				{
					picture.Put(num2 * picture.Width + picture.Side + x + j, ClassicColours.Swapped[_colours[0x10 | ((how & 3) << 2) | num5]], true);
				}
			}
		}
	}

	private uint Sky(ClassicPicture picture, int x, int y)
	{
		uint num = ClassicColours.Swapped[_colours[0]];
		if (!picture.Modern)
		{
			return num;
		}
		int num2 = (int)((num & 0xFF) + ((num >> 8) & 0xFF) + ((num >> 16) & 0xFF));
		float num3 = MathF.Floor((float)(y + ((((uint)(x + y) & (true ? 1u : 0u)) != 0) ? 6 : 0)) / 12f) / 20f;
		if (num2 < 160)
		{
			uint num4 = Paint.Chance(x, y, 71);
			if (num4 % 197 == 0 && y < 150)
			{
				if (((num4 >> 12) & 0x3F) <= (uint)((_frame >> 2) & 0x3F))
				{
					return Paint.Hex(7897264u);
				}
				return Paint.Hex(15263999u);
			}
		}
		if (!(num3 < 0.5f))
		{
			return Paint.Mix(num, Paint.Hex(16774360u), (num2 < 160) ? 0.04f : ((num3 - 0.5f) * 0.7f));
		}
		return Paint.Mix(num, Paint.Mix(num, Paint.Hex(3166368u), 0.45f), (0.5f - num3) * 1.5f);
	}
}
