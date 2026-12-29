using System;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class GohmaActor : Actor
{
	private const int GohmaX = 128;

	private const int GohmaY = 112;

	private readonly SpriteAnimator _animator;

	private readonly SpriteAnimator _leftAnimator;

	private readonly SpriteAnimator _rightAnimator;

	private bool _changeFacing = true;

	private short _speedAccum;

	private int _distance;

	private int _sprints;

	private int _startOpenEyeTimer;

	private int _eyeOpenTimer;

	private int _eyeClosedTimer;

	private int _shootTimer = 1;

	private int _frame;

	private int _curCheckPart;

	public override bool IsReoccuring => false;

	private GohmaActor(Game game, ObjType type, int x = 128, int y = 112)
		: base(game, type, x, y)
	{
		Decoration = 0;
		InvincibilityMask = 251;
		_animator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkThrust_Down)
		{
			DurationFrames = 1,
			Time = 0
		};
		_leftAnimator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_BigShield_Left)
		{
			DurationFrames = 32,
			Time = 0
		};
		_rightAnimator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_BigShield_Down)
		{
			DurationFrames = 32,
			Time = 0
		};
	}

	public static GohmaActor Make(Game game, ActorColor color, int x = 128, int y = 112)
	{
		return color switch
		{
			ActorColor.Red => new GohmaActor(game, ObjType.RedGohma, x, y), 
			ActorColor.Blue => new GohmaActor(game, ObjType.BlueGohma, x, y), 
			_ => throw new ArgumentOutOfRangeException("color", color, "Invalid color for GohmaActor."), 
		};
	}

	public int GetCurrentCheckPart()
	{
		return _curCheckPart;
	}

	public int GetEyeFrame()
	{
		return _frame;
	}

	public override void Update()
	{
		if (_changeFacing)
		{
			ChangeFacing();
		}
		else
		{
			Move();
		}
		AnimateEye();
		TryShooting();
		CheckGohmaCollisions();
		_leftAnimator.Advance();
		_rightAnimator.Advance();
	}

	public override void Draw()
	{
		Palette wantedPalette = ((base.ObjType == ObjType.BlueGohma) ? Palette.Blue : Palette.Red);
		wantedPalette = CalcPalette(wantedPalette);
		_animator.DrawFrame(TileSheet.Boss, base.X, base.Y, wantedPalette, _frame);
		_leftAnimator.Draw(TileSheet.Boss, base.X - 16, base.Y, wantedPalette);
		_rightAnimator.Draw(TileSheet.Boss, base.X + 16, base.Y, wantedPalette);
	}

	private void ChangeFacing()
	{
		int num = 1;
		byte @byte = Dice.Now.GetByte();
		if (@byte < 176)
		{
			num <<= 1;
			if (@byte < 96)
			{
				num <<= 1;
			}
		}
		Facing = (Direction)num;
		_changeFacing = false;
	}

	private void Move()
	{
		_speedAccum &= 255;
		_speedAccum += 128;
		if (_speedAccum < 256)
		{
			return;
		}
		_distance++;
		MoveSimple(Facing, 1);
		if (_distance == 32)
		{
			_distance = 0;
			Facing = Facing.GetOppositeDirection();
			_sprints++;
			if ((_sprints & 1) == 0)
			{
				_changeFacing = true;
			}
		}
	}

	private void AnimateEye()
	{
		if (_startOpenEyeTimer == 0)
		{
			_eyeOpenTimer = 128;
			_startOpenEyeTimer = 0xC0 | Dice.Now.GetByte();
		}
		if ((base.Game.FrameCounter & 1) == 1)
		{
			_startOpenEyeTimer--;
		}
		if (_eyeOpenTimer == 0)
		{
			_eyeClosedTimer++;
			if (_eyeClosedTimer == 8)
			{
				_eyeClosedTimer = 0;
				_frame = (_frame & 1) ^ 1;
			}
			return;
		}
		int eyeOpenTimer = _eyeOpenTimer;
		_eyeOpenTimer--;
		_frame = 2;
		if (eyeOpenTimer < 112 && eyeOpenTimer >= 16)
		{
			_frame++;
		}
	}

	private void TryShooting()
	{
		_shootTimer--;
		if (_shootTimer == 0)
		{
			_shootTimer = 65;
			ShootFireball(ObjType.Fireball2, base.X, base.Y);
		}
	}

	private void CheckGohmaCollisions()
	{
		int x = base.X;
		base.X -= 16;
		for (int num = 5; num > 0; num--)
		{
			_curCheckPart = num;
			CheckCollisions();
			base.X += 8;
		}
		base.X = x;
	}
}
