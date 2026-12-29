using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class TektiteActor : JumperActor
{
	private static readonly ImmutableArray<AnimationId> _tektiteAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.SwordItem,
		AnimationId.SwordItem,
		AnimationId.SwordItem,
		AnimationId.SwordItem
	});

	private static readonly ImmutableArray<byte> _blueTektiteSpeeds = ImmutableCollectionsMarshal.AsImmutableArray(new byte[11]
	{
		0, 64, 64, 0, 0, 64, 64, 0, 0, 48,
		48
	});

	private static readonly ImmutableArray<byte> _redTektiteSpeeds = ImmutableCollectionsMarshal.AsImmutableArray(new byte[11]
	{
		0, 128, 128, 0, 0, 128, 128, 0, 0, 80,
		80
	});

	private static readonly JumperSpec _blueTektiteSpec = new JumperSpec(_tektiteAnimMap, 32, 1, Palette.Blue, -3, _blueTektiteSpeeds);

	private static readonly JumperSpec _redTektiteSpec = new JumperSpec(_tektiteAnimMap, 32, 1, Palette.Red, -4, _redTektiteSpeeds);

	private TektiteActor(Game game, ObjType type, JumperSpec spec, int x, int y)
		: base(game, type, spec, x, y)
	{
		if ((uint)(type - 13) > 1u)
		{
			throw new ArgumentOutOfRangeException("type", type, "Invalid type for TektiteActor.");
		}
	}

	public static TektiteActor Make(Game game, ActorColor color, int x, int y)
	{
		return color switch
		{
			ActorColor.Blue => new TektiteActor(game, ObjType.BlueTektite, _blueTektiteSpec, x, y), 
			ActorColor.Red => new TektiteActor(game, ObjType.RedTektite, _redTektiteSpec, x, y), 
			_ => throw new ArgumentOutOfRangeException("color", color, "Invalid color for TektiteActor."), 
		};
	}
}
