using System.Collections.Generic;

namespace Triforge.Zelda1;

internal static class InputButtonsExtensions
{
	public static Direction GetDirection(this HashSet<GameButton> buttons)
	{
		Direction direction = Direction.None;
		if (buttons.Contains(GameButton.Up))
		{
			direction |= Direction.Up;
		}
		if (buttons.Contains(GameButton.Down))
		{
			direction |= Direction.Down;
		}
		if (buttons.Contains(GameButton.Left))
		{
			direction |= Direction.Left;
		}
		if (buttons.Contains(GameButton.Right))
		{
			direction |= Direction.Right;
		}
		return direction;
	}

	public static void Mask(this HashSet<GameButton> buttons, GameButton value)
	{
		bool num = buttons.Contains(value);
		buttons.Clear();
		if (num)
		{
			buttons.Add(value);
		}
	}
}
