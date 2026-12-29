using System;

namespace Triforge.Zelda1;

internal static class Maffs
{
	public const float _2_PI = MathF.PI * 2f;

	public const float PI_OVER_16 = MathF.PI / 16f;

	public const float PI_OVER_8 = MathF.PI / 8f;

	public const float NEG_PI_OVER_8 = -MathF.PI / 8f;

	public static int GetSector16(float x, float y)
	{
		int num = 0;
		if (y < 0f)
		{
			num += 8;
			y = 0f - y;
			x = 0f - x;
		}
		if (x < 0f)
		{
			num += 4;
			float num2 = x;
			x = y;
			y = 0f - num2;
		}
		if (x < y)
		{
			num += 2;
			float num3 = y - x;
			x += y;
			y = num3;
		}
		Rotate(-MathF.PI / 8f, ref x, ref y);
		if (y > 0f)
		{
			num++;
		}
		return num % 16;
	}

	public static void Rotate(float angle, ref float x, ref float y)
	{
		float num = (float)Math.Sin(angle);
		float num2 = (float)Math.Cos(angle);
		float num3 = x;
		x = num3 * num2 - y * num;
		y = num3 * num + y * num2;
	}

	public static void PolarToCart(float angle, float distance, out float x, out float y)
	{
		y = (float)Math.Sin(angle) * distance;
		x = (float)Math.Cos(angle) * distance;
	}
}
