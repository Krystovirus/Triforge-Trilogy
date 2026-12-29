using System;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class WhirlwindActor : Actor
{
	private byte _prevRoomId;

	private readonly SpriteAnimator _animator;

	public WhirlwindActor(Game game, int x, int y)
		: base(game, ObjType.Whirlwind, x, y)
	{
		Facing = Direction.Right;
		_animator = new SpriteAnimator(TileSheet.Npcs, AnimationId.LinkWalk_NoShield_Left)
		{
			DurationFrames = 2,
			Time = 0
		};
	}

	public void SetTeleportPrevRoomId(byte roomId)
	{
		_prevRoomId = roomId;
	}

	public override void Update()
	{
		base.X += 2;
		Link link = base.Game.Link;
		if (link.GetState() != PlayerState.Paused || base.Game.World.WhirlwindTeleporting == 0)
		{
			Point point = new Point(base.X + 8, base.Y + 5);
			Point middle = link.GetMiddle();
			if (Math.Abs(point.X - middle.X) < 14 && Math.Abs(point.Y - middle.Y) < 14)
			{
				link.Facing = Direction.Right;
				link.Stop();
				link.SetState(PlayerState.Paused);
				base.Game.World.WhirlwindTeleporting = 1;
				link.Y = 248;
			}
		}
		else
		{
			link.X = base.X;
			if (base.Game.World.WhirlwindTeleporting == 2 && base.X == 128)
			{
				link.SetState(PlayerState.Idle);
				link.Y = base.Y;
				base.Game.World.WhirlwindTeleporting = 0;
				Delete();
			}
		}
		if (base.X >= 240)
		{
			Delete();
			if (base.Game.World.WhirlwindTeleporting != 0)
			{
				base.Game.World.LeaveRoom(Direction.Right, _prevRoomId);
			}
		}
		_animator.Advance();
	}

	public override void Draw()
	{
		Palette palette = (Palette)(4 + (base.Game.FrameCounter & 3));
		_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette);
	}
}
