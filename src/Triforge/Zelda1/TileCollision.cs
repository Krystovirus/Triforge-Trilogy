namespace Triforge.Zelda1;

internal record struct TileCollision(bool Collides, TileBehavior TileBehavior, int FineCol, int FineRow)
{
	public static implicit operator bool(TileCollision b)
	{
		return b.Collides;
	}

	public override readonly string ToString()
	{
		return $"Collides:{Collides}, TileBehavior:{TileBehavior}, FineCol:{FineCol}, FineRow:{FineRow}";
	}
}
