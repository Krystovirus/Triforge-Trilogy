using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct PlayState
{
	public enum Substates
	{
		Active
	}

	public Substates Substate;

	public int Timer;

	public bool AnimatingRoomColors;

	public bool AllowWalkOnWater;

	public bool UncoveredRecorderSecret;

	public RoomType RoomType;

	public short LiftItemTimer;

	public ItemId LiftItemId;

	public int PersonWallY;
}
