namespace Triforge.Zelda1.Actors;

internal static class LinkStateExtensions
{
	public static bool IsPaused(this Link.LinkState state)
	{
		return (state & Link.LinkState.PausedMask) == Link.LinkState.Paused;
	}

	public static bool IsAttacking(this Link.LinkState state)
	{
		int num = (int)(state & Link.LinkState.AttackMask);
		if (num == 16 || num == 32)
		{
			return true;
		}
		return false;
	}
}
