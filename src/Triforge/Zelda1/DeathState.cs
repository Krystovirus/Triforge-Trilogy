using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct DeathState
{
	public enum Substates
	{
		Start,
		Flash,
		Wait1,
		Turn,
		Fade,
		GrayLink,
		Spark,
		Wait2,
		GameOver,
		MaxSubstate
	}

	public Substates Substate;

	public int Timer;

	public int Step;
}
