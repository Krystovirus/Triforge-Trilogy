using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void AuthorItemTrial(MainWindow w, string folder, int windId, int otherId, Action<bool, string> check)
    {
        static T Visible<T>(Window window, string name) where T : Control =>
            window.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        static void Click(Button b) { b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Pump(Task.Delay(65)); }
        static void Tap(Window owner, Control control)
        {
            var point = control.TranslatePoint(new Point(control.Bounds.Width / 2, control.Bounds.Height / 2), owner).Value;
            owner.MouseDown(point, MouseButton.Left); owner.MouseUp(point, MouseButton.Left); Pump(Task.Delay(65));
        }
        var bank = w.SpritesModel.ItemArt;
        var pixels = bank.Hook.GetPixels();
        int source = pixels.Where(c => c >> 24 != 0).GroupBy(ItemPalette.Word).OrderByDescending(g => g.Count()).First().Key;
        int grip = bank.HookGrip.GetPixels().Where(c => c != 0 && Recolor.Red(c) > Recolor.Green(c) + 50)
            .GroupBy(ItemPalette.Word).OrderByDescending(g => g.Count()).First().Key;
        var stub = Path.Combine(folder, "trial-host"); Directory.CreateDirectory(stub);
        File.WriteAllText(Path.Combine(stub, OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge"), "");
        string oldGame = MainWindow.GameFolderOverride, oldRoot = MainWindow.TestRootOverride;
        MainWindow.GameFolderOverride = stub; MainWindow.TestRootOverride = Path.Combine(folder, "item-trial");
        System.Diagnostics.ProcessStartInfo launch = null;
        w.TestStart = info => launch = info;
        try
        {
            w.TestDatabaseWindow = db =>
            {
                db.Show(); db.TestSelectOwnItem(windId); Pump(Task.Delay(90));
                db.TestItemPalette = win =>
                {
                    win.Show(); Pump(Task.Delay(90));
                    check((string)Visible<ComboBox>(win, "ItemPaletteView").SelectedItem == "Hook and chain",
                        "the Wind Grapple opens onto its own hook and chain colors");
                    Click(Visible<Button>(win, "ItemSource" + source));
                    var hex = Visible<TextBox>(win, "ItemPaletteHex");
                    hex.Text = "oops"; Pump(Task.Delay(45));
                    check(win.TestOk() != null, "an unfinished color entry keeps the palette editor open");
                    hex.Text = "#FF00FF"; Pump(Task.Delay(70));
                    Click(Visible<Button>(win, "ItemSource" + grip));
                    hex.Text = "#00FFFF"; Pump(Task.Delay(50));
                    Snap(win, Path.Combine(folder, "wind-palette.png"));
                    check(win.TestOk() == null, "a chosen sprite swatch accepts a new color");
                };
                Click(Visible<Button>(db, "EditItemPalette"));
                var wind = w.SpritesModel.More.OwnItems.Single(i => i.Id == windId);
                var palette = wind.Palette;
                var tinted = palette.Apply(bank.Hook).GetPixels();
                check(palette.Colors.Count == 2 && palette.Colors[source] == 0x7c1f && palette.Colors[grip] == 0x7fe0 &&
                    pixels.SequenceEqual(bank.Hook.GetPixels()) && tinted.Where((_, i) => pixels[i] != 0 && ItemPalette.Word(pixels[i]) == source).All(c => c == 0xffff00ff) &&
                    tinted.Where((_, i) => pixels[i] == 0 || ItemPalette.Word(pixels[i]) != source).SequenceEqual(pixels.Where(c => c == 0 || ItemPalette.Word(c) != source)),
                    "the swatch recolors only matching pixels and retains transparency, silhouette and original art");
                db.TestItemPalette = win =>
                {
                    win.Show(); Pump(Task.Delay(45));
                    Click(Visible<Button>(win, "ResetItemPalette")); win.TestCancel();
                };
                Click(Visible<Button>(db, "EditItemPalette"));
                check(wind.Palette.Colors[source] == 0x7c1f, "canceling a palette reset preserves the applied colors");
                foreach (int id in new[] { otherId, windId })
                {
                    var name = w.SpritesModel.More.OwnItems.Single(i => i.Id == id).Name;
                    var row = db.GetVisualDescendants().OfType<TextBlock>().Single(t => t.IsEffectivelyVisible && t.Text == name + "  ●");
                    Tap(db, row);
                    check(Visible<TextBox>(db, "InventoryItemName").Text == name, $"clicking the inventory row selects {name}");
                    Tap(db, Visible<Button>(db, "TryInventoryItem")); Pump(db.PendingItemTrial);
                    check(launch?.ArgumentList.Contains("--TF_TESTITEM=" + id) == true && db.IsVisible &&
                        launch.ArgumentList.Any(a => a.StartsWith("--TF_TESTHERE=m:")), $"Try this item launches the selected item {id} on the open map and leaves the database open");
                }
                var data = GameDatabase.Read(launch.ArgumentList[3]);
                check(data.OwnItems.Single(i => i.Id == windId).Palette.Colors[source] == 0x7c1f &&
                    GameDatabase.Read(w.DataPath).OwnItems?.FirstOrDefault(i => i.Id == windId)?.Palette == null,
                    "a trial includes the unsaved palette and item data in its own copy");
                Snap(db, Path.Combine(folder, "try-this-item.png"));
                db.Accept();
            };
            Pump(w.EditDatabase("Items", 0));
            w.TestDatabaseWindow = db =>
            {
                db.Show(); db.TestSelectOwnItem(windId); Pump(Task.Delay(70));
                var wind = w.SpritesModel.More.OwnItems.Single(i => i.Id == windId);
                bool HasSavedChanges() => GameDatabase.Read(w.DataPath).OwnItems?.FirstOrDefault(i => i.Id == windId)?.Parts?.GatherRadius > 0;
                void Play(Window owner)
                {
                    launch = null;
                    Tap(owner, Visible<Button>(owner, "TryInventoryItem")); Pump(db.PendingItemTrial);
                    if (launch?.ArgumentList.Contains("--TF_TESTITEM=" + windId) != true) throw new InvalidOperationException("The selected recipe did not launch.");
                }
                GameDatabase.OwnItemData TrialItem() => GameDatabase.Read(launch.ArgumentList[3]).OwnItems.Single(i => i.Id == windId);
                Click(Visible<Button>(db, "AddRecipePart")); Click(Visible<Button>(db, "AddItemPartTool"));
                Visible<NumericUpDown>(db, "PartGatherRadius").Value = 41;
                Play(db);
                var staged = TrialItem();
                check(staged is { Effect.Shape: ItemCast.Hook, Parts.GatherRadius: 41, Magic: 3 } && staged.Palette.Colors[source] == 0x7c1f
                    && string.IsNullOrEmpty(staged.Icon) && string.IsNullOrEmpty(wind.Icon) && !HasSavedChanges(),
                    "Try whole item carries the unsaved part, original grapple, palette and cost without baking its automatic game artwork");
                check(Visible<NumericUpDown>(db, "PartGatherRadius").Value == 41 && db.IsEnabled,
                    "the item stays open on the same editable part after the game starts");
                Snap(db, Path.Combine(folder, "on-use-whole-item.png"));
                db.Width = db.MinWidth; db.Height = db.MinHeight; Pump(Task.Delay(120));
                var button = Visible<Button>(db, "TryInventoryItem");
                var input = Visible<NumericUpDown>(db, "PartGatherRadius");
                var buttonAt = button.TranslatePoint(new Point(button.Bounds.Width, button.Bounds.Height), db).Value;
                var inputAt = input.TranslatePoint(new Point(input.Bounds.Width, input.Bounds.Height), db).Value;
                check(buttonAt.X <= db.ClientSize.Width && buttonAt.Y < inputAt.Y && inputAt.X <= db.ClientSize.Width && inputAt.Y <= db.ClientSize.Height,
                    "at the minimum window size the current part and whole-item playtest fit together");
                var cost = Visible<NumericUpDown>(db, "InventoryMagicCost");
                var list = cost.GetVisualAncestors().OfType<ScrollViewer>().First();
                var costEnd = cost.TranslatePoint(new Point(cost.Bounds.Width, 0), list).Value;
                check(costEnd.X <= list.Bounds.Width, "all magic cost controls fit inside the narrow parts list");
                Snap(db, Path.Combine(folder, "on-use-compact.png"));
                db.Width = 1480; db.Height = 900; Pump(Task.Delay(70));

                Click(Visible<Button>(db, "RecipeAction"));
                Visible<NumericUpDown>(db, "EffectDamage").Value = 7;
                Play(db);
                check(TrialItem() is { Effect.Damage: 7, Parts.GatherRadius: 41 } && Visible<NumericUpDown>(db, "EffectDamage").Value == 7,
                    "editing the cast inline and retrying immediately tests it with the other part");
                db.TestEffectDesigner = win =>
                {
                    win.Show(); Pump(Task.Delay(65));
                    Visible<NumericUpDown>(win, "EffectDamage").Value = 11;
                    Play(win);
                    check(TrialItem() is { Effect.Damage: 11, Parts.GatherRadius: 41 } && wind.Effect.Damage == 7,
                        "the expanded cast editor can play its private changes with the complete item before accepting");
                    win.TestCancel();
                };
                Click(Visible<Button>(db, "DesignItemEffect"));
                check(wind.Effect.Damage == 7, "canceling the expanded editor after a test preserves the inline draft");
                Visible<ComboBox>(db, "InventoryItemAction").SelectedItem = "Run event commands"; Pump(Task.Delay(70));
                int commons = w.BookModel.Common.Count;
                w.TestPickCommand = () => "wait";
                w.TestCommandWindow = settings => settings.TestOk();
                w.TestInventoryCommandsWindow = win =>
                {
                    win.Show(); Pump(Task.Delay(60));
                    Click(Visible<Button>(win, "AddEventCommand"));
                    Play(win);
                    var trial = TrialItem();
                    var command = EventBook.Beside(launch.ArgumentList[3]).Common.Single(e => e.Id == trial.Common).Commands.Single();
                    check(trial.Does == "common" && trial.Parts.GatherRadius == 41 && command.Op == "wait" && w.BookModel.Common.Count == commons,
                        "testing unaccepted use commands runs them alongside the item's other parts without assigning a shared event");
                    win.TestCancel();
                };
                Click(Visible<Button>(db, "EditInventoryBehavior"));
                foreach (string part in new[] { "Tool", "Practical", "Combat", "Terrain" })
                {
                    Click(Visible<Button>(db, "NewInventoryItem"));
                    Click(Visible<Button>(db, "AddItemPart" + part));
                    var standalone = w.SpritesModel.More.OwnItems.Last();
                    check(standalone.Parts?.Any == true && string.IsNullOrEmpty(standalone.Icon),
                        $"a new standalone {part} behavior does not automatically import game artwork");
                }
                Click(Visible<Button>(db, "NewInventoryItem"));
                var freshItem = w.SpritesModel.More.OwnItems.Last();
                Click(Visible<Button>(db, "ItemAppearance"));
                string art = Path.Combine(folder, "picked-before-behavior.png");
                Controls.Png.Write(art, bank.Hook.GetPixels(), 16, 16);
                db.TestOwnIcon = art;
                Click(Visible<Button>(db, "ImportInventoryIcon")); db.TestOwnIcon = null;
                string picked = freshItem.Icon;
                Click(Visible<Button>(db, "AddRecipePart")); Click(Visible<Button>(db, "AddItemPartPractical"));
                Click(Visible<Button>(db, "AddRecipePart")); Click(Visible<Button>(db, "AddRecipeGameAction"));
                check(freshItem is { Does: "arrow", Parts.Hearts: 1 } && freshItem.Icon == picked && Controls.Png.Read(picked).Px.SequenceEqual(bank.Hook.GetPixels()),
                    "choosing artwork first preserves it through both the first behavior and a later native action");
                db.Close();
            };
            Pump(w.EditDatabase("Items", 0));
            var original = w.SpritesModel.More.OwnItems.Single(i => i.Id == windId);
            check(original is { Does: "effect", Effect.Damage: 0, Parts: null } && original.Palette.Colors[source] == 0x7c1f,
                "canceling the item editor after several trials restores the complete original item");
        }
        finally
        {
            w.TestDatabaseWindow = null; w.TestInventoryCommandsWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null; w.TestStart = null; MainWindow.GameFolderOverride = oldGame; MainWindow.TestRootOverride = oldRoot;
        }
    }

    private static void CheckPracticeInventory(int first, int last, Action<Buttons> frame, Action<int> frames, Action<string> capture,
        List<(bool, string)> results)
    {
        int Equipped() => (Game.Items.Mods.Equipped as ProjectItems.Item)?.Number ?? -1;
        Array.Clear(g_ram, 0xf340, 20); // Empty native item page, as in an authored practice field.
        Hud.Hud_SearchForEquippedItem();
        bool granted = ProjectItems.EquipForTest(last);
        results.Add((granted && Equipped() == last && ProjectItems.Has(first) && Game.Link.Magic == 128,
            "the practice grant equips the requested item and makes the other project items available"));
        results.Add((!ProjectItems.EquipForTest(-1) && Equipped() == last, "a missing practice item preserves the equipped item"));
        frame(Buttons.None); frame(Buttons.Start); frames(80);
        bool open = main_module_index == 0x0e && overworld_map_state == 4;
        capture("practice-item-menu");
        frame(Buttons.Right); frame(Buttons.None);
        bool wraps = Equipped() == first;
        frame(Buttons.Left); frame(Buttons.None);
        bool back = Equipped() == last;
        frame(Buttons.Right); frame(Buttons.None); frame(Buttons.Start); frames(80);
        results.Add((open && wraps && back && Equipped() == first && Game.World.IsPlaying,
            $"with only custom items, Start opens the menu, Right and Left wrap between items, and Start returns with the new selection (open {open}, right {wraps}, left {back}, equipped {Equipped()})"));
        Game.Items[ItemId.Lamp].Level = 1;
        frame(Buttons.Start); frames(80);
        frame(Buttons.Down); frame(Buttons.None);
        bool secondRow = Equipped() == last;
        frame(Buttons.Up); frame(Buttons.None);
        frame(Buttons.Left); frame(Buttons.None);
        bool native = Game.Items.Mods.Equipped == null && hud_cur_item == (byte)ItemId.Lamp;
        frame(Buttons.Right); frame(Buttons.None); frame(Buttons.Start); frames(80);
        results.Add((secondRow && native && Equipped() == first && Game.World.IsPlaying,
            "the same controls reach the second custom row and switch between a native lamp and project items"));
        Game.Items[ItemId.Lamp].Level = 0;
    }

    private static void CheckArrowPalette(List<(bool, string)> results, Action<Buttons> frame)
    {
        var item = new ProjectItems.Item { Does = "arrow", Palette = new ItemPalette { Colors = { [1] = 2 } } };
        string state = $"module {main_module_index:X2}/{submodule_index:X2}, player {link_player_handler_state:X2}, slots {string.Join(",", Enumerable.Range(0, 5).Select(k => ancilla_type[k].ToString("X2")))}";
        item.Use(new ItemUse { X = Game.Link.X, Y = Game.Link.Y, Facing = Game.Link.Facing });
        var shot = Game.Actors.OfType<Triforge.Api.Ancilla>().FirstOrDefault(a => a.Id == AncillaId.Arrow);
        bool painted = shot != null && shot.Look == item.NativeColors;
        shot?.Remove();
        frame(Buttons.None);
        AncillaTable.EndFrame(); // The full game observes the freed arrow slot at the end of every frame.
        var ordinary = Game.Effects.ShootArrowWithoutBow();
        bool original = ordinary != null && ordinary.Look != item.NativeColors;
        results.Add((painted && original,
            $"the custom arrow uses its palette and the next ordinary arrow keeps its look ({state}, painted slot {shot?.Slot}, painted {painted}, next slot {ordinary?.Slot}, original {original})"));
        ordinary?.Remove();
    }
}
