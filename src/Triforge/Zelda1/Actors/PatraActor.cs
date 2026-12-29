using System;
using System.Collections.Immutable;
using System.Linq;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class PatraActor : FlyingActor
{
	private const int PatraX = 128;

	private const int PatraY = 112;

	private const ObjectSlot FirstChildSlot = ObjectSlot.Monster2;

	private const ObjectSlot LastChildSlot = ObjectSlot.Monster10;

	private static readonly ImmutableArray<AnimationId> _patraAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_BigShield_Left,
		AnimationId.LinkWalk_BigShield_Left
	});

	private static readonly FlyerSpec _patraSpec = new FlyerSpec(_patraAnimMap, TileSheet.Boss, Palette.Blue, 64);

	private int _xMove;

	private int _yMove;

	private int _maneuverState;

	private int _childStateTimer;

	public static int[] PatraAngle = new int[9];

	public static int[] PatraState = new int[9];

	public override bool IsReoccuring => false;

	private PatraActor(Game game, ObjType type, int x = 128, int y = 112)
		: base(game, type, _patraSpec, x, y)
	{
		InvincibilityMask = 254;
		Facing = Direction.Up;
		CurSpeed = 31;
		base.Game.Sound.PlayEffect(SoundEffect.BossRoar3, true, 4);
		Array.Fill(PatraAngle, 0);
		Array.Fill(PatraState, 0);
	}

	public static PatraActor MakePatra(Game game, PatraType patraType)
	{
		PatraActor patraActor = new PatraActor(game, patraType switch
		{
			PatraType.Circle => ObjType.Patra1, 
			PatraType.Spin => ObjType.Patra2, 
			_ => throw new ArgumentOutOfRangeException("patraType", patraType, "patraType unknown."), 
		});
		game.World.SetObject(ObjectSlot.Monster1, patraActor);
		for (ObjectSlot objectSlot = ObjectSlot.Monster2; objectSlot <= ObjectSlot.Monster10; objectSlot++)
		{
			PatraChildActor obj = PatraChildActor.Make(game, patraType);
			game.World.SetObject(objectSlot, obj);
		}
		return patraActor;
	}

	public int GetXMove()
	{
		return _xMove;
	}

	public int GetYMove()
	{
		return _yMove;
	}

	public int GetManeuverState()
	{
		return _maneuverState;
	}

	public override void Update()
	{
		if (_childStateTimer > 0)
		{
			_childStateTimer--;
		}
		int x = base.X;
		int y = base.Y;
		UpdateStateAndMove();
		_xMove = base.X - x;
		_yMove = base.Y - y;
		if (base.Game.World.GetMonsters<PatraChildActor>(true).Any())
		{
			CheckPlayerCollision();
		}
		else
		{
			CheckCollisions();
			PlayBossHitSoundIfHit();
			PlayBossHitSoundIfDied();
		}
		if (_childStateTimer == 0 && PatraAngle[2] == 0)
		{
			_maneuverState ^= 1;
			_childStateTimer = 255;
		}
	}

	protected override void UpdateFullSpeedImpl()
	{
		byte @byte = Dice.Now.GetByte();
		GoToState((@byte >= 64) ? FlyingActorState.Chase : FlyingActorState.Turn, 8);
	}
}
