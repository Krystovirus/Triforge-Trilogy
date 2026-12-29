using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class GoriyaActor : ChaseWalkerActor, IThrower
{
	private static readonly ImmutableArray<AnimationId> _goriyaAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkThrust_Right,
		AnimationId.LinkThrust_Left,
		AnimationId.LinkWalk_BigShield_Down,
		AnimationId.LinkWalk_BigShield_Up
	});

	private static readonly WalkerSpec _blueGoriyaSpec = new WalkerSpec(_goriyaAnimMap, 12, Palette.Blue, 32);

	private static readonly WalkerSpec _redGoriyaSpec = new WalkerSpec(_goriyaAnimMap, 12, Palette.Red, 32);

	private Actor? _shotRef;

	private GoriyaActor(Game game, ObjType type, WalkerSpec spec, int x, int y)
		: base(game, type, spec, x, y)
	{
		InitCommonFacing();
		SetFacingAnimation();
	}

	public static GoriyaActor Make(Game game, ActorColor color, int x, int y)
	{
		return color switch
		{
			ActorColor.Blue => new GoriyaActor(game, ObjType.BlueGoriya, _blueGoriyaSpec, x, y), 
			ActorColor.Red => new GoriyaActor(game, ObjType.RedGoriya, _redGoriyaSpec, x, y), 
			_ => throw new ArgumentOutOfRangeException("color", color, "Invalid color for GoriyaActor."), 
		};
	}

	public void Catch()
	{
		_shotRef = null;
		byte @byte = Dice.Now.GetByte();
		int num = ((@byte < 48) ? 48 : ((@byte >= 112) ? 112 : 80));
		int num2 = num;
		base.ObjTimer = (byte)num2;
	}

	public override void Update()
	{
		Animator.Advance();
		if (_shotRef == null)
		{
			ObjMove(CurrentSpeed);
			if (ShoveDirection == Direction.None)
			{
				TargetPlayer();
				TryThrowingBoomerang();
			}
		}
	}

	private void TryThrowingBoomerang()
	{
		if (base.ObjTimer != 0)
		{
			return;
		}
		if (base.ObjType == ObjType.RedGoriya)
		{
			byte @byte = Dice.Now.GetByte();
			if (@byte != 35 && @byte != 119)
			{
				return;
			}
		}
		if (!base.Game.World.HasItem(ItemSlot.Clock))
		{
			ObjectSlot objectSlot = Shoot(ObjType.Boomerang);
			if (objectSlot != ObjectSlot.NoneFound)
			{
				WantToShoot = false;
				_shotRef = base.Game.World.GetObject(objectSlot);
				base.ObjTimer = (byte)Dice.Now.Next(64);
			}
		}
	}
}
