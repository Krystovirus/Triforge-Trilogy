using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct SpriteAnimationStruct : ILoadVariableLengthData<SpriteAnimation>
{
	public byte Length;

	public byte Width;

	public byte Height;

	public readonly SpriteAnimation LoadVariableData(ReadOnlySpan<byte> buf)
	{
		SpriteFrame[] frames = MemoryMarshal.Cast<byte, SpriteFrame>(buf).Slice(0, Length).ToArray();
		return new SpriteAnimation(this, frames);
	}
}
