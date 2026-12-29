using System;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class PondFairyActor : Actor
{
	private enum PondFairyState
	{
		Idle,
		Healing,
		Healed
	}

	private const int PondFairyX = 120;

	private const int PondFairyY = 125;

	private const int PondFairyLineX1 = 112;

	private const int PondFairyLineX2 = 128;

	private const int PondFairyLineY = 173;

	private const int PondFairyRingCenterX = 128;

	private const int PondFairyRingCenterY = 152;

	private readonly byte[] _heartState = new byte[8];

	private readonly byte[] _heartAngle = new byte[8];

	private PondFairyState _pondFairyState;

	private readonly SpriteAnimator _animator;

	public PondFairyActor(Game game, int x = 120, int y = 125)
		: base(game, ObjType.PondFairy, x, y)
	{
		_animator = new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Fairy)
		{
			Time = 0,
			DurationFrames = 8
		};
		base.Game.Sound.PlayEffect(SoundEffect.Item);
	}

	public override void Update()
	{
		_animator.Advance();
		switch (_pondFairyState)
		{
		case PondFairyState.Idle:
			UpdateIdle();
			break;
		case PondFairyState.Healing:
			UpdateHealing();
			break;
		}
	}

	private void UpdateIdle()
	{
		Link link = base.Game.Link;
		int x = link.X;
		if (link.Y == 173 && x >= 112 && x <= 128)
		{
			_pondFairyState = PondFairyState.Healing;
			link.SetState(PlayerState.Paused);
		}
	}

	private void UpdateHealing()
	{
		ReadOnlySpan<byte> readOnlySpan = new byte[8] { 0, 11, 22, 33, 44, 55, 66, 77 };
		for (int i = 0; i < _heartState.Length; i++)
		{
			if (_heartState[i] == 0)
			{
				if (_heartAngle[0] == readOnlySpan[i])
				{
					_heartState[i] = 1;
				}
				continue;
			}
			_heartAngle[i]++;
			if (_heartAngle[i] >= 85)
			{
				_heartAngle[i] = 0;
			}
		}
		PlayerProfile? profile = base.Game.World.Profile;
		int maxHeartsValue = profile.GetMaxHeartsValue();
		base.Game.Sound.PlayEffect(SoundEffect.Character);
		if (profile.Hearts < maxHeartsValue)
		{
			base.Game.World.FillHearts(6);
		}
		else if (_heartState[7] != 0)
		{
			_pondFairyState = PondFairyState.Healed;
			base.Game.Link.SetState(PlayerState.Idle);
			base.Game.World.SwordBlocked = false;
		}
	}

	public override void Draw()
	{
		int num = (16 - _animator.Animation.Width) / 2;
		_animator.Draw(TileSheet.PlayerAndItems, 120 + num, 125, Palette.Red);
		if (_pondFairyState != PondFairyState.Healing)
		{
			return;
		}
		SpriteImage spriteImage = new SpriteImage(TileSheet.PlayerAndItems, AnimationId.Heart);
		for (int i = 0; i < _heartState.Length; i++)
		{
			if (_heartState[i] != 0)
			{
				int num2 = _heartAngle[i] + 22;
				float num3 = MathF.PI * -2f / 85f * (float)num2;
				int x = (int)(Math.Cos(num3) * 54.0 + 128.0);
				int y = (int)(Math.Sin(num3) * 54.0 + 152.0);
				spriteImage.Draw(TileSheet.PlayerAndItems, x, y, Palette.Red);
			}
		}
	}
}
