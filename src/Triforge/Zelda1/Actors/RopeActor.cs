using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class RopeActor : Actor
{
	private static readonly ImmutableArray<AnimationId> _ropeAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_LittleShield_Up,
		AnimationId.LinkWalk_BigShield_Right,
		AnimationId.LinkWalk_LittleShield_Up,
		AnimationId.LinkWalk_LittleShield_Up
	});

	private const int RopeNormalSpeed = 32;

	private const int RopeFastSpeed = 96;

	private int _speed;

	private readonly SpriteAnimator _animator;

	public RopeActor(Game game, int x, int y)
		: base(game, ObjType.Rope, x, y)
	{
		_animator = new SpriteAnimator
		{
			Time = 0,
			DurationFrames = 20
		};
		InitCommonFacing();
		SetFacingAnimation();
		PlayerProfile profile = base.Game.World.Profile;
		HP = (byte)((profile.Quest == 0) ? 16u : 64u);
	}

	public override void Update()
	{
		Direction facing = Facing;
		base.MovingDirection = Facing;
		if (!base.IsStunned)
		{
			ObjMove(_speed);
			if ((TileOffset & 0xF) == 0)
			{
				TileOffset &= 15;
			}
			if (_speed != 96 && base.ObjTimer == 0)
			{
				base.ObjTimer = (byte)Dice.Now.Next(64);
				TurnToUnblockedDir();
			}
		}
		if (Facing != facing)
		{
			_speed = 32;
		}
		TargetPlayer();
		_animator.Advance();
		CheckCollisions();
		SetFacingAnimation();
	}

	private void TargetPlayer()
	{
		if (_speed == 32 && TileOffset == 0)
		{
			Link link = base.Game.Link;
			if (Math.Abs(link.X - base.X) < 8)
			{
				Facing = ((link.Y < base.Y) ? Direction.Up : Direction.Down);
				_speed = 96;
			}
			else if (Math.Abs(link.Y - base.Y) < 8)
			{
				Facing = ((link.X >= base.X) ? Direction.Right : Direction.Left);
				_speed = 96;
			}
		}
	}

	public override void Draw()
	{
		Palette palette = ((base.Game.World.Profile.Quest == 0) ? CalcPalette(Palette.Red) : ((Palette)(4 + (base.Game.FrameCounter & 3))));
		_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette);
	}

	private void SetFacingAnimation()
	{
		int ordinal = Facing.GetOrdinal();
		_animator.Animation = Graphics.GetAnimation(TileSheet.Npcs, _ropeAnimMap[ordinal]);
	}
}
