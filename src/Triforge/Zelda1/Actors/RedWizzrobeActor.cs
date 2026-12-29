using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class RedWizzrobeActor : WizzrobeBase
{
	private static readonly ImmutableArray<Direction> _wizzrobeDirs = ImmutableCollectionsMarshal.AsImmutableArray(new Direction[4]
	{
		Direction.Down,
		Direction.Up,
		Direction.Right,
		Direction.Left
	});

	private static readonly ImmutableArray<int> _wizzrobeXOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[16]
	{
		0, 0, -32, 32, 0, 0, -64, 64, 0, 0,
		-48, 48, 0, 0, -80, 80
	});

	private static readonly ImmutableArray<int> _wizzrobeYOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[16]
	{
		-32, 32, 0, 0, -64, 64, 0, 0, -48, 48,
		0, 0, -80, 80, 0, 0
	});

	private static readonly ImmutableArray<int> _allWizzrobeCollisionXOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[10] { 15, 0, 0, 4, 8, 0, 0, 4, 8, 0 });

	private static readonly ImmutableArray<int> _allWizzrobeCollisionYOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[10] { 4, 4, 0, 8, 8, 8, 0, -8, 0, 0 });

	private byte _stateTimer;

	private byte _flashTimer;

	private readonly SpriteAnimator _animator;

	public RedWizzrobeActor(Game game, int x, int y)
		: base(game, ObjType.RedWizzrobe, x, y)
	{
		Decoration = 0;
		base.ObjTimer = 0;
		_animator = new SpriteAnimator
		{
			DurationFrames = 8,
			Time = 0
		};
	}

	public override void Update()
	{
		if (base.Game.World.HasItem(ItemSlot.Clock))
		{
			_stateTimer = 128;
			_animator.Advance();
			CheckWizzrobeCollisions();
			return;
		}
		_stateTimer--;
		int state = GetState();
		Action action = state switch
		{
			0 => UpdateHidden, 
			1 => UpdateGoing, 
			2 => UpdateVisible, 
			3 => UpdateComing, 
			_ => throw new ArgumentOutOfRangeException("state", state, $"Invalid state for {base.ObjType}."), 
		};
		action();
		_animator.Advance();
	}

	public override void Draw()
	{
		int state = GetState();
		if (state == 2 || (state > 0 && (_flashTimer & 1) == 0))
		{
			Palette palette = CalcPalette(Palette.Red);
			_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette);
		}
	}

	private int GetState()
	{
		return _stateTimer >> 6;
	}

	private void SetFacingAnimation()
	{
		int ordinal = Facing.GetOrdinal();
		_animator.Animation = Graphics.GetAnimation(TileSheet.Npcs, BlueWizzrobeBase.WizzrobeAnimMap[ordinal]);
	}

	private void UpdateHidden()
	{
	}

	private void UpdateGoing()
	{
		if (_stateTimer == 127)
		{
			_stateTimer = 79;
		}
		_flashTimer++;
		if ((_flashTimer & 1) == 0)
		{
			CheckWizzrobeCollisions();
		}
	}

	private void UpdateVisible()
	{
		if (_stateTimer == 176)
		{
			if (base.Game.World.HasItem(ItemSlot.Clock))
			{
				throw new Exception("RedWizzrobeActor UpdateVisible");
			}
			base.Game.Sound.PlayEffect(SoundEffect.MagicWave);
			Shoot(ObjType.OldWoman, base.X, base.Y, Facing);
		}
		CheckWizzrobeCollisions();
	}

	private int CheckWizzrobeTileCollision(int x, int y, Direction dir)
	{
		Direction index = dir - 1;
		x += _allWizzrobeCollisionXOffsets[(int)index];
		y += _allWizzrobeCollisionYOffsets[(int)index];
		TileCollision tileCollision = base.Game.World.CollidesWithTileStill(x, y);
		if (!tileCollision.Collides)
		{
			return 0;
		}
		if (!World.CollidesWall(tileCollision.TileBehavior))
		{
			return 2;
		}
		return 1;
	}

	private void UpdateComing()
	{
		if (_stateTimer == byte.MaxValue)
		{
			Link link = base.Game.Link;
			int num = Dice.Now.Next(16);
			int index = num % 4;
			Facing = _wizzrobeDirs[index];
			base.X = (link.X + _wizzrobeXOffsets[num]) & 0xF0;
			base.Y = ((link.Y + _wizzrobeYOffsets[num] + 3) & 0xF0) - 3;
			if (base.Y < 93 || base.Y >= 196)
			{
				_stateTimer++;
			}
			else if (CheckWizzrobeTileCollision(base.X, base.Y, Facing) != 0)
			{
				_stateTimer++;
			}
			if (_stateTimer != 0)
			{
				SetFacingAnimation();
			}
		}
		else
		{
			if (_stateTimer == 127)
			{
				_stateTimer = 79;
			}
			_flashTimer++;
			if ((_flashTimer & 1) == 0)
			{
				CheckWizzrobeCollisions();
			}
		}
	}
}
