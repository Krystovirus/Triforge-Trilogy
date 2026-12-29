using Triforge.Zelda1.Render;

namespace Triforge.Zelda1.UI;

internal abstract class Menu
{
	public abstract void Update();

	public abstract void Draw();

	protected static void DrawFileIcon(PlayerProfile profile, int x, int y, int quest)
	{
		if (quest == 1)
		{
			Graphics.GetSpriteImage(TileSheet.PlayerAndItems, AnimationId.SwordItem).Draw(TileSheet.PlayerAndItems, x + 12, y - 3, Palette.SeaPal);
		}
		profile.SetPlayerColor();
		Graphics.GetSpriteImage(TileSheet.PlayerAndItems, AnimationId.LinkWalk_NoShield_Down).Draw(TileSheet.PlayerAndItems, x, y, Palette.Player);
	}
}
