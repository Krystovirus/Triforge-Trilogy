using System;

namespace Triforge.Classic;

[Flags]
public enum ClassicButtons
{
	None = 0,
	Right = 1,
	Left = 2,
	Down = 4,
	Up = 8,
	Start = 0x10,
	Select = 0x20,
	B = 0x40,
	A = 0x80,
	ItemBefore = 0x100,
	ItemAfter = 0x200
}
