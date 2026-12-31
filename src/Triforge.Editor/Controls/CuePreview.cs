using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Triforge.Editor.Views;

namespace Triforge.Editor.Controls;

/// <summary>Preview a cue's frame timing inside the command editor.</summary>
internal sealed class CuePreview : StackPanel
{
    private readonly Image _image = new() { Name = "CuePreviewImage", Stretch = Stretch.Uniform };
    private readonly TextBlock _status = new() { TextWrapping = TextWrapping.Wrap };
    private readonly Button _play = new() { Name = "CuePreviewPlay", Content = "Play preview" };
    private readonly Button _next = new() { Name = "CuePreviewNext", Content = "Next frame" };
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(1 / 60.0) };
    private (IImage Image, int Frames)[] _clip = [];
    private int _step, _remaining;

    internal CuePreview()
    {
        Spacing = 8;
        RenderOptions.SetBitmapInterpolationMode(_image, BitmapInterpolationMode.None);
        Children.Add(new Border { Background = Ui.MapBack, Height = 130, Padding = new Thickness(8), Child = _image });
        Children.Add(_status);
        Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6, Children = { _play, _next } });
        _play.Click += (_, _) => { if (_timer.IsEnabled) Stop(); else { _timer.Start(); _play.Content = "Pause"; } };
        _next.Click += (_, _) => { Stop(); Advance(); };
        _timer.Tick += (_, _) => { if (--_remaining <= 0) Advance(); };
        DetachedFromVisualTree += (_, _) => Stop();
        Set([], "Choose an animation to preview it.");
    }

    internal void Set(IEnumerable<(IImage Image, int Frames)> frames, string empty = "No pictures available for this animation.")
    {
        Stop();
        // Consecutive copies of one native frame are one step with a longer hold.
        var clip = new List<(IImage Image, int Frames)>();
        foreach (var frame in frames)
        {
            if (clip.Count > 0 && ReferenceEquals(clip[^1].Image, frame.Image))
                clip[^1] = (frame.Image, clip[^1].Frames + frame.Frames);
            else clip.Add(frame);
        }
        _clip = clip.ToArray();
        _step = 0;
        _play.IsEnabled = _next.IsEnabled = _clip.Length > 1;
        if (_clip.Length > 0) ShowFrame();
        else { _image.Source = null; _status.Text = empty; }
    }

    private void Stop() { _timer.Stop(); _play.Content = "Play preview"; }

    private void Advance()
    {
        if (_clip.Length < 2) return;
        _step = (_step + 1) % _clip.Length;
        ShowFrame();
    }

    private void ShowFrame()
    {
        var frame = _clip[_step];
        _image.Source = frame.Image;
        _remaining = Math.Max(1, frame.Frames);
        _status.Text = $"Frame {_step + 1} of {_clip.Length} · hold {_remaining} game frames";
    }
}
