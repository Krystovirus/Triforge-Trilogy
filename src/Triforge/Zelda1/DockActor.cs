using System;
using System.Runtime.CompilerServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class DockActor : Actor
{
	private int _state;

	private readonly SpriteImage _raftImage;

	public DockActor(Game game, int x, int y)
		: base(game, ObjType.Dock, x, y)
	{
		Decoration = 0;
		_raftImage = Graphics.GetSpriteImage(TileSheet.PlayerAndItems, AnimationId.Raft);
	}

	public override void Update()
	{
		if (base.Game.World.GetItem(ItemSlot.Raft) == 0)
		{
			return;
		}
		Link link = base.Game.Link;
		switch (_state)
		{
		case 0:
		{
			int num = ((base.Game.World.CurRoomId == 85) ? 128 : 96);
			if (num == link.X)
			{
				base.X = num;
				switch (link.Y)
				{
				default:
					return;
				case 61:
					_state = 1;
					break;
				case 125:
					_state = 2;
					break;
				}
				base.Y = link.Y + 6;
				ReadOnlySpan<Direction> readOnlySpan = ((ReadOnlySpan<Direction>)new Direction[] { (Direction)0, (Direction)4, (Direction)8 });
				link.SetState(PlayerState.Paused);
				link.Facing = readOnlySpan[_state];
				base.Game.Sound.PlayEffect(SoundEffect.Secret);
			}
			break;
		}
		case 1:
			base.Y++;
			link.Y++;
			if (link.Y == 127)
			{
				link.TileOffset = 2;
				link.SetState(PlayerState.Idle);
				_state = 0;
			}
			link.Animator.Advance();
			break;
		case 2:
			base.Y--;
			link.Y--;
			if (link.Y == 61)
			{
				base.Game.World.LeaveRoom(link.Facing, base.Game.World.CurRoomId);
				link.SetState(PlayerState.Idle);
				_state = 0;
			}
			link.Animator.Advance();
			break;
		}
	}

	public override void Draw()
	{
		if (_state != 0)
		{
			_raftImage.Draw(TileSheet.PlayerAndItems, base.X, base.Y, Palette.Player);
		}
	}
}
