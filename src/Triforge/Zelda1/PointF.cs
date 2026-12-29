using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{X},{Y}")]
internal struct PointF
{
	public static readonly PointF Empty = new PointF(0f, 0f);

	public float X;

	public float Y;

	public PointF(float x, float y)
	{
		X = x;
		Y = y;
	}
}
