using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Panel;

internal abstract class StartPage : UiScreen
{
	protected static readonly Color Green = new Color(24, 192, 72);

	protected static readonly Color Red = new Color(224, 40, 48);

	protected static readonly Color Yellow = new Color(240, 168, 56);

	protected static readonly Color Inside = new Color(16, 12, 8);

	private readonly List<(Rectangle Place, Action Do)> _touch = new List<(Rectangle, Action)>();

	protected float U { get; private set; } = 1f;


	public override bool ShowsGame => false;

	internal override bool TouchSized => true;

	protected abstract bool Free { get; }

	protected virtual void Chosen()
	{
	}

	protected abstract void DrawIn(UiPainter p, Rectangle all, int gap);

	protected void Touch(Rectangle place, Action act)
	{
		_touch.Add((place, act));
	}

	public override void Update(UiInput input)
	{
		if (!input.Click)
		{
			return;
		}
		foreach (var (rectangle, action) in _touch)
		{
			if (rectangle.Contains(input.Mouse))
			{
				if (Free)
				{
					action();
					Chosen();
				}
				break;
			}
		}
	}

	public override void Draw(UiPainter p)
	{
		_touch.Clear();
		p.Background();
		U = Math.Min((float)p.Width / 620f, (float)p.Height / 400f);
		int num = (int)(7f * U);
		DrawIn(p, new Rectangle(num, num, p.Width - 2 * num, p.Height - 2 * num), num);
	}

	protected Rectangle Box(UiPainter p, Rectangle r, Color color, string title)
	{
		int num = ((title != null) ? ((int)(9f * U)) : 0);
		Rectangle r2 = new Rectangle(r.X, r.Y + num, r.Width, r.Height - num);
		p.Fill(r2, color);
		p.Fill(Within(r2, 3.5f * U), Color.White);
		p.Fill(Within(r2, 5.5f * U), Inside);
		if (title != null)
		{
			float num2 = p.Measure(title, UiTextSize.Normal).X * 16f * 1.2f * U / p.LineHeight(UiTextSize.Normal);
			Rectangle r3 = new Rectangle((int)((float)r2.X + 15f * U), r.Y, (int)(num2 + 12f * U), (int)(18f * U));
			p.Fill(r3, Inside);
			Say(p, title, new Rectangle((int)((float)r3.X + 6f * U), r3.Y, r3.Width, r3.Height), 16f, UiTheme.Text, false);
		}
		int num3 = (int)((float)num + 9f * U);
		return new Rectangle((int)((float)r2.X + 12f * U), r2.Y + num3, (int)((float)r2.Width - 24f * U), (int)((float)(r2.Height - num3) - 10f * U));
	}

	protected Rectangle Letter(UiPainter p, string letter, Rectangle room, Color color)
	{
		p.Text(letter, room.X, room.Y, color, UiTextSize.Title, 30f * U / p.LineHeight(UiTextSize.Title));
		int num = (int)(30f * U);
		return new Rectangle(room.X + num, room.Y, room.Width - num, room.Height);
	}

	protected void Held(UiPainter p, Rectangle cell)
	{
		float num = (float)Math.Min(cell.Width, cell.Height) * 0.5f;
		p.Circle(cell.Center.ToVector2(), num, Green);
		p.Circle(cell.Center.ToVector2(), num - 3f * U, new Color(16, 56, 28));
	}

	protected static int Whole(float room, int pixels)
	{
		return Math.Max(1, (int)(room / (float)pixels)) * pixels;
	}

	protected static Rectangle Square(Point centre, int side)
	{
		return new Rectangle(centre.X - side / 2, centre.Y - side / 2, side, side);
	}

	protected void Say(UiPainter p, string text, Rectangle r, float size, Color color, bool centred = true)
	{
		float num = p.LineHeight(UiTextSize.Normal);
		float val = size * 1.2f * U / num;
		float x = p.Measure(text, UiTextSize.Normal).X;
		val = Math.Min(val, (float)r.Width / Math.Max(1f, x));
		p.Text(text, centred ? ((float)r.Center.X - x * val / 2f) : ((float)r.X), (float)r.Y + ((float)r.Height - num * val) / 2f, color, UiTextSize.Normal, val);
	}

	protected static Rectangle Within(Rectangle r, float by)
	{
		r.Inflate(-(int)by, -(int)by);
		return r;
	}
}
