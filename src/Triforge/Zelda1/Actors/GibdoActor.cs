using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class GibdoActor : StdWanderer
{
	private static readonly ImmutableArray<AnimationId> _gibdoAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up
	});

	private static readonly WalkerSpec _gibdoSpec = new WalkerSpec(_gibdoAnimMap, 16, Palette.Blue, 32);

	public override bool CanHoldRoomItem => true;

	public GibdoActor(Game game, int x, int y)
		: base(game, ObjType.Gibdo, _gibdoSpec, 128, x, y)
	{
	}
}
