using System;

namespace Triforge.Zelda1.Render;

[Flags]
internal enum DrawingFlags
{
	None = 0,
	FlipHorizontal = 1,
	FlipVertical = 2,
	NoTransparency = 4
}
