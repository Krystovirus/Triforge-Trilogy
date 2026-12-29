using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Substate}")]
internal struct ScrollState
{
	public enum Substates
	{
		Start,
		AnimatingColors,
		FadeOut,
		LoadRoom,
		Scroll,
		MaxSubstate
	}

	public const int StateTime = 32;

	public Substates Substate;

	public int Timer;

	public Direction ScrollDir;

	public int NextRoomId;

	public int CurRoomId;

	public int OffsetX;

	public int OffsetY;

	public int SpeedX;

	public int SpeedY;

	public int OldTileMapIndex;

	public int OldRoomId;

	public int OldMapToNewMapDistX;

	public int OldMapToNewMapDistY;
}
