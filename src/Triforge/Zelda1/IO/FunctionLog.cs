using System.Diagnostics;

namespace Triforge.Zelda1.IO;

internal readonly record struct FunctionLog(DebugLog Log, string Where)
{
	[Conditional("TRACE_ZELDA1")]
	public void Write(string text)
	{
	}
}
