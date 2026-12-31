using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Views;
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
        }
        finally
        {
            w.TestDatabaseWindow = null; w.TestStart = null; MainWindow.GameFolderOverride = oldGame; MainWindow.TestRootOverride = oldRoot;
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
