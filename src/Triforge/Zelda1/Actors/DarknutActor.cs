using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class DarknutActor : StdWanderer
{
	private static readonly ImmutableArray<AnimationId> _darknutAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.FleshItem,
		AnimationId.RecorderItem,
		AnimationId.LinkLiftHeavy,
		AnimationId.SwordItem
	});

	private static readonly WalkerSpec _redDarknutSpec = new WalkerSpec(_darknutAnimMap, 16, Palette.Red, 32);

	private static readonly WalkerSpec _blueDarknutSpec = new WalkerSpec(_darknutAnimMap, 16, Palette.Blue, 40);

	private DarknutActor(Game game, ObjType type, WalkerSpec spec, int x, int y)
		: base(game, type, spec, 128, x, y)
	{
		if ((uint)(type - 11) > 1u)
		{
			throw new ArgumentOutOfRangeException("type", type, "Invalid type for DarknutActor.");
		}
		InvincibilityMask = 246;
	}

	public static DarknutActor Make(Game game, ActorColor type, int x, int y)
	{
		return type switch
		{
			ActorColor.Red => new DarknutActor(game, ObjType.RedDarknut, _redDarknutSpec, x, y), 
			ActorColor.Blue => new DarknutActor(game, ObjType.BlueDarknut, _blueDarknutSpec, x, y), 
			_ => throw new ArgumentOutOfRangeException("type", type, "Invalid type for DarknutActor."), 
		};
	}

	public override void Update()
	{
		MoveIfNeeded();
		CheckCollisions();
		StunTimer = 0;
		Animator.Advance();
	}
}
