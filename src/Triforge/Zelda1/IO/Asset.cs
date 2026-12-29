using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Triforge.Classic;
using Triforge.Zelda1.Extract;

namespace Triforge.Zelda1.IO;

[DebuggerDisplay("{Filename}")]
internal readonly struct Asset
{
	[Unkept]
	private static Dictionary<string, byte[]> s_all = new Dictionary<string, byte[]>();

	private readonly byte[] _data;

	public string Filename { get; }

	public Asset(string filename)
	{
		Filename = filename;
		if (!s_all.TryGetValue(filename, out byte[] value))
		{
			throw new InvalidDataException("The game has no part named " + filename + ".");
		}
		_data = value;
	}

	public static void Load(byte[] prg)
	{
		s_all = LozExtractor.Extract(prg);
	}

	public byte[] ReadAllBytes()
	{
		return _data;
	}

	public MemoryStream GetStream()
	{
		return new MemoryStream(_data);
	}
}
