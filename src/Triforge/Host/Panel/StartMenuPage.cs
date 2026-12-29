using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Panel;

internal sealed class StartMenuPage : StartPage
{
	private static readonly Equipment[] Worn = new Equipment[3]
	{
		Equipment.Sword,
		Equipment.Shield,
		Equipment.Armor
	};

	private static readonly Equipment[] Skills = new Equipment[4]
	{
		Equipment.Boots,
		Equipment.Gloves,
		Equipment.Flippers,
		Equipment.MoonPearl
	};

	private const int Across = 5;

	private const int Down = 4;

	private static int s_bottle;

	private static readonly Dictionary<string, ModImage> s_kept = new Dictionary<string, ModImage>();

	protected override bool Free
	{
		get
		{
			if (Triforge.Api.Game.World.IsPlaying)
			{
				return !Triforge.Api.Game.Controls.IsHeld(Buttons.Y);
			}
			return false;
		}
	}

	private static ModItemType Mine => Triforge.Api.Game.Items.Mods.Equipped;

	protected override void Chosen()
	{
		Triforge.Api.Game.Sound.PlayEffect(SoundEffect.MenuCursor);
	}

	protected override void DrawIn(UiPainter p, Rectangle all, int gap)
	{
		int num = (int)((float)all.Width * 0.63f);
		int num2 = all.Width - num - gap;
		int x = all.Right - num2;
		int num3 = (int)((float)all.Height * 0.6f);
		Items(p, new Rectangle(all.X, all.Y, num, num3));
		Actions(p, new Rectangle(all.X, all.Y + num3 + gap, num, all.Height - num3 - gap));
		int num4 = (int)((float)all.Height * 0.25f);
		int height = (int)((float)all.Height * 0.33f);
		OnY(p, new Rectangle(x, all.Y, num2, num4));
		Rectangle box = new Rectangle(x, all.Y + num4 + gap, num2, height);
		if (Mine == null && Triforge.Api.Game.Items.EquippedBottle != null)
		{
			Bottles(p, box);
		}
		else
		{
			Prizes(p, box);
		}
		int num5 = box.Bottom + gap;
		Gear(p, new Rectangle(x, num5, num2, all.Bottom - num5));
	}

	private void Items(UiPainter p, Rectangle box)
	{
		Rectangle room = Box(p, box, StartPage.Green, EngineTexts.StartItems);
		room = Letter(p, "Y", room, StartPage.Green);
		float num = (float)room.Width / 5f;
		float num2 = (float)room.Height / 4f;
		IReadOnlyList<Item> yItems = Triforge.Api.Game.Items.YItems;
		for (int i = 0; i < yItems.Count && i < 20; i++)
		{
			Item item = yItems[i];
			Rectangle rectangle = new Rectangle((int)((float)room.X + (float)(i % 5) * num), (int)((float)room.Y + (float)(i / 5) * num2), (int)num, (int)num2);
			if (item.YItem == ItemId.Bottle)
			{
				List<Bottle> held = Triforge.Api.Game.Items.Bottles.Where((Bottle b) => b.Content != BottleContent.None).ToList();
				if (held.Count == 0)
				{
					continue;
				}
				Bottle on = ((Mine == null) ? Triforge.Api.Game.Items.EquippedBottle : null);
				if (on != null)
				{
					s_bottle = on.Number;
				}
				Bottle shown = held.FirstOrDefault((Bottle b) => b.Number == s_bottle) ?? held[0];
				Cell(p, rectangle, Kept($"bottle {shown.Number}", () => shown.Icon), on != null);
				Touch(rectangle, delegate
				{
					((on == null) ? shown : held[(held.FindIndex((Bottle b) => b.Number == on.Number) + 1) % held.Count]).Equip();
				});
			}
			else if (item.Has)
			{
				Cell(p, rectangle, Kept($"item {item.YItem}", () => item.Icon), Mine == null && Triforge.Api.Game.Items.EquippedBottle == null && Triforge.Api.Game.Items.Equipped == item);
				Touch(rectangle, delegate
				{
					item.Equip();
				});
			}
		}
	}

	private void Actions(UiPainter p, Rectangle box)
	{
		Rectangle room = Box(p, box, StartPage.Red, EngineTexts.StartActions);
		room = Letter(p, "A", room, StartPage.Red);
		int link_ability_flags = Triforge.Api.Game.Memory.link_ability_flags;
		int level = Triforge.Api.Game.Items[Equipment.Gloves].Level;
		float num = (float)room.Width / 3f;
		float num2 = (float)room.Height * 0.3f;
		for (int i = 0; i < 6; i++)
		{
			int num3 = ((i < 3) ? (128 >> i) : (8 >> i - 3));
			if ((link_ability_flags & num3) != 0 || (i == 0 && level > 0))
			{
				Say(p, (i == 0) ? $"{EngineTexts.StartCan(0)} {level + 1}" : EngineTexts.StartCan(i), new Rectangle((int)((float)room.X + (float)(i % 3) * num), (int)((float)room.Y + (float)(i / 3) * num2), (int)(num - 8f * base.U), (int)num2), 17f, UiTheme.Text, false);
			}
		}
		int num4 = (int)((float)room.Y + 2f * num2);
		int num5 = room.Bottom - num4;
		int num6 = StartPage.Whole(Math.Min(num5, (float)room.Width / 4f), 16);
		for (int j = 0; j < Skills.Length; j++)
		{
			Item e = Triforge.Api.Game.Items[Skills[j]];
			if (e.Has)
			{
				p.Image(Kept($"gear {e.Equipment} {e.Level}", () => e.Icon), 0, new Rectangle((int)((float)room.X + (float)(j * room.Width) / 4f), num4 + (num5 - num6) / 2, num6, num6));
			}
		}
	}

	private void OnY(UiPainter p, Rectangle box)
	{
		Rectangle rectangle = Box(p, box, StartPage.Green, null);
		ModItemType mine = Mine;
		string text;
		ModImage modImage;
		if (mine != null)
		{
			ModImage icon = mine.Icon;
			text = mine.Name;
			modImage = icon;
		}
		else
		{
			Bottle bottle = Triforge.Api.Game.Items.EquippedBottle;
			if (bottle != null)
			{
				ModImage modImage2 = Kept($"bottle {bottle.Number}", () => bottle.Icon);
				text = NameOf(bottle);
				modImage = modImage2;
			}
			else
			{
				Item item = Triforge.Api.Game.Items.Equipped;
				if (item != null)
				{
					ModImage modImage3 = Kept($"item {item.YItem}", () => item.Icon);
					text = NameOf(item);
					modImage = modImage3;
				}
				else
				{
					text = EngineTexts.StartNothing;
					modImage = null;
				}
			}
		}
		int num = (int)(24f * base.U);
		int num2 = StartPage.Whole(Math.Min((float)(rectangle.Height - num) - 2f * base.U, rectangle.Width), 16);
		if (modImage != null)
		{
			p.Image(modImage, 0, new Rectangle(rectangle.Center.X - num2 / 2, rectangle.Y + (rectangle.Height - num - num2) / 2, num2, num2));
		}
		Say(p, text, new Rectangle(rectangle.X, rectangle.Bottom - num, rectangle.Width, num), 18f, (modImage == null) ? UiTheme.Dim : UiTheme.Text);
	}

	private void Prizes(UiPainter p, Rectangle box)
	{
		if (FirstQuest.WorldSession.ActiveSession is { } fq)
		{
			Rectangle fqRect = Box(p, box, StartPage.Yellow, EngineTexts.StartTriforce);
			int mask = fq.TriforceMask;
			int cols = 4, rows = 2;
			float cw = (float)fqRect.Width / cols;
			float ch = (float)fqRect.Height / rows;
			float side = Math.Min(cw * 0.78f, ch * 0.82f);
			int triH = Math.Max(4, (int)(side * 0.866f));
			for (int k = 0; k < 8; k++)
			{
				bool has = ((mask >> k) & 1) != 0;
				float cx = fqRect.X + (k % cols + 0.5f) * cw;
				float cy = fqRect.Y + (k / cols + 0.5f) * ch - triH / 2f;
				Color col = has ? UiTheme.Gold : UiTheme.PanelLine;
				for (int row = 0; row < triH; row++)
				{
					int hw = (int)MathF.Round((row + 1f) / triH * side * 0.5f);
					p.Fill(new Rectangle((int)cx - hw, (int)cy + row, Math.Max(1, 2 * hw), 1), col);
				}
			}
			return;
		}
		bool flag = Triforge.Api.Game.Memory.sram_progress_indicator < 3;
		Rectangle rectangle = Box(p, box, StartPage.Yellow, flag ? EngineTexts.StartPendants : EngineTexts.StartCrystals);
		if (flag)
		{
			int num = StartPage.Whole(Math.Min((float)rectangle.Height / 2f - 2f * base.U, (float)rectangle.Width / 3f), 16);
			(float, int)[] array = new(float, int)[3]
			{
				(0f, 0),
				(-1f, 1),
				(1f, 1)
			};
			List<DungeonPrize> list = Triforge.Api.Game.Items.Pendants.OrderBy((DungeonPrize d) => d.Bit).ToList();
			for (int i = 0; i < list.Count && i < 3; i++)
			{
				DungeonPrize d3 = list[i];
				var (num2, num3) = array[i];
				p.Image(Kept($"pendant {d3.Number} {d3.Has}", () => d3.Icon), 0, new Rectangle((int)((float)rectangle.Center.X + num2 * (float)num * 0.95f - (float)num / 2f), rectangle.Y + num3 * (rectangle.Height / 2) + (rectangle.Height / 2 - num) / 2, num, num));
			}
			return;
		}
		List<DungeonPrize> list2 = Triforge.Api.Game.Items.Crystals.OrderBy((DungeonPrize d) => d.Bit).ToList();
		int num4 = Math.Max(1, (int)Math.Min((float)rectangle.Height / 3f / 9f, (float)rectangle.Width / 3f / 18f));
		int num5 = 16 * num4;
		int num6 = 8 * num4;
		int[] array2 = new int[3] { 2, 3, 2 };
		int j = 0;
		int num7 = 0;
		for (; j < 3; j++)
		{
			int num8 = 0;
			while (num8 < array2[j] && num7 < list2.Count)
			{
				DungeonPrize d2 = list2[num7];
				p.Image(Kept($"crystal {d2.Number} {d2.Has}", () => d2.Icon), 0, new Rectangle((int)((float)rectangle.Center.X + ((float)num8 - (float)array2[j] / 2f) * (float)num5 * 1.15f), rectangle.Y + rectangle.Height * (2 * j + 1) / 6 - num6 / 2, num5, num6));
				num8++;
				num7++;
			}
		}
	}

	private void Bottles(UiPainter p, Rectangle box)
	{
		Rectangle rectangle = Box(p, box, StartPage.Yellow, EngineTexts.StartBottles);
		int number = Triforge.Api.Game.Items.EquippedBottle.Number;
		foreach (Bottle b in Triforge.Api.Game.Items.Bottles)
		{
			if (b.Content != 0)
			{
				int num = b.Number - 1;
				Rectangle rectangle2 = new Rectangle(rectangle.X + num % 2 * rectangle.Width / 2, rectangle.Y + num / 2 * rectangle.Height / 2, rectangle.Width / 2, rectangle.Height / 2);
				Cell(p, rectangle2, Kept($"bottle {b.Number}", () => b.Icon), b.Number == number);
				Touch(rectangle2, delegate
				{
					b.Equip();
				});
			}
		}
	}

	private void Gear(UiPainter p, Rectangle box)
	{
		Rectangle room = Box(p, box, StartPage.Yellow, EngineTexts.StartEquipment);
		int num = (int)(17f * base.U);
		Dungeon currentDungeon = Triforge.Api.Game.World.CurrentDungeon;
		int num2 = (int)(((float)(room.Height - num) - 4f * base.U) / 2f);
		int side = StartPage.Whole(Math.Min(num2, (float)room.Width / 3f), 16);
		for (int i = 0; i < 3; i++)
		{
			Item e = Triforge.Api.Game.Items[Worn[i]];
			if (e.Has || e.Equipment == Equipment.Armor)
			{
				p.Image(Kept($"gear {e.Equipment} {e.Level}", () => e.Icon), 0, Third(room, i, room.Y, num2, side));
			}
		}
		int num3 = room.Y + num2;
		p.Fill(new Rectangle(room.X, num3, room.Width, Math.Max(1, (int)base.U)), StartPage.Yellow * 0.6f);
		Say(p, (currentDungeon != null) ? EngineTexts.StartDungeon : EngineTexts.StartHearts, new Rectangle(room.X, num3 + (int)(2f * base.U), room.Width, num), 14f, UiTheme.Dim);
		num3 = room.Bottom - num2;
		if (currentDungeon == null)
		{
			int heartPieces = Triforge.Api.Game.Link.HeartPieces;
			p.Image(Kept($"heart {heartPieces}", () => Triforge.Api.Game.Items.HeartPieceIcon), 0, Third(room, 1, num3, num2, side));
			return;
		}
		if (currentDungeon.HasMap)
		{
			p.Image(Triforge.Api.Game.Items.MenuIcon(MenuPicture.Map), 0, Third(room, 0, num3, num2, side));
		}
		if (currentDungeon.HasCompass)
		{
			p.Image(Triforge.Api.Game.Items.MenuIcon(MenuPicture.Compass), 0, Third(room, 1, num3, num2, side));
		}
		if (currentDungeon.HasBigKey)
		{
			p.Image(Triforge.Api.Game.Items.MenuIcon(MenuPicture.BigKey), 0, Third(room, 2, num3, num2, side));
		}
	}

	private void Cell(UiPainter p, Rectangle cell, ModImage picture, bool on)
	{
		if (on)
		{
			Held(p, cell);
		}
		p.Image(picture, 0, StartPage.Square(cell.Center, StartPage.Whole((float)Math.Min(cell.Width, cell.Height) * 0.74f, 16)));
	}

	private static Rectangle Third(Rectangle room, int i, int y, int high, int side)
	{
		return new Rectangle(room.X + (2 * i + 1) * room.Width / 6 - side / 2, y + (high - side) / 2, side, side);
	}

	private static ModImage Kept(string name, Func<ModImage> now)
	{
		if (Triforge.Api.Game.Graphics.IsHudShown || !s_kept.ContainsKey(name))
		{
			s_kept[name] = now();
		}
		return s_kept[name];
	}

	private static string NameOf(Item item)
	{
		ItemId yItem = item.YItem;
		int level = item.Level;
		switch (yItem)
		{
		case ItemId.Bow:
			switch (level)
			{
			case 1:
			case 3:
				return Language.Say("Bow");
			case 2:
				return Language.Say("Bow and arrows");
			default:
				return Language.Say("Bow and silver arrows");
			}
		case ItemId.Boomerang:
			if (level == 1)
			{
				return Language.Say("Boomerang");
			}
			return Language.Say("Magical boomerang");
		case ItemId.Mushroom:
			if (level == 1)
			{
				return Language.Say("Mushroom");
			}
			return Language.Say("Magic powder");
		case ItemId.Flute:
			if (level == 1)
			{
				return Language.Say("Shovel");
			}
			return Language.Say("Flute");
		case ItemId.Hookshot:
			return Language.Say("Hookshot");
		case ItemId.Bombs:
			return Language.Say("Bombs");
		case ItemId.FireRod:
			return Language.Say("Fire rod");
		case ItemId.IceRod:
			return Language.Say("Ice rod");
		case ItemId.Bombos:
			return Language.Say("Bombos");
		case ItemId.Ether:
			return Language.Say("Ether");
		case ItemId.Quake:
			return Language.Say("Quake");
		case ItemId.Lamp:
			return Language.Say("Lamp");
		case ItemId.Hammer:
			return Language.Say("Magic hammer");
		case ItemId.BugNet:
			return Language.Say("Bug net");
		case ItemId.Book:
			return Language.Say("Book of Mudora");
		case ItemId.CaneOfSomaria:
			return Language.Say("Cane of Somaria");
		case ItemId.CaneOfByrna:
			return Language.Say("Cane of Byrna");
		case ItemId.Cape:
			return Language.Say("Magic cape");
		case ItemId.Mirror:
			return Language.Say("Magic mirror");
		default:
			return item.Name;
		}
	}

	private static string NameOf(Bottle bottle)
	{
		return bottle.Content switch
		{
			BottleContent.Mushroom => Language.Say("Mushroom"), 
			BottleContent.Empty => Language.Say("Empty bottle"), 
			BottleContent.RedPotion => Language.Say("Red potion"), 
			BottleContent.GreenPotion => Language.Say("Green potion"), 
			BottleContent.BluePotion => Language.Say("Blue potion"), 
			BottleContent.Fairy => Language.Say("Fairy"), 
			BottleContent.Bee => Language.Say("Bee"), 
			BottleContent.GoodBee => Language.Say("Good bee"), 
			_ => bottle.Name, 
		};
	}
}
