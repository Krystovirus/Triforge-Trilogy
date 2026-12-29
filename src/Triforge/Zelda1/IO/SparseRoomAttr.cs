using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct SparseRoomAttr
{
	public readonly byte roomId;

	public readonly RoomAttrs attrs;
}
