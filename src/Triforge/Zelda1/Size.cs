using System.Diagnostics;

namespace Triforge.Zelda1;

[DebuggerDisplay("{Width},{Height}")]
internal struct Size
{
	public int Width;

	public int Height;

	public Size(int width, int height)
	{
		Width = width;
		Height = height;
	}
}
