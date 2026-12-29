using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct SparseMaze
{
	public readonly byte roomId;

	public readonly byte exitDir;

	public unsafe fixed byte path[4];

	public readonly Direction ExitDirection => (Direction)exitDir;

	public unsafe readonly ReadOnlySpan<Direction> Paths => new Direction[4]
	{
		(Direction)path[0],
		(Direction)path[1],
		(Direction)path[2],
		(Direction)path[3]
	};
}
