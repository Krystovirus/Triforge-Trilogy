using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class GanonActor : BlueWizzrobeBase
{
	private readonly record struct SlashSpec(TileSheet Sheet, AnimationId AnimIndex, byte Flags);

	internal enum GanonState
	{
		HoldDark,
		HoldLight,
		Active
	}

	[Flags]
	private enum Visual
	{
		None = 0,
		Ganon = 1,
		Pile = 2,
		Pieces = 4
	}

	private static readonly DebugLog _log = new DebugLog("GanonActor");

	private static readonly ImmutableArray<byte> _ganonNormalPalette = ImmutableCollectionsMarshal.AsImmutableArray(new byte[3] { 22, 44, 60 });

	private static readonly ImmutableArray<byte> _ganonRedPalette = ImmutableCollectionsMarshal.AsImmutableArray(new byte[3] { 7, 23, 48 });

	private readonly ImmutableArray<SlashSpec> _slashSpecs = ImmutableCollectionsMarshal.AsImmutableArray(new SlashSpec[8]
	{
		new SlashSpec(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Left, 0),
		new SlashSpec(TileSheet.PlayerAndItems, AnimationId.Slash, 1),
		new SlashSpec(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Up, 1),
		new SlashSpec(TileSheet.PlayerAndItems, AnimationId.Slash, 3),
		new SlashSpec(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Left, 2),
		new SlashSpec(TileSheet.PlayerAndItems, AnimationId.Slash, 2),
		new SlashSpec(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Up, 0),
		new SlashSpec(TileSheet.PlayerAndItems, AnimationId.Slash, 0)
	});

	private Visual _visual;

	private GanonState _state;

	private byte _lastHitTimer;

	private int _dyingTimer;

	private int _frame;

	private int _cloudDist;

	private readonly int[] _sparksX = new int[8];

	private readonly int[] _sparksY = new int[8];

	private readonly Direction[] _piecesDir = new Direction[8];

	private readonly SpriteAnimator _animator;

	private readonly SpriteAnimator _cloudAnimator;

	private readonly SpriteImage _pileImage;

	public override bool IsReoccuring => false;

	public GanonActor(Game game, int x, int y)
		: base(game, ObjType.Ganon, x, y)
	{
		InvincibilityMask = 250;
		_animator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Right)
		{
			DurationFrames = 1,
			Time = 0
		};
		_pileImage = new SpriteImage(TileSheet.Boss, AnimationId.LinkWalk_LittleShield_Left);
		_cloudAnimator = new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Cloud)
		{
			DurationFrames = 1,
			Time = 0
		};
		base.Game.Link.SetState(PlayerState.Paused);
		base.Game.Link.ObjTimer = 64;
		base.ObjTimer = 0;
		SetBossPalette(_ganonNormalPalette);
	}

	public override void Update()
	{
		_visual = Visual.None;
		switch (_state)
		{
		case GanonState.HoldDark:
			UpdateHoldDark();
			break;
		case GanonState.HoldLight:
			UpdateHoldLight();
			break;
		case GanonState.Active:
			UpdateActive();
			break;
		}
	}

	public override void Draw()
	{
		if (_visual.HasFlag(Visual.Ganon))
		{
			Palette palette = CalcPalette(Palette.SeaPal);
			_animator.DrawFrame(TileSheet.Boss, base.X, base.Y, palette, _frame);
		}
		if (_visual.HasFlag(Visual.Pile))
		{
			_pileImage.Draw(TileSheet.Boss, base.X, base.Y, Palette.SeaPal);
		}
		if (_visual.HasFlag(Visual.Pieces))
		{
			int frame = ((_cloudDist >= 6) ? 1 : 2);
			for (int i = 0; i < 8; i++)
			{
				int x = base.X;
				int y = base.Y;
				Actor.MoveSimple8(ref x, ref y, _piecesDir[i], _cloudDist);
				_cloudAnimator.DrawFrame(TileSheet.PlayerAndItems, x, y, Palette.SeaPal, frame);
			}
			int palette2 = 4 + (base.Game.FrameCounter & 3);
			for (int j = 0; j < 8; j++)
			{
				SlashSpec slashSpec = _slashSpecs[j];
				new SpriteImage(slashSpec.Sheet, slashSpec.AnimIndex).Draw(slashSpec.Sheet, _sparksX[j], _sparksY[j], (Palette)palette2, (DrawingFlags)slashSpec.Flags);
			}
		}
	}

	private void UpdateHoldDark()
	{
		base.Game.World.LiftItem(ItemId.TriforcePiece, 0);
		if (base.Game.Link.ObjTimer != 0)
		{
			if (base.Game.Link.ObjTimer == 1)
			{
				base.Game.Sound.PlayEffect(SoundEffect.BossHit);
				base.Game.Sound.PlaySong(SongId.Ganon, SongStream.MainSong, false);
			}
			return;
		}
		base.Game.World.FadeIn();
		if (base.Game.World.GetFadeStep() == 0)
		{
			_state = GanonState.HoldLight;
			base.Game.Link.ObjTimer = 192;
		}
		_visual = Visual.Ganon;
	}

	private void UpdateHoldLight()
	{
		base.Game.World.LiftItem(ItemId.TriforcePiece, 0);
		if (base.Game.Link.ObjTimer == 0)
		{
			base.Game.Link.SetState(PlayerState.Idle);
			base.Game.World.LiftItem(ItemId.MAX, 128);
			base.Game.Sound.PlaySong(SongId.Level9, SongStream.MainSong, true);
			base.Game.Sound.PlayEffect(SoundEffect.BossRoar1, true, 4);
			_state = GanonState.Active;
		}
		_visual = Visual.Ganon;
	}

	private void UpdateActive()
	{
		if (_dyingTimer != 0)
		{
			UpdateDying();
			return;
		}
		CheckCollision();
		PlayBossHitSoundIfHit();
		if (_lastHitTimer != 0)
		{
			UpdateLastHit();
		}
		else if (base.ObjTimer == 0)
		{
			UpdateMoveAndShoot();
		}
		else if (base.ObjTimer == 1)
		{
			ResetPosition();
		}
		else
		{
			_visual = Visual.Ganon;
		}
	}

	private void UpdateDying()
	{
		if (_dyingTimer < 255)
		{
			_dyingTimer++;
		}
		if (_dyingTimer < 80)
		{
			_visual |= Visual.Ganon;
			return;
		}
		if (_dyingTimer == 80)
		{
			GlobalFunctions.SetPilePalette();
			Graphics.UpdatePalettes();
			base.X += 8;
			base.Y += 8;
			MakePieces();
			base.Game.Sound.PlayEffect(SoundEffect.BossHit);
			base.Game.Sound.StopEffect(StopEffect.AmbientInstance);
			base.Game.Sound.PlaySong(SongId.Ganon, SongStream.MainSong, false);
		}
		_visual |= Visual.Pile;
		if (_dyingTimer < 160)
		{
			MovePieces();
			_visual |= Visual.Pieces;
		}
		else if (_dyingTimer == 160)
		{
			base.Game.World.AddUWRoomItem();
			Actor? obj = base.Game.World.GetObject(ObjectSlot.Item) ?? throw new Exception();
			obj.X = base.X;
			obj.Y = base.Y;
			base.Game.World.IncrementRoomKillCount();
			base.Game.Sound.PlayEffect(SoundEffect.RoomItem);
		}
	}

	private void CheckCollision()
	{
		if (base.Game.Link.InvincibilityTimer == 0)
		{
			CheckPlayerCollisionDirect();
		}
		if (_lastHitTimer != 0)
		{
			if (base.Game.World.GetItem(ItemSlot.Arrow) == 2 && CheckArrow(ObjectSlot.Arrow))
			{
				_dyingTimer = 1;
				InvincibilityTimer = 40;
				_cloudDist = 8;
			}
		}
		else if (base.ObjTimer == 0)
		{
			CheckSword(ObjectSlot.PlayerSword);
			if (Decoration != 0)
			{
				HP = 240;
				_lastHitTimer--;
				SetBossPalette(_ganonRedPalette);
			}
			if (InvincibilityTimer != 0)
			{
				PlayBossHitSoundIfHit();
				base.ObjTimer = 64;
			}
			Decoration = 0;
			ShoveDirection = Direction.None;
			ShoveDistance = 0;
			InvincibilityTimer = 0;
		}
	}

	private void UpdateLastHit()
	{
		if ((base.Game.FrameCounter & 1) == 1)
		{
			_lastHitTimer--;
			if (_lastHitTimer == 0)
			{
				ResetPosition();
				SetBossPalette(_ganonNormalPalette);
				return;
			}
		}
		if (_lastHitTimer >= 48 || (base.Game.FrameCounter & 1) == 1)
		{
			_visual |= Visual.Ganon;
		}
	}

	private void UpdateMoveAndShoot()
	{
		_frame++;
		if (_frame == 6)
		{
			_frame = 0;
		}
		MoveAround();
		if ((base.Game.FrameCounter & 0x3F) == 0)
		{
			ShootFireball(ObjType.Fireball2, base.X, base.Y);
		}
	}

	private void MoveAround()
	{
		FlashTimer = 1;
		TurnTimer++;
		TurnIfNeeded();
		MoveAndCollide();
	}

	private void MakePieces()
	{
		for (int i = 0; i < 8; i++)
		{
			_sparksX[i] = base.X + 4;
			_sparksY[i] = base.Y + 4;
			_piecesDir[i] = i.GetDirection8();
		}
	}

	private void MovePieces()
	{
		if (_cloudDist != 0 && (base.Game.FrameCounter & 7) == 0)
		{
			_cloudDist--;
		}
		for (int i = 0; i < 8; i++)
		{
			if (_piecesDir[i].IsHorizontal() || _piecesDir[i].IsVertical() || ((uint)base.Game.FrameCounter & 3u) != 0)
			{
				Actor.MoveSimple8(ref _sparksX[i], ref _sparksY[i], _piecesDir[i], 1);
			}
		}
	}

	private void SetBossPalette(ImmutableArray<byte> palette)
	{
		Graphics.SetColorIndexed(Palette.SeaPal, 1, palette[0]);
		Graphics.SetColorIndexed(Palette.SeaPal, 2, palette[1]);
		Graphics.SetColorIndexed(Palette.SeaPal, 3, palette[2]);
		Graphics.UpdatePalettes();
	}

	private void ResetPosition()
	{
		base.Y = 160;
		base.X = (((base.Game.FrameCounter & 1) == 0) ? 48 : 176);
	}
}
