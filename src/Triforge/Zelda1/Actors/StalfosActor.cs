using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class StalfosActor : StdWanderer
{
	private static readonly ImmutableArray<AnimationId> _stalfosAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_BigShield_Left
	});

	private static readonly WalkerSpec _stalfosSpec = new WalkerSpec(_stalfosAnimMap, 16, Palette.Red, 32, ObjType.PlayerSwordShot);

	public override bool CanHoldRoomItem => true;

	public StalfosActor(Game game, int x, int y)
		: base(game, ObjType.Stalfos, _stalfosSpec, 128, x, y)
	{
	}

	public override void Update()
	{
		MoveIfNeeded();
		CheckCollisions();
		Animator.Advance();
		if (base.Game.World.Profile.Quest == 1)
		{
			TryShooting();
		}
	}
}
