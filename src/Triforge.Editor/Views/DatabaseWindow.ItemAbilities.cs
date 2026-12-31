using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    private static readonly string[] AllyAbilityNames = ["Close strike", "Heavy blow", "Spark shot", "Frost burst", "Heal a friend"];

    private static ComboBox PartChoice(string id, IEnumerable<string> names, int index, Action<int> change)
    {
        var box = new ComboBox { Name = id, ItemsSource = names.ToArray(), SelectedIndex = index, HorizontalAlignment = HorizontalAlignment.Stretch };
        box.SelectionChanged += (_, _) => { if (box.SelectedIndex >= 0) change(box.SelectedIndex); };
        return box;
    }

    private static void FlairPart(Panel panel, ItemFlair flair, ItemPalette palette, bool weapon, Action changed)
    {
        var preview = new ItemFlairPreview(flair, palette) { Name = "WeaponEffectsPreview", Height = 96 };
        var labels = new Grid { ColumnDefinitions = new ColumnDefinitions("*,*") };
        labels.Children.Add(new TextBlock { Text = "On use", HorizontalAlignment = HorizontalAlignment.Center });
        var impactLabel = new TextBlock { Text = "On impact", HorizontalAlignment = HorizontalAlignment.Center };
        Grid.SetColumn(impactLabel, 1); labels.Children.Add(impactLabel);
        panel.Children.Add(labels);
        panel.Children.Add(preview);
        var replay = new Button { Name = "ReplayWeaponEffects", Content = "Replay effects" };
        replay.Click += (_, _) => preview.Replay();
        panel.Children.Add(replay);
        var elements = ItemEffectArt.All;
        panel.Children.Add(RowOf("Element colors", PartChoice("FlairElement", elements.Select(e => e.Name),
            Array.FindIndex(elements, e => e.Id == flair.Element), i => { flair.Element = elements[i].Id; preview.Replay(); changed(); })));
        var shapes = Enum.GetNames<ItemBurst>();
        panel.Children.Add(RowOf("On use", PartChoice("FlairRelease", shapes, (int)flair.Release, i => { flair.Release = (ItemBurst)i; preview.Replay(); changed(); })));
        panel.Children.Add(RowOf("On impact", PartChoice("FlairImpact", shapes, (int)flair.Impact, i => { flair.Impact = (ItemBurst)i; preview.Replay(); changed(); })));
        Number(panel, "FlairRadius", "Radius (px)", flair.Radius, 6, 36, v => { flair.Radius = v; preview.Replay(); });
        Number(panel, "FlairFrames", "Duration (frames)", flair.Frames, 6, 48, v => { flair.Frames = v; preview.Replay(); });
        if (weapon) Number(panel, "Afterimages", "Swing afterimages", flair.Afterimages, 0, 6, v => flair.Afterimages = v);
        panel.Children.Add(EventWindow.Note("On use appears at Link’s hand. Impact appears at a melee hit, a cast endpoint, or where a game projectile ends."));
    }

    private void SummonPart(Panel panel, ItemSummon ally, Action changed)
    {
        var options = _sprites.All.Concat(_sprites.Variants).Where(s => s.Kind == ActorKind.Enemy && Enum.IsDefined((EnemyId)s.Id))
            .OrderBy(s => s.Name, StringComparer.CurrentCultureIgnoreCase).ToArray();
        int index = Array.FindIndex(options, s => s.Id == ally.Monster && s.Variant == ally.Variant);
        var figure = new StackPanel { MinHeight = 40 };
        var name = new TextBox { Name = "SummonName", Text = ally.Name, MaxLength = 24, Watermark = "Creature name" };
        name.TextChanged += (_, _) => { ally.Name = name.Text ?? ""; changed(); };
        void ShowMonster(SpriteEntry s)
        {
            figure.Children.Clear();
            var host = new StackPanel();
            figure.Children.Add(host);
            _ = EnemyThumbnail(s, host, forCard: false);
        }
        var choose = PartChoice("SummonMonster", options.Select(s => s.Variant == 0 ? s.Name : s.Name + " · project variant"), index, i =>
        {
            var s = options[i];
            if (string.IsNullOrWhiteSpace(ally.Name) || index >= 0 && ally.Name == options[index].Name) name.Text = s.Name;
            (ally.Monster, ally.Variant, index) = (s.Id, s.Variant, i);
            ShowMonster(s);
            changed();
        });
        choose.PlaceholderText = "Saved creature unavailable · choose a replacement";
        if (index >= 0) ShowMonster(options[index]);
        panel.Children.Add(RowOf("Creature", choose));
        panel.Children.Add(figure);
        panel.Children.Add(RowOf("Ally name", name));
        panel.Children.Add(RowOf("Ability", PartChoice("SummonAbility", AllyAbilityNames,
            (int)ally.Ability, i => { ally.Ability = (AllyAbility)i; changed(); })));
        Number(panel, "AllyHealth", "Health (hearts)", ally.Hearts, 1, 20, v => ally.Hearts = v);
        Number(panel, "AllyHover", "Hover height (px)", ally.Hover, 0, 20, v => ally.Hover = v);
        Number(panel, "AllyPower", "Hit or healing power", ally.Power, 1, 32, v => ally.Power = v);
        Number(panel, "AllyRest", "Attack recovery (frames)", ally.Rest, 12, 600, v => ally.Rest = v);
        panel.Children.Add(RowOf("Dismiss ally", PartChoice("SummonDismiss", new[] { "Use this item again", "Switch to another item" },
            ally.WhileEquipped ? 1 : 0, i => ally.WhileEquipped = i == 1)));
        panel.Children.Add(EventWindow.Note("Your ally follows Link through doors. Choose “Switch to another item” to keep it fighting while you swing or cast again."));
    }
}

internal sealed class ItemFlairPreview : Control
{
    private readonly ItemFlair _flair;
    private readonly ItemPalette _palette;
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(1000.0 / 30) };
    private int _age;
    internal ItemFlairPreview(ItemFlair flair, ItemPalette palette)
    {
        (_flair, _palette) = (flair, palette);
        _timer.Tick += (_, _) => { _age = (_age + 2) % (flair.Frames + 14); InvalidateVisual(); };
        AttachedToVisualTree += (_, _) => _timer.Start();
        DetachedFromVisualTree += (_, _) => _timer.Stop();
    }
    internal void Replay() { _age = 0; InvalidateVisual(); }
    public override void Render(DrawingContext ctx)
    {
        ctx.FillRectangle(Ui.Bg, new Rect(Bounds.Size));
        double scale = Math.Min(Bounds.Height / 76, Bounds.Width / 162);
        void Draw(ItemBurst style, double x)
        {
            _flair.Draw(style, _age, 0, 0, (x0, y0, x1, y1, width, color, alpha) =>
            {
                var brush = new SolidColorBrush(ItemEffectPreview.ColorOf(_palette?.Map(color) ?? color), alpha);
                ctx.DrawLine(new Pen(brush, Math.Max(1, width * scale)),
                    new Point(x + x0 * scale, Bounds.Height / 2 + y0 * scale), new Point(x + x1 * scale, Bounds.Height / 2 + y1 * scale));
            });
        }
        Draw(_flair.Release, Bounds.Width * 0.25);
        Draw(_flair.Impact, Bounds.Width * 0.75);
    }
}
