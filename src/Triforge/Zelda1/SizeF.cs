using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Width},{Height}")]
internal struct SizeF
{
	public float Width;

	public float Height;

	public SizeF(float width, float height)
	{
		Width = width;
		Height = height;
	}
}
