using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class PeahatActor : StdFlyerActor
{
	private static readonly ImmutableArray<AnimationId> _peahatAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkLiftHeavy,
		AnimationId.LinkLiftHeavy,
		AnimationId.LinkLiftHeavy,
		AnimationId.LinkLiftHeavy
	});

	private static readonly FlyerSpec _peahatSpec = new FlyerSpec(_peahatAnimMap, TileSheet.Npcs, Palette.Red, 160);

	public PeahatActor(Game game, int x, int y)
		: base(game, ObjType.Peahat, _peahatSpec, x, y, Direction.Up)
	{
		Decoration = 0;
		CurSpeed = 31;
		base.ObjTimer = 0;
	}

	public override void Update()
	{
		if (ShoveDirection != 0)
		{
			ObjShove();
		}
		else if (!base.IsStunned)
		{
			UpdateStateAndMove();
		}
		if (State == FlyingActorState.Still)
		{
			CheckCollisions();
		}
		else
		{
			CheckPlayerCollision();
		}
	}
}
