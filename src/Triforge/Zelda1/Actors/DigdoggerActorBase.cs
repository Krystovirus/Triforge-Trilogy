namespace Triforge.Zelda1.Actors;

internal abstract class DigdoggerActorBase : Actor
{
	protected short CurSpeedFix = 63;

	protected short SpeedAccum;

	protected short TargetSpeedFix = 128;

	protected short AccelDir;

	protected bool IsChild;

	protected DigdoggerActorBase(Game game, ObjType type, int x, int y)
		: base(game, type, x, y)
	{
		Facing = Dice.Now.GetDirection8();
		IsChild = this is DigdoggerChildActor;
		base.Game.Sound.PlayEffect(SoundEffect.BossRoar3, true, 4);
	}

	protected void UpdateMove()
	{
		if (base.ObjTimer == 0)
		{
			base.ObjTimer = 16;
			int num = Dice.Now.Next(2);
			Facing = ((num == 0) ? Actor.TurnRandomly8(Facing) : TurnTowardsPlayer8(base.X, base.Y, Facing));
		}
		Accelerate();
		Move();
	}

	private void Move()
	{
		SpeedAccum &= 255;
		SpeedAccum += (short)(CurSpeedFix & 0xFFE0);
		int speed = SpeedAccum >> 8;
		MoveSimple8(Facing, speed);
	}

	private void Accelerate()
	{
		if (AccelDir == 0)
		{
			IncreaseSpeed();
		}
		else
		{
			DecreaseSpeed();
		}
	}

	private void IncreaseSpeed()
	{
		CurSpeedFix++;
		if (CurSpeedFix == TargetSpeedFix)
		{
			AccelDir++;
			TargetSpeedFix = 64;
			if (IsChild)
			{
				TargetSpeedFix += 256;
			}
		}
	}

	private void DecreaseSpeed()
	{
		CurSpeedFix--;
		if (CurSpeedFix == TargetSpeedFix)
		{
			AccelDir--;
			TargetSpeedFix = 128;
			if (IsChild)
			{
				TargetSpeedFix += 256;
			}
		}
	}
}
