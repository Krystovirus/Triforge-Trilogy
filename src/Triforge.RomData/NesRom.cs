using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace Triforge.RomData;

public sealed class NesRom
{
	private const int HeaderSize = 16;

	private const int TrainerSize = 512;

	private const int PrgBank = 16384;

	private const int ChrBank = 8192;

	public static readonly IReadOnlyList<NesVersion> Known = new NesVersion[5]
	{
		new NesVersion(1071805179u, ZeldaGameId.Zelda1, "us", "USA", true),
		new NesVersion(3942116722u, ZeldaGameId.Zelda1, "us", "USA, Rev 1"),
		new NesVersion(3293720654u, ZeldaGameId.Zelda1, "ru", "Russian translation", true),
		new NesVersion(3123849317u, ZeldaGameId.Zelda2, "us", "USA", true),
		new NesVersion(1708356326u, ZeldaGameId.Zelda2, "ru", "Russian translation", true)
	};

	public byte[] Prg { get; }

	public byte[] Chr { get; }

	public uint Crc32 { get; }

	public NesVersion Version { get; }

	public static string NameOf(ZeldaGameId game)
	{
		return game switch
		{
			ZeldaGameId.Zelda1 => "The Legend of Zelda", 
			ZeldaGameId.Zelda2 => "Zelda II: The Adventure of Link", 
			_ => "A Link to the Past", 
		};
	}

	public static bool Is(ReadOnlySpan<byte> file)
	{
		if (file.Length > 16 && file[0] == 78 && file[1] == 69 && file[2] == 83)
		{
			return file[3] == 26;
		}
		return false;
	}

	public NesRom(byte[] file)
	{
		if (!Is(file))
		{
			throw new InvalidDataException("This file is not an NES ROM.");
		}
		int num = 16 + (((file[6] & 4u) != 0) ? 512 : 0);
		int num2 = file[4] * 16384;
		int num3 = file[5] * 8192;
		if (file.Length < num + num2 + num3)
		{
			throw new InvalidDataException("This NES ROM is cut short: a part of it is missing.");
		}
		Prg = file.AsSpan(num, num2).ToArray();
		Chr = file.AsSpan(num + num2, num3).ToArray();
		Crc32 = ~Add(Add(uint.MaxValue, Prg), Chr);
		Version = Known.FirstOrDefault((NesVersion v) => v.Crc32 == Crc32);
	}

	private static uint Add(uint crc, ReadOnlySpan<byte> bytes)
	{
		ReadOnlySpan<byte> readOnlySpan = bytes;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			byte b = readOnlySpan[i];
			crc ^= b;
			for (int j = 0; j < 8; j++)
			{
				crc = (((crc & (true ? 1u : 0u)) != 0) ? ((crc >> 1) ^ 0xEDB88320u) : (crc >> 1));
			}
		}
		return crc;
	}
}
