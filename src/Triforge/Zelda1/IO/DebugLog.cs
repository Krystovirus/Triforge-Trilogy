using System;
using System.Diagnostics;
using System.Runtime.CompilerServices;

namespace Triforge.Zelda1.IO;

internal sealed class DebugLog
{
	private readonly string _name;

	public DebugLog(string name, DebugLogDestination destination = DebugLogDestination.None)
	{
		_name = name;
	}

	public DebugLog(string name, string part, DebugLogDestination destination = DebugLogDestination.None)
		: this(name + "." + part, destination)
	{
	}

	[Conditional("TRACE_ZELDA1")]
	public void Write(string text)
	{
		Console.WriteLine(_name + ": " + text);
	}

	[Conditional("TRACE_ZELDA1")]
	public void Write(string where, string text)
	{
		Console.WriteLine($"{_name}.{where}: {text}");
	}

	[Conditional("TRACE_ZELDA1")]
	public void Error(string text)
	{
		Console.WriteLine(_name + ": " + text);
	}

	public FunctionLog CreateFunctionLog([CallerMemberName] string where = "")
	{
		return new FunctionLog(this, where);
	}
}
