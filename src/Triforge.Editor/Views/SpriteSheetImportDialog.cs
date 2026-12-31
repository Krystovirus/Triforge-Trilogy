using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

internal sealed class SpriteSheetImportDialog
{
    internal EventWindow Window { get; }
    internal SpriteSheetImport Draft { get; }
    internal SpriteSheetCanvas Sheet { get; }
    private readonly ListBox _frames = new() { Name = "SheetFrameSequence", Height = 88 };
    private readonly ListBox _animations = new() { Name = "SheetAddedAnimations", Height = 56 };
    private readonly ListBox _poses = new() { Name = "SheetPoses", Height = 120, SelectionMode = SelectionMode.Multiple | SelectionMode.Toggle };
    private readonly ComboBox _binding = new() { Name = "SheetBinding", ItemsSource = new[] { "Use for every pose", "Use for selected poses", "Add animation only" }, HorizontalAlignment = HorizontalAlignment.Stretch };
    private readonly TextBox _name = new() { Name = "SheetAnimationName", Text = "Walk", Watermark = "Animation name" };
    private readonly NumericUpDown _fps = new() { Name = "SheetAnimationFps", Value = 8, Minimum = 1, Maximum = 60, FormatString = "0", Width = 92 };
    private readonly PixelCanvas _preview = new() { Name = "SheetAnimationPreview", ShowGrid = false, IsHitTestVisible = false, Zoom = 4 };
    private readonly TextBlock _count = EventWindow.Note("No frames selected");
    private readonly TextBlock _status = EventWindow.Note("");
    private readonly TextBlock _playStatus = EventWindow.Note("Select frames on the sheet to preview them.");
    private readonly Button _add;
    private readonly Button _play;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1.0 / 60) };
    private readonly List<string> _poseKeys = new();
    private int _frameWidth, _frameHeight, _offsetX, _offsetY, _gapX, _gapY, _tick;
    private bool _playing = true;
    private AnimationModel _previewAnimation;
    private readonly List<AnimationModel> _added = new();

    internal SpriteSheetImportDialog(string enemy, string file, uint[] pixels, int width, int height, LookModel existing, IReadOnlyList<FramePicture> poses)
    {
        Draft = new(pixels, width, height, existing);
        Sheet = new(pixels, width, height);
        _frameWidth = Math.Clamp(existing?.FrameWidth ?? 16, 1, Math.Min(128, width));
        _frameHeight = Math.Clamp(existing?.FrameHeight ?? 16, 1, Math.Min(128, height));
        foreach (var pose in poses.GroupBy(p => $"{p.Graphics}:{p.Direction}").Select(g => g.First()))
        {
            _poseKeys.Add($"{pose.Graphics}:{pose.Direction}");
            var art = new PixelCanvas { ShowGrid = false, Zoom = Math.Max(1, 28 / Math.Max(pose.Width, pose.Height)), IsHitTestVisible = false };
            art.ShowColours(pose.Pixels, pose.Width, pose.Height);
            _poses.Items.Add(new ListBoxItem { Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8,
                Children = { art, new TextBlock { Text = pose.Label, FontSize = 12, VerticalAlignment = VerticalAlignment.Center } } } });
        }
        _binding.SelectedIndex = existing == null ? 0 : 2;
        _binding.SelectionChanged += (_, _) => _poses.IsVisible = _binding.SelectedIndex == 1;
        _poses.IsVisible = false;
        _add = Button("SheetAddAnimation", "Add animation", () => { if (AddAnimation() is { } error) _status.Text = error; });
        _play = Button("SheetPreviewPlay", "Pause preview", () => { _playing = !_playing; _play.Content = _playing ? "Pause preview" : "Play preview"; });
        Sheet.Notice = text => _status.Text = text;
        Sheet.Changed = SelectionChanged;
        _fps.ValueChanged += (_, _) => { _tick = 0; Preview(); };
        _frames.SelectionChanged += (_, _) => { if (!_playing) { _tick = Math.Max(0, _frames.SelectedIndex) * Ticks; Preview(); } };
        _animations.SelectionChanged += (_, _) =>
        {
            if (_animations.SelectedIndex < 0 || _animations.SelectedIndex >= _added.Count) return;
            _previewAnimation = _added[_animations.SelectedIndex]; _tick = 0; Preview();
        };
        Window = new EventWindow("Import sprite sheet · " + enemy,
            Path.GetFileName(file) + $" · {width} × {height} · Select frames, arrange animations, then apply them together.", _ => Build());
        Window.Width = 1220; Window.Height = 850; Window.MinWidth = 960; Window.MinHeight = 640;
        Window.AcceptLabel = "Apply animations";
        Window.OkCheck = () => Sheet.Selected.Count > 0 ? AddAnimation() : Draft.Added == 0 ? "Select frames for an animation first." : null;
        Window.Opened += (_, _) => _timer.Start();
        Window.Closed += (_, _) => _timer.Stop();
        _timer.Tick += (_, _) => { if (_playing) { _tick++; Preview(); } };
        GridChanged();
    }

    private int Ticks => Math.Max(1, (int)Math.Round(60 / (double)(_fps.Value ?? 8)));
    private static Button Button(string name, string text, Action action)
    {
        var b = new Button { Name = name, Content = text, Margin = new Thickness(0, 0, 6, 4) };
        b.Click += (_, _) => action(); return b;
    }
    private static Control Field(string name, Control value) => new StackPanel { Spacing = 3, Margin = new Thickness(0, 0, 8, 4), Children = { EventWindow.Note(name), value } };
    private Control Number(string name, string label, int value, int maximum, Action<int> change, int minimum = 0)
    {
        var n = new NumericUpDown { Name = name, Value = value, Minimum = minimum, Maximum = maximum, FormatString = "0", Width = 120 };
        n.ValueChanged += (_, _) => { if (n.Value is { } v) { change((int)v); GridChanged(); } };
        return Field(label, n);
    }

    private Control Build()
    {
        var mode = new ComboBox { Name = "SheetSelectionMode", ItemsSource = new[] { "Select grid frames", "Draw frame rectangles" }, SelectedIndex = 0, Width = 210 };
        var gridSettings = new WrapPanel { Children = {
            Number("SheetFrameWidth", "Frame width", _frameWidth, 128, v => _frameWidth = v, 1),
            Number("SheetFrameHeight", "Frame height", _frameHeight, 128, v => _frameHeight = v, 1),
            Number("SheetOffsetX", "Left offset", 0, Draft.Width, v => _offsetX = v),
            Number("SheetOffsetY", "Top offset", 0, Draft.Height, v => _offsetY = v),
            Number("SheetGapX", "Column gap", 0, 128, v => _gapX = v),
            Number("SheetGapY", "Row gap", 0, 128, v => _gapY = v),
        } };
        mode.SelectionChanged += (_, _) => { Sheet.FreeRectangles = mode.SelectedIndex == 1; gridSettings.IsVisible = !Sheet.FreeRectangles; Sheet.Selected.Clear(); Sheet.Refresh(); };
        var zoom = new ComboBox { Name = "SheetZoom", ItemsSource = new[] { "1×", "2×", "3×", "4×", "6×", "8×" }, SelectedIndex = 1, Width = 80 };
        zoom.SelectionChanged += (_, _) => { if (zoom.SelectedIndex >= 0) Sheet.Zoom = new[] { 1, 2, 3, 4, 6, 8 }[zoom.SelectedIndex]; };
        var tools = new StackPanel { Spacing = 6, Children = {
            new WrapPanel { Children = { Field("Selection", mode), Field("Zoom", zoom),
                Button("SheetSelectAll", "Select all", () => {
                    if (Sheet.FreeRectangles) { _status.Text = "Draw rectangles around the frames you want."; return; }
                    if (Sheet.Cells.Count > SpriteSheetImport.MaxFrames) { _status.Text = "This grid has more than 256 frames. Drag over the frames for this animation."; return; }
                    foreach (var r in Sheet.Cells) Sheet.Add(r); Sheet.Refresh();
                }), Button("SheetClear", "Clear selection", () => { Sheet.Selected.Clear(); Sheet.Refresh(); }) } },
            gridSettings,
            new TextBlock { Name = "SpriteSheetColorNote", Text = "Keeps your image’s original colors. The game’s shared palettes stay unchanged.",
                TextWrapping = TextWrapping.Wrap, Foreground = Ui.Gold, FontSize = 13 },
            EventWindow.Note("Click frames in playback order. Drag to add a group. Right-click removes frames. Your sheet stays intact.")
        } };
        var left = new DockPanel { LastChildFill = true };
        DockPanel.SetDock(tools, Dock.Top); left.Children.Add(tools);
        var ready = new StackPanel { Spacing = 4, Margin = new Thickness(0, 8, 0, 0), Children = {
            new TextBlock { Text = "Ready to apply · click an animation to preview it", FontWeight = FontWeight.SemiBold }, _animations } };
        DockPanel.SetDock(ready, Dock.Bottom); left.Children.Add(ready);
        left.Children.Add(new ScrollViewer { Name = "SpriteSheetScroll", Content = Sheet, HorizontalScrollBarVisibility = ScrollBarVisibility.Auto, VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
            Background = new SolidColorBrush(Color.Parse("#150d12")) });
        var previewBox = new Border { Height = 96, Padding = new Thickness(8), Background = new SolidColorBrush(Color.Parse("#150d12")),
            Child = new Viewbox { Stretch = Stretch.Uniform, Child = _preview } };
        var naming = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto") };
        naming.Children.Add(Field("Animation name", _name)); var rate = Field("Speed (fps)", _fps); Grid.SetColumn(rate, 1); naming.Children.Add(rate);
        ToolTip.SetTip(_binding, "Select native poses for separate walking directions or attacks. Animation only keeps the current assignments.");
        var previewHeader = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 0, 6), Children = {
            new TextBlock { Text = "Animation preview", FontSize = 17, FontWeight = FontWeight.SemiBold }, previewBox,
            _playStatus, new WrapPanel { Children = { _play, Button("SheetPreviewStep", "Next frame", () => { _playing = false; _play.Content = "Play preview"; _tick += Ticks; Preview(); }) } },
        } };
        var right = new StackPanel { Spacing = 6, Children = {
            _count, _frames,
            new WrapPanel { Children = { Button("SheetFrameUp", "Move earlier", () => Move(-1)), Button("SheetFrameDown", "Move later", () => Move(1)),
                Button("SheetFrameRemove", "Remove", () => { int i = _frames.SelectedIndex; if (i >= 0 && i < Sheet.Selected.Count) { Sheet.Selected.RemoveAt(i); Sheet.Refresh(); } }) } },
            naming, Field("When the enemy shows it", _binding), _poses,
            _add, EventWindow.Note("Add animation to build several, or Apply animations to finish with this selection. Refine frame times and the sprite anchor in Look."), _status
        } };
        var body = new Grid { ColumnDefinitions = new ColumnDefinitions("*,380"), ColumnSpacing = 18, Margin = new Thickness(20, 4, 20, 4) };
        var side = new DockPanel(); DockPanel.SetDock(previewHeader, Dock.Top); side.Children.Add(previewHeader);
        side.Children.Add(new ScrollViewer { Content = right, VerticalScrollBarVisibility = ScrollBarVisibility.Auto });
        Grid.SetColumn(side, 1); body.Children.Add(left); body.Children.Add(side); return body;
    }

    private void GridChanged()
    {
        Sheet.Cells = Draft.Cells(_frameWidth, _frameHeight, _offsetX, _offsetY, _gapX, _gapY);
        Sheet.Selected.Clear(); Sheet.Refresh();
        _status.Text = Sheet.Cells.Count == 0 ? "No complete frames fit this grid, or the grid has over 65,536 cells. Adjust frame size, offsets or gaps." : "";
    }

    private void SelectionChanged()
    {
        _previewAnimation = null; _tick = 0; _animations.SelectedIndex = -1;
        int selected = _frames.SelectedIndex;
        _frames.Items.Clear();
        for (int i = 0; i < Sheet.Selected.Count; i++)
        {
            var r = Sheet.Selected[i];
            var thumb = new PixelCanvas { ShowGrid = false, Zoom = 1, IsHitTestVisible = false };
            thumb.ShowColours(Draft.Crop(r), r.Width, r.Height);
            _frames.Items.Add(new ListBoxItem { Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 10, Children = {
                new Viewbox { Width = 28, Height = 28, Child = thumb }, new TextBlock { Text = $"{i + 1}.  ({r.X}, {r.Y}) · {r.Width} × {r.Height}", FontSize = 12, VerticalAlignment = VerticalAlignment.Center } } } });
        }
        _frames.SelectedIndex = Sheet.Selected.Count == 0 ? -1 : Math.Clamp(selected, 0, Sheet.Selected.Count - 1);
        _count.Text = $"{Sheet.Selected.Count} selected frames · playback order"; _add.IsEnabled = Sheet.Selected.Count > 0;
        Preview();
    }

    private void Move(int delta)
    {
        int from = _frames.SelectedIndex, to = from + delta;
        if (from < 0 || to < 0 || to >= Sheet.Selected.Count) return;
        (Sheet.Selected[from], Sheet.Selected[to]) = (Sheet.Selected[to], Sheet.Selected[from]); Sheet.Refresh(); _frames.SelectedIndex = to;
    }

    private void Preview()
    {
        if (_previewAnimation is { } animation)
        {
            int duration = animation.Times.Sum(), t = _tick % Math.Max(1, duration), index = 0;
            while (index < animation.Times.Count - 1 && t >= animation.Times[index]) t -= animation.Times[index++];
            _preview.ShowColours(Draft.Look.Pictures[animation.Frames[index]], Draft.Look.FrameWidth, Draft.Look.FrameHeight);
            _playStatus.Text = $"{animation.Name} · frame {index + 1}/{animation.Frames.Count}";
        }
        else if (Sheet.Selected.Count > 0)
        {
            int index = _tick / Ticks % Sheet.Selected.Count; var r = Sheet.Selected[index];
            int w = Sheet.Selected.Max(p => p.Width), h = Sheet.Selected.Max(p => p.Height);
            var pixels = new uint[w * h]; var crop = Draft.Crop(r);
            for (int y = 0; y < r.Height; y++) Array.Copy(crop, y * r.Width, pixels, y * w, r.Width);
            _preview.ShowColours(pixels, w, h); _playStatus.Text = $"Frame {index + 1}/{Sheet.Selected.Count} · {60.0 / Ticks:0.#} fps";
        }
        else { _preview.ShowColours(new uint[16 * 16], 16, 16); _playStatus.Text = "Select frames on the sheet to preview them."; }
    }

    private string AddAnimation()
    {
        var keys = _poses.SelectedItems?.Cast<ListBoxItem>().Select(item => _poseKeys[_poses.Items.IndexOf(item)]).ToArray() ?? Array.Empty<string>();
        if (_binding.SelectedIndex == 1 && keys.Length == 0) return "Select the native poses that should use this animation.";
        string problem = Draft.Add(Sheet.Selected, _name.Text, Ticks, _binding.SelectedIndex == 1 ? keys : Array.Empty<string>(), _binding.SelectedIndex == 0);
        if (problem != null) return problem;
        var added = Draft.Look.Animations.Last(); _added.Add(added);
        _animations.Items.Add($"{added.Name} · {added.Frames.Count} frames");
        Sheet.Selected.Clear(); Sheet.Refresh(); _animations.SelectedIndex = _added.Count - 1;
        _name.Text = "Animation " + (Draft.Added + 1);
        if (_binding.SelectedIndex == 0) _binding.SelectedIndex = _poseKeys.Count > 0 ? 1 : 2;
        _status.Text = $"Added {added.Name}. Select frames for another animation, or Apply animations.";
        return null;
    }
}
