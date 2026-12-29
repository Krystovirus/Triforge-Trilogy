using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class GleeokHeadActor : FlyingActor
{
	private static readonly ImmutableArray<AnimationId> _gleeokHeadAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_NoShield_Up,
		AnimationId.LinkWalk_NoShield_Up,
		AnimationId.LinkWalk_NoShield_Up,
		AnimationId.LinkWalk_NoShield_Up
	});

	private static readonly FlyerSpec _gleeokHeadSpec = new FlyerSpec(_gleeokHeadAnimMap, TileSheet.Boss, Palette.Red, 224);

	public override bool IsReoccuring => false;

	public GleeokHeadActor(Game game, int x, int y)
		: base(game, ObjType.GleeokHead, _gleeokHeadSpec, x, y)
	{
		Facing = Dice.Now.GetDirection8();
		CurSpeed = 191;
		InvincibilityMask = byte.MaxValue;
	}

	public override void Update()
	{
		UpdateStateAndMove();
		if (Dice.Now.GetByte() < 32 && (MoveCounter & 1) == 0 && !base.Game.World.HasObject(ObjectSlot.Monster11))
		{
			ShootFireball(ObjType.Fireball2, base.X, base.Y);
		}
		CheckCollisions();
		Decoration = 0;
		ShoveDirection = Direction.None;
		ShoveDistance = 0;
		InvincibilityTimer = 0;
	}

	protected override void UpdateFullSpeedImpl()
	{
		FlyingActorState flyingActorState = FlyingActorState.Chase;
		if (Dice.Now.GetByte() >= 208)
		{
			flyingActorState++;
		}
		GoToState(flyingActorState, 6);
	}
}
