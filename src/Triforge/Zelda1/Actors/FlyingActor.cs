using System;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal abstract class FlyingActor : Actor
{
	protected SpriteAnimator Animator;

	protected FlyingActorState State;

	protected int SprintsLeft;

	protected int CurSpeed;

	protected int AccelStep;

	protected Direction DeferredDir;

	protected int MoveCounter;

	protected readonly FlyerSpec Spec;

	protected FlyingActor(Game game, ObjType type, FlyerSpec spec, int x, int y)
		: base(game, type, x, y)
	{
		Spec = spec;
		Animator = new SpriteAnimator(spec.Sheet, spec.AnimationMap[0])
		{
			Time = 0
		};
		Animator.DurationFrames = Animator.Animation.Length;
	}

	protected void UpdateStateAndMove()
	{
		Direction facing = Facing;
		switch (State)
		{
		case FlyingActorState.Hastening:
			UpdateHastening();
			break;
		case FlyingActorState.FullSpeed:
			UpdateFullSpeed();
			break;
		case FlyingActorState.Chase:
			UpdateChase();
			break;
		case FlyingActorState.Turn:
			UpdateTurn();
			break;
		case FlyingActorState.Slowing:
			UpdateSlowing();
			break;
		case FlyingActorState.Still:
			UpdateStill();
			break;
		default:
			throw new ArgumentOutOfRangeException("State", State, $"Invalid state for {base.ObjType}.");
		}
		Move();
		if (Facing != facing)
		{
			SetFacingAnimation();
		}
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(Spec.Palette);
		int frame = GetFrame();
		Animator.DrawFrame(Spec.Sheet, base.X, base.Y, palette, frame);
	}

	protected virtual int GetFrame()
	{
		return MoveCounter & 1;
	}

	private void Move()
	{
		AccelStep += CurSpeed & 0xE0;
		if (AccelStep < 256)
		{
			return;
		}
		AccelStep &= 255;
		MoveCounter++;
		if ((Facing & Direction.Right) != 0)
		{
			base.X++;
		}
		if ((Facing & Direction.Left) != 0)
		{
			base.X--;
		}
		if ((Facing & Direction.Down) != 0)
		{
			base.Y++;
		}
		if ((Facing & Direction.Up) != 0)
		{
			base.Y--;
		}
		if (CheckWorldMargin(Facing) != 0)
		{
			return;
		}
		if (this is MoldormActor)
		{
			ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
			if ((curObjectSlot == ObjectSlot.Monster5 || curObjectSlot == ObjectSlot.Monster10) ? true : false)
			{
				DeferredDir = Facing.GetOppositeDir8();
			}
		}
		else
		{
			Facing = Facing.GetOppositeDir8();
		}
	}

	protected void GoToState(FlyingActorState state, int sprints)
	{
		State = state;
		SprintsLeft = sprints;
	}

	private void SetFacingAnimation()
	{
		int index = (int)(Facing - 1);
		if ((Facing & Direction.Down) != 0)
		{
			index = (((Facing & Direction.Right) == 0) ? 1 : 0);
		}
		else if ((Facing & Direction.Up) != 0)
		{
			index = (((Facing & Direction.Right) != 0) ? 2 : 3);
		}
		Animator.Animation = Graphics.GetAnimation(Spec.Sheet, Spec.AnimationMap[index]);
	}

	private void UpdateStill()
	{
		if (base.ObjTimer == 0)
		{
			State = FlyingActorState.Hastening;
		}
	}

	private void UpdateHastening()
	{
		CurSpeed++;
		if ((CurSpeed & 0xE0) >= Spec.Speed)
		{
			CurSpeed = Spec.Speed;
			State = FlyingActorState.FullSpeed;
		}
	}

	private void UpdateSlowing()
	{
		CurSpeed--;
		if ((CurSpeed & 0xE0) <= 0)
		{
			CurSpeed = 0;
			State = FlyingActorState.Still;
			base.ObjTimer = (byte)(Dice.Now.Next(64) + 64);
		}
	}

	private void UpdateFullSpeed()
	{
		UpdateFullSpeedImpl();
	}

	protected virtual void UpdateFullSpeedImpl()
	{
		byte @byte = Dice.Now.GetByte();
		FlyingActorState state = ((@byte >= 176) ? FlyingActorState.Chase : ((@byte < 32) ? FlyingActorState.Slowing : FlyingActorState.Turn));
		State = state;
		SprintsLeft = 6;
	}

	private void UpdateTurn()
	{
		UpdateTurnImpl();
	}

	protected virtual void UpdateTurnImpl()
	{
		if (base.ObjTimer == 0)
		{
			SprintsLeft--;
			if (SprintsLeft == 0)
			{
				State = FlyingActorState.FullSpeed;
				return;
			}
			base.ObjTimer = 16;
			Facing = Actor.TurnRandomly8(Facing);
		}
	}

	private void UpdateChase()
	{
		UpdateChaseImpl();
	}

	protected virtual void UpdateChaseImpl()
	{
		if (base.ObjTimer == 0)
		{
			SprintsLeft--;
			if (SprintsLeft == 0)
			{
				State = FlyingActorState.FullSpeed;
				return;
			}
			base.ObjTimer = 16;
			Facing = TurnTowardsPlayer8(base.X, base.Y, Facing);
		}
	}
}
