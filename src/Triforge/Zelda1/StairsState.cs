using System.Diagnostics;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct StairsState
{
	public enum Substates
	{
		Start,
		Walk,
		WalkCave,
		MaxSubstate
	}

	public Substates Substate;

	public Direction ScrollDir;

	public int TargetX;

	public int TargetY;

	public int PlayerSpeed;

	public int PlayerFraction;

	public TileBehavior TileBehavior;

	public SpritePriority PlayerPriority;

	public bool HasReachedTarget(Link link)
	{
		return link.Position.HasReachedPoint(TargetX, TargetY, ScrollDir);
	}
}
