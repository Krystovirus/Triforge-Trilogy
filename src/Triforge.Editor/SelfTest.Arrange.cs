using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Triforge.Api;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// Maps put side by side by hand (<c>--arrange</c>, an empty project): dragged in the World Overview, chosen in its lists, asked by the window of a new map;
/// each one step to undo; what the game goes by (<see cref="OpenBorders"/>) says that Link walks from one to the other. The project is saved in the
/// test's folder, for the real game (its line "PLAY").
/// </summary>
internal static partial class SelfTest
{
    private static void ArrangeTest(MainWindow w, string folder, string assets, Action<string> log)
    {
        void Check(bool ok, string message) { log((ok ? "PASS " : "FAIL ") + message); if (!ok) throw new Exception(message); }
        void Pause() => Pump(Task.Delay(120));
        void Click(Button b) => b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        int Lanes(int from, int to) => OpenBorders.Build(w.World, w.BookModel, null, _ => true).Paths.Count(p => p.Key.map == from && p.Value.Map == to);
        MainWindow.Sheet Sheet(int id) => w._overview.View.World.Maps.Find(m => m.Id == id);
        void Drawn() { Pump(w._overview.Pending); Pause(); }
        void Press(Avalonia.Input.Key k, KeyModifiers m = KeyModifiers.Control) { w.RaiseEvent(new KeyEventArgs { RoutedEvent = InputElement.KeyDownEvent, Key = k, KeyModifiers = m, Source = w }); Drawn(); }

        int first = w.World.Maps[0].Id, east = w.MakeField("East", 0, 30, 30, 0x2c), south = w.MakeField("South", 0, 40, 30, 0x2c);
        Pause();
        string before = w.TestWorldJson();
        Click(w.OverviewTab); Pause(); Drawn();
        var view = w._overview.View;
        Check(w._overview.MoveMaps.IsVisible && w._overview.MoveMaps.IsChecked == true && view.Moving, "An empty project's maps can be moved at once");
        Snap(w, Path.Combine(folder, "arrange-1-loose.png"));

        // dragged beside, the ghost on the free side
        view.TestDrag(Sheet(east), Sheet(first).Box.TopRight + new Vector(5, 4));
        Check(view.TestSlot is { Side: 3 } s && s.Beside.Id == first, "A map dragged near the right side of another one goes there");
        Snap(w, Path.Combine(folder, "arrange-2-drag.png"));
        view.TestLetGo(); Drawn();
        Check(w.MapBeside(first, 3)?.Id == east && w.MapBeside(east, 2)?.Id == first, "Let go: each is the other's neighbor");
        Check(Lanes(first, east) > 20 && Lanes(east, first) == Lanes(first, east), $"Link walks from one to the other ({Lanes(first, east)} lanes)");
        Check(Sheet(first).Seams.Count + Sheet(east).Seams.Count > 0 && Sheet(south).Loose, "Their crossing is drawn; the third map waits beside");
        view.TestDrag(Sheet(south), Sheet(first).Box.BottomLeft + new Vector(-3, 6)); view.TestLetGo(); Drawn();
        Check(w.MapBeside(first, 1)?.Id == south && Lanes(first, south) > 20, "A third one below, of another width");
        view.Select(Sheet(first), false); Pause();
        Snap(w, Path.Combine(folder, "arrange-3-placed.png"));

        // Escape lets a map where it was; away from the others, on its own; undo and redo
        string placed = w.TestWorldJson();
        view.TestDrag(Sheet(south), new Point(-90, 120));
        Check(view.TestSlot == null && view.CancelMove() && w.TestWorldJson() == placed, "A drag given up changes nothing");
        view.TestDrag(Sheet(south), new Point(-90, 120)); view.TestLetGo(); Drawn();
        Check(w.MapBeside(first, 1) == null && w.World.Map(south).Region == null, "Dropped away from the others: on its own");
        Press(Avalonia.Input.Key.Z);
        Check(w.TestWorldJson() == placed && Sheet(south).Cell != null, "Ctrl+Z puts it back");
        Press(Avalonia.Input.Key.Z); Press(Avalonia.Input.Key.Z);
        Check(w.TestWorldJson() == before && w.World.Maps.All(m => m.Region == null), "Three steps undone: as at the start");
        Press(Avalonia.Input.Key.Y); Press(Avalonia.Input.Key.Y);
        Check(w.TestWorldJson() == placed, "Done again");

        // the lists: the side chosen without dragging; the map that was there put aside
        view.Select(Sheet(first), false); Pause();
        var sides = w._overview.TestSides;
        Check(sides.Count == 4 && (string)sides[3].SelectedItem == "East" && (string)sides[1].SelectedItem == "South" && (string)sides[0].SelectedItem == "Nothing", "The lists say what is on each side");
        sides[0].SelectedItem = "South"; Pause(); Drawn();
        Check(w.MapBeside(first, 0)?.Id == south && w.MapBeside(first, 1) == null, "Chosen above: moved there");
        w._overview.TestSides[0].SelectedItem = "Nothing"; Pause(); Drawn();
        Check(w.MapBeside(first, 0) == null && w.MapBeside(first, 3)?.Id == east, "Nothing: put aside, the other one stays");

        // the sizes made to match
        view = w._overview.View;
        view.Select(Sheet(first), false); Pause();
        Check(w._overview.TestMatch != null && !MainWindow.ScrollsBetween(w.World.Map(first), w.World.Map(east), 3), "Two small maps: said that the picture closes between them");
        Click(w._overview.TestMatch); Pause(); Drawn();
        Check(w.World.Map(first) is { Width: 32, Height: 32 } && w.World.Map(east) is { Width: 32, Height: 32 } && w._overview.TestMatch == null, "Made to match: the picture follows Link");
        Snap(w, Path.Combine(folder, "arrange-4-match.png"));
        w.ShowEditor(); Pause();

        // Ctrl+arrows in the editor
        Pump(w.Open(w.Find(Engine.MapKind.Field, first))); Pause();
        w.TestNeighbour(3); Pause(); Pump(Task.Delay(400));
        Check(w.OpenMap?.Id == east, "Ctrl+Right opens the map beside");

        // a new map, its place asked
        _ = w.NewMapWindow(0); Pause();
        var win = w.MapWindowShown;
        var boxes = win.GetLogicalDescendants().OfType<ComboBox>().ToList();
        var side = boxes.Single(b => b.Items.OfType<string>().Contains("Nowhere yet"));
        side.SelectedIndex = 2; Pause();
        Snap(win, Path.Combine(folder, "arrange-5-new.png"));
        Click(win.GetLogicalDescendants().OfType<Button>().Single(b => b.Content as string == "Create")); Pause(); Pause();
        var made = w.World.Maps[^1];
        Check(made.Width == 32 && made.Height == 32 && w.MapBeside(east, 1)?.Id == made.Id && Lanes(east, made.Id) > 20, "A new map made below another one, as large as it");
        Pump(w.UndoStep(true));
        Check(w.World.Maps.All(m => m.Id != made.Id) && w.MapBeside(east, 1) == null, "One Ctrl+Z takes back the map and its place");
        Pump(w.UndoStep(false));

        // two places of the game copied, put side by side as they are there: played by the real game
        int house = w.CopyArea(0x2c), beside = w.CopyArea(0x2d);
        Check(w.PlaceMap(beside, house, 3) && Lanes(house, beside) > 4, "Two places of the game copied: the road goes on");
        int lane = OpenBorders.Build(w.World, w.BookModel, null, _ => true).Paths.Keys.Where(p => p.map == house && p.side == Facing.Right).Select(p => p.along).Order().ElementAt(3);
        w.ArrangeFrom(w.Find(Engine.MapKind.Field, house)); Pause(); Drawn();
        Check(w._overview.View.Selected.Id == house && w._overview.MoveMaps.IsChecked == true, "Put beside another map: the World Overview, that map chosen");
        Snap(w, Path.Combine(folder, "arrange-6-game.png"));
        w.ShowEditor();
        Check(w.Save(), "Saved");
        log($"PLAY data={Path.GetDirectoryName(assets)} first=m:{first:X} east=m:{east:X} below=m:{made.Id:X} house=m:{house:X} beside=m:{beside:X} lane={lane}");
    }
}
