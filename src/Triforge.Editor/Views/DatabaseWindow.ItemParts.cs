using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    private static readonly (ToolWork Work, string Name)[] GroundActions =
    {
        (ToolWork.Grass, "Cut grass"), (ToolWork.Bushes, "Cut bushes"), (ToolWork.Pots, "Break pots"),
        (ToolWork.Rocks, "Break small rocks"), (ToolWork.BigRocks, "Break big rocks"), (ToolWork.RockPiles, "Break rock piles"),
        (ToolWork.Pegs, "Drive pegs"), (ToolWork.CrackedWalls, "Open cracked walls"), (ToolWork.Dig, "Dig"),
        (ToolWork.Shake, "Shake trees and shelves"), (ToolWork.Switches, "Activate switches"),
        (ToolWork.LightTorches, "Light torches"), (ToolWork.PutOutTorches, "Extinguish torches"),
    };

    private static readonly string[] PartSpriteNames = ["Potion", "Shield", "Hammer", "Net", "Sword", "Medallion", "Flute"];

    private static uint[] PartSprite(int choice)
    {
        var (item, level, fallback) = choice switch
        {
            0 => (Game.Items[ItemId.Bottle], (int)BottleContent.RedPotion, "flowers"),
            1 => (Game.Items[Equipment.Shield], 1, "light"),
            2 => (Game.Items[ItemId.Hammer], 1, "stone"),
            3 => (Game.Items[ItemId.BugNet], 1, "grass"),
            4 => (Game.Items[Equipment.Sword], 1, "lightning"),
            5 => (Game.Items[ItemId.Ether], 1, "light"),
            6 => (Game.Items[ItemId.Flute], 2, "grass"),
            _ => throw new ArgumentOutOfRangeException(nameof(choice)),
        };
        var pixels = item.IconAt(level, fromGameData: true).GetPixels();
        return pixels.Any(c => c >> 24 != 0) ? pixels : ItemEffectArt.Frame(ItemEffectArt.Find(fallback), CastPicture.Element, 0);
    }

    private Control RecipeGameSprite(GameSprites.OwnItem item)
    {
        var choices = new ComboBox { Name = "PartGameSprite", PlaceholderText = "Choose game artwork…",
            ItemsSource = PartSpriteNames };
        var use = new Button { Name = "UseRecipeSprite", Content = "Use this sprite", IsEnabled = false };
        choices.SelectionChanged += (_, _) => use.IsEnabled = choices.SelectedIndex >= 0;
        use.Click += async (_, _) =>
        {
            int index = choices.SelectedIndex;
            if (index < 0) return;
            use.IsEnabled = false;
            try
            {
                var pixels = await GameEngine.Run(() => PartSprite(index));
                if (_sprites.More.OwnItems.Contains(item) && IsVisible) await ApplyItemIcon(item, pixels);
            }
            finally { use.IsEnabled = true; }
        };
        return new WrapPanel { ItemSpacing = 6, LineSpacing = 4, Children = { choices, use } };
    }

    private void RecipePartSettings(Panel panel, GameSprites.OwnItem item, RecipePart part, Action changed, Action weaponChanged)
    {
        var p = item.Parts;
        switch (part)
        {
            case RecipePart.Weapon:
                var strokes = Enum.GetValues<ItemStroke>().Where(s => s != ItemStroke.None).ToArray();
                var motion = new ComboBox { Name = "PartStroke", ItemsSource = strokes, SelectedItem = p.Stroke };
                motion.SelectionChanged += (_, _) => { if (motion.SelectedItem is ItemStroke selected) { p.Stroke = selected; changed(); } };
                panel.Children.Add(RowOf("Motion", motion));
                var follow=new ComboBox{Name="PartFollowUp",ItemsSource=Enum.GetValues<ItemStroke>(),SelectedItem=p.FollowUp};
                follow.SelectionChanged+=(_,_)=>{if(follow.SelectedItem is ItemStroke v){p.FollowUp=v;changed();}};
                panel.Children.Add(RowOf("Second strike",follow));
                var finish=new ComboBox{Name="PartFinisher",ItemsSource=Enum.GetValues<ItemStroke>(),SelectedItem=p.Finisher};
                finish.SelectionChanged+=(_,_)=>{if(finish.SelectedItem is ItemStroke v){p.Finisher=v;changed();}};
                panel.Children.Add(RowOf("Finisher",finish));
                Number(panel,"ComboPace","Chain point (%)",p.ComboPace,40,100,v=>p.ComboPace=v);
                panel.Children.Add(EventWindow.Note("One use plays the authored strike sequence. Chain point controls when the next motion begins (100% finishes each stroke). Each uses your selected weapon art, reach and power."));
                Number(panel, "StrokeReach", "Reach (px)", p.StrokeReach, 12, 80, v => { p.StrokeReach = v; changed(); });
                Number(panel, "StrokePower", "Power (%)", p.StrokePower, 0, 400, v => p.StrokePower = v);
                panel.Children.Add(Flag("PartDeflect", "Deflect incoming shots", p.Deflect, v => { p.Deflect = v; weaponChanged(); }));
                panel.Children.Add(Flag("PartWieldIcon", "Use inventory artwork for the weapon", p.WieldIcon, v => p.WieldIcon = v));
                if (item.Does == "effect" && item.Effect?.Shape == ItemCast.Hook)
                    panel.Children.Add(EventWindow.Note("The stroke follows the grapple when the player’s hands are free."));
                break;
            case RecipePart.Combat:
                panel.Children.Add(Flag("PartDeflect", "Deflect incoming shots during the stroke", p.Deflect, v => { p.Deflect = v; weaponChanged(); }));
                break;
            case RecipePart.Tool:
                Number(panel, "GatherRadius", "Radius (px)", p.GatherRadius, 1, 64, v => { p.GatherRadius = v; changed(); });
                break;
            case RecipePart.Terrain:
                Number(panel, "WorkRadius", "Radius ahead (px)", p.WorkRadius, 2, 24, v => p.WorkRadius = v);
                var flags = new WrapPanel { ItemSpacing = 12, LineSpacing = 3 };
                foreach (var (work, label) in GroundActions)
                    flags.Children.Add(Flag("PartGround" + work, label, p.Terrain.HasFlag(work), v =>
                    {
                        p.Terrain = v ? p.Terrain | work : p.Terrain & ~work;
                        changed();
                    }));
                panel.Children.Add(flags);
                break;
            case RecipePart.Practical:
                Number(panel, "Hearts", "Restore hearts", p.Hearts, 0, 20, v => { p.Hearts = v; changed(); });
                Number(panel, "RestoreMagic", "Restore magic", p.Magic, 0, 128, v => { p.Magic = v; changed(); });
                break;
            case RecipePart.Summon:
                SummonPart(panel, p.Summon, changed);
                break;
            case RecipePart.Effects:
                FlairPart(panel, p.Flair, item.Palette, p.Stroke != ItemStroke.None, changed);
                break;
        }
    }

    private static TextBlock PartHeading(string value) => new() { Text = value, FontSize = 16, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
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
