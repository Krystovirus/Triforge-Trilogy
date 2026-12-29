using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class OctorokActor : DelayedWanderer
{
	public const ObjType ShotFromOctorock = ObjType.FlyingRock;

	private static readonly ImmutableArray<AnimationId> _octorockAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkThrust_Left,
		AnimationId.LinkWalk_BigShield_Up,
		AnimationId.LinkWalk_BigShield_Down,
		AnimationId.LinkThrust_Right
	});

	private static readonly WalkerSpec _blueSlowOctorockSpec = new WalkerSpec(_octorockAnimMap, 12, Palette.Blue, 32, ObjType.FlyingRock);

	private static readonly WalkerSpec _blueFastOctorockSpec = new WalkerSpec(_octorockAnimMap, 12, Palette.Blue, 64, ObjType.FlyingRock);

	private static readonly WalkerSpec _redSlowOctorockSpec = new WalkerSpec(_octorockAnimMap, 12, Palette.Red, 32, ObjType.FlyingRock);

	private static readonly WalkerSpec _redFastOctorockSpec = new WalkerSpec(_octorockAnimMap, 12, Palette.Red, 64, ObjType.FlyingRock);

	private OctorokActor(Game game, ObjType type, WalkerSpec spec, int turnRate, int x, int y)
		: base(game, type, spec, turnRate, x, y)
	{
	}

	public static OctorokActor Make(Game game, ActorColor color, bool isFast, int x, int y)
	{
		switch (color)
		{
		case ActorColor.Blue:
			if (!isFast)
			{
				return new OctorokActor(game, ObjType.BlueSlowOctorock, _blueSlowOctorockSpec, 160, x, y);
			}
			return new OctorokActor(game, ObjType.BlueFastOctorock, _blueFastOctorockSpec, 160, x, y);
		case ActorColor.Red:
			if (!isFast)
			{
				return new OctorokActor(game, ObjType.RedSlowOctorock, _redSlowOctorockSpec, 112, x, y);
			}
			return new OctorokActor(game, ObjType.RedFastOctorock, _redFastOctorockSpec, 112, x, y);
		default:
			throw new ArgumentOutOfRangeException("color", color, "Invalid color for OctorokActor.");
		}
	}
}
