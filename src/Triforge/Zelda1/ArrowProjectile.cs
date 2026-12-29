using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class ArrowProjectile : Projectile
{
	private static readonly ImmutableArray<AnimationId> _arrowAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.Arrow_Right,
		AnimationId.Arrow_Left,
		AnimationId.Arrow_Down,
		AnimationId.Arrow_Up
	});

	private int _timer;

	private readonly SpriteImage _image;

	public ArrowProjectile(Game game, int x, int y, Direction direction)
		: base(game, ObjType.FriendlyMoblin, x, y)
	{
		Facing = direction;
		Decoration = 0;
		int ordinal = direction.GetOrdinal();
		_image = new SpriteImage(TileSheet.PlayerAndItems, _arrowAnimMap[ordinal]);
	}

	public void SetSpark(int frames = 3)
	{
		State = ProjectileState.Spark;
		_timer = frames;
		_image.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, AnimationId.Spark);
	}

	public override void Update()
	{
		switch (State)
		{
		case ProjectileState.Flying:
			UpdateArrow();
			break;
		case ProjectileState.Spark:
			UpdateSpark();
			break;
		case ProjectileState.Bounce:
			UpdateBounce();
			break;
		}
	}

	private void UpdateArrow()
	{
		if (base.ObjTimer != 0)
		{
			base.ObjTimer = 0;
			return;
		}
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			SetSpark();
			return;
		}
		int speed = (base.IsPlayerWeapon ? 192 : 128);
		Move(speed);
		CheckPlayer();
	}

	private void UpdateSpark()
	{
		_timer--;
		if (_timer == 0)
		{
			Delete();
		}
	}

	public override void Draw()
	{
		ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 3, 3, 0, 0 });
		Palette palette = Palette.Blue;
		if (State != ProjectileState.Spark)
		{
			if (base.IsPlayerWeapon)
			{
				int item = base.Game.World.GetItem(ItemSlot.Arrow);
				palette = (Palette)(4 + item - 1);
			}
			else
			{
				palette = Palette.Red;
			}
		}
		int ordinal = Facing.GetOrdinal();
		int num = readOnlySpan[ordinal];
		int num2 = base.X;
		int y = base.Y + num;
		if (State == ProjectileState.Spark && Facing.IsHorizontal())
		{
			num2 += 4;
		}
		_image.Draw(TileSheet.PlayerAndItems, num2, y, palette);
	}
}
