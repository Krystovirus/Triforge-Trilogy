namespace Triforge.Zelda1.Actors;

internal abstract class DelayedWanderer : WandererWalkerActor
{
	protected DelayedWanderer(Game game, ObjType type, WalkerSpec spec, int turnRate, int x, int y)
		: base(game, type, spec, turnRate, x, y)
	{
		InitCommonFacing();
		InitCommonStateTimer();
		SetFacingAnimation();
		if ((type == ObjType.RedFastOctorock || type == ObjType.BlueFastOctorock) ? true : false)
		{
			CurrentSpeed = 48;
		}
	}
}
