using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EnemyStudioTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        void Check(bool ok, string name)
        {
            if (!ok) throw new InvalidOperationException("Enemy Studio: " + name);
            log("PASS Enemy Studio " + name);
        }
        void Settle(int steps = 8)
        {
            for (int i = 0; i < steps; i++) Pump(Task.Delay(25));
        }

        const int octorok = 0x08, health = 20;
        int variant = 0;
        bool keep = false;
        w.TestDatabaseWindow = win =>
        {
            win.Show(); Settle(20);
            var model = win.SpritesModel;
            SpriteEntry Original() => model.All.Single(s => s.Id == octorok);
            SpriteEntry Copy() => model.Variants.Single(s => s.Variant == variant);
            Check(model.Variants.Count == 0 && !Original().Changed, keep ? "Cancel restored original" : "clean fixture");
            int initial = Original().Health;
            win.ShowCategory("Enemies"); Settle();
            Pump(win.ChooseSprite(Original())); Settle();
            var button = win.GetVisualDescendants().OfType<Button>().Single(b => b.Name == "OpenEnemyStudio");
            button.BringIntoView(); Settle();
            var point = button.TranslatePoint(new Point(button.Bounds.Width / 2, button.Bounds.Height / 2), win).Value;
            win.MouseDown(point, MouseButton.Left);
            win.MouseUp(point, MouseButton.Left);
            Control Panel() => win.GetVisualDescendants().OfType<Control>().FirstOrDefault(c => c.Name == "EnemyStudioPanel" && c.IsEffectivelyVisible);
            for (int i = 0; i < 60 && Panel() == null; i++) Settle(2);
            Check(Panel() != null && model.Variants.Count == 1, "opens the new variant in the studio");
            variant = model.Variants.Single().Variant;
            Check(Copy().Id == octorok && Copy().Health == initial && Copy().Name != Original().Name, "copies Octorok");
            var hp = Panel().GetVisualDescendants().OfType<NumericUpDown>().Single(c => c.Name == "EnemyHealth");
            hp.Value = health; Settle(); win.Checkpoint();
            Check(Copy().Health == health && !Original().Changed, "health changes only on the copy");
            if (!keep) { win.Close(); return; }


            Pump(win.Undo()); Settle();
            Check(Copy().Health == initial && !Original().Changed, "undo keeps the copy");
            Pump(win.Redo()); Settle();
            Check(Copy().Health == health && !Original().Changed, "redo preserves original");
            Pump(win.ChooseSprite(Copy())); Settle();
            win.TestDetailTab("Enemy Studio"); Settle();
            T Field<T>(string name) where T : Control =>
                Panel().GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
            Field<NumericUpDown>("EnemySpeed").Value = 150;
            Field<NumericUpDown>("EnemySize").Value = 175;
            Field<ComboBox>("EnemyDamage").SelectedIndex = 3;
            Field<ComboBox>("EnemyPrize").SelectedIndex = 4;
            win.TestOwnColour(3, 0x7c00); Settle(); win.Checkpoint();
            bool Tuned() => Copy() is { Speed: 150, Size: 175, Damage: 3, Prize: 4, Health: health } && Copy().Colors?[2] == 0x7c00;
            Check(Tuned() && !Original().Changed, "combat, palette and prize pack isolated");
            var ai = Field<ComboBox>("EnemyBehaviorDonor");
            var donor = ai.Items.Cast<string>().ToList().FindIndex(name => name == "Stalfos");
            Check(donor > 0, "native behavior list offers Stalfos");
            ai.SelectedIndex = donor; Settle(); win.Checkpoint();
            Check(Copy().BehaviorType == (int)Triforge.Api.EnemyId.Stalfos && Copy().Id == octorok && Tuned(), "behavior donor is independent of appearance and stats");
            Snap(win, Path.Combine(folder, "enemy-native-behavior.png"));
            Pump(win.Undo()); Settle();
            Check(Copy().BehaviorType == null && Tuned(), "undo native AI donor");
            Pump(win.Redo()); Settle();
            Check(Copy().BehaviorType == (int)Triforge.Api.EnemyId.Stalfos && Tuned(), "redo native AI donor");
            Check(model.All.Where(s => s.Kind == Triforge.Api.ActorKind.Enemy)
                .All(s => Triforge.Api.SpriteVariant.CanBorrowBehavior((Triforge.Api.SpriteId)s.Id,(Triforge.Api.SpriteId)Triforge.Api.EnemyId.Stalfos)),
                "every ordinary enemy in database can use Stalfos behavior");
            Check(Triforge.Api.SpriteVariant.CanBorrowBehavior(Triforge.Api.SpriteId.Raven,Triforge.Api.SpriteId.Buzzblob)
                && Triforge.Api.SpriteVariant.CanBorrowBehavior(Triforge.Api.SpriteId.Raven,Triforge.Api.SpriteId.Wizzrobe),
                "non-soldier appearance and expanded native donor choices");
            Pump(win.ChooseSprite(Copy())); Settle(); win.TestDetailTab("Enemy Studio"); Settle();
            Field<NumericUpDown>("MaterialOpacity").Value=55;
            Field<NumericUpDown>("MaterialHue").Value=120;
            Field<ComboBox>("MaterialEffect").SelectedIndex=(int)Triforge.Api.EntityPixelEffect.Spectral;
            Settle();win.Checkpoint();
            Check(Copy().Material is {Opacity:55,Hue:120,Effect:Triforge.Api.EntityPixelEffect.Spectral} && Original().Material==null,"material edits only the variant");
            Pump(win.Undo());Settle();
            Check(Copy().Material is {Opacity:55,Hue:120,Effect:Triforge.Api.EntityPixelEffect.None},"material effect undo");
            Pump(win.Redo());Settle();
            Check(Copy().Material?.Effect==Triforge.Api.EntityPixelEffect.Spectral,"material effect redo");
            Pump(win.ChooseSprite(Copy()));Settle();win.TestDetailTab("Enemy Studio");Settle();
            Field<NumericUpDown>("MaterialOpacity").BringIntoView();Settle();
            Snap(win,Path.Combine(folder,"entity-material.png"));
            Snap(win, Path.Combine(folder, "enemy-studio.png"));
            Field<CheckBox>("Trait_fire").IsChecked = true; Settle();
            Field<CheckBox>("Trait_charging").IsChecked = true; Settle();
            Check(Copy().Traits.SequenceEqual(new[]{"fire","charging"}) && !Original().Traits.Any(), "traits only affect the variant");
            Field<CheckBox>("Trait_shielded").BringIntoView(); Settle();
            Snap(win, Path.Combine(folder, "enemy-traits.png"));
            Pump(win.Undo()); Settle();
            Check(Copy().Traits.SequenceEqual(new[]{"fire"}), "undo one trait");
            Pump(win.Redo()); Settle();
            Check(Copy().Traits.Length == 2, "redo one trait");
            Pump(win.ChooseSprite(Copy())); Settle();
            win.TestDetailTab("Enemy Studio"); Settle();
            Field<Button>("EnemyReset").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
            Check(Copy().Health == initial && Copy().Speed == 100 && Copy().Size == 100 &&
                Copy().Prize == Original().Prize && Copy().Damage == Original().Damage && Copy().Colors?[2] == 0x7c00, "reset keeps palette");
            Pump(win.Undo()); Settle();
            Check(Tuned(), "undo reset in one step");
            Pump(win.ChooseSprite(Copy())); Settle();
            win.TestDetailTab("Enemy Studio"); Settle();
            void Press(Button b) => b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            T Tool<T>(string id) where T : Control =>
                win.PaletteDialog.GetVisualDescendants().OfType<T>().Single(c => c.Name == "Palette" + id);
            void OpenAdjust()
            {
                Press(Field<Button>("AdjustSpritePalette"));
                Settle();
                Check(win.PaletteDialog != null, "open palette tools");
            }
            var prior = Copy().Colors.ToArray();
            OpenAdjust();
            Tool<Slider>("Hue").Value = 120;
            Tool<Slider>("Saturation").Value = -20;
            Tool<Slider>("Contrast").Value = 15;
            Settle();
            Check(Tool<Button>("Apply").IsEnabled && prior.SequenceEqual(Copy().Colors), "live draft isolated");
            Snap(win.PaletteDialog, Path.Combine(folder, "adjust.png"));
            Press(Tool<Button>("Cancel")); Settle();
            Check(prior.SequenceEqual(Copy().Colors), "cancel palette");
            OpenAdjust();
            Tool<Slider>("Hue").Value = 120;
            Press(Tool<Button>("Apply")); Settle();
            Check(Copy().Colors[2] == 31 && !Original().Changed, "blue rotated to red");
            Pump(win.Undo()); Settle();
            Check(prior.SequenceEqual(Copy().Colors), "one step palette undo");
            Pump(win.ChooseSprite(Copy())); Settle();
            win.TestDetailTab("Enemy Studio"); Settle();
            OpenAdjust();
            var chip = Tool<Border>("Source2");
            var at = chip.TranslatePoint(new Point(10, 10), win.PaletteDialog).Value;
            win.PaletteDialog.MouseDown(at, MouseButton.Left);
            win.PaletteDialog.MouseUp(at, MouseButton.Left); Settle();
            Check(Tool<ComboBox>("Mode").SelectedIndex == 1, "swatch opens fuzzy replace");
            Tool<TextBox>("Target").Text = "invalid"; Settle();
            Check(!Tool<Button>("Apply").IsEnabled, "reject invalid target");
            Tool<TextBox>("Target").Text = "#00FF00";
            Tool<Slider>("Tolerance").Value = 22; Settle();
            Snap(win.PaletteDialog, Path.Combine(folder, "replace.png"));
            Press(Tool<Button>("Apply")); Settle();
            Check(Copy().Colors[2] == 992 && !Original().Changed, "fuzzy replacement isolated");
            Pump(win.Undo()); Settle();
            Check(prior.SequenceEqual(Copy().Colors), "undo fuzzy replacement");
            Check(DatabaseWindow.PaletteReplace(25, 31, 992, 0, true) == 25 &&
                DatabaseWindow.PaletteReplace(25, 31, 992, 15, true) == 25 * 32 &&
                DatabaseWindow.PaletteReplace(25, 31, 992, 15, false) == 992, "tolerance and shading");

            Pump(win.ChooseSprite(Copy())); Settle();
            win.TestDetailTab("Enemy Studio"); Settle();
            Field<Button>("OpenEnemyStudio").RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
            Field<NumericUpDown>("EnemyHealth").Value = 7;
            win.TestOwnColour(3, 0x001f); Settle(); win.Checkpoint();
            var other = model.Variants.Single(v => v.Variant != variant);
            Check(other.Health == 7 && other.Colors?[2] == 0x001f && Tuned() && !Original().Changed, "two independent copies");
            win.ShowCategory("Colours"); win.TestPalette("kPalette_MainSpr"); win.TestColourIndex(0); Settle();
            var shared = win.Palette.Colors.ToArray();
            int row = DatabaseWindow.RowLength(win.Palette);
            foreach (bool whole in new[] { false, true })
            {
                var label = whole ? "Adjust whole palette..." : "Adjust row...";
                Press(win.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == label));
                Settle();
                Tool<Slider>("Brightness").Value = 100; Settle();
                Press(Tool<Button>("Apply")); Settle();
                int count = whole ? shared.Length : row;
                Check(win.Palette.Colors.Take(count).All(c => GameSheets.Snes(c) == 32767) &&
                    win.Palette.Colors.Skip(count).SequenceEqual(shared.Skip(count)), label);
                Pump(win.Undo()); Settle();
                Check(shared.SequenceEqual(win.Palette.Colors), "undo " + label);
            }
            win.Accept();
        };
        try
        {
            Pump(w.EditDatabase()); Settle();
            keep = true;
            Pump(w.EditDatabase()); Settle();
        }
        finally { w.TestDatabaseWindow = null; }

        Check(w.Save(), "saved");
        var path = Path.Combine(Path.GetDirectoryName(assets), "zelda3_database.json");
        var db = GameDatabase.FromJson(File.ReadAllText(path));
        Check(db.Variants?.GetValueOrDefault(variant.ToString()) is { Base: octorok, BehaviorType: (int)Triforge.Api.EnemyId.Stalfos, Health: health, Speed: 150, Size: 175, Damage: 3, Prize: 4 } stored && stored.Colors?[2] == 0x7c00, "reopened variant");
        Check(db.Variants[variant.ToString()].MakeVariant().Traits.Select(x=>x.FullId).SequenceEqual(new[]{"fire","charging"}),
            "reloaded game variant has both behavior traits in order");
        Check(db.Variants[variant.ToString()].Material is {Opacity:55,Hue:120,Effect:Triforge.Api.EntityPixelEffect.Spectral},"material persists on disk");
        Check(db.Variants.Count == 2 && db.Variants.Values.Any(v => v.Health == 7 && v.Colors?[2] == 0x001f && v.BehaviorType == (int)Triforge.Api.EnemyId.Stalfos), "second copy saved");
        Check(!db.Sprites.ContainsKey(GameDatabase.Key(octorok)), "no base sprite override on disk");
    }
}
