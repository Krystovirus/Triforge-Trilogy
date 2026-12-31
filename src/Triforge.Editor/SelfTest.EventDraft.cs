using System.Diagnostics;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void EventDraftTest(MainWindow w, string folder, Action<string> log)
    {
        int count = 0;
        void Check(bool good, string label) { if (!good) throw new InvalidOperationException(label); log($"PASS Event draft {++count:00}: {label}"); }
        void Settle() => Pump(Task.Delay(100));
        T Control<T>(Control root, string name) where T : Control => root.GetVisualDescendants().OfType<T>().Single(c => c.Name == name && c.IsEffectivelyVisible);
        void Click(Button button) { button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Settle(); }
        var map = Find(w.Maps, w.EmptyProject ? MapKind.Field : MapKind.Area, w.EmptyProject ? 1 : 0x2c);
        Pump(w.Open(map)); Pump(w.EnterMapEvents()); Settle();
        int id = 0, flag = 0;
        w.TestBook(book => {
            book.Switches.Add("The bridge is open"); flag = book.Switches.Count;
            id = book.NewEventId();
            book.Events.Add(new ScriptEvent { Id = id, Name = "Bridge guide", X = 10, Y = 10,
                Map = w.EmptyProject ? EventBook.FieldKey(1) : EventBook.MapKey(false, 0x2c),
                Pages = [new() { Sprite = 0x28, Commands = [EventCommand.Say("The bridge is closed.\nCome back tomorrow.")] },
                    new() { Switch1 = flag, Commands = [EventCommand.Say("The bridge is open.")] }] });
        });
        Pump(w.Open(map)); Settle();
        MapEvent Mark() => w.OpenEvents.Single(e => e.Source is ScriptRef r && r.Id == id);
        ScriptEvent Event() => w.BookModel.Events.Single(e => e.Id == id);
        w.FocusMapEvent(Mark()); Settle();
        Check(w.Save(), "fixture saved before editing");
        string saved = w.BookModel.ToJson();
        int journal = w.JournalAt;
        var dialogue = Control<TextBox>(w, "InlineEventDialogue");
        Check(dialogue.Text.Contains("\nCome back tomorrow.") && dialogue.AcceptsReturn, "the map inspector exposes every dialogue line in an editable field");
        dialogue.Focus(); dialogue.Text = "Wait here."; dialogue.Text = "Wait here.\nThe bridge opens at dawn."; Settle();
        Check(Event().Pages[0].Commands[0].T == dialogue.Text && w.Unsaved, "typing updates the event and visibly marks the project unsaved");
        Check(w.JournalAt == journal, "typing stays in one editing session");
        Control<Button>(w, "MapEventCommands").Focus(); Settle();
        Check(w.JournalAt == journal + 1 && w.UndoLabel(true) == "Edit dialogue", "leaving the dialogue creates one undo step");
        Pump(w.UndoStep(true)); Settle();
        Check(w.BookModel.ToJson() == saved, "one undo restores all the dialogue text");
        Pump(w.UndoStep(false)); Settle();
        Check(Event().Pages[0].Commands[0].T == "Wait here.\nThe bridge opens at dawn.", "redo restores the complete dialogue edit");
        w.FocusMapEvent(Mark()); Settle();
        dialogue = Control<TextBox>(w, "InlineEventDialogue"); dialogue.Focus(); dialogue.Text += "\nBring a lantern.";
        Check(w.Save() && !w.Unsaved && EventBook.Beside(w.DataPath).Events.Single(e => e.Id == id).Pages[0].Commands[0].T.EndsWith("Bring a lantern."),
            "saving while typing commits and writes the current text");
        journal = w.JournalAt;
        Control<Button>(w, "MapEventCommands").Focus(); Settle();
        Check(w.JournalAt == journal && !w.Unsaved, "leaving a saved field creates no duplicate undo step");
        dialogue = Control<TextBox>(w, "InlineEventDialogue"); dialogue.Focus(); dialogue.Text += "\nA map change keeps this.";
        Pump(w.Open(map)); Settle();
        Check(Event().Pages[0].Commands[0].T.EndsWith("A map change keeps this.") && w.JournalAt == journal + 1, "changing the view commits inline text instead of losing it");
        Pump(w.UndoStep(true)); Settle();
        Check(!Event().Pages[0].Commands[0].T.Contains("A map change"), "view-change commit remains undoable");
        w.FocusMapEvent(Mark()); Settle();
        Snap(w, Path.Combine(folder, "inline-dialogue.png"));
        saved = w.BookModel.ToJson();
        string diskBefore = EventBook.Beside(w.DataPath).ToJson();
        string startBefore = w.TestStartText;
        int beforeDraft = w.JournalAt;
        var gameFolderBefore = MainWindow.GameFolderOverride;
        var rootBefore = MainWindow.TestRootOverride;
        string stub = Path.Combine(folder, "draft-game-stub"); Directory.CreateDirectory(stub);
        File.WriteAllText(Path.Combine(stub, OperatingSystem.IsWindows() ? "Triforge.exe" : "Triforge"), "");
        MainWindow.GameFolderOverride = stub;
        MainWindow.TestRootOverride = Path.Combine(folder, "draft-test");
        ProcessStartInfo launched = null;
        w.TestStart = start => launched = start;
        try
        {
            w.TestEventWindow = win => {
                win.Show(); Settle();
                var preview = Control<EventMapPreview>(win, "EventMapPreview");
                Check(preview.Map != null && preview.EventTile == new PixelPoint(10, 10), "the editor shows the event's real map location");
                Check(preview.TestTile is { } tile && w.WallAt(false, tile.X, tile.Y) == null, "a nearby test start is suggested outside known walls");
                var selected = preview.TestTile.Value;
                Check(preview.TileAt(preview.PointAt(selected)) == selected, "preview pointer coordinates map back to the marked tile");
                preview.Pick(new PixelPoint(-1, -1)); Settle();
                Check(preview.TestTile == selected && Control<TextBlock>(win, "EventDraftStatus").Text.Contains("inside"), "invalid test starts are rejected with a visible explanation");
                preview.Pick(selected); Settle();
                Check(w.TestStartText == startBefore && w.BookModel.ToJson() == saved, "choosing a temporary start changes no project data");
                Control<NumericUpDown>(win, "EventDraftX").Value = 11; Settle();
                Check(preview.EventTile.X == 11, "moving the event updates its map marker immediately");
                var page = win.GetVisualDescendants().OfType<ToggleButton>().Single(b => b.Content as string == "2 · The bridge is open");
                selected = preview.TestTile.Value;
                Click(page);
                preview = Control<EventMapPreview>(win, "EventMapPreview");
                Check(preview.TestTile == selected, "the chosen test start survives changing state pages");
                win.GetVisualDescendants().OfType<TextBox>().Single(t => t.Text == "Bridge guide").Text = "Unsaved bridge guide";
                Settle();
                string draft = w.BookModel.ToJson();
                Click(Control<Button>(win, "TestEventDraft")); Pump(w.EventDraftTestAction); Settle();
                Check(w.EventDraftTestAction.Result && launched != null, "Test draft prepares and requests the matching game without closing the event");
                Check(win.IsVisible && !win.Ok && w.BookModel.ToJson() == draft && w.JournalAt == beforeDraft, "testing does not apply or close the event draft");
                Check(EventBook.Beside(w.DataPath).ToJson() == diskBefore && w.TestStartText == startBefore, "testing preserves saved event data and the project's game start");
                string copiedData = launched.ArgumentList[launched.ArgumentList.IndexOf("--assets") + 1];
                var copy = EventBook.Beside(copiedData).Events.Single(e => e.Id == id);
                Check(copy.Name == "Unsaved bridge guide" && copy.X == 11, "the disposable test copy contains the unsaved draft");
                Check(copy.Pages.Count == 2 && copy.Pages[1].Switch1 == flag && copy.Pages.All(p => p.Trigger == EventTrigger.Action), "test preserves normal page conditions and triggers instead of forcing the selected page");
                string target = launched.ArgumentList.Single(a => a.StartsWith("--TF_TESTHERE="));
                Check(target.Contains($":{selected.X}:{selected.Y}:") && target.StartsWith(w.EmptyProject ? "--TF_TESTHERE=m:" : "--TF_TESTHERE=a:"), "the test starts on the chosen tile in the correct map context");
                Check(launched.ArgumentList.Contains("--profile") && copiedData != w.DataPath, "the test uses separate copied data and a test profile");
                win.Width = 950; Settle();
                var list = w.TestCommandListBox;
                var add = Control<Button>(win, "AddEventCommand");
                Check(list.TranslatePoint(default, win).Value.Y + list.Bounds.Height <= add.TranslatePoint(default, win).Value.Y,
                    "the narrow editor keeps commands above their toolbar without overlapping");
                Snap(win, Path.Combine(folder, "event-draft-narrow.png"));
                win.Width = 1180; Settle(); Snap(win, Path.Combine(folder, "event-draft-editor.png"));
                Click(Control<Button>(win, "StopEventDraftTest"));
                Check(Control<TextBlock>(win, "EventDraftStatus").Text.Contains("Continue editing"), "stopping the test keeps the draft ready to edit");
                win.CloseNow();
            };
            Pump(w.EditEvent(Mark())); Settle();
            launched = null;
            var preparation = new TaskCompletionSource();
            w.BeforeTestCopy = () => preparation.Task;
            w.TestEventWindow = win => {
                win.Show(); Settle();
                Control<Button>(win, "TestEventDraft").RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                Check(!w.EventDraftTestAction.IsCompleted, "a pending draft test can still be cancelled");
                win.CloseNow();
            };
            Pump(w.EditEvent(Mark())); preparation.SetResult(); Pump(w.EventDraftTestAction); Settle();
            Check(!w.EventDraftTestAction.Result && launched == null, "closing the draft during preparation never launches a stale test");
        }
        finally { w.TestEventWindow = null; w.TestStart = null; w.BeforeTestCopy = null; w.StopTest(); MainWindow.GameFolderOverride = gameFolderBefore; MainWindow.TestRootOverride = rootBefore; }
        Check(w.BookModel.ToJson() == saved && w.JournalAt == beforeDraft, "cancelling a tested draft restores the event without creating an undo step");
        Check(EventBook.Beside(w.DataPath).ToJson() == diskBefore, "cancelling after testing leaves the saved project untouched");
        log($"Event draft: {count} passed");
    }
}
