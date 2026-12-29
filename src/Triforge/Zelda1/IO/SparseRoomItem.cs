using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct SparseRoomItem
{
	public readonly byte roomId;

	public readonly byte x;

	public readonly byte y;

	public readonly byte itemId;

	public readonly ItemId AsItemId => (ItemId)itemId;
}
