using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    internal Window PaletteDialog { get; private set; }

    // Work in display RGB, then quantize once from the initial snapshot on every preview.
    internal static int PaletteShift(int word, int hue, int saturation, int contrast, int light)
    {
        if (hue == 0 && saturation == 0 && contrast == 0 && light == 0) return word;
        var c = new HslColor(ToColor(GameSheets.FromSnes(word)));
        var rgb = new HslColor(1, (c.H + hue + 360) % 360, Math.Clamp(c.S * (1 + saturation / 100d), 0, 1), c.L).ToRgb();
        int Channel(byte v) => Math.Clamp((int)Math.Round(((v - 127.5) * (1 + contrast / 100d) + 127.5 + light * 2.55) * 31 / 255), 0, 31);
        return SnesOf(Channel(rgb.R), Channel(rgb.G), Channel(rgb.B));
    }

    internal static int PaletteReplace(int word, int source, int target, int tolerance, bool shade)
    {
        int r = (word & 31) - (source & 31);
        int g = (word >> 5 & 31) - (source >> 5 & 31);
        int b = (word >> 10 & 31) - (source >> 10 & 31);
        if (r*r + g*g + b*b > 3 * Math.Pow(31 * tolerance / 100d, 2)) return word;
        if (!shade || word == source) return target;
        if (source == target) return word;
        var from = new HslColor(ToColor(GameSheets.FromSnes(source)));
        var to = new HslColor(ToColor(GameSheets.FromSnes(target)));
        var original = new HslColor(ToColor(GameSheets.FromSnes(word)));
        var rgb = new HslColor(1, to.H, to.S, Math.Clamp(to.L + original.L - from.L, 0, 1)).ToRgb();
        return SnesOf(rgb.R >> 3, rgb.G >> 3, rgb.B >> 3);
    }

    private async Task AdjustSpritePalette(SpriteEntry sprite, FramePicture frame)
    {
        var native = Enumerable.Range(1, 15).Select(i => (int)frame.Colours[frame.MainPalette * 16 + i]).ToArray();
        var before = native.Select((c, i) => sprite.Colors?[i] is int w && w >= 0 ? w : c).ToArray();
        var after = await AdjustPalette(sprite.Name, before, _ownColour - 1, frame);
        if (after == null || sprite != _spr) return;
        Checkpoint();
        var overrides = after.Select((w, i) => w == before[i] ? sprite.Colors?[i] ?? -1 : w == native[i] ? -1 : w).ToArray();
        sprite.Colors = overrides.All(w => w < 0) ? null : overrides;
        SprMark();
        Checkpoint();
        BuildDetail();
    }

    private async Task AdjustSharedPalette(bool whole)
    {
        var palette = _pal;
        if (palette == null || _colourBusy) return;
        int count = whole ? palette.Colors.Length : RowLength(palette);
        int start = _palColour / count * count;
        var before = palette.Colors.Skip(start).Take(count).Select(GameSheets.Snes).ToArray();
        string scope = whole ? "All rows" : $"Row {start / count + 1}";
        var after = await AdjustPalette($"{PaletteWords(palette.Name)} / {scope}", before, _palColour - start, null);
        if (after == null || _pal != palette) return;
        Checkpoint();
        _palBefore.TryAdd(palette, palette.Colors.ToArray());
        await _sheets.SetColours(palette, Enumerable.Range(0, after.Length).Where(i => before[i] != after[i])
            .Select(i => (start + i, GameSheets.FromSnes(after[i]))));
        ColoursChanged();
        DrawPalette();
        Checkpoint();
    }

    private async Task<int[]> AdjustPalette(string title, int[] input, int selected, FramePicture frame)
    {
        var dialog = new Window { Title = "Palette / " + title, Width = 630, Height = 640,
            MinWidth = 535, MinHeight = 400, ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner };
        var body = new StackPanel { Spacing = 10 };
        var mode = new ComboBox { Name = "PaletteMode", ItemsSource = new[] { "Adjust colours", "Fuzzy replace" }, SelectedIndex = 0, Width = 185 };
        var status = new TextBlock { VerticalAlignment = VerticalAlignment.Center, Foreground = Ui.Muted };
        var apply = new Button { Name = "PaletteApply", Content = "Apply", Classes = { "gold" } };
        var cancel = new Button { Name = "PaletteCancel", Content = "Cancel" };
        var reset = new Button { Name = "PaletteReset", Content = "Reset" };
        var source = new WrapPanel();
        var result = new WrapPanel();
        var preview = new PixelCanvas { Zoom = 1, ShowGrid = false, IsHitTestVisible = false };
        var adjust = new StackPanel { Spacing = 4 };
        var replace = new StackPanel { Spacing = 6 };
        var hex = new TextBox { Name = "PaletteTarget", Text = "#4080FF", Width = 110 };
        var shades = new CheckBox { Name = "PaletteShade", Content = "Keep shading", IsChecked = true };
        var target = new Border { Width = 32, Height = 32, CornerRadius = new CornerRadius(5) };
        var draft = input.ToArray();
        var sourceChips = new Border[input.Length];
        var resultChips = new Border[input.Length];
        int pick = selected;
        static IBrush Paint(int w) => new SolidColorBrush(ToColor(GameSheets.FromSnes(w)));
        static TextBlock Label(string text) => new() { Text = text, VerticalAlignment = VerticalAlignment.Center, TextWrapping = TextWrapping.Wrap };
        static StackPanel Line(params Control[] controls)
        {
            var line = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10 };
            foreach (var control in controls) line.Children.Add(control);
            return line;
        }
        static Border Chip() => new() { Width = 24, Height = 24, CornerRadius = new CornerRadius(4), Margin = new Thickness(2) };
        Slider Add(StackPanel host, string name, int min, int max, int value = 0)
        {
            var slider = new Slider { Name = "Palette" + name, Minimum = min, Maximum = max, Value = value, TickFrequency = 1, IsSnapToTickEnabled = true };
            var number = Label("");
            var grid = new Grid { ColumnDefinitions = new ColumnDefinitions("100,*,56"), ColumnSpacing = 6 };
            Grid.SetColumn(slider, 1); Grid.SetColumn(number, 2);
            grid.Children.Add(Label(name)); grid.Children.Add(slider); grid.Children.Add(number);
            host.Children.Add(grid);
            void Caption() => number.Text = $"{slider.Value:0}" + (name == "Hue" ? "°" : "%");
            Caption();
            slider.ValueChanged += (_, _) => Caption();
            return slider;
        }
        var hue = Add(adjust, "Hue", -180, 180);
        var sat = Add(adjust, "Saturation", -100, 100);
        var contrast = Add(adjust, "Contrast", -100, 100);
        var brightness = Add(adjust, "Brightness", -100, 100);
        var choices = new WrapPanel();
        var from = Label("");
        replace.Children.Add(Line(from, Label("to"), target, hex, shades));
        replace.Children.Add(choices);
        var tolerance = Add(replace, "Tolerance", 0, 100, 15);
        void Draw()
        {
            bool fuzzy = mode.SelectedIndex == 1;
            adjust.IsVisible = !fuzzy;
            replace.IsVisible = fuzzy;
            var typed = ParseHex(hex.Text);
            int dest = GameSheets.Snes(typed ?? 0);
            target.Background = typed == null ? Brushes.Transparent : Paint(dest);
            from.Text = "From " + Hex(GameSheets.FromSnes(input[pick]));
            int changed = 0;
            for (int i = 0; i < input.Length; i++)
            {
                int w = draft[i] = fuzzy
                    ? typed == null ? input[i] : PaletteReplace(input[i], input[pick], dest, (int)tolerance.Value, shades.IsChecked == true)
                    : PaletteShift(input[i], (int)hue.Value, (int)sat.Value, (int)contrast.Value, (int)brightness.Value);
                sourceChips[i].BorderThickness = new Thickness(fuzzy && pick == i ? 3 : 0);
                resultChips[i].Background = Paint(w);
                resultChips[i].BorderThickness = new Thickness(w != input[i] ? 2 : 0);
                if (w != input[i]) changed++;
            }
            if (frame != null) preview.ShowColours(frame.WithColours(frame.MainPalette, draft).Draw(SheetNow), frame.Width, frame.Height);
            status.Text = fuzzy && typed == null ? "Enter #RRGGBB" : $"{changed} of {input.Length} colours changed";
            apply.IsEnabled = changed > 0;
        }
        for (int i = 0; i < input.Length; i++)
        {
            int index = i;
            var chip = sourceChips[i] = Chip();
            chip.Name = $"PaletteSource{i}";
            chip.Background = Paint(input[i]); chip.BorderBrush = Ui.Gold;
            ToolTip.SetTip(chip, "Replace " + Hex(GameSheets.FromSnes(input[i])));
            chip.PointerPressed += (_, e) => { pick = index; mode.SelectedIndex = 1; Draw(); e.Handled = true; };
            source.Children.Add(chip);
            var output = resultChips[i] = Chip();
            output.BorderBrush = Ui.Gold;
            result.Children.Add(output);
        }
        foreach (string code in new[] { "#FF4040", "#FF9020", "#FFDA44", "#80CF40", "#30B870", "#00CECE", "#4080FF", "#7040DC", "#CB50EA", "#FF70AB", "#FFFFFF", "#808080", "#101010" })
        {
            var chip = Chip();
            chip.Background = Paint(GameSheets.Snes(ParseHex(code).Value));
            chip.PointerPressed += (_, _) => hex.Text = code;
            ToolTip.SetTip(chip, code);
            choices.Children.Add(chip);
        }
        foreach (var slider in new[] { hue, sat, contrast, brightness, tolerance }) slider.ValueChanged += (_, _) => Draw();
        mode.SelectionChanged += (_, _) => Draw();
        hex.TextChanged += (_, _) => Draw();
        shades.IsCheckedChanged += (_, _) => Draw();
        reset.Click += (_, _) =>
        {
            hue.Value = sat.Value = contrast.Value = brightness.Value = 0;
            tolerance.Value = 15; hex.Text = "#4080FF"; pick = selected; shades.IsChecked = true; mode.SelectedIndex = 0; Draw();
        };
        cancel.Click += (_, _) => dialog.Close();
        apply.Click += (_, _) => { Draw(); if (apply.IsEnabled) dialog.Close(draft.ToArray()); };
        dialog.KeyDown += (_, e) => { if (e.Key == Key.Escape) dialog.Close(); };
        body.Children.Add(Label(frame == null ? "Shared palette edits affect every use of these colours." : "Adjust the sprite palette. Custom full-colour pictures keep their own colours."));
        if (frame != null)
        {
            var original = new PixelCanvas { Zoom = 1, ShowGrid = false, IsHitTestVisible = false };
            original.ShowColours(frame.WithColours(frame.MainPalette, input).Draw(SheetNow), frame.Width, frame.Height);
            Control Art(PixelCanvas image) => new Border { Background = Ui.MapBack, Width = 150, Height = 100, CornerRadius = new CornerRadius(8),
                Child = new Viewbox { Child = image, Margin = new Thickness(6) } };
            var pictures = Line(Art(original), Label("Before"), Art(preview), Label("Preview"));
            pictures.HorizontalAlignment = HorizontalAlignment.Center;
            body.Children.Add(pictures);
        }
        body.Children.Add(Label("Original colours  /  Pick a swatch to replace similar colours"));
        if (input.Length > 20)
        {
            var beforeScroll = new ScrollViewer { MaxHeight = 84, Content = source };
            var afterScroll = new ScrollViewer { MaxHeight = 84, Content = result };
            beforeScroll.ScrollChanged += (_, _) => afterScroll.Offset = beforeScroll.Offset;
            afterScroll.ScrollChanged += (_, _) => beforeScroll.Offset = afterScroll.Offset;
            body.Children.Add(beforeScroll);
            body.Children.Add(Label("Preview"));
            body.Children.Add(afterScroll);
        }
        else
        {
            body.Children.Add(source);
            body.Children.Add(Label("Preview"));
            body.Children.Add(result);
        }
        body.Children.Add(Line(mode, status));
        body.Children.Add(adjust); body.Children.Add(replace);
        var buttons = Line(reset, cancel, apply);
        buttons.HorizontalAlignment = HorizontalAlignment.Right;
        buttons.Margin = new Thickness(0, 12, 0, 0);
        dialog.Content = new DockPanel { Margin = new Thickness(20), Children = { Docked(buttons, Dock.Bottom), new ScrollViewer { Content = body } } };
        Draw();
        PaletteDialog = dialog;
        try { return await dialog.ShowDialog<int[]>(this); }
        finally { PaletteDialog = null; }
    }
}