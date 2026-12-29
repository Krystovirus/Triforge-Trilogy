using System.Collections.Generic;

namespace Triforge.Zelda1;

internal sealed class RoomFlags
{
	public RoomMap RoomMap { get; set; }

	public int RoomX { get; set; }

	public int RoomY { get; set; }

	public bool ItemState { get; set; }

	public bool ShortcutState { get; set; }

	public bool SecretState { get; set; }

	public bool VisitState { get; set; }

	public Dictionary<Direction, bool> DoorState { get; set; } = new Dictionary<Direction, bool>();


	public int ObjectCount { get; set; }

	public bool GetDoorState(Direction dir)
	{
		bool value;
		return DoorState.TryGetValue(dir, out value) && value;
	}

	public bool SetDoorState(Direction dir)
	{
		return DoorState[dir] = true;
	}
}
