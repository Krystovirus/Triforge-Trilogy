using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct PaletteSet
{
	public readonly int Length;

	public readonly int Start;

	public unsafe fixed byte PaletteA[4];

	public unsafe fixed byte PaletteB[4];

	public unsafe ReadOnlySpan<byte> GetPalette(int i)
	{
		if (Length != 2)
		{
			throw new ArgumentOutOfRangeException();
		}
		fixed (byte* ptr = PaletteA)
		{
			fixed (byte* ptr2 = PaletteB)
			{
				return new ReadOnlySpan<byte>((i == 0) ? ptr : ptr2, 4);
			}
		}
	}
}
