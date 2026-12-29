namespace Triforge.Zelda1;

internal sealed class TextBox
{
	public const int StartX = 32;

	public const int StartY = 104;

	public const int CharDelay = 6;

	private int _left = 32;

	private int _top = 104;

	private int _height = 8;

	private readonly int _charDelay;

	private int _charTimer;

	private bool _drawingDialog = true;

	private readonly Game _game;

	private byte[] _text;

	private int _currentTextIndex;

	public TextBox(Game game, byte[] text, int delay)
	{
		_game = game;
		_text = text;
		_charDelay = (Game.Cheats.SpeedUp ? 1 : delay);
		if (_charDelay < 1)
		{
			_charDelay = 1;
		}
	}

	public TextBox(Game game, byte[] text)
		: this(game, text, 6 - game.Enhancements.TextSpeed + 1)
	{
	}

	public void Reset(byte[] text)
	{
		_drawingDialog = true;
		_charTimer = 0;
		_text = text;
		_currentTextIndex = 0;
	}

	public bool IsDone()
	{
		return !_drawingDialog;
	}

	public int GetHeight()
	{
		return _height;
	}

	public int GetX()
	{
		return _left;
	}

	public int GetY()
	{
		return _top;
	}

	public void SetX(int x)
	{
		_left = x;
	}

	public void SetY(int y)
	{
		_top = y;
	}

	public void Update()
	{
		if (!_drawingDialog)
		{
			return;
		}
		if (_charTimer != 0)
		{
			_charTimer--;
			return;
		}
		int num2;
		do
		{
			byte num = _text[_currentTextIndex];
			num2 = num & 0x3F;
			switch (num & 0xC0)
			{
			case 192:
				_drawingDialog = false;
				break;
			default:
				_height += 8;
				break;
			case 0:
				break;
			}
			_currentTextIndex++;
			if (num2 != 37)
			{
				_game.Sound.PlayEffect(SoundEffect.Character);
			}
		}
		while (_drawingDialog && num2 == 37);
		_charTimer = _charDelay - 1;
	}

	public void Draw()
	{
		int num = _left;
		int num2 = _top;
		for (int i = 0; i < _currentTextIndex; i++)
		{
			byte num3 = _text[i];
			int num4 = num3 & 0xC0;
			int num5 = num3 & 0x3F;
			if (num5 != 37)
			{
				GlobalFunctions.DrawChar((byte)num5, num, num2, Palette.WhiteBgPalette);
			}
			if (num4 == 0)
			{
				num += 8;
				continue;
			}
			num = 32;
			num2 += 8;
		}
	}
}
