using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class RedLeeverActor : Actor
{
	private static readonly ImmutableArray<AnimationId> _leeverAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight
	});

	private static readonly ImmutableArray<AnimationId> _leeverHalfAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up
	});

	private static readonly WalkerSpec _redLeeverHiddenSpec = new WalkerSpec(null, 32, Palette.Red);

	private static readonly WalkerSpec _redLeeverMoundSpec = new WalkerSpec(DigWanderer.MoundAnimMap, 16, Palette.Red);

	private static readonly WalkerSpec _redLeeverHalfSpec = new WalkerSpec(_leeverHalfAnimMap, 16, Palette.Red);

	private static readonly WalkerSpec _redLeeverFullSpec = new WalkerSpec(_leeverAnimMap, 10, Palette.Red, 32);

	private static readonly ImmutableArray<WalkerSpec> _redLeeverSpecs = ImmutableCollectionsMarshal.AsImmutableArray(new WalkerSpec[6] { _redLeeverHiddenSpec, _redLeeverMoundSpec, _redLeeverHalfSpec, _redLeeverFullSpec, _redLeeverHalfSpec, _redLeeverMoundSpec });

	private static readonly ImmutableArray<int> _redLeeverStateTimes = ImmutableCollectionsMarshal.AsImmutableArray(new int[6] { 0, 16, 8, 255, 8, 16 });

	private static int _count;

	private readonly SpriteAnimator _animator;

	private int _state;

	private WalkerSpec _spec;

	public RedLeeverActor(Game game, int x, int y)
		: base(game, ObjType.RedLeever, x, y)
	{
		Decoration = 0;
		Facing = Direction.Right;
		_animator = new SpriteAnimator
		{
			Time = 0,
			DurationFrames = _spec.AnimationTime
		};
		InitCommonStateTimer();
		SetFacingAnimation();
		base.Game.World.SetStunTimer(ObjectSlot.Arrow, 5);
	}

	public override void Update()
	{
		bool flag = false;
		if (_state == 0)
		{
			if (_count >= 2 || base.Game.World.GetStunTimer(ObjectSlot.Arrow) != 0 || !TargetPlayer())
			{
				return;
			}
			base.Game.World.SetStunTimer(ObjectSlot.Arrow, 2);
			flag = true;
		}
		else if (_state == 3)
		{
			if (ShoveDirection != 0)
			{
				ObjShove();
			}
			else if (!base.IsStunned)
			{
				if ((bool)base.Game.World.CollidesWithTileMoving(base.X, base.Y, Facing, false) || CheckWorldMargin(Facing) == Direction.None)
				{
					flag = true;
				}
				else
				{
					MoveDirection(_spec.Speed, Facing);
					if ((TileOffset & 0xF) == 0)
					{
						TileOffset &= 15;
					}
					base.ObjTimer = byte.MaxValue;
				}
			}
		}
		if (flag || (_state != 3 && base.ObjTimer == 0))
		{
			_state = (_state + 1) % _redLeeverStateTimes.Length;
			base.ObjTimer = (byte)_redLeeverStateTimes[_state];
			SetSpec(_redLeeverSpecs[_state]);
			_count += _state switch
			{
				0 => -1, 
				1 => 1, 
				_ => 0, 
			};
		}
		_animator.Advance();
		if (_state == 3)
		{
			CheckCollisions();
			if (Decoration != 0 && this != null)
			{
				_count--;
			}
		}
	}

	public override void Draw()
	{
		if (_state != 0)
		{
			Palette palette = CalcPalette(Palette.Red);
			_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette);
		}
	}

	private void SetSpec(WalkerSpec spec)
	{
		_spec = spec;
		_animator.SetDuration(spec.AnimationTime);
		SetFacingAnimation();
	}

	private void SetFacingAnimation()
	{
		int ordinal = Facing.GetOrdinal();
		_animator.Animation = ((_spec.AnimationMap != null) ? Graphics.GetAnimation(TileSheet.Npcs, _spec.AnimationMap.Value[ordinal]) : null);
	}

	private bool TargetPlayer()
	{
		Link link = base.Game.Link;
		int num = link.X;
		int num2 = link.Y;
		Facing = link.Facing;
		if (Dice.Now.GetByte() >= 192)
		{
			Facing = Facing.GetOppositeDirection();
		}
		if (Facing.IsVertical())
		{
			num2 += ((Facing == Direction.Down) ? 40 : (-40));
			num2 = (num2 & 0xF0) + 13;
			num2 &= 0xFF;
		}
		else
		{
			num += ((Facing == Direction.Right) ? 40 : (-40));
			num &= 0xF8;
			if (Math.Abs(link.X - num) >= 48)
			{
				return false;
			}
		}
		if (num2 < 93)
		{
			return false;
		}
		if ((bool)base.Game.World.CollidesWithTileStill(num, num2))
		{
			return false;
		}
		Facing = Facing.GetOppositeDirection();
		base.X = num;
		base.Y = num2;
		return true;
	}

	public static void ClearRoomData()
	{
		_count = 0;
	}
}
