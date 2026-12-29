using System;
using System.Runtime.CompilerServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1;

internal abstract class Projectile : Actor, IProjectile, IBlockableProjectile
{
	private static readonly DebugLog _log = new DebugLog("Projectile");

	public ProjectileState State;

	private Direction _bounceDir;

	public bool IsPlayerWeapon => base.Game.World.CurObjectSlot > ObjectSlot.Buffer;

	protected Projectile(Game game, ObjType type, int x, int y)
		: base(game, type, x, y)
	{
		if (!IsPlayerWeapon)
		{
			base.Game.World.ActiveShots++;
		}
	}

	public override bool Delete()
	{
		if (base.Delete())
		{
			if (!IsPlayerWeapon)
			{
				base.Game.World.ActiveShots--;
			}
			return true;
		}
		return false;
	}

	public virtual bool IsInShotStartState()
	{
		return State == ProjectileState.Flying;
	}

	protected void Move(int speed)
	{
		MoveDirection(speed, Facing);
		if ((TileOffset & 7) == 0)
		{
			TileOffset = 0;
		}
	}

	protected void CheckPlayer()
	{
		if (!IsPlayerWeapon)
		{
			PlayerCollision playerCollision = CheckPlayerCollision();
			if (playerCollision.Collides)
			{
				Delete();
			}
			else if (playerCollision.ShotCollides)
			{
				TileOffset = 0;
				State = ProjectileState.Bounce;
				_bounceDir = base.Game.Link.Facing;
			}
		}
	}

	protected void UpdateBounce()
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 2, -2, -1, 1 });
		ReadOnlySpan<int> readOnlySpan2 = ((ReadOnlySpan<int>)new int[] { -1, -1, 2, -2 });
		int ordinal = _bounceDir.GetOrdinal();
		base.X += readOnlySpan[ordinal];
		base.Y += readOnlySpan2[ordinal];
		TileOffset += 2;
		if (TileOffset >= 32)
		{
			Delete();
		}
	}
}
