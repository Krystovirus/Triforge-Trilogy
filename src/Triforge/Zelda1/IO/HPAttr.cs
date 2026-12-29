using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct HPAttr
{
	public byte Data;

	public readonly int GetHP(int type)
	{
		if ((type & 1) == 0)
		{
			return Data & 0xF0;
		}
		return Data << 4;
	}
}
