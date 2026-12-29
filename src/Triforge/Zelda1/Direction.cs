using System;

namespace Triforge.Zelda1;

[Flags]
internal enum Direction
{
	None = 0,
	Right = 1,
	Left = 2,
	Down = 4,
	Up = 8,
	DirectionMask = 0xF,
	ShoveMask = 0x80,
	FullMask = 0xFF,
	VerticalMask = 0xC,
	HorizontalMask = 3,
	OppositeVerticals = 0xC,
	OppositeHorizontals = 3
}
