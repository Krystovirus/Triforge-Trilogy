using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class VireActor : WandererWalkerActor
{
	private static readonly ImmutableArray<AnimationId> _vireAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.MKeyItem,
		AnimationId.MKeyItem,
		AnimationId.MKeyItem,
		AnimationId.KeyItem
	});

	private static readonly WalkerSpec _vireSpec = new WalkerSpec(_vireAnimMap, 20, Palette.Blue, 32);

	private int _state;

	public VireActor(Game game, int x, int y)
		: base(game, ObjType.Vire, _vireSpec, 128, x, y)
	{
		InitCommonFacing();
		SetFacingAnimation();
	}

	public override void Update()
	{
		switch (_state)
		{
		case 0:
			UpdateWander();
			break;
		case 1:
			UpdateShove();
			break;
		default:
			UpdateSplit();
			break;
		}
		if (_state < 2)
		{
			Animator.Advance();
		}
	}

	private void UpdateWander()
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 0, -3, -2, -1, -1, 0, -1, 0, 0, 1, 0, 1, 1, 2, 3, 0 });
		MoveIfNeeded();
		if (!base.IsStunned && Facing.IsHorizontal())
		{
			sbyte index = Math.Abs(TileOffset);
			base.Y += readOnlySpan[index];
		}
		CheckCollisions();
		if (Decoration == 0 && InvincibilityTimer != 0)
		{
			_state = 1;
		}
	}

	private void UpdateShove()
	{
		if (!TryBigShove())
		{
			_state = 2;
		}
	}

	private void UpdateSplit()
	{
		Delete();
		base.Game.World.RoomObjCount++;
		for (int i = 0; i < 2; i++)
		{
			if (!base.Game.World.TryFindEmptyMonsterSlot(out var slot))
			{
				break;
			}
			KeeseActor keeseActor = KeeseActor.Make(base.Game, ActorColor.Red, base.X, base.Y);
			base.Game.World.SetObject(slot, keeseActor);
			keeseActor.Facing = Facing;
			keeseActor.ObjTimer = 0;
		}
	}
}
