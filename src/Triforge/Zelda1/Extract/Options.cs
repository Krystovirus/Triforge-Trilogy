using System.Collections.Generic;
using System.IO;

namespace Triforge.Zelda1.Extract;

internal sealed class Options
{
	private const int FileHeader = 16;

	private readonly byte[] _rom;

	public readonly Dictionary<string, byte[]> Files = new Dictionary<string, byte[]>();

	public Options(byte[] prg)
	{
		_rom = new byte[16 + prg.Length];
		prg.CopyTo(_rom, 16);
	}

	public Stream OpenRom()
	{
		return new MemoryStream(_rom, false);
	}

	public void AddFile(string name, byte[] data)
	{
		Files[name] = data;
	}

	public void AddFile(string name, Bitmap picture)
	{
		Files[name] = picture.ToBytes();
	}

	public OptionsStream AddStream(string name)
	{
		return new OptionsStream(name, this);
	}
}
