namespace Triforge.Zelda1.Actors;

internal sealed class FoodActor : Actor
{
	private int _periods;

	public FoodActor(Game game, int x, int y)
		: base(game, ObjType.Food, x, y)
	{
		Decoration = 0;
		base.ObjTimer = byte.MaxValue;
	}

	public override void Update()
	{
		if (base.ObjTimer == 0)
		{
			_periods--;
			if (_periods == 0)
			{
				Delete();
				return;
			}
			base.ObjTimer = byte.MaxValue;
		}
		ObjType objType = base.Game.World.RoomObj?.ObjType ?? ObjType.None;
		if ((objType >= ObjType.BlueMoblin && objType <= ObjType.BlueFastOctorock) || objType == ObjType.Vire || objType == ObjType.BlueKeese || objType == ObjType.RedKeese)
		{
			base.Game.World.SetObservedPlayerPos(base.X, base.Y);
		}
	}

	public override void Draw()
	{
		GlobalFunctions.DrawItemWide(base.Game, ItemId.Food, base.X, base.Y);
	}
}
