using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class RockObj : BlockObjBase
{
	protected override byte BlockTile => 200;

	protected override BlockObjType BlockMob => BlockObjType.MobRock;

	protected override BlockObjType FloorMob1 => BlockObjType.MobGround;

	protected override BlockObjType FloorMob2 => BlockObjType.MobGround;

	protected override int TimerLimit => 1;

	protected override bool AllowHorizontal => false;

	public RockObj(Game game, int x, int y)
		: base(game, ObjType.Rock, x, y)
	{
	}
}
