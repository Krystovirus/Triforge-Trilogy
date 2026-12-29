namespace Triforge.Zelda1;

internal readonly record struct PlayerCollision(bool Collides, bool ShotCollides)
{
	public static implicit operator bool(PlayerCollision b)
	{
		return b.Collides;
	}
}
