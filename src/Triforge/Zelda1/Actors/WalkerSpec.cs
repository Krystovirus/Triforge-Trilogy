using System.Collections.Immutable;

namespace Triforge.Zelda1.Actors;

internal readonly record struct WalkerSpec(ImmutableArray<AnimationId>? AnimationMap, int AnimationTime, Palette Palette, int Speed = 0, ObjType ShotType = ObjType.None);
