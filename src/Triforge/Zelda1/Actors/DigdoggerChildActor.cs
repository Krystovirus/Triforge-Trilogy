using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class DigdoggerChildActor : DigdoggerActorBase
{
	private readonly SpriteAnimator _animator;

	private DigdoggerChildActor(Game game, int x, int y)
		: base(game, ObjType.LittleDigdogger, x, y)
	{
		TargetSpeedFix = 384;
		_animator = new SpriteAnimator(TileSheet.Boss, AnimationId.LinkWalk_LittleShield_Right)
		{
			DurationFrames = 12,
			Time = 0
		};
	}

	public static DigdoggerChildActor Make(Game game, int x, int y)
	{
		return new DigdoggerChildActor(game, x, y);
	}

	public override void Update()
	{
		if (!base.IsStunned)
		{
			UpdateMove();
		}
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			Facing = Facing.GetOppositeDir8();
		}
		CheckCollisions();
		_animator.Advance();
	}

	public override void Draw()
	{
		Palette palette = CalcPalette(Palette.SeaPal);
		_animator.Draw(TileSheet.Boss, base.X, base.Y, palette);
	}
}
