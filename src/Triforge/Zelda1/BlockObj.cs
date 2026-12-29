using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class BlockObj : BlockObjBase
{
	protected override byte BlockTile => 176;

	protected override BlockObjType BlockMob => BlockObjType.MobBlock;

	protected override BlockObjType FloorMob1 => BlockObjType.MobTile;

	protected override BlockObjType FloorMob2 => BlockObjType.MobTile;

	protected override int TimerLimit => 17;

	protected override bool AllowHorizontal => true;

	public BlockObj(Game game, int x, int y)
		: base(game, ObjType.Block, x, y)
	{
	}
}
