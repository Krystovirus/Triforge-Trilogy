using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class StandingFireActor : Actor
{
	private readonly SpriteAnimator _animator;

	public override bool IsReoccuring => false;

	public StandingFireActor(Game game, int x, int y)
		: base(game, ObjType.StandingFire, x, y)
	{
		_animator = new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Fire)
		{
			DurationFrames = 12,
			Time = 0
		};
	}

	public override void Update()
	{
		CheckPlayerCollision();
		_animator.Advance();
	}

	public override void Draw()
	{
		Graphics.Burning = true;
		_animator.Draw(TileSheet.PlayerAndItems, base.X, base.Y, Palette.Red);
		Graphics.Burning = false;
	}
}
