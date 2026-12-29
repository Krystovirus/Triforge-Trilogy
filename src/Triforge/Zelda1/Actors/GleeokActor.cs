using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class GleeokActor : Actor
{
	private const int GleeokX = 116;

	private const int GleeokY = 87;

	private const int MaxNecks = 4;

	private const int NormalAnimFrames = 68;

	private const int WrithingAnimFrames = 28;

	private const int TotalWrithingFrames = 49;

	private static readonly ImmutableArray<byte> _palette = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 42, 26, 12 });

	private readonly SpriteAnimator _animator;

	private int _writhingTimer;

	private readonly int _neckCount;

	private readonly GleeokNeck[] _necks = new GleeokNeck[4];

	public override bool IsReoccuring => false;

	private GleeokActor(Game game, ObjType type, int x, int y)
		: base(game, type, x, y)
	{
		_neckCount = (int)(type - 66 + 1);
		Decoration = 0;
		InvincibilityMask = 254;
		_animator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Right)
		{
			DurationFrames = 68,
			Time = 0
		};
		for (int i = 0; i < _neckCount; i++)
		{
			_necks[i] = new GleeokNeck(game, i);
		}
		Graphics.SetPaletteIndexed(Palette.SeaPal, _palette);
		Graphics.UpdatePalettes();
		base.Game.Sound.PlayEffect(SoundEffect.BossRoar1, true, 4);
	}

	public static GleeokActor Make(Game game, int headCount, int x = 116, int y = 87)
	{
		return new GleeokActor(game, headCount switch
		{
			1 => ObjType.Gleeok1, 
			2 => ObjType.Gleeok2, 
			3 => ObjType.Gleeok3, 
			4 => ObjType.Gleeok4, 
			_ => throw new ArgumentOutOfRangeException("headCount", headCount, "Invalid headCount."), 
		}, x, y);
	}

	public override void Update()
	{
		Animate();
		for (int i = 0; i < _neckCount; i++)
		{
			if (_necks[i].IsAlive())
			{
				if (base.Game.FrameCounter % 4 == i)
				{
					_necks[i].Update();
				}
				CheckNeckCollisions(i);
			}
		}
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(Palette.SeaPal);
		_animator.Draw(TileSheet.Boss, base.X, base.Y, palette);
		for (int i = 0; i < _neckCount; i++)
		{
			if (_necks[i].IsAlive())
			{
				_necks[i].Draw();
			}
		}
	}

	private void Animate()
	{
		_animator.Advance();
		if (_writhingTimer != 0)
		{
			_writhingTimer--;
			if (_writhingTimer == 0)
			{
				_animator.DurationFrames = 68;
				_animator.Time = 0;
			}
		}
	}

	private void CheckNeckCollisions(int index)
	{
		GleeokNeck gleeokNeck = _necks[index];
		int[] array = new int[2] { 0, 4 };
		int x = base.X;
		int y = base.Y;
		int num = 0;
		for (int i = 0; i < 2; i++)
		{
			int num2 = array[i];
			Point partLocation = gleeokNeck.GetPartLocation(num2);
			base.X = partLocation.X;
			base.Y = partLocation.Y;
			HP = (byte)gleeokNeck.HP;
			CheckCollisions();
			gleeokNeck.SetHP(HP);
			if (ShoveDirection != 0)
			{
				_writhingTimer = 49;
				_animator.DurationFrames = 28;
				_animator.Time = 0;
			}
			ShoveDirection = Direction.None;
			ShoveDistance = 0;
			if (num2 != 4)
			{
				Decoration = 0;
				continue;
			}
			PlayBossHitSoundIfHit();
			if (Decoration == 0)
			{
				continue;
			}
			gleeokNeck.SetDead();
			ObjectSlot slot = (ObjectSlot)(0 + index + 6);
			GleeokHeadActor obj = new GleeokHeadActor(base.Game, base.X, base.Y);
			base.Game.World.SetObject(slot, obj);
			int num3 = 0;
			for (int j = 0; j < _neckCount; j++)
			{
				if (_necks[j].IsAlive())
				{
					num3++;
				}
			}
			if (num3 == 0)
			{
				base.Game.Sound.PlayEffect(SoundEffect.BossHit);
				base.Game.Sound.StopEffect(StopEffect.AmbientInstance);
				num = 17;
				for (ObjectSlot objectSlot = ObjectSlot.Monster2; objectSlot < ObjectSlot.Monster11; objectSlot++)
				{
					base.Game.World.ClearObject(objectSlot);
				}
			}
		}
		base.Y = y;
		base.X = x;
		Decoration = (byte)num;
	}
}
