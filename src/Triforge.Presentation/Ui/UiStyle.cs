using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Engine.Settings;

namespace Triforge.Presentation.Ui;

/// <summary>The metals of the panels' frames.</summary>
internal enum UiMetal { Gold, Green, Red, Blue, Copper }

/// <summary>
/// The menus' look the player chose (docs/dev/new-look.md): the new one, metal frames, name plates and the night sky, or
/// Classic, the flat browns the menus had before. All its pictures are drawn here, none is a file: a few small textures, made
/// once for the size the window has.
/// </summary>
internal static class UiStyle
{
    private static DisplaySettings Set => SettingsStore.General.Display;

    /// <summary>The style in effect.</summary>
    public static MenuStyle Style { get; private set; } = MenuStyle.Classic;
    public static bool Classic => Style == MenuStyle.Classic;
    private static MenuLetters s_letters = MenuLetters.Plain;
    private static PixelLetters s_titles, s_texts;
    private static bool s_waits, s_living;

    /// <summary>Takes the style and the letters of the options (as the program starts, and when one of them changes).</summary>
    public static void Apply()
    {
        if (!UiTheme.Ready)
            return;
        var style = Set.MenuStyleNow;
        bool classic = style == MenuStyle.Classic, living = !classic && Set.MenuEffectsNow;
        var letters = classic ? MenuLetters.Plain : Set.MenuLetters;
        if (style != Style || s_living != living)
        {
            UiTheme.Colors(Style = style);
            if (s_living = living)
                UiTheme.Row *= style == MenuStyle.Forest ? .55f : .7f;   // (what lives behind the lines shows through them)
        }
        if (letters == s_letters && !s_waits)
            return;
        s_letters = letters;
        s_titles = s_texts = null;
        s_waits = false;
        if (letters == MenuLetters.Triforge)
            s_titles = PixelLetters.Own(UiTheme.TitleFont);
        else if (letters == MenuLetters.Game)
        {
            // (its own pictures: only once its data is there, and Triforge's letters until then)
            s_waits = ZeldaGame.ZeldaRtl.Env?.dialogueFontData == null;
            s_titles = s_waits ? PixelLetters.Own(UiTheme.TitleFont) : PixelLetters.OfGameTitles(UiTheme.TitleFont);
            s_texts = s_waits ? null : PixelLetters.OfGameTexts(UiTheme.TextFont);
        }
        UiPainter.ForgetLines();
    }

    /// <summary>The letters for that size of text; null: the plain ones.</summary>
    public static PixelLetters Letters(UiTextSize size)
    {
        if (s_waits && ZeldaGame.ZeldaRtl.Env?.dialogueFontData != null)
            Apply();
        return size >= UiTextSize.Large ? s_titles : s_texts;
    }

    // ---- The pictures ----

    private static readonly Dictionary<(string Name, int Pixel), Texture2D> s_made = new();

    private static Texture2D Made(string name, int px, Func<(int W, int H, Color[] Dots)> draw)
    {
        if (s_made.TryGetValue((name, px), out var t))
            return t;
        if (s_made.Count > 24)
            s_made.Clear();   // (the window's size changed; not disposed of here: this frame may still draw them)
        var (w, h, dots) = draw();
        var big = new Color[w * px * h * px];
        for (int y = 0; y < h * px; y++)
            for (int x = 0; x < w * px; x++)
                big[y * w * px + x] = dots[y / px * w + x / px];
        t = new Texture2D(UiTheme.Pixel.GraphicsDevice, w * px, h * px);
        t.SetData(big);
        return s_made[(name, px)] = t;
    }

    // One of the small pictures the launcher has too (tools/launcher_look.py draws them; in this program as resources).
    private static Texture2D Own(string name, int px) => Made(name, px, () =>
    {
        using var file = typeof(UiStyle).Assembly.GetManifestResourceStream("look/" + name + ".png");
        using var t = Texture2D.FromStream(UiTheme.Pixel.GraphicsDevice, file);
        var dots = new Color[t.Width * t.Height];
        t.GetData(dots);
        for (int i = 0; i < dots.Length; i++)
            dots[i] = Color.FromNonPremultiplied(dots[i].R, dots[i].G, dots[i].B, dots[i].A);
        return (t.Width, t.Height, dots);
    });

    private static string Name => Style switch { MenuStyle.DarkWorld => "dark", MenuStyle.Forest => "forest", _ => "night" };

    /// <summary>A frame's width, in its own pixels (its last two only a shade).</summary>
    public const int FrameEdge = 6, FrameLine = 4;

    /// <summary>A panel's frame: a dark line, two rows of worked metal, a pale line, a shade inside, the style's sign at each corner.</summary>
    public static Texture2D Frame(UiMetal metal, int px) => Own(metal switch
    {
        UiMetal.Gold => Name + "-main", UiMetal.Green => "fr-green", UiMetal.Red => "fr-red", UiMetal.Blue when Style == MenuStyle.NightSky => "fr-blue", _ => Name + "-side",
    }, px);

    /// <summary>A name plate's thin line of metal.</summary>
    public static Texture2D PlateFrame(int px) => Own(Name + "-plate", px);

    /// <summary>The panels' dark inside, or the page's: the night sky, the Dark World's clouds, the forest. Each goes on into itself.</summary>
    public static Texture2D Clouds(bool page, int px) => Own(Name + (page ? "-page" : "-card"), px);

    /// <summary>What drifts over it, see-through (stars and fireflies only on the page); null: the backgrounds stand still.</summary>
    public static Texture2D Drift(bool page, int px) => Set.MovingMenusNow ? Own(Name + (page ? "-flow" : "-drift"), px) : null;

    /// <summary>The forest's roof ("canopy"), or whole leaves that hang in from an edge ("leaves"): for <see cref="UiEffects"/>.</summary>
    public static Texture2D Leaves(string which) => Own("forest-" + which, 1);

    /// <summary>What lives in it is drawn too (<see cref="UiEffects"/>).</summary>
    public static bool Effects => Set.MenuEffectsNow;

    /// <summary>Triforge's three triangles, all their sides equal: one is 15 x 13 of its pixels (the small sign's 7 x 6).</summary>
    public static Texture2D Triangles(bool small, int px) => Own(small ? "px-tri-s" : "px-tri", px);

    private static Color Mix(Color a, Color b, float t) => Color.Lerp(a, b, t);

    /// <summary>The chosen line's inside, from the style's metal at its left to its dark at its right.</summary>
    public static Texture2D Glowing => Made(Name + " chosen", 1, () =>
    {
        var to = new Color[64];
        for (int x = 0; x < 64; x++)
            to[x] = Mix(UiTheme.ChosenFrom, UiTheme.ChosenTo, x / 63f);
        return (64, 1, to);
    });

    /// <summary>The light around the chosen line: its middle whole, fading out over half its side.</summary>
    public static Texture2D Halo => Made("halo", 1, () =>
    {
        const int n = 32;
        var to = new Color[n * n];
        for (int y = 0; y < n; y++)
            for (int x = 0; x < n; x++)
            {
                float d = Math.Clamp(1 - new Vector2(x + .5f - n / 2f, y + .5f - n / 2f).Length() / (n / 2f), 0, 1);
                to[y * n + x] = Color.White * (d * d);
            }
        return (n, n, to);
    });

    // ---- What is chosen comes forward ----

    private static readonly Dictionary<Rectangle, (double From, double Last)> s_risen = new();

    /// <summary>How far that line has come forward, 0 to 1: it does as it is chosen, in a tenth of a second.</summary>
    public static float Risen(Rectangle r, double time)
    {
        if (!s_risen.TryGetValue(r, out var at) || time - at.Last > .1 || time < at.Last)
        {
            if (s_risen.Count > 64) s_risen.Clear();
            at.From = time;
        }
        s_risen[r] = (at.From, time);
        float t = Math.Clamp((float)(time - at.From) / .1f, 0, 1);
        return 1 - (1 - t) * (1 - t);
    }
}
