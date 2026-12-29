using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct LevelPersonStrings
{
	public unsafe fixed byte StringIds[24];

	public unsafe ReadOnlySpan<byte> GetStringIds(int levelTableIndex)
	{
		fixed (byte* ptr = StringIds)
		{
			return new ReadOnlySpan<byte>(ptr + levelTableIndex * 8, 8);
		}
	}
}
