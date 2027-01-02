using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// Link's look, three pages (L / R). His clothes: him in the green, the blue and the red mail, under each the colors of his tunic, his
/// cap and his sleeves, then his two gloves'. His swords: him swinging each of the four, its blade's, its light's and its hilt's colors.
/// His shields: him with each of the three, its edge's, its face's and its pattern's, and a picture of the player's own on it
/// (<see cref="ShieldPaintScreen"/>). Under each a button that draws its colors at random, and one for the page whole. A color opens the
/// color picker, and is seen at once; Delete / Y (or Select) puts the game's own back.
/// </summary>
internal sealed class LinkLookScreen : UiScreen
{
    private const int Clothes = 0, Swords = 1, Shields = 2;
    private static readonly LinkPart[] kParts = { LinkPart.Tunic, LinkPart.Cap, LinkPart.Sleeves };
    private const int RandomRow = 3, MoreRow = 4, ButtonsRow = 5;
    private static readonly EngineText[] kTabs = { EngineTexts.LookClothes, EngineTexts.LookSwords, EngineTexts.LookShields };
    private static readonly EngineText[] kHelps = { EngineTexts.LookClothesHelp, EngineTexts.LookSwordsHelp, EngineTexts.LookShieldsHelp };

    private readonly Action<int[]> _clothes, _gear;
    private readonly Action<ushort[][]> _pictures;
    private readonly bool _gameClothes;
    private int _tab, _row, _col;
    private bool _deleteHeld = true;
    private Action _putBack;   // what "All original" or "All random" took away, until something else is changed
    private readonly Rectangle[] _tabs = new Rectangle[3], _random = new Rectangle[4], _more = new Rectangle[3], _buttons = new Rectangle[3];
    private readonly Rectangle[,] _cells = new Rectangle[3, 4];

    /// <param name="clothes">Run with the colors of his clothes, at each change.</param>
    /// <param name="gear">Run with those of his swords and his shields.</param>
    /// <param name="pictures">Run with the pictures on his shields (<see cref="LinkGear.AllPictures"/>).</param>
    public LinkLookScreen(Action<int[]> clothes, Action<int[]> gear, Action<ushort[][]> pictures)
    {
        (_clothes, _gear, _pictures) = (clothes, gear, pictures);
        _col = LinkHeads.Mail;
        _gameClothes = LinkColors.IsGameLook(LinkHeads.Mail);
        LinkHeads.ForgetBodies();
    }

    internal override bool TouchSized => true;

    private int Across => _tab == Swords ? LinkGear.kSwords : 3;
    private int Columns(int row) => row < MoreRow ? Across : row == ButtonsRow || _tab != Swords ? 3 : 0;   // (his gloves and their draw; the shields' pictures)
    private bool OnGloves => _row == MoreRow && _tab == Clothes;
    private int Col => Math.Clamp(_col, 0, Math.Max(0, Columns(_row) - 1));

    private (LinkPart Part, int Mail) ClothAt(int row, int col) => row < MoreRow ? (kParts[row], col) : (LinkPart.PowerGlove + col, LinkHeads.Mail);
    private GearPiece PieceAt(int col) => (GearPiece)(_tab == Swords ? col : LinkGear.kSwords + col);

    // Where a color is in its setting; the one chosen (-1: none), the game's own.
    private int IndexAt(int row, int col) => _tab == Clothes ? LinkColors.IndexOf(ClothAt(row, col).Part, ClothAt(row, col).Mail) : LinkGear.IndexOf(PieceAt(col), (GearPart)row);
    private int ChosenAt(int row, int col) => All[IndexAt(row, col)];
    private int OriginalAt(int row, int col) => _tab == Clothes ? LinkColors.Original(ClothAt(row, col).Part, ClothAt(row, col).Mail) : LinkGear.Original(PieceAt(col), (GearPart)row);
    private int[] All => _tab == Clothes ? LinkColors.ClothesChosen : LinkGear.AllChosen;
    private bool Live(int col) => _tab == Clothes ? _gameClothes : LinkGear.IsGameLook(PieceAt(col));
    private bool AnyLive => Live(0) || Live(1) || Live(2);

    private static EngineText NameOf(LinkPart part) => part switch
    {
        LinkPart.Tunic => EngineTexts.ClothesTunic,
        LinkPart.Cap => EngineTexts.ClothesCap,
        LinkPart.Sleeves => EngineTexts.ClothesSleeves,
        LinkPart.PowerGlove => EngineTexts.ClothesPowerGlove,
        _ => EngineTexts.ClothesTitansMitt,
    };

    private static readonly EngineText[] kMailNames = { EngineTexts.ClothesGreenMail, EngineTexts.ClothesBlueMail, EngineTexts.ClothesRedMail };
    private static readonly EngineText[] kPieceNames =
    {
        EngineTexts.LookFighterSword, EngineTexts.LookMasterSword, EngineTexts.LookTemperedSword, EngineTexts.LookGoldenSword,
        EngineTexts.LookFighterShield, EngineTexts.LookRedShield, EngineTexts.LookMirrorShield,
    };
    private static readonly EngineText[] kSwordParts = { EngineTexts.LookBlade, EngineTexts.LookShine, EngineTexts.LookHilt };
    private static readonly EngineText[] kShieldParts = { EngineTexts.LookEdge, EngineTexts.LookFace, EngineTexts.LookPattern };

    internal static string NameOf(GearPiece piece) => kPieceNames[(int)piece].Text;
    private EngineText ColumnName(int col) => _tab == Clothes ? kMailNames[col] : kPieceNames[(int)PieceAt(col)];
    private EngineText RowName(int row) => _tab == Clothes ? NameOf(kParts[row]) : (_tab == Swords ? kSwordParts : kShieldParts)[row];

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        bool delete = input.Keyboard.IsKeyDown(Keys.Delete), deleted = delete && !_deleteHeld;
        _deleteHeld = delete;
        if (input.PrevTab) Turn(_tab + 2);
        if (input.NextTab) Turn(_tab + 1);
        int ways = (input.Down ? 1 : 0) - (input.Up ? 1 : 0), n;
        if (ways != 0)
            do _row = (_row + ways + ButtonsRow + 1) % (ButtonsRow + 1); while (Columns(_row) == 0);
        n = Columns(_row);
        if (input.Left) _col = (Col + n - 1) % n;
        if (input.Right) _col = (Col + 1) % n;

        bool pointed = false;
        void Point(Rectangle r, int row, int col)
        {
            if (r.Contains(input.Mouse))
                (_row, _col, pointed) = (row, col, true);
        }
        if (input.MouseMoved || input.Click)
        {
            for (int col = 0; col < Across; col++)
            {
                for (int row = 0; row < 3; row++)
                    Point(_cells[row, col], row, col);
                Point(_random[col], RandomRow, col);
            }
            for (int i = 0; i < 3; i++)
            {
                if (i < Columns(MoreRow)) Point(_more[i], MoreRow, i);
                Point(_buttons[i], ButtonsRow, i);
            }
        }
        for (int i = 0; i < 3; i++)
            if (input.Click && _tabs[i].Contains(input.Mouse))
            {
                Turn(i);
                return;
            }
        if (_row < ButtonsRow && Live(Col) && (input.PageUp || input.Select || deleted))
        {
            if (_row == RandomRow) Change(all => Dress(all, Col, -1, -1, -1));
            else if (_row == MoreRow && _tab == Shields) Draws(Col, null);
            else if (OnGloves && Col == 2) Change(all => Gloves(all, -1, -1));
            else Set(_row, Col, -1);
        }
        if (!input.Confirm && !(input.Click && pointed))
            return;
        if (_row == ButtonsRow)
        {
            if (Col == 2) Close();
            else if (Col == 1) AllAtRandom();
            else Originals();
        }
        else if (!Live(Col))
            return;
        else if (_row == RandomRow)
            Change(all => AtRandom(all, Col));
        else if (OnGloves && Col == 2)
            Change(GlovesAtRandom);
        else if (_row == MoreRow && _tab == Shields)
            UiScreens.Open(new ShieldPaintScreen(PieceAt(Col), Draws));
        else
            Pick(_row, Col);
    }

    private void Turn(int tab)
    {
        (_tab, _putBack) = (tab % 3, null);
        if (Columns(_row) == 0)
            _row = RandomRow;
    }

    private void Changed(int[] colors) => (_tab == Clothes ? _clothes : _gear)(colors);

    private void Draws(ushort[][] pictures)
    {
        _putBack = null;
        _pictures(pictures);
    }

    private void Draws(int shield, ushort[] picture)
    {
        var all = (ushort[][])LinkGear.AllPictures.Clone();
        all[shield] = picture;
        Draws(all);
    }

    // This page's colors (and its pictures) as the game has them; the same button puts them back after.
    private void Originals()
    {
        if (!AnyLive)
            return;
        if (_putBack is { } back)
        {
            _putBack = null;
            back();
            return;
        }
        var (was, now, pictures) = (All, (int[])All.Clone(), LinkGear.AllPictures);
        if (_tab == Clothes) now = LinkColors.NoClothes();
        else Array.Fill(now, -1, (int)PieceAt(0) * LinkGear.kParts, Across * LinkGear.kParts);
        bool drawn = _tab == Shields && Array.Exists(pictures, p => p != null);
        if (!drawn && was.AsSpan().SequenceEqual(now))
            return;
        Changed(now);
        if (drawn) _pictures(LinkGear.NoPictures());
        _putBack = () =>
        {
            Changed(was);
            if (drawn) _pictures(pictures);
        };
    }

    private void Change(Action<int[]> how)
    {
        _putBack = null;
        var all = (int[])All.Clone();
        how(all);
        Changed(all);
    }

    private void Set(int row, int col, int color) => Change(all => all[IndexAt(row, col)] = color);

    private void Dress(int[] all, int col, params int[] colors)
    {
        for (int i = 0; i < colors.Length; i++)
            all[IndexAt(i, col)] = colors[i];
    }

    private void Gloves(int[] all, int power, int titans) => (all[IndexAt(MoreRow, 0)], all[IndexAt(MoreRow, 1)]) = (power, titans);

    private void GlovesAtRandom(int[] all)
    {
        int One() => Of(Random.Shared.NextSingle(), Between(0.3f, 0.95f), Between(0.5f, 1));
        Gloves(all, One(), One());
    }

    // Every color of the page (the pictures stay); "All original" gives those of before back.
    private void AllAtRandom()
    {
        if (!AnyLive)
            return;
        var was = All;
        Change(all =>
        {
            for (int col = 0; col < Across; col++)
                if (Live(col)) AtRandom(all, col);
            if (_tab == Clothes) GlovesAtRandom(all);
        });
        _putBack = () => Changed(was);
    }

    private static float Between(float a, float b) => a + (b - a) * Random.Shared.NextSingle();

    // Any hue for the first, never the one it has now; the second as the first one time in two, else a hue beside it or facing it; the
    // third of any hue, from pale to strong.
    private static void AtRandomHues(float now, out float first, out float second, out float third)
    {
        var chance = Random.Shared;
        first = (now + 0.1f + 0.8f * chance.NextSingle()) % 1;
        second = chance.Next(4) switch { 0 => first + 0.5f, 1 => first + (chance.Next(2) == 0 ? 0.1f : 0.9f), _ => first } % 1;
        third = chance.NextSingle();
    }

    private void AtRandom(int[] all, int col)
    {
        int chosen = ChosenAt(0, col);
        AtRandomHues(Hue(chosen >= 0 ? chosen : OriginalAt(0, col)), out float a, out float b, out float c);
        float strong = Between(0.45f, 0.95f), light = Between(0.5f, 0.95f);
        if (_tab == Clothes)
            Dress(all, col, Of(a, strong, light), Of(b, strong, b == a ? light : Between(0.5f, 0.95f)), Of(c, Between(0.1f, 0.85f), Between(0.6f, 1)));
        else if (_tab == Swords)   // (the light on the blade is always the palest)
            Dress(all, col, Of(a, strong, Between(0.65f, 1)), Of(b, Between(0.05f, 0.35f), 1), Of(c, Between(0.4f, 0.9f), Between(0.45f, 0.9f)));
        else   // (the pattern is seen on the face: one dark, one light)
            Dress(all, col, Of(b, Between(0.05f, 0.6f), Between(0.8f, 1)), Of(a, strong, Between(0.4f, 0.65f)), Of(c, Between(0.15f, 0.7f), Between(0.85f, 1)));
    }

    private static float Hue(int c)
    {
        float r = c & 31, g = c >> 5 & 31, b = c >> 10 & 31, max = Math.Max(r, Math.Max(g, b)), wide = max - Math.Min(r, Math.Min(g, b));
        if (wide == 0) return 0;
        float sixth = max == r ? (g - b) / wide : max == g ? 2 + (b - r) / wide : 4 + (r - g) / wide;
        return (sixth / 6 + 1) % 1;
    }

    internal static int Of(float hue, float strong, float light)
    {
        int Channel(float from)
        {
            float k = (from + hue * 6) % 6;
            return (int)MathF.Round(31 * light * (1 - strong * Math.Clamp(Math.Min(k, 4 - k), 0, 1)));
        }
        return Bgr(Channel(5), Channel(3), Channel(1));
    }

    private void Pick(int row, int col)
    {
        int gloves = _tab != Clothes || row < MoreRow ? Ram.link_item_gloves : 1 + col;
        string title = _tab == Clothes && row == MoreRow ? NameOf(LinkPart.PowerGlove + col).Text : $"{ColumnName(col).Text}: {RowName(row).Text}";
        UiScreens.Open(new ColorPickerScreen(title, EngineTexts.HairHelp, ChosenAt(row, col), OriginalAt(row, col), (int[])ReadyColors.Clone(),
            c => Set(row, col, c),
            (p, box, c) =>
            {
                var all = (int[])All.Clone();
                all[IndexAt(row, col)] = c;
                if (_tab == Clothes)
                    DrawBodies(p, box, ClothAt(row, col).Mail, gloves, all, 2, 6, 0);
                else
                    DrawArmed(p, box, PieceAt(col), all, LinkGear.Picture(PieceAt(col)));
            }));
    }

    /// <summary>Ready colors (BGR555): green, blue, red, violet, gold, orange, pink, teal, brown, white, grey, black.</summary>
    internal static readonly int[] ReadyColors =
    {
        Bgr(8, 24, 8), Bgr(8, 14, 29), Bgr(27, 5, 5), Bgr(18, 8, 26), Bgr(30, 25, 8), Bgr(30, 15, 3), Bgr(30, 14, 22), Bgr(5, 23, 23),
        Bgr(17, 11, 5), Bgr(30, 30, 30), Bgr(17, 17, 18), Bgr(7, 7, 8),
    };

    private static int Bgr(int r, int g, int b) => r | g << 5 | b << 10;

    /// <summary>A meadow's green, behind Link: the colors as they look in the game.</summary>
    internal static readonly Color Meadow = new(96, 144, 96);

    // Link walking, once for each facing given, as big as the box allows in whole pixels.
    private static void DrawBodies(UiPainter p, Rectangle box, int mail, int gloves, int[] clothes, params int[] facings)
    {
        var size = LinkHeads.BodySize;
        int n = facings.Length, scale = Math.Max(1, Math.Min((box.Width - 8) / (n * size.X), (box.Height - 8) / size.Y));
        int w = n * size.X * scale, x = box.X + (box.Width - w) / 2, y = box.Y + (box.Height - size.Y * scale) / 2;
        for (int i = 0; i < n; i++)
            p.Pixels(size.X, size.Y, LinkHeads.Body(facings[i], p.Time, mail, gloves, clothes, Config.Instance?.LinkHairColor ?? -1),
                new Rectangle(x + i * size.X * scale, y, size.X * scale, size.Y * scale));
    }

    /// <summary>Link with that piece of his gear: the sword swung before him, the shield held before him and seen from beside.</summary>
    internal static void DrawArmed(UiPainter p, Rectangle box, GearPiece piece, int[] gear, ushort[] picture)
    {
        bool sword = (int)piece < LinkGear.kSwords;
        int steps = LinkHeads.StepsOf(LinkHeads.Swinging), at = (int)(p.Time * 14) % 24;   // (a swing, then his sword held out a while)
        var shown = sword
            ? new[] { LinkHeads.Armed(LinkHeads.Swinging, Math.Min(at, steps - 1), 2, piece, null, gear, null) }
            : new[] { Walks(2), Walks(4) };
        (uint[] Pixels, int Width, int Height) Walks(int facing) =>
            LinkHeads.Armed(LinkHeads.Walking, (int)(p.Time * 7.5) % LinkHeads.StepsOf(LinkHeads.Walking), facing, null, piece, gear, picture);
        int wide = 0, high = 0, between = sword ? 0 : 6;
        foreach (var one in shown)
            (wide, high) = (wide + one.Width + (wide > 0 ? between : 0), Math.Max(high, one.Height));
        int scale = Math.Max(1, Math.Min((box.Width - 8) / wide, (box.Height - 8) / high)), x = box.X + (box.Width - wide * scale) / 2;
        foreach (var (pixels, width, height) in shown)
        {
            p.Pixels(width, height, pixels, new Rectangle(x, box.Y + (box.Height + high * scale) / 2 - height * scale, width * scale, height * scale));
            x += (width + between) * scale;
        }
    }

    /// <summary>The box a page of Link's look is in, over the darkened game.</summary>
    internal static Rectangle Box(UiPainter p)
    {
        float S = p.S, w = Math.Min(p.Width - 40 * S, 860 * S), h = Math.Min(p.Height - 24 * S, 660 * S);
        var box = new Rectangle((int)((p.Width - w) / 2), (int)((p.Height - h) / 2), (int)w, (int)h);
        p.Fill(new Rectangle(0, 0, p.Width, p.Height), Color.Black * 0.55f);
        if (UiStyle.Classic)
        {
            p.Fill(box, UiTheme.Panel);
            p.Frame(box, UiTheme.PanelLine, Math.Max(1, (int)(2 * S)));
            p.Fill(new Rectangle(box.X, box.Y, box.Width, (int)(3 * S)), UiTheme.Gold);
        }
        else
            p.Panel(box, UiMetal.Copper);
        return box;
    }

    public override void Draw(UiPainter p)
    {
        var box = Box(p);
        float S = p.S, pad = 28 * S, h = box.Height;
        float x = box.X + pad, y = box.Y + 18 * S, inner = box.Width - 2 * pad, gap = 12 * S;
        float large = p.LineHeight(UiTextSize.Large), small = p.LineHeight(UiTextSize.Small);
        p.Text(EngineTexts.LookTitle, x, y, UiTheme.Gold, UiTextSize.Large);
        float tx = x + p.Measure(EngineTexts.LookTitle, UiTextSize.Large).X + 30 * S;
        tx += p.Glyph("PrevTab", tx, y + (large - small) / 2) + 20 * S;
        for (int i = 0; i < 3; i++)
        {
            var m = p.Measure(kTabs[i], UiTextSize.Large);
            var r = _tabs[i] = new Rectangle((int)(tx - 12 * S), (int)(y - 6 * S), (int)(m.X + 24 * S), (int)(large + 12 * S));
            if (i == _tab)
            {
                p.Fill(r, UiTheme.Selection);
                p.Fill(new Rectangle(r.X, r.Bottom - (int)(3 * S), r.Width, (int)(3 * S)), UiTheme.Gold);
            }
            p.Text(kTabs[i], tx, y, i == _tab ? UiTheme.Gold : UiTheme.Dim, UiTextSize.Large);
            tx += m.X + 32 * S;
        }
        p.Glyph("NextTab", tx - 10 * S, y + (large - small) / 2);
        y += large + 12 * S;

        bool low = h < 560 * S, live = AnyLive;
        string help = live ? kHelps[_tab].Text : _tab == Clothes ? EngineTexts.ClothesOtherLook.Text : EngineTexts.LookOtherGear.Text;
        y += p.Paragraph(help, x, y, inner, live ? UiTheme.Dim : UiTheme.Warn, UiTextSize.Small, low ? 1 : 2) + 8 * S;

        // from the foot up: the keys, the buttons, what is more, the three rows and their draw; Link takes what is left
        float cell = (low ? 36 : 42) * S, step = cell + (low ? 5 : 8) * S, more = Columns(MoreRow) == 0 ? 0 : cell + (low ? 8 : 14) * S;
        float hints = box.Bottom - 14 * S - (p.Touching ? -12 * S : small);   // (under a finger: no keys to tell)
        float buttons = hints - 12 * S - cell, moreAt = buttons - more, rows = moreAt - (low ? 8 : 14) * S - 4 * step + (step - cell);
        float names = 0;
        for (int r = 0; r < 3; r++)
            names = Math.Max(names, p.Measure(RowName(r), UiTextSize.Normal).X);
        if (_tab == Shields) names = Math.Max(names, p.Measure(EngineTexts.LookPicture, UiTextSize.Normal).X);
        names = Math.Min(names + 16 * S, inner * 0.3f);
        int n = Across, col = _row < MoreRow ? Col : -1;
        float cw = (inner - names - (n - 1) * gap) / n;
        for (int c = 0; c < n; c++)
        {
            float cx = x + names + c * (cw + gap);
            float zoom = Math.Clamp(cw / p.Measure(ColumnName(c), UiTextSize.Normal).X, 0.8f, 1);   // (a long name a little smaller)
            p.TextCentered(p.Ellipsis(ColumnName(c), cw / zoom, UiTextSize.Normal), cx + cw / 2, y + (1 - zoom) * p.LineHeight(UiTextSize.Normal) / 2, c == col ? UiTheme.Gold : UiTheme.Text, UiTextSize.Normal, zoom);
            float top = y + p.LineHeight(UiTextSize.Normal) + 6 * S;
            var stage = new Rectangle((int)cx, (int)top, (int)cw, (int)(rows - 12 * S - top));
            p.Fill(stage, Meadow);
            p.Frame(stage, UiTheme.PanelLine, 1);
            if (_tab == Clothes)
                DrawBodies(p, stage, c, Ram.link_item_gloves, All, 2, 6);
            else
                DrawArmed(p, stage, PieceAt(c), All, LinkGear.Picture(PieceAt(c)));
            for (int r = 0; r < 3; r++)
                Cell(p, _cells[r, c] = new Rectangle((int)cx, (int)(rows + r * step), (int)cw, (int)cell), r, c, _row == r && Col == c, "");
            ValueCell.Button(p, _random[c] = new Rectangle((int)cx, (int)(rows + 3 * step), (int)cw, (int)cell), EngineTexts.ClothesRandom, _row == RandomRow && Col == c, Live(c));
            if (_tab == Shields)
                ValueCell.Button(p, _more[c] = new Rectangle((int)cx, (int)moreAt, (int)cw, (int)cell), LinkGear.Picture(PieceAt(c)) == null ? EngineTexts.LookDraw : EngineTexts.LookDrawAgain,
                    _row == MoreRow && Col == c, Live(c));
        }
        for (int r = 0; r < 3; r++)
            p.Text(p.Ellipsis(RowName(r), names, UiTextSize.Normal), x, rows + r * step + (cell - p.LineHeight(UiTextSize.Normal)) / 2, _row == r ? UiTheme.Gold : UiTheme.Text);
        if (_tab == Shields)
            p.Text(p.Ellipsis(EngineTexts.LookPicture, names, UiTextSize.Normal), x, moreAt + (cell - p.LineHeight(UiTextSize.Normal)) / 2, _row == MoreRow ? UiTheme.Gold : UiTheme.Text);
        else if (_tab == Clothes)
        {
            float draw = p.Measure(EngineTexts.ClothesRandom, UiTextSize.Normal).X + 48 * S, glove = (inner - draw - 2 * gap) / 2;
            for (int i = 0; i < 2; i++)
                Cell(p, _more[i] = new Rectangle((int)(x + i * (glove + gap)), (int)moreAt, (int)glove, (int)cell), MoreRow, i, _row == MoreRow && Col == i, NameOf(LinkPart.PowerGlove + i));
            ValueCell.Button(p, _more[2] = new Rectangle((int)(x + inner - draw), (int)moreAt, (int)draw, (int)cell), EngineTexts.ClothesRandom, _row == MoreRow && Col == 2, live);
        }
        float third = (inner - 2 * gap) / 3;
        for (int i = 0; i < 3; i++)
        {
            _buttons[i] = new Rectangle((int)(x + i * (third + gap)), (int)buttons, (int)third, (int)cell);
            ValueCell.Button(p, _buttons[i], i switch { 2 => EngineTexts.ClothesDone, 1 => EngineTexts.LookAllRandom, _ => _putBack != null ? EngineTexts.LookPutBack : EngineTexts.ClothesAllOriginal },
                _row == ButtonsRow && Col == i, i == 2 || live);
        }
        p.Hints(x, hints, (EngineTexts.KeysTab, EngineTexts.HintPage), (EngineTexts.KeysConfirm, EngineTexts.HintSelect),
            (EngineTexts.KeysClear, EngineTexts.ColorOriginal), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    // A color: its swatch, its number, or that it is the game's own.
    private void Cell(UiPainter p, Rectangle r, int row, int col, bool on, string name)
    {
        float S = p.S;
        int chosen = ChosenAt(row, col), c = chosen >= 0 ? chosen : OriginalAt(row, col);
        if (on) p.Chosen(r);
        else p.Fill(r, UiTheme.Value);
        int inset = (int)(8 * S);
        var swatch = new Rectangle(r.X + inset, r.Y + inset, (int)(Math.Min(44 * S, r.Width * 0.24f)), r.Height - 2 * inset);
        p.Fill(swatch, new Color(LinkHeads.Rgba(c)));
        p.Frame(swatch, UiTheme.PanelLine, 1);
        float tx = swatch.Right + 12 * S, room = r.Right - 10 * S - tx, ty = r.Center.Y - p.LineHeight(UiTextSize.Normal) / 2;
        var ink = on ? UiTheme.ChosenInk : UiTheme.Text;
        string said = chosen >= 0 ? LinkColors.Hex(c) : EngineTexts.ColorOriginal.Text;
        if (name.Length == 0)
        {
            float zoom = Math.Clamp(room / p.Measure(said, UiTextSize.Normal).X, 0.75f, 1);   // (four to a line: a little smaller)
            p.Text(p.Ellipsis(said, room / zoom, UiTextSize.Normal), tx, ty + (1 - zoom) * p.LineHeight(UiTextSize.Normal) / 2, chosen >= 0 || on ? ink : UiTheme.Dim, UiTextSize.Normal, zoom);
            return;
        }
        float sw = p.Measure(said, UiTextSize.Normal).X;
        p.Text(p.Ellipsis(name, room - sw - 12 * S, UiTextSize.Normal), tx, ty, ink);
        p.TextRight(said, r.Right - 12 * S, ty, chosen >= 0 || on ? ink : UiTheme.Dim);
    }
}
