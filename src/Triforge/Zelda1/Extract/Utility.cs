using System.IO;

namespace Triforge.Zelda1.Extract;

internal static class Utility
{
	public static int AlignStream(Stream stream, int alignment)
	{
		int num = (int)stream.Position;
		int num2 = alignment - 1;
		num = (num + num2) & ~num2;
		stream.Position = num;
		return num;
	}

	public static void PadStream(Stream stream)
	{
		AlignStream(stream, 4);
		stream.SetLength(stream.Position);
	}
}
