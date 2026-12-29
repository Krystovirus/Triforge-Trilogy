using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class FireballProjectile : Actor, IBlockableProjectile
{
	private static readonly DebugLog _traceLog = new DebugLog("FireballProjectile");

	private static readonly ImmutableArray<Direction> _sector16Dirs = ImmutableCollectionsMarshal.AsImmutableArray(new Direction[16]
	{
		Direction.Right,
		Direction.Right | Direction.Down,
		Direction.Right | Direction.Down,
		Direction.Right | Direction.Down,
		Direction.Down,
		Direction.Left | Direction.Down,
		Direction.Left | Direction.Down,
		Direction.Left | Direction.Down,
		Direction.Left,
		Direction.Left | Direction.Up,
		Direction.Left | Direction.Up,
		Direction.Left | Direction.Up,
		Direction.Up,
		Direction.Right | Direction.Up,
		Direction.Right | Direction.Up,
		Direction.Right | Direction.Up
	});

	private float _x;

	private float _y;

	private readonly float _speedX;

	private readonly float _speedY;

	private readonly SpriteImage _image;

	private FireballState _state;

	public bool RequiresMagicShield => true;

	public new int X
	{
		get
		{
			return (int)_x;
		}
		set
		{
			base.X = value;
			_x = value;
		}
	}

	public new int Y
	{
		get
		{
			return (int)_y;
		}
		set
		{
			base.Y = value;
			_y = value;
		}
	}

	public FireballProjectile(Game game, ObjType type, int x, int y, float speed)
		: base(game, type, x, y)
	{
		if ((uint)(type - 85) > 1u)
		{
			throw new ArgumentOutOfRangeException("type", ObjType.Fireball, "Invalid projectile type");
		}
		Decoration = 0;
		_image = new SpriteImage(TileSheet.PlayerAndItems, AnimationId.Fireball);
		_x = x;
		_y = y;
		base.X = (int)_x;
		base.Y = (int)_y;
		_state = FireballState.Initializing;
		int num = base.Game.Link.X - x;
		int num2 = base.Game.Link.Y - y;
		int sector = new PointF(num, num2).Rotate(MathF.PI / 16f).GetSector16();
		float num3 = MathF.PI / 8f * (float)sector;
		Facing = _sector16Dirs[sector];
		_speedX = (float)Math.Cos(num3) * speed;
		_speedY = (float)Math.Sin(num3) * speed;
	}

	public override void Update()
	{
		if (_state == FireballState.Initializing)
		{
			base.ObjTimer = 16;
			_state = FireballState.Firing;
			return;
		}
		if (base.ObjTimer == 0)
		{
			if (CheckWorldMargin(Facing, out var _) == Direction.None)
			{
				Delete();
				return;
			}
			_x += _speedX;
			_y += _speedY;
			base.X = (int)_x;
			base.Y = (int)_y;
		}
		PlayerCollision playerCollision = CheckPlayerCollision();
		if (playerCollision.Collides || playerCollision.ShotCollides)
		{
			Delete();
		}
	}

	public override void Draw()
	{
		int num = base.Game.FrameCounter % 4;
		Palette palette = (Palette)(4 + num);
		_image.Draw(TileSheet.PlayerAndItems, X, Y, palette);
	}
}
