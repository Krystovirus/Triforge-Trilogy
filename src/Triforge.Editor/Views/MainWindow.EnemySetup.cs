using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private void EnemyPatternSettings(EventWindow w, StackPanel main, CommandKind kind, List<int> n)
    {
        var shape = w.Page("Pattern & launch directions");
        var timing = w.Page("Timing");
        var preview = new EnemyPatternDiagram(n) { Name = "EnemyPatternPreview", Height = 190 };
        void Row(StackPanel panel, int i, bool rebuild = false)
        {
            var prm = kind.Params[i];
            var choices = Choices(prm.Kind);
            void Changed(int v) { n[i] = v; preview.InvalidateVisual(); }
            var field = choices == null ? w.Number(n[i], prm.Min, prm.Max, Changed, rebuild: rebuild)
                : w.Choice(choices, n[i], Changed, rebuild);
            field.Name = "EnemyPattern" + i;
            panel.Children.Add(EventWindow.Row(prm.Label, field));
        }
        foreach (int i in new[] { 0, 1, 3, 4, 5 }) Row(main, i);
        Row(shape, 6, true);
        if (n[6] != 0) Row(shape, 7);
        if (n[6] == 1) Row(shape, 8);
        shape.Children.Add(preview);
        shape.Children.Add(EventWindow.Note("First volley. Player / facing aim is shown to the right. Blue: enemy. Gold: launch directions. Native projectiles may change course during flight."));
        foreach (int i in new[] { 11, 2, 10, 12 }) Row(timing, i);
        if (n[6] == 3) Row(timing, 9);
        timing.Children.Add(EventWindow.Note("60 frames = 1 second. Rest 0 stops scripted attacks; volleys 0 repeats. A burst waits its shot gap between individual shots, then rests."));
    }

    private sealed class EnemyPatternDiagram(List<int> values) : Control
    {
        public override void Render(DrawingContext context)
        {
            base.Render(context);
            var center = new Point(Bounds.Width / 2, Bounds.Height / 2);
            var grid = new Pen(new SolidColorBrush(Color.Parse("#33404e")), 1);
            context.DrawRectangle(new SolidColorBrush(Color.Parse("#17212c")), null, new Rect(Bounds.Size));
            context.DrawLine(grid, new Point(0, center.Y), new Point(Bounds.Width, center.Y));
            context.DrawLine(grid, new Point(center.X, 0), new Point(center.X, Bounds.Height));
            var gold = new SolidColorBrush(Color.Parse("#e7ba72"));
            foreach (double angle in EventCombat.PatternAngles(values[6], values[7], values[8]))
            {
                double a = (angle + (values[5] switch { 2 => -90, 3 => 90, 4 => 180, _ => 0 })) * Math.PI / 180;
                var end = new Point(center.X + Math.Cos(a) * 76, center.Y + Math.Sin(a) * 76);
                context.DrawLine(new Pen(gold, 2), center, end);
                context.DrawEllipse(gold, null, end, 4, 4);
            }
            context.DrawEllipse(new SolidColorBrush(Color.Parse("#6fc6f2")), null, center, 9, 9);
        }
    }

    private void EnemyPaletteSettings(EventWindow w, StackPanel main, CommandKind kind, List<int> n)
    {
        for (int i = 0; i < 4; i++)
        {
            int at = i;
            var prm = kind.Params[i];
            var choices = Choices(prm.Kind);
            Control field = choices == null ? w.Number(n[i], prm.Min, prm.Max, v => n[at] = v, rebuild: true)
                : w.Choice(choices, n[i], v => n[at] = v, i != 0);
            field.Name = "EnemyPalette" + i;
            main.Children.Add(EventWindow.Row(prm.Label, field));
        }
        if (n[1] == 1) { main.Children.Add(EventWindow.Note("Restores this palette's colors from before the first event palette change.")); return; }
        var edit = w.Page("Colors & live preview");
        edit.Children.Add(EventWindow.Note("Choose a swatch, enable its override, then edit RGB. Unchecked colors keep the target's current palette. Color 0 stays transparent."));
        var host = new StackPanel { Spacing = 8 };
        edit.Children.Add(host);
        _ = FillEnemyPalette(w, n, host);
    }

    private async Task FillEnemyPalette(EventWindow w, List<int> n, StackPanel host)
    {
        try
        {
            var source = EnemySource(n[3]);
            if (source == null) { host.Children.Add(EventWindow.Note("Choose an existing preview source.")); return; }
            var frames = await _sprites.Frames(source.Id);
            var frame = frames.FirstOrDefault(f => f.Width > 0 && f.Height > 0);
            if (frame == null) { host.Children.Add(EventWindow.Note("No indexed picture available for this source.")); return; }
            _sheets ??= await GameSheets.Load();
            int palette = n[2] < 0 ? frame.MainPalette : n[2];
            var inherited = Enumerable.Range(1, 15).Select(i => source.Colors is { Length: 15 } c && c[i - 1] >= 0 && palette == frame.MainPalette ? c[i - 1] : (int)frame.Colours[palette * 16 + i]).ToArray();
            int selected = 0;
            var art = new PixelCanvas { Name = "EnemyPalettePicture", ShowGrid = false, Zoom = 1, IsHitTestVisible = false };
            var swatches = new WrapPanel();
            var controls = new StackPanel { Spacing = 6 };
            var buttons = new List<Button>();
            int ColorAt(int i) => n[4 + i] >= 0 ? n[4 + i] : inherited[i];
            void Paint()
            {
                for (int i = 0; i < 15; i++)
                {
                    uint color = GameSheets.FromSnes((ushort)ColorAt(i));
                    buttons[i].Background = new SolidColorBrush(Color.FromRgb((byte)color, (byte)(color >> 8), (byte)(color >> 16)));
                    buttons[i].Foreground = ((color & 255) * 299 + ((color >> 8) & 255) * 587 + ((color >> 16) & 255) * 114) > 150000 ? Brushes.Black : Brushes.White;
                    buttons[i].BorderBrush = i == selected ? Brushes.White : Brushes.Transparent;
                    buttons[i].Opacity = n[4 + i] < 0 ? 0.65 : 1;
                }
                byte[] Sheet(int id) => id >= 0 && id < _sheets.Sprites.Count ? _sheets.Sprites[id].Indexes : null;
                var colors = Enumerable.Range(0, 15).Select(ColorAt).ToArray();
                art.ShowColours(frame.WithColours(palette, colors).Draw(Sheet), frame.Width, frame.Height);
            }
            void SelectColor()
            {
                controls.Children.Clear();
                var enabled = new CheckBox { Name = "EnemyPaletteOverride", Content = $"Override color {selected + 1}", IsChecked = n[4 + selected] >= 0 };
                enabled.IsCheckedChanged += (_, _) => { n[4 + selected] = enabled.IsChecked == true ? inherited[selected] : -1; SelectColor(); Paint(); };
                controls.Children.Add(enabled);
                string[] names = { "Red", "Green", "Blue" };
                for (int channel = 0; channel < 3; channel++)
                {
                    int shift = channel * 5;
                    var number = w.Number((ColorAt(selected) >> shift) & 31, 0, 31, v => { n[4 + selected] = (ColorAt(selected) & ~(31 << shift)) | v << shift; Paint(); });
                    number.Name = "EnemyPalette" + names[channel];
                    number.IsEnabled = enabled.IsChecked == true;
                    controls.Children.Add(EventWindow.Row(names[channel] + " (0–31)", number));
                }
            }
            for (int i = 0; i < 15; i++)
            {
                int at = i;
                var b = new Button { Name = "EnemySwatch" + (i + 1), Content = (i + 1).ToString(), Width = 42, Height = 36, Padding = new Thickness(2), FontSize = 12, HorizontalContentAlignment = HorizontalAlignment.Center, Margin = new Thickness(2), BorderThickness = new Thickness(2), Foreground = Brushes.White };
                b.Click += (_, _) => { selected = at; SelectColor(); Paint(); };
                ToolTip.SetTip(b, $"Color {i + 1}"); buttons.Add(b); swatches.Children.Add(b);
            }
            var copy = new Button { Name = "EnemyPaletteCopy", Content = "Copy preview palette" };
            copy.Click += (_, _) => { for (int i = 0; i < 15; i++) n[4 + i] = inherited[i]; SelectColor(); Paint(); };
            var clear = new Button { Content = "Keep all current colors" };
            clear.Click += (_, _) => { for (int i = 4; i < 19; i++) n[i] = -1; SelectColor(); Paint(); };
            host.Children.Add(new Viewbox { Child = art, Width = 128, Height = 128, HorizontalAlignment = HorizontalAlignment.Center });
            if (source.Look != null) host.Children.Add(EventWindow.Note("This source has custom image art. The preview here shows its underlying indexed sprite; custom PNG colors must be edited in its image."));
            host.Children.Add(swatches); host.Children.Add(controls);
            host.Children.Add(new WrapPanel { Children = { copy, clear } });
            SelectColor(); Paint();
        }
        catch (Exception error) { host.Children.Add(EventWindow.Note("Could not load palette preview: " + error.Message)); }
    }

    private SpriteEntry EnemySource(int template) => template >= EventCombat.VariantOffset
        ? _sprites?.Variants.FirstOrDefault(s => s.Variant == template - EventCombat.VariantOffset)
        : _sprites?.All.FirstOrDefault(s => s.Id == template);

    private Control EnemyAppearancePreview(int template)
    {
        var panel = new StackPanel { Spacing = 6 };
        var source = EnemySource(template);
        if (source == null) return panel;
        var image = new Image { Width = 112, Height = 112, Stretch = Stretch.Uniform };
        panel.Children.Add(image);
        _ = ShowSprite(image, source.Id);
        panel.Children.Add(EventWindow.Note(source.Look == null ? "Borrowed walking pictures. The actor keeps its chosen native enemy AI." : "This variant uses custom image art and its named animations. The thumbnail shows its base enemy."));
        return panel;
    }
}
