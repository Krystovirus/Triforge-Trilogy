using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class HeadstoneObj : BlockObjBase
{
	protected override byte BlockTile => 188;

	protected override BlockObjType BlockMob => BlockObjType.MobHeadstone;

	protected override BlockObjType FloorMob1 => BlockObjType.MobGround;

	protected override BlockObjType FloorMob2 => BlockObjType.MobStairs;

	protected override int TimerLimit => 1;

	protected override bool AllowHorizontal => false;

	public HeadstoneObj(Game game, int x, int y)
		: base(game, ObjType.Headstone, x, y)
	{
	}
}
