using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class FlyingGhiniActor : FlyingActor
{
	private enum FlyingGhiniState
	{
		FadingIn,
		Flying
	}

	private static readonly ImmutableArray<AnimationId> _flyingGhiniAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.MKeyItem,
		AnimationId.BowItem,
		AnimationId.RuppeeItem,
		AnimationId.KeyItem
	});

	private static readonly FlyerSpec _flyingGhiniSpec = new FlyerSpec(_flyingGhiniAnimMap, TileSheet.Npcs, Palette.Blue, 160);

	private FlyingGhiniState _ghiniState;

	public FlyingGhiniActor(Game game, int x, int y)
		: base(game, ObjType.FlyingGhini, _flyingGhiniSpec, x, y)
	{
		Decoration = 0;
		Facing = Direction.Up;
		CurSpeed = 31;
	}

	public override void Update()
	{
		if (_ghiniState == FlyingGhiniState.FadingIn)
		{
			if (base.ObjTimer == 0)
			{
				_ghiniState = FlyingGhiniState.Flying;
			}
			return;
		}
		if (!base.Game.World.HasItem(ItemSlot.Clock))
		{
			UpdateStateAndMove();
		}
		CheckPlayerCollision();
	}

	public override void Draw()
	{
		if (_ghiniState == FlyingGhiniState.FadingIn)
		{
			if ((base.ObjTimer & 1) == 1)
			{
				base.Draw();
			}
		}
		else
		{
			base.Draw();
		}
	}

	protected override void UpdateFullSpeedImpl()
	{
		byte @byte = Dice.Now.GetByte();
		FlyingActorState flyingActorState = ((@byte >= 160) ? FlyingActorState.Chase : ((@byte < 8) ? FlyingActorState.Slowing : FlyingActorState.Turn));
		FlyingActorState state = flyingActorState;
		GoToState(state, 6);
	}

	protected override int GetFrame()
	{
		return 0;
	}
}
