using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EventWorkflowTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool good, string label) { if (!good) throw new InvalidOperationException(label); log($"PASS Event workflow {++count:00}: {label}"); }
        void Settle() => Pump(Task.Delay(120));
        T FindControl<T>(string name) where T : Control => w.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        List<ToggleButton> Rows() => w.GetVisualDescendants().OfType<ToggleButton>().Where(b => b.Name == "MapEventRow" && b.IsEffectivelyVisible).ToList();
        bool Words(Control control, string words) => control.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains(words) == true && t.IsEffectivelyVisible);
        var map = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
        Pump(w.Open(map)); Pump(w.EnterMapEvents()); Settle();
        int id = 0;
        w.TestBook(book => {
            book.Switches.Add("Opened the mountain pass");
            id = book.NewEventId();
            book.Events.Add(new ScriptEvent { Id = id, Name = "Gate keeper", Map = w.EmptyProject ? EventBook.FieldKey(1) : EventBook.MapKey(false, 0x2c), X = 14, Y = 12,
                Pages = [new() { Commands = [EventCommand.Say("The pass is closed.")] },
                    new() { Switch1 = book.Switches.Count, Commands = [EventCommand.Say("You may pass.")] }] });
        });
        Pump(w.Open(map)); Settle();
        string before = w.BookModel.ToJson();
        Check(FindControl<ToggleButton>("MapEventBrowse").IsChecked == true && Rows().Any(b => b.Tag is MapEvent { Source: ScriptRef r } && r.Id == id), "map events are discoverable without opening the object catalog");
        Check(Rows().Count == w.OpenEvents.Count, "the browser retains all loaded map objects and references");
        var search = w.GetVisualDescendants().OfType<TextBox>().Single(b => b.Watermark as string == "Find an event on this map…");
        search.Text = "Gate keeper"; Settle();
        Check(Rows().Count == 1, "search narrows the current map without changing it");
        Click(Rows().Single());
        Check(w.ChosenEventTitle == "Gate keeper" && FindControl<Button>("MapEventCommands").IsEnabled, "selecting a list entry finds it and opens its inspector");
        Check(Rows().Single().IsChecked == true && w.BookModel.ToJson() == before, "selection stays synchronized and browsing preserves data");
        search.Text = ""; Settle();
        Click(FindControl<ToggleButton>("MapEventCatalog"));
        Check(FindControl<ToggleButton>("MapEventCatalog").IsChecked == true && Rows().Count == 0, "the full object catalog remains directly available");
        Click(FindControl<ToggleButton>("MapEventBrowse"));
        Check(Rows().Count == w.OpenEvents.Count, "returning from the catalog restores the event list");
        var menu = (StackPanel)((Flyout)FindControl<Button>("MapNewEvent").Flyout).Content;
        Check(menu.Children.OfType<Button>().Count() == MainWindow.QuickEvents.Length + 1, "new event offers all existing templates plus a blank event");
        Click(menu.Children.OfType<Button>().Single(b => b.Name == "EventPreset_person"));
        Check(w.EventPlacementActive && Words(w, "Placing Person"), "choosing a template visibly enters placement without creating an event");
        w.TestKey(Avalonia.Input.Key.Escape, KeyModifiers.None); Settle();
        Check(!w.EventPlacementActive && w.BookModel.ToJson() == before, "Escape cancels placement without touching the project");

        bool editorOpened = false;
        w.TestEventWindow = win => {
            editorOpened = true; win.Show(); Settle();
            Check(Words(win, "When it runs") && Words(win, "What happens") && Words(win, "Always available"), "the editor exposes trigger, conditions and ordered commands together");
            Check(win.AcceptLabel == "Done" && Words(win, "Save the project"), "returning to the map and saving the project are clearly distinguished");
            Snap(win, Path.Combine(folder, "new-person-editor.png"));
            win.Close();
        };
        int person = Array.FindIndex(MainWindow.QuickEvents, q => q.Kind == "person") + 1;
        w.BeginEventPlacement(person);
        Pump(w.Put(new(MainWindow.PlaceKind.Script, person, "Person"), new PixelPoint(8, 8))); Settle();
        Check(editorOpened && !w.EventPlacementActive && w.BookModel.ToJson() == before, "cancelling a new event removes its draft and ends placement");

        w.TestPickCommand = () => "text";
        w.TestCommandWindow = win => { win.Show(); Settle(); win.GetVisualDescendants().OfType<TextBox>().First(t => t.Name != "CommandSearch").Text = "The path leads to the next map."; Settle(); win.TestOk(); };
        w.TestEventWindow = win => {
            win.Show(); Settle();
            Press(win, "Add command"); Settle();
            Check(w.BookModel.Events.Last().Pages[0].Commands.Count == 2, "the visible Add command action inserts an editable command");
            Check(w.TestCommandListBox.Items.OfType<ListBoxItem>().Any(i => i.Content is TextBlock { TextWrapping: Avalonia.Media.TextWrapping.Wrap }), "command rows wrap instead of hiding long text");
            Check(Words(win, "for an adventure.") && Words(win, "The path leads to the next map."), "dialogue shows every authored line rather than only the first line");
            win.TestOk();
        };
        Click(FindControl<ToggleButton>("MapEventCatalog"));
        w.GetVisualDescendants().OfType<TextBox>().Single(b => b.Watermark as string == "Find tiles and objects…").Text = "Octorok";
        Settle();
        w.BeginEventPlacement(person);
        Pump(w.Put(new(MainWindow.PlaceKind.Script, person, "Person"), new PixelPoint(8, 8))); Settle();
        w.TestEventWindow = null; w.TestPickCommand = null; w.TestCommandWindow = null;
        string created = w.BookModel.ToJson();
        Check(!w.EventPlacementActive && w.ChosenEventTitle == "Person" && w.BookModel.Events.Last().Pages[0].Commands.Count == 2, "Done returns to the newly created event in selection mode");
        Check(FindControl<ToggleButton>("MapEventBrowse").IsChecked == true, "creating from a filtered catalog returns to the map event list");
        Check(Rows().Any(b => b.Tag is MapEvent { Title: "Person" } && b.IsChecked == true), "the newly created event appears selected in the browser");
        Pump(w.UndoStep(true)); Settle();
        Check(w.BookModel.ToJson() == before && !Rows().Any(b => b.Tag is MapEvent { Title: "Person" }), "one undo removes the complete new event and refreshes the list");
        Pump(w.UndoStep(false)); Settle();
        Check(w.BookModel.ToJson() == created, "redo restores the event with all its commands");

        w.TestEventWindow = win => {
            win.Show(); Settle();
            var tab = win.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Content as string == "2 · Opened the mountain pass");
            Click(tab);
            Check(Words(win, "Opened the mountain pass") && win.GetVisualDescendants().OfType<Expander>().Single(e => e.Name == "EventConditions1").IsExpanded, "state pages name their condition and expose active requirements");
            var appearance = win.GetVisualDescendants().OfType<Expander>().Single(e => e.Name == "EventAppearance");
            appearance.IsExpanded = true; win.Rebuild(); Settle();
            Check(win.GetVisualDescendants().OfType<Expander>().Single(e => e.Name == "EventAppearance").IsExpanded, "expanded appearance settings survive rebuilding the editor");
            win.Width = 950; Settle(); Snap(win, Path.Combine(folder, "state-page-editor.png")); win.Close();
        };
        Pump(w.EditEvent(w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == id))); Settle(); w.TestEventWindow = null;
        Check(w.BookModel.ToJson() == created, "inspecting state pages does not change saved commands");
        Check(w.Save() && EventBook.Beside(w.DataPath).ToJson() == created, "new events survive saving and reloading");
        Snap(w, Path.Combine(folder, "map-event-workflow.png"));
        log($"Event workflow: {count} passed");
    }
}
