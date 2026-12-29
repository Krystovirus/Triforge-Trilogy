using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class SpriteImage
{
	public SpriteAnimation Animation;

	public SpriteImage()
	{
	}

	public SpriteImage(SpriteAnimation animation)
	{
		Animation = animation;
	}

	public SpriteImage(TileSheet sheet, AnimationId id)
	{
		Animation = Graphics.GetAnimation(sheet, id);
	}

	public void Draw(TileSheet sheetSlot, int x, int y, Palette palette, DrawingFlags flags = DrawingFlags.None)
	{
		Graphics.DrawSpriteTile(sheetSlot, Animation.FrameA.X, Animation.FrameA.Y, Animation.Width, Animation.Height, x, y, palette, Animation.FrameA.DrawingFlags | flags);
	}
}
