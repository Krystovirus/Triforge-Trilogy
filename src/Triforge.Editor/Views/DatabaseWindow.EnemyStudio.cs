using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Engine;
using Triforge.Editor.Controls;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    private async Task EnemyThumbnail(SpriteEntry s, Panel host, bool forCard = true)
    {
        var frames = await _sprites.Frames(s.Id);
        if (forCard && (!_enemyCards.TryGetValue(s, out var card) || card.Art != host)) return;
        var frame = frames.FirstOrDefault(f => f.Width > 0 && f.Height > 0);
        var picture = EnemyLookFrame(s.Look, frame, 0);
        if (frame == null && picture == null)
        {
            if (!forCard)
            {
                host.Children.Clear();
                host.Children.Add(EventWindow.Note("This creature has no standalone picture in the project. Its summon appears as a magic wisp."));
                return;
            }
            SpritePicture(s.Id, host, 48);
            return;
        }
        int width = picture == null ? frame.Width : s.Look.FrameWidth;
        int height = picture == null ? frame.Height : s.Look.FrameHeight;
        var image = new PixelCanvas { ShowGrid = false, Zoom = 1, IsHitTestVisible = false };
        image.ShowColours(picture ?? frame.WithColours(frame.MainPalette, s.Colors).Draw(SheetNow), width, height);
        host.Children.Clear();
        host.Children.Add(new Viewbox { Child = image, Width = 40, Height = 40 });
    }

    private Control EnemyStudioPage(SpriteEntry s, Button duplicate, Button remove)
    {
        var source = _sprites.All.First(x => x.Id == s.Id);
        var actions = new WrapPanel();
        foreach (var control in new Control[] { NameCard(s), duplicate, remove })
        {
            control.Margin = new Thickness(0, 0, 8, 4);
            actions.Children.Add(control);
        }
        var summary = new TextBlock { Foreground = Ui.Muted, FontSize = 13, TextWrapping = TextWrapping.Wrap };
        void Refresh()
        {
            summary.Text = $"Variant of {source.Name} · Changes affect every placement of this variant. Duplicate for a different version, then place it from Enemies.";
            ToolTip.SetTip(duplicate, "Create a separate variant. Existing placements keep their current enemy.");
            ToolTip.SetTip(remove, $"Remove this variant. Its map placements revert to {source.Name}.");
            if (_enemyCards.TryGetValue(s, out var card)) card.Health.Text = HealthWords(s, true) + " · own";
        }
        Refresh();
        return new StackPanel
        {
            Name = "EnemyStudioPanel", Spacing = 10,
            Children =
            {
                actions, summary, EnemyComparison(s), EnemyTuning(s, Refresh), EnemyTraits(s, Refresh),
                DetailCard("Palette", "Use Look for custom pictures and animations", OwnColours(s))
            }
        };
    }
}
