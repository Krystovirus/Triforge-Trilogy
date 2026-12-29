namespace Triforge.Zelda1.Actors;

internal sealed class DeadDummyActor : Actor
{
	public DeadDummyActor(Game game, int x, int y)
		: base(game, ObjType.DeadDummy, x, y)
	{
		Decoration = 0;
	}

	public override void Update()
	{
		Decoration = 16;
		base.Game.Sound.PlayEffect(SoundEffect.MonsterDie);
	}

	public override void Draw()
	{
	}
}
