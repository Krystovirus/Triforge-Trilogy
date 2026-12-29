using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class ZolActor : WandererWalkerActor
{
	private static readonly ImmutableArray<byte> _zolWaitTimes = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 24, 40, 56, 72 });

	private static readonly ImmutableArray<AnimationId> _zolAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight
	});

	private static readonly WalkerSpec _zolSpec = new WalkerSpec(_zolAnimMap, 16, Palette.SeaPal, 24);

	private int _state;

	public ZolActor(Game game, int x, int y)
		: base(game, ObjType.Zol, _zolSpec, 32, x, y)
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
		case 2:
			UpdateSplit();
			break;
		}
		Animator.Advance();
	}

	private void UpdateWander()
	{
		if (base.ObjTimer < 5)
		{
			Move();
			if (base.ObjTimer == 0 && TileOffset == 0)
			{
				int index = Dice.Now.Next(4);
				base.ObjTimer = _zolWaitTimes[index];
			}
		}
		CheckCollisions();
		if (Decoration == 0 && InvincibilityTimer != 0)
		{
			Link link = base.Game.Link;
			uint num = 0u;
			if ((long)(base.Y & 0xF) == 13)
			{
				num |= 3u;
			}
			if ((base.X & 0xF) == 0)
			{
				num |= 0xCu;
			}
			_state = ((((ulong)num & (ulong)link.Facing) != 0L) ? 1 : 2);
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
		ReadOnlySpan<Direction> readOnlySpan = ((ReadOnlySpan<Direction>)new Direction[] { (Direction)1, (Direction)2 });
		ReadOnlySpan<Direction> readOnlySpan2 = ((ReadOnlySpan<Direction>)new Direction[] { (Direction)4, (Direction)8 });
		Delete();
		base.Game.World.RoomObjCount++;
		ReadOnlySpan<Direction> readOnlySpan3 = (Facing.IsHorizontal() ? readOnlySpan2 : readOnlySpan);
		for (int i = 0; i < 2; i++)
		{
			ObjectSlot objectSlot = base.Game.World.FindEmptyMonsterSlot();
			if (objectSlot >= ObjectSlot.Monster1)
			{
				GelActor gelActor = new GelActor(base.Game, ObjType.ChildGel, base.X, base.Y, readOnlySpan3[i], Fraction);
				base.Game.World.SetObject(objectSlot, gelActor);
				gelActor.ObjTimer = 0;
				continue;
			}
			break;
		}
	}
}
