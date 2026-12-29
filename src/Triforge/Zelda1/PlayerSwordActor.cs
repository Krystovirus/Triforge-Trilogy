using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class PlayerSwordActor : Actor
{
	private const int SwordStates = 5;

	private const int LastSwordState = 4;

	private static readonly ImmutableArray<ImmutableArray<Point>> _swordOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new ImmutableArray<Point>[4]
	{
		ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
		{
			new Point(-8, -11),
			new Point(0, -11),
			new Point(1, -14),
			new Point(-1, -9)
		}),
		ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
		{
			new Point(11, 3),
			new Point(-11, 3),
			new Point(1, 13),
			new Point(-1, -10)
		}),
		ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
		{
			new Point(7, 3),
			new Point(-7, 3),
			new Point(1, 9),
			new Point(-1, -9)
		}),
		ImmutableCollectionsMarshal.AsImmutableArray(new Point[4]
		{
			new Point(3, 3),
			new Point(-3, 3),
			new Point(1, 5),
			new Point(-1, -1)
		})
	});

	public static readonly ImmutableArray<AnimationId> SwordAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.Sword_Right,
		AnimationId.Sword_Left,
		AnimationId.Sword_Down,
		AnimationId.Sword_Up
	});

	private static readonly ImmutableArray<AnimationId> _rodAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.Wand_Right,
		AnimationId.Wand_Left,
		AnimationId.Wand_Down,
		AnimationId.Wand_Up
	});

	private static readonly ImmutableArray<byte> _swordStateDurations = ImmutableCollectionsMarshal.AsImmutableArray(new byte[5] { 5, 8, 1, 1, 1 });

	public int State;

	private int _timer;

	private readonly SpriteImage _image = new SpriteImage();

	public PlayerSwordActor(Game game, ObjType type)
		: base(game, type)
	{
		Put();
		_timer = _swordStateDurations[State];
		Decoration = 0;
	}

	private void Put()
	{
		Link link = base.Game.Link;
		Direction facing = link.Facing;
		base.X = link.X;
		base.Y = link.Y;
		int ordinal = facing.GetOrdinal();
		Point point = _swordOffsets[State][ordinal];
		base.X += point.X;
		base.Y += point.Y;
		Facing = facing;
		AnimationId id = ((base.ObjType == ObjType.Rod) ? _rodAnimMap : SwordAnimMap)[ordinal];
		_image.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, id);
	}

	private void TryMakeWave()
	{
		if (State != 2)
		{
			return;
		}
		bool flag = false;
		Actor @object = base.Game.World.GetObject(ObjectSlot.PlayerSwordShot);
		if (base.ObjType == ObjType.Rod)
		{
			if (@object == null || @object.ObjType != ObjType.OldMan)
			{
				flag = true;
				base.Game.Sound.PlayEffect(SoundEffect.MagicWave);
			}
		}
		else if (@object == null)
		{
			PlayerProfile? profile = base.Game.World.Profile;
			int num = (profile.Items[ItemSlot.HeartContainers] << 8) - 128;
			if (profile.Hearts >= num)
			{
				flag = true;
				base.Game.Sound.PlayEffect(SoundEffect.SwordWave);
			}
		}
		if (flag)
		{
			MakeWave();
		}
	}

	private void MakeWave()
	{
		Link link = base.Game.Link;
		int x = link.X;
		int y = link.Y;
		Direction facing = link.Facing;
		Actor.MoveSimple(ref x, ref y, facing, 16);
		if (facing.IsVertical() || (x >= 20 && x < 236))
		{
			ObjType type = ((base.ObjType == ObjType.Rod) ? ObjType.OldMan : ObjType.PlayerSwordShot);
			Actor actor = GlobalFunctions.MakeProjectile(base.Game.World, type, x, y, facing, ObjectSlot.PlayerSwordShot);
			base.Game.World.SetObject(ObjectSlot.PlayerSwordShot, actor);
			actor.TileOffset = link.TileOffset;
		}
	}

	public override void Update()
	{
		_timer--;
		if (_timer == 0)
		{
			if (State == 4)
			{
				Delete();
				return;
			}
			State++;
			_timer = _swordStateDurations[State];
		}
		if (State < 4)
		{
			Put();
			TryMakeWave();
		}
	}

	public override void Draw()
	{
		int state = State;
		if ((state > 0 && state < 4) || 1 == 0)
		{
			int item = base.Game.World.GetItem(ItemSlot.Sword);
			Palette palette = ((base.ObjType == ObjType.Rod) ? Palette.Blue : ((Palette)(4 + item - 1)));
			int num = (16 - _image.Animation.Width) / 2;
			_image.Draw(TileSheet.PlayerAndItems, base.X + num, base.Y, palette);
		}
	}
}
