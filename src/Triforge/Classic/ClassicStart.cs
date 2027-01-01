using System;
using System.IO;
using Triforge.Classic;
using Triforge.RomData;
using Triforge.Zelda1;
using Triforge.Zelda2;
using Triforge.ZeldaGame;

namespace Triforge.Host.Classic;

/// <summary>
/// The two NES games beside A Link to the Past: the launcher gives the program the player's own .nes file in place of the
/// game's data (--assets), and the engine that plays it starts (<see cref="ClassicEngine"/>).
/// </summary>
public static class ClassicStart
{
    /// <summary>The file is an NES ROM: one of these games is played.</summary>
    public static bool Is(string file)
    {
        if (!File.Exists(file))
            return false;
        var begin = new byte[32];
        using var f = File.OpenRead(file);
        return NesRom.Is(begin.AsSpan(0, f.Read(begin)));
    }

    /// <summary>Which of the NES games that file is; null: none of them.</summary>
    internal static ZeldaGameId? GameOf(string file) => Is(file) ? new NesRom(File.ReadAllBytes(file)).Version?.Game : null;

    /// <summary>
    /// The profile's saves are that file's game's from now on: a folder of its own there, as a hack has. What an earlier build left in
    /// another place is copied into it, once, and stays where it was.
    /// </summary>
    internal static void OwnSaves(string file)
    {
        var game = new NesRom(File.ReadAllBytes(file)).Version?.Game ?? ZeldaGameId.LinkToThePast;
        if (NesRom.OwnSavesOf(game) is not { } own)
            return;
        GameFolders.OwnSaves = own;
        string name = NesRom.OwnSaves[own];
        if (File.Exists(Path.Combine(GameFolders.Saves, name)))
            return;
        foreach (string before in new[] { "saves-" + own, "saves" })
        {
            string from = Path.Combine(GameFolders.Profile, before, name);
            if (!File.Exists(from))
                continue;
            Directory.CreateDirectory(GameFolders.Saves);
            File.Copy(from, Path.Combine(GameFolders.Saves, name));
            return;
        }
    }

    /// <summary>The game of that file; <paramref name="soundRate"/>: samples a second.</summary>
    internal static IClassicGame Make(string file, string saves, int soundRate)
    {
        var rom = new NesRom(File.ReadAllBytes(file));
        return rom.Version?.Game switch
        {
            ZeldaGameId.Zelda1 => new Zelda1Game(rom.Prg, rom.Version.Language, saves, soundRate),
            ZeldaGameId.Zelda2 => new Zelda2Game(rom.Prg, rom.Chr, saves, soundRate),
            _ => throw new InvalidDataException("This NES ROM is not one Triforge plays."),
        };
    }
}
