using System.Collections.Immutable;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal readonly record struct FlyerSpec(ImmutableArray<AnimationId> AnimationMap, TileSheet Sheet, Palette Palette, int Speed = 0);
