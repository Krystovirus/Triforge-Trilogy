using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal sealed class ProfileSelectMenu : Menu
{
	private const int MaxProfiles = 3;

	private const int RegisterIndex = 3;

	private const int EliminateIndex = 4;

	private const int FinalIndex = 5;

	private static readonly Rectangle _mainBox = new Rectangle(24, 64, 208, 144);

	private static readonly ImmutableArray<ImmutableArray<byte>> _palettes = ImmutableCollectionsMarshal.AsImmutableArray(new ImmutableArray<byte>[8]
	{
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 15, 48, 0, 18 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 15, 22, 39, 54 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 15, 12, 28, 44 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 15, 18, 28, 44 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 41, 39, 7 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 41, 39, 7 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 41, 39, 7 }),
		ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 21, 39, 48 })
	});

	private int _selectedIndex;

	private readonly List<PlayerProfile> _profiles;

	private readonly Game _game;

	private int _page;

	private int _pageCount;

	private string _pageString = "";

	private bool HasRoom => _profiles.Count < 3;

	public ProfileSelectMenu(Game game, List<PlayerProfile> profiles, int page = 0)
	{
		_game = game;
		_profiles = profiles;
		for (int i = 0; i < _palettes.Length; i++)
		{
			Graphics.SetPaletteIndexed((Palette)i, _palettes[i]);
		}
		Graphics.SetColor(Palette.WhiteBgPalette, 0, 4278190080u);
		Graphics.UpdatePalettes();
		SetPage(page);
	}

	private static string GetCentered(string s)
	{
		int count = (int)((float)_mainBox.Width / 8f / 2f - (float)s.Length / 2f);
		return new string(' ', count) + s;
	}

	private void SetPage(int direction)
	{
		int num = _page + direction;
		_pageCount = Math.Max(0, _profiles.Count - 1) / 3 + 1;
		_page = (int)((uint)num % _pageCount);
		_pageString = GetCentered($"- {Words.Say("page")} {_page + 1} -");
		if (!_profiles.GetProfile(_page, _selectedIndex).IsActive())
		{
			_selectedIndex = 0;
			SelectFirst();
		}
	}

	private void StartWorld(PlayerProfile profile)
	{
		_game.World.Start(profile);
	}

	public override void Update()
	{
		if (_game.Input.IsAnyButtonPressing(GameButton.Select, GameButton.Down))
		{
			SelectNext(1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		else if (_game.Input.IsButtonPressing(GameButton.Up))
		{
			SelectNext(-1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		if (_game.Input.IsButtonPressing(GameButton.Left))
		{
			SetPage(-1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		else if (_game.Input.IsButtonPressing(GameButton.Right))
		{
			SetPage(1);
			_game.Sound.PlayEffect(SoundEffect.Cursor);
		}
		else
		{
			if (!_game.Input.IsAnyButtonPressing(GameButton.Start, GameButton.A))
			{
				return;
			}
			int selectedIndex = _selectedIndex;
			if (selectedIndex >= 3)
			{
				switch (selectedIndex)
				{
				case 3:
					_game.World.GotoRegisterMenu(_profiles);
					break;
				case 4:
					_game.World.GotoEliminateMenu(_profiles, _page);
					break;
				}
			}
			else
			{
				StartWorld(_profiles.GetProfile(_page, _selectedIndex));
			}
		}
	}

	public override void Draw()
	{
		Graphics.Begin();
		Graphics.Clear(4278190080u);
		GlobalFunctions.DrawBox(_mainBox);
		GlobalFunctions.DrawString(Words.Say("- s e l e c t -"), 64, 40, Palette.WhiteBgPalette);
		if (_pageCount > 1)
		{
			GlobalFunctions.DrawString(_pageString, _mainBox.X, _mainBox.Bottom + 4, Palette.WhiteBgPalette);
		}
		GlobalFunctions.DrawString(Words.Say(" name "), 80, 64, Palette.WhiteBgPalette);
		GlobalFunctions.DrawString(Words.Say(" life "), 152, 64, Palette.WhiteBgPalette);
		if (HasRoom)
		{
			GlobalFunctions.DrawString(Words.Say("register your name"), 48, 168, Palette.WhiteBgPalette);
		}
		GlobalFunctions.DrawString(Words.Say("elimination mode"), 48, 184, Palette.WhiteBgPalette);
		int num = 88;
		for (int i = 0; i < 3; i++)
		{
			PlayerProfile profile = _profiles.GetProfile(_page, i);
			if (profile != null && profile.IsActive())
			{
				GlobalFunctions.DrawString($"{profile.Deaths,3}", 72, num + 8, Palette.WhiteBgPalette);
				GlobalFunctions.DrawString(profile.Name, 72, num, Palette.WhiteBgPalette);
				int item = profile.GetItem(ItemSlot.HeartContainers);
				GlobalFunctions.DrawHearts(PlayerProfile.GetMaxHeartsValue(item), item, 144, num + 8);
				Menu.DrawFileIcon(profile, 48, num, profile.Quest);
			}
			GlobalFunctions.DrawChar(Char.Minus, 136, num, Palette.WhiteBgPalette);
			num += 24;
		}
		num = ((_selectedIndex >= 3) ? (168 + (_selectedIndex - 3) * 16) : (88 + _selectedIndex * 24 + 5));
		GlobalFunctions.DrawChar(Char.FullHeart, 40, num, Palette.SeaPal);
		Graphics.End();
	}

	private void SelectNext(int direction)
	{
		do
		{
			_selectedIndex += direction;
			if (_selectedIndex >= 5)
			{
				_selectedIndex = 0;
			}
			if (_selectedIndex < 0)
			{
				_selectedIndex = 4;
			}
		}
		while ((_selectedIndex < 3 && !_profiles.GetProfile(_page, _selectedIndex).IsActive()) || (_selectedIndex == 3 && !HasRoom));
	}

	private void SelectFirst()
	{
		for (int i = 0; i < 3; i++)
		{
			if (_profiles.GetProfile(_page, i).IsActive())
			{
				_selectedIndex = i;
				return;
			}
		}
		_selectedIndex = 3;
	}
}
