using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Zelda1;

internal sealed class Input
{
	private static readonly GameButton[] s_all = (from b in Enum.GetValues<GameButton>()
		where b != GameButton.None
		select b).ToArray();

	private GameButton _now;

	private GameButton _before;

	public void Set(int buttons)
	{
		_now = (GameButton)buttons;
	}

	public void Update()
	{
		_before = _now;
	}

	public HashSet<GameButton> GetButtons()
	{
		HashSet<GameButton> hashSet = new HashSet<GameButton>();
		GameButton[] array = s_all;
		foreach (GameButton gameButton in array)
		{
			if (IsButtonDown(gameButton))
			{
				hashSet.Add(gameButton);
			}
		}
		return hashSet;
	}

	public bool IsButtonDown(GameButton button)
	{
		return (_now & button) != 0;
	}

	public bool AreBothButtonsDown(GameButton a, GameButton b)
	{
		if (IsButtonDown(a))
		{
			return IsButtonDown(b);
		}
		return false;
	}

	public bool IsButtonPressing(GameButton button)
	{
		return (_now & ~_before & button) != 0;
	}

	public bool IsAnyButtonPressing(GameButton a, GameButton b)
	{
		return IsButtonPressing(a | b);
	}

	public Direction GetDirectionPressing()
	{
		if (IsButtonPressing(GameButton.Up))
		{
			return Direction.Up;
		}
		if (IsButtonPressing(GameButton.Down))
		{
			return Direction.Down;
		}
		if (IsButtonPressing(GameButton.Left))
		{
			return Direction.Left;
		}
		if (IsButtonPressing(GameButton.Right))
		{
			return Direction.Right;
		}
		return Direction.None;
	}
}
