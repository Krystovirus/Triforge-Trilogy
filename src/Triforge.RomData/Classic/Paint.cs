using System;

namespace Triforge.Classic;

public static class Paint
{
	public const int Tones = 7;

	public static uint Rgb(int r, int g, int b)
	{
		return 0xFF000000u | (uint)(b << 16) | (uint)(g << 8) | (uint)r;
	}

	public static uint Hex(uint rgb)
	{
		return 0xFF000000u | ((rgb & 0xFF) << 16) | (rgb & 0xFF00u) | ((rgb >> 16) & 0xFFu);
	}

	public static uint Chance(int x, int y, int what = 0)
	{
		int num = (x * -1640531535) ^ (y * -2048144777) ^ (what * -1028477379);
		int num2 = (num ^ (num >>> 15)) * 739982445;
		int num3 = (num2 ^ (num2 >>> 12)) * 695872825;
		return (uint)num3 ^ ((uint)num3 >> 15);
	}

	public static float Noise(float x, float y, int what = 0)
	{
		int x2 = (int)MathF.Floor(x);
		int y2 = (int)MathF.Floor(y);
		float num = x - (float)x2;
		float num2 = y - (float)y2;
		num = num * num * (3f - 2f * num);
		num2 = num2 * num2 * (3f - 2f * num2);
		float num3 = At(0, 0) + (At(1, 0) - At(0, 0)) * num;
		float num4 = At(0, 1) + (At(1, 1) - At(0, 1)) * num;
		return num3 + (num4 - num3) * num2;
		float At(int i, int j)
		{
			return (float)(Chance(x2 + i, y2 + j, what) & 0xFFFFu) / 65535f;
		}
	}

	public static uint Mix(uint a, uint b, float t)
	{
		int num = (int)(Math.Clamp(t, 0f, 1f) * 256f);
		uint num2 = a & 0xFF00FFu;
		uint num3 = a & 0xFF00u;
		uint num4 = b & 0xFF00FFu;
		uint num5 = b & 0xFF00u;
		return 0xFF000000u | ((uint)(int)(num2 + ((long)num4 - (long)num2) * num / 256) & 0xFF00FFu) | ((uint)(int)(num3 + ((long)num5 - (long)num3) * num / 256) & 0xFF00u);
	}

	public static uint Dim(uint c, float light)
	{
		return 0xFF000000u | (uint)Math.Min(255f, (float)(c & 0xFFu) * light) | ((uint)Math.Min(255f, (float)((c >> 8) & 0xFFu) * light) << 8) | ((uint)Math.Min(255f, (float)((c >> 16) & 0xFFu) * light) << 16);
	}

	public static uint[] Ramp(uint colour)
	{
		float num = colour & 0xFFu;
		float num2 = (colour >> 8) & 0xFFu;
		float num3 = (colour >> 16) & 0xFFu;
		uint[] array = new uint[7];
		for (int i = 0; i < 7; i++)
		{
			float num4 = (float)(i - 3) / 3f;
			float num5 = ((num4 < 0f) ? (1f + num4 * 0.66f) : 1f);
			float num6 = ((num4 > 0f) ? (num4 * 0.55f) : 0f);
			float num7 = num * num5 * ((num4 < 0f) ? (1f + num4 * 0.1f) : 1f);
			float num8 = num2 * num5;
			float num9 = num3 * num5 + ((num4 < 0f) ? ((0f - num4) * 18f) : 0f);
			num7 += (255f - num7) * num6;
			num8 += (250f - num8) * num6 * 0.96f;
			num9 += (215f - num9) * num6 * 0.72f * (float)((num9 < 215f) ? 1 : 0);
			array[i] = Rgb((int)Math.Clamp(num7, 0f, 255f), (int)Math.Clamp(num8, 0f, 255f), (int)Math.Clamp(num9, 0f, 255f));
		}
		return array;
	}

	public static float[] Relief(bool[] inside, int width, int height, int deep)
	{
		int[] far = new int[inside.Length];
		int num = deep * 3;
		for (int i = 0; i < far.Length; i++)
		{
			far[i] = (inside[i] ? num : 0);
		}
		for (int j = 0; j < height; j++)
		{
			for (int k = 0; k < width; k++)
			{
				Near(k, j, -1);
			}
		}
		for (int num2 = height - 1; num2 >= 0; num2--)
		{
			for (int num3 = width - 1; num3 >= 0; num3--)
			{
				Near(num3, num2, 1);
			}
		}
		float[] array = new float[far.Length];
		for (int l = 0; l < array.Length; l++)
		{
			float num4 = (float)far[l] / (float)num;
			array[l] = (float)deep * 0.9f * MathF.Sqrt(Math.Max(0f, 1f - (1f - num4) * (1f - num4)));
		}
		float[] array2 = new float[far.Length];
		for (int m = 0; m < height; m++)
		{
			for (int n = 0; n < width; n++)
			{
				int num5 = m * width + n;
				if (inside[num5])
				{
					float num6 = ((n > 0) ? array[num5 - 1] : 0f);
					float num7 = ((n < width - 1) ? array[num5 + 1] : 0f);
					float num8 = ((m > 0) ? array[num5 - width] : 0f);
					float num9 = ((m < height - 1) ? array[num5 + width] : 0f);
					float num10 = (num6 - num7) / 2f;
					float num11 = (num8 - num9) / 2f;
					float num12 = MathF.Sqrt(num10 * num10 + num11 * num11 + 1f);
					array2[num5] = Math.Clamp((num10 * -0.52f + num11 * -0.62f + 0.59f) / num12 * 1.55f - 0.72f, -1f, 1f);
				}
			}
		}
		return array2;
		void Near(int x, int y, int way)
		{
			int num13 = y * width + x;
			int num14 = far[num13];
			if (num14 != 0)
			{
				if ((uint)(x + way) < (uint)width)
				{
					num14 = Math.Min(num14, far[num13 + way] + 3);
				}
				if ((uint)(y + way) < (uint)height)
				{
					num14 = Math.Min(num14, far[num13 + way * width] + 3);
					if (x > 0)
					{
						num14 = Math.Min(num14, far[num13 + way * width - 1] + 4);
					}
					if (x < width - 1)
					{
						num14 = Math.Min(num14, far[num13 + way * width + 1] + 4);
					}
				}
				far[num13] = num14;
			}
		}
	}
}
