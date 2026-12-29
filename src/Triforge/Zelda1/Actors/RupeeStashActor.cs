using System;

namespace Triforge.Zelda1.Actors;

internal sealed class RupeeStashActor : Actor
{
	private RupeeStashActor(Game game, int x, int y)
		: base(game, ObjType.RupieStash, x, y)
	{
	}

	public static RupeeStashActor Make(Game game)
	{
		ReadOnlySpan<Point> readOnlySpan = new Point[10]
		{
			new Point(120, 112), new Point(112, 128), new Point(128, 128), new Point(96, 144), new Point(112, 144),
			new Point(128, 144), new Point(144, 144), new Point(112, 160), new Point(128, 160), new Point(120, 176)
		};
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			Point point = readOnlySpan[i];
			RupeeStashActor obj = new RupeeStashActor(game, point.X, point.Y);
			game.World.SetObject((ObjectSlot)i, obj);
		}
		return game.World.GetObject<RupeeStashActor>(ObjectSlot.Monster1) ?? throw new Exception();
	}

	public override void Update()
	{
		Link link = base.Game.Link;
		int num = Math.Abs(link.X - base.X);
		int num2 = Math.Abs(link.Y - base.Y);
		if (num <= 8 && num2 <= 8)
		{
			base.Game.World.PostRupeeWin(1);
			base.Game.World.IncrementRoomKillCount();
			Delete();
		}
	}

	public override void Draw()
	{
		GlobalFunctions.DrawItemWide(base.Game, ItemId.Rupee, base.X, base.Y);
	}
}
