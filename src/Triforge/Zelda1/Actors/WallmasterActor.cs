using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class WallmasterActor : Actor
{
	private static readonly ImmutableArray<byte> _startXs = ImmutableCollectionsMarshal.AsImmutableArray(new byte[2] { 0, 240 });

	private static readonly ImmutableArray<byte> _startYs = ImmutableCollectionsMarshal.AsImmutableArray(new byte[2] { 61, 221 });

	private static readonly ImmutableArray<byte> _wallmasterDirs = ImmutableCollectionsMarshal.AsImmutableArray(new byte[64]
	{
		1, 1, 8, 8, 8, 2, 2, 2, 193, 193,
		196, 196, 196, 194, 194, 194, 66, 66, 72, 72,
		72, 65, 65, 65, 130, 130, 132, 132, 132, 129,
		129, 129, 196, 196, 194, 194, 194, 200, 200, 200,
		132, 132, 129, 129, 129, 136, 136, 136, 72, 72,
		66, 66, 66, 68, 68, 68, 8, 8, 1, 1,
		1, 4, 4, 4
	});

	private int _state;

	private int _dirIndex;

	private int _tilesCrossed;

	private bool _holdingPlayer;

	private readonly SpriteAnimator _animator;

	public WallmasterActor(Game game, int x, int y)
		: base(game, ObjType.Wallmaster, x, y)
	{
		Decoration = 0;
		base.ObjTimer = 0;
		_animator = new SpriteAnimator(TileSheet.Npcs, AnimationId.LinkWalk_LittleShield_Down)
		{
			DurationFrames = 16,
			Time = 0
		};
	}

	private void CalcStartPosition(int playerOrthoCoord, int playerCoord, Direction dir, int baseDirIndex, int leastCoord, ref int orthoCoord, ref int coordIndex)
	{
		Link link = base.Game.Link;
		int num = 36;
		_dirIndex = baseDirIndex;
		if (link.Moving != 0)
		{
			num = 50;
		}
		if (link.Facing == dir)
		{
			_dirIndex += 8;
			num = -num;
		}
		orthoCoord = playerOrthoCoord + num;
		coordIndex = 0;
		if (playerCoord != leastCoord)
		{
			_dirIndex += 16;
			coordIndex++;
		}
	}

	public override void Update()
	{
		if (_state == 0)
		{
			UpdateIdle();
		}
		else
		{
			UpdateMoving();
		}
	}

	public override void Draw()
	{
		if (_state != 0)
		{
			int flags = _wallmasterDirs[_dirIndex] >> 6;
			Palette palette = CalcPalette(Palette.Blue);
			if (_holdingPlayer)
			{
				_animator.DrawFrame(TileSheet.Npcs, base.X, base.Y, palette, 1, (DrawingFlags)flags);
			}
			else
			{
				_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette, (DrawingFlags)flags);
			}
		}
	}

	private void UpdateIdle()
	{
		if (base.Game.World.GetObjectTimer(ObjectSlot.Monster1) != 0)
		{
			return;
		}
		Link link = base.Game.Link;
		if (link.GetState() == PlayerState.Paused)
		{
			return;
		}
		int x = link.X;
		int y = link.Y;
		if ((x < 41 || x >= 200) && (y < 109 || y >= 181))
		{
			return;
		}
		if (x == 32 || x == 208)
		{
			int orthoCoord = 0;
			int coordIndex = 0;
			CalcStartPosition(y, x, Direction.Up, 0, 32, ref orthoCoord, ref coordIndex);
			base.X = _startXs[coordIndex];
			base.Y = orthoCoord;
		}
		else
		{
			if (y != 93 && y != 189)
			{
				return;
			}
			int orthoCoord2 = 0;
			int coordIndex2 = 0;
			CalcStartPosition(x, y, Direction.Left, 32, 93, ref orthoCoord2, ref coordIndex2);
			base.Y = _startYs[coordIndex2];
			base.X = orthoCoord2;
		}
		_state = 1;
		_tilesCrossed = 0;
		base.Game.World.SetObjectTimer(ObjectSlot.Monster1, 96);
		Facing = (Direction)(_wallmasterDirs[_dirIndex] & 0xF);
		TileOffset = 0;
	}

	private void UpdateMoving()
	{
		Link link = base.Game.Link;
		if (ShoveDirection != 0)
		{
			ObjShove();
		}
		else if (!base.IsStunned)
		{
			MoveDirection(24, Facing);
			sbyte tileOffset = TileOffset;
			if ((tileOffset == -16 || tileOffset == 16) ? true : false)
			{
				TileOffset = 0;
				_dirIndex++;
				_tilesCrossed++;
				Facing = (Direction)(_wallmasterDirs[_dirIndex] & 0xF);
				if (_tilesCrossed >= 7)
				{
					_state = 0;
					if (_holdingPlayer)
					{
						link.SetState(PlayerState.Idle);
						base.Game.World.UnfurlLevel();
					}
					return;
				}
			}
		}
		if (_holdingPlayer)
		{
			link.X = base.X;
			link.Y = base.Y;
			link.Animator.Advance();
			return;
		}
		if (CheckCollisions())
		{
			_holdingPlayer = true;
			link.SetState(PlayerState.Paused);
			link.ResetShove();
			Flags |= ActorFlags.DrawAbovePlayer;
		}
		_animator.Advance();
	}
}
