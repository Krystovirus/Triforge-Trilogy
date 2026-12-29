using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.Actors;

internal sealed class GuardFireActor : Actor
{
	private readonly SpriteAnimator _animator;

	public override bool IsReoccuring => false;

	public GuardFireActor(Game game, int x, int y)
		: base(game, ObjType.GuardFire, x, y)
	{
		_animator = new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Fire)
		{
			DurationFrames = 12,
			Time = 0
		};
	}

	public override void Update()
	{
		_animator.Advance();
		CheckCollisions();
		if (Decoration != 0)
		{
			DeadDummyActor deadDummyActor = new DeadDummyActor(base.Game, base.X, base.Y);
			base.Game.World.SetObject(base.Game.World.CurObjectSlot, deadDummyActor);
			deadDummyActor.Decoration = Decoration;
		}
	}

	public override void Draw()
	{
		Graphics.Burning = true;
		_animator.Draw(TileSheet.PlayerAndItems, base.X, base.Y, Palette.Red);
		Graphics.Burning = false;
	}
}
