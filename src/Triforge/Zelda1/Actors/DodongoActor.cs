using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class DodongoActor : WandererWalkerActor
{
	private delegate void StateFunc();

	private static readonly ImmutableArray<AnimationId> _dodongoWalkAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_LittleShield_Left,
		AnimationId.LinkWalk_LittleShield_Down,
		AnimationId.LinkWalk_LittleShield_Up,
		AnimationId.LinkWalk_BigShield_Right
	});

	private static readonly ImmutableArray<AnimationId> _dodongoBloatAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_BigShield_Down,
		AnimationId.LinkWalk_BigShield_Up,
		AnimationId.LinkThrust_Right
	});

	private static readonly WalkerSpec _dodongoWalkSpec = new WalkerSpec(_dodongoWalkAnimMap, 20, Palette.Red, 32);

	private static readonly ImmutableArray<byte> _palette = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 23, 39, 48 });

	private static readonly ImmutableArray<int> _negBounds = ImmutableCollectionsMarshal.AsImmutableArray(new int[10] { -16, 0, -8, 0, -8, -4, -4, -16, 0, 0 });

	private static readonly ImmutableArray<int> _posBounds = ImmutableCollectionsMarshal.AsImmutableArray(new int[10] { 0, 16, 8, 0, 8, 4, 4, 0, 0, 16 });

	private int _state;

	private int _bloatedSubstate;

	private int _bloatedTimer;

	private int _bombHits;

	private readonly ImmutableArray<StateFunc> _stateFuncs;

	private readonly ImmutableArray<StateFunc> _bloatedSubstateFuncs;

	public override bool IsReoccuring => false;

	private DodongoActor(Game game, ObjType type, int x, int y)
		: base(game, type, _dodongoWalkSpec, 32, x, y)
	{
		_stateFuncs = ImmutableCollectionsMarshal.AsImmutableArray(new StateFunc[3] { UpdateMoveState, UpdateBloatedState, UpdateStunnedState });
		_bloatedSubstateFuncs = ImmutableCollectionsMarshal.AsImmutableArray(new StateFunc[5] { UpdateBloatedWait, UpdateBloatedWait, UpdateBloatedWait, UpdateBloatedDie, UpdateBloatedEnd });
		base.Game.Sound.PlayEffect(SoundEffect.BossRoar2, true, 4);
		int num = Dice.Now.Next(2);
		Facing = ((num != 1) ? Direction.Right : Direction.Left);
		Animator.DurationFrames = 16;
		Animator.Time = 0;
		SetWalkAnimation();
		Graphics.SetPaletteIndexed(Palette.SeaPal, _palette);
		Graphics.UpdatePalettes();
	}

	public static DodongoActor Make(Game game, int count, int x, int y)
	{
		return count switch
		{
			1 => new DodongoActor(game, ObjType.OneDodongo, x, y), 
			3 => new DodongoActor(game, ObjType.ThreeDodongos, x, y), 
			_ => throw new ArgumentOutOfRangeException("count", count, "Invalid count for DodongoActor."), 
		};
	}

	public override void Update()
	{
		UpdateState();
		CheckPlayerHit();
		CheckBombHit();
		Animate();
	}

	public override void Draw()
	{
		bool flag = _state == 1;
		if (flag)
		{
			int bloatedSubstate = _bloatedSubstate;
			bool flag2 = (uint)(bloatedSubstate - 2) <= 1u;
			flag = flag2;
		}
		if (!flag || ((uint)base.Game.FrameCounter & 2u) != 0)
		{
			Animator.Draw(TileSheet.Boss, base.X, base.Y, Palette.SeaPal);
		}
	}

	private void SetWalkAnimation()
	{
		int ordinal = Facing.GetOrdinal();
		Animator.Animation = Graphics.GetAnimation(TileSheet.Boss, _dodongoWalkAnimMap[ordinal]);
	}

	private void SetBloatAnimation()
	{
		int ordinal = Facing.GetOrdinal();
		Animator.Animation = Graphics.GetAnimation(TileSheet.Boss, _dodongoBloatAnimMap[ordinal]);
	}

	private void UpdateState()
	{
		_stateFuncs[_state]();
	}

	private void CheckPlayerHit()
	{
		CheckPlayerHitStdSize();
		if (InvincibilityTimer == 0)
		{
			if (Facing.IsVertical())
			{
				return;
			}
			base.X += 16;
			CheckPlayerHitStdSize();
			base.X -= 16;
			if (InvincibilityTimer == 0)
			{
				return;
			}
		}
		UpdateBloatedDie();
		base.Game.World.SetBombItemDrop();
	}

	private void CheckPlayerHitStdSize()
	{
		InvincibilityMask = byte.MaxValue;
		CheckCollisions();
		if (_state == 2)
		{
			InvincibilityMask = 254;
			CheckSword(ObjectSlot.PlayerSword);
		}
	}

	private void CheckBombHit()
	{
		if (_state != 0)
		{
			return;
		}
		BombActor @object = base.Game.World.GetObject<BombActor>(ObjectSlot.Bomb);
		if (@object != null && !@object.IsDeleted)
		{
			BombState bombState = @object.BombState;
			int num = @object.X + 8;
			int num2 = @object.Y + 8;
			int num3 = base.X + 8;
			int num4 = base.Y + 8;
			if (Facing.IsHorizontal())
			{
				num3 += 8;
			}
			int xDist = num3 - num;
			int yDist = num4 - num2;
			if (bombState == BombState.Ticking)
			{
				CheckTickingBombHit(@object, xDist, yDist);
			}
			else if (Overlaps(xDist, yDist, 0))
			{
				_state = 2;
			}
		}
	}

	private void CheckTickingBombHit(BombActor bomb, int xDist, int yDist)
	{
		if (!Overlaps(xDist, yDist, 1))
		{
			return;
		}
		int num = (int)Facing >> 1;
		int num2 = xDist;
		for (int i = 0; i < 2; i++)
		{
			if (num2 < _negBounds[num] || num2 >= _posBounds[num])
			{
				return;
			}
			num += 5;
			num2 = yDist;
		}
		_state++;
		_bloatedSubstate = 0;
		bomb.Delete();
	}

	private static bool Overlaps(int xDist, int yDist, int boundsIndex)
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 12, 17 });
		ReadOnlySpan<int> readOnlySpan2 = ((ReadOnlySpan<int>)new int[] { -12, -16 });
		ReadOnlySpan<int> readOnlySpan3 = new int[2] { xDist, yDist };
		for (int num = 1; num >= 0; num--)
		{
			if (readOnlySpan3[num] >= readOnlySpan[boundsIndex] || readOnlySpan3[num] < readOnlySpan2[boundsIndex])
			{
				return false;
			}
		}
		return true;
	}

	private void Animate()
	{
		Animator.SetDuration((_state == 0) ? 16 : 64);
		if (_state == 0 || _state == 2 || _bloatedSubstate == 0)
		{
			SetWalkAnimation();
		}
		else
		{
			SetBloatAnimation();
		}
		Animator.Advance();
	}

	private void UpdateMoveState()
	{
		Direction facing = Facing;
		int num = 0;
		if (Facing != Direction.Left)
		{
			base.X += 16;
			num = 16;
		}
		Move();
		base.X -= num;
		if (base.X < 32)
		{
			Facing = Direction.Right;
		}
		if (Facing != facing)
		{
			SetWalkAnimation();
		}
	}

	private void UpdateBloatedState()
	{
		_bloatedSubstateFuncs[_bloatedSubstate]();
	}

	private void UpdateStunnedState()
	{
		switch (StunTimer)
		{
		case 0:
			StunTimer = 32;
			break;
		case 1:
			_state = 0;
			_bloatedSubstate = 0;
			break;
		}
	}

	private void UpdateBloatedWait()
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 32, 64, 64 });
		switch (_bloatedTimer)
		{
		case 0:
			_bloatedTimer = readOnlySpan[_bloatedSubstate];
			if (_bloatedSubstate == 0)
			{
				base.Game.World.GetObject<BombActor>(ObjectSlot.Bomb)?.Delete();
				_bombHits++;
			}
			break;
		case 1:
			_bloatedSubstate++;
			if (_bloatedSubstate >= 2 && _bombHits < 2)
			{
				_bloatedSubstate = 4;
			}
			break;
		}
		_bloatedTimer--;
	}

	private void UpdateBloatedDie()
	{
		base.Game.Sound.PlayEffect(SoundEffect.MonsterDie);
		base.Game.Sound.PlayEffect(SoundEffect.BossHit);
		base.Game.Sound.StopEffect(StopEffect.AmbientInstance);
		Decoration = 16;
		_state = 0;
		_bloatedSubstate = 0;
	}

	private void UpdateBloatedEnd()
	{
		_state = 0;
		_bloatedSubstate = 0;
	}
}
