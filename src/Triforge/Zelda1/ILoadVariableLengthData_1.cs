using System;

namespace Triforge.Zelda1;

internal interface ILoadVariableLengthData<out T>
{
	T LoadVariableData(ReadOnlySpan<byte> buf);
}
