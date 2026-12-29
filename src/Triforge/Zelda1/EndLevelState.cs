using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct EndLevelState
{
	public enum Substates
	{
		Start,
		Wait1,
		Flash,
		FillHearts,
		Wait2,
		Furl,
		Wait3,
		MaxSubstate
	}

	public const int Wait1Time = 48;

	public const int FlashTime = 48;

	public const int Wait2Time = 128;

	public const int Wait3Time = 128;

	public Substates Substate;

	public int Timer;

	public int StepTimer;

	public int Left;

	public int Right;
}
