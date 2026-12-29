using System;
using System.Linq;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal sealed class CreditsType
{
	[StructLayout(LayoutKind.Sequential, Pack = 1)]
	private struct LineStruct : ILoadVariableLengthData<Line>
	{
		public byte Length;

		public byte Col;

		public readonly Line LoadVariableData(ReadOnlySpan<byte> buf)
		{
			byte[] text = buf.Slice(0, Length).ToArray();
			return new Line(Col, text);
		}
	}

	private record Line(byte Col, byte[] Text);

	public const int StartY = 240;

	private const int AllLines = 96;

	private readonly Game _game;

	private readonly TableResource<LineStruct> _textTable;

	private readonly byte[] _lineBmp;

	private int _fraction;

	private int _tileOffset;

	private int _top = 240;

	private int _windowTop = 240;

	private int _windowTopLine;

	private int _windowBottomLine = 1;

	private int _windowFirstMappedLine;

	private int[]? _playerLine;

	public CreditsType(Game game)
	{
		_game = game;
		_textTable = TableResource<LineStruct>.Load("credits.tab");
		_lineBmp = new Asset("creditsLinesBmp.dat").ReadAllBytes();
	}

	public bool IsDone()
	{
		return _windowTopLine == GetTopLineAtEnd();
	}

	public int GetTop()
	{
		return _top;
	}

	private int GetTopLineAtEnd()
	{
		if (_game.World.GetProfile().Quest != 0)
		{
			return 61;
		}
		return 46;
	}

	public void Update()
	{
		if (_windowTopLine == GetTopLineAtEnd())
		{
			return;
		}
		_fraction++;
		if (_fraction != 2)
		{
			return;
		}
		_fraction = 0;
		_tileOffset++;
		_windowTop--;
		_top--;
		if (_tileOffset < 8)
		{
			return;
		}
		_tileOffset -= 8;
		if (_windowTop < 0)
		{
			_windowTop += 8;
			if (_windowTopLine < 95)
			{
				int num = _windowTopLine / 8;
				int num2 = _windowTopLine % 8;
				if ((_lineBmp[num] & (128 >> num2)) != 0)
				{
					_windowFirstMappedLine++;
				}
				_windowTopLine++;
			}
		}
		if (_windowBottomLine < 96)
		{
			_windowBottomLine++;
		}
	}

	private int[] GetPlayerLine(Line line)
	{
		PlayerProfile profile = _game.World.GetProfile();
		if (_playerLine == null)
		{
			_playerLine = ZeldaString.EnumerateText($"{ZeldaString.FromBytes(line.Text)} {profile.Name} {profile.Deaths}").ToArray();
		}
		return _playerLine;
	}

	private static void DrawHorizWallLine(int x, int y, int length)
	{
		for (int i = 0; i < length; i++)
		{
			GlobalFunctions.DrawChar(250, x, y, Palette.WhiteBgPalette);
			x += 8;
		}
	}

	public void Draw()
	{
		int num = _windowFirstMappedLine;
		int num2 = _windowTop;
		PlayerProfile profile = _game.World.GetProfile();
		for (int i = _windowTopLine; i < _windowBottomLine; i++)
		{
			if (num >= _textTable.Length)
			{
				break;
			}
			if (profile.Quest == 0 && num >= 16)
			{
				break;
			}
			int num3 = i / 8;
			int num4 = i % 8;
			int num5 = _lineBmp[num3] & (128 >> num4);
			int num6 = 0;
			if (i > 1 && i < 44)
			{
				GlobalFunctions.DrawChar(250, 24, num2, Palette.WhiteBgPalette);
				GlobalFunctions.DrawChar(250, 224, num2, Palette.WhiteBgPalette);
				num6 = (i + 6) / 7 % 3 + 1;
			}
			else if (profile.Quest == 1)
			{
				num6 = num switch
				{
					13 => 1, 
					18 => 2, 
					_ => num6, 
				};
			}
			if (num5 != 0)
			{
				int num7 = num;
				if (profile.Quest == 1 && num >= 12)
				{
					num7 += 4;
				}
				Line line = _textTable.LoadVariableLengthData<LineStruct, Line>(num7);
				byte[] text = line.Text;
				int x = line.Col * 8;
				if (profile.Quest == 1 && num == 13)
				{
					GlobalFunctions.DrawString(GetPlayerLine(line), x, num2, (Palette)num6);
				}
				else
				{
					GlobalFunctions.DrawString(text, x, num2, (Palette)num6);
				}
				num++;
			}
			switch (i)
			{
			case 1:
				DrawHorizWallLine(24, num2, 10);
				DrawHorizWallLine(160, num2, 9);
				break;
			case 44:
				DrawHorizWallLine(24, num2, 26);
				break;
			}
			num2 += 8;
		}
		if (IsDone())
		{
			num2 = 128;
			GlobalFunctions.DrawItem(_game, ItemId.PowerTriforce, 120, num2, 0);
			new SpriteImage(TileSheet.Boss, AnimationId.LinkWalk_LittleShield_Left).Draw(TileSheet.Boss, 120, num2, Palette.SeaPal);
		}
	}
}
