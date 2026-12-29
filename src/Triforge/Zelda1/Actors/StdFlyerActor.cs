namespace Triforge.Zelda1.Actors;

internal abstract class StdFlyerActor : FlyingActor
{
	protected StdFlyerActor(Game game, ObjType type, FlyerSpec spec, int x, int y, Direction facing)
		: base(game, type, spec, x, y)
	{
		Facing = facing;
	}
}
