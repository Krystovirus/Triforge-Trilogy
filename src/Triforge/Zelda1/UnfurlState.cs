using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct UnfurlState
{
	public enum Substates
	{
		Start,
		Unfurl
	}

	public const int StateTime = 11;

	public Substates Substate;

	public int Timer;

	public int StepTimer;

	public int Left;

	public int Right;

	public bool RestartOW;
}
