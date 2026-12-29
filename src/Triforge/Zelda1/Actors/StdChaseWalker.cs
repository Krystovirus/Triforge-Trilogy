namespace Triforge.Zelda1.Actors;

internal abstract class StdChaseWalker : ChaseWalkerActor
{
	protected StdChaseWalker(Game game, ObjType type, WalkerSpec spec, int x, int y)
		: base(game, type, spec, x, y)
	{
		InitCommonFacing();
		SetFacingAnimation();
	}
}
