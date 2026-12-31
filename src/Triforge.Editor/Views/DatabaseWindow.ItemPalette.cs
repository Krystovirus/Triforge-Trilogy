using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    internal Action<EventWindow> TestItemPalette;

    private Button ItemPaletteButton(GameSprites.OwnItem item)
    {
        var button = new Button { Name = "EditItemPalette", Content = "Edit palette…" };
        button.Click += async (_, _) =>
        {
            var draft = item.Palette?.Copy() ?? new ItemPalette();
            var inventory = new ModImage(16, 16, ItemIconPixels(item));
            var art = _sprites.ItemArt;
            var views = new List<(string Label, ModImage Picture)> { ("Inventory", inventory) };
            if (item.Parts is { Stroke: not ItemStroke.None } parts) views.Add(("Held weapon", art.Stroke(parts, inventory)));
            if (item.Does == "effect" && item.Effect is { } effect)
            {
                if (effect.NativeHook)
                    views.Add(("Hook and chain", ModImage.Compose(40, 16, (art.HookGrip, 0, 0, 8, 8, 0, 4, false, false),
                        (art.Chain, 0, 0, 8, 8, 8, 4, false, false), (art.Chain, 0, 0, 8, 8, 16, 4, false, false), (art.Hook, 0, 0, 16, 16, 22, 0, false, false))));
                else
                {
                    var (pixels, frames) = ItemEffectArt.Strip(effect);
                    views.Add(("Cast frames", new ModImage(16 * frames, 16, pixels, 16, 16)));
                }
            }
            // In-flight native objects use the project's object palettes, which can differ from the menu's colors.
            if (item.Does is "arrow" or "bomb" or "firerod" or "icerod" or "somaria" or "blast" || item.Effect?.CreateBlock == true)
                views.Add(("Game effect colors", new ModImage(15, 4, art.ProjectileColors)));

            int view = views.Count > 1 ? 1 : 0;
            int source = -1, frame = 0;
            var window = new EventWindow($"{OwnItemName(item)} · Palette", "Pick a color in the sprite, then choose its replacement. The palette belongs to this item.", Build)
                { Width = 680, Height = 665, MinWidth = 480, MinHeight = 430, AcceptLabel = "Use palette" };
            if (TestItemPalette != null) TestItemPalette(window); else await window.ShowDialog(this);
            if (!window.Ok) return;
            item.Palette = draft.Colors.Count == 0 ? null : draft;
            Checkpoint();
            ShowItems();

            Control Build(EventWindow win)
            {
                var image = views[view].Picture;
                int width = image.FrameWidth, height = image.FrameHeight;
                var pixels = image.Crop(frame * width, 0, width, height).SoftPixels();
                var colors = pixels.Where(c => c >> 24 != 0).GroupBy(ItemPalette.Word).OrderByDescending(g => g.Count()).Select(g => g.Key).ToArray();
                if (!colors.Contains(source)) source = colors.FirstOrDefault(-1);
                var body = new StackPanel { Spacing = 12, Margin = new Thickness(18, 4, 18, 8) };
                var viewPicker = new ComboBox { Name = "ItemPaletteView", ItemsSource = views.Select(v => v.Label).ToArray(), SelectedIndex = view };
                viewPicker.SelectionChanged += (_, _) => { if (viewPicker.SelectedIndex >= 0) { view = viewPicker.SelectedIndex; source = -1; frame = 0; win.Rebuild(); } };
                var toolbar = new WrapPanel { ItemSpacing = 12, Children = { viewPicker } };
                if (image.FrameCount > 1)
                {
                    var next = new Button { Name = "PaletteNextFrame", Content = $"Frame {frame + 1} / {image.FrameCount}  ›" };
                    next.Click += (_, _) => { frame = (frame + 1) % image.FrameCount; win.Rebuild(); };
                    toolbar.Children.Add(next);
                }
                body.Children.Add(toolbar);
                var original = new PixelCanvas { Zoom = 1, ShowGrid = false };
                var preview = new PixelCanvas { Zoom = 1, ShowGrid = false, IsHitTestVisible = false };
                original.ShowColours(pixels, width, height);
                var columns = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 10 };
                void Picture(string label, PixelCanvas canvas, int column)
                {
                    var group = new StackPanel { Spacing = 4, Children = { PartHeading(label), new Border { Background = Ui.MapBack, Height = 104,
                        Child = new Viewbox { Child = canvas, Margin = new Thickness(8) } } } };
                    Grid.SetColumn(group, column); columns.Children.Add(group);
                }
                Picture("Original", original, 0); Picture("Your palette", preview, 1); body.Children.Add(columns);
                var swatches = new WrapPanel { ItemSpacing = 5, LineSpacing = 5 };
                var chips = new Dictionary<int, Button>();
                var hex = new TextBox { Name = "ItemPaletteHex", Width = 106, MaxLength = 7 };
                var chosen = EventWindow.Note("");
                var sliders = new StackPanel { Spacing = 3 };
                var channels = new List<Slider>();
                var reset = new Button { Name = "ResetItemColor", Content = "Restore color" };
                var resetAll = new Button { Name = "ResetItemPalette", Content = "Restore all" };
                bool syncing = false;
                original.PixelPressed += (point, _) =>
                {
                    uint pixel = pixels[point.Y * width + point.X];
                    if (pixel >> 24 != 0) { source = ItemPalette.Word(pixel); Sync(); }
                };
                foreach (int color in colors)
                {
                    var chip = new Button { Name = "ItemSource" + color, Width = 32, Height = 30, MinHeight = 0, Padding = new Thickness(0),
                        Background = Brush(color), BorderBrush = Ui.Gold };
                    ToolTip.SetTip(chip, Hex(ItemPalette.Rgba(color)));
                    chip.Click += (_, _) => { source = color; Sync(); };
                    chips[color] = chip; swatches.Children.Add(chip);
                }
                body.Children.Add(PartHeading("Sprite colors"));
                body.Children.Add(new ScrollViewer { Content = swatches, MaxHeight = 94, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled });
                foreach (string name in new[] { "Red", "Green", "Blue" })
                {
                    var slider = new Slider { Name = "ItemPalette" + name, Minimum = 0, Maximum = 31, TickFrequency = 1, IsSnapToTickEnabled = true };
                    channels.Add(slider);
                    slider.ValueChanged += (_, _) =>
                    {
                        if (syncing || source < 0) return;
                        Set((int)channels[0].Value | (int)channels[1].Value << 5 | (int)channels[2].Value << 10);
                        Sync();
                    };
                    sliders.Children.Add(RowOf(name, slider));
                }
                hex.TextChanged += (_, _) =>
                {
                    if (syncing || source < 0 || ParseHex(hex.Text) is not uint color) return;
                    Set(ItemPalette.Word(color)); Sync(keepText: true);
                };
                reset.Click += (_, _) => { draft.Colors.Remove(source); Sync(); };
                resetAll.Click += (_, _) => { draft.Colors.Clear(); Sync(); };
                body.Children.Add(new WrapPanel { ItemSpacing = 8, Children = { hex, reset, resetAll } });
                body.Children.Add(sliders); body.Children.Add(chosen);
                win.OkCheck = () => source >= 0 && ParseHex(hex.Text) == null ? "Enter a six-digit color, such as #5599CC." : null;
                Sync();
                return new ScrollViewer { Content = body };

                void Set(int value)
                {
                    if (value == source) draft.Colors.Remove(source);
                    else draft.Colors[source] = value;
                }
                void Sync(bool keepText = false)
                {
                    syncing = true;
                    int value = draft.Colors.GetValueOrDefault(source, source);
                    if (!keepText) hex.Text = source < 0 ? "" : Hex(ItemPalette.Rgba(value));
                    for (int i = 0; i < channels.Count; i++) channels[i].Value = source < 0 ? 0 : value >> (i * 5) & 31;
                    foreach (var (word, chip) in chips) chip.BorderThickness = new Thickness(word == source ? 3 : 0);
                    hex.IsEnabled = sliders.IsEnabled = source >= 0;
                    reset.IsEnabled = draft.Colors.ContainsKey(source); resetAll.IsEnabled = draft.Colors.Count != 0;
                    chosen.Text = source < 0 ? "This frame is transparent." : $"{Hex(ItemPalette.Rgba(source))}  →  {Hex(ItemPalette.Rgba(value))}";
                    preview.ShowColours(pixels.Select(draft.Map).ToArray(), width, height);
                    syncing = false;
                }
                static IBrush Brush(int word) => new SolidColorBrush(ItemEffectPreview.ColorOf(ItemPalette.Rgba(word)));
            }
        };
        return button;
    }
}
