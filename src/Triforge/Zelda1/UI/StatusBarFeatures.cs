using System;

namespace Triforge.Zelda1.UI;

[Flags]
public enum StatusBarFeatures
{
	None = 0,
	Counters = 1,
	Equipment = 2,
	MapCursors = 4,
	All = 7,
	EquipmentAndMap = 6
}
