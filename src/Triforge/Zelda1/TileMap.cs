using System;

namespace Triforge.Zelda1;

internal sealed class TileMap
{
	public const int Size = 704;

	private readonly byte[] _tileRefs = new byte[704];

	private readonly byte[] _tileBehaviors = new byte[704];

	public ref byte Refs(int index)
	{
		return ref _tileRefs[index];
	}

	public ref byte Refs(int row, int col)
	{
		return ref _tileRefs[row * 32 + col];
	}

	public ref byte Behaviors(int row, int col)
	{
		return ref _tileBehaviors[row * 32 + col];
	}

	public byte TileBehaviorSharper(int row, int col)
	{
		TileBehavior tileBehavior = (TileBehavior)_tileBehaviors[row * 32 + col];
		if (!Enum.TryParse<TileBehaviorSharper>(tileBehavior.ToString(), out var result))
		{
			return 0;
		}
		return (byte)result;
	}

	public ref byte Behaviors(int index)
	{
		return ref _tileBehaviors[index];
	}

	public TileBehavior AsBehaviors(int row, int col)
	{
		row = Math.Max(0, Math.Min(row, 21));
		col = Math.Max(0, Math.Min(col, 31));
		return (TileBehavior)_tileBehaviors[row * 32 + col];
	}
}
