using System.Collections.Immutable;
using System.Runtime.InteropServices;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class DigdoggerActor : DigdoggerActorBase
{
	private static readonly ImmutableArray<byte> _palette = ImmutableCollectionsMarshal.AsImmutableArray(new byte[4] { 0, 23, 39, 48 });

	private static readonly ImmutableArray<int> _offsetsX = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 0, 16, 0, -16 });

	private static readonly ImmutableArray<int> _offsetsY = ImmutableCollectionsMarshal.AsImmutableArray(new int[4] { 0, 16, -16, 16 });

	private readonly SpriteAnimator _animator;

	private readonly SpriteAnimator _littleAnimator;

	private readonly int _childCount;

	private bool _updateBig;

	public override bool IsReoccuring => false;

	private DigdoggerActor(Game game, int x, int y, int childCount)
		: base(game, ObjType.Digdogger1, x, y)
	{
		_childCount = childCount;
		_updateBig = true;
		_animator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_NoShield_Up)
		{
			DurationFrames = 12,
			Time = 0
		};
		_littleAnimator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_LittleShield_Right)
		{
			DurationFrames = 12,
			Time = 0
		};
		Graphics.SetPaletteIndexed(Palette.SeaPal, _palette);
		Graphics.UpdatePalettes();
	}

	public static DigdoggerActor Make(Game game, int x, int y, int childCount)
	{
		return new DigdoggerActor(game, x, y, childCount);
	}

	public override void Update()
	{
		if (!base.IsStunned)
		{
			if (base.Game.World.RecorderUsed == 0)
			{
				UpdateMove();
			}
			else
			{
				UpdateSplit();
			}
		}
		if (_updateBig)
		{
			int x = base.X;
			int y = base.Y;
			for (int i = 0; i < 4; i++)
			{
				base.X += _offsetsX[i];
				base.Y += _offsetsY[i];
				if (CheckWorldMargin(Facing) == Direction.None)
				{
					Facing = Facing.GetOppositeDir8();
				}
				CheckCollisions();
			}
			base.X = x;
			base.Y = y;
			_animator.Advance();
		}
		_littleAnimator.Advance();
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(Palette.SeaPal);
		if (_updateBig)
		{
			_animator.Draw(TileSheet.Boss, base.X, base.Y, palette);
		}
		_littleAnimator.Draw(TileSheet.Boss, base.X + 8, base.Y + 8, palette);
	}

	private void UpdateSplit()
	{
		if (base.Game.World.RecorderUsed == 1)
		{
			base.ObjTimer = 64;
			base.Game.World.RecorderUsed = 2;
			return;
		}
		_updateBig = false;
		if (base.ObjTimer != 0)
		{
			if ((base.ObjTimer & 7) == 0)
			{
				IsChild = !IsChild;
				if (!IsChild)
				{
					_updateBig = true;
				}
			}
			return;
		}
		base.Game.World.RecorderUsed = 1;
		base.Game.World.RoomObjCount = _childCount;
		for (int i = 1; i <= _childCount; i++)
		{
			DigdoggerChildActor obj = DigdoggerChildActor.Make(base.Game, base.X, base.Y);
			base.Game.World.SetObject((ObjectSlot)i, obj);
		}
		base.Game.Sound.PlayEffect(SoundEffect.BossHit);
		base.Game.Sound.StopEffect(StopEffect.AmbientInstance);
		Delete();
	}
}
