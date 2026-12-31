using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    internal Action<EventWindow> TestItemParts;
    internal Task PendingItemParts { get; private set; } = Task.CompletedTask;

    private enum PartGroup { Practical, Combat, Terrain, Tool, Weapon }
    private static readonly string[] PartActions =
        { "Restore hearts or magic", "Deflect incoming shots", "Work the ground", "Gather nearby pickups", "Swing a weapon" };
    private static readonly (ToolWork Work, string Name)[] GroundActions =
    {
        (ToolWork.Grass, "Cut grass"), (ToolWork.Bushes, "Cut bushes"), (ToolWork.Pots, "Break pots"),
        (ToolWork.Rocks, "Break small rocks"), (ToolWork.BigRocks, "Break big rocks"), (ToolWork.RockPiles, "Break rock piles"),
        (ToolWork.Pegs, "Drive pegs"), (ToolWork.CrackedWalls, "Open cracked walls"), (ToolWork.Dig, "Dig"),
        (ToolWork.Shake, "Shake trees and shelves"), (ToolWork.Switches, "Activate switches"),
        (ToolWork.LightTorches, "Light torches"), (ToolWork.PutOutTorches, "Extinguish torches"),
    };

    private static string PartsSummary(ItemParts parts)
    {
        var names = new List<string>();
        if (parts.Stroke != ItemStroke.None) names.Add(parts.Deflect ? $"{parts.Stroke} and deflect" : parts.Stroke.ToString());
        if (parts.Terrain != 0) names.Add(string.Join(", ", GroundActions.Where(a => parts.Terrain.HasFlag(a.Work)).Select(a => a.Name)));
        if (parts.GatherRadius > 0) names.Add("Gather pickups");
        if (parts.Hearts > 0) names.Add("Restore hearts");
        if (parts.Magic > 0) names.Add("Restore magic");
        return string.Join(" · ", names);
    }

    private Control ItemPartsCard(GameSprites.OwnItem item)
    {
        bool has = item.Parts?.Any == true;
        var edit = new Button { Name = "EditItemParts", Content = has ? "Edit item parts…" : "Add item parts…", Classes = { "gold" } };
        edit.Click += async (_, _) =>
        {
            edit.IsEnabled = false;
            try { await (PendingItemParts = EditParts(item)); }
            finally { edit.IsEnabled = true; }
        };
        return DetailCard("Item parts", has ? PartsSummary(item.Parts) : "Combine weapon strokes, terrain work, gathering and recovery on the same item.", edit);
    }

    private sealed record PartSprite(uint[] Pixels, bool FromGame);

    private static PartSprite[] PartSprites()
    {
        static PartSprite Read(Item item, int level, string element)
        {
            uint[] pixels = item.IconAt(level, fromGameData: true).GetPixels();
            return pixels.Any(c => c >> 24 != 0) ? new(pixels, true) :
                new(ItemEffectArt.Frame(ItemEffectArt.Find(element), CastPicture.Element, 0), false);
        }
        return new[] {
            Read(Game.Items[ItemId.Bottle], (int)BottleContent.RedPotion, "flowers"),
            Read(Game.Items[Equipment.Shield], 1, "light"),
            Read(Game.Items[ItemId.Hammer], 1, "stone"),
            Read(Game.Items[ItemId.BugNet], 1, "grass"),
            Read(Game.Items[Equipment.Sword], 1, "lightning"),
        };
    }

    private async Task EditParts(GameSprites.OwnItem item)
    {
        var draft = item.Parts?.ForPlay() ?? new ItemParts();
        var sprites = await GameEngine.Run(PartSprites);
        var icons = sprites.Select(s => ItemEffectPreview.Texture(s.Pixels, 16, 16)).ToArray();
        PartGroup art = draft.Stroke != ItemStroke.None ? PartGroup.Weapon : draft.Terrain != 0 ? PartGroup.Terrain :
            draft.GatherRadius != 0 ? PartGroup.Tool : PartGroup.Practical;
        // (a picture of the game is put in the project only when its author asks for it: a project may be shared)
        bool useArt = !sprites[(int)art].FromGame && string.IsNullOrEmpty(item.Icon) && string.IsNullOrEmpty(item.Does);
        bool recover = draft.Hearts > 0 || draft.Magic > 0, ground = draft.Terrain != 0;
        try
        {
            var window = new EventWindow($"{OwnItemName(item)} · Item parts",
                "Add the parts you want to use together when Link presses the item button.", Build)
                { Width = 890, Height = 690, MinWidth = 690, MinHeight = 470, AcceptLabel = "Use parts" };
            if (TestItemParts != null) TestItemParts(window); else await window.ShowDialog(this);
            if (!window.Ok) return;
            if (useArt && draft.Any)
            {
                try { item.Icon = WriteItemIcon(sprites[(int)art].Pixels); }
                catch (Exception e) { await Dialogs.Ask(this, "Could not save the inventory sprite", e.Message, "OK"); return; }
            }
            item.Parts = draft.Any ? draft.Copy() : null;
            if (item.Parts == null && string.IsNullOrEmpty(item.Does)) item.Magic = 0;
            Checkpoint();
            ShowItems();
        }
        finally { foreach (var icon in icons) icon.Dispose(); }

        Control Build(EventWindow win)
        {
            var choices = new StackPanel { Spacing = 6 };
            var active = new StackPanel { Spacing = 12 };
            var sections = new Dictionary<PartGroup, Control>();
            var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("0.88*,1.12*"), ColumnSpacing = 18, Margin = new Thickness(18, 0, 18, 8) };
            layout.Children.Add(new ScrollViewer { Content = choices });
            var scroll = new ScrollViewer { Content = active };
            Grid.SetColumn(scroll, 1); layout.Children.Add(scroll);
            choices.Children.Add(PartHeading("Available parts"));
            foreach (PartGroup group in Enum.GetValues<PartGroup>())
            {
                bool added = group switch
                {
                    PartGroup.Practical => recover, PartGroup.Combat => draft.Deflect && draft.Stroke != ItemStroke.None,
                    PartGroup.Terrain => ground, PartGroup.Tool => draft.GatherRadius > 0, _ => draft.Stroke != ItemStroke.None,
                };
                var label = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                label.Children.Add(new TextBlock { Text = group.ToString(), FontWeight = FontWeight.SemiBold });
                label.Children.Add(new TextBlock { Text = PartActions[(int)group], TextWrapping = TextWrapping.Wrap, FontSize = 12 });
                var content = new DockPanel();
                var mark = new TextBlock { Text = added ? "✓" : "+", Foreground = added ? Ui.Ok : Ui.Cream, VerticalAlignment = VerticalAlignment.Center, FontSize = 18 };
                DockPanel.SetDock(mark, Dock.Right); content.Children.Add(mark);
                content.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 9, Children = { Icon(group), label } });
                var add = new Button { Name = "AddItemPart" + group, Content = content, HorizontalAlignment = HorizontalAlignment.Stretch,
                    HorizontalContentAlignment = HorizontalAlignment.Stretch };
                ToolTip.SetTip(add, added ? "Show this part" : "Add this part");
                add.Click += (_, _) =>
                {
                    if (added) { sections[group == PartGroup.Combat ? PartGroup.Weapon : group].BringIntoView(); return; }
                    switch (group)
                    {
                        case PartGroup.Practical: recover = true; draft.Hearts = 1; break;
                        case PartGroup.Combat:
                            if (draft.Stroke == ItemStroke.None) draft.Stroke = ItemStroke.Slash;
                            draft.Deflect = true;
                            break;
                        case PartGroup.Terrain: ground = true; draft.Terrain = ToolWork.Grass | ToolWork.Bushes; break;
                        case PartGroup.Tool: draft.GatherRadius = 28; break;
                        case PartGroup.Weapon: draft.Stroke = ItemStroke.Thrust; break;
                    }
                    art = group;
                    win.Rebuild();
                };
                choices.Children.Add(add);
            }
            var useSprite = new CheckBox { Name = "UsePartGameSprite",
                Content = sprites[(int)art].FromGame ? "Use this game sprite in the inventory" : "Use this elemental sprite in the inventory", IsChecked = useArt };
            useSprite.IsCheckedChanged += (_, _) => useArt = useSprite.IsChecked == true;
            var artChoice = new ComboBox { Name = "PartGameSprite", ItemsSource = new[] { "Potion", "Shield", "Hammer", "Net", "Sword" }, SelectedIndex = (int)art };
            artChoice.SelectionChanged += (_, _) =>
            {
                if (artChoice.SelectedIndex < 0 || artChoice.SelectedIndex == (int)art) return;
                art = (PartGroup)artChoice.SelectedIndex; useArt = !sprites[(int)art].FromGame || useArt; win.Rebuild();
            };
            choices.Children.Add(PartHeading("Inventory sprite"));
            choices.Children.Add(new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { Icon(art), artChoice } });
            choices.Children.Add(useSprite);
            active.Children.Add(PartHeading("On use"));
            if (!string.IsNullOrEmpty(item.Does)) active.Children.Add(EventWindow.Note("Use action: " + OwnDoesWords(item)));
            if (!draft.Any && !ground && !recover) active.Children.Add(EventWindow.Note("Choose a part to add it to this item."));

            if (draft.Stroke != ItemStroke.None)
            {
                var panel = Section(PartGroup.Weapon, "Weapon stroke", "Stroke", () => { draft.Stroke = ItemStroke.None; draft.Deflect = false; });
                var strokes = Enum.GetValues<ItemStroke>().Where(s => s != ItemStroke.None).ToArray();
                var stroke = new ComboBox { Name = "PartStroke", ItemsSource = strokes, SelectedItem = draft.Stroke };
                stroke.SelectionChanged += (_, _) => { if (stroke.SelectedItem is ItemStroke s) draft.Stroke = s; };
                panel.Children.Add(RowOf("Motion", stroke));
                Number(panel, "StrokeReach", "Reach (px)", draft.StrokeReach, 12, 80, x => draft.StrokeReach = x);
                Number(panel, "StrokePower", "Power (%)", draft.StrokePower, 0, 400, x => draft.StrokePower = x);
                var deflect = Flag("PartDeflect", "Deflect incoming shots", draft.Deflect, x => { draft.Deflect = x; win.Rebuild(); });
                panel.Children.Add(deflect);
                panel.Children.Add(Flag("PartWieldIcon", "Use inventory artwork for the weapon", draft.WieldIcon, x => draft.WieldIcon = x));
                panel.Children.Add(EventWindow.Note("The game supplies the sword, hammer for Slam, and hook for Lash. Edit palette on the item to recolor it."));
                if (item.Does == "effect" && item.Effect?.Shape == ItemCast.Hook)
                    panel.Children.Add(EventWindow.Note("The stroke follows the grapple when Link’s hands are free."));
            }
            if (ground)
            {
                var panel = Section(PartGroup.Terrain, "Terrain work", "Terrain", () => { ground = false; draft.Terrain = 0; });
                Number(panel, "WorkRadius", "Radius ahead (px)", draft.WorkRadius, 2, 24, x => draft.WorkRadius = x);
                var flags = new WrapPanel { ItemSpacing = 12, LineSpacing = 1 };
                foreach (var (work, label) in GroundActions)
                    flags.Children.Add(Flag("PartGround" + work, label, draft.Terrain.HasFlag(work), x => draft.Terrain = x ? draft.Terrain | work : draft.Terrain & ~work));
                panel.Children.Add(flags);
            }
            if (draft.GatherRadius > 0)
            {
                var panel = Section(PartGroup.Tool, "Gather loose pickups", "Gather", () => draft.GatherRadius = 0);
                Number(panel, "GatherRadius", "Radius around Link (px)", draft.GatherRadius, 1, 64, x => draft.GatherRadius = x);
            }
            if (recover)
            {
                var panel = Section(PartGroup.Practical, "Recovery", "Recovery", () => { recover = false; draft.Hearts = draft.Magic = 0; });
                Number(panel, "Hearts", "Hearts restored", draft.Hearts, 0, 20, x => draft.Hearts = x);
                Number(panel, "RestoreMagic", "Magic restored", draft.Magic, 0, 128, x => draft.Magic = x);
            }
            return layout;

            Image Icon(PartGroup group)
            {
                var image = new Image { Source = icons[(int)group], Width = 38, Height = 38 };
                RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);
                return image;
            }
            StackPanel Section(PartGroup group, string title, string id, Action remove)
            {
                var button = new Button { Name = "RemovePart" + id, Content = "Remove", FontSize = 11, Padding = new Thickness(6, 2) };
                button.Click += (_, _) => { remove(); win.Rebuild(); };
                var panel = new StackPanel { Spacing = 4 };
                var row = new DockPanel();
                DockPanel.SetDock(button, Dock.Right); row.Children.Add(button); row.Children.Add(PartHeading(title));
                panel.Children.Add(row);
                var card = new Border { Background = Ui.Island, CornerRadius = new CornerRadius(6), Padding = new Thickness(9), Child = panel };
                active.Children.Add(card);
                sections.Add(group, card);
                return panel;
            }
        }
    }

    private static TextBlock PartHeading(string value) => new() { Text = value, FontSize = 16, FontWeight = FontWeight.SemiBold };
    private static CheckBox Flag(string name, string title, bool value, Action<bool> set)
    {
        var check = new CheckBox { Name = name, Content = title, IsChecked = value, MinHeight = 23 };
        check.IsCheckedChanged += (_, _) => set(check.IsChecked == true);
        return check;
    }
    private static void Number(Panel panel, string name, string label, int value, int min, int max, Action<int> set)
    {
        var input = new NumericUpDown { Name = "Part" + name, Minimum = min, Maximum = max, Value = value, Increment = 1, FormatString = "0", Width = 132, HorizontalAlignment = HorizontalAlignment.Left };
        input.ValueChanged += (_, _) => { if (input.Value is decimal d) set((int)Math.Clamp(d, min, max)); };
        panel.Children.Add(RowOf(label, input));
    }
}
