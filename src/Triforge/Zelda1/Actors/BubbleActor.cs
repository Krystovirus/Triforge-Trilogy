using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class BubbleActor : WandererWalkerActor
{
	private static readonly ImmutableArray<AnimationId> _bubbleAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]);

	private static readonly WalkerSpec _bubbleSpec = new WalkerSpec(_bubbleAnimMap, 2, Palette.Blue, 64);

	public override bool CountsAsLiving => false;

	public BubbleActor(Game game, ObjType type, int x, int y)
		: base(game, type, _bubbleSpec, 64, x, y)
	{
		if ((uint)(type - 43) > 2u)
		{
			throw new ArgumentOutOfRangeException("type", type, "Invalid type for BubbleActor.");
		}
		InitCommonFacing();
		SetFacingAnimation();
	}

	public override void Update()
	{
		MoveIfNeeded();
		if ((bool)CheckPlayerCollision())
		{
			if (base.ObjType == ObjType.Bubble1)
			{
				base.Game.World.SetStunTimer(ObjectSlot.Boomerang, 16);
			}
			else
			{
				base.Game.World.SwordBlocked = base.ObjType == ObjType.Bubble3;
			}
		}
	}

	public override void Draw()
	{
		int num = 4;
		num = ((base.ObjType != ObjType.Bubble1) ? ((int)(num + (base.ObjType - 43))) : (num + base.Game.FrameCounter % 4));
		Animator.Draw(TileSheet.Npcs, base.X, base.Y, (Palette)num);
	}
}
