using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct PlayCaveState
{
	public enum Substates
	{
		Start,
		Wait,
		LoadRoom,
		Walk,
		MaxSubstate
	}

	public Substates Substate;

	public int Timer;

	public int TargetY;
}
