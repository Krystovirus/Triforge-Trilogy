using System;
using Triforge.Zelda1.Render;

namespace Triforge.Zelda1;

internal sealed class SpriteAnimator
{
	public SpriteAnimation? Animation { get; set; }

	public int Time { get; set; }

	public int DurationFrames { get; set; }

	public SpriteAnimator()
	{
	}

	public SpriteAnimator(TileSheet sheet, AnimationId id)
	{
		Animation = Graphics.GetAnimation(sheet, id);
	}

	public void SetDuration(int frames)
	{
		if (Time >= frames)
		{
			Time = 0;
		}
		DurationFrames = frames;
	}

	public void Advance()
	{
		Time = (Time + 1) % DurationFrames;
	}

	public void AdvanceFrame()
	{
		if (Animation != null && Animation.Length > 0 && DurationFrames > 0)
		{
			int num = DurationFrames / Animation.Length;
			Time = (Time + num) % DurationFrames;
		}
	}

	public void Draw(TileSheet sheetSlot, float x, float y, Palette palette, DrawingFlags flags = DrawingFlags.None)
	{
		Draw(sheetSlot, (int)x, (int)y, palette, flags);
	}

	public void Draw(TileSheet sheetSlot, int x, int y, Palette palette, DrawingFlags flags = DrawingFlags.None)
	{
		if (Animation != null && Animation.Length > 0 && DurationFrames > 0)
		{
			int frame = Animation.Length * Time / DurationFrames;
			DrawFrameInternal(sheetSlot, x, y, palette, frame, flags);
		}
	}

	public void DrawFrame(TileSheet sheetSlot, int x, int y, Palette palette, int frame, DrawingFlags flags = DrawingFlags.None)
	{
		if (Animation != null && Animation.Length > frame)
		{
			DrawFrameInternal(sheetSlot, x, y, palette, frame, flags);
		}
	}

	public void DrawFrameInternal(TileSheet sheetSlot, int x, int y, Palette palette, int frame, DrawingFlags flags)
	{
		SpriteAnimation spriteAnimation = Animation ?? throw new Exception();
		Graphics.DrawSpriteTile(sheetSlot, spriteAnimation.Frames[frame].X, spriteAnimation.Frames[frame].Y, spriteAnimation.Width, spriteAnimation.Height, x, y, palette, spriteAnimation.Frames[frame].DrawingFlags | flags);
	}
}
