using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class MagicWaveProjectile : Projectile, IBlockableProjectile
{
	private static readonly ImmutableArray<AnimationId> _waveAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.Wave_Right,
		AnimationId.Wave_Left,
		AnimationId.Wave_Down,
		AnimationId.Wave_Up
	});

	private readonly SpriteImage _image;

	public bool RequiresMagicShield => true;

	public MagicWaveProjectile(Game game, ObjType type, int x, int y, Direction direction)
		: base(game, type, x, y)
	{
		if ((uint)(type - 88) > 1u)
		{
			throw new ArgumentOutOfRangeException("type", ObjType.OldMan, "Invalid projectile type");
		}
		Facing = direction;
		Decoration = 0;
		int ordinal = direction.GetOrdinal();
		_image = new SpriteImage(TileSheet.PlayerAndItems, _waveAnimMap[ordinal]);
	}

	public override void Update()
	{
		switch (State)
		{
		case ProjectileState.Flying:
			UpdateFlying();
			break;
		case ProjectileState.Bounce:
			UpdateBounce();
			break;
		}
	}

	private void UpdateFlying()
	{
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			if (base.IsPlayerWeapon && !base.Game.World.IsOverworld())
			{
				AddFire();
			}
			Delete();
		}
		else
		{
			Move(160);
			CheckPlayer();
		}
	}

	public override void Draw()
	{
		int palette = 4 + base.Game.FrameCounter % 4;
		_image.Draw(TileSheet.PlayerAndItems, base.X, base.Y, (Palette)palette);
	}

	public void AddFire()
	{
		if (base.Game.World.GetItem(ItemSlot.Book) != 0)
		{
			ObjectSlot objectSlot = base.Game.World.FindEmptyFireSlot();
			if (objectSlot >= ObjectSlot.Monster1)
			{
				FireActor obj = new FireActor(base.Game, base.X, base.Y, Facing)
				{
					ObjTimer = 79,
					State = FireState.Standing
				};
				base.Game.World.SetObject(objectSlot, obj);
			}
		}
	}
}
