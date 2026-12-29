using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class ManhandlaActor : Actor
{
	private const ObjectSlot ManhandlaCenterBodySlot = ObjectSlot.Monster5;

	private static readonly ImmutableArray<AnimationId> _manhandlaAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[5]
	{
		AnimationId.LinkWalk_LittleShield_Down,
		AnimationId.LinkWalk_LittleShield_Up,
		AnimationId.LinkWalk_LittleShield_Right,
		AnimationId.LinkWalk_LittleShield_Left,
		AnimationId.LinkWalk_BigShield_Right
	});

	private static readonly ImmutableArray<int> _xOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[5] { 0, 0, -16, 16, 0 });

	private static readonly ImmutableArray<int> _yOffsets = ImmutableCollectionsMarshal.AsImmutableArray(new int[5] { -16, 16, 0, 0, 0 });

	private readonly SpriteAnimator _animator;

	private readonly ManhandlaParent _parent;

	private ushort _curSpeedFix;

	private ushort _speedAccum;

	private ushort _frameAccum;

	private int _frame;

	private int _oldFrame;

	public override bool IsReoccuring => false;

	private ManhandlaActor(Game game, ManhandlaParent parent, int index, int x, int y, Direction facing)
		: base(game, ObjType.Manhandla, x, y)
	{
		_parent = parent;
		_curSpeedFix = 128;
		InvincibilityMask = 226;
		Decoration = 0;
		Facing = facing;
		_animator = new SpriteAnimator(TileSheet.Boss, _manhandlaAnimMap[index])
		{
			DurationFrames = 1,
			Time = 0
		};
	}

	public static ManhandlaActor Make(Game game, int x, int y)
	{
		Direction direction = Dice.Now.GetDirection8();
		game.Sound.PlayEffect(SoundEffect.BossRoar3, true, 4);
		ManhandlaParent manhandlaParent = new ManhandlaParent();
		for (int i = 0; i < 5; i++)
		{
			int x2 = x + _xOffsets[i];
			int y2 = y + _yOffsets[i];
			ManhandlaActor manhandlaActor = new ManhandlaActor(game, manhandlaParent, i, x2, y2, direction);
			manhandlaParent.Parts.Add(manhandlaActor);
			game.World.SetObject((ObjectSlot)i, manhandlaActor);
		}
		return game.World.GetObject<ManhandlaActor>(ObjectSlot.Monster1) ?? throw new Exception();
	}

	private IEnumerable<ManhandlaActor> GetManhandlas(bool excludeCenter = false)
	{
		for (ObjectSlot slot = ObjectSlot.Monster1; slot <= ObjectSlot.Monster5; slot++)
		{
			if (!excludeCenter || slot != ObjectSlot.Monster5)
			{
				ManhandlaActor obj = base.Game.World.GetObject<ManhandlaActor>(slot);
				if (obj != null)
					yield return obj;
			}
		}
	}

	private void SetPartFacings(Direction dir)
	{
		foreach (ManhandlaActor manhandla in GetManhandlas())
		{
			manhandla.Facing = dir;
		}
	}

	public override void Update()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		if (curObjectSlot == ObjectSlot.Monster5)
		{
			UpdateBody();
			_parent.FacingAtFrameBegin = Facing;
		}
		Move();
		CheckManhandlaCollisions();
		if (Facing != _parent.FacingAtFrameBegin)
		{
			_parent.BounceDir = Facing;
		}
		_frame = (_frameAccum & 0x10) >> 4;
		if (curObjectSlot != ObjectSlot.Monster5)
		{
			TryShooting();
		}
	}

	public override void Draw()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		Palette palette = CalcPalette(Palette.Blue);
		if (curObjectSlot == ObjectSlot.Monster5)
		{
			_animator.Draw(TileSheet.Boss, base.X, base.Y, palette);
		}
		else
		{
			_animator.DrawFrame(TileSheet.Boss, base.X, base.Y, palette, _frame);
		}
	}

	private void UpdateBody()
	{
		if (_parent.PartsDied != 0)
		{
			foreach (ManhandlaActor manhandla in GetManhandlas())
			{
				manhandla._curSpeedFix += 128;
			}
			_parent.PartsDied = 0;
		}
		if (_parent.BounceDir != 0)
		{
			SetPartFacings(_parent.BounceDir);
			_parent.BounceDir = Direction.None;
		}
		if (base.ObjTimer == 0)
		{
			base.ObjTimer = 16;
			int num = Dice.Now.Next(2);
			Facing = ((num == 0) ? Actor.TurnRandomly8(Facing) : TurnTowardsPlayer8(base.X, base.Y, Facing));
			SetPartFacings(Facing);
		}
	}

	private void Move()
	{
		_speedAccum &= 255;
		_speedAccum += (ushort)(_curSpeedFix & 0xFFE0);
		int num = _speedAccum >> 8;
		MoveSimple8(Facing, num);
		_frameAccum += (ushort)(Dice.Now.Next(4) + num);
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			Facing = Facing.GetOppositeDir8();
		}
	}

	private void TryShooting()
	{
		if (_frame != _oldFrame)
		{
			_oldFrame = _frame;
			if (_frame == 0 && Dice.Now.GetByte() >= 224 && base.Game.World.GetObject(ObjectSlot.Monster7) == null)
			{
				ShootFireball(ObjType.Fireball2, base.X, base.Y);
			}
		}
	}

	private void CheckManhandlaCollisions()
	{
		ObjectSlot curObjectSlot = base.Game.World.CurObjectSlot;
		Direction facing = Facing;
		byte objTimer = base.ObjTimer;
		CheckCollisions();
		base.ObjTimer = objTimer;
		Facing = facing;
		if (curObjectSlot == ObjectSlot.Monster5)
		{
			InvincibilityTimer = 0;
		}
		PlayBossHitSoundIfHit();
		if (Decoration == 0)
		{
			return;
		}
		ShoveDirection = Direction.None;
		ShoveDistance = 0;
		if (curObjectSlot == ObjectSlot.Monster5)
		{
			Decoration = 0;
			return;
		}
		int num = GetManhandlas(true).Count();
		DeadDummyActor obj = new DeadDummyActor(base.Game, base.X, base.Y)
		{
			Decoration = Decoration
		};
		if (num > 1)
		{
			base.Game.World.SetObject(curObjectSlot, obj);
		}
		else
		{
			base.Game.Sound.PlayEffect(SoundEffect.BossHit);
			base.Game.Sound.StopEffect(StopEffect.AmbientInstance);
			base.Game.World.SetObject(ObjectSlot.Monster5, obj);
		}
		_parent.PartsDied++;
	}

	public static void ClearRoomData()
	{
	}
}
