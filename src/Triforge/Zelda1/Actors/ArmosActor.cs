using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class ArmosActor : ChaseWalkerActor
{
	private static readonly ImmutableArray<AnimationId> _armosAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_BigShield_Right,
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_LittleShield_Down,
		AnimationId.LinkWalk_LittleShield_Up
	});

	private static readonly WalkerSpec _armosSpec = new WalkerSpec(_armosAnimMap, 12, Palette.Red, 32);

	private int _state;

	public ArmosActor(Game game, int x, int y)
		: base(game, ObjType.Armos, _armosSpec, x, y)
	{
		Decoration = 0;
		Facing = Direction.Down;
		SetFacingAnimation();
		TileOffset = 3;
		CurrentSpeed = Dice.Now.GetRandom(32, 96);
	}

	public override void Update()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		if (_state == 0)
		{
			if (base.ObjTimer == 0)
			{
				_state++;
				base.Game.World.OnActivatedArmos(base.X, base.Y);
			}
			return;
		}
		UpdateNoAnimation();
		if (ShoveDirection == Direction.None)
		{
			Animator.Advance();
			CheckCollisions();
			if (Decoration != 0)
			{
				DeadDummyActor obj = new DeadDummyActor(base.Game, base.X, base.Y)
				{
					Decoration = Decoration
				};
				base.Game.World.SetObject(curObjectSlot, obj);
			}
		}
	}

	public override void Draw()
	{
		if (_state == 0)
		{
			if ((base.ObjTimer & 1) == 1)
			{
				base.Draw();
			}
		}
		else
		{
			base.Draw();
		}
	}
}
