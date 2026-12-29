using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class ZoraActor : DigWanderer
{
	private static readonly ImmutableArray<AnimationId> _zoraAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.BombItem,
		AnimationId.BombItem,
		AnimationId.BombItem,
		AnimationId.BoomerangItem
	});

	private static readonly WalkerSpec _zoraHiddenSpec = new WalkerSpec(null, 32, Palette.SeaPal);

	private static readonly WalkerSpec _zoraMoundSpec = new WalkerSpec(DigWanderer.MoundAnimMap, 22, Palette.SeaPal);

	private static readonly WalkerSpec _zoraHalfSpec = new WalkerSpec(_zoraAnimMap, 2, Palette.SeaPal);

	private static readonly WalkerSpec _zoraFullSpec = new WalkerSpec(_zoraAnimMap, 10, Palette.SeaPal);

	private static readonly ImmutableArray<WalkerSpec> _zoraSpecs = ImmutableCollectionsMarshal.AsImmutableArray(new WalkerSpec[6] { _zoraHiddenSpec, _zoraMoundSpec, _zoraHalfSpec, _zoraFullSpec, _zoraHalfSpec, _zoraMoundSpec });

	private static readonly ImmutableArray<int> _zoraStateTimes = ImmutableCollectionsMarshal.AsImmutableArray(new int[6] { 2, 32, 15, 34, 16, 96 });

	public ZoraActor(Game game, int x, int y)
		: base(game, ObjType.Zora, _zoraSpecs, _zoraStateTimes, x, y)
	{
		base.ObjTimer = (byte)StateTimes[0];
		Decoration = 0;
	}

	public override void Update()
	{
		if (base.Game.World.HasItem(ItemSlot.Clock))
		{
			return;
		}
		UpdateDig();
		if (State == 0)
		{
			if (base.ObjTimer == 1)
			{
				Link link = base.Game.Link;
				Cell randomWaterTile = base.Game.World.GetRandomWaterTile();
				base.X = randomWaterTile.Col * 8;
				base.Y = randomWaterTile.Row * 8 - 3;
				Facing = ((link.Y >= base.Y) ? Direction.Down : Direction.Up);
			}
		}
		else if (State == 3 && base.ObjTimer == 32)
		{
			ShootFireball(ObjType.Fireball, base.X, base.Y);
		}
	}
}
