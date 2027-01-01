using System;
using System.IO;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Content;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>
/// The engine's HD look, the Triforge look (docs/dev/ui-style.md): its colors, letters (Content/Fonts) and logo (Branding).
/// The colors are those of the style the player chose (<see cref="UiStyle"/>), set again when it changes: read them as a
/// screen draws, never set them. Loaded once the graphics device exists; every HD screen
/// (the mods' loading, the options, the pause menu, the mods' pages and HD screens) draws with it.
/// </summary>
public static class UiTheme
{
    /// <summary>The background's top color (the gradient's).</summary>
    public static Color Top = new(0x21, 0x19, 0x0F);
    /// <summary>The background's bottom color (the gradient's).</summary>
    public static Color Bottom = new(0x21, 0x19, 0x0F);
    /// <summary>The theme's gold: titles, the selection, what matters.</summary>
    public static Color Gold = new(0xF2, 0xA5, 0x2B);
    /// <summary>A darker gold (shadows, borders).</summary>
    public static Color GoldDark = new(0xB2, 0x8C, 0x57);
    /// <summary>The theme's teal (a second accent).</summary>
    public static Color Teal = new(0xD8, 0xD0, 0xC2);
    /// <summary>The text's color.</summary>
    public static Color Text = new(0xFF, 0xFB, 0xE9);
    /// <summary>Dimmed text (help, what is off).</summary>
    public static Color Dim = new(0xB7, 0xB0, 0x9D);
    /// <summary>Faint text (what cannot be chosen).</summary>
    public static Color Faint = new(0x7A, 0x6E, 0x5C);
    /// <summary>Good, done, on.</summary>
    public static Color Ok = new(0xC9, 0xE3, 0x8A);
    /// <summary>An error, a danger.</summary>
    public static Color Bad = new(0xFF, 0x8A, 0x6A);
    /// <summary>A warning.</summary>
    public static Color Warn = new(0xF6, 0xAC, 0x32);
    /// <summary>A panel's see-through fill.</summary>
    public static Color Panel = new(0x23, 0x1B, 0x11);
    /// <summary>A panel's border.</summary>
    public static Color PanelLine = new(0x3E, 0x31, 0x21);
    /// <summary>A bar's empty part (a gauge, a slider).</summary>
    public static Color BarBack = new(0x1F, 0x19, 0x13);
    /// <summary>A selected line's text.</summary>
    public static Color GoldLight = new(0xFF, 0xFF, 0xFF);
    /// <summary>A switch's track when it is on.</summary>
    public static Color Switch = new(0x57, 0x41, 0x26);
    /// <summary>A switch's track when it is off.</summary>
    public static Color SwitchOff = new(0x1F, 0x19, 0x13);
    /// <summary>The fill of a key cap of the control hints.</summary>
    public static Color KeyCap = new(0x2E, 0x20, 0x0D);
    /// <summary>The frame of a key cap of the control hints.</summary>
    public static Color KeyCapLine = new(0xAB, 0x8B, 0x5F);
    /// <summary>A selected line's see-through gold (premultiplied, as every color drawn).</summary>
    public static Color Selection = new(0x5C, 0x46, 0x29);

    // The Triforge look (docs/dev/ui-style.md): the gold tab bar, the rows "label | value", the chosen one's ring.
    /// <summary>The options' tab bar.</summary>
    public static Color Bar = new(0xB2, 0x8C, 0x57);
    /// <summary>The name of a tab that is not the open one, on the tab bar.</summary>
    public static Color BarText = new(0x30, 0x16, 0x00);
    /// <summary>The open tab's fill on the tab bar.</summary>
    public static Color TabOn = new(0x58, 0x3B, 0x1D);
    /// <summary>A row's fill (the options' lines, the pause menu's, the loading screen's steps).</summary>
    public static Color Row = new(0x3B, 0x2E, 0x1F);
    /// <summary>The box of a row's value, and the empty part of the loading bar.</summary>
    public static Color Value = new(0x1F, 0x19, 0x13);
    /// <summary>The chosen row's fill.</summary>
    public static Color RowSel = new(0x5C, 0x46, 0x29);
    /// <summary>The fill of the case that is on, in a row of cases (the chosen row's is gold).</summary>
    public static Color CaseOn = new(0x57, 0x41, 0x26);
    /// <summary>The text of the case that is on, in a row that is not the chosen one.</summary>
    public static Color CaseOnText = new(0xFF, 0xF6, 0xDB);
    /// <summary>A section's heading in a list, and the small badges' text.</summary>
    public static Color Section = new(0xF6, 0xAC, 0x32);
    /// <summary>The thin line beside a section's heading, and the separators of the help panel.</summary>
    public static Color SectionLine = new(0x3F, 0x36, 0x2D);
    /// <summary>The outer ring around the chosen thing (<see cref="UiPainter.Ringed"/>).</summary>
    public static Color RingColor = new(0xFF, 0xF5, 0xED);
    /// <summary>The dark ring just inside the outer one.</summary>
    public static Color RingGap = new(0x1C, 0x19, 0x1C);
    /// <summary>The small arrows beside a value, in a row that is not the chosen one.</summary>
    public static Color ArrowInk = new(0xA2, 0x9D, 0x85);
    /// <summary>Text on the chosen thing's gold.</summary>
    public static Color ChosenText = new(0x1A, 0x13, 0x13);
    /// <summary>A scroll bar's thumb.</summary>
    public static Color Scroll = new(0xDD, 0xB2, 0x73);
    /// <summary>A scroll bar's track.</summary>
    public static Color ScrollTrack = new(0x14, 0x0D, 0x06);
    /// <summary>The help panel's title.</summary>
    public static Color HelpTitle = new(0xD8, 0xD0, 0xC2);
    /// <summary>The help panel's text.</summary>
    public static Color HelpText = new(0xD2, 0xCA, 0xBE);
    /// <summary>The small bar beside a note in the help panel.</summary>
    public static Color NoteBar = new(0xBD, 0xA3, 0x73);

    /// <summary>The plain letters: every script the game's language writes.</summary>
    internal static SpriteFont TextFont { get; private set; }
    internal static SpriteFont TitleFont { get; private set; }
    /// <summary>The ink of a text on the chosen thing (<see cref="UiPainter.Chosen"/>); <see cref="ChosenText"/> is that of one on plain gold.</summary>
    internal static Color ChosenInk = ChosenText;
    /// <summary>The chosen line's two ends, and the light around it.</summary>
    internal static Color ChosenFrom, ChosenTo, Glow;
    /// <summary>1 x 1 white, a soft round dot (glows, sparkles, icons), the logo (null if missing).</summary>
    internal static Texture2D Pixel { get; private set; }
    internal static Texture2D Dot { get; private set; }
    /// <summary>A crisp white disc and a ring (its border Ring's width of 64), for rounded shapes.</summary>
    internal static Texture2D Circle { get; private set; }
    internal static Texture2D Ring { get; private set; }
    internal const float RingWidth = 4f;
    internal static Texture2D Logo { get; private set; }
    internal static bool Ready => Pixel != null;

    internal static void Load(GraphicsDevice gd, ContentManager content)
    {
        if (Ready)
            return;
        // (Chinese characters: fonts of their own, loaded for that language only; tools/han_fonts.py)
        bool han = Language.Writes('\u4e00', '\u9fff');
        TextFont = content.Load<SpriteFont>(han ? "Fonts/HanText" : "Fonts/LoadingText");
        // (Fraunces has no Cyrillic letters: with them, every title is in the other font, never half in each)
        TitleFont = content.Load<SpriteFont>(han ? "Fonts/HanTitle" : Language.Writes('\u0400', '\u04FF') ? "Fonts/LoadingTitleCyrillic" : "Fonts/LoadingTitle");
        Pixel = new Texture2D(gd, 1, 1);
        Pixel.SetData(new[] { Color.White });
        Dot = MakeDot(gd, 64);
        Circle = MakeCircle(gd, 64, 0);
        Ring = MakeCircle(gd, 64, RingWidth);
        string logo = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Branding", "triforge_logo.png");
        if (File.Exists(logo))
            Logo = Premultiplied(Texture2D.FromFile(gd, logo));
        UiEffects.Load(content);
        UiStyle.Apply();
    }

    /// <summary>The colors of a style.</summary>
    internal static void Colors(MenuStyle style)
    {
        Color C(uint classic, uint night, uint dark, uint forest)
        {
            uint rgb = style switch { MenuStyle.Classic => classic, MenuStyle.DarkWorld => dark, MenuStyle.Forest => forest, _ => night };
            return new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb);
        }
        Top = C(0x21190F, 0x0A0B16, 0x0E0618, 0x08100A);
        Bottom = C(0x21190F, 0x141728, 0x1E0C30, 0x14241A);
        Gold = C(0xF2A52B, 0xF6C343, 0xD9A8FF, 0xE2CC6A);
        GoldDark = C(0xB28C57, 0xC98F2C, 0x8E5FC4, 0x8E7A34);
        Teal = C(0xD8D0C2, 0xCDD0E8, 0xE0D0EE, 0xD0DEC6);
        Text = C(0xFFFBE9, 0xFBF7EA, 0xFBF4FF, 0xF8FAEA);
        Dim = C(0xB7B09D, 0xB9BEDB, 0xC4B2D6, 0xB8C8B0);
        Faint = C(0x7A6E5C, 0x767C9F, 0x8A7599, 0x74866E);
        Ok = C(0xC9E38A, 0x9BEE9B, 0x9BEE9B, 0xA8F090);
        Bad = C(0xFF8A6A, 0xFF9F92, 0xFF9F92, 0xFF9F92);
        Warn = C(0xF6AC32, 0xFFC85A, 0xFFC85A, 0xFFC85A);
        Panel = C(0x231B11, 0x101223, 0x150A22, 0x0E1810);
        PanelLine = C(0x3E3121, 0x3A3F63, 0x553A70, 0x3C5A3E);
        BarBack = C(0x1F1913, 0x07080F, 0x0B0512, 0x060C07);
        Switch = C(0x574126, 0x2B7A37, 0x2B7A37, 0x2B7A37);
        SwitchOff = C(0x1F1913, 0x0A0B16, 0x100818, 0x0A120B);
        KeyCap = C(0x2E200D, 0x1C2040, 0x2A1640, 0x1A2C1C);
        KeyCapLine = C(0xAB8B5F, 0xC98F2C, 0xA478D8, 0xA08C40);
        Selection = C(0x5C4629, 0x4A3218, 0x4A2470, 0x3E4A1C);
        Bar = C(0xB28C57, 0x0B0C19, 0x10071C, 0x0A140C);
        BarText = C(0x301600, 0xCDD0E8, 0xE0D0EE, 0xD0DEC6);
        TabOn = C(0x583B1D, 0x43330F, 0x4A2478, 0x3E4818);
        Row = C(0x3B2E1F, 0x191C31, 0x241436, 0x18281A);
        Value = C(0x1F1913, 0x0A0B16, 0x100818, 0x0A120B);
        RowSel = C(0x5C4629, 0x43331F, 0x4A2A6C, 0x3A4A20);
        CaseOn = C(0x574126, 0x2B7A37, 0x2B7A37, 0x2B7A37);
        CaseOnText = C(0xFFF6DB, 0xFFFFFF, 0xFFFFFF, 0xFFFFFF);
        Section = C(0xF6AC32, 0xFFDF9C, 0xE8CCFF, 0xE6E2A0);
        SectionLine = C(0x3F362D, 0x6E5226, 0x6A4394, 0x5E6428);
        RingColor = C(0xFFF5ED, 0xFFD36A, 0xDDB2FF, 0xDDE07A);
        RingGap = C(0x1C191C, 0x3A2408, 0x24103A, 0x1E2408);
        ArrowInk = C(0xA29D85, 0xFFD36A, 0xDDB2FF, 0xDDE07A);
        Scroll = C(0xDDB273, 0xD9A43A, 0xA87AE0, 0xA89A48);
        ScrollTrack = C(0x140D06, 0x07080F, 0x0B0512, 0x060C07);
        HelpTitle = C(0xD8D0C2, 0xFFDF9C, 0xE8CCFF, 0xE6E2A0);
        HelpText = C(0xD2CABE, 0xE4E6F4, 0xEEE4F6, 0xE4F0E0);
        NoteBar = C(0xBDA373, 0x7F86B8, 0x8A68B4, 0x6E9468);
        ChosenInk = style == MenuStyle.Classic ? ChosenText : GoldLight;
        ChosenFrom = C(0, 0x6B4612, 0x5E2A92, 0x5C6418);
        ChosenTo = C(0, 0x2C2748, 0x2A1640, 0x1C3420);
        Glow = C(0, 0xFFB03A, 0xB45CFF, 0xB4D040);
    }

    // A crisp disc (ring > 0: only its border, that wide), its edge anti-aliased over one pixel (premultiplied).
    private static Texture2D MakeCircle(GraphicsDevice gd, int size, float ring)
    {
        var px = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r));
                float a = Math.Clamp(r - d, 0, 1);
                if (ring > 0)
                    a *= Math.Clamp(d - (r - ring) + 0.5f, 0, 1);
                px[y * size + x] = Color.White * a;
            }
        var t = new Texture2D(gd, size, size);
        t.SetData(px);
        return t;
    }

    // A soft round dot (white, premultiplied alpha).
    private static Texture2D MakeDot(GraphicsDevice gd, int size)
    {
        var px = new Color[size * size];
        float r = size / 2f;
        for (int y = 0; y < size; y++)
            for (int x = 0; x < size; x++)
            {
                float d = MathF.Sqrt((x + 0.5f - r) * (x + 0.5f - r) + (y + 0.5f - r) * (y + 0.5f - r)) / r;
                px[y * size + x] = Color.White * Math.Clamp((1 - d) * 3, 0, 1);
            }
        var t = new Texture2D(gd, size, size);
        t.SetData(px);
        return t;
    }

    // Premultiplied, with its mipmaps (box filtered): drawn small in the menus, it stays smooth.
    private static Texture2D Premultiplied(Texture2D t)
    {
        int w = t.Width, h = t.Height;
        var px = new Color[w * h];
        t.GetData(px);
        var gd = t.GraphicsDevice;
        t.Dispose();
        for (int i = 0; i < px.Length; i++)
            px[i] = Color.FromNonPremultiplied(px[i].R, px[i].G, px[i].B, px[i].A);
        var m = new Texture2D(gd, w, h, true, SurfaceFormat.Color);
        m.SetData(0, null, px, 0, px.Length);
        for (int level = 1; level < m.LevelCount; level++)
        {
            int nw = Math.Max(1, w / 2), nh = Math.Max(1, h / 2);
            var next = new Color[nw * nh];
            for (int y = 0; y < nh; y++)
                for (int x = 0; x < nw; x++)
                {
                    int x0 = Math.Min(2 * x, w - 1), x1 = Math.Min(2 * x + 1, w - 1), y0 = Math.Min(2 * y, h - 1), y1 = Math.Min(2 * y + 1, h - 1);
                    Color a = px[y0 * w + x0], b = px[y0 * w + x1], c = px[y1 * w + x0], d = px[y1 * w + x1];
                    next[y * nw + x] = new Color((a.R + b.R + c.R + d.R + 2) / 4, (a.G + b.G + c.G + d.G + 2) / 4,
                                                 (a.B + b.B + c.B + d.B + 2) / 4, (a.A + b.A + c.A + d.A + 2) / 4);
                }
            m.SetData(level, null, next, 0, next.Length);
            (px, w, h) = (next, nw, nh);
        }
        return m;
    }
}
