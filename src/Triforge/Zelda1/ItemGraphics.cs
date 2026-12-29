namespace Triforge.Zelda1;

internal readonly record struct ItemGraphics(AnimationId AnimId, Palette Palette, bool Flash = false)
{
	public static readonly ItemGraphics[] Items = new ItemGraphics[36]
	{
		new ItemGraphics(AnimationId.BombItem, Palette.Blue),
		new ItemGraphics(AnimationId.SwordItem, Palette.Player),
		new ItemGraphics(AnimationId.SwordItem, Palette.Blue),
		new ItemGraphics(AnimationId.MSwordItem, Palette.Red),
		new ItemGraphics(AnimationId.FleshItem, Palette.Red),
		new ItemGraphics(AnimationId.RecorderItem, Palette.Red),
		new ItemGraphics(AnimationId.CandleItem, Palette.Blue),
		new ItemGraphics(AnimationId.CandleItem, Palette.Red),
		new ItemGraphics(AnimationId.ArrowItem, Palette.Player),
		new ItemGraphics(AnimationId.ArrowItem, Palette.Blue),
		new ItemGraphics(AnimationId.BowItem, Palette.Player),
		new ItemGraphics(AnimationId.MKeyItem, Palette.Red),
		new ItemGraphics(AnimationId.Raft, Palette.Player),
		new ItemGraphics(AnimationId.Ladder, Palette.Player),
		new ItemGraphics(AnimationId.PowerTriforce, Palette.Red, true),
		new ItemGraphics(AnimationId.RuppeeItem, Palette.Blue),
		new ItemGraphics(AnimationId.WandItem, Palette.Blue),
		new ItemGraphics(AnimationId.BookItem, Palette.Red),
		new ItemGraphics(AnimationId.RingItem, Palette.Blue),
		new ItemGraphics(AnimationId.RingItem, Palette.Red),
		new ItemGraphics(AnimationId.BraceletItem, Palette.Red),
		new ItemGraphics(AnimationId.MapItem, Palette.Blue),
		new ItemGraphics(AnimationId.Compass, Palette.Red),
		new ItemGraphics(AnimationId.MapItem, Palette.Red),
		new ItemGraphics(AnimationId.RuppeeItem, Palette.Red, true),
		new ItemGraphics(AnimationId.KeyItem, Palette.Red),
		new ItemGraphics(AnimationId.HeartContainer, Palette.Red),
		new ItemGraphics(AnimationId.TriforcePiece, Palette.Red, true),
		new ItemGraphics(AnimationId.MShieldItem, Palette.Player),
		new ItemGraphics(AnimationId.Boomerang, Palette.Player),
		new ItemGraphics(AnimationId.Boomerang, Palette.Blue),
		new ItemGraphics(AnimationId.BottleItem, Palette.Blue),
		new ItemGraphics(AnimationId.BottleItem, Palette.Red),
		new ItemGraphics(AnimationId.Clock, Palette.Red),
		new ItemGraphics(AnimationId.Heart, Palette.Red, true),
		new ItemGraphics(AnimationId.Fairy, Palette.Red)
	};

	public Palette GetPalette()
	{
		return Palette;
	}

	public bool HasFlashAttr()
	{
		return Flash;
	}
}
