using System;
using System.Runtime.CompilerServices;
using Triforge.Zelda1.Actors;
using Triforge.Zelda1.IO;
using Triforge.Zelda1.Render;
using Triforge.Zelda1.UI;

namespace Triforge.Zelda1;

internal static class GlobalFunctions
{
	private static readonly DebugLog _log = new DebugLog("GlobalFunctions");

	public static ItemId ItemValueToItemId(ItemSlot slot, int value)
	{
		int num = value;
		if (num == 0)
		{
			return ItemId.MAX;
		}
		if ((slot == ItemSlot.Bombs || slot == ItemSlot.Letter) ? true : false)
		{
			num = 1;
		}
		return (ItemId)(byte)(EquippedItemIds()[(int)slot] + num);
		static ReadOnlySpan<ItemId> EquippedItemIds()
		{
			return ((ReadOnlySpan<ItemId>)new ItemId[] { (ItemId)0, (ItemId)255, (ItemId)7, (ItemId)9, (ItemId)5, (ItemId)4, (ItemId)3, (ItemId)30, (ItemId)15, (ItemId)11, (ItemId)16, (ItemId)17, (ItemId)12, (ItemId)10, (ItemId)19, (ItemId)20, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)63, (ItemId)13, (ItemId)28 });
		}
	}

	public static ItemId ItemValueToItemId(World world, ItemSlot slot)
	{
		return ItemValueToItemId(slot, world.Profile.Items[slot]);
	}

	public static Actor MakeProjectile(World world, ObjType type, int x, int y, Direction moving, ObjectSlot slot)
	{
		int curObjSlot = world.CurObjSlot;
		world.CurObjSlot = (int)slot;
		object result = type switch
		{
			ObjType.FlyingRock => new FlyingRockProjectile(world.Game, x, y, moving), 
			ObjType.PlayerSwordShot => new PlayerSwordProjectile(world.Game, x, y, moving), 
			ObjType.FriendlyMoblin => new ArrowProjectile(world.Game, x, y, moving), 
			ObjType.OldMan => new MagicWaveProjectile(world.Game, ObjType.OldMan, x, y, moving), 
			ObjType.OldWoman => new MagicWaveProjectile(world.Game, ObjType.OldWoman, x, y, moving), 
			_ => throw new Exception(), 
		};
		world.CurObjSlot = curObjSlot;
		return (Actor)result;
	}

	public static BoomerangProjectile MakeBoomerang(Game game, int x, int y, Direction moving, int distance, float speed, Actor? owner, ObjectSlot slot)
	{
		int curObjSlot = game.World.CurObjSlot;
		game.World.CurObjSlot = (int)slot;
		BoomerangProjectile result = new BoomerangProjectile(game, x, y, moving, distance, speed, owner);
		game.World.CurObjSlot = curObjSlot;
		return result;
	}

	public static Actor MakePerson(Game game, ObjType type, CaveSpec spec, int x, int y)
	{
		return new PersonActor(game, type, spec, x, y);
	}

	public static Actor MakeItem(Game game, ItemId itemId, int x, int y, bool isRoomItem)
	{
		if (itemId == ItemId.Fairy)
		{
			return new FairyActor(game, x, y);
		}
		return new ItemObjActor(game, itemId, isRoomItem, x, y);
	}

	public static ItemGraphics? GetItemGraphics(int itemId)
	{
		if (itemId >= 63)
		{
			return null;
		}
		if (itemId >= ItemGraphics.Items.Length)
		{
			itemId = 0;
		}
		return ItemGraphics.Items[itemId];
	}

	public static void DrawItem(Game game, ItemId itemId, int x, int y, int width)
	{
		ItemGraphics? itemGraphics = GetItemGraphics((int)itemId);
		if (itemGraphics.HasValue)
		{
			SpriteImage spriteImage = Graphics.GetSpriteImage(TileSheet.PlayerAndItems, itemGraphics.Value.AnimId);
			int num = ((width != 0) ? ((width - spriteImage.Animation.Width) / 2) : 0);
			Palette palette = ((!itemGraphics.Value.HasFlashAttr()) ? itemGraphics.Value.GetPalette() : (((game.FrameCounter & 8) == 0) ? Palette.Blue : Palette.Red));
			spriteImage.Draw(TileSheet.PlayerAndItems, x + num, y, palette);
		}
	}

	public static void DrawItemNarrow(Game game, ItemId itemId, int x, int y)
	{
		DrawItem(game, itemId, x, y, 8);
	}

	public static void DrawItemWide(Game game, ItemId itemId, int x, int y)
	{
		DrawItem(game, itemId, x, y, 16);
	}

	public static void DrawChar(Char ch, int x, int y, Palette palette, DrawingFlags flags = DrawingFlags.NoTransparency)
	{
		DrawChar((byte)ch, x, y, palette, flags);
	}

	public static void DrawChar(int ch, int x, int y, Palette palette, DrawingFlags flags = DrawingFlags.NoTransparency)
	{
		int srcX = ch % 16 * 8;
		int srcY = ch / 16 * 8;
		Graphics.DrawTile(TileSheet.Font, srcX, srcY, 8, 8, x, y, palette, flags);
	}

	public static void DrawString(ReadOnlySpan<int> str, int x, int y, Palette palette)
	{
		ReadOnlySpan<int> readOnlySpan = str;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			DrawChar(readOnlySpan[i], x, y, palette);
			x += 8;
		}
	}

	public static void DrawString(ReadOnlySpan<byte> str, int x, int y, Palette palette)
	{
		ReadOnlySpan<byte> readOnlySpan = str;
		for (int i = 0; i < readOnlySpan.Length; i++)
		{
			DrawChar(readOnlySpan[i], x, y, palette);
			x += 8;
		}
	}

	public static void DrawString(string? str, int x, int y, Palette palette, DrawingFlags flags = DrawingFlags.NoTransparency)
	{
		if (str == null)
		{
			return;
		}
		foreach (int item in ZeldaString.EnumerateText(str))
		{
			DrawChar(item, x, y, palette, flags);
			x += 8;
		}
	}

	public static void DrawSparkle(int x, int y, Palette palette, int frame)
	{
		new SpriteAnimator(TileSheet.PlayerAndItems, AnimationId.Sparkle).DrawFrame(TileSheet.PlayerAndItems, x, y, palette, frame);
	}

	public static void DrawBox(Rectangle rect)
	{
		DrawBox(rect.X, rect.Y, rect.Width, rect.Height);
	}

	public static void DrawBox(int x, int y, int width, int height)
	{
		int num = x + width - 8;
		int num2 = y + height - 8;
		int[] array = new int[2] { x, num };
		int[] array2 = new int[2] { y, num2 };
		DrawChar(Char.BoxTL, x, y, Palette.WhiteBgPalette);
		DrawChar(Char.BoxTR, num, y, Palette.WhiteBgPalette);
		DrawChar(Char.BoxBL, x, num2, Palette.WhiteBgPalette);
		DrawChar(Char.BoxBR, num, num2, Palette.WhiteBgPalette);
		for (int i = 0; i < 2; i++)
		{
			for (int j = x + 8; j < num; j += 8)
			{
				DrawChar(Char.BoxHorizontal, j, array2[i], Palette.WhiteBgPalette);
			}
			for (int k = y + 8; k < num2; k += 8)
			{
				DrawChar(Char.BoxVertical, array[i], k, Palette.WhiteBgPalette);
			}
		}
	}

	public static void DrawHearts(int heartsValue, int totalHearts, int left, int top)
	{
		int num = heartsValue & 0xFF;
		int num2 = heartsValue >> 8;
		int num3 = num2;
		if (num > 0)
		{
			num3++;
			if (num >= 128)
			{
				num2++;
			}
		}
		int num4 = left;
		int num5 = top;
		for (int i = 0; i < totalHearts; i++)
		{
			Char @char = ((i < num2) ? Char.FullHeart : ((i >= num3) ? Char.EmptyHeart : Char.HalfHeart));
			DrawChar((byte)@char, num4, num5, Palette.RedBgPalette);
			num4 += 8;
			if (i % 8 == 7)
			{
				num4 = left;
				num5 -= 8;
			}
		}
	}

	public static void SetPilePalette()
	{
		ReadOnlySpan<byte> sysColors = new byte[4] { 0, 39, 6, 22 };
		Graphics.SetPaletteIndexed(Palette.SeaPal, sysColors);
	}

	public static void PlayItemSound(Game game, ItemId itemId)
	{
		SoundEffect id = SoundEffect.Item;
		switch (itemId)
		{
		case ItemId.Key:
		case ItemId.Heart:
			id = SoundEffect.KeyHeart;
			break;
		case ItemId.FiveRupees:
		case ItemId.Rupee:
			id = SoundEffect.Cursor;
			break;
		case ItemId.PowerTriforce:
			return;
		}
		game.Sound.PlayEffect(id);
	}

	public static void ClearRoomMonsterData()
	{
		RedLeeverActor.ClearRoomData();
		BouldersActor.ClearRoomData();
		ManhandlaActor.ClearRoomData();
		Statues.Init();
	}

	public static byte[] NumberToStringR(int number, NumberSign sign, ref Span<byte> charBuf)
	{
		return NumberToStringR((byte)number, sign, ref charBuf);
	}

	public static byte[] NumberToStringR(byte number, NumberSign sign, ref Span<byte> charBuf)
	{
		int length = charBuf.Length;
		byte b = number;
		int num = length - 1;
		do
		{
			int num2 = b % 10;
			charBuf[num] = (byte)num2;
			num--;
			b /= 10;
		}
		while (b != 0);
		if (sign != 0 && number != 0)
		{
			charBuf[num] = (byte)((sign == NumberSign.Negative) ? 98 : 100);
			num--;
		}
		int num3 = num + 1;
		while (num >= 0)
		{
			charBuf[num] = 36;
			num--;
		}
		int num4 = num3;
		charBuf = charBuf.Slice(num4, charBuf.Length - num4);
		return charBuf.ToArray();
	}
}
