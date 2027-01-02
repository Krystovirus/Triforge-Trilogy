using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Triforge.Classic;
using Triforge.Engine.Settings;
using Triforge.Presentation.Ui;

namespace Triforge.Host.Classic;

/// <summary>The marks over the panel's map (<see cref="ClassicMark"/>): a small picture for each, a tick on what is done, its name when it is touched.</summary>
internal sealed class MapMarks
{
    private const int kSide = 11;

    // . nothing, and the colours of kColours; the dark line around is made of them
    private static readonly Dictionary<ClassicMarkKind, string[]> kPictures = new()
    {
        [ClassicMarkKind.Town] = ["...........", ".....r.....", "....rrr....", "...rrrrr...", "..rrrrrrr..", ".rrrrrrrrr.", "..wwwwwww..", "..wwwbbww..", "..wwwbbww..", "..wwwbbww..", "..........."],
        [ClassicMarkKind.Shop] = ["...........", "....yyy....", ".....y.....", "....bbb....", "...bbbbb...", "..bbbybbb..", "..bbyyybb..", "..bbyyybb..", "..bbbybbb..", "...bbbbb...", "..........."],
        [ClassicMarkKind.Heart] = ["...........", "..rr...rr..", ".rwrr.rrrr.", ".rwrrrrrrr.", ".rrrrrrrrr.", ".rrrrrrrrr.", "..rrrrrrr..", "...rrrrr...", "....rrr....", ".....r.....", "..........."],
        [ClassicMarkKind.Magic] = ["...........", "....bbb....", "....www....", "....ggg....", "...gwggg...", "..gwggggg..", "..gwggggg..", "..ggggggg..", "..ggggggg..", "...ggggg...", "..........."],
        [ClassicMarkKind.Item] = ["...........", "...........", "..bbbbbbb..", ".bbbbbbbbb.", ".bbbbbbbbb.", ".yyyywyyyy.", ".bbbbwbbbb.", ".bbbbbbbbb.", ".bbbbbbbbb.", ".yyyyyyyyy.", "..........."],
        [ClassicMarkKind.Key] = ["...........", "...yyy.....", "..yy.yy....", "..yy.yy....", "...yyy.....", "....y......", "....y......", "....yyy....", "....y......", "....yyy....", "..........."],
        [ClassicMarkKind.Money] = ["...........", "...yyyyy...", "..yyyyyyy..", ".yyywyyyyy.", ".yywyyyyyy.", ".yywyyyyyy.", ".yywyyyyyy.", ".yyyyyyyyy.", "..yyyyyyy..", "...yyyyy...", "..........."],
        [ClassicMarkKind.Life] = ["...........", "........g..", ".......gg..", ".g....g.g..", ".g......g..", "ggg.....g..", ".g......g..", ".g......g..", "........g..", ".......ggg.", "..........."],
        [ClassicMarkKind.Way] = ["...........", "........ww.", "........ww.", "......wwww.", "......wwcc.", "....wwwwcc.", "....wwcccc.", "..wwwwcccc.", "..wwcccccc.", ".wwwcccccc.", "..........."],
    };

    private static Color ColourOf(char c) => c switch
    {
        'r' => new Color(228, 64, 52), 'w' => new Color(248, 240, 222), 'b' => new Color(164, 100, 48), 'y' => new Color(244, 196, 64), 'g' => new Color(84, 200, 96), _ => new Color(150, 150, 168),
    };

    private ClassicMark? _named;

    public static int Shown => SettingsStore.General.Extras.MapMarks;

    /// <summary>Over the map, which is drawn at <paramref name="map"/> and seen in <paramref name="page"/>; what can be touched goes to <paramref name="touch"/>.</summary>
    public void Draw(UiPainter p, Rectangle page, Rectangle map, ClassicPanel panel, MapClouds clouds, List<(Rectangle Box, Action Do)> touch)
    {
        if (Shown == 0 || panel.Marks.Count == 0)
            return;
        int point = Math.Max(1, (int)MathF.Round(1.5f * p.S)), side = kSide * point;
        bool named = false;
        // (the done ones first: what there still is lies over them)
        for (int pass = 0; pass < 2; pass++)
            foreach (var mark in panel.Marks)
            {
                if (mark.Done != (pass == 0) || Shown == 1 && (mark.Unseen || panel is { Seen: null, Level: 0 } && !clouds.Clear(mark.X, mark.Y)))
                    continue;
                var box = new Rectangle((int)(map.X + mark.X * map.Width) - side / 2, (int)(map.Y + mark.Y * map.Height) - side / 2, side, side);
                // (whole, where it stands at the map's edge)
                box.X = Math.Clamp(box.X, map.X + 2 * point, map.Right - side - 2 * point);
                box.Y = Math.Clamp(box.Y, map.Y + 2 * point, map.Bottom - side - 2 * point);
                if (!page.Intersects(box))
                    continue;
                bool on = _named is { } n && n.X == mark.X && n.Y == mark.Y && n.Name == mark.Name;
                named |= on;
                if (on)
                    p.Disc(box.Center.ToVector2(), side * 0.8f, UiTheme.RingColor);
                if (mark.Kind == ClassicMarkKind.Place)
                    Place(p, box, mark, point);
                else
                    Picture(p, box, kPictures[mark.Kind], point, mark.Done);
                if (mark.Done)
                    p.Check(new Vector2(box.Right - 2 * point, box.Bottom - 2 * point), 4 * point, new Color(52, 140, 72));
                var finger = box;
                finger.Inflate(side / 3, side / 3);
                touch.Add((Rectangle.Intersect(finger, page), () => _named = on ? null : mark));
            }
        if (!named || _named is not { } said)
            return;
        // its name, along the page's foot; over its head where Link himself is at the foot
        string what = string.Format(Language.Say(said.Name), said.Number) + (said.Done ? "  ·  " + Language.Say(said.Kind == ClassicMarkKind.Town ? "the spell is learned" : said.Kind == ClassicMarkKind.Place ? "done" : "taken") : "");
        float tall = p.LineHeight(UiTextSize.Normal) + 12 * p.S;
        bool over = panel.MapX >= 0 && map.Y + panel.MapY * map.Height > page.Bottom - 1.5f * tall;
        var bar = new Rectangle(page.X, over ? page.Y : (int)(page.Bottom - tall), over && panel.Level == 0 ? page.Width - (int)(74 * p.S) : page.Width, (int)tall);
        p.Fill(bar, UiTheme.Bar);
        p.TextCentered(p.Ellipsis(what, bar.Width - 24 * p.S, UiTextSize.Normal), bar.Center.X, bar.Y + 6 * p.S, UiTheme.BarText, UiTextSize.Normal);
    }

    // A dungeon, a palace, what the whole way is for: a gate, its number in it.
    private static void Place(UiPainter p, Rectangle box, ClassicMark mark, int point)
    {
        box.Inflate(point, point);
        p.Fill(box, new Color(20, 14, 18));
        box.Inflate(-point, -point);
        p.Fill(box, mark.Done ? new Color(120, 104, 64) : new Color(244, 196, 64));
        box.Inflate(-point, -point);
        p.Fill(box, mark.Done ? new Color(52, 46, 48) : new Color(112, 28, 32));
        if (mark.Number == 0)
        {
            // (one without a number: a small triangle)
            int high = box.Height * 6 / 10;
            for (int i = 0; i < high; i++)
                p.Fill(new Rectangle(box.Center.X - (i + 1) * 7 / 12, box.Center.Y - high / 2 + i, Math.Max(1, (i + 1) * 7 / 6), 1), UiTheme.Gold);
            return;
        }
        float zoom = box.Height * 0.95f / p.LineHeight(UiTextSize.Normal);
        p.TextCentered(mark.Number.ToString(), box.Center.X, box.Center.Y - p.LineHeight(UiTextSize.Normal) * zoom / 2, mark.Done ? new Color(190, 184, 170) : Color.White, UiTextSize.Normal, zoom);
    }

    private static void Picture(UiPainter p, Rectangle box, string[] rows, int point, bool faded)
    {
        // the dark line first, a point around all there is
        for (int pass = 0; pass < 2; pass++)
            for (int y = 0; y < kSide; y++)
                for (int x = 0; x < kSide;)
                {
                    char c = rows[y][x];
                    int to = x + 1;
                    while (to < kSide && (pass == 0 ? (rows[y][to] == '.') == (c == '.') : rows[y][to] == c)) to++;
                    if (c != '.')
                    {
                        var at = new Rectangle(box.X + x * point, box.Y + y * point, (to - x) * point, point);
                        if (pass == 0)
                            at.Inflate(point, point);
                        p.Fill(at, pass == 0 ? new Color(20, 14, 18) : faded ? Color.Lerp(ColourOf(c), new Color(96, 92, 96), 0.6f) : ColourOf(c));
                    }
                    x = to;
                }
    }
}
