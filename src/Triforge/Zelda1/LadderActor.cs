using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class LadderActor : Actor
{
	public LadderStates State = LadderStates.Unknown1;

	private readonly SpriteImage _image;

	public LadderActor(Game game, int x, int y)
		: base(game, ObjType.Ladder, x, y)
	{
		Facing = base.Game.Link.Facing;
		Decoration = 0;
		_image = new SpriteImage(TileSheet.PlayerAndItems, AnimationId.Ladder);
	}

	public override void Update()
	{
	}

	public override void Draw()
	{
		_image.Draw(TileSheet.PlayerAndItems, base.X, base.Y, Palette.Player);
	}
}
