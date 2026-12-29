using System;
using Triforge.Classic;

namespace Triforge.Zelda1;

internal sealed class Dice : Random
{
	[Unkept]
	public static readonly Dice Now = new Dice();

	private static ulong s_last = (ulong)((Environment.TickCount64 * -7046029254386353131L) | 1);

	private static uint Roll()
	{
		s_last ^= s_last << 13;
		s_last ^= s_last >> 7;
		s_last ^= s_last << 17;
		return (uint)(s_last >> 32);
	}

	protected override double Sample()
	{
		return (double)Roll() / 4294967296.0;
	}

	public override int Next()
	{
		return (int)(Roll() >> 1);
	}

	public override int Next(int maxValue)
	{
		if (maxValue > 1)
		{
			return (int)(Roll() * maxValue >>> 32);
		}
		return 0;
	}

	public override int Next(int minValue, int maxValue)
	{
		return minValue + Next(maxValue - minValue);
	}

	public override void NextBytes(byte[] buffer)
	{
		NextBytes(buffer.AsSpan());
	}

	public override void NextBytes(Span<byte> buffer)
	{
		for (int i = 0; i < buffer.Length; i++)
		{
			buffer[i] = (byte)Roll();
		}
	}
}
