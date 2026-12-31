using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.LogicalTree;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

/// <summary>
/// <c>--secrets</c>: what hides under the bushes and rocks of a project's own map and in a room's pots (secrets_*.png), by the
/// menu, the double click, the palette and the Inspector; moved, deleted, undone; a map made smaller, copied, made from a game
/// area, exported and brought back; saved and read again. The project saved is left in roms/TEST, to be played.
/// </summary>
internal static partial class SelfTest
{
    private static void SecretsTest(MainWindow w, string folder, Action<string> log)
    {
        int passed = 0, failed = 0;
        void Check(string name, bool ok, string more = "")
        {
            log($"secrets: {(ok ? "OK" : "FAILED")} {name}{(more.Length > 0 ? $" ({more})" : "")}");
            if (ok) passed++; else failed++;
        }
        void Settle() { for (int i = 0; i < 200 && (i < 20 || w.RoomBusy); i++) Pump(Task.Delay(25)); }
        void Go(MapNode n) { w.Select(n); Pump(w.Open(n)); w.SetLayer(EditLayer.Events); w.SetTool(PaintTool.Select); Settle(); }
        void Picture(string n) => Snap(w, Path.Combine(folder, $"secrets_{n}.png"));
        void Click(PixelPoint c, MouseButton b = MouseButton.Left) { w.MapGrid.TestMove(c); w.MapGrid.TestButton(b, c); w.MapGrid.TestUp(c); Settle(); }
        // the event's window given an answer
        string Answer(Action open, string row, int code, bool ok = true)
        {
            string title = null;
            w.TestEventWindow = win =>
            {
                title = win.Title;
                win.Show(); Dispatcher.UIThread.RunJobs();
                if (row != null)
                {
                    var box = Row<ComboBox>(win, row);
                    box.SelectedIndex = Array.IndexOf(win.TestChoiceIds.GetValue(box, _ => []), code);
                    Dispatcher.UIThread.RunJobs();
                }
                if (ok) win.TestOk(); else win.TestCancel();
            };
            open(); Settle();
            w.TestEventWindow = null;
            return title;
        }
        const int bombs = 10, heart = 11, fairy = 20;   // (the game's codes of a thing hidden)

        // ---- a map of the project's own
        var field = FindNode(w, MapKind.Field, 1);
        Go(field);
        List<OverworldSecret> Mine(int id = 1) => w.World.Map(id).Secrets ?? new();
        string All(IEnumerable<OverworldSecret> l) => string.Join(", ", l.Select(s => $"{s.What} {s.X},{s.Y}"));
        int Under(int x, int y, int id = 1) => (int?)Mine(id).SingleOrDefault(s => s.X == x && s.Y == y)?.What ?? -1;
        int journal = w.JournalCount;
        Click(new(8, 8), MouseButton.Right);
        Check("the menu of a map of one's own offers a secret, nothing of the rooms", w.LastQuick.Contains("New secret here") && !w.LastQuick.Any(q => q is "New sprite here" or "New chest here" or "New pot here" or "New door"), string.Join(" | ", w.LastQuick));
        string title = Answer(() => w.TestQuickClick("New secret here"), "What it hides", fairy);
        Check("New secret here: its window, a fairy chosen", title != null && Under(8, 8) == fairy, All(Mine()));
        Check("one step in the history", w.JournalCount == journal + 1);
        Answer(() => w.MapGrid.TestDoubleClick(new(8, 8)), "What it hides", bombs, ok: false);
        Check("double click, then Cancel: as it was", Under(8, 8) == fairy);
        Answer(() => w.MapGrid.TestDoubleClick(new(8, 8)), "What it hides", bombs);
        Check("double click, bombs chosen", Under(8, 8) == bombs && Mine().Count == 1, All(Mine()));
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, heart, new(8, 8))); Settle();
        Check("one put by the palette on the same tile takes its place", Under(8, 8) == heart && Mine().Count == 1, All(Mine()));
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, fairy, new(20, 12))); Settle();
        Check("another by the palette", Under(20, 12) == fairy && Mine().Count == 2);
        Check("both shown on the map", w.OpenEvents.Count(e => e.Kind == EventKind.Secret) == 2);

        // moved, deleted, by the arrow
        w.SetTool(PaintTool.Select);
        w.MapGrid.TestMove(new(20, 12)); w.MapGrid.TestButton(MouseButton.Left, new(20, 12)); w.MapGrid.TestMove(new(23, 14)); w.MapGrid.TestUp(new(23, 14)); Settle();
        Check("moved with the mouse", Under(23, 14) == fairy && Under(20, 12) == -1, All(Mine()));
        Click(new(23, 14)); w.TestKey(Avalonia.Input.Key.Delete); Settle();
        Check("Delete", Under(23, 14) == -1 && Mine().Count == 1);
        Pump(w.UndoStep(true)); Settle();
        Check("undone", Under(23, 14) == fairy);
        Pump(w.UndoStep(false)); Settle();
        Check("done again", Under(23, 14) == -1);
        Pump(w.UndoStep(true)); Settle();

        // the Inspector
        Click(new(8, 8));
        w.ShowTab(SideTab.Edit); Settle();
        List<Button> Choices() => w.InspectorPanel.GetLogicalDescendants().OfType<WrapPanel>().Select(p => p.Children.OfType<Button>().ToList()).FirstOrDefault(l => l.Count > 9) ?? new();
        int Names(IEnumerable<int> codes) => codes.Select(Engine.Events.SecretName).Distinct().Count();
        string Chosen() => Choices().FirstOrDefault(b => (b.BorderBrush as Avalonia.Media.SolidColorBrush)?.Color == Avalonia.Media.Color.Parse("#f2c17d")) is { } b ? (string)ToolTip.GetTip(b) : "none";
        void Choose(string name) { Choices().First(b => (string)ToolTip.GetTip(b) == name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        Check("the Inspector shows what it hides", Chosen() == Engine.Events.SecretName(heart), Chosen());
        Check("things only on a map of one's own", Choices().Count == Names(OverworldPlaces.SecretCodes.Where(c => c < 0x80)), $"{Choices().Count}");
        Choose(Engine.Events.SecretName(bombs));
        Check("another chosen there", Under(8, 8) == bombs && Chosen() == Engine.Events.SecretName(bombs), All(Mine()));
        w.FitMap(); Settle(); Picture("1_own_map");
        w.ShowTab(SideTab.Place); w.TestEventCatalog(); w.TestSearch("under a bush"); Settle(); Pump(Task.Delay(4000)); Picture("2_palette");
        Check("the palette's family of an own map", w.PaletteFamilies == 1);
        w.TestSearch("");

        // copied, made smaller, exported, brought back
        int copy = w.CopyField(1); Settle();
        Check("a copy of the map has them", All(Mine(copy)) == All(Mine()), All(Mine(copy)));
        Go(FindNode(w, MapKind.Field, copy));
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, heart, new(2, 2))); Settle();
        Check("its own: the first map is unchanged", Mine(copy).Count == 3 && Mine().Count == 2);
        var c = w.World.Map(copy);
        w.ChangeField(copy, c.Name, c.Folder, 16, 14, c.Look, c.Music, c.Weather); Settle();
        Check("made smaller: those outside are gone", Mine(copy).Count == 2 && Under(8, 8, copy) == bombs && Under(2, 2, copy) == heart, All(Mine(copy)));
        Pump(w.UndoStep(true)); Settle();
        Check("undone: they are back", Mine(copy).Count == 3, All(Mine(copy)));
        Go(FindNode(w, MapKind.Field, copy));
        w.TestSharePath = Path.Combine(folder, "secrets.tfmap");
        Pump(w.TestExportMap());
        var file = MainWindow.ReadShared(w.TestSharePath); w.TestSharePath = null;
        int maps = w.World.Maps.Count;
        Pump(w.Import(file, MainWindow.ImportTo.New)); Settle();
        Check("exported, then imported as a new map: the same", w.World.Maps.Count == maps + 1 && All(Mine(w.World.Maps[^1].Id)) == All(Mine(copy)), All(Mine(w.World.Maps[^1].Id)));

        // a game area made a map of one's own
        int area = Enumerable.Range(0, 0x40).First(a => w.EventsModel.Secrets(a).Count(s => (int)s.What < 0x80) > 3 && w.EventsModel.Secrets(a).Any(s => (int)s.What >= 0x80));
        int village = w.CopyArea(area); Settle();
        var want = w.EventsModel.Secrets(area).Where(s => (int)s.What < 0x80).ToList();
        Check($"{MapCatalog.AreaName(area)} copied into my maps: what its bushes hide too", All(Mine(village)) == All(want), $"{Mine(village).Count} of {w.EventsModel.Secrets(area).Count()}");
        // an area of the game's keeps its doors and holes to open
        Go(FindNode(w, MapKind.Area, area));
        var opens = w.OpenEvents.First(e => e.Source is OverworldSecret s && (int)s.What >= 0x80);
        Click(new(opens.X, opens.Y)); w.ShowTab(SideTab.Edit); Settle();
        Check("in a game area, a secret that opens something is shown chosen", Choices().Count == Names(OverworldPlaces.SecretCodes) && Chosen() == opens.Title, Chosen());

        // ---- a room's pots
        const int house = 0x104;
        Go(FindNode(w, MapKind.Room, house));
        var rooms = w.RoomEventsModel;
        int Pots() => w.RoomModel.Get(house).Objects.Sum(l => l.Count(RoomObjectBytes.IsPot));
        int In(PixelPoint cell) => (int?)rooms.Secrets(house).SingleOrDefault(s => s.X8 == cell.X && s.Y8 == cell.Y)?.Data ?? -1;
        string InPots() => string.Join(", ", rooms.Secrets(house).Select(s => $"{RoomEvents.PotName(s.Data)} @{s.Position:x}"));
        string first = InPots(); int pots = Pots(); var shape = w.RoomModel.Get(house);
        log($"secrets: Link's house: {pots} pots, {first}");
        // a pot put by its piece hides nothing yet: the menu and the double click say what
        w.SetLayer(EditLayer.Lower); w.TestPut(w.RoomPieces.First(p => p.Family == 3 && p.Id == 0x2f), new PixelPoint(20, 40), 0); Settle();
        w.SetLayer(EditLayer.Events); w.SetTool(PaintTool.Select); Settle();
        var pot = new PixelPoint(21, 41);   // (its lower right corner: any of its tiles will do)
        Check("a pot put, with nothing in it", Pots() == pots + 1 && InPots() == first);
        int before = w.JournalCount;
        Click(pot, MouseButton.Right);
        Check("its menu: What this pot hides", w.LastMenu.Contains("What this pot hides…"), string.Join(" | ", w.LastMenu.Take(3)));
        Answer(() => w.TestMenuClick("What this pot hides"), "Hides", 1, ok: false);
        Check("Cancel: nothing in it, no step", InPots() == first && w.JournalCount == before, InPots());
        title = Answer(() => w.TestMenuClick("What this pot hides"), "Hides", 0x0b);
        Check("chosen by the menu", title != null && In(new(20, 40)) == 0x0b && w.JournalCount == before + 1, InPots());
        Click(pot, MouseButton.Right);
        Check("then it is an event: Open", w.LastMenu[0].StartsWith("Open:") && !w.LastMenu.Contains("What this pot hides…"), w.LastMenu[0]);
        Pump(w.UndoStep(true)); Settle();
        Answer(() => w.MapGrid.TestDoubleClick(pot), "Hides", 0x0c);
        Check("chosen by a double click on the pot", In(new(20, 40)) == 0x0c, InPots());
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, 0x08, pot)); Settle();
        Check("a key put on it by the palette takes its place", Pots() == pots + 1 && In(new(20, 40)) == 0x08, InPots());
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, 0x0b, new PixelPoint(26, 41))); Settle();
        Check("put where there is no pot: one comes with it", Pots() == pots + 2 && In(new(26, 40)) == 0x0b, InPots());
        w.ShowTab(SideTab.Place); w.TestEventCatalog(); w.TestSearch("in a pot"); Settle(); Pump(Task.Delay(4000)); Picture("3_room");
        Check("the palette's family of a room", w.PaletteFamilies == 1);
        w.TestSearch("");
        // the pot as a piece of the room
        w.SetLayer(EditLayer.Lower); w.TestPut(w.RoomPieces.First(p => p.Family == 3 && p.Id == 0x2f), new PixelPoint(16, 40), 0); Settle();
        w.MapGrid.TestDoubleClick(new PixelPoint(16, 41)); w.ShowTab(SideTab.Edit); Settle();
        Check("a pot of the room chosen: the Inspector says it hides nothing", Chosen() == RoomEvents.PotName(0), Chosen());
        Choose(RoomEvents.PotName(0x0a));
        Check("a choice there", In(new(16, 40)) == 0x0a && Chosen() == RoomEvents.PotName(0x0a), InPots());
        Picture("4_room_inspector");
        string made = InPots(); var last = w.RoomModel.Get(house);
        for (int i = 0; i < 20 && !(InPots() == first && Pots() == pots); i++) { Pump(w.UndoStep(true)); Settle(); }
        Check("all undone: the room as it was", InPots() == first && w.RoomModel.Get(house).SameAs(shape), InPots());
        for (int i = 0; i < 20 && !(InPots() == made && w.RoomModel.Get(house).SameAs(last)); i++) { Pump(w.UndoStep(false)); Settle(); }
        Check("all done again", InPots() == made && w.RoomModel.Get(house).SameAs(last), InPots());

        // ---- a pot of a house of the project's own
        int mine = w.TestMakePlace("Potter's house", 1, w.TestLooks(1)[0].Room); Settle();
        Go(FindNode(w, MapKind.Room, mine));
        Pump(w.TestPlace(MainWindow.PlaceKind.Secret, fairy, new PixelPoint(14, 44))); Settle();
        Check("a fairy in a pot of a house of one's own", rooms.Secrets(mine).Count(s => s.Data == fairy && s.X8 == 14 && s.Y8 == 44) == 1, $"room {mine:X}");
        Picture("6_own_house");

        // ---- a map to play: bushes that all hide the same, around Link's start
        Go(field);
        w.SetLayer(EditLayer.Lower); w.SetTool(PaintTool.Pencil); w.TestSetBrush(new[,] { { 0x36 } });
        for (int y = 10; y <= 13; y++) for (int x = 11; x <= 19; x += 2) { w.MapGrid.TestPress(new(x, y), false); w.MapGrid.TestRelease(new(x, y)); }
        Settle();
        for (int y = 10; y <= 13; y++) for (int x = 11; x <= 19; x += 2) { Pump(w.TestPlace(MainWindow.PlaceKind.Secret, y < 12 ? fairy : bombs, new(x, y))); }
        Settle(); w.SetLayer(EditLayer.Events); w.FitMap(); Settle(); Picture("5_to_play");
        string kept = All(Mine());
        Check("saved", w.Save());
        Check("read again: the map's", All(WorldBook.Beside(w.DataPath).Map(1).Secrets ?? new()) == kept, kept);
        rooms = new RoomEvents(new GameDataFile(w.DataPath));
        Check("read again: the pots'", InPots() == made && RoomBook.Beside(w.DataPath).Room(mine).Secrets.StartsWith("1C1614"), made);
        log($"secrets: {passed} OK, {failed} FAILED");
    }
}
