using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct LevelDirectory
{
	public FixedString LevelInfoBlock;

	public FixedString RoomCols;

	public FixedString ColTables;

	public FixedString TileAttrs;

	public FixedString TilesImage;

	public FixedString PlayerImage;

	public FixedString PlayerSheet;

	public FixedString NpcImage;

	public FixedString NpcSheet;

	public FixedString BossImage;

	public FixedString BossSheet;

	public FixedString RoomAttrs;

	public FixedString LevelInfoEx;

	public FixedString ObjLists;

	public FixedString Extra1;

	public FixedString Extra2;

	public FixedString Extra3;

	public FixedString Extra4;
}
