namespace Triforge.Zelda1;

internal readonly record struct UWRoomAttrs(RoomAttrs Attrs)
{
	public DoorType GetDoor(int dirOrd)
	{
		return dirOrd switch
		{
			0 => (DoorType)(Attrs.B & 7), 
			1 => (DoorType)((Attrs.B >> 3) & 7), 
			2 => (DoorType)(Attrs.A & 7), 
			3 => (DoorType)((Attrs.A >> 3) & 7), 
			_ => DoorType.None, 
		};
	}

	public int GetLeftCellarExitRoomId()
	{
		return Attrs.A;
	}

	public int GetRightCellarExitRoomId()
	{
		return Attrs.B;
	}

	public ItemId GetItemId()
	{
		int num = Attrs.C & 0x1F;
		if (num != 3)
		{
			return (ItemId)num;
		}
		return ItemId.MAX;
	}

	public int GetItemPositionIndex()
	{
		return (Attrs.C >> 5) & 3;
	}

	public World.Secret GetSecret()
	{
		return (World.Secret)(Attrs.D & 7);
	}

	public bool HasBlock()
	{
		return (Attrs.D & 8) != 0;
	}

	public bool IsDark()
	{
		return (Attrs.D & 0x10) != 0;
	}

	public int GetAmbientSound()
	{
		return (Attrs.D >> 5) & 3;
	}

	public int GetUniqueRoomId()
	{
		return Attrs.GetUniqueRoomId();
	}

	public Palette GetOuterPalette()
	{
		return Attrs.GetOuterPalette();
	}

	public Palette GetInnerPalette()
	{
		return Attrs.GetInnerPalette();
	}

	public int GetMonsterCount()
	{
		return Attrs.GetMonsterCount();
	}
}
