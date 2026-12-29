namespace Triforge.Zelda1;

internal struct RoomAttrs
{
	public byte UniqueRoomId;

	public byte PalettesAndMonsterCount;

	public byte MonsterListId;

	public byte A;

	public byte B;

	public byte C;

	public byte D;

	public readonly int GetUniqueRoomId()
	{
		return UniqueRoomId & 0x7F;
	}

	public readonly Palette GetOuterPalette()
	{
		return (Palette)(PalettesAndMonsterCount & 3);
	}

	public readonly Palette GetInnerPalette()
	{
		return (Palette)((PalettesAndMonsterCount >> 2) & 3);
	}

	public readonly int GetMonsterCount()
	{
		return (PalettesAndMonsterCount >> 4) & 0xF;
	}

	public static implicit operator OWRoomAttrs(RoomAttrs b)
	{
		return new OWRoomAttrs(b);
	}

	public static implicit operator UWRoomAttrs(RoomAttrs b)
	{
		return new UWRoomAttrs(b);
	}
}
