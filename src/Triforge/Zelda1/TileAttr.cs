namespace Triforge.Zelda1;

internal static class TileAttr
{
	public static TileAction GetAction(byte t)
	{
		return (TileAction)((t & 0xF0) >> 4);
	}

	public static bool IsQuadrantBlocked(byte t, int row, int col)
	{
		byte b = 1;
		b = (byte)(b << col * 2);
		b = (byte)(b << row);
		return (t & b) != 0;
	}

	public static bool IsTileBlocked(byte t)
	{
		return (t & 0xF) != 0;
	}
}
