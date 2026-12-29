using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class BlueLeeverActor : DigWanderer
{
	private static readonly ImmutableArray<AnimationId> _leeverAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight,
		AnimationId.LinkLiftLight
	});

	private static readonly ImmutableArray<AnimationId> _leeverHalfAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up,
		AnimationId.LinkThrust_Up
	});

	private static readonly WalkerSpec _blueLeeverHiddenSpec = new WalkerSpec(null, 32, Palette.Blue, 8);

	private static readonly WalkerSpec _blueLeeverMoundSpec = new WalkerSpec(DigWanderer.MoundAnimMap, 22, Palette.Blue, 10);

	private static readonly WalkerSpec _blueLeeverHalfSpec = new WalkerSpec(_leeverHalfAnimMap, 2, Palette.Blue, 16);

	private static readonly WalkerSpec _blueLeeverFullSpec = new WalkerSpec(_leeverAnimMap, 10, Palette.Blue, 32);

	private static readonly ImmutableArray<WalkerSpec> _blueLeeverSpecs = ImmutableCollectionsMarshal.AsImmutableArray(new WalkerSpec[6] { _blueLeeverHiddenSpec, _blueLeeverMoundSpec, _blueLeeverHalfSpec, _blueLeeverFullSpec, _blueLeeverHalfSpec, _blueLeeverMoundSpec });

	private static readonly ImmutableArray<int> _blueLeeverStateTimes = ImmutableCollectionsMarshal.AsImmutableArray(new int[6] { 128, 32, 15, 255, 16, 96 });

	public BlueLeeverActor(Game game, int x, int y)
		: base(game, ObjType.BlueLeever, _blueLeeverSpecs, _blueLeeverStateTimes, x, y)
	{
		Decoration = 0;
		InitCommonStateTimer();
		InitCommonFacing();
		SetFacingAnimation();
	}
}
