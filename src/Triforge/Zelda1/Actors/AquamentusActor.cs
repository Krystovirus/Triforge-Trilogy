using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class AquamentusActor : Actor
{
	private const int AquamentusX = 176;

	private const int AquamentusY = 128;

	private static readonly DebugLog _traceLog = new DebugLog("AquamentusActor");

	private static readonly ImmutableArray<byte> _palette = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 10, 41, 48 });

	private int _distance;

	private readonly SpriteAnimator _animator;

	private readonly SpriteImage _mouthImage;

	private readonly int[] _fireballOffsets = new int[11];

	public override bool IsReoccuring => false;

	public AquamentusActor(Game game, int x = 176, int y = 128)
		: base(game, ObjType.Aquamentus, x, y)
	{
		InvincibilityMask = 226;
		base.Game.Sound.PlayEffect(SoundEffect.BossRoar1, true, 4);
		_animator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Right)
		{
			DurationFrames = 32,
			Time = 0
		};
		_mouthImage = new SpriteImage(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Down);
		Graphics.SetPaletteIndexed(Palette.SeaPal, _palette);
		Graphics.UpdatePalettes();
	}

	public override void Update()
	{
		if (!base.Game.World.HasItem(ItemSlot.Clock))
		{
			Move();
			TryShooting();
		}
		Animate();
		CheckCollisions();
		PlayBossHitSoundIfHit();
		PlayBossHitSoundIfDied();
		ShoveDirection = Direction.None;
		ShoveDistance = 0;
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(Palette.SeaPal);
		_animator.Draw(TileSheet.Boss, base.X, base.Y, palette);
		_mouthImage.Draw(TileSheet.Boss, base.X, base.Y, palette);
	}

	private void Move()
	{
		if (_distance == 0)
		{
			int num = Dice.Now.Next(16);
			_distance = num | 7;
			Facing = (Direction)((num & 1) + 1);
		}
		else if ((base.Game.FrameCounter & 7) == 0)
		{
			if (base.X < 136)
			{
				base.X = 136;
				Facing = Direction.Right;
				_distance = 7;
			}
			else if (base.X >= 200)
			{
				base.X = 199;
				Facing = Direction.Left;
				_distance = 7;
			}
			base.X += ((Facing == Direction.Right) ? 1 : (-1));
			_distance--;
		}
	}

	private void TryShooting()
	{
		if (base.ObjTimer == 0)
		{
			byte @byte = Dice.Now.GetByte();
			base.ObjTimer = (byte)(@byte | 0x70u);
			for (int i = 0; i < 3; i++)
			{
				ObjectSlot objectSlot = ShootFireball(ObjType.Fireball, base.X, base.Y);
				if (objectSlot >= ObjectSlot.Monster1)
				{
					ReadOnlySpan<int> readOnlySpan = ((ReadOnlySpan<int>)new int[] { 1, 0, -1 });
					_fireballOffsets[(int)objectSlot] = readOnlySpan[i];
					continue;
				}
				break;
			}
			return;
		}
		for (ObjectSlot objectSlot2 = ObjectSlot.Monster1; objectSlot2 < ObjectSlot.Buffer; objectSlot2++)
		{
			FireballProjectile @object = base.Game.World.GetObject<FireballProjectile>(objectSlot2);
			if (@object != null && (base.Game.FrameCounter & 1) != 1)
			{
				int num = _fireballOffsets[(int)objectSlot2];
				@object.Y += num;
			}
		}
	}

	private void Animate()
	{
		AnimationId id = ((base.ObjTimer < 32) ? AnimationId.LinkWalk_NoShield_Left : AnimationId.LinkWalk_NoShield_Down);
		_mouthImage.Animation = Graphics.GetAnimation(TileSheet.Boss, id);
		_animator.Advance();
	}
}
