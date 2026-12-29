using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{X},{Y},{Width},{Height}")]
internal struct Rectangle
{
	public static readonly Rectangle Empty = new Rectangle(0, 0, 0, 0);

	public int X;

	public int Y;

	public int Width;

	public int Height;

	public int Right => X + Width;

	public int Bottom => Y + Height;

	public Size Size => new Size(Width, Height);

	public Rectangle(int x, int y, int width, int height)
	{
		X = x;
		Y = y;
		Width = width;
		Height = height;
	}

	public Rectangle(Point point, Size size)
	{
		X = point.X;
		Y = point.Y;
		Width = size.Width;
		Height = size.Height;
	}
}
