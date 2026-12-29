using System;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal sealed class TreeActor : Actor
{
	public TreeActor(Game game, int x, int y)
		: base(game, ObjType.Tree, x, y)
	{
		Decoration = 0;
	}

	public override void Update()
	{
		for (int i = 17; i < 19; i++)
		{
			FireActor @object = base.Game.World.GetObject<FireActor>((ObjectSlot)i);
			if (@object != null && !@object.IsDeleted && @object.State == FireState.Standing && @object.ObjTimer == 2 && Math.Abs(@object.X - base.X) < 16 && Math.Abs(@object.Y - base.Y) < 16)
			{
				base.Game.World.SetMobXY(base.X, base.Y, BlockObjType.MobStairs);
				base.Game.World.TakeSecret();
				base.Game.Sound.PlayEffect(SoundEffect.Secret);
				base.Game.World.GetProfile().Statistics.TreesBurned++;
				Delete();
				break;
			}
		}
	}

	public override void Draw()
	{
	}
}
