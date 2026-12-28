using System;
using System.IO;
using System.Security.Cryptography;

namespace Triforge.RomData;

/// <summary>Recognise a cartridge by its payload. Never trust a file name or a profile for game selection.</summary>
public sealed record Cartridge(string Game, string Title, string Label, string Language, string Sha1)
{
    public const string First = "zelda1", Second = "zelda2";
    public static Cartridge Read(byte[] file)
    {
        if (!file.AsSpan().StartsWith("NES\x1a"u8)) return null;
        if (file.Length < 16 || file[4] != 8 || file[5] is not (0 or 16) ||
            (file[6] & 0xfc) != 0x10 || (file[7] & 0xff) != 0 ||
            file.Length != 16 + (file[4] * 16384 + file[5] * 8192))
            throw new InvalidDataException("Unsupported or damaged iNES header. Use a complete mapper 1 image without a trainer.");
        var payload = file.AsSpan(16);
        string id = Convert.ToHexString(SHA1.HashData(payload));
        return Convert.ToHexString(SHA256.HashData(payload)) switch
        {
            "8E41E52E11EE5901C68AE5643463B3FE33B4A90665383D2BABC622E993F30EE5" =>
                new(First, "The Legend of Zelda (1986)", "NES · Русский", "ru", id),
            "085E5397A3487357C263DFA159FB0FE20A5F3EA8EF82D7AF6A7E848D3B9364E8" =>
                new(First, "The Legend of Zelda (1986)", "NES · USA PRG0", "en", id),
            "CABFDB64BCC4B9F0A2863E961C51C7362E5A6DD1B023BE292A38C3FA2FBED596" =>
                new(Second, "Zelda II: The Adventure of Link", "NES · Native preview", "und", id),
            _ => throw new InvalidDataException("Unsupported NES revision. No game data was changed.")
        };
    }
}
