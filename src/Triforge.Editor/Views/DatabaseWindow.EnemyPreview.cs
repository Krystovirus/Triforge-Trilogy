using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    // Both sides use the same timeline and zoom. Changing size must not auto-fit each enemy independently.
    private Control EnemyComparison(SpriteEntry s)
    {
        var frames = _frames;
        if (frames.Count == 0)
            return new TextBlock { Text = "The game has no standalone picture for this enemy.", Foreground = Ui.Muted };
        var timeline = _sprites.Timeline(s.Id);
        bool recorded = timeline.Where(i => i >= 0).Distinct().Take(2).Count() == 2;
        int extent = frames.Max(f => Math.Max(f.Width, f.Height));
        var row = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*"), ColumnSpacing = 8 };

        (PixelCanvas Image, Viewbox Box, TextBlock Caption) PanelFor(int col, string title)
        {
            var image = new PixelCanvas { ShowGrid = false, Zoom = 1, IsHitTestVisible = false };
            var box = new Viewbox { Child = image, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            var label = new TextBlock { Text = title, FontSize = 13, Foreground = col == 0 ? Ui.Muted : Ui.Gold, HorizontalAlignment = HorizontalAlignment.Center };
            var panel = new StackPanel { Spacing = 4, Children =
            {
                new Border { Height = 112, Background = Ui.MapBack, CornerRadius = new CornerRadius(10), Child = box },
                label
            }};
            Grid.SetColumn(panel, col);
            row.Children.Add(panel);
            return (image, box, label);
        }

        var original = PanelFor(0, "Base art · 100%");
        var variant = PanelFor(1, "");
        var clock = new System.Diagnostics.Stopwatch();
        FramePicture last = null;
        uint[] lastPicture = null;
        int[] lastColors = null;
        int lastSize = -1;
        Triforge.Api.EntityMaterial lastMaterial=null; int lastPhase=-1;
        int index = 0;

        void Refresh()
        {
            int tick = (int)(clock.ElapsedMilliseconds * 60 / 1000);
            int next = recorded ? timeline[tick % timeline.Length] : tick / 8 % frames.Count;
            if (next >= 0 && next < frames.Count) index = next;
            var frame = frames[index];
            var look = s.Look;
            uint[] picture = EnemyLookFrame(look, frame, tick);
            var material=s.Material;
            int phase=material?.Phase(tick)??0;
            bool materialChanged=material!=lastMaterial||phase!=lastPhase;
            if (last == frame && lastPicture == picture && lastColors == s.Colors && lastSize == s.Size && !materialChanged) return;
            if (last != frame) original.Image.ShowColours(frame.Draw(SheetNow), frame.Width, frame.Height);
            int width = picture == null ? frame.Width : look.FrameWidth;
            int height = picture == null ? frame.Height : look.FrameHeight;
            if (last != frame || lastPicture != picture || lastColors != s.Colors || materialChanged)
            {
                var pixels = picture ?? frame.WithColours(frame.MainPalette, s.Colors).Draw(SheetNow);
                if(material is {IsNeutral:false})pixels=material.PreviewPixels(pixels,tick);
                variant.Image.ShowColours(pixels, width, height);
            }
            double scale = Math.Clamp(s.Size / 100.0, 0.25, 4);
            int ownExtent = look == null ? extent : Math.Max(extent, Math.Max(look.FrameWidth, look.FrameHeight));
            double zoom = Math.Min(5, 104 / Math.Max(1, Math.Max(extent, ownExtent * scale)));
            original.Box.Width = frame.Width * zoom;
            original.Box.Height = frame.Height * zoom;
            variant.Box.Width = width * zoom * scale;
            variant.Box.Height = height * zoom * scale;
            variant.Caption.Text = $"Variant · {s.Size}%";
            (last, lastPicture, lastColors, lastSize) = (frame, picture, s.Colors, s.Size);
            (lastMaterial,lastPhase)=(material,phase);
        }

        var timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1.0 / 30) };
        timer.Tick += (_, _) => Refresh();
        row.AttachedToVisualTree += (_, _) => { clock.Start(); Refresh(); timer.Start(); };
        row.DetachedFromVisualTree += (_, _) => { timer.Stop(); clock.Stop(); };
        return row;
    }

    // Match DatabaseLook.Draw, including an explicitly unmapped pose falling back to sheet art.
    private static uint[] EnemyLookFrame(LookModel look, FramePicture frame, int tick)
    {
        if (look == null || look.Pictures.Count == 0) return null;
        string name = frame == null ? look.Otherwise : look.Shows.GetValueOrDefault($"{frame.Graphics}:{frame.Direction}", look.Otherwise);
        if (string.IsNullOrEmpty(name)) return null;
        var animation = look.Animations.LastOrDefault(a => a.Name == name);
        if (animation == null || animation.Frames.Count == 0) return null;
        int Duration(int i) => i < animation.Times.Count ? Math.Max(1, animation.Times[i]) : 8;
        long period = 0;
        for (int i = 0; i < animation.Frames.Count; i++) period += Duration(i);
        long time = tick % period;
        for (int i = 0; i < animation.Frames.Count; i++)
        {
            time -= Duration(i);
            if (time < 0) return look.Pictures.ElementAtOrDefault(animation.Frames[i]);
        }
        return null;
    }
}
