using System;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class BoomerangProjectile : Actor, IProjectile, IBlockableProjectile
{
	public const int YellowsDistance = 49;

	public const int RedsDistance = 255;

	private static readonly DebugLog _log = new DebugLog("BoomerangProjectile");

	private readonly int _startX;

	private readonly int _startY;

	private int _distanceTarget;

	private readonly Actor? _owner;

	private float _x;

	private float _y;

	private readonly float _leaveSpeed;

	private BoomerangState _state;

	private int _animTimer;

	private readonly SpriteAnimator _animator;

	public BoomerangProjectile(Game game, int x, int y, Direction moving, int distance, float speed, Actor? owner)
		: base(game, ObjType.Boomerang, x, y)
	{
		_startX = x;
		_startY = y;
		_distanceTarget = distance;
		_owner = owner;
		_x = x;
		_y = y;
		_leaveSpeed = speed;
		_state = BoomerangState.Unknown1;
		_animTimer = 3;
		Facing = moving;
		Decoration = 0;
		_animator = new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Boomerang)
		{
			Time = 0
		};
		_animator.DurationFrames = _animator.Animation.Length * 2;
		if (!IsPlayerWeapon())
		{
			base.Game.World.ActiveShots++;
		}
	}

	public override bool Delete()
	{
		if (base.Delete())
		{
			if (!IsPlayerWeapon())
			{
				base.Game.World.ActiveShots--;
			}
			return true;
		}
		return false;
	}

	public bool IsPlayerWeapon()
	{
		return base.Game.World.CurObjSlot > 11;
	}

	public bool IsInShotStartState()
	{
		return _state == BoomerangState.Unknown1;
	}

	public void SetState(BoomerangState state)
	{
		_state = state;
	}

	public override void Update()
	{
		switch (_state)
		{
		case BoomerangState.Unknown1:
			UpdateLeaveFast();
			break;
		case BoomerangState.Unknown2:
			UpdateSpark();
			break;
		case BoomerangState.Unknown3:
			UpdateLeaveSlow();
			break;
		case BoomerangState.Unknown4:
		case BoomerangState.Unknown5:
			UpdateReturn();
			break;
		}
	}

	private void UpdateLeaveFast()
	{
		Actor.MoveSimple8(ref _x, ref _y, Facing, _leaveSpeed);
		base.X = (int)_x;
		base.Y = (int)_y;
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			_state = BoomerangState.Unknown2;
			_animTimer = 3;
			CheckCollision();
		}
		else if (Math.Abs(_startX - base.X) < _distanceTarget && Math.Abs(_startY - base.Y) < _distanceTarget)
		{
			AdvanceAnimAndCheckCollision();
		}
		else
		{
			_distanceTarget = 16;
			_state = BoomerangState.Unknown3;
			_animTimer = 3;
			_animator.Time = 0;
			CheckCollision();
		}
	}

	private void UpdateLeaveSlow()
	{
		bool flag = true;
		if ((Facing & Direction.Left) == 0 || _x >= 2f)
		{
			if (base.MovingDirection.HasFlag(Direction.Left))
			{
				Facing = Direction.Left;
			}
			else if (base.MovingDirection.HasFlag(Direction.Right))
			{
				Facing = Direction.Right;
			}
			Actor.MoveSimple8(ref _x, ref _y, Facing, 1f);
			base.X = (int)_x;
			base.Y = (int)_y;
			_distanceTarget--;
			if (_distanceTarget != 0)
			{
				flag = false;
			}
		}
		if (flag)
		{
			_distanceTarget = 32;
			_state = BoomerangState.Unknown4;
			_animator.Time = 0;
		}
		AdvanceAnimAndCheckCollision();
	}

	private void UpdateReturn()
	{
		if (_owner == null || _owner.Decoration != 0)
		{
			Delete();
			return;
		}
		if (!(_owner is IThrower thrower))
		{
			Delete();
			return;
		}
		int num = _owner.Y - (int)Math.Floor(_y);
		int num2 = _owner.X - (int)Math.Floor(_x);
		if (Math.Abs(num2) < 9 && Math.Abs(num) < 9)
		{
			thrower.Catch();
			Delete();
			return;
		}
		float angle = (float)Math.Atan2(num, num2);
		float distance = 2f;
		if (_state == BoomerangState.Unknown4)
		{
			distance = 1f;
			_distanceTarget--;
			if (_distanceTarget == 0)
			{
				_state = BoomerangState.Unknown5;
				_animator.Time = 0;
			}
		}
		Maffs.PolarToCart(angle, distance, out var x, out var y);
		_x += x;
		_y += y;
		base.X = (int)_x;
		base.Y = (int)_y;
		AdvanceAnimAndCheckCollision();
	}

	private void UpdateSpark()
	{
		_animTimer--;
		if (_animTimer == 0)
		{
			_state = BoomerangState.Unknown5;
			_animTimer = 3;
			_animator.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, AnimationId.Boomerang);
			_animator.Time = 0;
		}
		else
		{
			_animator.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, AnimationId.Spark);
			_animator.Time = 0;
		}
	}

	private void AdvanceAnimAndCheckCollision()
	{
		_animTimer--;
		if (_animTimer == 0)
		{
			_animTimer = 11;
			if (_owner != null && _owner.IsPlayer)
			{
				base.Game.Sound.PlayEffect(SoundEffect.Boomerang);
			}
		}
		_animator.Advance();
		CheckCollision();
	}

	private void CheckCollision()
	{
		if (!IsPlayerWeapon() && CheckPlayerCollision().ShotCollides)
		{
			_state = BoomerangState.Unknown2;
			_animTimer = 3;
		}
	}

	public override void Draw()
	{
		int num = base.Game.World.GetItem(ItemSlot.Boomerang);
		if (num == 0)
		{
			num = 1;
		}
		Palette palette = ((_state == BoomerangState.Unknown2) ? Palette.Red : ((Palette)(4 + num - 1)));
		int num2 = (16 - _animator.Animation?.Width).GetValueOrDefault() / 2;
		_animator.Draw(TileSheet.PlayerAndItems, _x + (float)num2, _y, palette);
	}
}
