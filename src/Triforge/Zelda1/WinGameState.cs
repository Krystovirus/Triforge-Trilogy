using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct WinGameState
{
	public enum Substates
	{
		Start,
		Text1,
		Stand,
		Hold1,
		Colors,
		Hold2,
		Text2,
		Hold3,
		NoObjects,
		Credits,
		MaxSubstate
	}

	public enum NpcVisualState
	{
		None,
		Stand,
		Lift
	}

	public const int TextBox2Top = 168;

	public Substates Substate;

	public int Timer;

	public int StepTimer;

	public int Left;

	public int Right;

	public NpcVisualState NpcVisual;
}
