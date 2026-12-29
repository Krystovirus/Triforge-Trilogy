using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class FlyingRockProjectile : Projectile
{
	private readonly SpriteImage _image;

	public FlyingRockProjectile(Game game, int x, int y, Direction moving)
		: base(game, ObjType.FlyingRock, x, y)
	{
		Facing = moving;
		Decoration = 0;
		_image = new SpriteImage(TileSheet.Npcs, AnimationId.LinkWalk_LittleShield_Left);
	}

	public override void Update()
	{
		switch (State)
		{
		case ProjectileState.Flying:
			UpdateFlying();
			break;
		case ProjectileState.Bounce:
			UpdateBounce();
			break;
		}
	}

	private void UpdateFlying()
	{
		if (base.ObjTimer == 0 && (bool)base.Game.World.CollidesWithTileMoving(base.X, base.Y, Facing, false))
		{
			Delete();
			return;
		}
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			Delete();
			return;
		}
		Move(192);
		CheckPlayer();
	}

	public override void Draw()
	{
		Palette palette = Palette.Player;
		int num = (16 - _image.Animation.Width) / 2;
		_image.Draw(TileSheet.Npcs, base.X + num, base.Y, palette);
	}
}
