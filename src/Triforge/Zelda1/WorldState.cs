namespace Triforge.Zelda1;

internal sealed class WorldState
{
	public PlayState Play;

	public PlayCellarState PlayCellar;

	public LeaveCellarState LeaveCellar;

	public PlayCaveState PlayCave;

	public ScrollState Scroll;

	public LeaveState Leave;

	public EnterState Enter;

	public LoadLevelState LoadLevel;

	public UnfurlState Unfurl;

	public StairsState Stairs;

	public EndLevelState EndLevel;

	public WinGameState WinGame;

	public ContinueState Continue;

	public DeathState Death;
}
