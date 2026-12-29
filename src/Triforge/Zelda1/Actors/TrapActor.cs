using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class TrapActor : Actor
{
	private static readonly ImmutableArray<Point> _trapPos = ImmutableCollectionsMarshal.AsImmutableArray(new Point[6]
	{
		new Point(32, 96),
		new Point(32, 192),
		new Point(208, 96),
		new Point(208, 192),
		new Point(64, 144),
		new Point(176, 144)
	});

	private static readonly ImmutableArray<int> _trapAllowedDirs = ImmutableCollectionsMarshal.AsImmutableArray(new int[6] { 5, 9, 6, 10, 1, 2 });

	private int _state;

	private int _speed;

	private int _origCoord;

	private readonly SpriteImage _image;

	private readonly int _trapIndex;

	public override bool CountsAsLiving => false;

	private TrapActor(Game game, int trapIndex, int x, int y)
		: base(game, ObjType.Trap, x, y)
	{
		_trapIndex = trapIndex;
		_image = new SpriteImage(TileSheet.Npcs, AnimationId.LinkWalk_NoShield_Down);
	}

	public static TrapActor MakeSet(Game game, int count)
	{
		count = Math.Clamp(count, 1, 6);
		ObjectSlot objectSlot = ObjectSlot.Monster1;
		int num = 0;
		while (num < count)
		{
			TrapActor obj = new TrapActor(game, num, _trapPos[num].X, _trapPos[num].Y);
			game.World.SetObject(objectSlot, obj);
			num++;
			objectSlot++;
		}
		return game.World.GetObject<TrapActor>(ObjectSlot.Monster1) ?? throw new Exception();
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
		CheckCollisions();
	}

	private void UpdateIdle()
	{
		Link link = base.Game.Link;
		int x = link.X;
		int y = link.Y;
		Direction direction = Direction.None;
		int num = Math.Abs(x - base.X);
		if (Math.Abs(y - base.Y) >= 14)
		{
			if (num < 14)
			{
				direction = ((y < base.Y) ? Direction.Up : Direction.Down);
				_origCoord = base.Y;
			}
		}
		else if (num >= 14)
		{
			direction = ((x >= base.X) ? Direction.Right : Direction.Left);
			_origCoord = base.X;
		}
		if (direction != 0 && ((uint)direction & (uint)_trapAllowedDirs[_trapIndex]) != 0)
		{
			Facing = direction;
			_state++;
			_speed = 112;
		}
	}

	private void UpdateMoving()
	{
		MoveDirection(_speed, Facing);
		if ((TileOffset & 0xF) == 0)
		{
			TileOffset &= 15;
		}
		CheckPlayerCollision();
		int num;
		int num2;
		if (Facing.IsVertical())
		{
			num = base.Y;
			num2 = 144;
		}
		else
		{
			num = base.X;
			num2 = 120;
		}
		if (_state == 1)
		{
			if (Math.Abs(num - num2) < 5)
			{
				Facing = Facing.GetOppositeDirection();
				_speed = 32;
				_state++;
			}
		}
		else if (num == _origCoord)
		{
			_state = 0;
		}
	}

	public override void Draw()
	{
		_image.Draw(TileSheet.Npcs, base.X, base.Y, Palette.Blue);
	}
}
