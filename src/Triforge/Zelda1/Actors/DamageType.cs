using System;

namespace Triforge.Zelda1.Actors;

[Flags]
internal enum DamageType
{
	Sword = 1,
	Boomerang = 2,
	Arrow = 4,
	Bomb = 8,
	MagicWave = 0x10,
	Fire = 0x20
}
