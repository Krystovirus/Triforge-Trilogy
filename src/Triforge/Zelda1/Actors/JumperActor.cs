using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal abstract class JumperActor : Actor
{
	public static readonly ImmutableArray<int> JumperStartDirs = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 1, 2, 5, 10 });

	private static readonly ImmutableArray<int> _targetYOffset = ImmutableCollectionsMarshal.AsImmutableArray(new int[11]
	{
		0, 0, 0, 0, 0, 32, 32, 0, 0, -32,
		-32
	});

	private int _curSpeed;

	private int _accelStep;

	private int _state;

	private int _targetY;

	private int _reversesPending;

	private readonly SpriteAnimator _animator;

	private readonly JumperSpec _spec;

	protected JumperActor(Game game, ObjType type, JumperSpec spec, int x, int y)
		: base(game, type, x, y)
	{
		_spec = spec;
		_animator = new SpriteAnimator(TileSheet.Npcs, spec.AnimationMap[0])
		{
			Time = 0,
			DurationFrames = spec.AnimationTimer
		};
		Facing = (Direction)JumperStartDirs.GetRandom();
		base.ObjTimer = (byte)((uint)Facing * 4u);
		if (this is BoulderActor)
		{
			BouldersActor.Count++;
			Decoration = 0;
		}
	}

	public override bool Delete()
	{
		if (base.Delete())
		{
			if (this is BoulderActor)
			{
				BouldersActor.Count--;
			}
			return true;
		}
		return false;
	}

	public override void Update()
	{
		if (ShoveDirection == Direction.None && !base.IsStunned)
		{
			if (_state == 0)
			{
				UpdateStill();
			}
			else
			{
				UpdateJump();
			}
		}
		if (this is BoulderActor)
		{
			_animator.Advance();
			CheckPlayerCollision();
			if (base.Y >= 240)
			{
				Delete();
			}
		}
		else
		{
			if (_state == 0 && base.ObjTimer >= 33)
			{
				_animator.Advance();
			}
			CheckCollisions();
		}
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(_spec.Palette);
		if (_state == 1 && _spec.JumpFrame >= 0)
		{
			_animator.DrawFrame(TileSheet.Npcs, base.X, base.Y, palette, _spec.JumpFrame);
		}
		else
		{
			_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette);
		}
	}

	private void UpdateStill()
	{
		if (base.ObjTimer == 0)
		{
			_state = 1;
			Facing = TurnTowardsPlayer8(base.X, base.Y, Facing);
			if ((Facing & Direction.HorizontalMask) == 0)
			{
				Facing |= GetXDirToPlayer(base.X);
			}
			SetupJump();
		}
	}

	private void UpdateJump()
	{
		Direction direction = CheckWorldMarginH(base.X, Facing, false);
		if (!(this is BoulderActor))
		{
			direction = CheckWorldMarginV(base.Y, direction, false);
		}
		if (direction == Direction.None)
		{
			Facing = Facing.GetOppositeDir8();
			_reversesPending++;
			SetupJump();
			return;
		}
		ConstrainFacing();
		_reversesPending = 0;
		byte acceleration = _spec.AccelMap[(int)Facing];
		UpdateY(2, acceleration);
		if ((Facing & Direction.Left) != 0)
		{
			base.X--;
		}
		else if ((Facing & Direction.Right) != 0)
		{
			base.X++;
		}
		if (_curSpeed >= 0 && Math.Abs(base.Y - _targetY) < 3)
		{
			_state = 0;
			base.ObjTimer = (byte)((!(this is BoulderActor)) ? ((byte)GetRandomStillTime()) : 0);
		}
	}

	private void UpdateY(int maxSpeed, int acceleration)
	{
		base.Y += _curSpeed;
		_accelStep += acceleration;
		int num = _accelStep >> 8;
		_accelStep &= 255;
		_curSpeed += num;
		if (_curSpeed >= maxSpeed && _accelStep >= 128)
		{
			_curSpeed = maxSpeed;
			_accelStep = 0;
		}
	}

	private void SetupJump()
	{
		if (_reversesPending >= 2)
		{
			Facing ^= Direction.HorizontalMask;
			_reversesPending = 0;
		}
		ConstrainFacing();
		_targetY = base.Y + _targetYOffset[(int)Facing];
		_curSpeed = _spec.Speed;
		_accelStep = 0;
	}

	private int GetRandomStillTime()
	{
		byte @byte = Dice.Now.GetByte();
		byte b = (byte)(@byte + 16);
		if (b < 32)
		{
			b -= 64;
		}
		if (base.ObjType != ObjType.BlueTektite)
		{
			b = (byte)(b & 0x7Fu);
			if (@byte >= 160)
			{
				b = (byte)(b & 0xFu);
			}
		}
		return b;
	}

	private void ConstrainFacing()
	{
		if (this is BoulderActor)
		{
			Facing &= Direction.HorizontalMask;
			Facing |= Direction.Down;
		}
	}
}
