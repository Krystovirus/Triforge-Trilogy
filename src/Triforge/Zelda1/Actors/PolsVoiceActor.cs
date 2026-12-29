using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class PolsVoiceActor : Actor
{
	private static readonly ImmutableArray<int> _polsVoiceXSpeeds = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 1, -1, 0, 0 });

	private static readonly ImmutableArray<int> _polsVoiceYSpeeds = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 0, 0, 1, -1 });

	private static readonly ImmutableArray<int> _polsVoiceJumpSpeeds = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { -3, -3, -1, -4 });

	private static readonly ImmutableArray<int> _polsVoiceJumpLimits = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 0, 0, 32, -32 });

	private int _curSpeed;

	private int _accelStep;

	private int _state;

	private int _stateTimer;

	private int _targetY;

	private readonly SpriteAnimator _animator;

	public PolsVoiceActor(Game game, int x, int y)
		: base(game, ObjType.PolsVoice, x, y)
	{
		InitCommonFacing();
		_animator = new SpriteAnimator(TileSheet.Npcs, AnimationId.LinkThrust_Down)
		{
			DurationFrames = 16,
			Time = 0
		};
	}

	public override void Update()
	{
		if (!base.IsStunned && (base.Game.FrameCounter & 1) == 0)
		{
			Move();
		}
		_animator.Advance();
		InvincibilityMask = 254;
		CheckCollisions();
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(Palette.Player);
		_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette);
	}

	private void Move()
	{
		UpdateX();
		if (!UpdateY())
		{
			return;
		}
		int x = base.X;
		int y = base.Y;
		TileCollision tileCollision = base.Game.World.CollidesWithTileStill(x, y);
		if (!tileCollision.Collides)
		{
			x += 14;
			y += 6;
			tileCollision = base.Game.World.CollidesWithTileStill(x, y);
			if (!tileCollision.Collides)
			{
				return;
			}
		}
		if (World.CollidesWall(tileCollision.TileBehavior))
		{
			Facing = Facing.GetOppositeDirection();
			if (Facing.IsHorizontal())
			{
				UpdateX();
				UpdateX();
			}
		}
		else
		{
			SetupJump();
		}
	}

	private void UpdateX()
	{
		int ordinal = Facing.GetOrdinal();
		base.X += _polsVoiceXSpeeds[ordinal];
	}

	private bool UpdateY()
	{
		if (_state != 1)
		{
			return UpdateWalkY();
		}
		return UpdateJumpY();
	}

	private bool UpdateJumpY()
	{
		_accelStep += 56;
		int num = _accelStep >> 8;
		_accelStep &= 255;
		_curSpeed += num;
		base.Y += _curSpeed;
		if (_curSpeed >= 0 && base.Y >= _targetY)
		{
			_state = 0;
			_curSpeed = 0;
			_accelStep = 0;
			byte @byte = Dice.Now.GetByte();
			Facing = (@byte & 3).GetOrdDirection();
			_stateTimer = (@byte & 0x40) + 48;
			base.X = (base.X + 8) & 0xF0;
			base.Y = (base.Y + 8) & 0xF0;
			base.Y -= 3;
		}
		return true;
	}

	private bool UpdateWalkY()
	{
		if (_stateTimer == 0)
		{
			SetupJump();
			return false;
		}
		_stateTimer--;
		int ordinal = Facing.GetOrdinal();
		base.Y += _polsVoiceYSpeeds[ordinal];
		return true;
	}

	private void SetupJump()
	{
		if (_state == 0)
		{
			int y = base.Y;
			int num = ((y < 120) ? 2 : ((y < 168) ? Facing.GetOrdinal() : 3));
			int num2 = num;
			_curSpeed = _polsVoiceJumpSpeeds[num2];
			_targetY = base.Y + _polsVoiceJumpLimits[num2];
			Facing = num2.GetOrdDirection();
			_state = 1;
		}
	}
}
