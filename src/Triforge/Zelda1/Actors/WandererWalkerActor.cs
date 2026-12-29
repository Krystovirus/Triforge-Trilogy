using System;

namespace Triforge.Zelda1.Actors;

internal abstract class WandererWalkerActor : WalkerActor
{
	private byte _turnTimer;

	private readonly byte _turnRate;

	protected WandererWalkerActor(Game game, ObjType type, WalkerSpec spec, int turnRate, int x, int y)
		: base(game, type, spec, x, y)
	{
		_turnRate = (byte)turnRate;
	}

	public override void Update()
	{
		Animator.Advance();
		Move();
		TryShooting();
		CheckCollisions();
	}

	protected void Move()
	{
		ObjMove(CurrentSpeed);
		TargetPlayer();
	}

	protected void MoveIfNeeded()
	{
		if (ShoveDirection != 0)
		{
			ObjShove();
		}
		else if (!base.IsStunned)
		{
			ObjMove(CurrentSpeed);
			TargetPlayer();
		}
	}

	private void TargetPlayer()
	{
		if (_turnTimer > 0)
		{
			_turnTimer--;
		}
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
		if (Dice.Now.GetByte() > _turnRate)
		{
			TurnIfTime();
		}
		else
		{
			Point observedPlayerPos = base.Game.World.GetObservedPlayerPos();
			if (Math.Abs(base.X - observedPlayerPos.X) < 9)
			{
				TurnY();
			}
			else if (Math.Abs(base.Y - observedPlayerPos.Y) < 9)
			{
				TurnX();
			}
			else
			{
				TurnIfTime();
			}
		}
		Moving = (byte)Facing;
	}

	private void TurnIfTime()
	{
		WantToShoot = false;
		if (_turnTimer == 0)
		{
			if (Facing.IsVertical())
			{
				TurnX();
			}
			else
			{
				TurnY();
			}
		}
	}

	private void TurnX()
	{
		Facing = GetXDirToPlayer(base.X);
		_turnTimer = Dice.Now.GetByte();
		WantToShoot = true;
	}

	private void TurnY()
	{
		Facing = GetYDirToPlayer(base.Y);
		_turnTimer = Dice.Now.GetByte();
		WantToShoot = true;
	}
}
