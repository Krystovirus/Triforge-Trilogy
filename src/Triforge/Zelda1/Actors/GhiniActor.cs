using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class GhiniActor : WandererWalkerActor
{
	private static readonly ImmutableArray<AnimationId> _ghiniAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.MKeyItem,
		AnimationId.BowItem,
		AnimationId.BowItem,
		AnimationId.RuppeeItem
	});

	private static readonly WalkerSpec _ghiniSpec = new WalkerSpec(_ghiniAnimMap, 12, Palette.Blue, 32);

	public GhiniActor(Game game, int x, int y)
		: base(game, ObjType.Ghini, _ghiniSpec, 255, x, y)
	{
		InitCommonFacing();
		InitCommonStateTimer();
		SetFacingAnimation();
	}

	public override void Update()
	{
		Animator.Advance();
		MoveIfNeeded();
		CheckCollisions();
		if (Decoration == 0)
		{
			return;
		}
		foreach (FlyingGhiniActor monster in base.Game.World.GetMonsters<FlyingGhiniActor>())
		{
			monster.Decoration = 17;
		}
	}
}
