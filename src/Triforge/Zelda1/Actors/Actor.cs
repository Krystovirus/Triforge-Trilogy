using System;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal abstract class Actor
{
	protected enum CheckWorldReason
	{
		None,
		InBounds,
		OutOfBounds
	}

	private static readonly DebugLog _log = new DebugLog("Actor");

	private static readonly DebugLog _traceLog = new DebugLog("Actor", DebugLogDestination.DebugBuildsOnly);

	private static readonly ImmutableArray<byte> _swordPowers = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 16, 32, 64 });

	private bool _isDeleted;

	private bool _ranDeletedEvent;

	public byte Decoration = 1;

	protected byte HP;

	public byte InvincibilityTimer;

	protected byte InvincibilityMask;

	protected Direction ShoveDirection;

	protected byte ShoveDistance;

	public Direction Facing;

	public sbyte TileOffset;

	protected byte Fraction;

	public byte Moving;

	protected byte StunTimer;

	public ActorFlags Flags;

	public Game Game { get; }

	public Point Position
	{
		get
		{
			return new Point(X, Y);
		}
		set
		{
			X = value.X;
			Y = value.Y;
		}
	}

	public int X { get; set; }

	public int Y { get; set; }

	public bool IsDeleted => _isDeleted;

	public Direction MovingDirection
	{
		get
		{
			return (Direction)Moving;
		}
		set
		{
			Moving = (byte)value;
		}
	}

	public byte ObjTimer { get; set; }

	public ObjType ObjType { get; }

	public ObjectAttr Attributes => Game.World.GetObjectAttrs(ObjType);

	protected bool IsStunned => _isStunned();

	protected ObjectSlot CurObjectSlot => Game.World.CurObjectSlot;

	public virtual bool IsPlayer => false;

	public virtual bool ShouldStopAtPersonWall => false;

	public virtual bool CountsAsLiving
	{
		get
		{
			if (ObjType >= ObjType.Bubble1)
			{
				if (ObjType > ObjType.Bubble3)
				{
					return ObjType < ObjType.Trap;
				}
				return false;
			}
			return true;
		}
	}

	public virtual bool CanHoldRoomItem => false;

	public virtual bool IsReoccuring => true;

	public virtual bool IsUnderworldPerson => true;

	public virtual bool IsAttrackedToMeat => false;

	protected Actor(Game game, ObjType type, int x = 0, int y = 0)
	{
		if (type == ObjType.None)
		{
			throw new ArgumentOutOfRangeException("type");
		}
		Game = game;
		ObjType = type;
		Position = new Point(x, y);
		if (type < ObjType.FlyingRock && type != ObjType.Armos && type != ObjType.FlyingGhini)
		{
			int num = game.World.CurObjSlot + 1;
			ObjTimer = (byte)num;
		}
		HP = (byte)game.World.GetObjectMaxHP(ObjType);
	}

	public abstract void Update();

	public abstract void Draw();

	public virtual bool Delete()
	{
		if (!_ranDeletedEvent)
		{
			GC.SuppressFinalize(this);
			_ranDeletedEvent = true;
			_isDeleted = true;
			return true;
		}
		return false;
	}

	public static Actor FromType(ObjType type, Game game, int x, int y)
	{
		return type switch
		{
			ObjType.BlueLynel => LynelActor.Make(game, ActorColor.Blue, x, y), 
			ObjType.RedLynel => LynelActor.Make(game, ActorColor.Red, x, y), 
			ObjType.BlueMoblin => MoblinActor.Make(game, ActorColor.Blue, x, y), 
			ObjType.RedMoblin => MoblinActor.Make(game, ActorColor.Red, x, y), 
			ObjType.BlueGoriya => GoriyaActor.Make(game, ActorColor.Blue, x, y), 
			ObjType.RedGoriya => GoriyaActor.Make(game, ActorColor.Red, x, y), 
			ObjType.RedSlowOctorock => OctorokActor.Make(game, ActorColor.Red, false, x, y), 
			ObjType.RedFastOctorock => OctorokActor.Make(game, ActorColor.Red, true, x, y), 
			ObjType.BlueSlowOctorock => OctorokActor.Make(game, ActorColor.Blue, false, x, y), 
			ObjType.BlueFastOctorock => OctorokActor.Make(game, ActorColor.Blue, true, x, y), 
			ObjType.RedDarknut => DarknutActor.Make(game, ActorColor.Red, x, y), 
			ObjType.BlueDarknut => DarknutActor.Make(game, ActorColor.Blue, x, y), 
			ObjType.BlueTektite => TektiteActor.Make(game, ActorColor.Blue, x, y), 
			ObjType.RedTektite => TektiteActor.Make(game, ActorColor.Red, x, y), 
			ObjType.BlueLeever => new BlueLeeverActor(game, x, y), 
			ObjType.RedLeever => new RedLeeverActor(game, x, y), 
			ObjType.Zora => new ZoraActor(game, x, y), 
			ObjType.Vire => new VireActor(game, x, y), 
			ObjType.Zol => new ZolActor(game, x, y), 
			ObjType.Gel => new GelActor(game, ObjType.Gel, x, y, Direction.None, 0), 
			ObjType.PolsVoice => new PolsVoiceActor(game, x, y), 
			ObjType.LikeLike => new LikeLikeActor(game, x, y), 
			ObjType.Peahat => new PeahatActor(game, x, y), 
			ObjType.BlueKeese => KeeseActor.Make(game, ActorColor.Blue, x, y), 
			ObjType.RedKeese => KeeseActor.Make(game, ActorColor.Red, x, y), 
			ObjType.BlackKeese => KeeseActor.Make(game, ActorColor.Black, x, y), 
			ObjType.Armos => new ArmosActor(game, x, y), 
			ObjType.Boulders => new BouldersActor(game, x, y), 
			ObjType.Boulder => new BoulderActor(game, x, y), 
			ObjType.Ghini => new GhiniActor(game, x, y), 
			ObjType.FlyingGhini => new FlyingGhiniActor(game, x, y), 
			ObjType.BlueWizzrobe => new BlueWizzrobeActor(game, x, y), 
			ObjType.RedWizzrobe => new RedWizzrobeActor(game, x, y), 
			ObjType.Wallmaster => new WallmasterActor(game, x, y), 
			ObjType.Rope => new RopeActor(game, x, y), 
			ObjType.Stalfos => new StalfosActor(game, x, y), 
			ObjType.Bubble1 => new BubbleActor(game, ObjType.Bubble1, x, y), 
			ObjType.Bubble2 => new BubbleActor(game, ObjType.Bubble2, x, y), 
			ObjType.Bubble3 => new BubbleActor(game, ObjType.Bubble3, x, y), 
			ObjType.Whirlwind => new WhirlwindActor(game, x, y), 
			ObjType.PondFairy => new PondFairyActor(game), 
			ObjType.Gibdo => new GibdoActor(game, x, y), 
			ObjType.ThreeDodongos => DodongoActor.Make(game, 3, x, y), 
			ObjType.OneDodongo => DodongoActor.Make(game, 1, x, y), 
			ObjType.BlueGohma => GohmaActor.Make(game, ActorColor.Blue), 
			ObjType.RedGohma => GohmaActor.Make(game, ActorColor.Red), 
			ObjType.RupieStash => RupeeStashActor.Make(game), 
			ObjType.Zelda => ZeldaActor.Make(game), 
			ObjType.Digdogger1 => DigdoggerActor.Make(game, x, y, 3), 
			ObjType.Digdogger2 => DigdoggerActor.Make(game, x, y, 1), 
			ObjType.RedLamnola => LamnolaActor.MakeSet(game, ActorColor.Red), 
			ObjType.BlueLamnola => LamnolaActor.MakeSet(game, ActorColor.Blue), 
			ObjType.Manhandla => ManhandlaActor.Make(game, x, y), 
			ObjType.Aquamentus => new AquamentusActor(game), 
			ObjType.Ganon => new GanonActor(game, x, y), 
			ObjType.GuardFire => new GuardFireActor(game, x, y), 
			ObjType.StandingFire => new StandingFireActor(game, x, y), 
			ObjType.Moldorm => MoldormActor.MakeSet(game), 
			ObjType.Gleeok1 => GleeokActor.Make(game, 1), 
			ObjType.Gleeok2 => GleeokActor.Make(game, 2), 
			ObjType.Gleeok3 => GleeokActor.Make(game, 3), 
			ObjType.Gleeok4 => GleeokActor.Make(game, 4), 
			ObjType.GleeokHead => new GleeokHeadActor(game, x, y), 
			ObjType.Patra1 => PatraActor.MakePatra(game, PatraType.Circle), 
			ObjType.Patra2 => PatraActor.MakePatra(game, PatraType.Spin), 
			ObjType.Trap => TrapActor.MakeSet(game, 6), 
			ObjType.TrapSet4 => TrapActor.MakeSet(game, 4), 
			_ => throw new ArgumentOutOfRangeException("type", type, "Invalid type."), 
		};
	}

	public static void MoveSimple(ref int x, ref int y, Direction dir, int speed)
	{
		switch (dir)
		{
		case Direction.Right:
			x += speed;
			break;
		case Direction.Left:
			x -= speed;
			break;
		case Direction.Down:
			y += speed;
			break;
		case Direction.Up:
			y -= speed;
			break;
		}
	}

	public void MoveSimple(Direction dir, int speed)
	{
		int x = X;
		int y = Y;
		MoveSimple(ref x, ref y, dir, speed);
		X = x;
		Y = y;
	}

	public static void MoveSimple8(ref float x, ref float y, Direction dir, float speed)
	{
		switch (dir & Direction.HorizontalMask)
		{
		case Direction.Right:
			x += speed;
			break;
		case Direction.Left:
			x -= speed;
			break;
		}
		switch (dir & Direction.VerticalMask)
		{
		case Direction.Down:
			y += speed;
			break;
		case Direction.Up:
			y -= speed;
			break;
		}
	}

	public static void MoveSimple8(ref int x, ref int y, Direction dir, int speed)
	{
		switch (dir & Direction.HorizontalMask)
		{
		case Direction.Right:
			x += speed;
			break;
		case Direction.Left:
			x -= speed;
			break;
		}
		switch (dir & Direction.VerticalMask)
		{
		case Direction.Down:
			y += speed;
			break;
		case Direction.Up:
			y -= speed;
			break;
		}
	}

	public void MoveSimple8(Direction dir, int speed)
	{
		int x = X;
		int y = Y;
		MoveSimple8(ref x, ref y, dir, speed);
		X = x;
		Y = y;
	}

	public static SizeF MoveSimple8(Direction dir, float speed)
	{
		return new SizeF((dir & Direction.HorizontalMask) switch
		{
			Direction.Right => speed, 
			Direction.Left => 0f - speed, 
			_ => 0f, 
		}, (dir & Direction.VerticalMask) switch
		{
			Direction.Down => speed, 
			Direction.Up => 0f - speed, 
			_ => 0f, 
		});
	}

	protected void InitCommonFacing()
	{
		InitCommonFacing(X, Y, ref Facing);
	}

	private void InitCommonFacing(int x, int y, ref Direction facing)
	{
		if (facing == Direction.None)
		{
			Point observedPlayerPos = Game.World.GetObservedPlayerPos();
			int num = observedPlayerPos.X - x;
			int num2 = observedPlayerPos.Y - y;
			if (num <= num2)
			{
				facing = ((observedPlayerPos.X <= x) ? Direction.Right : Direction.Left);
			}
			else
			{
				facing = ((observedPlayerPos.Y > y) ? Direction.Down : Direction.Up);
			}
		}
	}

	protected void InitCommonStateTimer()
	{
		int curObjSlot = Game.World.CurObjSlot;
		curObjSlot = (curObjSlot + 2) * 16;
		ObjTimer = (byte)curObjSlot;
	}

	public void DecrementObjectTimer()
	{
		if (ObjTimer != 0)
		{
			ObjTimer--;
		}
	}

	public void DecrementStunTimer()
	{
		if (StunTimer != 0)
		{
			StunTimer--;
		}
	}

	public bool DecoratedUpdate()
	{
		if (InvincibilityTimer > 0 && (Game.FrameCounter & 1) == 0)
		{
			InvincibilityTimer--;
		}
		if (Decoration == 0)
		{
			Update();
			if (Decoration == 0 && Game.World.CurObjectSlot < ObjectSlot.Buffer && !Attributes.GetCustomCollision())
			{
				CheckCollisions();
			}
		}
		else if (Decoration == 16)
		{
			ObjTimer = 6;
			Decoration++;
		}
		else
		{
			if (ObjTimer == 0)
			{
				ObjTimer = 6;
				Decoration++;
			}
			if (Decoration == 4)
			{
				Decoration = 0;
			}
			else if (Decoration == 20)
			{
				Delete();
				return true;
			}
		}
		return false;
	}

	public void DecoratedDraw()
	{
		if (Decoration == 0)
		{
			Draw();
			return;
		}
		if (Decoration < 16)
		{
			int frame = Decoration - 1;
			Graphics.GetSpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Cloud).DrawFrame(TileSheet.PlayerAndItems, X, Y, Palette.Blue, frame);
			return;
		}
		int num = (Game.FrameCounter >> 1) & 3;
		int frame2 = (Decoration + 1) % 2;
		Palette palette = (Palette)(4 + (4 - num - 1));
		Graphics.GetSpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Sparkle).DrawFrame(TileSheet.PlayerAndItems, X, Y, palette, frame2);
	}

	protected Palette CalcPalette(Palette wantedPalette)
	{
		if (InvincibilityTimer == 0)
		{
			return wantedPalette;
		}
		return (Palette)(4 + (InvincibilityTimer & 3));
	}

	protected bool _isStunned()
	{
		if (Game.World.HasItem(ItemSlot.Clock))
		{
			return true;
		}
		return StunTimer != 0;
	}

	protected bool CheckCollisions()
	{
		if (!Attributes.GetInvincibleToWeapons())
		{
			if (InvincibilityTimer != 0)
			{
				return false;
			}
			CheckBoomerang(ObjectSlot.Boomerang);
			CheckWave(ObjectSlot.PlayerSwordShot);
			CheckBombAndFire(ObjectSlot.Bomb);
			CheckBombAndFire(ObjectSlot.Bomb2);
			CheckBombAndFire(ObjectSlot.Fire);
			CheckBombAndFire(ObjectSlot.Fire2);
			CheckSword(ObjectSlot.PlayerSword);
			CheckArrow(ObjectSlot.Arrow);
		}
		return CheckPlayerCollision();
	}

	protected void CheckBoomerang(ObjectSlot slot)
	{
		Point box = new Point(10, 10);
		Point weaponOffset = new Point(4, 8);
		CollisionContext context = new CollisionContext(slot, DamageType.Boomerang, 0, Point.Empty);
		CheckCollisionCustomNoShove(context, box, weaponOffset);
	}

	protected void CheckWave(ObjectSlot slot)
	{
		if (slot != ObjectSlot.PlayerSwordShot)
		{
			throw new ArgumentOutOfRangeException("slot");
		}
		Actor @object = Game.World.GetObject(slot);
		if (@object == null || @object is PlayerSwordProjectile { State: not ProjectileState.Flying })
		{
			return;
		}
		Point box = new Point(12, 12);
		CollisionContext collisionContext = new CollisionContext(slot, (DamageType)0, 0, default(Point));
		if (@object is MagicWaveProjectile)
		{
			collisionContext.DamageType = DamageType.MagicWave;
			collisionContext.Damage = 32;
		}
		else
		{
			int item = Game.World.GetItem(ItemSlot.Sword);
			collisionContext.DamageType = DamageType.Sword;
			collisionContext.Damage = _swordPowers[item];
		}
		if (!CheckCollisionNoShove(collisionContext, box))
		{
			return;
		}
		ShoveCommon(collisionContext);
		if (!(@object is PlayerSwordProjectile playerSwordProjectile2))
		{
			if (@object is MagicWaveProjectile magicWaveProjectile)
			{
				magicWaveProjectile.AddFire();
				magicWaveProjectile.Delete();
			}
		}
		else
		{
			playerSwordProjectile2.SpreadOut();
		}
	}

	protected void CheckBombAndFire(ObjectSlot slot)
	{
		Actor @object = Game.World.GetObject(slot);
		if (@object == null)
		{
			return;
		}
		CollisionContext collisionContext = new CollisionContext(slot, DamageType.Fire, 16, Point.Empty);
		short num = 14;
		if (@object is BombActor bombActor)
		{
			if (bombActor.BombState != BombState.Blasting)
			{
				return;
			}
			collisionContext.DamageType = DamageType.Bomb;
			collisionContext.WeaponSlot = slot;
			collisionContext.Damage = 64;
			num = 24;
		}
		Point box = new Point(num, num);
		Point weaponOffset = new Point(8, 8);
		if (CheckCollisionCustomNoShove(collisionContext, box, weaponOffset) && ((uint)InvincibilityMask & (uint)collisionContext.DamageType) == 0)
		{
			Shove(collisionContext);
		}
	}

	protected void CheckSword(ObjectSlot slot, bool allowRodDamage = true)
	{
		if (slot != ObjectSlot.PlayerSword)
		{
			throw new ArgumentOutOfRangeException("slot");
		}
		PlayerSwordActor @object = Game.World.GetObject<PlayerSwordActor>(slot);
		if (@object == null || @object.State != 1)
		{
			return;
		}
		Point box = (Game.Link.Facing.IsVertical() ? new Point(12, 16) : new Point(16, 12));
		CollisionContext collisionContext = new CollisionContext(slot, DamageType.Sword, 0, Point.Empty);
		switch (@object.ObjType)
		{
		case ObjType.PlayerSword:
		{
			int item = Game.World.GetItem(ItemSlot.Sword);
			byte damage = _swordPowers[item];
			collisionContext.Damage = damage;
			break;
		}
		case ObjType.Rod:
			if (allowRodDamage)
			{
				collisionContext.Damage = 32;
			}
			break;
		}
		if (CheckCollisionNoShove(collisionContext, box))
		{
			ShoveCommon(collisionContext);
		}
	}

	protected bool CheckArrow(ObjectSlot slot)
	{
		ArrowProjectile @object = Game.World.GetObject<ArrowProjectile>(slot);
		if (@object == null)
		{
			return false;
		}
		if (@object.State != 0)
		{
			return false;
		}
		int item = Game.World.GetItem(ItemSlot.Arrow);
		Point box = new Point(11, 11);
		CollisionContext context = new CollisionContext(slot, DamageType.Arrow, ((ReadOnlySpan<int>)new int[] { 0, 32, 64 })[item], Point.Empty);
		if (CheckCollisionNoShove(context, box))
		{
			ShoveCommon(context);
			if (this is PolsVoiceActor)
			{
				HP = 0;
				DealDamage(context);
			}
			else
			{
				@object.SetSpark();
			}
			return true;
		}
		return false;
	}

	protected Point CalcObjMiddle()
	{
		if (this is GanonActor)
		{
			return new Point(X + 16, Y + 16);
		}
		int num = (Attributes.GetHalfWidth() ? 4 : 8);
		return new Point(X + num, Y + 8);
	}

	protected bool CheckCollisionNoShove(CollisionContext context, Point box)
	{
		Point weaponOffset = (Game.Link.Facing.IsVertical() ? new Point(6, 8) : new Point(8, 6));
		return CheckCollisionCustomNoShove(context, box, weaponOffset);
	}

	protected bool CheckCollisionCustomNoShove(CollisionContext context, Point box, Point weaponOffset)
	{
		Actor @object = Game.World.GetObject(context.WeaponSlot);
		if (@object == null)
		{
			return false;
		}
		Point obj = CalcObjMiddle();
		weaponOffset.X += @object.X;
		weaponOffset.Y += @object.Y;
		if (!DoObjectsCollide(obj, weaponOffset, box, out context.Distance))
		{
			return false;
		}
		if (@object is BoomerangProjectile boomerangProjectile)
		{
			boomerangProjectile.SetState(BoomerangState.Unknown5);
			if (((uint)InvincibilityMask & (uint)context.DamageType) != 0)
			{
				PlayParrySound();
				return true;
			}
			StunTimer = 16;
		}
		HandleCommonHit(context);
		return true;
	}

	protected static bool DoObjectsCollide(Point obj1, Point obj2, Point box, out Point distance)
	{
		distance = new Point(Math.Abs(obj2.X - obj1.X), 0);
		if (distance.X < box.X)
		{
			distance.Y = Math.Abs(obj2.Y - obj1.Y);
			if (distance.Y < box.Y)
			{
				return true;
			}
		}
		return false;
	}

	protected void HandleCommonHit(CollisionContext context)
	{
		if (((uint)InvincibilityMask & (uint)context.DamageType) != 0)
		{
			PlayParrySoundIfSupported(context.DamageType);
			return;
		}
		Actor actor = Game.World.GetObject(context.WeaponSlot) ?? throw new InvalidOperationException("Weapon was null.");
		if (this is GohmaActor gohmaActor)
		{
			if (actor is ArrowProjectile arrowProjectile)
			{
				arrowProjectile.SetSpark(4);
			}
			int currentCheckPart = gohmaActor.GetCurrentCheckPart();
			bool flag = (uint)(currentCheckPart - 3) <= 1u;
			if (flag && gohmaActor.GetEyeFrame() == 3 && actor.Facing == Direction.Up)
			{
				Game.Sound.PlayEffect(SoundEffect.BossHit);
				Game.Sound.StopEffect(StopEffect.AmbientInstance);
				DealDamage(context);
			}
			Game.Sound.PlayEffect(SoundEffect.Parry);
			return;
		}
		if (this is ZolActor || this is VireActor)
		{
			if (context.WeaponSlot != ObjectSlot.Boomerang)
			{
				Facing = actor.Facing;
			}
		}
		else if (this is DarknutActor)
		{
			Direction direction = Facing | actor.Facing;
			if ((direction == Direction.HorizontalMask || direction == Direction.VerticalMask) ? true : false)
			{
				PlayParrySoundIfSupported(context.DamageType);
				return;
			}
		}
		DealDamage(context);
	}

	protected void DealDamage(CollisionContext context)
	{
		Game.Sound.PlayEffect(SoundEffect.MonsterHit);
		Game.World.GetProfile().Statistics.DealDamage(context);
		if (HP < context.Damage)
		{
			KillObjectNormally(context);
			return;
		}
		HP -= (byte)context.Damage;
		if (HP == 0)
		{
			KillObjectNormally(context);
		}
	}

	protected void KillObjectNormally(CollisionContext context)
	{
		bool allowBombDrop = context.DamageType == DamageType.Bomb;
		Game.World.IncrementKilledObjectCount(allowBombDrop);
		Decoration = 16;
		Game.Sound.PlayEffect(SoundEffect.MonsterDie);
		StunTimer = 0;
		ShoveDirection = Direction.None;
		ShoveDistance = 0;
		InvincibilityTimer = 0;
		Game.World.GetProfile().Statistics.AddKill(ObjType);
	}

	protected void PlayParrySoundIfSupported(DamageType damageType)
	{
		if ((InvincibilityMask & 0x20) == 0 && (InvincibilityMask & 8) == 0)
		{
			PlayParrySound();
		}
	}

	protected void PlayParrySound()
	{
		Game.Sound.PlayEffect(SoundEffect.Parry);
	}

	protected void PlayBossHitSoundIfHit()
	{
		if (InvincibilityTimer == 16)
		{
			Game.Sound.PlayEffect(SoundEffect.BossHit);
		}
	}

	protected void PlayBossHitSoundIfDied()
	{
		if (Decoration != 0)
		{
			Game.Sound.PlayEffect(SoundEffect.BossHit);
			Game.Sound.StopEffect(StopEffect.AmbientInstance);
		}
	}

	protected void ShoveCommon(CollisionContext context)
	{
		if (this is DarknutActor)
		{
			Actor actor = Game.World.GetObject(context.WeaponSlot) ?? throw new InvalidOperationException("Weapon was null.");
			int num = (int)(Facing | actor.Facing);
			if ((num == 3 || num == 12) ? true : false)
			{
				Game.Sound.PlayEffect(SoundEffect.Parry);
				return;
			}
		}
		Shove(context);
	}

	protected void Shove(CollisionContext context)
	{
		if (((uint)InvincibilityMask & (uint)context.DamageType) != 0)
		{
			return;
		}
		if (context.WeaponSlot == ObjectSlot.Monster1)
		{
			Debugger.Break();
		}
		if (context.WeaponSlot > ObjectSlot.Monster1)
		{
			ShoveObject(context);
			return;
		}
		Link link = Game.Link;
		if (link.InvincibilityTimer == 0)
		{
			Direction direction = ((!((link.TileOffset == 0) ? (context.Distance.Y >= 4) : link.Facing.IsVertical())) ? ((X < link.X) ? Direction.Right : Direction.Left) : ((Y < link.Y) ? Direction.Down : Direction.Up));
			link.ShoveDirection = direction | Direction.ShoveMask;
			link.InvincibilityTimer = 24;
			link.ShoveDistance = 32;
			if (Game.World.CurObjectSlot < ObjectSlot.Buffer && !Attributes.GetUnknown80__() && !(this is VireActor))
			{
				Facing = Facing.GetOppositeDirection();
			}
		}
	}

	public void ShoveObject(CollisionContext context)
	{
		if (InvincibilityTimer != 0)
		{
			return;
		}
		Actor actor = Game.World.GetObject(context.WeaponSlot) ?? throw new InvalidOperationException("Weapon was null.");
		Direction direction = actor.Facing;
		if (Attributes.GetUnknown80__())
		{
			direction |= (Direction)64;
		}
		if (this is GohmaActor gohmaActor)
		{
			int currentCheckPart = gohmaActor.GetCurrentCheckPart();
			bool flag = (uint)(currentCheckPart - 3) <= 1u;
			if (!flag || gohmaActor.GetEyeFrame() != 3 || actor.Facing != Direction.Up)
			{
				return;
			}
		}
		ShoveDirection = direction | Direction.ShoveMask;
		ShoveDistance = 64;
		InvincibilityTimer = 16;
	}

	protected PlayerCollision CheckPlayerCollision()
	{
		Link link = Game.Link;
		if (IsStunned || link.StunTimer != 0 || link.InvincibilityTimer != 0)
		{
			return new PlayerCollision(false, false);
		}
		return CheckPlayerCollisionDirect();
	}

	protected PlayerCollision CheckPlayerCollisionDirect()
	{
		Link link = Game.Link;
		_log.CreateFunctionLog("CheckPlayerCollisionDirect");
		if (link.GetState() == PlayerState.Paused || link.IsParalyzed)
		{
			return new PlayerCollision(false, false);
		}
		if (this is IProjectile projectile && !projectile.IsInShotStartState())
		{
			return new PlayerCollision(false, false);
		}
		Point obj = CalcObjMiddle();
		Point middle = link.GetMiddle();
		Point box = new Point(9, 9);
		if (!DoObjectsCollide(obj, middle, box, out var distance))
		{
			return new PlayerCollision(false, false);
		}
		CollisionContext context = new CollisionContext(ObjectSlot.NoneFound, (DamageType)0, 0, distance);
		if (ObjType < ObjType.FlyingRock)
		{
			Shove(context);
			link.BeHarmed(this);
			return new PlayerCollision(true, false);
		}
		ObjType objType = ObjType;
		bool flag = ((objType == ObjType.Fireball2 || objType == ObjType.Merchant) ? true : false);
		if (flag || link.GetState() != 0)
		{
			Shove(context);
			link.BeHarmed(this);
			return new PlayerCollision(true, true);
		}
		if (((Facing | link.Facing) & Direction.VerticalMask) != Direction.VerticalMask && ((Facing | link.Facing) & Direction.HorizontalMask) != Direction.HorizontalMask)
		{
			Shove(context);
			link.BeHarmed(this);
			return new PlayerCollision(true, true);
		}
		if (this is IBlockableProjectile { RequiresMagicShield: not false } && !Game.World.HasItem(ItemSlot.MagicShield))
		{
			Shove(context);
			link.BeHarmed(this);
			return new PlayerCollision(true, true);
		}
		Game.Sound.PlayEffect(SoundEffect.Parry);
		return new PlayerCollision(false, true);
	}

	protected Direction CheckWorldMarginH(int x, Direction dir, bool adjust)
	{
		CheckWorldReason reason;
		return CheckWorldMarginH(x, dir, adjust, out reason);
	}

	protected Direction CheckWorldMarginH(int x, Direction dir, bool adjust, out CheckWorldReason reason)
	{
		Direction direction = Direction.Left;
		reason = CheckWorldReason.None;
		if (adjust)
		{
			x += 11;
		}
		if (x > Game.World.MarginLeft)
		{
			if (adjust)
			{
				x -= 23;
			}
			direction = Direction.Right;
			if (x < Game.World.MarginRight)
			{
				reason = CheckWorldReason.InBounds;
				return dir;
			}
		}
		reason = CheckWorldReason.OutOfBounds;
		if ((dir & direction) == 0)
		{
			return dir;
		}
		return Direction.None;
	}

	protected Direction CheckWorldMarginV(int y, Direction dir, bool adjust)
	{
		CheckWorldReason reason;
		return CheckWorldMarginV(y, dir, adjust, out reason);
	}

	protected Direction CheckWorldMarginV(int y, Direction dir, bool adjust, out CheckWorldReason reason)
	{
		Direction direction = Direction.Up;
		reason = CheckWorldReason.None;
		if (adjust)
		{
			y += 15;
		}
		if (y > Game.World.MarginTop)
		{
			if (adjust)
			{
				y -= 33;
			}
			direction = Direction.Down;
			if (y < Game.World.MarginBottom)
			{
				reason = CheckWorldReason.InBounds;
				return dir;
			}
		}
		reason = CheckWorldReason.OutOfBounds;
		if ((dir & direction) == 0)
		{
			return dir;
		}
		return Direction.None;
	}

	protected Direction CheckWorldMargin(Direction dir)
	{
		CheckWorldReason reason;
		return CheckWorldMargin(dir, out reason);
	}

	protected Direction CheckWorldMargin(Direction dir, out CheckWorldReason reason)
	{
		ObjectSlot curObjectSlot = Game.World.CurObjectSlot;
		bool adjust = curObjectSlot > ObjectSlot.Buffer || this is LadderActor;
		if (curObjectSlot >= ObjectSlot.Player)
		{
			adjust = false;
		}
		dir = CheckWorldMarginH(X, dir, adjust, out reason);
		return CheckWorldMarginV(Y, dir, adjust, out reason);
	}

	protected Direction CheckTileCollision(Direction dir)
	{
		if (TileOffset != 0)
		{
			return dir;
		}
		if (dir != 0)
		{
			return FindUnblockedDir(dir, TileCollisionStep.CheckTile);
		}
		dir = (Direction)Moving;
		return FindUnblockedDir(dir, TileCollisionStep.NextDir);
	}

	protected virtual Direction CheckWorldBounds(Direction dir)
	{
		dir = CheckWorldMargin(dir);
		if (dir != 0)
		{
			Facing = dir;
			return dir;
		}
		return dir;
	}

	protected Direction GetSingleMoving()
	{
		return ((Direction)Moving).GetOrdinal().GetOrdDirection();
	}

	protected Direction FindUnblockedDir(Direction dir, TileCollisionStep firstStep)
	{
		int seq = 0;
		bool flag = firstStep == TileCollisionStep.NextDir;
		do
		{
			if (!flag && !Game.World.CollidesWithTileMoving(X, Y, dir, false).Collides)
			{
				dir = CheckWorldBounds(dir);
				if (dir != 0)
				{
					return dir;
				}
			}
			flag = false;
			dir = GetNextAltDir(ref seq, dir);
		}
		while (seq != 0);
		return dir;
	}

	protected void TurnToUnblockedDir()
	{
		if (TileOffset != 0)
		{
			return;
		}
		Direction direction = Direction.None;
		int seq = 0;
		while (true)
		{
			direction = GetNextAltDir(ref seq, direction);
			if (direction == Direction.None)
			{
				return;
			}
			if (!Game.World.CollidesWithTileMoving(X, Y, direction, IsPlayer))
			{
				direction = CheckWorldMargin(direction);
				if (direction != 0)
				{
					break;
				}
			}
		}
		Facing = direction;
	}

	private Direction GetNextAltDir(ref int seq, Direction dir)
	{
		ReadOnlySpan<Direction> readOnlySpan = ((ReadOnlySpan<Direction>)new Direction[] { (Direction)8, (Direction)4, (Direction)2, (Direction)1 });
		switch (seq++)
		{
		case 0:
		{
			int num = 0;
			if ((Dice.Now.GetByte() & 1) == 0)
			{
				num++;
			}
			if (Facing.IsVertical())
			{
				num += 2;
			}
			return readOnlySpan[num];
		}
		case 1:
			return dir.GetOppositeDirection();
		case 2:
			Facing = Facing.GetOppositeDirection();
			return Facing;
		default:
			seq = 0;
			return Direction.None;
		}
	}

	protected Direction StopAtPersonWall(Direction dir)
	{
		if (Y < 142 && dir.HasFlag(Direction.Up))
		{
			return Direction.None;
		}
		return dir;
	}

	protected Direction StopAtPersonWallUW(Direction dir)
	{
		if (Triforge.Zelda1.Game.Cheats.NoClip)
		{
			return dir;
		}
		Actor @object = Game.World.GetObject(ObjectSlot.Monster1);
		if (@object != null && @object.ShouldStopAtPersonWall)
		{
			return StopAtPersonWall(dir);
		}
		return dir;
	}

	protected void ObjMove(int speed)
	{
		if (ShoveDirection != 0)
		{
			ObjShove();
		}
		else if (!IsStunned)
		{
			Direction direction = Direction.None;
			if (Moving != 0)
			{
				direction = ((Direction)Moving).GetOrdinal().GetOrdDirection();
			}
			direction &= Direction.DirectionMask;
			direction = CheckWorldMargin(direction);
			direction = CheckTileCollision(direction);
			MoveDirection(speed, direction);
		}
	}

	protected void MoveDirection(int speed, Direction dir)
	{
		int align = (IsPlayer ? 8 : 16);
		MoveWhole(speed, dir, align);
	}

	private void MoveWhole(int speed, Direction dir, int align)
	{
		if (dir != 0)
		{
			MoveFourth(speed, dir, align);
			MoveFourth(speed, dir, align);
			MoveFourth(speed, dir, align);
			MoveFourth(speed, dir, align);
		}
	}

	private void MoveFourth(int speed, Direction dir, int align)
	{
		int fraction = Fraction;
		fraction += (dir.IsGrowing() ? speed : (-speed));
		int num = fraction >> 8;
		Fraction = (byte)((uint)fraction & 0xFFu);
		if (TileOffset != align && TileOffset != -align)
		{
			TileOffset += (sbyte)num;
			Position += (dir.IsHorizontal() ? new Size(num, 0) : new Size(0, num));
		}
	}

	protected void ObjShove()
	{
		if (!ShoveDirection.HasFlag(Direction.ShoveMask))
		{
			if (ShoveDistance != 0)
			{
				MoveShoveWhole();
				return;
			}
			ShoveDirection = Direction.None;
			ShoveDistance = 0;
			return;
		}
		ShoveDirection ^= Direction.ShoveMask;
		bool num = ShoveDirection.IsHorizontal(Direction.DirectionMask);
		bool flag = Facing.IsHorizontal();
		if (num != flag && TileOffset != 0 && !IsPlayer)
		{
			ShoveDirection = Direction.None;
			ShoveDistance = 0;
		}
	}

	protected void MoveShoveWhole()
	{
		Direction direction = ShoveDirection & Direction.DirectionMask;
		for (int i = 0; i < 4; i++)
		{
			if (TileOffset == 0)
			{
				Position = new Point(X & 0xF8, (Y & 0xF8) | 5);
				if ((bool)Game.World.CollidesWithTileMoving(X, Y, direction, IsPlayer))
				{
					ShoveDirection = Direction.None;
					ShoveDistance = 0;
					break;
				}
			}
			if (CheckWorldMargin(direction) == Direction.None || StopAtPersonWallUW(direction) == Direction.None)
			{
				ShoveDirection = Direction.None;
				ShoveDistance = 0;
				break;
			}
			int num = (direction.IsGrowing() ? 1 : (-1));
			ShoveDistance--;
			TileOffset += (sbyte)num;
			if ((TileOffset & 0xF) == 0)
			{
				TileOffset &= 15;
			}
			else if (IsPlayer && (TileOffset & 7) == 0)
			{
				TileOffset &= 7;
			}
			Position += (direction.IsHorizontal() ? new Size(num, 0) : new Size(0, num));
		}
	}

	protected Direction GetXDirToPlayer(int x)
	{
		if (Game.World.GetObservedPlayerPos().X >= x)
		{
			return Direction.Right;
		}
		return Direction.Left;
	}

	protected Direction GetYDirToPlayer(int y)
	{
		if (Game.World.GetObservedPlayerPos().Y >= y)
		{
			return Direction.Down;
		}
		return Direction.Up;
	}

	protected Direction GetXDirToTruePlayer(int x)
	{
		if (Game.Link.X >= x)
		{
			return Direction.Right;
		}
		return Direction.Left;
	}

	protected Direction GetYDirToTruePlayer(int y)
	{
		if (Game.Link.Y >= y)
		{
			return Direction.Down;
		}
		return Direction.Up;
	}

	private Direction GetDir8ToPlayer(int x, int y)
	{
		Point observedPlayerPos = Game.World.GetObservedPlayerPos();
		Direction direction = Direction.None;
		if (observedPlayerPos.Y < y)
		{
			direction |= Direction.Up;
		}
		else if (observedPlayerPos.Y > y)
		{
			direction |= Direction.Down;
		}
		if (observedPlayerPos.X < x)
		{
			direction |= Direction.Left;
		}
		else if (observedPlayerPos.X > x)
		{
			direction |= Direction.Right;
		}
		return direction;
	}

	protected Direction TurnTowardsPlayer8(int x, int y, Direction facing)
	{
		Direction dir8ToPlayer = GetDir8ToPlayer(x, y);
		uint direction8Ord = (uint)facing.GetDirection8Ord();
		direction8Ord = (direction8Ord + 1) % 8;
		for (int i = 0; i < 3; i++)
		{
			if (direction8Ord.GetDirection8() == dir8ToPlayer)
			{
				return facing;
			}
			direction8Ord = (direction8Ord - 1) % 8;
		}
		direction8Ord = (direction8Ord + 1) % 8;
		for (int j = 0; j < 3; j++)
		{
			Direction direction = direction8Ord.GetDirection8();
			if ((direction & dir8ToPlayer) != 0 && (direction | dir8ToPlayer) < (Direction.HorizontalMask | Direction.Down))
			{
				return direction;
			}
			direction8Ord = (direction8Ord + 1) % 8;
		}
		direction8Ord = (direction8Ord - 1) % 8;
		return direction8Ord.GetDirection8();
	}

	protected static Direction TurnRandomly8(Direction facing)
	{
		byte @byte = Dice.Now.GetByte();
		if (@byte < 160)
		{
			if (@byte >= 80)
			{
				return facing.GetNextDirection8();
			}
			return facing.GetPrevDirection8();
		}
		return facing;
	}

	protected ObjectSlot Shoot(ObjType shotType, int x, int y, Direction facing)
	{
		if (!Game.World.TryFindEmptyMonsterSlot(out var slot))
		{
			return ObjectSlot.NoneFound;
		}
		ObjectSlot curObjectSlot = Game.World.CurObjectSlot;
		int activeShots = Game.World.ActiveShots;
		Actor @object = Game.World.GetObject(curObjectSlot);
		Actor actor = ((shotType == ObjType.Boomerang) ? GlobalFunctions.MakeBoomerang(Game, x, y, facing, 81, 2.5f, @object, slot) : GlobalFunctions.MakeProjectile(Game.World, shotType, x, y, facing, slot));
		int activeShots2 = Game.World.ActiveShots;
		if (activeShots != activeShots2 && activeShots2 > 4)
		{
			actor.Delete();
			return ObjectSlot.NoneFound;
		}
		Game.World.SetObject(slot, actor);
		actor.ObjTimer = 0;
		return slot;
	}

	protected ObjectSlot ShootFireball(ObjType type, int x, int y)
	{
		return Game.ShootFireball(type, x, y);
	}
}
