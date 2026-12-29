using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class MoldormActor : FlyingActor
{
	public const ObjectSlot HeadSlot1 = ObjectSlot.Monster5;

	public const ObjectSlot HeadSlot2 = ObjectSlot.Monster10;

	public const ObjectSlot TailSlot1 = ObjectSlot.Monster1;

	public const ObjectSlot TailSlot2 = ObjectSlot.Monster6;

	private static readonly ImmutableArray<AnimationId> _moldormAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_LittleShield_Left,
		AnimationId.LinkWalk_LittleShield_Left,
		AnimationId.LinkWalk_LittleShield_Left,
		AnimationId.LinkWalk_LittleShield_Left
	});

	private static readonly FlyerSpec _moldormSpec = new FlyerSpec(_moldormAnimMap, TileSheet.Npcs, Palette.Red, 128);

	private Direction _oldFacing;

	public override bool IsReoccuring => false;

	private MoldormActor(Game game, int x, int y)
		: base(game, ObjType.Moldorm, _moldormSpec, x, y)
	{
		Decoration = 0;
		Facing = Direction.None;
		_oldFacing = Facing;
		CurSpeed = 128;
		GoToState(FlyingActorState.Chase, 1);
	}

	public static MoldormActor MakeSet(Game game)
	{
		for (int i = 0; i < 10; i++)
		{
			MoldormActor obj = new MoldormActor(game, 128, 112);
			game.World.SetObject((ObjectSlot)i, obj);
		}
		MoldormActor? obj2 = game.World.GetObject<MoldormActor>(ObjectSlot.Monster5) ?? throw new Exception();
		MoldormActor moldormActor = game.World.GetObject<MoldormActor>(ObjectSlot.Monster10) ?? throw new Exception();
		obj2.Facing = Dice.Now.GetDirection8();
		obj2._oldFacing = obj2.Facing;
		moldormActor.Facing = Dice.Now.GetDirection8();
		moldormActor._oldFacing = moldormActor.Facing;
		game.World.RoomObjCount = 8;
		return game.World.GetObject<MoldormActor>(ObjectSlot.Monster1) ?? throw new Exception();
	}

	public override void Update()
	{
		if (Facing != 0)
		{
			if (!base.Game.World.HasItem(ItemSlot.Clock))
			{
				UpdateStateAndMove();
			}
			CheckMoldormCollisions();
		}
	}

	private void CheckMoldormCollisions()
	{
		Direction facing = Facing;
		byte objTimer = base.ObjTimer;
		CheckCollisions();
		base.ObjTimer = objTimer;
		Facing = facing;
		if (Decoration == 0)
		{
			return;
		}
		base.Game.Sound.PlayEffect(SoundEffect.BossHit);
		base.Game.Sound.StopEffect(StopEffect.AmbientInstance);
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

	protected override void UpdateTurnImpl()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		if ((curObjectSlot == ObjectSlot.Monster5 || curObjectSlot == ObjectSlot.Monster10) ? true : false)
		{
			base.UpdateTurnImpl();
			UpdateSubstates();
		}
	}

	protected override void UpdateChaseImpl()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		if (curObjectSlot == ObjectSlot.Monster5 || curObjectSlot == ObjectSlot.Monster10)
		{
			base.UpdateChaseImpl();
			UpdateSubstates();
		}
	}

	private void UpdateSubstates()
	{
		if (base.ObjTimer == 0)
		{
			byte @byte = Dice.Now.GetByte();
			GoToState((@byte < 64) ? FlyingActorState.Turn : FlyingActorState.Chase, 8);
			base.ObjTimer = 16;
			ObjectSlot slot = base.Game.World.CurObjectSlot - 1;
			Actor @object = base.Game.World.GetObject(slot);
			if (@object is MoldormActor && @object.Facing != 0)
			{
				ShiftFacings();
			}
		}
		else
		{
			ShiftFacings();
		}
	}

	private void ShiftFacings()
	{
		if (base.ObjTimer != 16)
		{
			return;
		}
		if (DeferredDir != 0)
		{
			Facing = DeferredDir;
			DeferredDir = Direction.None;
		}
		ObjectSlot objectSlot = base.Game.World.CurObjectSlot - 4;
		int num = 0;
		while (num < 4)
		{
			MoldormActor @object = base.Game.World.GetObject<MoldormActor>(objectSlot);
			MoldormActor object2 = base.Game.World.GetObject<MoldormActor>(objectSlot + 1);
			if (@object != null && object2 != null)
			{
				@object.Facing = (@object._oldFacing = object2._oldFacing);
			}
			num++;
			objectSlot++;
		}
		_oldFacing = Facing;
	}

	protected override int GetFrame()
	{
		return 0;
	}
}
