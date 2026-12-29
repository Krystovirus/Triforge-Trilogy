using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.Actors;

internal sealed class GelActor : WandererWalkerActor
{
	private static readonly ImmutableArray<byte> _gelWaitTimes = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 8, 24, 40, 56 });

	private static readonly ImmutableArray<AnimationId> _gelAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_NoShield_Left,
		AnimationId.LinkWalk_NoShield_Left,
		AnimationId.LinkWalk_NoShield_Left,
		AnimationId.LinkWalk_NoShield_Left
	});

	private static readonly WalkerSpec _gelSpec = new WalkerSpec(_gelAnimMap, 4, Palette.SeaPal, 64);

	private int _state;

	public GelActor(Game game, ObjType type, int x, int y, Direction dir, byte fraction)
		: base(game, type, _gelSpec, 32, x, y)
	{
		if ((uint)(type - 20) > 1u)
		{
			throw new ArgumentOutOfRangeException("type", type, "Invalid type for GelActor.");
		}
		Facing = dir;
		if (type == ObjType.Gel)
		{
			_state = 2;
		}
		else
		{
			Fraction = fraction;
		}
		InitCommonFacing();
		SetFacingAnimation();
	}

	public override void Update()
	{
		switch (_state)
		{
		case 0:
			base.ObjTimer = 5;
			_state = 1;
			break;
		case 1:
			UpdateShove();
			break;
		case 2:
			UpdateWander();
			break;
		}
		CheckCollisions();
		Animator.Advance();
	}

	private void UpdateShove()
	{
		if (base.ObjTimer == 0 || !TryBigShove())
		{
			base.X = (base.X + 8) & 0xF0;
			base.Y = (base.Y + 8) & 0xF0;
			base.Y |= 13;
			TileOffset = 0;
			_state = 2;
		}
	}

	private void UpdateWander()
	{
		if (base.ObjTimer < 5)
		{
			Move();
			if (base.ObjTimer == 0 && TileOffset == 0)
			{
				int index = Dice.Now.Next(4);
				base.ObjTimer = _gelWaitTimes[index];
			}
		}
	}
}
