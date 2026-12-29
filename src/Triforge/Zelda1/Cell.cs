using System.Runtime.CompilerServices;

namespace Triforge.Zelda1;

internal record Cell(byte Row, byte Col)
{
	public const int MobPatchCellCount = 16;

	public static Cell[] MakeMobPatchCell()
	{
		return new Cell[16];
	}

	[CompilerGenerated]
	protected Cell(Cell original)
	{
		Row = original.Row;
		Col = original.Col;
	}
}
