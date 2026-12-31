using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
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

internal static partial class SelfTest
{
    private static void EventRouteEditorTest(MainWindow w, string folder, Action<string> log)
    {
        int passed = 0;
        var failures = new List<string>();
        void Check(bool ok, string label)
        {
            log((ok ? "PASS" : "FAIL") + " Event routes · " + label);
            if (ok) passed++; else failures.Add(label);
        }
        void Settle() => Pump(Task.Delay(65));
        static T Named<T>(EventWindow win, string name) where T : Control => win.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        static void Click(Button button) => button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        RouteMapPreview Canvas(EventWindow win) => Named<RouteMapPreview>(win, "RouteMap");
        ListBox Rows(EventWindow win) => Named<ListBox>(win, "RouteStepsList");
        string Status(EventWindow win) => Named<TextBlock>(win, "RoutePosition").Text;
        void Draw(EventWindow win, int x, int y)
        {
            var canvas = Canvas(win);
            var p = canvas.PointAt(new(x, y));
            if (canvas.TileAt(p) != new PixelPoint(x, y)) throw new InvalidOperationException($"Tile {x}, {y} is not visible in the route canvas");
            var local = canvas.TranslatePoint(p, win)!.Value;
            win.MouseMove(local); win.MouseDown(local, MouseButton.Left); win.MouseUp(local, MouseButton.Left);
            Settle();
        }
        void Target(EventWindow win, int who)
        {
            var picker = Named<ComboBox>(win, "RouteTarget");
            win.TestChoiceIds.TryGetValue(picker, out var ids);
            picker.SelectedIndex = Array.IndexOf(ids, who);
            Settle();
        }
        var map = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
        Pump(w.Open(map)); Pump(w.EnterMapEvents());
        string guide = w.GuideDocument();
        Check(guide.Contains("Select an actor in Move") && guide.Contains("in Route steps") && guide.Contains("Repeat route loops"),
            "the Guide uses the route editor's Move, Route steps and Repeat route labels");
        int id = w.BookModel.NewEventId();
        string key = w.EmptyProject ? EventBook.FieldKey(1) : EventBook.MapKey(false, 0x2c);
        var home = new PixelPoint(20, 18);
        PixelPoint At(int dx, int dy) => new(home.X + dx, home.Y + dy);
        void Walk(EventWindow win, int dx, int dy) => Draw(win, home.X + dx, home.Y + dy);
        var actor = new ScriptEvent { Id = id, Map = key, Name = "Gate guide", X = home.X, Y = home.Y,
            Pages = [new EventPage { Sprite = (int)SpriteId.Elder, GameBehavior = false }] };
        var other = new ScriptEvent { Id = w.BookModel.NewEventId(), Map = key, Name = "Gate guide", X = 13, Y = 8,
            Pages = [new EventPage { Sprite = (int)SpriteId.KakarikoAdult, GameBehavior = false }] };
        w.TestBook(book => { book.Events.Add(actor); book.Events.Add(other); });
        Pump(w.Open(map)); Pump(w.EnterMapEvents());
        bool Edit(EventCommand command, Action<EventWindow> work, bool accept = true, EventPage page = null, bool common = false)
        {
            w.TestCommandWindow = win =>
            {
                win.Show(); Settle(); work(win);
                if (accept) win.TestOk(); else win.TestCancel();
            };
            try { var edit = w.EditCommand(w, command, common ? null : actor, activePage: common ? null : page ?? actor.Pages[0]); Pump(edit); return edit.Result; }
            finally { w.TestCommandWindow = null; }
        }
        var missing = new EventCommand("route", "Up\nWait 3", 58221, 0, 1, 1);
        Edit(missing, win =>
        {
            Check(Named<ComboBox>(win, "RouteTarget").SelectedItem.ToString().Contains("58221") && Status(win).Contains("unavailable") && Status(win).Contains("OK keeps the saved actor"),
                "an unavailable actor is named and the editor explains that OK preserves it");
            Snap(win, Path.Combine(folder, "route-missing-target.png"));
        });
        Check(missing.Arg(0) == 58221 && missing.T == "Up\nWait 3", "opening and accepting a route preserves its unavailable actor");
        var abbreviated = new EventCommand { Op = "route", N = [58221], T = null };
        Edit(abbreviated, win => Check(win.GetVisualDescendants().OfType<CheckBox>().Where(c => c.Content as string is "Wait for route" or "Skip blocked steps")
            .All(c => c.IsChecked == false), "omitted legacy flags are displayed with their actual runtime defaults"));
        Check(abbreviated.N.SequenceEqual([58221]) && abbreviated.T == null, "accepting an unchanged legacy route leaves its original representation intact");
        var extended = new EventCommand("route", "Down", 58221, 0, 1, 1, 73);
        Edit(extended, win => Target(win, other.Id));
        Check(extended.N.SequenceEqual([other.Id, 0, 1, 1, 73]), "an explicit retarget preserves additional saved route arguments");
        var explicitSelf = new EventCommand("route", "Down", id, 0, 1, 1);
        Edit(explicitSelf, win => Check(Named<ComboBox>(win, "RouteTarget").SelectedItem.ToString().Contains("this event") && Canvas(win).Anchor == home,
            "a saved explicit self ID resolves to the event on the correct tile"));
        Check(explicitSelf.Arg(0) == id, "an explicit self ID round-trips without being replaced with the sentinel");
        var caller = new EventCommand("route", "Left", -1, 0, 1, 1);
        Edit(caller, win => Check(Status(win).Contains("calling event") && Canvas(win).Anchor == null, "common-event routes explain the runtime caller"), common: true);
        Check(caller.Arg(0) == -1, "reopening a common route keeps the caller as its target");
        Edit(caller, win => { Target(win, 0); Target(win, -1); Check(Status(win).Contains("calling event"),
            "a common route can explicitly select its caller again after trying Link"); }, common: true);
        w.TestPickCommand = () => "route";
        w.TestCommandWindow = win =>
        {
            win.Show(); Settle();
            var canvas = Canvas(win);
            Check(canvas.Ground != null && canvas.Anchor == home && Named<TextBlock>(win, "RouteActor").Text.Contains("Gate guide"), "Add command opens on the actual map and names the moving actor");
            for (int i = 0; i < 30 && canvas.Actor == null; i++) Settle();
            Check(canvas.Actor != null, "the route uses the event actor’s actual preview art");
            var jumpFields = win.GetVisualDescendants().OfType<NumericUpDown>().Select(Avalonia.Automation.AutomationProperties.GetName).ToList();
            Check(jumpFields.Contains("Across (tiles)") && jumpFields.Contains("Down (tiles)") &&
                win.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text == "Negative tiles jump left or up."),
                "both jump offsets are labelled in tiles with their negative directions visible");
            Walk(win, 2, 1);
            Check(Rows(win).ItemCount == 4 && canvas.Path.Before[3]?.Tile == At(2, 1), "a pointer click adds the horizontal and vertical steps to reach its tile");
            Click(Named<Button>(win, "RouteUndo")); Settle();
            Check(Rows(win).ItemCount == 1 && canvas.Path.Before.Length == 1, "one undo removes all steps from a single map click");
            Walk(win, 2, 1);
            Rows(win).SelectedIndex = 1; Settle(); Walk(win, 1, -1);
            Check(canvas.Path.Before[2]?.Tile == At(1, -1) && canvas.Path.Before[^1]?.Tile == At(2, 0), "a clicked walk inserts before the selected step");
            Click(Named<Button>(win, "RouteUndo")); Settle();
            var whole = Named<ToggleButton>(win, "RouteWholeMap"); whole.IsChecked = true; Settle();
            Check(canvas.WholeMap && canvas.TileAt(canvas.PointAt(new(0, 0))) == new PixelPoint(0, 0) && canvas.TileAt(new(-5, -5)) == null, "whole-map and local views map pointer coordinates to the real tiles");
            whole.IsChecked = false; Settle();
            Rows(win).SelectedIndex = Rows(win).ItemCount - 1; Settle();
            Press(win, "Face up"); Settle();
            Click(Named<Button>(win, "RouteReplay")); Settle();
            Check((string)Named<Button>(win, "RouteReplay").Content == "Stop replay" && Rows(win).SelectedIndex == 0, "replay starts at the actor’s placed tile");
            Check(canvas.PlaybackProgress is > 0 and < 1, "the route marker moves between tile centers during replay");
            for (int i = 0; i < 65 && (string)Named<Button>(win, "RouteReplay").Content == "Stop replay"; i++) Settle();
            Check(Rows(win).SelectedIndex == 4 && canvas.Path.Before[^1]?.Facing == 0 && canvas.Path.Before[^1]?.Tile == At(2, 1),
                "replay finishes one authored pass at the final tile and facing");
            Snap(win, Path.Combine(folder, "event-route-command.png"));
            win.Width = 855; Settle();
            Check(Named<Grid>(win, "RouteComposer").RowDefinitions.Count == 2 && Rows(win).TranslatePoint(default, win)?.Y > canvas.TranslatePoint(default, win)?.Y + canvas.Bounds.Height,
                "the narrow command pane stacks the map and step list without overlapping");
            win.TestOk();
        };
        w.TestEventWindow = win => { win.Show(); Settle(); Click(Named<Button>(win, "AddEventCommand")); Settle(); win.TestOk(); };
        try { Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef s && s.Id == id))); }
        finally { w.TestPickCommand = null; w.TestCommandWindow = null; w.TestEventWindow = null; }
        var command = w.BookModel.Events.Single(e => e.Id == id).Pages[0].Commands.Single();
        Check(command.T == "Right\nRight\nDown\nFace up" && command.N.SequenceEqual([-1, 0, 1, 1]), "the map-authored route is stored in the game's existing step format");
        string original = command.T;
        Edit(command, win =>
        {
            Target(win, other.Id);
            Check(Named<ComboBox>(win, "RouteTarget").SelectedItem.ToString().Contains($"#{other.Id}") && Canvas(win).Anchor == new PixelPoint(13, 8),
                "another actor with the same name is identified by ID and placement");
            Draw(win, 16, 9);
            Check(Canvas(win).Path.Before[^1]?.Tile == new PixelPoint(16, 9), "the route is recalculated from the newly chosen actor");
        }, false);
        Check(command.T == original && command.Arg(0) == -1, "cancelling restores both target and route");
        var link = new EventCommand("route", "Jump 2 0\nRight", 0, 0, 1, 1);
        Edit(link, win =>
        {
            var canvas = Canvas(win);
            Press(win, "Set preview start"); Settle();
            Named<ToggleButton>(win, "RouteWholeMap").IsChecked = true; Settle();
            Draw(win, 5, 4);
            Check(canvas.Anchor == new PixelPoint(5, 4) && canvas.Path.Before[1]?.Tile == new PixelPoint(5, 4) && canvas.Path.Before[^1]?.Tile == new PixelPoint(6, 4),
                "Link’s preview starts at the chosen tile and skips event-only jumps");
            Check(!win.GetVisualDescendants().OfType<Button>().First(b => b.Content as string == "Jump").IsEnabled, "Link’s unsupported steps stay disabled");
        });
        Check(link.T == "Jump 2 0\nRight", "choosing a Link preview start changes no authored steps");
        var random = new EventCommand("route", "Up\nRandom step\nRight", -1, 0, 1, 1);
        Edit(random, win =>
        {
            var canvas = Canvas(win);
            Check(canvas.Path.FirstUnknown == 1 && canvas.Path.Before[1]?.Tile == At(0, -1) && canvas.Path.Before[2] == null && Status(win).Contains("depends on gameplay"),
                "a random step ends the known path without inventing a destination");
            Walk(win, 1, -1);
            Check(Rows(win).ItemCount == 4, "clicking beyond an unknown starting tile adds no guessed steps");
            Rows(win).SelectedIndex = 1; Settle(); Walk(win, 1, -1);
            Check(canvas.Path.FirstUnknown == 2 && Rows(win).ItemCount == 5, "a known prefix remains editable before a dynamic step");
        }, false);
        var offMap = new EventCommand("route", string.Join("\n", Enumerable.Repeat("Left", home.X + 2)), -1, 0, 1, 1);
        Edit(offMap, win => Check(Status(win).Contains("outside this map") && !Canvas(win).CanDraw, "the editor identifies a route leaving the map"), false);
        var native = new EventPage { Sprite = (int)SpriteId.Elder, GameBehavior = true };
        Edit(command, win => Check(Status(win).Contains("native game behavior") && !Canvas(win).CanDraw && !Named<Button>(win, "RouteReplay").IsEnabled,
            "a native-AI page shows why a scripted movement route will not drive it"), false, native);
        var hidden = new EventPage { Sprite = -1 };
        Edit(command, win => Check(Status(win).Contains("appearance") && Canvas(win).Path.Before[0] == null, "an invisible marker does not display a fictitious actor path"), false, hidden);
        var turns = new EventRoutePath(["Right", "Forward", "Fixed facing off", "Face up", "Forward", "Jump 2 -1", "Hide", "Wait 3", "Show"], new(9, 10), false, true);
        Check(turns.Before[2]?.Tile == new PixelPoint(10, 11) && turns.Before[5]?.Tile == new PixelPoint(10, 10) && turns.Before[6]?.Tile == new PixelPoint(12, 9) &&
            turns.Before[7]?.Hidden == true && turns.Before[^1]?.Hidden == false, "the path follows fixed facing, jumps, waits and visibility changes");
        var unknownFacing = new EventRoutePath(["Face Link", "Forward"], new(0, 0), false, false);
        Check(unknownFacing.Before[1]?.Facing == null && unknownFacing.Before[2] == null, "facing a moving Link does not invent a subsequent forward heading");

        var pageRoute = actor.Pages[0];
        pageRoute.Move = EventMove.Route; pageRoute.Route = ["Down", "Up"];
        w.TestEventWindow = win =>
        {
            win.Show(); Settle(); Named<Expander>(win, "EventAppearance").IsExpanded = true; Settle();
            w.TestRouteWindow = (routeWin, _) =>
            {
                routeWin.Show(); Settle(); Walk(routeWin, 1, 0);
                Check(Canvas(routeWin).Anchor == home && Canvas(routeWin).Path.Before[^1]?.Tile == At(1, 0),
                    "the page’s repeating movement opens the same map editor at this event");
                Snap(routeWin, Path.Combine(folder, "event-route-page.png")); routeWin.TestOk();
            };
            Click(Named<Button>(win, "EditPageRoute")); Settle(); win.TestOk();
        };
        try { Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef s && s.Id == id))); }
        finally { w.TestRouteWindow = null; w.TestEventWindow = null; }
        Check(pageRoute.Route.SequenceEqual(["Down", "Up", "Right"]), "the page editor keeps its map-authored repeating steps");
        w.TestBook(book => book.Events.Single(e => e.Id == other.Id).Pages[0].Commands.Add(missing));
        Check(w.Save(), "the project with command and page routes saves");
        var stored = EventBook.Beside(w.DataPath).Events.Single(e => e.Id == id).Pages[0];
        Check(stored.Route.SequenceEqual(pageRoute.Route) && stored.Commands.Single().T == original && stored.Commands.Single().Arg(0) == -1,
            "both route entry points round-trip through the event book");
        if (!w.EmptyProject)
        {
            var live = GameEngine.Run(() => PlayDrawnRoute(stored.Commands.Single(), home));
            Pump(live);
            var result = live.Result;
            Check(result.Dx == 32 && result.Dy == 16 && result.Facing == (int)Facing.Up,
                $"the live actor follows the saved map clicks two tiles right and one down, then faces up ({result.Dx}, {result.Dy} pixels)");
            Check(result.Waited && result.Completed, "the following command waits until the live actor finishes the drawn route");
            var blocked = GameEngine.Run(() => PlayDrawnRoute(stored.Commands.Single(), home, blockSecondTile: true));
            Pump(blocked);
            Check(blocked.Result.Dx == 16 && blocked.Result.Dy == 16 && blocked.Result.Completed,
                "with Link standing in the way, the same saved route skips the blocked step and finishes");
        }
        var reopened = new MainWindow(new GameDataChoice("Saved routes", "", w.DataPath)) { Width = 1400, Height = 860 };
        try
        {
            reopened.Show(); Pump(reopened.Ready);
            var reopenedMap = Find(reopened.Maps, map.Kind, map.Id);
            Pump(reopened.Open(reopenedMap)); Pump(reopened.EnterMapEvents());
            var savedActor = reopened.BookModel.Events.Single(e => e.Id == id);
            var savedPage = savedActor.Pages[0];
            Check(reopened.EmptyProject == w.EmptyProject && savedPage.Move == EventMove.Route &&
                savedPage.Route.SequenceEqual(["Down", "Up", "Right"]) && savedPage.Commands.Single().T == original,
                "a fresh editor opens the saved project with both its repeating page route and command route");
            reopened.TestRouteWindow = (win, _) =>
            {
                win.Show(); Settle();
                Check(Canvas(win).Ground != null && Canvas(win).Anchor == home && Canvas(win).Path.Before[^1]?.Tile == At(1, 0),
                    "reopening the repeating page route shows the saved path on its actual map");
                Walk(win, 2, 0); win.TestCancel();
            };
            reopened.TestEventWindow = win =>
            {
                win.Show(); Settle(); Named<Expander>(win, "EventAppearance").IsExpanded = true; Settle();
                Click(Named<Button>(win, "EditPageRoute")); Settle(); win.TestOk();
            };
            Pump(reopened.EditEvent(reopened.OpenEvents.Single(e => e.Source is ScriptRef s && s.Id == id)));
            Check(savedPage.Route.SequenceEqual(["Down", "Up", "Right"]), "Cancel discards all new map clicks on a saved page route");
            reopened.TestCommandWindow = win =>
            {
                win.Show(); Settle();
                Check(Canvas(win).Ground != null && Canvas(win).Anchor == home && Canvas(win).Path.Before[^1]?.Tile == At(2, 1),
                    "the reopened route preview reconstructs the path from the saved map placement and steps");
                win.TestOk();
            };
            Pump(reopened.EditCommand(reopened, savedPage.Commands.Single(), savedActor, activePage: savedPage));
            var savedOther = reopened.BookModel.Events.Single(e => e.Id == other.Id);
            var savedMissing = savedOther.Pages[0].Commands.Single();
            reopened.TestCommandWindow = win =>
            {
                win.Show(); Settle();
                Check(Status(win).Contains("unavailable") && !Canvas(win).CanDraw, "the reopened missing actor stays unavailable for map drawing");
                win.TestOk();
            };
            Pump(reopened.EditCommand(reopened, savedMissing, savedOther, activePage: savedOther.Pages[0]));
            Check(reopened.Save() && EventBook.Beside(reopened.DataPath).Events.Single(e => e.Id == other.Id).Pages[0].Commands.Single().Arg(0) == 58221,
                "accepting and saving an unavailable target in a reopened project preserves its original actor ID on disk");
        }
        finally { reopened.TestCommandWindow = null; reopened.TestEventWindow = null; reopened.TestRouteWindow = null; reopened.Close(); }
        if (failures.Count > 0) throw new InvalidOperationException(string.Join(". ", failures));
        log($"Event routes: {passed} passed");
    }

    private static (int Dx, int Dy, int Facing, bool Waited, bool Completed) PlayDrawnRoute(EventCommand command, PixelPoint home, bool blockSecondTile = false)
    {
        var snapshot = ZeldaRtl.CaptureState();
        var runner = MapEventRunner.Instance;
        void Frame()
        {
            ZeldaRtl.RunFrame((int)runner.Filter(Buttons.None, Buttons.None));
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame();
        }
        try
        {
            runner.Use(new()); Ram.sram_progress_indicator = 2;
            Game.World.ModWorlds.Warp(null, 0x2c, home.X - 3, home.Y + 2);
            for (int i = 0; i < 400 && !(Ram.main_module_index == 9 && Ram.submodule_index == 0 && i > 40); i++) Frame();
            Ram.link_player_handler_state = 0;
            foreach (var sprite in Game.Actors.Sprites.ToArray()) sprite.Remove();
            Frame(); Frame();
            if (blockSecondTile)
            {
                var link = Game.Link;
                link.X = OwLayout.GameOffsetsX[0x2c] + (home.X + 2) * 16;
                link.Y = OwLayout.GameOffsetsY[0x2c] + home.Y * 16 - 8;
            }
            const int marker = 4817;
            var page = new EventPage { Trigger = EventTrigger.Enter, Sprite = (int)SpriteId.Elder, GameBehavior = false,
                Commands = [command, new EventCommand("variable", null, marker, marker, 1, 0, 1, 0)] };
            var actor = new ScriptEvent { Id = 1, Name = "Drawn route", Map = "area:2C", X = home.X, Y = home.Y, Pages = [page] };
            runner.Use(new EventBook { Events = [actor] });
            int before = runner.Variable(marker);
            bool waited = false;
            for (int i = 0; i < 300; i++)
            {
                Frame();
                var moving = runner.LookOf(1);
                if (moving != null && !EventActorType.RouteDone(moving) && runner.Busy && runner.Variable(marker) == before) waited = true;
                if (i > 5 && !runner.Busy && runner.Variable(marker) == before + 1) break;
            }
            var figure = runner.LookOf(1);
            if (figure == null) return (0, 0, -1, waited, false);
            var state = figure.Data<EventActorType.State>();
            return (figure.X - state.HomeX, figure.Y - state.HomeY, state.Facing, waited, state.RouteDone && runner.Variable(marker) == before + 1);
        }
        finally { runner.Use(new()); ZeldaRtl.RestoreState(snapshot); }
    }
}
