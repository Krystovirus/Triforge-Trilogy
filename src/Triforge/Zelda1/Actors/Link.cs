using System;
using System.Collections.Generic;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class Link : Actor, IThrower
{
	[Flags]
	internal enum LinkState
	{
		AttackMask = 0x30,
		Paused = 0x40,
		PausedMask = 0xC0
	}

	public const int WalkSpeed = 96;

	public const int StairsSpeed = 48;

	private const int WalkDurationFrames = 12;

	private static readonly DebugLog _movementTraceLog = new DebugLog("Link", "MovementTrace");

	private readonly LinkParalyzedTokenSource _paralyzedTokenSource = new LinkParalyzedTokenSource();

	private int _state;

	private byte _speed;

	private TileBehavior _tileBehavior;

	private byte _animTimer;

	private byte _avoidTurningWhenDiag;

	private byte _keepGoingStraight;

	private HashSet<GameButton> _curButtons;

	public readonly SpriteAnimator Animator;

	private static readonly ImmutableArray<AnimationId> _thrustAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkThrust_Right,
		AnimationId.LinkThrust_Left,
		AnimationId.LinkThrust_Down,
		AnimationId.LinkThrust_Up
	});

	private static readonly ImmutableArray<ImmutableArray<AnimationId>> _animMap = ImmutableCollectionsMarshal.AsImmutableArray(new ImmutableArray<AnimationId>[3]
	{
		ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
		{
			AnimationId.LinkWalk_NoShield_Right,
			AnimationId.LinkWalk_NoShield_Left,
			AnimationId.LinkWalk_NoShield_Down,
			AnimationId.LinkWalk_NoShield_Up
		}),
		ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
		{
			AnimationId.LinkWalk_LittleShield_Right,
			AnimationId.LinkWalk_LittleShield_Left,
			AnimationId.LinkWalk_LittleShield_Down,
			AnimationId.LinkWalk_LittleShield_Up
		}),
		ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
		{
			AnimationId.LinkWalk_BigShield_Right,
			AnimationId.LinkWalk_BigShield_Left,
			AnimationId.LinkWalk_BigShield_Down,
			AnimationId.LinkWalk_BigShield_Up
		})
	});

	public static ReadOnlySpan<byte> PlayerLimits => new byte[4] { 240, 0, 221, 61 };

	public override bool IsPlayer => true;

	public bool IsParalyzed => _paralyzedTokenSource.IsParalyzed;

	public Link(Game game, Direction facing = Direction.Up)
		: base(game, ObjType.Player)
	{
		Animator = new SpriteAnimator
		{
			Time = 0,
			DurationFrames = 12
		};
		Initialize(facing);
	}

	public void Initialize(Direction facing = Direction.Up)
	{
		_speed = 96;
		Facing = facing;
		Decoration = 0;
		Animator.Time = 0;
		Animator.DurationFrames = 12;
	}

	public void ClearParalized()
	{
		_paralyzedTokenSource.Clear();
	}

	public LinkParalyzedTokenSource.Token Paralyze()
	{
		return _paralyzedTokenSource.Create();
	}

	public void DecInvincibleTimer()
	{
		if (InvincibilityTimer > 0 && (base.Game.FrameCounter & 1) == 0)
		{
			InvincibilityTimer--;
		}
	}

	public override void Update()
	{
		if ((base.Game.World.Profile ?? throw new Exception()).HasItem(ItemSlot.Clock))
		{
			InvincibilityTimer += 16;
		}
		_curButtons = base.Game.Input.GetButtons();
		if ((_state & 0xC0) == 64)
		{
			return;
		}
		HandleInput();
		if (IsParalyzed)
		{
			Moving &= 240;
		}
		if ((_state & 0xF0) != 16 && (_state & 0xF0) != 32)
		{
			Move();
		}
		if (base.Game.World.GetMode() == GameMode.LeaveCellar)
		{
			return;
		}
		if (base.Game.World.WhirlwindTeleporting == 0)
		{
			CheckWater();
			CheckDoorway();
			if (base.Game.World.GetMode() == GameMode.Play)
			{
				CheckWarp();
			}
			Animate();
		}
		if (TileOffset == 0)
		{
			base.X &= 248;
			base.Y = (base.Y & 0xF8) | 5;
		}
	}

	private void Animate()
	{
		if (_state == 0)
		{
			if (Moving != 0)
			{
				Animator.Advance();
			}
			return;
		}
		if (_animTimer != 0)
		{
			_animTimer--;
		}
		if (_animTimer == 0)
		{
			switch (_state & 0x30)
			{
			case 16:
			case 32:
				Animator.Time = 0;
				_animTimer = (byte)((uint)_state & 0xFu);
				_state |= 48;
				break;
			case 48:
				Animator.AdvanceFrame();
				_state &= 192;
				break;
			}
		}
	}

	private TileCollision CollidesWithTileMovingUW(int x, int y, Direction dir)
	{
		if (dir == Direction.Up && y == 93)
		{
			y -= 8;
		}
		TileCollision result = base.Game.World.CollidesWithTileMoving(x, y, dir, true);
		if (dir.IsHorizontal() && result.TileBehavior != TileBehavior.Wall)
		{
			TileCollision result2 = base.Game.World.CollidesWithTileMoving(x, y - 8, dir, true);
			if (result2.TileBehavior == TileBehavior.Wall)
			{
				return result2;
			}
		}
		return result;
	}

	private TileCollision CollidesWithTileMoving(int x, int y, Direction dir)
	{
		if (!base.Game.World.IsUWMain())
		{
			return base.Game.World.CollidesWithTileMoving(x, y, dir, true);
		}
		TileCollision result = CollidesWithTileMovingUW(x, y, dir);
		if (result.TileBehavior == TileBehavior.Doorway)
		{
			result.Collides = false;
		}
		return result;
	}

	private void CheckWater()
	{
		GameMode mode = base.Game.World.GetMode();
		if ((mode < GameMode.Play || mode == GameMode.Leave) ? true : false)
		{
			return;
		}
		if (TileOffset != 0)
		{
			if (((uint)TileOffset & 7u) != 0)
			{
				return;
			}
			TileOffset = 0;
			if (mode != GameMode.Play)
			{
				return;
			}
			base.Game.World.FromUnderground = 0;
		}
		if (mode == GameMode.Play && (!base.Game.World.IsOverworld() || base.Game.World.DoesRoomSupportLadder()) && base.Game.World.DoorwayDir == Direction.None && base.Game.World.GetItem(ItemSlot.Ladder) != 0 && (_state & 0xC0) != 64 && base.Game.World.GetLadder() == null && CollidesWithTileMoving(base.X, base.Y, Facing).TileBehavior == TileBehavior.Water && Moving != 0 && (Direction)Moving == Facing)
		{
			ReadOnlySpan<sbyte> readOnlySpan = new sbyte[4] { 16, -16, 0, 0 };
			ReadOnlySpan<sbyte> readOnlySpan2 = new sbyte[4] { 3, 3, 19, -5 };
			int ordinal = base.MovingDirection.GetOrdinal();
			LadderActor ladder = new LadderActor(base.Game, base.X + readOnlySpan[ordinal], base.Y + readOnlySpan2[ordinal]);
			base.Game.World.SetLadder(ladder);
		}
	}

	private void CheckWarp()
	{
		if (base.Game.World.FromUnderground != 0 || TileOffset != 0)
		{
			return;
		}
		if (base.Game.World.IsOverworld() && base.Game.World.CurRoomId == 34)
		{
			if (((uint)base.X & 7u) != 0)
			{
				return;
			}
		}
		else if (((uint)base.X & 0xFu) != 0)
		{
			return;
		}
		if ((base.Y & 0xF) == 13)
		{
			int row = (base.Y + 3 - 64) / 8;
			int col = base.X / 8;
			base.Game.World.CoverTile(row, col);
		}
	}

	private void CheckDoorway()
	{
		if (base.Game.World.PlayerCoversTile(base.X, base.Y).TileBehavior == TileBehavior.Doorway)
		{
			if (base.Game.World.DoorwayDir == Direction.None)
			{
				base.Game.World.DoorwayDir = Facing;
			}
		}
		else
		{
			base.Game.World.DoorwayDir = Direction.None;
		}
	}

	private static bool IsInBorder(int coord, Direction dir, ReadOnlySpan<byte> border)
	{
		if (dir.IsHorizontal())
		{
			if (coord >= border[0])
			{
				return coord >= border[1];
			}
			return true;
		}
		if (coord >= border[2])
		{
			return coord >= border[3];
		}
		return true;
	}

	private void FilterBorderInput()
	{
		ReadOnlySpan<byte> readOnlySpan = new byte[4] { 7, 233, 69, 214 };
		ReadOnlySpan<byte> readOnlySpan2 = new byte[4] { 23, 217, 85, 198 };
		ReadOnlySpan<byte> border = new byte[4] { 31, 209, 84, 190 };
		int coord = (Facing.IsHorizontal() ? base.X : base.Y);
		ReadOnlySpan<byte> border2 = (base.Game.World.IsOverworld() ? readOnlySpan : readOnlySpan2);
		if (IsInBorder(coord, Facing, border2))
		{
			_curButtons.Clear();
			if (!base.Game.World.IsOverworld())
			{
				Direction direction = (Facing.IsVertical() ? Direction.VerticalMask : Direction.HorizontalMask);
				Moving &= (byte)direction;
			}
		}
		else if (IsInBorder(coord, Facing, border))
		{
			_curButtons.Mask(GameButton.A);
		}
	}

	private void HandleInput()
	{
		_movementTraceLog.CreateFunctionLog("HandleInput");
		Moving = (byte)_curButtons.GetDirection();
		_ = base.MovingDirection;
		if (_state == 0)
		{
			FilterBorderInput();
			if (_curButtons.Contains(GameButton.A))
			{
				UseWeapon();
			}
			if (_curButtons.Contains(GameButton.B))
			{
				UseItem();
			}
		}
		if (ShoveDirection == Direction.None)
		{
			if (!base.Game.World.IsOverworld())
			{
				SetMovingInDoorway();
			}
			if (TileOffset != 0)
			{
				Align();
			}
			else
			{
				CalcAlignedMoving();
			}
		}
	}

	private void SetMovingInDoorway()
	{
		if (base.Game.World.DoorwayDir == Direction.None || Moving == 0)
		{
			return;
		}
		Direction direction = base.MovingDirection & Facing;
		if (direction == Direction.None)
		{
			direction = base.MovingDirection & Facing.GetOppositeDirection();
			if (direction == Direction.None)
			{
				direction = Facing;
			}
		}
		Moving = (byte)direction;
	}

	private void Align()
	{
		_movementTraceLog.CreateFunctionLog("Align");
		if (Moving == 0)
		{
			return;
		}
		Direction singleMoving = GetSingleMoving();
		if (singleMoving == Facing)
		{
			SetSpeed();
			return;
		}
		Direction direction = singleMoving | Facing;
		if (direction != Direction.HorizontalMask && direction != Direction.VerticalMask)
		{
			if (_keepGoingStraight != 0)
			{
				SetSpeed();
			}
			else
			{
				if (Math.Abs(TileOffset) >= 4)
				{
					return;
				}
				if (Facing.IsGrowing())
				{
					if (TileOffset < 0)
					{
						return;
					}
				}
				else if (TileOffset >= 0)
				{
					return;
				}
				Facing = Facing.GetOppositeDirection();
				TileOffset += (sbyte)((TileOffset >= 0) ? (-8) : 8);
			}
		}
		else
		{
			Facing = singleMoving;
			Moving = (byte)singleMoving;
		}
	}

	private void CalcAlignedMoving()
	{
		_movementTraceLog.CreateFunctionLog("CalcAlignedMoving");
		Direction direction = Direction.None;
		Direction direction2 = Direction.None;
		int num = 0;
		int num2 = 0;
		_keepGoingStraight = 0;
		for (int i = 0; i < 4; i++)
		{
			Direction ordDirection = i.GetOrdDirection();
			if (((uint)Moving & (uint)ordDirection) != 0)
			{
				direction = ordDirection;
				num++;
				TileCollision tileCollision = CollidesWithTileMoving(base.X, base.Y, ordDirection);
				_tileBehavior = tileCollision.TileBehavior;
				if (!tileCollision.Collides)
				{
					direction2 = ordDirection;
					num2++;
				}
			}
		}
		switch (num)
		{
		case 0:
			return;
		case 1:
			_avoidTurningWhenDiag = 0;
			Facing = direction;
			Moving = (byte)direction;
			SetSpeed();
			return;
		}
		if (num2 == 0)
		{
			Moving = 0;
			return;
		}
		_keepGoingStraight++;
		if (num2 == 1 || base.Game.World.IsOverworld())
		{
			_avoidTurningWhenDiag = 0;
			Facing = direction2;
			Moving = (byte)direction2;
			SetSpeed();
			return;
		}
		int x = base.X;
		bool flag = ((x == 32 || x == 208) ? true : false);
		if ((!flag || (base.Y == 133 && (Facing & Direction.Down) != 0)) && _avoidTurningWhenDiag != 0 && (base.Game.World.IsOverworld() || base.X != 120 || base.Y != 93))
		{
			Moving = (byte)Facing;
			SetSpeed();
			return;
		}
		_avoidTurningWhenDiag++;
		ReadOnlySpan<byte> readOnlySpan = new byte[4] { 3, 3, 12, 12 };
		int ordinal = Facing.GetOrdinal();
		uint num3 = (uint)(Moving & readOnlySpan[ordinal]);
		Moving = (byte)(Facing = (Direction)(Moving ^ num3));
		SetSpeed();
	}

	private void SetSpeed()
	{
		byte b = 96;
		if (base.Game.World.IsOverworld() && _tileBehavior == TileBehavior.SlowStairs)
		{
			b = 48;
			if (_speed != b)
			{
				Fraction = 0;
			}
		}
		_speed = b;
	}

	private void SetFacingAnim()
	{
		int index = base.Game.World.GetItem(ItemSlot.MagicShield) + 1;
		int ordinal = Facing.GetOrdinal();
		ImmutableArray<AnimationId> immutableArray = (((_state & 0x30) == 16 || (_state & 0x30) == 32) ? _thrustAnimMap : _animMap[index]);
		Animator.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, immutableArray[ordinal]);
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(Palette.Player);
		int num = base.Y;
		if (base.Game.World.IsOverworld() || base.Game.World.GetMode() == GameMode.PlayCellar)
		{
			num += 2;
		}
		SetFacingAnim();
		Animator.Draw(TileSheet.PlayerAndItems, base.X, num, palette);
	}

	public PlayerState GetState()
	{
		if ((_state & 0xC0) == 64)
		{
			return PlayerState.Paused;
		}
		if (((uint)_state & 0xF0u) != 0)
		{
			return PlayerState.Wielding;
		}
		return PlayerState.Idle;
	}

	public void SetState(PlayerState state)
	{
		_state = state switch
		{
			PlayerState.Paused => 64, 
			PlayerState.Idle => 0, 
			_ => _state, 
		};
	}

	public Rectangle GetBounds()
	{
		return new Rectangle(base.X, base.Y + 8, 16, 8);
	}

	public Point GetMiddle()
	{
		return new Point(base.X + 8, base.Y + 8);
	}

	public void ResetShove()
	{
		ShoveDirection = Direction.None;
		ShoveDistance = 0;
	}

	public void Catch()
	{
		if (_state == 0)
		{
			Animator.Time = 0;
			_animTimer = 6;
			_state = 38;
		}
		else
		{
			Animator.Time = 0;
			_animTimer = 1;
			_state = 48;
		}
	}

	public void BeHarmed(Actor collider)
	{
		int playerDamage = base.Game.World.GetPlayerDamage(collider.ObjType);
		BeHarmed(collider, playerDamage);
	}

	public void BeHarmed(Actor collider, int damage)
	{
		if (!Triforge.Zelda1.Game.Cheats.GodMode)
		{
			if (!(collider is WhirlwindActor))
			{
				base.Game.Sound.PlayEffect(SoundEffect.PlayerHit);
			}
			int item = base.Game.World.Profile.GetItem(ItemSlot.Ring);
			damage >>= item;
			base.Game.World.ResetKilledObjectCount();
			base.Game.World.GetProfile().Statistics.TakeDamage(collider, damage);
			if (base.Game.World.Profile.Hearts <= damage)
			{
				base.Game.World.Profile.Hearts = 0;
				_state = 0;
				Facing = Direction.Down;
				base.Game.World.GotoDie();
			}
			else
			{
				base.Game.World.Profile.Hearts -= damage;
			}
		}
	}

	public void Stop()
	{
		_state = 0;
		ShoveDirection = Direction.None;
		ShoveDistance = 0;
		InvincibilityTimer = 0;
	}

	public void MoveLinear(Direction dir, int speed)
	{
		if ((TileOffset & 7) == 0)
		{
			TileOffset = 0;
		}
		MoveDirection(speed, dir);
	}

	public int UseCandle(int x, int y, Direction facingDir)
	{
		if (base.Game.World.GetItem(ItemSlot.Candle) == 1 && base.Game.World.CandleUsed)
		{
			return 0;
		}
		base.Game.World.CandleUsed = true;
		for (ObjectSlot objectSlot = ObjectSlot.Fire; objectSlot < ObjectSlot.Ladder; objectSlot++)
		{
			if (!base.Game.World.HasObject(objectSlot))
			{
				Actor.MoveSimple(ref x, ref y, facingDir, 16);
				base.Game.Sound.PlayEffect(SoundEffect.Fire);
				FireActor obj = new FireActor(base.Game, x, y, facingDir);
				base.Game.World.SetObject(objectSlot, obj);
				return 12;
			}
		}
		return 0;
	}

	private int UseBomb(int x, int y, Direction facingDir)
	{
		ObjectSlot objectSlot;
		for (objectSlot = ObjectSlot.Bomb; objectSlot < ObjectSlot.Fire && base.Game.World.GetObject(objectSlot) is BombActor; objectSlot++)
		{
		}
		if (objectSlot == ObjectSlot.Fire)
		{
			return 0;
		}
		ObjectSlot objectSlot2 = objectSlot;
		ObjectSlot objectSlot3 = ObjectSlot.Bomb;
		if (objectSlot2 == ObjectSlot.Bomb)
		{
			objectSlot3++;
		}
		BombActor @object = base.Game.World.GetObject<BombActor>(objectSlot3);
		if (@object != null && @object.BombState < BombState.Blasting)
		{
			return 0;
		}
		Actor.MoveSimple(ref x, ref y, facingDir, 16);
		BombActor obj = new BombActor(base.Game, x, y);
		base.Game.World.SetObject(objectSlot2, obj);
		base.Game.World.DecrementItem(ItemSlot.Bombs);
		base.Game.Sound.PlayEffect(SoundEffect.PutBomb);
		return 7;
	}

	private int UseBoomerang(int x, int y, Direction facingDir)
	{
		if (base.Game.World.HasObject(ObjectSlot.Boomerang))
		{
			return 0;
		}
		int item = base.Game.World.GetItem(ItemSlot.Boomerang);
		Actor.MoveSimple(ref x, ref y, facingDir, 16);
		if (base.MovingDirection != 0)
		{
			facingDir = base.MovingDirection;
		}
		int distance = ((item == 2) ? 255 : 49);
		BoomerangProjectile obj = GlobalFunctions.MakeBoomerang(base.Game, x, y, facingDir, distance, 3f, this, ObjectSlot.Boomerang);
		base.Game.World.SetObject(ObjectSlot.Boomerang, obj);
		return 6;
	}

	private int UseArrow(int x, int y, Direction facingDir)
	{
		if (base.Game.World.GetObject(ObjectSlot.Arrow) != null)
		{
			return 0;
		}
		if (base.Game.World.GetItem(ItemSlot.Rupees) == 0)
		{
			return 0;
		}
		base.Game.World.PostRupeeLoss(1);
		Actor.MoveSimple(ref x, ref y, facingDir, 16);
		if (facingDir.IsVertical())
		{
			x += 3;
		}
		Actor obj = GlobalFunctions.MakeProjectile(base.Game.World, ObjType.FriendlyMoblin, x, y, facingDir, ObjectSlot.Arrow);
		base.Game.World.SetObject(ObjectSlot.Arrow, obj);
		base.Game.Sound.PlayEffect(SoundEffect.Boomerang);
		return 6;
	}

	private int UseFood(int x, int y, Direction facingDir)
	{
		if (base.Game.World.HasObject(ObjectSlot.Food))
		{
			return 0;
		}
		Actor.MoveSimple(ref x, ref y, facingDir, 16);
		FoodActor obj = new FoodActor(base.Game, x, y);
		base.Game.World.SetObject(ObjectSlot.Food, obj);
		return 6;
	}

	private int UsePotion(int _x, int _y, Direction _facingDir)
	{
		base.Game.World.DecrementItem(ItemSlot.Potion);
		base.Game.World.PauseFillHearts();
		return 0;
	}

	private int UseRecorder(int _x, int _y, Direction _facingDir)
	{
		base.Game.World.UseRecorder();
		return 0;
	}

	private int UseLetter(int _x, int _y, Direction _facingDir)
	{
		if (base.Game.World.GetItem(ItemSlot.Letter) != 1)
		{
			return 0;
		}
		Actor @object = base.Game.World.GetObject(ObjectSlot.Monster1);
		if (@object == null || @object.ObjType != ObjType.Cave11MedicineShop)
		{
			return 0;
		}
		base.Game.World.SetItem(ItemSlot.Letter, 2);
		return 0;
	}

	private int UseItem()
	{
		PlayerProfile profile = base.Game.World.GetProfile();
		if (profile.SelectedItem == ItemSlot.Sword)
		{
			return 0;
		}
		if (profile.Items[profile.SelectedItem] == 0)
		{
			return 0;
		}
		if (profile.SelectedItem == ItemSlot.Rod)
		{
			return UseWeapon(ObjType.Rod, ItemSlot.Rod);
		}
		int num = profile.SelectedItem switch
		{
			ItemSlot.Bombs => UseBomb(base.X, base.Y, Facing), 
			ItemSlot.Arrow => UseArrow(base.X, base.Y, Facing), 
			ItemSlot.Candle => UseCandle(base.X, base.Y, Facing), 
			ItemSlot.Recorder => UseRecorder(base.X, base.Y, Facing), 
			ItemSlot.Food => UseFood(base.X, base.Y, Facing), 
			ItemSlot.Potion => UsePotion(base.X, base.Y, Facing), 
			ItemSlot.Letter => UseLetter(base.X, base.Y, Facing), 
			ItemSlot.Boomerang => UseBoomerang(base.X, base.Y, Facing), 
			_ => 0, 
		};
		if (num == 0)
		{
			return 0;
		}
		Animator.Time = 0;
		_animTimer = 6;
		_state = 22;
		profile.Statistics.AddItemUse(profile.SelectedItem);
		return num + 6;
	}

	private int UseWeapon()
	{
		if (base.Game.World.SwordBlocked || base.Game.World.GetStunTimer(ObjectSlot.Boomerang) != 0)
		{
			return 0;
		}
		return UseWeapon(ObjType.PlayerSword, ItemSlot.Sword);
	}

	private int UseWeapon(ObjType type, ItemSlot itemSlot)
	{
		if (!base.Game.World.HasItem(itemSlot))
		{
			return 0;
		}
		if (base.Game.World.GetObject(ObjectSlot.PlayerSword) != null)
		{
			return 0;
		}
		base.Game.World.GetProfile().Statistics.AddItemUse(itemSlot);
		Animator.Time = 0;
		_animTimer = 12;
		_state = 17;
		PlayerSwordActor obj = new PlayerSwordActor(base.Game, type);
		base.Game.World.SetObject(ObjectSlot.PlayerSword, obj);
		base.Game.Sound.PlayEffect(SoundEffect.Sword);
		return 13;
	}

	private void Move()
	{
		if (ShoveDirection != 0)
		{
			ObjShove();
			return;
		}
		Direction direction = Direction.None;
		if (TileOffset == 0)
		{
			if (Moving != 0)
			{
				direction = base.MovingDirection.GetOrdinal().GetOrdDirection();
			}
		}
		else if (Moving != 0)
		{
			direction = Facing;
		}
		direction &= Direction.DirectionMask;
		direction = StopAtBlock(direction);
		direction = StopAtPersonWallUW(direction);
		if (base.Game.World.DoorwayDir == Direction.None)
		{
			GameMode mode = base.Game.World.GetMode();
			if ((mode == GameMode.PlayCellar || (uint)(mode - 11) <= 1u) ? true : false)
			{
				direction = CheckSubroom(direction);
			}
		}
		direction = CheckTileCollision(direction);
		direction = HandleLadder(direction);
		MoveDirection(_speed * ((!Triforge.Zelda1.Game.Cheats.SpeedUp) ? 1 : 3), direction);
	}

	private Direction CheckSubroom(Direction dir)
	{
		if (base.Game.World.GetMode() == GameMode.PlayCellar)
		{
			if (base.Y >= 64 || (base.MovingDirection & Direction.Up) == 0)
			{
				return dir;
			}
			base.Game.World.LeaveCellar();
			dir = Direction.None;
			StopPlayer();
		}
		else
		{
			dir = StopAtPersonWall(dir);
			if (HitsWorldLimit())
			{
				base.Game.World.LeaveCellar();
				dir = Direction.None;
				StopPlayer();
			}
		}
		return dir;
	}

	private Direction HandleLadder(Direction dir)
	{
		LadderActor ladder = base.Game.World.GetLadder();
		if (ladder == null)
		{
			return dir;
		}
		int num = 0;
		if (ladder.Facing.IsVertical())
		{
			if (base.X != ladder.X)
			{
				base.Game.World.SetLadder(null);
				return dir;
			}
			num = base.Y + 3 - ladder.Y;
		}
		else
		{
			if (base.Y + 3 != ladder.Y)
			{
				base.Game.World.SetLadder(null);
				return dir;
			}
			num = base.X - ladder.X;
		}
		num = Math.Abs(num);
		if (num < 16)
		{
			ladder.State = LadderStates.Unknown2;
			dir = MoveOnLadder(dir, num);
		}
		else if (num != 16 || Facing != ladder.Facing)
		{
			base.Game.World.SetLadder(null);
		}
		else if (ladder.State == LadderStates.Unknown1)
		{
			dir = MoveOnLadder(dir, num);
		}
		else
		{
			base.Game.World.SetLadder(null);
		}
		return dir;
	}

	private Direction MoveOnLadder(Direction dir, int distance)
	{
		if (Moving == 0)
		{
			return Direction.None;
		}
		LadderActor ladderActor = base.Game.World.GetLadder() ?? throw new Exception();
		if (distance != 0 && Facing == ladderActor.Facing)
		{
			return Facing;
		}
		if (ladderActor.Facing == dir)
		{
			return dir;
		}
		Direction oppositeDirection = ladderActor.Facing.GetOppositeDirection();
		if (oppositeDirection == Facing)
		{
			return oppositeDirection;
		}
		if (oppositeDirection != Direction.Down || base.MovingDirection != Direction.Up)
		{
			return Direction.None;
		}
		dir = base.MovingDirection;
		if ((bool)CollidesWithTileMoving(base.X, base.Y - 8, dir))
		{
			return Direction.None;
		}
		return MoveOnLadder(dir, distance);
	}

	private Direction StopAtBlock(Direction dir)
	{
		if (Triforge.Zelda1.Game.Cheats.NoClip)
		{
			return dir;
		}
		for (ObjectSlot objectSlot = ObjectSlot.Buffer; objectSlot >= ObjectSlot.Monster1; objectSlot--)
		{
			if (base.Game.World.GetObject(objectSlot) is IBlocksPlayer blocksPlayer && blocksPlayer.CheckCollision() == CollisionResponse.Blocked)
			{
				return Direction.None;
			}
		}
		return dir;
	}

	private new Direction CheckTileCollision(Direction dir)
	{
		if (base.Game.World.DoorwayDir != 0)
		{
			return CheckWorldBounds(dir);
		}
		if (TileOffset != 0)
		{
			return dir;
		}
		if (dir == Direction.None)
		{
			return dir;
		}
		return FindUnblockedDir(dir);
	}

	private bool HitsWorldLimit()
	{
		if (Moving != 0)
		{
			int ordinal = base.MovingDirection.GetOrdinal();
			Direction ordDirection = ordinal.GetOrdDirection();
			if ((ordDirection.IsVertical() ? base.Y : base.X) == PlayerLimits[ordinal])
			{
				Facing = ordDirection;
				return true;
			}
		}
		return false;
	}

	private void StopPlayer()
	{
		Stop();
	}

	protected override Direction CheckWorldBounds(Direction dir)
	{
		if (base.Game.World.GetMode() == GameMode.Play && base.Game.World.GetLadder() == null && TileOffset == 0 && HitsWorldLimit())
		{
			base.Game.World.LeaveRoom(Facing, base.Game.World.CurRoomId);
			dir = Direction.None;
			StopPlayer();
		}
		return dir;
	}

	private Direction FindUnblockedDir(Direction dir)
	{
		TileCollision collision = CollidesWithTileMoving(base.X, base.Y, dir);
		if (!collision.Collides)
		{
			dir = CheckWorldBounds(dir);
			return dir;
		}
		PushOWTile(collision);
		dir = Direction.None;
		if (!base.Game.World.IsOverworld())
		{
			return dir;
		}
		return CheckWorldBounds(dir);
	}

	private void PushOWTile(TileCollision collision)
	{
		if (TileOffset == 0 && Moving != 0)
		{
			base.Game.World.PushTile(collision.FineRow, collision.FineCol);
		}
	}
}
