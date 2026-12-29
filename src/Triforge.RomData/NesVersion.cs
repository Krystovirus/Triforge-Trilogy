namespace Triforge.RomData;

public sealed record NesVersion(uint Crc32, ZeldaGameId Game, string Language, string Label, bool Playable = false);
