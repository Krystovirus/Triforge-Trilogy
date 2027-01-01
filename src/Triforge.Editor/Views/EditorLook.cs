using System.Runtime.CompilerServices;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Presenters;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Styling;
using Avalonia.Themes.Fluent;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Triforge.Editor.Views;

/// <summary>
/// The editor's look: the launcher's three styles (night, dark, forest; docs/dev/new-look.md) or "classic", the look before them.
/// The launcher says which when it opens the editor (--look, --moving, --letters); View > Look chooses another here. One change of
/// <see cref="Now"/> redraws every window open: the brushes of <see cref="Ui"/> and of Theme.axaml keep being the same ones and
/// change their colour, ThemeNew.axaml is put over Theme.axaml or taken away, and nothing of Classic is touched otherwise.
/// </summary>
internal static class EditorLook
{
    public static readonly (string Id, string Name)[] All = { ("night", "Night sky"), ("dark", "Dark World"), ("forest", "Forest"), ("classic", "Classic") };

    /// <summary>The look shown now, one of <see cref="All"/>'s.</summary>
    public static string Now { get; private set; } = "classic";
    public static bool Classic => Now == "classic";
    /// <summary>The clouds and leaves in the frames move (never in Classic).</summary>
    public static bool Moves { get; private set; }
    /// <summary>The headings in plain letters (the launcher's Letters: Plain).</summary>
    public static bool PlainLetters { get; private set; }
    /// <summary>The look or its moving has changed: what draws itself draws again.</summary>
    public static event Action Changed;

    /// <summary>What the launcher said, for "The launcher's look".</summary>
    public static string Launcher { get; private set; } = "classic";
    public static bool LauncherMoves { get; private set; } = true;

    // ---------------------------------------------------------------- the colours: Classic's are the brushes' own, then night, dark, forest

    private static readonly (IBrush Brush, string Night, string Dark, string Forest)[] kCode =
    {
        (Ui.Page, "#07080f", "#0b0512", "#060c07"),
        (Ui.Bg, "#0b0c18", "#0e0618", "#08100a"),
        (Ui.Head, "#12142a", "#1a0d2a", "#101c12"),
        (Ui.Island, "#141730", "#1e0f32", "#142216"),
        (Ui.Island2, "#1c2040", "#2a1644", "#1c301e"),
        (Ui.Sel, "#2c3052", "#3e245c", "#2c4028"),
        (Ui.Line, "#3a3f63", "#553a70", "#3c5a3e"),
        (Ui.MapBack, "#07080f", "#0b0512", "#060c07"),
        (Ui.Gold, "#f6c343", "#d9a8ff", "#e2cc6a"),
        (Ui.GoldInk, "#fff0b8", "#f2deff", "#f6f2c0"),
        (Ui.Cream, "#fbf7ea", "#fbf4ff", "#f8faea"),
        (Ui.Muted, "#b9bedb", "#c4b2d6", "#b8c8b0"),
        (Ui.Ok, "#9bee9b", "#9bee9b", "#a8f090"),
        (Ui.Bad, "#ff9f92", "#ff9f92", "#ff9f92"),
        (Ui.Deep, "#0a0b16", "#100818", "#0a120b"),
        (Ui.Soft, "#cdd0e8", "#e0d0ee", "#d0dec6"),
    };

    // Theme.axaml's brushes by what they are in code; the ones with no such brush after
    private static readonly Dictionary<IBrush, string[]> kLikeCode = new()
    {
        [Ui.Bg] = new[] { "Bg" },
        [Ui.Island] = new[] { "S1" },
        [Ui.Island2] = new[] { "S2", "S3", "TabOn", "Soft" },
        [Ui.Sel] = new[] { "S3Hover", "TreeViewItemBackgroundPointerOver", "ListBoxItemBackgroundPointerOver" },
        [Ui.Deep] = new[] { "Deep" },
        [Ui.Line] = new[] { "Frame" },
        [Ui.Head] = new[] { "Bar" },
        [Ui.Soft] = new[] { "Teal", "BarTxt" },
        [Ui.Gold] = new[] { "Gold", "TextControlBorderBrushFocused", "ComboBoxBorderBrushPressed" },
        [Ui.Cream] = new[] { "Txt", "Ring", "TreeViewItemForeground" },
        [Ui.Muted] = new[] { "Mut" },
        [Ui.GoldInk] = new[] { "GoldTxt", "TreeViewItemForegroundSelected", "TreeViewItemForegroundSelectedPointerOver", "TreeViewItemForegroundSelectedPressed",
            "ListBoxItemForegroundSelected", "ListBoxItemForegroundSelectedPointerOver" },
    };
    private static readonly (string[] Keys, string Night, string Dark, string Forest)[] kTheme =
    {
        (new[] { "Edge", "TextControlBorderBrush", "ComboBoxBorderBrush" }, "#5a5f86", "#7c5ca0", "#648060"),
        (new[] { "EdgeHover", "TextControlBorderBrushPointerOver", "ComboBoxBorderBrushPointerOver" }, "#8c92c4", "#a884d0", "#8cae84"),
        (new[] { "TextControlBorderBrushDisabled", "ComboBoxBorderBrushDisabled" }, "#3a3f63", "#553a70", "#3c5a3e"),
        (new[] { "Gold2" }, "#ffe08a", "#ebcfff", "#eef0a0"),
        (new[] { "Section" }, "#ffdf9c", "#e8ccff", "#e6e2a0"),
        (new[] { "TreeViewItemBackgroundSelected", "ListBoxItemBackgroundSelected", "TreeViewItemBackgroundSelectedPressed", "ListBoxItemBackgroundSelectedPressed" }, "#5b3c10", "#5e2a92", "#565e18"),
        (new[] { "TreeViewItemBackgroundSelectedPointerOver", "ListBoxItemBackgroundSelectedPointerOver" }, "#744d16", "#7236ae", "#6c761f"),
    };
    // the chosen thing: from its left to its right
    private static readonly Dictionary<string, (string From, string To)> kChosen = new()
    {
        ["classic"] = ("#f2c17d", "#f2c17d"), ["night"] = ("#6b4612", "#2c2748"), ["dark"] = ("#5e2a92", "#2a1640"), ["forest"] = ("#5c6418", "#1c3420"),
    };
    // Fluent's own greys (Program.cs has Classic's): the brush of the code each is like
    private static readonly (string Property, IBrush Like)[] kFluent =
    {
        ("Accent", Ui.Gold), ("RegionColor", Ui.Deep), ("AltHigh", Ui.Deep), ("AltMedium", Ui.Island), ("AltMediumLow", Ui.Island), ("AltLow", Ui.Island), ("AltMediumHigh", Ui.Island2),
        ("BaseHigh", Ui.Cream), ("BaseMediumHigh", Ui.Soft), ("BaseMedium", Ui.Muted), ("BaseMediumLow", Ui.Muted), ("BaseLow", Ui.Island2), ("ChromeAltLow", Ui.Cream), ("ChromeBlackLow", Ui.Island),
        ("ChromeDisabledHigh", Ui.Island2), ("ChromeDisabledLow", Ui.Muted), ("ChromeGray", Ui.Muted), ("ChromeHigh", Ui.Sel), ("ChromeLow", Ui.Island), ("ChromeMedium", Ui.Island2),
        ("ChromeMediumLow", Ui.Island), ("ChromeWhite", Ui.Cream), ("ListLow", Ui.Island2),
    };

    private static readonly Dictionary<object, Color> s_classic = new();
    private static FluentTheme s_fluent;
    private static Theme s_theme;
    private static ThemeNew s_new;

    private static string Of(string night, string dark, string forest) => Now switch { "dark" => dark, "forest" => forest, _ => night };

    /// <summary>What the launcher said, or nothing (a start by hand): Classic, its own first look.</summary>
    public static void FromLauncher(string look, string moving, string letters)
    {
        if (All.Any(a => a.Id == look)) Launcher = look;
        LauncherMoves = moving != "0";
        PlainLetters = letters == "plain";
    }

    public static void Install(FluentTheme fluent, Theme theme)
    {
        (s_fluent, s_theme) = (fluent, theme);
        Border.CornerRadiusProperty.Changed.AddClassHandler<Border>((b, _) => Square(b));
        Border.CornerRadiusProperty.Changed.AddClassHandler<ContentPresenter>((c, _) => Square(c));
        Border.BackgroundProperty.Changed.AddClassHandler<Border>((b, _) => Ring(b));
        Control.LoadedEvent.AddClassHandler<TextBlock>((t, _) => Letters(t));
        s_drift.Tick += (_, _) => { if (FrameBox.AnySeen) { Drift++; FrameBox.MoveAll(); } };
    }

    /// <summary>The look and whether it moves, for every window at once.</summary>
    public static void Choose(string look, bool moves)
    {
        if (All.All(a => a.Id != look)) look = "night";
        moves &= look != "classic";
        if (look == Now && moves == Moves) return;
        bool other = look != Now;
        (Now, Moves) = (look, moves);
        if (other && s_theme != null) Paint();
        s_drift.IsEnabled = Moves;
        Changed?.Invoke();
    }

    private static void Paint()
    {
        void Set(IBrush brush, string fresh)
        {
            if (brush is not SolidColorBrush b) return;
            s_classic.TryAdd(b, b.Color);
            b.Color = Classic ? s_classic[b] : Color.Parse(fresh);
        }
        foreach (var (brush, n, d, f) in kCode)
        {
            Set(brush, Of(n, d, f));
            if (kLikeCode.TryGetValue(brush, out var keys))
                foreach (string k in keys) Set(s_theme.Resources[k] as IBrush, Of(n, d, f));
        }
        foreach (var (keys, n, d, f) in kTheme)
            foreach (string k in keys) Set(s_theme.Resources[k] as IBrush, Of(n, d, f));
        var (from, to) = kChosen[Now];
        (Ui.Chosen.GradientStops[0].Color, Ui.Chosen.GradientStops[1].Color) = (Color.Parse(from), Color.Parse(to));

        var grey = s_fluent.Palettes[ThemeVariant.Dark];
        foreach (var (name, like) in kFluent)
        {
            var p = typeof(ColorPaletteResources).GetProperty(name)!;
            s_classic.TryAdd(name, (Color)p.GetValue(grey)!);
            p.SetValue(grey, Classic ? s_classic[name] : ((SolidColorBrush)like).Color);
        }

        var app = Application.Current!;
        string gold = ((SolidColorBrush)Ui.Gold).Color.ToString(), line = Of("#5a5f86", "#7c5ca0", "#648060");
        app.Resources["LookChosen"] = Ui.Chosen;
        app.Resources["LookEdge"] = BoxShadows.Parse($"inset 0 0 0 1 {line}, inset 0 2 0 0 #18ffffff, inset 0 -3 0 0 #50000000");
        app.Resources["LookEdgeHot"] = BoxShadows.Parse($"inset 0 0 0 1 {gold}, inset 0 2 0 0 #28ffffff, inset 0 -3 0 0 #50000000");
        app.Resources["LookRing"] = BoxShadows.Parse($"inset 0 0 0 2 {gold}");
        app.Resources["LookTitles"] = new FontFamily("avares://TriforgeEditor/Assets/Fonts#" + (PlainLetters ? "Nunito" : "Triforge Pixel") + ", avares://TriforgeEditor/Assets/Fonts#Nunito");
        // (the menu bar's own drop-downs: the editor's brushes themselves, so an open menu changes with the look under the mouse)
        foreach (var (key, brush) in new (string, object)[] { ("MenuFlyoutPresenterBackground", s_theme.Resources["S1"]), ("MenuFlyoutPresenterBorderBrush", Ui.Gold), ("MenuFlyoutItemBackgroundPointerOver", s_theme.Resources["S3Hover"]), ("MenuFlyoutPresenterBorderThemeThickness", new Thickness(2)) })
            if (Classic) app.Resources.Remove(key); else app.Resources[key] = brush;
        s_new ??= new ThemeNew();
        if (Classic) app.Styles.Remove(s_new);
        else if (!app.Styles.Contains(s_new)) app.Styles.Add(s_new);

        foreach (var (o, k) in s_round) Square(o, k);
        foreach (var (b, _) in s_lit) Ring((Border)b);
        foreach (var (t, k) in s_titles) Letters(t, k);
    }

    // ---------------------------------------------------------------- square corners: over whatever a control was given, put back in Classic

    private sealed class Over { public IDisposable On, Too; }
    private static readonly ConditionalWeakTable<AvaloniaObject, Over> s_round = new();
    private static readonly ConditionalWeakTable<TextBlock, Over> s_titles = new();

    private static void Square(AvaloniaObject o)
    {
        if (s_round.TryGetValue(o, out _) || o.GetValue(Border.CornerRadiusProperty) == default) return;
        var k = new Over();
        s_round.Add(o, k);
        Square(o, k);
    }

    private static void Square(AvaloniaObject o, Over k)
    {
        if (Classic) { k.On?.Dispose(); k.On = null; }
        else k.On ??= o.SetValue(Border.CornerRadiusProperty, default(CornerRadius), Avalonia.Data.BindingPriority.Animation);
    }

    // ---------------------------------------------------------------- the ring round a chosen line (a border with Ui.Chosen behind it)

    private static readonly ConditionalWeakTable<AvaloniaObject, Over> s_lit = new();

    private static void Ring(Border b)
    {
        bool on = ReferenceEquals(b.Background, Ui.Chosen);
        if (!s_lit.TryGetValue(b, out var k))
        {
            if (!on) return;
            s_lit.Add(b, k = new Over());
        }
        k.On?.Dispose();
        k.On = on && !Classic ? b.SetValue(Border.BoxShadowProperty, BoxShadows.Parse("inset 0 0 0 1.5 " + ((SolidColorBrush)Ui.Gold).Color), Avalonia.Data.BindingPriority.Animation) : null;
    }

    // ---------------------------------------------------------------- the headings' pixel letters: only at sizes where a letter's pixel is a whole number of the screen's

    private static void Letters(TextBlock t)
    {
        if (!t.Classes.Contains("title") && !t.Classes.Contains("head") && !t.Classes.Contains("cap") || s_titles.TryGetValue(t, out _)) return;
        var k = new Over();
        s_titles.Add(t, k);
        Letters(t, k);
    }

    private static void Letters(TextBlock t, Over k)
    {
        k.On?.Dispose();
        k.Too?.Dispose();
        k.On = k.Too = null;
        RenderOptions.SetTextRenderingMode(t, TextRenderingMode.Unspecified);
        if (Classic || PlainLetters) return;
        double screen = (TopLevel.GetTopLevel(t)?.RenderScaling ?? 1) * UiSize.Scale;
        double size = Math.Max(16, Math.Floor(t.FontSize * 0.95 * screen / 8) * 8) / screen;
        k.On = t.SetValue(TextBlock.FontSizeProperty, size, Avalonia.Data.BindingPriority.Animation);
        k.Too = t.SetValue(TextBlock.FontWeightProperty, FontWeight.Normal, Avalonia.Data.BindingPriority.Animation);   // (drawn bold, their pixels run together)
        RenderOptions.SetTextRenderingMode(t, TextRenderingMode.Alias);
    }

    // ---------------------------------------------------------------- the pictures (the launcher's own, linked by the project)

    private static readonly Dictionary<string, Bitmap> s_pictures = new();
    /// <summary>How far the clouds have gone, in steps.</summary>
    public static int Drift { get; private set; }
    private static readonly DispatcherTimer s_drift = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(125) };

    /// <summary>A picture of the look shown ("main", "side", "card", "drift"), or one of all looks ("px-tri").</summary>
    public static Bitmap Picture(string name)
    {
        string file = name.StartsWith("px-") ? name : Now + "-" + name;
        if (!s_pictures.TryGetValue(file, out var b))
            s_pictures[file] = b = new Bitmap(Avalonia.Platform.AssetLoader.Open(new Uri($"avares://TriforgeEditor/Assets/Look/{file}.png")));
        return b;
    }

    /// <summary>One control in Classic, another in the new styles.</summary>
    public static Control Either(Control classic, Control fresh)
    {
        void Show() => (classic.IsVisible, fresh.IsVisible) = (Classic, !Classic);
        Show();
        var both = new Panel { Children = { classic, fresh }, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        both.AttachedToVisualTree += (_, _) => { Show(); Changed += Show; };
        both.DetachedFromVisualTree += (_, _) => Changed -= Show;
        return both;
    }

    /// <summary>Triforge's three triangles, <paramref name="scale"/> screen points to one of their pixels.</summary>
    public static Control Triangles(double scale = 1)
    {
        var i = new Image { Source = Picture("px-tri-s"), Width = 15 * scale, Height = 13 * scale, VerticalAlignment = Avalonia.Layout.VerticalAlignment.Center };
        RenderOptions.SetBitmapInterpolationMode(i, BitmapInterpolationMode.None);
        return i;
    }
}
