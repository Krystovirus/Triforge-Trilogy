using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class BoulderActor : JumperActor
{
	private static readonly ImmutableArray<AnimationId> _boulderAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]);

	private static readonly ImmutableArray<byte> _boulderSpeeds = ImmutableCollectionsMarshal.AsImmutableArray(new byte[7] { 96, 96, 96, 96, 96, 96, 96 });

	private static readonly JumperSpec _boulderSpec = new JumperSpec(_boulderAnimMap, 12, -1, Palette.Red, -2, _boulderSpeeds);

	public BoulderActor(Game game, int x, int y)
		: base(game, ObjType.Boulder, _boulderSpec, x, y)
	{
	}
}
