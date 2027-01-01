using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Engine;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Letters made of square pixels, as fonts the menus write with: Triforge's own capitals, and those of the player's game,
/// read from its data as it runs (none of them is in Triforge). A font is made for the size it is written at, so its pixels
/// stay whole.
/// </summary>
internal sealed class PixelLetters
{
    private readonly record struct Letter(bool[,] Dots, int Advance);   // (rows, then columns)

    private readonly Dictionary<char, Letter> _letters = new();
    private readonly Dictionary<float, SpriteFont> _fonts = new();
    private readonly SpriteFont _like;      // the plain font it stands for: its line's height
    private readonly float _pixel, _step, _down;

    /// <param name="like">The plain font it stands for.</param>
    /// <param name="pixel">How big one of its pixels is where that font is at its own size.</param>
    /// <param name="step">A pixel is a whole number of times this, on the screen.</param>
    /// <param name="down">How far from the line's top its first row is, in its pixels.</param>
    private PixelLetters(SpriteFont like, float pixel, float step, float down) => (_like, _pixel, _step, _down) = (like, pixel, step, down);

    /// <summary>It can write all of that text.</summary>
    public bool Has(string text)
    {
        foreach (char c in text)
            if (c != ' ' && c != '\u00a0' && !_letters.ContainsKey(c))
                return false;
        return true;
    }

    /// <summary>The font for a text the plain one would write at this scale: to be drawn at the scale <paramref name="scale"/> then holds.</summary>
    public SpriteFont At(ref float scale)
    {
        float px = Math.Clamp(MathF.Round(_pixel * scale / _step) * _step, _step, 24);
        scale = 1;
        return _fonts.TryGetValue(px, out var f) ? f : _fonts[px] = Make(px, px / _pixel);
    }

    /// <summary>The font at the plain one's own size, for what asks for a font and scales it itself.</summary>
    public SpriteFont Whole => _whole ??= Make(_pixel, 1);
    private SpriteFont _whole;

    private SpriteFont Make(float px, float scale)
    {
        var chars = _letters.Keys.Concat(new[] { ' ', '\u00a0' }).Distinct().Order().ToList();
        int tall = (int)MathF.Ceiling(_letters.Values.Max(l => l.Dots.GetLength(0)) * px) + 2;
        const int across = 1024;
        var boxes = new List<Rectangle>();
        int x = 1, y = 1;
        foreach (char c in chars)
        {
            int w = _letters.TryGetValue(c, out var l) ? Math.Max(1, (int)MathF.Ceiling(l.Dots.GetLength(1) * px)) : 1;
            if (x + w + 1 > across) (x, y) = (1, y + tall);
            boxes.Add(new Rectangle(x, y, w, tall - 2));
            x += w + 2;
        }
        int high = y + tall;
        var dots = new Color[across * high];
        for (int i = 0; i < chars.Count; i++)
            if (_letters.TryGetValue(chars[i], out var l))
                Paint(dots, across, boxes[i], l.Dots, px);
        var tex = new Texture2D(UiTheme.Pixel.GraphicsDevice, across, high);
        tex.SetData(dots);
        int down = (int)MathF.Round(_down * px);
        var crops = boxes.Select(b => new Rectangle(0, down, b.Width, b.Height)).ToList();
        var kerns = chars.Select((c, i) => new Vector3(0, boxes[i].Width, _letters.TryGetValue(c, out var l) ? MathF.Round(l.Advance * px) - boxes[i].Width : MathF.Round(4 * px) - 1)).ToList();
        return new SpriteFont(tex, boxes, crops, chars, (int)MathF.Round(_like.LineSpacing * scale), 0, kerns, null);
    }

    // a letter's dots, each px wide: the part of each of the picture's pixels they cover (whole, when px is)
    private static void Paint(Color[] to, int across, Rectangle box, bool[,] dots, float px)
    {
        int rows = dots.GetLength(0), cols = dots.GetLength(1);
        for (int y = 0; y < box.Height; y++)
            for (int x = 0; x < box.Width; x++)
            {
                float sum = 0;
                for (int r = (int)(y / px); r < rows && r * px < y + 1; r++)
                    for (int c = (int)(x / px); c < cols && c * px < x + 1; c++)
                        if (dots[r, c])
                            sum += (MathF.Min(y + 1, (r + 1) * px) - MathF.Max(y, r * px)) * (MathF.Min(x + 1, (c + 1) * px) - MathF.Max(x, c * px));
                to[(box.Y + y) * across + box.X + x] = Color.White * Math.Clamp(sum, 0, 1);
            }
    }

    private void Add(char c, string[] rows, int gap = 1, int above = 0)
    {
        static bool On(char d) => d is not ('.' or ' ');
        int w = rows.Max(r => r.Length), left = Enumerable.Range(0, w).FirstOrDefault(x => rows.Any(r => On(r[x])), -1);
        if (left < 0)
            return;
        int right = Enumerable.Range(0, w).Last(x => rows.Any(r => On(r[x])));
        var dots = new bool[rows.Length + above, right - left + 1];
        for (int y = 0; y < rows.Length; y++)
            for (int x = left; x <= right; x++)
                dots[y + above, x - left] = On(rows[y][x]);
        _letters[c] = new Letter(dots, right - left + 1 + gap);
    }

    // The signs over a capital, two rows; those under it are left out of the pictures below, the text then in the plain letters.
    private static readonly Dictionary<char, string> kMarks = new()
    {
        ['\u0300'] = ".##...|...##.", ['\u0301'] = "...##.|.##...", ['\u0302'] = "..##..|.#..#.", ['\u0303'] = ".##.#.|#.##..",
        ['\u0308'] = ".#..#.|......", ['\u030a'] = "..##..|..##..", ['\u030c'] = ".#..#.|..##..",
    };

    // The capitals with their signs, and the small letters written as capitals.
    private void Capitals(Func<char, string[]> of)
    {
        const string blank = "........";
        for (char c = 'A'; c <= 'Z'; c++)
            if (of(c) is { } rows)
                foreach (var (mark, picture) in kMarks)
                    if ($"{c}{mark}".Normalize() is { Length: 1 } made)
                    {
                        int w = rows.Max(r => r.Length), to = Math.Max(0, (w - 6) / 2);
                        var top = picture.Split('|').Select(r => (blank[..to] + r + blank)[..w]).ToArray();
                        Add(made[0], top.Concat(rows).ToArray());
                    }
        foreach (char c in _letters.Keys.ToList())
            if (char.ToLowerInvariant(c) is var small && small != c)
                _letters[small] = _letters[c];
    }

    // room for the signs over the letters: every letter's own rows start under them
    private const int kMarkRows = 2;
    private void Lower(Predicate<char> all)
    {
        foreach (var (c, l) in _letters.ToList())
            if (all(c))
            {
                var d = new bool[l.Dots.GetLength(0) + kMarkRows, l.Dots.GetLength(1)];
                for (int y = 0; y < l.Dots.GetLength(0); y++)
                    for (int x = 0; x < l.Dots.GetLength(1); x++)
                        d[y + kMarkRows, x] = l.Dots[y, x];
                _letters[c] = l with { Dots = d };
            }
    }

    private const string kSigns = "><\u203a\u2022^:-!?,'/()+.\"·…&%0123456789";

    /// <summary>Triforge's own capitals (<see cref="GameFont"/>), for the titles.</summary>
    public static PixelLetters Own(SpriteFont titles)
    {
        var f = new PixelLetters(titles, 4, 1, 0);
        for (char c = 'A'; c <= 'Z'; c++)
            f.Add(c, GameFont.Own(c));
        f.Signs();
        f.Lower(_ => true);
        f.Capitals(GameFont.Own);
        return f;
    }

    private void Signs()
    {
        foreach (char c in kSigns)
            Add(c, GameFont.Own(c));
        foreach (var (c, like) in new[] { ('\u00bf', '?'), ('\u00a1', '!') })   // (the Spanish ones: turned upside down)
            Add(c, GameFont.Own(like).Reverse().Select(r => string.Concat(r.Reverse())).ToArray());
        foreach (var (c, like) in new[] { ('\u2019', '\''), ('\u2018', '\''), ('\u201c', '"'), ('\u201d', '"'), ('\u2013', '-'), ('\u2014', '-') })
            _letters[c] = _letters[like];
    }

    /// <summary>The capitals of the player's game (its HUD's), for the titles; the signs it has none for are Triforge's.</summary>
    public static PixelLetters OfGameTitles(SpriteFont titles)
    {
        var f = new PixelLetters(titles, 4, 1, 0);
        static string[] Rows(char c) => GameFont.Hud(c)?[1..7];
        for (char c = 'A'; c <= 'Z'; c++)
            f.Add(c, Rows(c));
        f.Signs();
        f.Lower(_ => true);
        f.Capitals(Rows);
        return f;
    }

    /// <summary>The letters of the player's game's messages, for the texts; null: it has none of ours (the Japanese one's).</summary>
    public static PixelLetters OfGameTexts(SpriteFont texts)
    {
        var env = ZeldaRtl.Env;
        if (env?.dialogueFontData == null || JapaneseMessages.InUse)
            return null;
        var tiles = TypeHelpers.FindIndexInMemblk(env.dialogue_font_blk, 0);
        var widths = TypeHelpers.FindIndexInMemblk(env.dialogue_font_blk, 1);
        if (tiles.ptr == null || widths.ptr == null)
            return null;
        var f = new PixelLetters(texts, 1.75f, 0.5f, 0);
        string[] alphabet = DialogueAlphabets.Current;
        for (int code = 0; code < alphabet.Length && code < widths.size; code++)
        {
            string l = alphabet[code] == "[...]" ? "\u2026" : alphabet[code];
            int at = tiles.offset + ((code & 0x70) * 2 + (code & 0xf)) * 16;
            if (l.Length != 1 || l[0] == ' ' || at + 17 * 16 > tiles.offset + tiles.size)
                continue;
            var rows = new string[16];
            for (int y = 0; y < 16; y++)
            {
                int o = at + (y < 8 ? 0 : 256) + (y & 7) * 2;
                // (the letter itself is the colour 2, its shade the others)
                rows[y] = string.Concat(Enumerable.Range(0, 8).Select(x => (tiles.ptr[o] >> (7 - x) & 1 | (tiles.ptr[o + 1] >> (7 - x) & 1) << 1) == 2 ? '#' : '.'));
            }
            f.Add(l[0], rows, 2);
        }
        if (!f._letters.ContainsKey('e'))
            return null;
        foreach (var (c, like) in new[] { ('\u2019', '\''), ('\u2013', '-'), ('\u201c', '"'), ('\u201d', '"') })
            if (f._letters.TryGetValue(like, out var l))
                f._letters[c] = l;
        // signs the messages do without, drawn as thin as its letters
        foreach (var (c, rows) in kThin)
            if (!f._letters.ContainsKey(c))
                f.Add(c, rows.Split('|'), 2);
        return f;
    }

    // (the letters' own foot is their thirteenth row)
    private static readonly Dictionary<char, string> kThin = new()
    {
        [':'] = "..|..|..|..|..|##|##|..|..|..|..|##|##",
        ['\u00b7'] = "..|..|..|..|..|..|..|##|##",
        ['/'] = ".....|.....|....#|....#|...#.|...#.|..#..|..#..|..#..|.#...|.#...|#....|#....",
        ['+'] = ".....|.....|.....|.....|.....|..#..|..#..|#####|..#..|..#..",
        ['%'] = "......|......|......|##...#|##..#.|....#.|...#..|...#..|..#...|.#....|.#..##|#...##|......",
        ['"'] = "...|...|#.#|#.#|#.#",
    };
}
