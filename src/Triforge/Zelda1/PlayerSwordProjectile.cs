using Triforge.Zelda1.Actors;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class PlayerSwordProjectile : Projectile, IBlockableProjectile
{
	private int _distance;

	private readonly SpriteImage _image;

	public bool RequiresMagicShield => true;

	public PlayerSwordProjectile(Game game, int x, int y, Direction direction)
		: base(game, ObjType.PlayerSwordShot, x, y)
	{
		Facing = direction;
		Decoration = 0;
		int ordinal = Facing.GetOrdinal();
		AnimationId id = PlayerSwordActor.SwordAnimMap[ordinal];
		_image = new SpriteImage(TileSheet.PlayerAndItems, id);
	}

	public override void Update()
	{
		switch (State)
		{
		case ProjectileState.Flying:
			UpdateFlying();
			break;
		case ProjectileState.Spreading:
			UpdateSpreading();
			break;
		case ProjectileState.Bounce:
			UpdateBounce();
			break;
		case ProjectileState.Spark:
			break;
		}
	}

	private void UpdateFlying()
	{
		if (CheckWorldMargin(Facing) == Direction.None)
		{
			if (base.IsPlayerWeapon)
			{
				SpreadOut();
			}
			else
			{
				Delete();
			}
		}
		else
		{
			Move(192);
			CheckPlayer();
		}
	}

	private void UpdateSpreading()
	{
		if (_distance == 21)
		{
			Delete();
		}
		else
		{
			_distance++;
		}
	}

	public override void Draw()
	{
		int num = base.Game.FrameCounter % 4;
		Palette palette = (Palette)(4 + num);
		int num2 = (Facing.IsHorizontal() ? 3 : 0);
		if (State == ProjectileState.Flying)
		{
			int num3 = (16 - _image.Animation.Width) / 2;
			_image.Draw(TileSheet.PlayerAndItems, base.X + num3, base.Y + num2, palette);
		}
		else if (_distance != 0)
		{
			int num4 = _distance - 1;
			int x = base.X - 2 - num4 + 4;
			int x2 = base.X + 2 + num4 + 4;
			int y = base.Y - 2 - num4 + num2;
			int y2 = base.Y + 2 + num4 + num2;
			_image.Draw(TileSheet.PlayerAndItems, x, y, palette);
			_image.Draw(TileSheet.PlayerAndItems, x2, y, palette, DrawingFlags.FlipHorizontal);
			_image.Draw(TileSheet.PlayerAndItems, x, y2, palette, DrawingFlags.FlipVertical);
			_image.Draw(TileSheet.PlayerAndItems, x2, y2, palette, DrawingFlags.FlipHorizontal | DrawingFlags.FlipVertical);
		}
	}

	public void SpreadOut()
	{
		State = ProjectileState.Spreading;
		_distance = 0;
		_image.Animation = Graphics.GetAnimation(TileSheet.PlayerAndItems, AnimationId.Slash);
	}
}
