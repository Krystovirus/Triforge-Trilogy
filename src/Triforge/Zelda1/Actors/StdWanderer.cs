namespace Triforge.Zelda1.Actors;

internal abstract class StdWanderer : WandererWalkerActor
{
	protected StdWanderer(Game game, ObjType type, WalkerSpec spec, int turnRate, int x, int y)
		: base(game, type, spec, turnRate, x, y)
	{
	}
}
