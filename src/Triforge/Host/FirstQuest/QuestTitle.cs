using System;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Presentation.Ui;
using static FirstQuest.Said;

namespace FirstQuest;

/// <summary>The remake's own title, over the other game's: the land where the quest begins goes slowly by, its name on it.</summary>
internal sealed class QuestTitle(Func<int, uint[]> picture, int start)
{
    private const int ScreenW = RomReader.ScreenW, ScreenH = RomReader.ScreenH, Wide = 4, High = 2, W = Wide * ScreenW, H = High * ScreenH;

    private Color[] _land;
    private readonly long _from = Environment.TickCount64;

    public void Draw(UiPainter p)
    {
        var v = p.GameView;
        _land ??= Land();
        p.Clip(v);
        p.Fill(v, Color.Black);
        // a little larger than the view; there and back in a minute and a half
        float scale = Math.Max(v.Height * 1.2f / H, v.Width * 1.25f / W), at = 0.5f - 0.5f * MathF.Cos((Environment.TickCount64 - _from) / 45000f * MathF.PI);
        int w = (int)(W * scale), h = (int)(H * scale);
        p.Veil(W, H, _land, new Rectangle(v.X - (int)((w - v.Width) * at), v.Y - (int)((h - v.Height) * (1 - at)), w, h));
        p.Fill(v, Color.Black * 0.45f);

        float cx = v.Center.X, y = v.Y + v.Height * 0.20f;
        int unit = Math.Max(1, v.Height / 200);
        for (int i = 0; i < 3; i++)
            for (int j = 0; j < 8; j++)
                p.Fill(new Rectangle((int)cx + (i == 0 ? 0 : i == 1 ? -8 : 8) * unit - j * unit, (int)y + ((i == 0 ? 0 : 8) + j) * unit, (j * 2 + 1) * unit, unit), j == 7 ? UiTheme.GoldDark : UiTheme.Gold);
        Line(p, T("The Legend of Zelda"), cx, v.Y + v.Height * 0.36f, v.Height * 0.15f, v.Width * 0.9f, UiTheme.Gold, UiTextSize.Title);
        Line(p, T("Its first quest, on A Link to the Past's engine"), cx, v.Y + v.Height * 0.55f, v.Height * 0.055f, v.Width * 0.9f, UiTheme.Text, UiTextSize.Normal);
        if (TitleScreen.Instance.IsWaiting && (Environment.TickCount64 - _from) % 1200 < 850)
            Line(p, T("Press Start"), cx, v.Y + v.Height * 0.78f, v.Height * 0.06f, v.Width * 0.9f, Color.White, UiTextSize.Normal);
        p.Clip(null);
    }

    // A line so high in the middle of the view, less when it would not fit.
    private static void Line(UiPainter p, string text, float cx, float y, float high, float room, Color color, UiTextSize size)
    {
        float zoom = Math.Min(high / p.LineHeight(size), room / Math.Max(1, p.Measure(text, size).X));
        p.TextCentered(text, cx, y, color, size, zoom);
    }

    private Color[] Land()
    {
        int col = Math.Clamp(start % RomReader.Across - 1, 0, RomReader.Across - Wide), row = Math.Clamp(start / RomReader.Across - 1, 0, RomReader.Down - High);
        var land = new Color[W * H];
        for (int s = 0; s < Wide * High; s++)
        {
            uint[] one = picture((row + s / Wide) * RomReader.Across + col + s % Wide);
            for (int y = 0; y < ScreenH; y++)
                for (int x = 0; x < ScreenW; x++)
                    land[(s / Wide * ScreenH + y) * W + s % Wide * ScreenW + x] = new Color(one[y * ScreenW + x] | 0xFF000000);
        }
        return land;
    }
}
