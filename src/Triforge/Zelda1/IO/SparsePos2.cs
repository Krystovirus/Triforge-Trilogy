using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct SparsePos2
{
	public byte roomId;

	public byte x;

	public byte y;
}
