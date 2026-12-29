using System.Collections.Immutable;

namespace Triforge.Zelda1.Actors;

internal readonly record struct JumperSpec(ImmutableArray<AnimationId> AnimationMap, int AnimationTimer, int JumpFrame, Palette Palette, int Speed, ImmutableArray<byte> AccelMap);
