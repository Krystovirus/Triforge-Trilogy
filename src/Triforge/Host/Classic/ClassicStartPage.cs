using System;
using System.Linq;
using Microsoft.Xna.Framework;
using Triforge.Classic;
using Triforge.Host.Panel;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Classic;

internal sealed class ClassicStartPage : StartPage
{
	private const int Across = 4;

	private readonly IClassicGame _game;

	private static readonly EngineText[] s_spells = new EngineText[8]
	{
		EngineTexts.SpellShield,
		EngineTexts.SpellJump,
		EngineTexts.SpellLife,
		EngineTexts.SpellFairy,
		EngineTexts.SpellFire,
		EngineTexts.SpellReflect,
		EngineTexts.SpellSpell,
		EngineTexts.SpellThunder
	};

	private static readonly Color Gold = new Color(248, 184, 48);

	private static readonly Color Pale = new Color(74, 60, 40);

	protected override bool Free => _game.Playing;

	public ClassicStartPage(IClassicGame game)
	{
		_game = game;
	}

	protected override void DrawIn(UiPainter p, Rectangle all, int gap)
	{
		ClassicPanel panel = _game.Panel;
		if (panel != null)
		{
			int num = (int)((float)all.Width * 0.63f);
			int width = all.Width - num - gap;
			int num2 = (int)((float)all.Height * 0.5f);
			int x = all.X + num + gap;
			Items(p, new Rectangle(all.X, all.Y, num, num2), panel);
			OnB(p, new Rectangle(x, all.Y, width, num2), panel);
			Rectangle box = new Rectangle(all.X, all.Y + num2 + gap, num, all.Height - num2 - gap);
			if (panel.MostCrystals > 0)
			{
				Levels(p, box, panel);
			}
			else if (panel.Level > 0)
			{
				Dungeon(p, box, panel);
			}
			else
			{
				Triforce(p, box, panel);
			}
			Gear(p, new Rectangle(x, box.Y, width, box.Height), panel);
		}
	}

	private void Items(UiPainter p, Rectangle box, ClassicPanel panel)
	{
		Rectangle rectangle = ((panel.MostMagic > 0) ? Box(p, box, StartPage.Green, EngineTexts.StartSpells) : Letter(p, "B", Box(p, box, StartPage.Green, EngineTexts.StartItems), StartPage.Green));
		int num = Math.Max(1, (panel.Items.Count + 4 - 1) / 4);
		float num2 = (float)rectangle.Width / 4f;
		float num3 = (float)rectangle.Height / (float)num;
		for (int i = 0; i < panel.Items.Count; i++)
		{
			ClassicItem item = panel.Items[i];
			if (item.Picture == null)
			{
				continue;
			}
			Rectangle rectangle2 = new Rectangle((int)((float)rectangle.X + (float)(i % 4) * num2), (int)((float)rectangle.Y + (float)(i / 4) * num3), (int)num2, (int)num3);
			if (item.Chosen)
			{
				Held(p, rectangle2);
			}
			ClassicSidePanel.Picture(p, item.Picture, rectangle2, 0.8f);
			if (item.Usable)
			{
				Touch(rectangle2, delegate
				{
					_game.Choose(item.Id);
				});
			}
		}
	}

	private void OnB(UiPainter p, Rectangle box, ClassicPanel panel)
	{
		Rectangle rectangle = Box(p, box, StartPage.Green, null);
		int num = (int)(24f * base.U);
		ClassicItem classicItem = panel.Items.FirstOrDefault((ClassicItem i) => i.Chosen);
		if (classicItem?.Picture != null)
		{
			ClassicImage? picture = classicItem.Picture;
			Rectangle box2 = rectangle;
			box2.Height = rectangle.Height - num;
			ClassicSidePanel.Picture(p, picture, box2, 0.9f);
		}
		object obj;
		if (panel.MostMagic <= 0 || !(classicItem?.Picture != null))
		{
			if (!(classicItem?.Picture == null))
			{
				int? count = classicItem.Count;
				if (count.HasValue)
				{
					int valueOrDefault = count.GetValueOrDefault();
					obj = $"{valueOrDefault} / {panel.MostBombs}";
				}
				else
				{
					obj = "B";
				}
			}
			else
			{
				obj = (string)EngineTexts.StartNothing;
			}
		}
		else
		{
			obj = (string)s_spells[classicItem.Id];
		}
		string text = (string)obj;
		Say(p, text, new Rectangle(rectangle.X, rectangle.Bottom - num, rectangle.Width, num), 18f, (classicItem?.Picture == null) ? UiTheme.Dim : UiTheme.Text);
	}

	private void Gear(UiPainter p, Rectangle box, ClassicPanel panel)
	{
		Rectangle rectangle = Box(p, box, StartPage.Yellow, EngineTexts.StartEquipment);
		float num = (float)rectangle.Width / 3f;
		float num2 = (float)rectangle.Height / 3f;
		for (int i = 0; i < panel.Gear.Count && i < 9; i++)
		{
			ClassicImage picture = panel.Gear[i].Picture;
			if ((object)picture != null)
			{
				ClassicSidePanel.Picture(p, picture, new Rectangle((int)((float)rectangle.X + (float)(i % 3) * num), (int)((float)rectangle.Y + (float)(i / 3) * num2), (int)num, (int)num2), 0.95f);
			}
		}
	}

	private void Levels(UiPainter p, Rectangle box, ClassicPanel panel)
	{
		Rectangle rectangle = Box(p, box, StartPage.Red, EngineTexts.StartLevels);
		int num = rectangle.Height / 4;
		int num2 = Math.Max(4, (int)(12f * base.U));
		int num3 = (int)((float)rectangle.Width * 0.42f);
		(EngineText, int, Color)[] array = new(EngineText, int, Color)[3]
		{
			(EngineTexts.LevelAttack, panel.Attack, new Color(224, 144, 48)),
			(EngineTexts.LevelMagic, panel.MagicLevel, new Color(56, 176, 80)),
			(EngineTexts.LevelLife, panel.LifeLevel, new Color(228, 60, 48))
		};
		for (int i = 0; i < array.Length; i++)
		{
			int num4 = rectangle.Y + i * num;
			Say(p, $"{array[i].Item1} {array[i].Item2}", new Rectangle(rectangle.X, num4, num3, num), 18f, UiTheme.Text);
			int num5 = (rectangle.Width - num3) / 8;
			for (int j = 0; j < 8; j++)
			{
				p.Fill(new Rectangle(rectangle.X + num3 + j * num5, num4 + (num - num2) / 2, num5 - Math.Max(1, (int)(3f * base.U)), num2), (j < array[i].Item2) ? array[i].Item3 : UiTheme.PanelLine);
			}
		}
		ClassicSidePanel.Crystals(p, new Rectangle(rectangle.X + rectangle.Width / 6, rectangle.Y + 3 * num, rectangle.Width * 2 / 3, num), panel);
	}

	private void Triforce(UiPainter p, Rectangle box, ClassicPanel panel)
	{
		Rectangle rectangle = Box(p, box, StartPage.Red, EngineTexts.StartTriforce);
		float num = Math.Min((float)rectangle.Width * 0.9f, (float)rectangle.Height * 0.96f / 0.5f);
		float num2 = num * 0.5f / 2f;
		float num3 = Math.Max(1f, 1.5f * base.U);
		float num4 = rectangle.Center.X;
		float num5 = (float)rectangle.Center.Y - num2;
		for (int i = 0; i < (int)(2f * num2); i++)
		{
			float num6 = ((float)i + 0.5f) / (2f * num2) * num / 2f;
			int y2 = (int)num5 + i;
			if ((float)i < num2)
			{
				Row(num4 - num6, num4 - num3 / 2f, y2, 0);
				Row(num4 + num3 / 2f, num4 + num6, y2, 1);
				continue;
			}
			float num7 = ((float)i - num2) / num2 * num / 4f;
			float num8 = num / 4f;
			if (!((float)i - num2 < num3))
			{
				Row(num4 - num6, num4 - num8 - num3 / 2f, y2, 2);
				Row(num4 - num8 + num3 / 2f, num4 - num8 + num7 - num3 / 2f, y2, 5);
				Row(num4 - num8 + num7 + num3 / 2f, num4 - num3 / 2f, y2, 4);
				Row(num4 + num3 / 2f, num4 + num8 - num7 - num3 / 2f, y2, 6);
				Row(num4 + num8 - num7 + num3 / 2f, num4 + num8 - num3 / 2f, y2, 7);
				Row(num4 + num8 + num3 / 2f, num4 + num6, y2, 3);
			}
		}
		int Bit(int piece)
		{
			return (panel.TriforcePieces >> piece) & 1;
		}
		void Row(float from, float to, int y, int piece)
		{
			if (to > from)
			{
				p.Fill(new Rectangle((int)from, y, Math.Max(1, (int)to - (int)from), 1), (Bit(piece) != 0) ? Gold : Pale);
			}
		}
	}

	private void Dungeon(UiPainter p, Rectangle box, ClassicPanel panel)
	{
		Rectangle rectangle = Box(p, box, StartPage.Red, $"{EngineTexts.StartDungeon} {panel.Level}");
		ClassicImage map = panel.Map;
		if ((object)map != null)
		{
			float num = Math.Min((float)rectangle.Width / (float)map.Width, (float)rectangle.Height / (float)map.Height);
			Rectangle dest = new Rectangle(0, 0, (int)((float)map.Width * num), (int)((float)map.Height * num));
			dest.Offset(rectangle.Center.X - dest.Width / 2, rectangle.Center.Y - dest.Height / 2);
			p.Pixels(map.Width, map.Height, map.Pixels, dest);
			if (!(panel.MapX < 0f))
			{
				Vector2 c = new Vector2((float)dest.X + panel.MapX * (float)dest.Width, (float)dest.Y + panel.MapY * (float)dest.Height);
				p.Disc(c, 7f * base.U, UiTheme.Value);
				p.Disc(c, 4.5f * base.U, UiTheme.RingColor);
			}
		}
	}
}
