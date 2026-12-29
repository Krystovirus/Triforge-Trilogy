using System.Collections.Generic;
using Triforge.Classic;

namespace Triforge.Host.Classic;

internal sealed class ClassicRewind
{
	private readonly IClassicGame _game;

	private const int Every = 60;

	private const int Most = 31;

	private const int Step = 6;

	private const int Shown = 2;

	private readonly List<(long Frame, byte[] State)> _moments = new List<(long, byte[])>();

	private readonly List<ClassicButtons> _buttons = new List<ClassicButtons>();

	private long _frame;

	private int _shown;

	public bool Wanted { get; set; }

	public bool Going { get; private set; }

	public ClassicRewind(IClassicGame game)
	{
		_game = game;
	}

	public void Forget()
	{
		_moments.Clear();
		_buttons.Clear();
	}

	public void BeforeFrame(ClassicButtons buttons)
	{
		if (!Wanted || !_game.Playing)
		{
			if (_moments.Count != 0)
			{
				Forget();
			}
			return;
		}
		if (_moments.Count != 0)
		{
			long frame = _frame;
			List<(long Frame, byte[] State)> moments = _moments;
			if (frame - moments[moments.Count - 1].Frame < 60)
			{
				goto IL_00d2;
			}
		}
		byte[] array = _game.TakeState();
		if (array == null)
		{
			Forget();
			return;
		}
		if (_moments.Count >= 31)
		{
			_buttons.RemoveRange(0, (int)(_moments[1].Frame - _moments[0].Frame));
			_moments.RemoveAt(0);
		}
		_moments.Add((_frame, array));
		goto IL_00d2;
		IL_00d2:
		_buttons.Add(buttons);
		_frame++;
	}

	public bool Back()
	{
		if (_moments.Count == 0)
		{
			return false;
		}
		if (Going && ++_shown < 2)
		{
			return true;
		}
		_shown = 0;
		long num = _frame - 6;
		if (num < _moments[0].Frame)
		{
			num = _moments[0].Frame;
		}
		if (num == _frame)
		{
			return Going;
		}
		bool going = (_game.Again = true);
		Going = going;
		while (true)
		{
			List<(long Frame, byte[] State)> moments = _moments;
			if (moments[moments.Count - 1].Frame <= num)
			{
				break;
			}
			_moments.RemoveAt(_moments.Count - 1);
		}
		List<(long Frame, byte[] State)> moments2 = _moments;
		var (num2, state) = moments2[moments2.Count - 1];
		if (!_game.GiveState(state, true))
		{
			Forget();
			return false;
		}
		for (long num3 = num2; num3 < num; num3++)
		{
			_game.Frame(_buttons[(int)(num3 - _moments[0].Frame)]);
		}
		_buttons.RemoveRange((int)(num - _moments[0].Frame), _buttons.Count - (int)(num - _moments[0].Frame));
		_frame = num;
		return true;
	}

	public void End()
	{
		if (Going)
		{
			bool going = (_game.Again = false);
			Going = going;
			_shown = 0;
		}
	}
}
