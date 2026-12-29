using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class KeeseActor : FlyingActor
{
	private static readonly ImmutableArray<AnimationId> _keeseAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_LittleShield_Right,
		AnimationId.LinkWalk_LittleShield_Right,
		AnimationId.LinkWalk_LittleShield_Right,
		AnimationId.LinkWalk_LittleShield_Right
	});

	private static readonly FlyerSpec _blueKeeseSpec = new FlyerSpec(_keeseAnimMap, TileSheet.Npcs, Palette.Blue, 192);

	private static readonly FlyerSpec _redKeeseSpec = new FlyerSpec(_keeseAnimMap, TileSheet.Npcs, Palette.Red, 192);

	private static readonly FlyerSpec _blackKeeseSpec = new FlyerSpec(_keeseAnimMap, TileSheet.Npcs, Palette.SeaPal, 192);

	private KeeseActor(Game game, ObjType type, FlyerSpec spec, int startSpeed, int x, int y)
		: base(game, type, spec, x, y)
	{
		CurSpeed = startSpeed;
		Facing = Dice.Now.GetDirection8();
	}

	public static KeeseActor Make(Game game, ActorColor color, int x, int y)
	{
		return color switch
		{
			ActorColor.Red => new KeeseActor(game, ObjType.RedKeese, _redKeeseSpec, 127, x, y), 
			ActorColor.Blue => new KeeseActor(game, ObjType.BlueKeese, _blueKeeseSpec, 31, x, y), 
			ActorColor.Black => new KeeseActor(game, ObjType.BlackKeese, _blackKeeseSpec, 127, x, y), 
			_ => throw new ArgumentOutOfRangeException("color", color, "Invalid color for KeeseActor."), 
		};
	}

	public override void Update()
	{
		if (!base.Game.World.HasItem(ItemSlot.Clock) && !base.Game.World.IsLiftingItem())
		{
			UpdateStateAndMove();
		}
		CheckCollisions();
		ShoveDirection = Direction.None;
		ShoveDistance = 0;
	}

	protected override void UpdateFullSpeedImpl()
	{
		byte @byte = Dice.Now.GetByte();
		FlyingActorState flyingActorState = ((@byte >= 160) ? FlyingActorState.Chase : ((@byte < 32) ? FlyingActorState.Slowing : FlyingActorState.Turn));
		FlyingActorState state = flyingActorState;
		GoToState(state, 6);
	}

	protected override int GetFrame()
	{
		return (MoveCounter & 2) >> 1;
	}
}
