using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal sealed class RegisterMenu : Menu
{
	private const string Quest2Name = "zelda";

	private const string Quest2RussianName = "зельда";

	private const string RegisterEndStr = "Press Start To Register";

	private const string CharSetStrBlank = "                     ";

	private static readonly ImmutableArray<string> _charSetStrs = ImmutableCollectionsMarshal.AsImmutableArray(Words.Letters.SelectMany((string row) => new string[2] { row, "                     " }).SkipLast(1).ToArray());

	private readonly Game _game;

	private readonly List<PlayerProfile> _profiles;

	private readonly PlayerProfile _profile;

	private int _namePos;

	private int _charPosCol;

	private int _charPosRow;

	public RegisterMenu(Game game, List<PlayerProfile> profiles)
	{
		_game = game;
		_profiles = profiles;
		_profile = new PlayerProfile();
		_profile.Initialize();
	}

	private void AddCharToName(char ch)
	{
		PlayerProfile profile = _profile;
		if (profile.Name == null)
		{
			string text2 = (profile.Name = "");
		}
		if (_profile.Name.Length < 8)
		{
			PlayerProfile profile2 = _profile;
			ReadOnlySpan<char> readOnlySpan = profile2.Name;
			char reference = ch;
			profile2.Name = string.Concat(readOnlySpan, new ReadOnlySpan<char>(ref reference));
			_namePos = Math.Min(_profile.Name.Length, 7);
		}
	}

	private char GetSelectedChar()
	{
		return _charSetStrs[_charPosRow][_charPosCol];
	}

	private void MoveCharSetCursorH(int dir)
	{
		int num = "                     ".Length * _charSetStrs.Length;
		for (int i = 0; i < num; i++)
		{
			_charPosCol += dir;
			if (_charPosCol < 0)
			{
				_charPosCol = "                     ".Length - 1;
				MoveCharSetCursorV(-1, false);
			}
			else if (_charPosCol >= "                     ".Length)
			{
				_charPosCol = 0;
				MoveCharSetCursorV(1, false);
			}
			if (GetSelectedChar() != ' ')
			{
				break;
			}
		}
	}

	private void MoveCharSetCursorV(int dir, bool skip = true)
	{
		ImmutableArray<string>.Enumerator enumerator = _charSetStrs.GetEnumerator();
		while (enumerator.MoveNext())
		{
			_ = enumerator.Current;
			_charPosRow += dir;
			if (_charPosRow < 0)
			{
				_charPosRow = _charSetStrs.Length - 1;
			}
			else if (_charPosRow >= _charSetStrs.Length)
			{
				_charPosRow = 0;
			}
			if (GetSelectedChar() != ' ' || !skip)
			{
				break;
			}
		}
	}

	private void CommitFiles()
	{
		if (string.IsNullOrWhiteSpace(_profile.Name))
		{
			_profile.Name = Words.Say("link");
		}
		_profiles.Add(_profile);
		if (_profile.Name.IEquals("zelda") || _profile.Name.IEquals("зельда"))
		{
			_profile.Quest = 1;
		}
		SaveFolder.SaveProfiles();
	}

	public override void Update()
	{
		if (_game.Input.IsButtonPressing(GameButton.Start))
		{
			CommitFiles();
			_game.World.GotoFileMenu(_profiles);
		}
		else if (_game.Input.IsButtonPressing(GameButton.A))
		{
			AddCharToName(GetSelectedChar());
			_game.Sound.PlayEffect(SoundEffect.PutBomb);
		}
		else if (_game.Input.IsButtonPressing(GameButton.B))
		{
			if (string.IsNullOrEmpty(_profile.Name))
			{
				_game.World.GotoFileMenu(_profiles);
				return;
			}
			PlayerProfile profile = _profile;
			string name = _profile.Name;
			profile.Name = name.Substring(0, name.Length - 1);
			_namePos = _profile.Name.Length;
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		else if (_game.Input.IsButtonPressing(GameButton.Right))
		{
			MoveCharSetCursorH(1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		else if (_game.Input.IsButtonPressing(GameButton.Left))
		{
			MoveCharSetCursorH(-1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		else if (_game.Input.IsButtonPressing(GameButton.Down))
		{
			MoveCharSetCursorV(1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		else if (_game.Input.IsButtonPressing(GameButton.Up))
		{
			MoveCharSetCursorV(-1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
	}

	public override void Draw()
	{
		Graphics.Begin();
		Graphics.Clear(4278190080u);
		int y;
		if (((uint)(_game.FrameCounter >> 3) & (true ? 1u : 0u)) != 0)
		{
			int x = 64 + _namePos * 8;
			y = 48;
			GlobalFunctions.DrawChar(Char.JustSpace, x, y, Palette.SeaPal);
			x = 48 + _charPosCol * 8;
			y = 136 + _charPosRow * 8;
			GlobalFunctions.DrawChar(Char.JustSpace, x, y, Palette.SeaPal);
		}
		GlobalFunctions.DrawBox(40, 128, 184, 72);
		GlobalFunctions.DrawString(Words.Say("Press Start To Register"), 40, 120, Palette.WhiteBgPalette);
		y = 136;
		int num = 0;
		while (num < _charSetStrs.Length)
		{
			GlobalFunctions.DrawString(_charSetStrs[num], 48, y, Palette.WhiteBgPalette, DrawingFlags.None);
			num++;
			y += 8;
		}
		y = 48;
		GlobalFunctions.DrawString(_profile.Name, 64, y, Palette.WhiteBgPalette);
		GlobalFunctions.DrawChar(Char.FullHeart, 48, y, Palette.SeaPal);
		Graphics.End();
	}
}
