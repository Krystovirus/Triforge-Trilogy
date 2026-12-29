using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1.Actors;

internal abstract class BlueWizzrobeBase : WizzrobeBase
{
	internal enum WizzrobeTileCollisionResult
	{
		NoCollision,
		WallCollision,
		OtherCollision
	}

	public static readonly ImmutableArray<AnimationId> WizzrobeAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.RuppeeItem,
		AnimationId.BombItem,
		AnimationId.RuppeeItem,
		AnimationId.BoomerangItem
	});

	private static readonly DebugLog _log = new DebugLog("BlueWizzrobeBase");

	protected byte FlashTimer;

	protected byte TurnTimer;

	private static readonly ImmutableArray<int> _blueWizzrobeTeleportXOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { -32, 32, -32, 32 });

	private static readonly ImmutableArray<int> _blueWizzrobeTeleportYOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { -32, -32, 32, 32 });

	private static readonly ImmutableArray<int> _blueWizzrobeTeleportDirs = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 10, 9, 6, 5 });

	protected BlueWizzrobeBase(Game game, ObjType type, int x, int y)
		: base(game, type, x, y)
	{
		Decoration = 0;
		base.ObjTimer = 0;
	}

	private void TruncatePosition()
	{
		base.X = (base.X + 8) & 0xF0;
		base.Y = (base.Y + 8) & 0xF0;
		base.Y -= 3;
	}

	protected void MoveOrTeleport()
	{
		if (base.ObjTimer != 0)
		{
			if (base.ObjTimer >= 16)
			{
				if ((base.Game.FrameCounter & 1) == 1)
				{
					TurnIfNeeded();
					return;
				}
				TurnTimer++;
				TurnIfNeeded();
				MoveAndCollide();
			}
			else if (base.ObjTimer == 1)
			{
				TryTeleporting();
			}
		}
		else if (FlashTimer == 0)
		{
			byte @byte = Dice.Now.GetByte();
			base.ObjTimer = (byte)(@byte | 0x70u);
			TruncatePosition();
			Turn();
		}
		else
		{
			FlashTimer--;
			MoveAndCollide();
		}
	}

	protected void MoveAndCollide()
	{
		Move();
		switch (CheckWizzrobeTileCollision(base.X, base.Y, Facing))
		{
		case WizzrobeTileCollisionResult.WallCollision:
			if (Facing.IsVertical())
			{
				Facing ^= Direction.VerticalMask;
			}
			if (Facing.IsHorizontal())
			{
				Facing ^= Direction.HorizontalMask;
			}
			Move();
			break;
		case WizzrobeTileCollisionResult.OtherCollision:
			if (FlashTimer == 0)
			{
				FlashTimer = 32;
				TurnTimer ^= 64;
				base.ObjTimer = 0;
				TruncatePosition();
			}
			break;
		}
	}

	private void Move()
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 0, 1, -1, 0, 0, 1, -1, 0, 0, 1, -1 });
		ReadOnlySpan<int> readOnlySpan2 = ((ReadOnlySpan<int>)new int[] { 0, 0, 0, 0, 1, 1, 1, 0, -1, -1, -1 });
		base.X += readOnlySpan[(int)Facing];
		base.Y += readOnlySpan2[(int)Facing];
	}

	protected void TryShooting()
	{
		if (base.Game.World.HasItem(ItemSlot.Clock) || FlashTimer != 0 || base.Game.FrameCounter % 32 != 0)
		{
			return;
		}
		Link link = base.Game.Link;
		Direction direction;
		if ((link.Y & 0xF0) != (base.Y & 0xF0))
		{
			if (link.X != (base.X & 0xF0))
			{
				return;
			}
			direction = GetYDirToTruePlayer(base.Y);
		}
		else
		{
			direction = GetXDirToTruePlayer(base.X);
		}
		if (direction == Facing)
		{
			base.Game.Sound.PlayEffect(SoundEffect.MagicWave);
			Shoot(ObjType.OldMan, base.X, base.Y, Facing);
		}
	}

	protected void TurnIfNeeded()
	{
		if ((TurnTimer & 0x3F) == 0)
		{
			Turn();
		}
	}

	private void Turn()
	{
		Direction direction = (((TurnTimer & 0x40u) != 0) ? GetYDirToTruePlayer(base.Y) : GetXDirToTruePlayer(base.X));
		if (direction != Facing)
		{
			Facing = direction;
			TruncatePosition();
		}
	}

	private void TryTeleporting()
	{
		int index = Dice.Now.Next(4);
		int x = base.X + _blueWizzrobeTeleportXOffsets[index];
		int y = base.Y + _blueWizzrobeTeleportYOffsets[index];
		Direction direction = (Direction)_blueWizzrobeTeleportDirs[index];
		if (CheckWizzrobeTileCollision(x, y, direction) == WizzrobeTileCollisionResult.NoCollision)
		{
			Facing = direction;
			FlashTimer = 32;
			TurnTimer ^= 64;
			base.ObjTimer = 0;
		}
		else
		{
			byte @byte = Dice.Now.GetByte();
			base.ObjTimer = (byte)(@byte | 0x70u);
		}
		TruncatePosition();
	}

	protected WizzrobeTileCollisionResult CheckWizzrobeTileCollision(int x, int y, Direction dir)
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 240, 15, 0, 0, 4, 8, 0, 0, 4, 8, 0 });
		ReadOnlySpan<int> readOnlySpan2 = ((ReadOnlySpan<int>)new int[] { 159, 4, 4, 0, 8, 8, 8, 0, -8, 0, 0 });
		_log.CreateFunctionLog("CheckWizzrobeTileCollision");
		if (dir == Direction.None && !(this is GanonActor))
		{
			throw new Exception($"{base.ObjType} at {base.Game.World.CurObjectSlot} attempted to CheckWizzrobeTileCollision with no direction.");
		}
		x += readOnlySpan[(int)dir];
		y += readOnlySpan2[(int)dir];
		TileCollision tileCollision = base.Game.World.CollidesWithTileStill(x, y);
		if (!tileCollision.Collides)
		{
			return WizzrobeTileCollisionResult.NoCollision;
		}
		if (!World.CollidesWall(tileCollision.TileBehavior))
		{
			return WizzrobeTileCollisionResult.OtherCollision;
		}
		return WizzrobeTileCollisionResult.WallCollision;
	}
}
