using System;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class FireActor : Actor
{
	private readonly SpriteAnimator _animator;

	private FireState _state;

	public FireState State
	{
		get
		{
			return _state;
		}
		set
		{
			_state = value;
			if (State == FireState.Standing)
			{
				base.Game.World.BeginFadeIn();
			}
		}
	}

	public FireActor(Game game, int x, int y, Direction facing)
		: base(game, ObjType.Fire, x, y)
	{
		State = FireState.Moving;
		Facing = facing;
		_animator = new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Fire)
		{
			Time = 0,
			DurationFrames = 8
		};
		Decoration = 0;
	}

	private Point GetMiddle()
	{
		return new Point(base.X + 8, base.Y + 8);
	}

	public override void Update()
	{
		if (State == FireState.Moving)
		{
			sbyte tileOffset = TileOffset;
			TileOffset = 0;
			MoveDirection(32, Facing);
			TileOffset += tileOffset;
			if (Math.Abs(TileOffset) == 16)
			{
				base.ObjTimer = 63;
				State = FireState.Standing;
				base.Game.World.BeginFadeIn();
			}
		}
		else if (base.ObjTimer == 0)
		{
			Delete();
			return;
		}
		_animator.Advance();
		CheckCollisionWithPlayer();
	}

	private void CheckCollisionWithPlayer()
	{
		Link link = base.Game.Link;
		if (link.InvincibilityTimer == 0)
		{
			Point middle = GetMiddle();
			Point middle2 = link.GetMiddle();
			Point box = new Point(14, 14);
			if (Actor.DoObjectsCollide(middle, middle2, box, out var distance))
			{
				CollisionContext context = new CollisionContext(ObjectSlot.NoneFound, DamageType.Fire, 0, distance);
				Shove(context);
				link.BeHarmed(this, 128);
			}
		}
	}

	public override void Draw()
	{
		Graphics.Burning = true;
		_animator.Draw(TileSheet.PlayerAndItems, base.X, base.Y, Palette.Red);
		Graphics.Burning = false;
	}
}
