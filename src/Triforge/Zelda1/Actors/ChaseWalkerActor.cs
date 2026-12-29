using System;

namespace Triforge.Zelda1.Actors;

internal abstract class ChaseWalkerActor : WalkerActor
{
	protected ChaseWalkerActor(Game game, ObjType type, WalkerSpec spec, int x, int y)
		: base(game, type, spec, x, y)
	{
	}

	public override void Update()
	{
		Animator.Advance();
		UpdateNoAnimation();
	}

	protected void UpdateNoAnimation()
	{
		ObjMove(CurrentSpeed);
		TargetPlayer();
		TryShooting();
	}

	protected void TargetPlayer()
	{
		if (ShoveDirection != 0)
		{
			return;
		}
		if (CurrentSpeed == 0 || ((uint)TileOffset & 0xFu) != 0)
		{
			Moving = (byte)Facing;
			return;
		}
		TileOffset &= 15;
		Point observedPlayerPos = base.Game.World.GetObservedPlayerPos();
		int num = Math.Abs(base.X - observedPlayerPos.X);
		int num2 = Math.Abs(base.Y - observedPlayerPos.Y);
		int num3;
		Direction facing;
		if (num2 >= num)
		{
			num3 = num2;
			facing = ((base.Y > observedPlayerPos.Y) ? Direction.Up : Direction.Down);
		}
		else
		{
			num3 = num;
			facing = ((base.X <= observedPlayerPos.X) ? Direction.Right : Direction.Left);
		}
		if (num3 < 81)
		{
			WantToShoot = true;
			Facing = facing;
		}
		else
		{
			WantToShoot = false;
		}
		Moving = (byte)Facing;
	}
}
