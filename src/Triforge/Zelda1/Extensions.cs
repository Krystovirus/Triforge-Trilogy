using System;
using System.Collections.Immutable;
using System.Runtime.CompilerServices;
using Triforge.Zelda1.Actors;

namespace Triforge.Zelda1;

internal static class Extensions
{
	public static bool IsHorizontal(this Direction direction, Direction mask = Direction.FullMask)
	{
		Direction direction2 = direction & mask;
		if ((uint)(direction2 - 1) <= 1u)
		{
			return true;
		}
		return false;
	}

	public static bool IsVertical(this Direction direction, Direction mask = Direction.FullMask)
	{
		Direction direction2 = direction & mask;
		if (direction2 == Direction.Down || direction2 == Direction.Up)
		{
			return true;
		}
		return false;
	}

	public static bool IsGrowing(this Direction direction)
	{
		if (direction == Direction.Right || direction == Direction.Down)
		{
			return true;
		}
		return false;
	}

	public static int GetOrdinal(this Direction direction)
	{
		for (int i = 0; i < 4; i++)
		{
			if ((direction & Direction.Right) != 0)
			{
				return i;
			}
			direction = (Direction)((int)direction >> 1);
		}
		return 0;
	}

	public static Direction GetOppositeDirection(this Direction direction)
	{
		return direction switch
		{
			Direction.Left => Direction.Right, 
			Direction.Right => Direction.Left, 
			Direction.Up => Direction.Down, 
			Direction.Down => Direction.Up, 
			_ => Direction.None, 
		};
	}

	public static Direction GetOrdDirection(this int ord)
	{
		return (Direction)(1 << ord);
	}

	public static Direction GetNextDirection8(this Direction dir)
	{
		return ((dir.GetDirection8Ord() + 1) % 8).GetDirection8();
	}

	public static Direction GetPrevDirection8(this Direction dir)
	{
		return ((uint)(dir.GetDirection8Ord() - 1) % 8u).GetDirection8();
	}

	private static ReadOnlySpan<Direction> _allDirs()
	{
		return ((ReadOnlySpan<Direction>)new Direction[] { (Direction)8, (Direction)9, (Direction)1, (Direction)5, (Direction)4, (Direction)6, (Direction)2, (Direction)10 });
	}

	public static int GetDirection8Ord(this Direction dir)
	{
		for (int i = 0; i < _allDirs().Length; i++)
		{
			if (dir == _allDirs()[i])
			{
				return i;
			}
		}
		return 0;
	}

	public static Direction GetDirection8(this int ord)
	{
		return _allDirs()[ord];
	}

	public static Direction GetDirection8(this uint ord)
	{
		return _allDirs()[(int)ord];
	}

	public static Direction GetOppositeDir8(this Direction dir)
	{
		return ((dir.GetDirection8Ord() + 4) % 8).GetDirection8();
	}

	public static byte GetByte(this Random random)
	{
		return (byte)random.Next(256);
	}

	public static Direction GetDirection8(this Random random)
	{
		return Dice.Now.Next(8).GetDirection8();
	}

	public static void Shuffle<T>(this T[] array)
	{
		for (int num = array.Length - 1; num > 0; num--)
		{
			int num2 = Dice.Now.Next(num + 1);
			int num3 = num;
			int num4 = num2;
			T val = array[num2];
			T val2 = array[num];
			array[num3] = val;
			array[num4] = val2;
		}
	}

	public static T GetRandom<T>(this T[] array)
	{
		return array[Dice.Now.Next(array.Length)];
	}

	public static T GetRandom<T>(this ImmutableArray<T> array)
	{
		return array[Dice.Now.Next(array.Length)];
	}

	public static T GetRandom<T>(this Random random, T a, T b)
	{
		if (random.Next(2) != 0)
		{
			return b;
		}
		return a;
	}

	public static bool IsBlueWalker(this ObjType type)
	{
		if (type == ObjType.BlueLynel || type == ObjType.BlueMoblin || (uint)(type - 9) <= 1u)
		{
			return true;
		}
		return false;
	}

	public static bool HasReachedPoint(this Point link, int targetX, int targetY, Direction direction)
	{
		return direction switch
		{
			Direction.Left => link.X <= targetX && link.Y == targetY, 
			Direction.Right => link.X >= targetX && link.Y == targetY, 
			Direction.Up => link.Y <= targetY && link.X == targetX, 
			Direction.Down => link.Y >= targetY && link.X == targetX, 
			_ => throw new ArgumentOutOfRangeException("direction", direction, "Invalid direction."), 
		};
	}

	public static PointF Rotate(this PointF point, float angle)
	{
		double num = Math.Sin(angle);
		double num2 = Math.Cos(angle);
		return new PointF((float)((double)point.X * num2 - (double)point.Y * num), (float)((double)point.X * num + (double)point.Y * num2));
	}

	public static int GetSector16(this PointF point)
	{
		float num = point.X;
		float num2 = point.Y;
		int num3 = 0;
		if (num2 < 0f)
		{
			num3 += 8;
			num2 = 0f - num2;
			num = 0f - num;
		}
		if (num < 0f)
		{
			num3 += 4;
			float num4 = num;
			num = num2;
			num2 = 0f - num4;
		}
		if (num < num2)
		{
			num3 += 2;
			float num5 = num2 - num;
			num += num2;
			num2 = num5;
		}
		num2 = new PointF(num, num2).Rotate(-MathF.PI / 8f).Y;
		if (num2 > 0f)
		{
			num3++;
		}
		return num3 % 16;
	}

	public static bool IEquals(this string? a, string? b)
	{
		return string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
	}

	public static bool IStartsWith(this string? a, string? b)
	{
		return a?.StartsWith(b ?? "", StringComparison.OrdinalIgnoreCase) ?? false;
	}

	public static bool IContains(this string? a, string? b)
	{
		return a?.Contains(b ?? "", StringComparison.OrdinalIgnoreCase) ?? false;
	}

	public static void TryDispose<T>(this T? disposable) where T : IDisposable
	{
		try
		{
			disposable?.Dispose();
		}
		catch (Exception)
		{
		}
	}
}
