using System;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Input;
using Triforge.ZeldaGame;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The colors of Link's clothes: Link in the green, the blue and the red mail, walking, under each the colors of his tunic,
/// his cap and his sleeves; then the two gloves', the same with every mail. A color opens the color picker, and is seen at
/// once; Delete / Y (or Select) puts the game's own back.
/// </summary>
internal sealed class LinkClothesScreen : UiScreen
{
    private static readonly LinkPart[] kParts = { LinkPart.Tunic, LinkPart.Cap, LinkPart.Sleeves };
    private const int GlovesRow = 3, ButtonsRow = 4;

    private readonly Action<int[]> _changed;
    private readonly bool _gameLook;
    private int _row, _col;
    private bool _deleteHeld = true;
    private readonly Rectangle[,] _cells = new Rectangle[3, LinkColors.kMails];
    private readonly Rectangle[] _gloves = new Rectangle[2], _buttons = new Rectangle[2];

    /// <param name="changed">Run with the colors chosen, at each change.</param>
    public LinkClothesScreen(Action<int[]> changed)
    {
        _changed = changed ?? throw new ArgumentNullException(nameof(changed));
        _col = LinkHeads.Mail;
        _gameLook = LinkColors.IsGameLook(_col);
        LinkHeads.ForgetBodies();
    }

    internal override bool TouchSized => true;

    private static int Columns(int row) => row < GlovesRow ? LinkColors.kMails : 2;

    private static (LinkPart Part, int Mail) At(int row, int col) => row < GlovesRow ? (kParts[row], col) : (LinkPart.PowerGlove + col, LinkHeads.Mail);

    private static EngineText NameOf(LinkPart part) => part switch
    {
        LinkPart.Tunic => EngineTexts.ClothesTunic,
        LinkPart.Cap => EngineTexts.ClothesCap,
        LinkPart.Sleeves => EngineTexts.ClothesSleeves,
        LinkPart.PowerGlove => EngineTexts.ClothesPowerGlove,
        _ => EngineTexts.ClothesTitansMitt,
    };

    private static EngineText NameOf(int mail) => mail == 0 ? EngineTexts.ClothesGreenMail : mail == 1 ? EngineTexts.ClothesBlueMail : EngineTexts.ClothesRedMail;

    public override void Update(UiInput input)
    {
        if (input.Back)
        {
            Close();
            return;
        }
        bool delete = input.Keyboard.IsKeyDown(Keys.Delete), deleted = delete && !_deleteHeld;
        _deleteHeld = delete;
        int was = Columns(_row);
        if (input.Up) _row = (_row + ButtonsRow) % (ButtonsRow + 1);
        if (input.Down) _row = (_row + 1) % (ButtonsRow + 1);
        int n = Columns(_row);
        if (n != was) _col = Math.Min(_col, n - 1);
        if (input.Left) _col = (_col + n - 1) % n;
        if (input.Right) _col = (_col + 1) % n;

        bool pointed = false;
        void Point(Rectangle r, int row, int col)
        {
            if (r.Contains(input.Mouse))
                (_row, _col, pointed) = (row, col, true);
        }
        if (input.MouseMoved || input.Click)
        {
            for (int row = 0; row < 3; row++)
                for (int col = 0; col < LinkColors.kMails; col++)
                    Point(_cells[row, col], row, col);
            for (int i = 0; i < 2; i++)
            {
                Point(_gloves[i], GlovesRow, i);
                Point(_buttons[i], ButtonsRow, i);
            }
        }
        if (_row < ButtonsRow && _gameLook && (input.PageUp || input.Select || deleted))
            Set(_row, _col, -1);
        if (!input.Confirm && !(input.Click && pointed))
            return;
        if (_row == ButtonsRow && _col == 1)
            Close();
        else if (!_gameLook)
            return;
        else if (_row == ButtonsRow)
            _changed(LinkColors.NoClothes());
        else
            Pick(_row, _col);
    }

    private void Set(int row, int col, int color)
    {
        var (part, mail) = At(row, col);
        var clothes = (int[])LinkColors.ClothesChosen.Clone();
        clothes[LinkColors.IndexOf(part, mail)] = color;
        _changed(clothes);
    }

    private void Pick(int row, int col)
    {
        var (part, mail) = At(row, col);
        int gloves = part >= LinkPart.PowerGlove ? 1 + (part - LinkPart.PowerGlove) : Ram.link_item_gloves;
        string title = gloves > 0 && part >= LinkPart.PowerGlove ? NameOf(part).Text : $"{NameOf(mail).Text}: {NameOf(part).Text}";
        var ready = new int[GameColors.Length];
        Array.Copy(GameColors, ready, ready.Length);
        UiScreens.Open(new ColorPickerScreen(title, EngineTexts.HairHelp, LinkColors.Chosen(part, mail), LinkColors.Original(part, mail), ready,
            c => Set(row, col, c),
            (p, box, c) =>
            {
                var clothes = (int[])LinkColors.ClothesChosen.Clone();
                clothes[LinkColors.IndexOf(part, mail)] = c;
                DrawBodies(p, box, mail, gloves, clothes, 2, 6, 0);
            }));
    }

    // Ready colors (BGR555): green, blue, red, violet, gold, orange, pink, teal, brown, white, grey, black.
    private static readonly int[] GameColors =
    {
        Bgr(8, 24, 8), Bgr(8, 14, 29), Bgr(27, 5, 5), Bgr(18, 8, 26), Bgr(30, 25, 8), Bgr(30, 15, 3), Bgr(30, 14, 22), Bgr(5, 23, 23),
        Bgr(17, 11, 5), Bgr(30, 30, 30), Bgr(17, 17, 18), Bgr(7, 7, 8),
    };

    private static int Bgr(int r, int g, int b) => r | g << 5 | b << 10;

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

    public override void Draw(UiPainter p)
    {
        float S = p.S, pad = 28 * S;
        float w = Math.Min(p.Width - 40 * S, 860 * S), h = Math.Min(p.Height - 24 * S, 660 * S);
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

        float x = box.X + pad, y = box.Y + 18 * S, inner = w - 2 * pad, gap = 12 * S;
        p.Text(EngineTexts.ClothesTitle, x, y, UiTheme.Gold, UiTextSize.Large);
        y += p.LineHeight(UiTextSize.Large) + 8 * S;

        // from the foot up: the keys, the buttons, the gloves, the three rows; Link takes what is left
        float cell = 42 * S, step = cell + 8 * S;
        float hints = box.Bottom - 14 * S - p.LineHeight(UiTextSize.Small);
        float buttons = hints - 12 * S - cell, gloves = buttons - 14 * S - cell, rows = gloves - 14 * S - 3 * step + 8 * S;
        float names = 0;
        foreach (var part in kParts)
            names = Math.Max(names, p.Measure(NameOf(part), UiTextSize.Normal).X);
        names = Math.Min(names + 16 * S, inner * 0.3f);
        float cw = (inner - names - 2 * gap) / 3;

        var clothes = LinkColors.ClothesChosen;
        for (int m = 0; m < LinkColors.kMails; m++)
        {
            float cx = x + names + m * (cw + gap);
            p.TextCentered(p.Ellipsis(NameOf(m), cw, UiTextSize.Normal), cx + cw / 2, y, m == _col && _row < GlovesRow ? UiTheme.Gold : UiTheme.Text);
            float top = y + p.LineHeight(UiTextSize.Normal) + 6 * S;
            var stage = new Rectangle((int)cx, (int)top, (int)cw, (int)(rows - 12 * S - top));
            p.Fill(stage, new Color(96, 144, 96));   // (a meadow's green: the colors as they look in the game)
            p.Frame(stage, UiTheme.PanelLine, 1);
            DrawBodies(p, stage, m, Ram.link_item_gloves, clothes, 2, 6);
        }
        for (int r = 0; r < 3; r++)
        {
            float ry = rows + r * step;
            p.Text(p.Ellipsis(NameOf(kParts[r]), names, UiTextSize.Normal), x, ry + (cell - p.LineHeight(UiTextSize.Normal)) / 2, _row == r ? UiTheme.Gold : UiTheme.Text);
            for (int m = 0; m < LinkColors.kMails; m++)
                Cell(p, _cells[r, m] = new Rectangle((int)(x + names + m * (cw + gap)), (int)ry, (int)cw, (int)cell), kParts[r], m, _row == r && _col == m, "");
        }
        float gw = (inner - gap) / 2;
        for (int i = 0; i < 2; i++)
        {
            var part = LinkPart.PowerGlove + i;
            Cell(p, _gloves[i] = new Rectangle((int)(x + i * (gw + gap)), (int)gloves, (int)gw, (int)cell), part, LinkHeads.Mail, _row == GlovesRow && _col == i, NameOf(part));
            _buttons[i] = new Rectangle((int)(x + i * (gw + gap)), (int)buttons, (int)gw, (int)cell);
            ValueCell.Button(p, _buttons[i], i == 0 ? EngineTexts.ClothesAllOriginal : EngineTexts.ClothesDone, _row == ButtonsRow && _col == i, i == 1 || _gameLook);
        }
        if (!_gameLook)
            p.Text(p.Ellipsis(EngineTexts.ClothesOtherLook, inner, UiTextSize.Small), x, hints, UiTheme.Warn, UiTextSize.Small);
        else
            p.Hints(x, hints, (EngineTexts.KeysArrows, EngineTexts.HintChoose), (EngineTexts.KeysConfirm, EngineTexts.HintSelect),
                (EngineTexts.KeysClear, EngineTexts.ColorOriginal), (EngineTexts.KeysBack, EngineTexts.HintBack));
    }

    // A color: its swatch, its number, or that it is the game's own.
    private static void Cell(UiPainter p, Rectangle r, LinkPart part, int mail, bool on, string name)
    {
        float S = p.S;
        int chosen = LinkColors.Chosen(part, mail), c = chosen >= 0 ? chosen : LinkColors.Original(part, mail);
        if (on) p.Chosen(r);
        else p.Fill(r, UiTheme.Value);
        int inset = (int)(8 * S);
        var swatch = new Rectangle(r.X + inset, r.Y + inset, (int)(44 * S), r.Height - 2 * inset);
        p.Fill(swatch, new Color(LinkHeads.Rgba(c)));
        p.Frame(swatch, UiTheme.PanelLine, 1);
        float tx = swatch.Right + 12 * S, room = r.Right - 10 * S - tx, ty = r.Center.Y - p.LineHeight(UiTextSize.Normal) / 2;
        var ink = on ? UiTheme.ChosenInk : UiTheme.Text;
        string said = chosen >= 0 ? LinkColors.Hex(c) : EngineTexts.ColorOriginal.Text;
        if (name.Length == 0)
        {
            p.Text(p.Ellipsis(said, room, UiTextSize.Normal), tx, ty, chosen >= 0 || on ? ink : UiTheme.Dim);
            return;
        }
        float sw = p.Measure(said, UiTextSize.Normal).X;
        p.Text(p.Ellipsis(name, room - sw - 12 * S, UiTextSize.Normal), tx, ty, ink);
        p.TextRight(said, r.Right - 12 * S, ty, chosen >= 0 || on ? ink : UiTheme.Dim);
    }
}
