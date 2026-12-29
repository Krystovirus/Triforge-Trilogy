using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct LoadLevelState
{
	public enum Substates
	{
		Load,
		Wait
	}

	public const int StateTime = 18;

	public Substates Substate;

	public int Timer;

	public int Level;

	public bool RestartOW;
}
