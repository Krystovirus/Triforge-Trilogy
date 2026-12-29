using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class PatraChildActor : Actor
{
	private static readonly ImmutableArray<byte> _patraEntryAngles = ImmutableCollectionsMarshal.AsImmutableArray(new byte[7] { 20, 16, 12, 8, 4, 0, 28 });

	private static readonly ImmutableArray<int> _shiftCounts = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 6, 5, 6, 6 });

	private static readonly ImmutableArray<byte> _sinCos = ImmutableCollectionsMarshal.AsImmutableArray(new byte[16]
	{
		0, 24, 48, 71, 90, 106, 118, 125, 128, 125,
		118, 106, 90, 71, 48, 24
	});

	private int _x;

	private int _y;

	private int _angleAccum;

	private readonly SpriteAnimator _animator;

	public override bool IsReoccuring => false;

	private PatraChildActor(Game game, ObjType type, int x, int y)
		: base(game, type, x, y)
	{
		InvincibilityMask = 254;
		Decoration = 0;
		base.ObjTimer = 0;
		_animator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_BigShield_Down)
		{
			DurationFrames = 4,
			Time = 0
		};
	}

	public static PatraChildActor Make(Game game, PatraType patraType, int x = 0, int y = 0)
	{
		return new PatraChildActor(game, patraType switch
		{
			PatraType.Circle => ObjType.PatraChild1, 
			PatraType.Spin => ObjType.PatraChild2, 
			_ => throw new ArgumentOutOfRangeException("patraType", patraType, "patraType unknown."), 
		}, x, y);
	}

	private static short ShiftMult(int mask, int addend, int shiftCount)
	{
		short num = 0;
		do
		{
			num <<= 1;
			mask <<= 1;
			if (((uint)mask & 0x100u) != 0)
			{
				num += (short)addend;
			}
			shiftCount--;
		}
		while (shiftCount != 0);
		return num;
	}

	public override void Update()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		if (PatraActor.PatraState[(int)curObjectSlot] == 0)
		{
			UpdateStart();
			return;
		}
		UpdateTurn();
		_animator.Advance();
		if (PatraActor.PatraState[0] != 0)
		{
			CheckCollisions();
			if (Decoration != 0)
			{
				DeadDummyActor obj = new DeadDummyActor(base.Game, base.X, base.Y);
				base.Game.World.SetObject(curObjectSlot, obj);
			}
		}
	}

	public override void Draw()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		if (PatraActor.PatraState[(int)curObjectSlot] != 0)
		{
			Palette palette = CalcPalette(Palette.Red);
			_animator.Draw(TileSheet.Boss, base.X, base.Y, palette);
		}
	}

	private void UpdateStart()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		if (curObjectSlot != ObjectSlot.Monster2)
		{
			if (PatraActor.PatraState[1] == 0)
			{
				return;
			}
			ObjectSlot index = curObjectSlot - 2;
			if (PatraActor.PatraAngle[1] != _patraEntryAngles[(int)index])
			{
				return;
			}
		}
		PatraActor patraActor = base.Game.World.GetObject<PatraActor>(ObjectSlot.Monster1) ?? throw new Exception();
		int num = ((base.ObjType == ObjType.PatraChild1) ? 44 : 24);
		if (curObjectSlot == ObjectSlot.Monster9)
		{
			PatraActor.PatraState[0] = 1;
		}
		PatraActor.PatraState[(int)curObjectSlot] = 1;
		PatraActor.PatraAngle[(int)curObjectSlot] = 24;
		_x = patraActor.X << 8;
		_y = patraActor.Y - num << 8;
		base.X = _x >> 8;
		base.Y = _y >> 8;
	}

	private void UpdateTurn()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		PatraActor patraActor = base.Game.World.GetObject<PatraActor>(ObjectSlot.Monster1) ?? throw new Exception();
		_x += patraActor.GetXMove() << 8;
		_y += patraActor.GetYMove() << 8;
		int num = ((base.ObjType == ObjType.PatraChild1) ? 112 : 96);
		short num2 = (short)((PatraActor.PatraAngle[(int)curObjectSlot] << 8) | _angleAccum);
		num2 -= (short)num;
		_angleAccum = num2 & 0xFF;
		PatraActor.PatraAngle[(int)curObjectSlot] = (num2 >> 8) & 0x1F;
		int maneuverState = patraActor.GetManeuverState();
		int num3;
		int shiftCount;
		if (base.ObjType == ObjType.PatraChild1)
		{
			num3 = _shiftCounts[maneuverState];
			shiftCount = _shiftCounts[maneuverState + 2];
		}
		else
		{
			num3 = _shiftCounts[maneuverState + 1];
			shiftCount = num3;
		}
		maneuverState = PatraActor.PatraAngle[(int)curObjectSlot] & 0xF;
		short num4 = ShiftMult(_sinCos[maneuverState], 32, shiftCount);
		if ((PatraActor.PatraAngle[(int)curObjectSlot] & 0x18) < 16)
		{
			_x += num4;
		}
		else
		{
			_x -= num4;
		}
		maneuverState = (PatraActor.PatraAngle[(int)curObjectSlot] + 8) & 0xF;
		num4 = ShiftMult(_sinCos[maneuverState], 32, num3);
		if (((PatraActor.PatraAngle[(int)curObjectSlot] - 8) & 0x18) < 16)
		{
			_y += num4;
		}
		else
		{
			_y -= num4;
		}
		base.X = _x >> 8;
		base.Y = _y >> 8;
	}
}
