using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{X},{Y}")]
internal struct Point
{
	public static readonly Point Empty = new Point(0, 0);

	public int X;

	public int Y;

	public Point(int x, int y)
	{
		X = x;
		Y = y;
	}

	public static Point Add(Point pt, Size sz)
	{
		return new Point(pt.X + sz.Width, pt.Y + sz.Height);
	}

	public static Point operator +(Point pt, Size sz)
	{
		return Add(pt, sz);
	}

	public static bool operator ==(Point left, Point right)
	{
		if (left.X == right.X)
		{
			return left.Y == right.Y;
		}
		return false;
	}

	public static bool operator !=(Point left, Point right)
	{
		return !(left == right);
	}

	public override string ToString()
	{
		return $"({X},{Y})";
	}
}
