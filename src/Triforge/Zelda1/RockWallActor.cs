using System;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class RockWallActor : Actor
{
	public RockWallActor(Game game, int x, int y)
		: base(game, ObjType.RockWall, x, y)
	{
		Decoration = 0;
	}

	public override void Update()
	{
		for (int i = 15; i < 17; i++)
		{
			if (base.Game.World.GetObject((ObjectSlot)i) is BombActor { IsDeleted: false, BombState: BombState.Blasting } bombActor && Math.Abs(bombActor.X - base.X) < 16 && Math.Abs(bombActor.Y - base.Y) < 16)
			{
				base.Game.World.SetMobXY(base.X, base.Y, BlockObjType.MobCave);
				base.Game.World.TakeSecret();
				base.Game.Sound.PlayEffect(SoundEffect.Secret);
				base.Game.World.GetProfile().Statistics.OWBlocksBombed++;
				Delete();
				break;
			}
		}
	}

	public override void Draw()
	{
	}
}
