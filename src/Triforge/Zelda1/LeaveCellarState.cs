using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct LeaveCellarState
{
	public enum Substates
	{
		Start,
		FadeOut,
		LoadRoom,
		FadeIn,
		Walk,
		Wait,
		LoadOverworldRoom,
		MaxSubstate
	}

	public Substates Substate;

	public int FadeTimer;

	public int FadeStep;

	public int Timer;
}
