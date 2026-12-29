using System.Collections.Generic;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal sealed class EliminateMenu : Menu
{
	private readonly Game _game;

	private readonly List<PlayerProfile> _profiles;

	private readonly int _page;

	private int _selectedIndex = -1;

	public EliminateMenu(Game game, List<PlayerProfile> profiles, int page)
	{
		_game = game;
		_profiles = profiles;
		_page = page;
		SelectNext();
	}

	private void SelectNext()
	{
		do
		{
			_selectedIndex++;
			if (_selectedIndex >= 4)
			{
				_selectedIndex = 0;
			}
		}
		while (_selectedIndex < 3 && !_profiles.GetProfile(_page, _selectedIndex).IsActive());
	}

	private void DeleteCurrentProfile()
	{
		SaveFolder.Erase(_profiles.GetIndex(_page, _selectedIndex));
		_game.Sound.PlayEffect(SoundEffect.PlayerHit);
		_selectedIndex = -1;
		SelectNext();
	}

	public override void Update()
	{
		if (_game.Input.IsAnyButtonPressing(GameButton.Select, GameButton.Down))
		{
			SelectNext();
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
				if (selectedIndex == 3)
				{
					_game.World.GotoFileMenu(_profiles, _page);
				}
			}
			else
			{
				DeleteCurrentProfile();
			}
		}
	}

	public override void Draw()
	{
		Graphics.Begin();
		Graphics.Clear(4278190080u);
		GlobalFunctions.DrawString($"{234}{234}{234}{Words.Say("Elimination  Mode")}{234}{234}{234}", 32, 24, Palette.WhiteBgPalette);
		GlobalFunctions.DrawString(Words.Say("Elimination End"), 80, 120, Palette.WhiteBgPalette);
		int num = 48;
		for (int i = 0; i < 3; i++)
		{
			PlayerProfile profile = _profiles.GetProfile(_page, i);
			if (profile != null && profile.IsActive())
			{
				GlobalFunctions.DrawString(profile.Name, 112, num, Palette.WhiteBgPalette);
				Menu.DrawFileIcon(profile, 80, num, profile.Quest);
			}
			num += 24;
		}
		num = ((_selectedIndex >= 3) ? (120 + (_selectedIndex - 3) * 16) : (48 + _selectedIndex * 24 + 4));
		GlobalFunctions.DrawChar(Char.FullHeart, 68, num, Palette.SeaPal);
		Graphics.End();
	}
}
