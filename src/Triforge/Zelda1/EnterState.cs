using System.Diagnostics;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct EnterState
{
	public enum Substates
	{
		Start,
		Wait,
		FadeIn,
		Walk,
		WalkCave,
		MaxSubstate
	}

	public const int StateTime = 2;

	public Substates Substate;

	public int Timer;

	public Direction ScrollDir;

	public int TargetX;

	public int TargetY;

	public int PlayerSpeed;

	public int PlayerFraction;

	public SpritePriority PlayerPriority;

	public bool GotoPlay;

	public bool HasReachedTarget(Link link)
	{
		return link.Position.HasReachedPoint(TargetX, TargetY, ScrollDir);
	}
}
