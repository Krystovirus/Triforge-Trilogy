using System;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class LamnolaActor : Actor
{
	private const ObjectSlot TailSlot1 = ObjectSlot.Monster1;

	private const ObjectSlot HeadSlot1 = ObjectSlot.Monster5;

	private const ObjectSlot TailSlot2 = ObjectSlot.Monster6;

	private const ObjectSlot HeadSlot2 = ObjectSlot.Monster10;

	private readonly SpriteImage _image;

	private LamnolaActor(Game game, ObjType type, bool isHead, int x, int y)
		: base(game, type, x, y)
	{
		Decoration = 0;
		_image = new SpriteImage(TileSheet.Npcs, isHead ? AnimationId.CandleItem : AnimationId.ArrowItem);
	}

	public static LamnolaActor MakeSet(Game game, ActorColor color)
	{
		ObjType type = color switch
		{
			ActorColor.Red => ObjType.RedLamnola, 
			ActorColor.Blue => ObjType.BlueLamnola, 
			_ => throw new ArgumentOutOfRangeException("color", color, "Invalid color for LamnolaActor."), 
		};
		for (ObjectSlot objectSlot = ObjectSlot.Monster1; objectSlot <= ObjectSlot.Monster10; objectSlot++)
		{
			bool flag = ((objectSlot == ObjectSlot.Monster5 || objectSlot == ObjectSlot.Monster10) ? true : false);
			bool isHead = flag;
			LamnolaActor obj = new LamnolaActor(game, type, isHead, 64, 141);
			game.World.SetObject(objectSlot, obj);
		}
		LamnolaActor lamnolaActor = game.World.GetObject<LamnolaActor>(ObjectSlot.Monster5) ?? throw new Exception();
		LamnolaActor? obj2 = game.World.GetObject<LamnolaActor>(ObjectSlot.Monster10) ?? throw new Exception();
		lamnolaActor.Facing = Direction.Up;
		obj2.Facing = Direction.Up;
		game.World.RoomObjCount = 8;
		return game.World.GetObject<LamnolaActor>(ObjectSlot.Monster1) ?? throw new Exception();
	}

	public override void Update()
	{
		if (Facing == Direction.None)
		{
			return;
		}
		if (!base.Game.World.HasItem(ItemSlot.Clock))
		{
			int speed = (int)(base.ObjType - 58 + 1);
			ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
			MoveSimple(Facing, speed);
			if ((curObjectSlot == ObjectSlot.Monster5 || curObjectSlot == ObjectSlot.Monster10) ? true : false)
			{
				UpdateHead();
			}
		}
		CheckLamnolaCollisions();
	}

	public override void Draw()
	{
		Palette wantedPalette = ((base.ObjType == ObjType.RedLamnola) ? Palette.Red : Palette.Blue);
		wantedPalette = CalcPalette(wantedPalette);
		int num = (16 - _image.Animation.Width) / 2;
		_image.Draw(TileSheet.Npcs, base.X + num, base.Y, wantedPalette);
	}

	private void UpdateHead()
	{
		if (((uint)base.X & 7u) != 0 || (((long)base.Y + 3L) & 7) != 0L)
		{
			return;
		}
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		for (ObjectSlot objectSlot = curObjectSlot - 4; objectSlot < curObjectSlot; objectSlot++)
		{
			LamnolaActor @object = base.Game.World.GetObject<LamnolaActor>(objectSlot);
			LamnolaActor object2 = base.Game.World.GetObject<LamnolaActor>(objectSlot + 1);
			if (@object != null && object2 != null)
			{
				@object.Facing = object2.Facing;
			}
		}
		if ((base.X & 0xF) == 0 && (((long)base.Y + 3L) & 0xF) == 0L)
		{
			Turn();
		}
	}

	private void Turn()
	{
		Direction direction = ~Facing.GetOppositeDirection();
		byte @byte = Dice.Now.GetByte();
		Direction direction2;
		if (@byte < 128)
		{
			Direction xDirToTruePlayer = GetXDirToTruePlayer(base.X);
			Direction yDirToTruePlayer = GetYDirToTruePlayer(base.Y);
			direction2 = (((xDirToTruePlayer & direction) == 0 || (xDirToTruePlayer & Facing) == 0) ? yDirToTruePlayer : xDirToTruePlayer);
		}
		else
		{
			direction2 = Facing;
			@byte = Dice.Now.GetByte();
			if (@byte < 128)
			{
				while (true)
				{
					direction2 = (Direction)((int)direction2 >> 1);
					if (direction2 == Direction.None)
					{
						direction2 = Direction.Up;
					}
					if ((direction2 & direction) != 0)
					{
						if (@byte >= 64)
						{
							break;
						}
						@byte = 64;
					}
				}
			}
		}
		while (true)
		{
			Facing = direction2;
			if (CheckWorldMargin(Facing) != 0 && !base.Game.World.CollidesWithTileMoving(base.X, base.Y, Facing, false))
			{
				break;
			}
			do
			{
				direction2 = (Direction)((int)direction2 >> 1);
				if (direction2 == Direction.None)
				{
					direction2 = Direction.Up;
				}
			}
			while ((direction2 & direction) == 0);
		}
	}

	private void CheckLamnolaCollisions()
	{
		Direction facing = Facing;
		CheckCollisions();
		Facing = facing;
		if (Decoration == 0)
		{
			return;
		}
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		curObjectSlot = ((curObjectSlot >= ObjectSlot.Monster6) ? ObjectSlot.Monster6 : ObjectSlot.Monster1);
		while (true)
		{
			Actor @object = base.Game.World.GetObject(curObjectSlot);
			if (@object != null && @object.ObjType == base.ObjType)
			{
				break;
			}
			curObjectSlot++;
		}
		if ((curObjectSlot != ObjectSlot.Monster5 && curObjectSlot != ObjectSlot.Monster10) || 1 == 0)
		{
			HP = 32;
			ShoveDirection = Direction.None;
			ShoveDistance = 0;
			Decoration = 0;
			DeadDummyActor obj = new DeadDummyActor(base.Game, base.X, base.Y);
			base.Game.World.SetObject(curObjectSlot, obj);
		}
	}
}
