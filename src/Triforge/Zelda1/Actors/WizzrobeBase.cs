namespace Triforge.Zelda1.Actors;

internal abstract class WizzrobeBase : Actor
{
	protected WizzrobeBase(Game game, ObjType type, int x, int y)
		: base(game, type, x, y)
	{
	}

	protected void CheckWizzrobeCollisions()
	{
		InvincibilityMask = 246;
		if (InvincibilityTimer == 0)
		{
			CheckWave(ObjectSlot.PlayerSwordShot);
			CheckBombAndFire(ObjectSlot.Bomb);
			CheckBombAndFire(ObjectSlot.Bomb2);
			CheckBombAndFire(ObjectSlot.Fire);
			CheckBombAndFire(ObjectSlot.Fire2);
			CheckSword(ObjectSlot.PlayerSword, false);
		}
		CheckPlayerCollision();
	}
}
