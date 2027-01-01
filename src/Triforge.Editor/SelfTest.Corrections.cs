using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

/// <summary>
/// <c>--corrections</c>: small things people met in the editor: C on a project's own map, the database closed with
/// changes, a test that ends on an error, a new map without a name, doors to a map taken away, small keys outside a dungeon.
/// </summary>
internal static partial class SelfTest
{
    private static void CorrectionsTest(MainWindow w, string folder, Action<string> log)
    {
        var failures = new List<string>();
        void Check(bool ok, string label, string seen = "") { log($"{(ok ? "PASS" : "FAIL")} Corrections · {label}{(seen.Length > 0 ? " · " + seen : "")}"); if (!ok) failures.Add(label); }
        void Settle(int times = 4) { for (int i = 0; i < times; i++) Pump(Task.Delay(40)); }
        void Press(Window on, Avalonia.Input.Key key, PhysicalKey at) { on.KeyPress(key, RawInputModifiers.None, at, null); on.KeyRelease(key, RawInputModifiers.None, at, null); Settle(); }
        static bool Says(Window on, string text) => on.GetVisualDescendants().OfType<TextBlock>().Any(t => t.IsEffectivelyVisible && t.Text?.Contains(text) == true);

        // ---- C: what Link meets, on a map of the project's own
        int near = w.MakeField("Meadow", 0, 30, 24, 0x2c), far = w.MakeField("Far field", 0, 20, 16, 0x2c);
        Pump(w.Open(Find(w.Maps, MapKind.Field, near))); w.SetLayer(EditLayer.Lower); Settle();
        int[,] before = (int[,])w.OpenTiles.Clone();
        Press(w, Avalonia.Input.Key.C, PhysicalKey.C);
        Check(w.TypesOn, "C shows the tiles' types on a project's own map");
        w.MapGrid.TestPress(new PixelPoint(4, 4), false); w.MapGrid.TestRelease(new PixelPoint(4, 4)); Settle();
        Check(Says(w, "Top left") && Says(w, "At 4, 4") && w.OpenTiles.Cast<int>().SequenceEqual(before.Cast<int>()), "a click shows the tile's card and paints nothing");
        Snap(w, Path.Combine(folder, "corrections_types.png"));
        Press(w, Avalonia.Input.Key.C, PhysicalKey.C);
        Check(!w.TypesOn, "C again hides them");

        // ---- C on a tile of the map's own tileset
        string png = Path.Combine(folder, "own.png");
        Png.Write(png, Enumerable.Range(0, 32 * 16).Select(i => i % 32 < 16 ? 0xff3060c0u : 0xffc04040u).ToArray(), 32, 16);
        w.TestDatabaseWindow = win => { win.Show(); Settle(); win.ShowCategory("Tilesets"); Settle(); Pump(win.TestImportTileset(png)); Settle(); win.Accept(); Settle(); };
        Pump(w.EditDatabase()); Settle(); w.TestDatabaseWindow = null;
        int set = w.World.Tilesets[^1].Id, own = w.MakeField("Own tiles", 0, 20, 16, 0x2c, tileset: set);
        Pump(w.Open(Find(w.Maps, MapKind.Field, own))); w.SetLayer(EditLayer.Lower); Settle();
        w.TestSetBrush(new[,] { { BookMap.OwnBase + 1 } }); w.SetTool(PaintTool.Pencil);
        w.MapGrid.TestPress(new PixelPoint(3, 3), false); w.MapGrid.TestRelease(new PixelPoint(3, 3)); Settle();
        Press(w, Avalonia.Input.Key.C, PhysicalKey.C);
        w.MapGrid.TestPress(new PixelPoint(3, 3), false); w.MapGrid.TestRelease(new PixelPoint(3, 3)); Settle();
        var type = w.GetVisualDescendants().OfType<ComboBox>().FirstOrDefault(b => b.IsEffectivelyVisible && b.Items.OfType<string>().Any(s => s.StartsWith("Wall")));
        bool card = Says(w, "A tile of your tileset") && type != null;
        if (type != null) { type.SelectedIndex = type.Items.OfType<string>().ToList().FindIndex(s => s.StartsWith("Wall")); Settle(); }
        int wall = w.TestTypesAt(3, 3);
        Check(card && wall != 0 && w.World.Tilesets[^1].Types[1] == wall, "a tile of one's own tileset is made a wall there", $"type {wall}");
        Pump(w.UndoStep(true)); Settle();
        Check(w.World.Tilesets[^1].Types[1] == 0, "and Undo takes it back");
        if (w.TypesOn) Press(w, Avalonia.Input.Key.C, PhysicalKey.C);

        // ---- the database closed with changes
        void Database(Action<DatabaseWindow> work) { w.TestDatabaseWindow = win => { win.Show(); Settle(); work(win); for (int i = 0; i < 40 && win.IsVisible; i++) Settle(1); }; Pump(w.EditDatabase()); Settle(); w.TestDatabaseWindow = null; }
        int asked = 0, answer = 2, health = -1;
        int Answer() { asked++; return answer; }
        int Health(DatabaseWindow win) { win.ShowTab("Sprites"); Pump(win.TestSprite(0x08)); Settle(); return win.SpriteShown.Health; }
        void Change(DatabaseWindow win) { win.TestNumbers(health + 7, 9); Settle(); }
        Database(win =>
        {
            win.TestCloseAnswer = Answer;
            health = Health(win);
            foreach (var c in new[] { "Link", "Enemies", "Bosses", "Items", "Texts", "Tilesets", "Palettes" }) { win.ShowCategory(c); Settle(2); }
            win.Close(); Settle();
            Check(asked == 0 && !win.IsVisible, "the database only looked at closes at once", $"asked {asked}");
        });
        Database(win =>
        {
            win.TestCloseAnswer = Answer;
            Health(win); Change(win);
            win.Close(); Settle();
            Check(asked == 1 && win.IsVisible && win.SpriteShown.Health == health + 7, "closed with a change: asked, and 'Stay here' keeps it open", $"asked {asked}");
            Press(win, Avalonia.Input.Key.Escape, PhysicalKey.Escape);
            Check(asked == 2 && win.IsVisible, "Escape asks too", $"asked {asked}");
            answer = 1;
            win.Close(); Settle(8);
            Check(asked == 3 && !win.IsVisible, "'Put it back' closes it");
        });
        Database(win => { Check(Health(win) == health, "and the change is gone"); win.TestCloseAnswer = Answer; Change(win); answer = 0; win.Close(); Settle(8); });
        Database(win => { Check(Health(win) == health + 7, "'Keep my changes' keeps it"); win.Close(); });

        // ---- a new map without a name
        Pump(w.NewMapWindow(0)); Settle();
        var made = w.MapWindowShown;
        int maps = w.World.Maps.Count;
        var name = made.GetVisualDescendants().OfType<TextBox>().First(t => t.Text?.StartsWith("New map") == true);
        var create = made.GetVisualDescendants().OfType<Button>().Single(b => b.Content as string == "Create");
        name.Text = " "; create.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle();
        Check(made.IsVisible && Says(made, "Give the map a name"), "a new map without a name says what is missing");
        Snap(made, Path.Combine(folder, "corrections_newmap.png"));
        name.Text = "Named"; Settle();
        bool gone = !Says(made, "Give the map a name");
        create.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(8);
        Check(gone && w.World.Maps.Count == maps + 1 && w.World.Maps.Any(m => m.Name == "Named"), "with a name it is made");

        // ---- Check my game: a door to a map that is gone, small keys outside a dungeon
        int keep = w.TestMakePlace("Keep", (int)Triforge.Modding.PlaceKind.Dungeon, w.TestLooks(0)[0].Room), house = w.TestMakePlace("Cottage", (int)Triforge.Modding.PlaceKind.House, w.TestLooks(1)[0].Room);
        Settle();
        ScriptEvent Event(string title, string map, params EventCommand[] commands)
        {
            var e = new ScriptEvent { Id = w.BookModel.NewEventId(), Map = map, Name = title, X = 8, Y = 8 };
            e.Pages[0].Commands.AddRange(commands);
            w.TestBook(b => b.Events.Add(e));
            return e;
        }
        EventCommand SmallKey() => new("item", null, (int)ReceiptId.SmallKey);
        Event("Good door", EventBook.FieldKey(near), new EventCommand("transfer", null, 3, far, 3, 3, 2, 1));
        Event("Lost door", EventBook.FieldKey(near), new EventCommand("transfer", null, 3, 9999, 3, 3, 2, 1));
        Event("Field key", EventBook.FieldKey(near), SmallKey());
        Event("House key", EventBook.MapKey(true, house), SmallKey());
        Event("Dungeon key", EventBook.MapKey(true, keep), SmallKey());
        var found = w.Problems(); Pump(found);
        string all = string.Join(" | ", found.Result.Where(p => p.Group is "Doors and exits" or "Chests and keys").Select(p => p.Title + ": " + p.Detail));
        Check(all.Contains("map that is not there: Lost door") && !all.Contains("Good door"), "a door to a map that is gone is said, a good one is not");
        Check(all.Contains("outside a dungeon: Field key") && all.Contains("outside a dungeon: House key") && !all.Contains("Dungeon key"), "small keys outside a dungeon are said, one in a dungeon is not", all);

        // ---- and so the game counts them
        Check(w.Save(), "the project is saved");
        var counted = GameEngine.Run(() => KeysCounted(w.DataPath, near, house, keep)); Pump(counted);
        var (onField, inHouse, inKeep, back) = counted.Result;
        Check(inKeep == (EventBook.MapKey(true, keep), 0, 1) && back.Before == 1, "in the game a key picked up in a dungeon counts, and is still there on coming back", $"field {onField}, house {inHouse}, dungeon {inKeep}, back {back}");
        Check(onField.Before == 255 && inHouse.Before == 255, "outside a dungeon the game has no count of them");

        // ---- a test that ends on an error, and one that is closed
        string profile = Path.Combine(folder, "crashtest"); Directory.CreateDirectory(profile);
        string here = Path.Combine(profile, "testhere.log"), report = Path.Combine(profile, "crash-report.txt");
        File.WriteAllText(here, "testhere: ready: at the game's start at frame 800\n");
        string reported = null;
        w.TestReported = why => reported = why;
        void Ends(int code)
        {
            reported = null;
            var p = Process.Start(OperatingSystem.IsWindows() ? new ProcessStartInfo("cmd.exe", $"/c exit {code}") { CreateNoWindow = true, UseShellExecute = false } : new ProcessStartInfo("/bin/sh", $"-c \"exit {code}\"") { UseShellExecute = false });
            w.TestWatch(p, here);
            for (int i = 0; i < 100 && w.TestWatched; i++) Settle(1);
            Settle(1);
        }
        Ends(0);
        Check(reported == null && w.StateText == "The test is over.", "a test closed as it should: over, no more");
        File.WriteAllText(report, "Triforge stopped on an error\n\nDate:      now\nGame:      frame 900, module 9\n\nSystem.InvalidOperationException: a test of the crash report\n   at somewhere\n");
        Ends(5);
        Check(reported?.Contains("a test of the crash report") == true && reported.Contains("crash-report.txt"), "a test ended by an error says which, and where its report is", w.StateText);
        File.SetLastWriteTimeUtc(report, DateTime.UtcNow.AddHours(-1));
        Ends(0);
        Check(reported == null, "the report of an older test is not taken for this one's");
        w.TestReported = null;

        if (failures.Count != 0) throw new InvalidOperationException(string.Join(". ", failures));
        log("Corrections: all passed");
    }

    // a small key picked up on a field, in a house's room, in a dungeon's: what the game's count says after it
    private static ((string Map, int Before, int After) Field, (string, int Before, int) House, (string, int, int) Keep, (string, int Before, int) Back) KeysCounted(string path, int field, int house, int keep)
    {
        var snapshot = ZeldaRtl.CaptureState();
        var runner = MapEventRunner.Instance;
        void Frames(int n) { for (int i = 0; i < n; i++) { ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None, Buttons.None)); runner.AfterFrame(); TextRegistry.Instance.AfterFrame(); } }
        (string, int, int) PickUp()
        {
            Frames(200);
            int had = Ram.link_num_keys;
            Game.Sprites[SpriteId.SmallKey].Spawn(Game.Link.X, Game.Link.Y + 4);
            Frames(90);
            return (MapEventRunner.MapNow(), had, Ram.link_num_keys);
        }
        void Go(params int[] way)
        {
            string from = MapEventRunner.MapNow();
            runner.Use(new EventBook { Events = [new ScriptEvent { Id = 1, Map = from, Name = "Way", Pages = { [0] = new EventPage { Trigger = EventTrigger.Autorun, Commands = { new EventCommand("transfer", null, way) } } } }] });
            for (int i = 0; i < 900 && (MapEventRunner.MapNow() == from || runner.Busy); i++) Frames(1);
            runner.Use(new());
        }
        try
        {
            runner.Use(new()); Ram.sram_progress_indicator = 2;
            RoomBook.Apply(path); WorldBook.Apply(path);
            var world = WorldBook.WorldOf(field);
            Game.World.ModWorlds.Warp(world, world.AddExit(0, 12, 12), Facing.Down);
            Frames(300);
            var f = PickUp();
            Go(2, house, 15, 15, 1, 1); var h = PickUp();
            Go(2, keep, 15, 15, 1, 1); var k = PickUp();
            Go(3, field, 12, 12, 1, 1);
            Go(2, keep, 15, 15, 1, 1); var b = PickUp();
            return (f, h, k, b);
        }
        finally { runner.Use(new()); ZeldaRtl.RestoreState(snapshot); }
    }
}
