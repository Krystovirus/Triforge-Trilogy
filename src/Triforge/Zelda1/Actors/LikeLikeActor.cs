using System;
using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.IO;

namespace Triforge.Zelda1.Actors;

internal sealed class LikeLikeActor : WandererWalkerActor
{
	private static readonly ImmutableArray<AnimationId> _likeLikeAnimMap = ImmutableCollectionsMarshal.AsImmutableArray(new AnimationId[4]
	{
		AnimationId.BowItem,
		AnimationId.BowItem,
		AnimationId.BowItem,
		AnimationId.BowItem
	});

	private static readonly WalkerSpec _likeLikeSpec = new WalkerSpec(_likeLikeAnimMap, 24, Palette.Red, 32);

	private static readonly DebugLog _log = new DebugLog("LikeLikeActor");

	private int _framesHeld;

	private IDisposable? _paralyzedToken;

	public override bool CanHoldRoomItem => true;

	public LikeLikeActor(Game game, int x, int y)
		: base(game, ObjType.LikeLike, _likeLikeSpec, 128, x, y)
	{
		InitCommonFacing();
		SetFacingAnimation();
	}

	public override void Update()
	{
		Link link = base.Game.Link;
		if (_framesHeld == 0)
		{
			MoveIfNeeded();
			Animator.Advance();
			if (CheckCollisions())
			{
				_framesHeld++;
				base.X = link.X;
				base.Y = link.Y;
				link.ObjTimer = 0;
				link.ResetShove();
				_paralyzedToken?.Dispose();
				_paralyzedToken = link.Paralyze();
				Animator.DurationFrames = Animator.Animation.Length * 4;
				Animator.Time = 0;
				Flags |= ActorFlags.DrawAbovePlayer;
			}
		}
		else
		{
			if (Animator.Time / 4 < 3)
			{
				Animator.Advance();
			}
			_framesHeld++;
			if (_framesHeld >= 96)
			{
				base.Game.World.SetItem(ItemSlot.MagicShield, 0);
				_framesHeld = 192;
			}
			CheckCollisions();
			if (Decoration != 0)
			{
				_paralyzedToken?.Dispose();
			}
		}
	}

	public override bool Delete()
	{
		if (base.Delete())
		{
			_paralyzedToken?.Dispose();
			return true;
		}
		return false;
	}
}
