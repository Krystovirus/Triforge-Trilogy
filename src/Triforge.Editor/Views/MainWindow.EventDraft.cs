using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private EventMapPreview _eventMapPreview;
    private PixelPoint? _eventTestStart;
    private TextBlock _eventDraftReading, _eventTestLocation;
    private bool _eventTestStarted;
    private int _eventDraftTestGeneration;
    internal Task<bool> EventDraftTestAction { get; private set; } = Task.FromResult(false);

    private string EventTestStartProblem(PixelPoint tile)
    {
        if (_openPicture == null || tile.X < 0 || tile.Y < 0 || tile.X >= _openPicture.Picture.Width / 16 || tile.Y >= _openPicture.Picture.Height / 16)
            return "Choose a test start inside this map.";
        return WallAt(_open.Kind == MapKind.Room, tile.X, tile.Y);
    }

    private PixelPoint? NearbyEventStart(ScriptEvent ev)
    {
        for (int distance = 2; distance <= 5; distance++)
        foreach (var offset in new[] { new PixelPoint(0, distance), new PixelPoint(-distance, 0), new PixelPoint(distance, 0), new PixelPoint(0, -distance) })
        {
            var tile = new PixelPoint(ev.X + offset.X, ev.Y + offset.Y);
            if (EventTestStartProblem(tile) == null && !_events.Any(e => e.X == tile.X && e.Y == tile.Y)) return tile;
        }
        return null;
    }

    private void MoveDraftLocation(ScriptEvent ev)
    {
        _eventTestStart = NearbyEventStart(ev);
        if (_eventMapPreview != null)
        {
            _eventMapPreview.EventTile = new PixelPoint(ev.X, ev.Y);
            _eventMapPreview.TestTile = _eventTestStart;
            _eventMapPreview.InvalidateVisual();
        }
        ShowEventTestLocation();
    }

    private void ShowEventTestLocation()
    {
        if (_eventTestLocation != null) _eventTestLocation.Text = _eventTestStart is { } at
            ? $"Test start: {at.X}, {at.Y}" : "Click the preview to choose a test start.";
    }

    private void EventDraftStateChanged(object sender, AvaloniaPropertyChangedEventArgs change)
    {
        if (_eventTestStarted && _eventDraftReading != null && change.Property == TextBlock.TextProperty)
            _eventDraftReading.Text = _state.Text;
    }

    private Control EventDraftContext(EventWindow window, ScriptEvent ev, EventPage page)
    {
        var preview = _eventMapPreview = new EventMapPreview { Name = "EventMapPreview", Map = _map.Bitmap, Upper = _map.Upper,
            EventTile = new PixelPoint(ev.X, ev.Y), TestTile = _eventTestStart,
            Neighbors = _events.Where(e => e.Source is not ScriptRef r || r.Id != ev.Id).Select(e => new PixelPoint(e.X, e.Y)).ToList() };
        async Task Picture()
        {
            if (page.Sprite < 0) return;
            var image = await SpritePreview(page.Sprite, page.EnemyVariant);
            preview.Actor = image; preview.InvalidateVisual();
        }
        _ = Picture();
        var play = new Button { Name = "TestEventDraft", Content = "▶ Test draft · F9", Classes = { "gold" },
            HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Center };
        ToolTip.SetTip(play, "F9: run a temporary copy with these edits. Keep this event editor open; the project's start and saved data stay unchanged.");
        var stop = new Button { Name = "StopEventDraftTest", Content = "Stop test", HorizontalAlignment = HorizontalAlignment.Stretch };
        stop.Click += (_, _) => { _eventDraftTestGeneration++; StopTest(); _eventTestStarted = true; _state.Text = "Test stopped. Continue editing this draft."; };
        play.Click += async (_, _) =>
        {
            play.IsEnabled = false;
            try { EventDraftTestAction = RunEventDraftTest(window, ev); await EventDraftTestAction; }
            finally { play.IsEnabled = true; }
        };
        _eventTestLocation = new TextBlock { Name = "EventTestLocation", TextWrapping = TextWrapping.Wrap, FontSize = 12 };
        ShowEventTestLocation();
        _eventDraftReading = new TextBlock { Name = "EventDraftStatus", Text = _eventTestStarted ? _state.Text : "Normal triggers and page conditions apply in the test.",
            TextWrapping = TextWrapping.Wrap, FontSize = 12, Foreground = Ui.Muted };
        preview.Picked += tile =>
        {
            if (EventTestStartProblem(tile) is { } why) { _eventDraftReading.Text = why; return; }
            _eventTestStart = tile; preview.TestTile = tile; preview.InvalidateVisual(); ShowEventTestLocation();
            _eventDraftReading.Text = "Temporary start selected. The project's start is unchanged.";
        };
        var controls = new StackPanel { Spacing = 6, Children = { play, stop, _eventTestLocation, _eventDraftReading } };
        var map = new StackPanel { Spacing = 5, Children = { preview, EventWindow.Note("Gold: this event · Green: test start\nClick the map preview to move the test start.") } };
        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("*,180"), ColumnSpacing = 12 };
        layout.Children.Add(map); Grid.SetColumn(controls, 1); layout.Children.Add(controls);
        return new Border { Background = Ui.Island, Padding = new Thickness(12), Margin = new Thickness(0, 0, 0, 10), Child = layout };
    }

    private async Task<bool> RunEventDraftTest(EventWindow window, ScriptEvent ev)
    {
        if (_testMaking) return false;
        _eventTestStarted = true;
        if (OpenMapKey != ev.Map) { _state.Text = "Open this event's map before testing."; return false; }
        if (_eventTestStart is not { } at) { _state.Text = "Click the map preview to choose a test start."; return false; }
        if (EventTestStartProblem(at) is { } why) { _state.Text = why; return false; }
        // FinishTest writes the current models into a disposable copy. It does not apply,
        // save or change this window's transaction, nor force the selected state page.
        int generation = ++_eventDraftTestGeneration;
        return await RunTest(at, false, continueTest: () => window.IsVisible && generation == _eventDraftTestGeneration);
    }

    private Step _inlineDialogueStep;

    private void FinishInlineDialogue()
    {
        if (_inlineDialogueStep is not { } step) return;
        _inlineDialogueStep = null;
        End(step);
    }

    private Control InlineDialogue(int id, int pageIndex, EventCommand command)
    {
        var text = new TextBox { Name = "InlineEventDialogue", Text = command.T ?? "", AcceptsReturn = true,
            TextWrapping = TextWrapping.Wrap, MinHeight = 70, MaxHeight = 190, Watermark = "What does this character say?" };
        text.PropertyChanged += (_, change) =>
        {
            if (change.Property != TextBox.TextProperty) return;
            if (text.Text == command.T || Script(id)?.Pages.ElementAtOrDefault(pageIndex)?.Commands.Contains(command) != true) return;
            _inlineDialogueStep ??= Begin("Edit dialogue", new[] { "book" });
            command.T = text.Text ?? "";
            Changed();
        };
        text.LostFocus += (_, _) => FinishInlineDialogue();
        text.DetachedFromVisualTree += (_, _) => FinishInlineDialogue();
        ToolTip.SetTip(text, "Edit dialogue here. Leaving the field keeps it as one undo step. Save writes your project to disk.");
        return text;
    }
}
