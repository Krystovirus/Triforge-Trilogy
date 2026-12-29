namespace Triforge.Zelda1;

internal readonly record struct OWRoomAttrs(RoomAttrs Attrs)
{
	public byte GetExitPosition()
	{
		return Attrs.A;
	}

	public int GetCaveId()
	{
		return Attrs.B & 0x3F;
	}

	public int GetShortcutStairsIndex()
	{
		return Attrs.C & 3;
	}

	public bool HasZora()
	{
		return (Attrs.C & 4) != 0;
	}

	public bool MonstersEnter()
	{
		return (Attrs.C & 8) != 0;
	}

	public bool HasAmbientSound()
	{
		return (Attrs.C & 0x10) != 0;
	}

	public bool IsInQuest(int quest)
	{
		int num = Attrs.B >> 6;
		if (num != 0)
		{
			return num == quest + 1;
		}
		return true;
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
