using System.IO;
using System.Runtime.CompilerServices;

namespace Triforge.Zelda1.Extract;

internal sealed class OptionsStream : MemoryStream
{
	private readonly string _name;
	private readonly Options _options;

	public OptionsStream(string name, Options options)
	{
		_name = name;
		_options = options;
	}

	protected override void Dispose(bool disposing)
	{
		_options.AddFile(_name, ToArray());
		base.Dispose(disposing);
	}
}
