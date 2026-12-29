using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct CaveSpecListStruct : ILoadVariableLengthData<CaveSpecList>
{
	public readonly int Count;

	public readonly CaveSpecList LoadVariableData(ReadOnlySpan<byte> buf)
	{
		CaveSpec[] frames = MemoryMarshal.Cast<byte, CaveSpec>(buf).Slice(0, Count).ToArray();
		return new CaveSpecList(this, frames);
	}
}
