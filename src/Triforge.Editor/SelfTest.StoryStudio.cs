using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Headless;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void StoryStudioTest(MainWindow w, string folder, Action<string> log)
    {
        void Check(bool ok, string test)
        {
            if (!ok) throw new InvalidOperationException("Story Studio: " + test);
            log("PASS Story Studio " + test);
        }
        void Settle() { for (int i = 0; i < 8; i++) Pump(Task.Delay(25)); }

        const int area = 0x2c;
        var map = Find(w.Maps, MapKind.Area, area);
        w.Select(map); Pump(w.Open(map)); Settle();
        int beacon = 0, gate = 0, guide = 0;
        w.TestBook(book =>
        {
            int Add(string name, int x, int y, EventPage page)
            {
                int id = book.NewEventId();
                book.Events.Add(new ScriptEvent
                {
                    Id = id, Name = name, Map = EventBook.MapKey(false, area),
                    X = x, Y = y, Pages = [page]
                });
                return id;
            }
            book.Switches.Add("Beacon lit");
            int lit = book.Switches.Count;
            beacon = Add("Light the beacon", 6, 13, new EventPage { Commands = { EventCommand.SetSwitch(lit, true) } });
            gate = Add("Open the hill gate", 13, 18, new EventPage
            {
                Switch1 = lit, Commands = { EventCommand.Say("The path is clear.") }
            });
            guide = Add("Meet the guide", 21, 9, new EventPage
            {
                Sprite=0x73, Trigger = EventTrigger.Call, Commands = { EventCommand.Say("Follow me to the summit.") }
            });
        });
        bool Linked(int from, int to) => w.StoryEdges().Any(edge => edge.From == from && edge.To == to);
        string before = w.BookModel.ToJson();
        w.ShowStory(gate); Settle();
        w.GetVisualDescendants().OfType<ComboBox>().Single(c=>c.Name=="StoryLayout").SelectedIndex=0; Settle();
        Check(w.GetVisualDescendants().OfType<Control>().Count(c=>c.Name=="EventThumbnail")>=4, "list and page trigger thumbnails");
        Check(w.GetVisualDescendants().OfType<Control>().Any(c=>c.Name=="StoryInspectorSizer"), "adjustable inspector");
        Check(Linked(beacon, gate) && !Linked(gate, beacon) && !Linked(gate, guide), "directed switch dependency");
        void Click(string name)
        {
            if(name=="StoryConnect") {w.GetVisualDescendants().OfType<Expander>().Single(e=>e.Name=="StoryConnections").IsExpanded=true;Settle();}
            var button = w.GetVisualDescendants().OfType<Button>().Single(x => x.Name == name && x.IsEffectivelyVisible);
            button.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Settle();
        }
        void Drag(Point start,Point finish)
        {
            w.MouseMove(start);
            w.MouseDown(start,MouseButton.Left);
            w.MouseMove(start+(finish-start)*.5);
            w.MouseMove(finish);
            w.MouseUp(finish,MouseButton.Left);
            Settle();
        }
        MainWindow.StoryGraph Graph() => w.GetVisualDescendants().OfType<MainWindow.StoryGraph>().Single();
        MainWindow.StorySurface Surface() => w.GetVisualDescendants().OfType<MainWindow.StorySurface>().Single();
        Point Card(int id) => Graph().TranslatePoint(Graph().CardCenter(id),w).Value;
        Point Tile(int x,int y) => Surface().TranslatePoint(Surface().Center(x,y),w).Value;
        Pump(Surface().Pending); Settle();
        var create=w.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="StoryAdd");
        Drag(create.TranslatePoint(new Rect(create.Bounds.Size).Center,w).Value,Tile(11,15));
        Check(w.GetVisualDescendants().OfType<TextBox>().Any(b=>b.Name=="DraftName"),"drag new event from toolbar onto map");
        Click("DraftCancel"); Pump(Surface().Pending); Settle();
        var was=Card(guide);
        Drag(was,was+new Point(-18,38));
        Check(Card(guide)!=was && w.BookModel.ToJson()==before,"drag rearranges a node without editing game data");
        Graph().Arrange(); Settle();
        Drag(Card(guide),Tile(15,20));
        Check(w.BookModel.Events.Single(e=>e.Id==guide) is { X:15, Y:20 },"drag graph card onto a real map tile");
        Pump(w.UndoStep(true)); w.ShowStory(gate); Settle();
        Pump(Surface().Pending);
        Drag(Tile(21,9),Tile(17,11));
        Check(w.BookModel.Events.Single(e=>e.Id==guide) is { X:17, Y:11 },"drag map pin onto another tile");
        Pump(w.UndoStep(true)); w.ShowStory(gate); Settle();
        Drag(Card(gate),Card(guide));
        Check(w.BookModel.ToJson()==before && w.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="StoryAppend" && b.IsEffectivelyVisible),"card to card opens review without a data edit");
        Click("StoryStop");
        Click("StoryConnect");
        Click($"StoryEvent{guide}");
        Check(before == w.BookModel.ToJson(), "target selection leaves the draft unchanged");
        Click("StoryAppend");
        Check(Linked(gate, guide), "add event call");
        var commands = w.BookModel.Events.Single(e => e.Id == gate).Pages[0].Commands;
        Check(commands.Count == 2 && commands[0].Op == "text" && commands[1].Op == "callevent" &&
            commands[1].Arg(0) == guide && Linked(gate, guide), "call follows existing dialogue");
        string after = w.BookModel.ToJson();
        Check(!w.LinkStory(gate, guide, 0) && !w.LinkStory(guide, gate, 0) && !w.LinkStory(guide, guide, 0) &&
            after == w.BookModel.ToJson(), "duplicate and recursive calls refused without edits");
        Pump(w.UndoStep(true)); Settle();
        Check(w.BookModel.ToJson() == before && !Linked(gate, guide) && Linked(beacon, gate), "undo only the call");
        Pump(w.UndoStep(false)); Settle();
        Check(w.BookModel.ToJson() == after && Linked(gate, guide), "redo the call");
        w.ShowStory(gate); Settle();
        Snap(w, Path.Combine(folder, "story.png"));
        bool opened = false;
        w.TestEventWindow = window => { opened = true; window.Show(); window.Close(); };
        try { Click("StoryEdit"); for (int n = 0; n < 15 && !opened; n++) Settle(); }
        finally { w.TestEventWindow = null; }
        Settle();
        Check(opened && w.BookModel.ToJson() == after, "open and cancel the actual event editor");

        w.ShowStoryOnWorld(gate); Settle();
        var view = w._overview?.View;
        Check(view != null && view.ShowStories && view.Selected?.Id == area && view.FocusedStory?.Id == gate,
            "world focuses the requested event");
        Check(view.StoryAt(new Avalonia.Point(view.Bounds.Width / 2, view.Bounds.Height / 2))?.Id == gate,
            "focused event can be picked at center");
        Pump(w._overview.Pending); Settle();
        Snap(w, Path.Combine(folder, "world-story.png"));
        w.ShowEditor();
        Pump(w.LocateStory(gate)); Settle();
        Check(w.OpenNode.Kind == MapKind.Area && w.OpenNode.Id == area && w.ChosenEventTitle == "Open the hill gate",
            "locate selects the map event");
        Check(w.BookModel.ToJson() == after, "navigation preserves edits");
        Snap(w, Path.Combine(folder, "map-story.png"));
        Check(w.Save() && EventBook.Beside(w.DataPath).ToJson() == after, "saved story reopens with both links");
        w.TestBook(book =>
        {
            book.Common.Add(new CommonEvent { Id = beacon, Name = "Signal", Trigger = EventTrigger.Parallel, Switch = 1 });
            book.Common.Add(new CommonEvent { Id = gate, Name = "Shared", Trigger = EventTrigger.Call });
        });
        w.ShowStory(guide); Settle();
        Click("StoryConnect"); Click($"StoryEvent{-beacon}"); Click("StoryAppend");
        Check(Linked(guide, -beacon) && !Linked(guide, beacon) && Linked(beacon, -beacon), "common call and switch keep separate IDs");
        Check(w.LinkStory(-beacon, -gate, 0) && Linked(-beacon, -gate) && !w.LinkStory(-gate, gate, 0), "common call and mixed cycle guard");
        Check(w.LinkStory(-gate, beacon, 0) && Linked(-gate, beacon), "common calls map event");
        string mixed = w.BookModel.ToJson();
        w.ShowStory(-gate); Settle();
        bool selected = false;
        w.TestPropertiesWindow = window =>
        {
            window.Show(); Settle();
            selected = window.GetVisualDescendants().OfType<ListBox>().Any(list => list.SelectedIndex == 1);
            window.Close();
        };
        try { Click("StoryEdit"); }
        finally { w.TestPropertiesWindow = null; }
        Check(selected && mixed == w.BookModel.ToJson(), "common editor opens selected row and cancel preserves book");
        Check(w.Save() && EventBook.Beside(w.DataPath).ToJson() == mixed, "mixed links persist");
        T Field<T>(string key) where T : Control => w.GetVisualDescendants().OfType<T>().Single(t => t.Name == key);
        void ApplyDraft()
        {
            Click("DraftApply");
            for (int i = 0; i < 20 && w.GetVisualDescendants().Any(c => c is Button b && b.Name == "DraftApply"); i++) Settle();
            Check(!w.GetVisualDescendants().Any(c => c is Button b && b.Name == "DraftApply"), "inspector returned to graph");
        }
        w.ShowStory(gate); Settle();
        Click("StoryQuick");
        Field<TextBox>("DraftName").Text = "Uncommitted";
        var triggerBox=Field<ComboBox>("DraftTrigger");
        triggerBox.SelectedIndex=triggerBox.Items.Cast<string>().ToList().IndexOf("Hit by a weapon or tool");Settle();
        Check(Field<ComboBox>("DraftHitBy").Items.Cast<string>().Contains("Hammer"),"hit selector exposes hammer and other attacks");
        Check(w.GetVisualDescendants().OfType<Control>().Any(c=>c.Name=="TriggerThumbnail"),"selected trigger has a thumbnail");
        Snap(w,Path.Combine(folder,"hit-trigger.png"));
        Click("DraftAdditem");
        Click("DraftCancel");
        Check(mixed == w.BookModel.ToJson(), "inspector cancel preserves commands and names");
        Click("StoryQuick");
        Field<TextBox>("DraftName").Text = "Hill gate";
        Field<ComboBox>("DraftTrigger").SelectedIndex = 1; Settle();
        Click("DraftAction0");
        Field<TextBox>("DraftText0").Text = "The beacon is lit. Follow the trail!";
        Settle();
        Snap(w, Path.Combine(folder, "inspector.png"));
        Click("DraftAddrupees");
        Field<NumericUpDown>("DraftArg2_0").Value = 25;
        ApplyDraft();
        var edited = w.BookModel.Events.Single(e => e.Id == gate);
        var changed = edited.Pages[0];
        Check(edited.Name == "Hill gate" && changed.Trigger == EventTrigger.Touch && changed.Switch1 == 1 &&
            changed.Commands[0].T.StartsWith("The beacon") && changed.Commands[2].Arg(0) == 25 && Linked(gate, guide),
            "inline trigger, dialogue and reward preserve condition and call");
        Pump(w.UndoStep(true)); Settle();
        Check(w.BookModel.ToJson() == mixed, "one undo for inspector edits");
        Pump(w.UndoStep(false)); Settle();
        w.ShowStory(-gate); Settle();
        Click("StoryQuick"); Click("DraftAddtext");
        Field<TextBox>("DraftText1").Text = "Shared dialogue";
        Settle(); ApplyDraft();
        Check(w.BookModel.Common.Single(c => c.Id == gate).Commands.Last().T == "Shared dialogue", "edit shared event inline");
        w.ShowEditor();
        Pump(w.Put(new MainWindow.PlaceBrush(MainWindow.PlaceKind.Script, -1, "Story event"), new Avalonia.PixelPoint(7, 8)));
        Settle();
        Field<TextBox>("DraftName").Text = "Village welcome";
        Click("DraftAddtext");
        Field<TextBox>("DraftText0").Text = "Welcome to the village.";
        Settle(); Click("DraftOnce"); ApplyDraft();
        var welcome = w.BookModel.Events.Single(e => e.Name == "Village welcome");
        Check(welcome.Pages.Count == 2 && welcome.Pages[1].SelfSwitch == "A" && welcome.Pages[0].Commands.Last().Op == "selfswitch", "run once creates follow-up page");
        Check(w.BookModel.Events.Any(e => e.Name == "Village welcome" && e.X == 7 && e.Y == 8), "place and author a map event inline");
        Click("StoryNewCommon");
        Field<TextBox>("DraftName").Text = "Return home";
        var menu = Field<ComboBox>("DraftLibrary");
        menu.SelectedIndex = menu.Items.Cast<string>().ToList().FindIndex(x => x.Contains("Transfer Link"));
        Settle();
        Field<ComboBox>("DraftDestination").SelectedIndex = 2; Settle();
        Field<NumericUpDown>("DraftX").Value = 5;
        ApplyDraft();
        var warp = w.BookModel.Common.Single(e => e.Name == "Return home").Commands.Single();
        Check(warp.Op == "transfer" && warp.Arg(0) == 2 && warp.Arg(2) == 5, "new common event with room transfer");
        Check(w.Save() && EventBook.Beside(w.DataPath).ToJson() == w.BookModel.ToJson(), "inline changes persist");
        var giver = new ScriptEvent { Id = w.BookModel.NewEventId(), Map = EventBook.MapKey(false, area),
            Pages = [new EventPage { Commands = [new EventCommand("item", null, (int)ReceiptId.Hammer),
                new EventCommand("transfer", null, 2, 0x12, 5, 6, 0, 0)] }] };
        w.BookModel.Events.Add(giver);
        var arrival = new ScriptEvent { Id = w.BookModel.NewEventId(), Map = EventBook.MapKey(true, 0x12),
            Pages = [new EventPage { Item = (int)ItemId.Hammer, Trigger = EventTrigger.Enter }] };
        w.BookModel.Events.Add(arrival);
        string beforeGraph = w.BookModel.ToJson();
        var reasons = w.StoryEdges().Where(x => x.From == giver.Id && x.To == arrival.Id).Select(x => x.Label).ToList();
        Check(reasons.Contains("Item / Hammer") && reasons.Contains("Arrival / on entry") && reasons.Count == 2
            && beforeGraph == w.BookModel.ToJson(), "item and arrival dependencies coexist without changing commands");
        w.BookModel.Events.Remove(arrival);
        w.BookModel.Events.Remove(giver);
        // Exercise the reading and multi-map authoring workflow through its controls.
        w.ShowStory(guide); Settle();
        Field<ComboBox>("StoryLayout").SelectedIndex = 3; Settle();
        string workflowBefore = w.BookModel.ToJson();
        Check(w.GetVisualDescendants().Any(c => c is Control { Name: "StoryOutline" }), "story reading surface available beside map");
        Field<TextBox>("StorySearch").Text = "summit Follow"; Settle();
        Check(w.GetVisualDescendants().OfType<Button>().Any(b => b.Name == "OutlineEvent" + guide), "outline search finds dialogue with unordered terms");
        Check(w.BookModel.ToJson() == workflowBefore, "reading and searching do not create executable pages");
        Field<TextBox>("StorySearch").Text = ""; Settle();
        Click("OutlineAction" + guide + "_0_0");
        Check(Field<TextBox>("DraftText0").Text == "Follow me to the summit." &&
            Field<Control>("StoryDraftWorkspace").Bounds.Width > 800, "action opens a wide contextual draft at the selected command");
        Click("DraftCancel");
        Click("StoryContinue");
        Field<TextBox>("DraftName").Text = "Uncommitted follow-up";
        Click("DraftCancel");
        Check(w.BookModel.ToJson() == workflowBefore, "cancel continuation leaves events, IDs and switches unchanged");
        Click("StoryContinue");
        Field<TextBox>("DraftName").Text = "At the sanctuary";
        Field<TabControl>("SceneWorkspaceTabs").SelectedIndex=1; Settle();
        var destinations = Field<ComboBox>("DraftMap");
        destinations.SelectedIndex = destinations.Items.Cast<string>().ToList().FindIndex(s => s.Contains("room:012")); Settle();
        Field<TextBox>("DraftText0").Text = "You reached the sanctuary.";
        Settle(); Snap(w, Path.Combine(folder, "scene-workspace.png"));
        ApplyDraft();
        var continuation = w.BookModel.Events.Single(e => e.Name == "At the sanctuary");
        int bridge = continuation.Pages[0].Switch1;
        Check(continuation.Map == "room:012" && continuation.Pages[0].Trigger == EventTrigger.Enter && bridge > 0 &&
            continuation.Pages.Count == 2 && continuation.Pages[1].SelfSwitch == "A" &&
            w.BookModel.Events.Single(e => e.Id == guide).Pages[0].Commands.Last() is { Op: "switch" } enable && enable.Arg(0) == bridge,
            "continuation runs once on destination entry after source enables it");
        string workflowAfter = w.BookModel.ToJson();
        Pump(w.UndoStep(true)); Settle();
        Check(w.BookModel.ToJson() == workflowBefore, "one undo removes continuation and its bridge without touching source actions");
        Pump(w.UndoStep(false)); Settle();
        Check(w.BookModel.ToJson() == workflowAfter && w.Save() && EventBook.Beside(w.DataPath).ToJson() == workflowAfter,
            "continuation redo and save/reopen retain map, pages and dependency");
        w.ShowStory(guide); Settle();
        Field<ComboBox>("StoryMapRange").SelectedIndex = 2; Settle();
        Field<ComboBox>("StoryScope").SelectedIndex = 3; Settle();
        Field<ComboBox>("StoryLayout").SelectedIndex = 4; Settle();
        Snap(w, Path.Combine(folder, "story-outline.png"));
    }
}
