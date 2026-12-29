using System;
using System.Runtime.InteropServices;

namespace Triforge.Zelda1.IO;

[StructLayout(LayoutKind.Sequential, Pack = 1)]
internal struct LevelInfoBlock
{
	public const int LevelPaletteCount = 8;

	public const int LevelShortcutCount = 4;

	public const int LevelCellarCount = 10;

	public const int FadeLength = 4;

	public const int FadePals = 2;

	public const int MapLength = 16;

	public const int PaletteLength = 4;

	public unsafe fixed byte Palettes[32];

	public byte StartY;

	public byte StartRoomId;

	public byte TriforceRoomId;

	public byte BossRoomId;

	public byte Song;

	public byte LevelNumber;

	public byte EffectiveLevelNumber;

	public byte DrawnMapOffset;

	public unsafe fixed byte CellarRoomIds[10];

	public unsafe fixed byte ShortcutPosition[4];

	public unsafe fixed byte DrawnMap[16];

	public unsafe fixed byte Padding[2];

	public unsafe fixed byte OutOfCellarPaletteSeq[32];

	public unsafe fixed byte InCellarPaletteSeq[32];

	public unsafe fixed byte DarkPaletteSeq[32];

	public unsafe fixed byte DeathPaletteSeq[32];

	public readonly SongId SongId => (SongId)Song;

	public unsafe ReadOnlySpan<byte> GetPalette(int index)
	{
		fixed (byte* ptr = Palettes)
		{
			return new ReadOnlySpan<byte>(ptr + index * 4, 4);
		}
	}

	public unsafe ReadOnlySpan<byte> OutOfCellarPalette(int index, int fade)
	{
		int num = index * 2 * 4 + fade * 4;
		fixed (byte* pointer = &OutOfCellarPaletteSeq[num])
		{
			return new ReadOnlySpan<byte>(pointer, 4);
		}
	}

	public unsafe ReadOnlySpan<byte> InCellarPalette(int index, int fade)
	{
		int num = index * 2 * 4 + fade * 4;
		fixed (byte* pointer = &InCellarPaletteSeq[num])
		{
			return new ReadOnlySpan<byte>(pointer, 4);
		}
	}

	public unsafe ReadOnlySpan<byte> DarkPalette(int index, int fade)
	{
		int num = index * 2 * 4 + fade * 4;
		fixed (byte* pointer = &DarkPaletteSeq[num])
		{
			return new ReadOnlySpan<byte>(pointer, 4);
		}
	}

	public unsafe ReadOnlySpan<byte> DeathPalette(int index, int fade)
	{
		int num = index * 2 * 4 + fade * 4;
		fixed (byte* pointer = &DeathPaletteSeq[num])
		{
			return new ReadOnlySpan<byte>(pointer, 4);
		}
	}

	public byte[][] DeathPalettes(int index)
	{
		byte[][] array = new byte[2][];
		for (int i = 0; i < 2; i++)
		{
			array[i] = DeathPalette(index, i).ToArray();
		}
		return array;
	}
}
