using System.Collections.Immutable;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal abstract class WalkerActor : Actor
{
	protected const int StandardSpeed = 32;

	protected const int FastSpeed = 64;

	protected SpriteAnimator Animator;

	protected int CurrentSpeed;

	protected int ShootTimer;

	protected bool WantToShoot;

	protected WalkerSpec Spec { get; private set; }

	protected ImmutableArray<AnimationId>? AnimationMap => Spec.AnimationMap;

	protected int AnimationTime => Spec.AnimationTime;

	protected int Speed => Spec.Speed;

	protected bool HasProjectile => Spec.ShotType != ObjType.None;

	protected WalkerActor(Game game, ObjType type, WalkerSpec spec, int x, int y)
		: base(game, type, x, y)
	{
		Spec = spec;
		Animator = new SpriteAnimator
		{
			Time = 0,
			DurationFrames = AnimationTime
		};
		Facing = Direction.Left;
		CurrentSpeed = Speed;
		SetFacingAnimation();
	}

	public override void Draw()
	{
		SetFacingAnimation();
		int num = (16 - Animator.Animation.Width) / 2;
		Palette palette = CalcPalette(Spec.Palette);
		Animator.Draw(TileSheet.Npcs, base.X + num, base.Y, palette);
	}

	protected void SetSpec(WalkerSpec spec)
	{
		Spec = spec;
		CurrentSpeed = spec.Speed;
		Animator.DurationFrames = AnimationTime;
		SetFacingAnimation();
	}

	protected void SetFacingAnimation()
	{
		int ordinal = Facing.GetOrdinal();
		Animator.Animation = ((AnimationMap != null) ? Graphics.GetAnimation(TileSheet.Npcs, AnimationMap.Value[ordinal]) : null);
	}

	protected void TryShooting()
	{
		if (!HasProjectile)
		{
			return;
		}
		if (base.ObjType.IsBlueWalker() || ShootTimer != 0 || Dice.Now.Next(255) >= 248)
		{
			if (InvincibilityTimer > 0)
			{
				ShootTimer = 0;
			}
			else if (ShootTimer > 0)
			{
				ShootTimer--;
			}
			else if (WantToShoot)
			{
				ShootTimer = 48;
			}
		}
		if (ShootTimer == 0)
		{
			CurrentSpeed = Speed;
		}
		else if (ShootTimer != 16 || base.IsStunned)
		{
			CurrentSpeed = 0;
		}
		else if (Shoot(Spec.ShotType) != ObjectSlot.NoneFound)
		{
			base.ObjTimer = 128;
			CurrentSpeed = 0;
			WantToShoot = false;
		}
		else
		{
			CurrentSpeed = Speed;
		}
	}

	protected ObjectSlot Shoot(ObjType shotType)
	{
		if (!WantToShoot)
		{
			return ObjectSlot.NoneFound;
		}
		return Shoot(shotType, base.X, base.Y, Facing);
	}

	public bool TryBigShove()
	{
		if (TileOffset == 0 && (bool)base.Game.World.CollidesWithTileMoving(base.X, base.Y, Facing, false))
		{
			return false;
		}
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			return false;
		}
		MoveDirection(255, Facing);
		if ((TileOffset & 0xF) == 0)
		{
			TileOffset &= 15;
		}
		return true;
	}
}
