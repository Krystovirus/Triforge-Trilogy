using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class BlueWizzrobeActor : BlueWizzrobeBase
{
	private readonly SpriteAnimator _animator;

	public BlueWizzrobeActor(Game game, int x, int y)
		: base(game, ObjType.BlueWizzrobe, x, y)
	{
		_animator = new SpriteAnimator
		{
			DurationFrames = 16,
			Time = 0
		};
	}

	public override void Update()
	{
		if (base.Game.World.HasItem(ItemSlot.Clock))
		{
			FlashTimer = 0;
			AnimateAndCheckCollisions();
			return;
		}
		MoveOrTeleport();
		TryShooting();
		if ((FlashTimer & 1) == 0)
		{
			AnimateAndCheckCollisions();
		}
		SetFacingAnimation();
	}

	public override void Draw()
	{
		if ((FlashTimer & 1) == 0 && Facing != 0)
		{
			Palette palette = CalcPalette(Palette.Blue);
			_animator.Draw(TileSheet.Npcs, base.X, base.Y, palette);
		}
	}

	private void SetFacingAnimation()
	{
		int ordinal = Facing.GetOrdinal();
		_animator.Animation = Graphics.GetAnimation(TileSheet.Npcs, BlueWizzrobeBase.WizzrobeAnimMap[ordinal]);
	}

	private void AnimateAndCheckCollisions()
	{
		_animator.Advance();
		CheckWizzrobeCollisions();
	}
}
