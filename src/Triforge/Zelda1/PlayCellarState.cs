using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct PlayCellarState
{
	public enum Substates
	{
		Start,
		FadeOut,
		LoadRoom,
		FadeIn,
		Walk,
		MaxSubstate
	}

	public Substates Substate;

	public SpritePriority PlayerPriority;

	public int TargetY;

	public int FadeTimer;

	public int FadeStep;
}
