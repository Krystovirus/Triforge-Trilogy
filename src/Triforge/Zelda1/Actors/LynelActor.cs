using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class LynelActor : StdChaseWalker
{
	private static readonly ImmutableArray<AnimationId> _lynelAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.FleshItem,
		AnimationId.RecorderItem,
		AnimationId.CandleItem,
		AnimationId.ArrowItem
	});

	private static readonly WalkerSpec _blueLynelSpec = new WalkerSpec(_lynelAnimMap, 12, Palette.Blue, 32, ObjType.PlayerSwordShot);

	private static readonly WalkerSpec _redLynelSpec = new WalkerSpec(_lynelAnimMap, 12, Palette.Red, 32, ObjType.PlayerSwordShot);

	private LynelActor(Game game, ObjType type, WalkerSpec spec, int x, int y)
		: base(game, type, spec, x, y)
	{
		if ((uint)(type - 1) > 1u)
		{
			throw new ArgumentOutOfRangeException("type", type, "Invalid type for LynelActor.");
		}
	}

	public static LynelActor Make(Game game, ActorColor color, int x, int y)
	{
		return color switch
		{
			ActorColor.Blue => new LynelActor(game, ObjType.BlueLynel, _blueLynelSpec, x, y), 
			ActorColor.Red => new LynelActor(game, ObjType.RedLynel, _redLynelSpec, x, y), 
			_ => throw new ArgumentOutOfRangeException("color", color, "Invalid color for LynelActor."), 
		};
	}
}
