using System;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal abstract class BlockObjBase : Actor, IBlocksPlayer
{
	private static readonly DebugLog _log = new DebugLog("BlockObjBase");

	private int _timer;

	private int _targetPos;

	private int _origX;

	private int _origY;

	private Action? _curUpdate;

	protected abstract byte BlockTile { get; }

	protected abstract BlockObjType BlockMob { get; }

	protected abstract BlockObjType FloorMob1 { get; }

	protected abstract BlockObjType FloorMob2 { get; }

	protected abstract int TimerLimit { get; }

	protected abstract bool AllowHorizontal { get; }

	protected BlockObjBase(Game game, ObjType type, int x, int y)
		: base(game, type, x, y)
	{
		Decoration = 0;
		_curUpdate = UpdateIdle;
	}

	public override void Draw()
	{
		if ((Delegate?)_curUpdate == (Delegate?)new Action(UpdateMoving))
		{
			Graphics.DrawStripSprite16X16(TileSheet.Background, BlockTile, base.X, base.Y, base.Game.World.GetInnerPalette());
		}
	}

	public CollisionResponse CheckCollision()
	{
		if ((Delegate?)_curUpdate != (Delegate?)new Action(UpdateMoving))
		{
			return CollisionResponse.Unknown;
		}
		Link link = base.Game.Link;
		if (link == null)
		{
			return CollisionResponse.Unknown;
		}
		int x = link.X;
		int num = link.Y + 3;
		if (Math.Abs(x - base.X) < 16 && Math.Abs(num - base.Y) < 16)
		{
			return CollisionResponse.Blocked;
		}
		return CollisionResponse.Unknown;
	}

	public override void Update()
	{
		(_curUpdate ?? throw new Exception("CurUpdate is null"))();
	}

	private void UpdateIdle()
	{
		if (this is RockObj)
		{
			if (base.Game.World.GetItem(ItemSlot.Bracelet) == 0)
			{
				return;
			}
		}
		else if (this is BlockObj && base.Game.World.HasLivingObjects())
		{
			return;
		}
		Link link = base.Game.Link;
		Direction movingDirection = link.MovingDirection;
		if (!AllowHorizontal && movingDirection.IsHorizontal())
		{
			_timer = 0;
			return;
		}
		int x = link.X;
		int num = link.Y + 3;
		bool num2;
		if (!movingDirection.IsVertical())
		{
			if (base.Y == num)
			{
				num2 = Math.Abs(base.X - x) <= 16;
				goto IL_00c7;
			}
		}
		else if (base.X == x)
		{
			num2 = Math.Abs(base.Y - num) <= 16;
			goto IL_00c7;
		}
		goto IL_00c9;
		IL_00c9:
		_timer = 0;
		return;
		IL_00c7:
		if (num2)
		{
			_timer++;
			if (_timer == TimerLimit)
			{
				_targetPos = movingDirection switch
				{
					Direction.Right => base.X + 16, 
					Direction.Left => base.X - 16, 
					Direction.Down => base.Y + 16, 
					Direction.Up => base.Y - 16, 
					_ => _targetPos, 
				};
				base.Game.World.SetMobXY(base.X, base.Y, FloorMob1);
				Facing = movingDirection;
				_origX = base.X;
				_origY = base.Y;
				_curUpdate = UpdateMoving;
			}
			return;
		}
		goto IL_00c9;
	}

	private void UpdateMoving()
	{
		MoveDirection(32, Facing);
		if (Facing.IsHorizontal() ? (base.X == _targetPos) : (base.Y == _targetPos))
		{
			base.Game.World.OnPushedBlock();
			base.Game.World.SetMobXY(base.X, base.Y, BlockMob);
			base.Game.World.SetMobXY(_origX, _origY, FloorMob2);
			Delete();
		}
	}
}
