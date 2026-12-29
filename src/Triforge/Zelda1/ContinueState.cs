using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct ContinueState
{
	public enum Substates
	{
		Start,
		Idle,
		Chosen,
		MaxSubstate
	}

	public enum Indexes
	{
		Continue,
		Save,
		Retry
	}

	public Substates Substate;

	public int Timer;

	public Indexes SelectedIndex;
}
