using System;
using System.IO;
using Triforge.Classic;
using Triforge.RomData;
using Triforge.Zelda1;
using Triforge.Zelda2;

namespace Triforge.Host.Classic;

public static class ClassicStart
{
	public static bool Is(string file)
	{
		if (!File.Exists(file))
		{
			return false;
		}
		byte[] array = new byte[32];
		using FileStream fileStream = File.OpenRead(file);
		return NesRom.Is(array.AsSpan(0, fileStream.Read(array)));
	}

	internal static void EnsureSaveFolder(string file)
	{
		if (!File.Exists(file))
			return;
		var rom = new NesRom(File.ReadAllBytes(file));
		var game = rom.Version?.Game ?? ZeldaGameId.LinkToThePast;
		string suffix = game switch
		{
			ZeldaGameId.Zelda1 => "-zelda1",
			ZeldaGameId.Zelda2 => "-zelda2",
			_ => "",
		};
		if (suffix.Length == 0)
			return;
		string legacySaves = Path.Combine(ZeldaGame.GameFolders.Profile, "saves");
		ZeldaGame.GameFolders.SavesSuffix = suffix;
		string targetSaves = ZeldaGame.GameFolders.Saves;
		string savName = game == ZeldaGameId.Zelda1 ? "zelda1.sav" : "zelda2.sav";
		string legacyFile = Path.Combine(legacySaves, savName);
		string targetFile = Path.Combine(targetSaves, savName);
		if (!File.Exists(targetFile) && File.Exists(legacyFile))
		{
			Directory.CreateDirectory(targetSaves);
			File.Copy(legacyFile, targetFile, false);
		}
	}

	internal static IClassicGame Make(string file, string saves, int soundRate)
	{
		NesRom nesRom = new NesRom(File.ReadAllBytes(file));
		NesVersion version = nesRom.Version;
		return (((object)version != null && version.Playable) ? version.Game : ZeldaGameId.LinkToThePast) switch
		{
			ZeldaGameId.Zelda1 => new Zelda1Game(nesRom.Prg, nesRom.Version.Language, saves, soundRate), 
			ZeldaGameId.Zelda2 => new Zelda2Game(nesRom.Prg, nesRom.Chr, saves, soundRate), 
			_ => throw new InvalidDataException("This NES ROM is not one Triforge plays."), 
		};
	}
}
