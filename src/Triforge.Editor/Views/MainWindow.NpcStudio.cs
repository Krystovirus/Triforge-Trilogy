using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private bool _npcStudio;
    private string _npcSearch = "";
    private int _npcRole;

    // Roles come from the live pages, so older projects work without migration.
    internal static string NpcRole(ScriptEvent e)
    {
        if (e.Id <= 0) return null;
        if (e.Pages.Any(p => p.Commands.Any(c => c.Op == "shop"))) return "Shopkeeper";
        if (e.Pages.Any(p => p.Commands.Any(c => c.Op == "inn"))) return "Innkeeper";
        if (e.Name == "Resident" || e.Pages.Any(p => p.Sprite >= 0 && p.Sprite != (int)SpriteId.PurpleChest && !p.GameBehavior &&
            p.Trigger != EventTrigger.Scene && (p.Trigger == EventTrigger.Action ||
                p.Commands.Any(c => c.Op is "text" or "message")))) return "Villager";
        return null;
    }

    private string NpcHome(ScriptEvent e)
    {
        if (e.Map?.StartsWith("room:") == true && int.TryParse(e.Map.AsSpan(5),
            System.Globalization.NumberStyles.HexNumber, null, out int room) && _places?.Room(room) is { } home)
            return home.Name;
        return StoryMap(e.Map)?.Name ?? e.Map;
    }

    private Control NpcRoster(List<ScriptEvent> events, Action<int> pick)
    {
        var cards = new WrapPanel { Margin = new Thickness(8) };
        foreach (var e in events)
        {
            var role = NpcRole(e);
            if (role == null) continue;
            var home = NpcHome(e);
            var speech = e.Pages.SelectMany(p => p.Commands).FirstOrDefault(c => c.Op is "text" or "shop" or "inn");
            var panel = new StackPanel { Width = 192, Spacing = 6 };
            var title = new StackPanel { Spacing = 4, VerticalAlignment = VerticalAlignment.Center };
            TextBlock Line(string s, IBrush color) => new() { Text = s, Foreground = color, FontSize = 13,
                TextWrapping = TextWrapping.Wrap, MaxLines = 2, TextTrimming = TextTrimming.CharacterEllipsis };
            title.Children.Add(Line(EventTitle(e), Ui.Cream));
            title.Children.Add(Line($"{role}  ·  #{e.Id}", Ui.Gold));
            if (VoiceOf(e) is { } voice) title.Children.Add(Line(voice.Name, Ui.Ok));
            int sprite = e.Pages.FirstOrDefault(p => p.Sprite >= 0)?.Sprite ?? -1;
            var head = new DockPanel();
            if (sprite >= 0) head.Children.Add(Docked(SpritePictureControl(sprite), Dock.Left));
            head.Children.Add(title);
            panel.Children.Add(head);
            panel.Children.Add(Line($"{home}  ·  {e.X}, {e.Y}", Ui.Muted));
            if (speech != null) panel.Children.Add(Line(!string.IsNullOrWhiteSpace(speech.T) ? speech.T : EventCommands.Describe(speech, _book, Word), Ui.Cream));
            var card = new Button { Name = $"NpcCard{e.Id}", Content = panel, Margin = new Thickness(4),
                Background = e.Id == _storyId ? Ui.Sel : Ui.Island, Padding = new Thickness(12), Height = 176 };
            card.Click += (_, _) => pick(e.Id);
            cards.Children.Add(card);
        }
        return cards.Children.Count == 0 ? Empty(_npcRole != 0 || _npcSearch.Length > 0 ? "No matching NPCs. Try a different name or clear the filters." : "Place a villager or shopkeeper on the current map.") :
            new ScrollViewer { Content = cards };
    }

    private void ShopFields(StackPanel card, EventCommand c, Action<int, int> set)
    {
        var stock = new StackPanel { Spacing = 6 };
        var second = new CheckBox { Name = "ShopSecond", Content = "Sell a second item", IsChecked = c.Arg(3) >= 0 };
        int savedPrice = c.Arg(3) < 0 ? 20 : c.Arg(3);
        var options = Choices(ParamKind.Receipt);
        void Ware(int slot, StackPanel owner)
        {
            var choices = options.ToList();
            if (choices.All(o => o.Item1 != c.Arg(slot))) choices.Insert(0, (c.Arg(slot), $"Item {c.Arg(slot)}"));
            var item = new ComboBox { Name = $"ShopItem{slot}", ItemsSource = choices.Select(o => o.Item2).ToArray(),
                SelectedIndex = choices.FindIndex(o => o.Item1 == c.Arg(slot)), HorizontalAlignment = HorizontalAlignment.Stretch };
            item.SelectionChanged += (_, _) => { if (item.SelectedIndex >= 0) set(slot, choices[item.SelectedIndex].Item1); };
            var price = new NumericUpDown { Name = $"ShopPrice{slot}", Minimum = 0, Maximum = 9999, Increment = 1,
                Value = slot == 0 ? c.Arg(1) : savedPrice, FormatString = "0", Width = 116 };
            price.ValueChanged += (_, _) =>
            {
                if (price.Value is not decimal v) return;
                if (slot == 2) savedPrice = (int)v;
                set(slot + 1, (int)v);
            };
            owner.Children.Add(new TextBlock { Text = "Item and price in rupees", Foreground = Ui.Muted });
            owner.Children.Add(new DockPanel { Children = { Docked(price, Dock.Right), item } });
        }
        Ware(0, card);
        Ware(2, stock);
        stock.IsVisible = second.IsChecked == true;
        second.IsCheckedChanged += (_, _) =>
        {
            stock.IsVisible = second.IsChecked == true;
            set(3, stock.IsVisible ? savedPrice : -1);
        };
        card.Children.Add(second);
        card.Children.Add(stock);
    }
}
