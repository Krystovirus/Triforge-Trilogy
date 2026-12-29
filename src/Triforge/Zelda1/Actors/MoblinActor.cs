using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class MoblinActor : StdWanderer
{
	private static readonly ImmutableArray<AnimationId> _moblinAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.Spark,
		AnimationId.Slash,
		AnimationId.BottleItem,
		AnimationId.BookItem
	});

	private static readonly WalkerSpec _blueMoblinSpec = new WalkerSpec(_moblinAnimMap, 12, Palette.SeaPal, 32, ObjType.FriendlyMoblin);

	private static readonly WalkerSpec _redMoblinSpec = new WalkerSpec(_moblinAnimMap, 12, Palette.Red, 32, ObjType.FriendlyMoblin);

	private MoblinActor(Game game, ObjType type, WalkerSpec spec, int x, int y)
		: base(game, type, spec, 160, x, y)
	{
		if ((uint)(type - 3) > 1u)
		{
			throw new ArgumentOutOfRangeException("type", type, "Invalid type for MoblinActor.");
		}
	}

	public static MoblinActor Make(Game game, ActorColor color, int x, int y)
	{
		return color switch
		{
			ActorColor.Blue => new MoblinActor(game, ObjType.BlueMoblin, _blueMoblinSpec, x, y), 
			ActorColor.Red => new MoblinActor(game, ObjType.RedMoblin, _redMoblinSpec, x, y), 
			_ => throw new ArgumentOutOfRangeException("color", color, "Invalid color for MoblinActor."), 
		};
	}
}
