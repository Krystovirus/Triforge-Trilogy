using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    // Use fresh controls for each variant. The Stats page owns its own numeric fields.
    private Control EnemyTuning(SpriteEntry s, Action refresh)
    {
        var reset = new Button { Name = "EnemyReset", Content = "Reset stats and drops", Classes = { "pill" } };
        ToolTip.SetTip(reset, "Restore the game's stats and prize pack. Keep this variant's name, colours and animations.");
        var note = new TextBlock { Foreground = Ui.Muted, FontSize = 12, TextWrapping = TextWrapping.Wrap };
        var items = new WrapPanel();
        bool filling = false;

        void UpdateSummary()
        {
            reset.IsEnabled = s.Health != s.OriginalHealth || s.Speed != 100 || s.Size != 100
                || s.Damage != s.OriginalDamage || s.Prize != s.OriginalPrize;
            note.Text = s.Health == 255 ? "255 HP makes this enemy invincible." : "Speed affects ground movement. Size scales the picture and hitbox.";
        }

        void Change(Action edit)
        {
            if (filling || _spr != s || _jBusy) return;
            NumbersBefore();
            edit();
            ShowNumbers();
            SprMark();
            UpdateSummary();
            refresh();
        }

        var stats = new WrapPanel();
        NumericUpDown Field(string name, string label, int min, int max, int step, Func<int> get, Action<int> set)
        {
            var box = new NumericUpDown
            {
                Name = name, Minimum = min, Maximum = max, Increment = step, FormatString = "0",
                Value = Math.Clamp(get(), min, max), Width = 120, FontSize = 13
            };
            ToolTip.SetTip(box, $"{label} ({min}–{max})");
            box.ValueChanged += (_, _) =>
            {
                if (box.Value is not decimal value) return;
                int n = (int)Math.Clamp(decimal.Round(value), min, max);
                if (n != get()) Change(() => set(n));
            };
            box.LostFocus += (_, _) => { if (box.Value == null) box.Value = Math.Clamp(get(), min, max); };
            stats.Children.Add(new StackPanel
            {
                Margin = new Thickness(0, 0, 10, 4), Spacing = 4,
                Children = { new TextBlock { Text = label, FontSize = 13 }, box }
            });
            return box;
        }

        var health = Field("EnemyHealth", "Hit points", 0, 255, 1, () => s.Health, v => s.Health = v);
        var speed = Field("EnemySpeed", "Speed (%)", 25, 250, 5, () => s.Speed, v => s.Speed = v);
        var size = Field("EnemySize", "Size (%)", 25, 400, 5, () => s.Size, v => s.Size = v);

        var damage = new ComboBox
        {
            Name = "EnemyDamage", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = Enumerable.Range(0, 10).Select(g =>
                $"{g} · {Hearts(Triforge.ZeldaGame.Sprite.GamePlayerDamage(g, 0))} in green mail").ToArray(),
            SelectedIndex = Math.Clamp(s.Damage, 0, 9)
        };
        damage.SelectionChanged += (_, _) =>
        {
            if (damage.SelectedIndex >= 0 && damage.SelectedIndex != s.Damage)
                Change(() => s.Damage = damage.SelectedIndex);
        };

        var prize = new ComboBox
        {
            Name = "EnemyPrize", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = Enumerable.Range(0, 8).Select(p => p == 0 ? "No drops" :
                $"Pack {p} · {kPackNames[p - 1]} · {ChanceWords(PackChance(p - 1))}").ToArray(),
            SelectedIndex = Math.Clamp(s.Prize, 0, 7)
        };
        void ShowPack()
        {
            items.Children.Clear();
            items.IsVisible = s.Prize is >= 1 and <= 7;
            if (!items.IsVisible) return;
            for (int i = 0; i < 8; i++)
            {
                int id = _sprites.PrizePacks[(s.Prize - 1) * 8 + i];
                var picture = new Panel { Width = 26, Height = 26 };
                SpritePicture(id, picture, 22);
                var tile = new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(6),
                    Margin = new Thickness(0, 0, 4, 4), Padding = new Thickness(3), Child = picture };
                ToolTip.SetTip(tile, $"{i + 1} · {SpriteName(id)}");
                items.Children.Add(tile);
            }
        }
        prize.SelectionChanged += (_, _) =>
        {
            if (prize.SelectedIndex >= 0 && prize.SelectedIndex != s.Prize)
                Change(() => { s.Prize = prize.SelectedIndex; ShowPack(); });
        };
        reset.Click += (_, _) =>
        {
            Checkpoint();
            Change(() =>
            {
                filling = true;
                try
                {
                    health.Value = s.Health = s.OriginalHealth;
                    speed.Value = s.Speed = 100;
                    size.Value = s.Size = 100;
                    damage.SelectedIndex = s.Damage = s.OriginalDamage;
                    prize.SelectedIndex = s.Prize = s.OriginalPrize;
                    ShowPack();
                }
                finally { filling = false; }
            });
            Checkpoint();
        };
        UpdateSummary();
        ShowPack();
        return DetailCard("Stats and drops", null, new StackPanel
        {
            Spacing = 8, Children =
            {
                stats, note, RowOf("Contact", damage), RowOf("Prize pack", prize), items, reset
            }
        });
    }
}
