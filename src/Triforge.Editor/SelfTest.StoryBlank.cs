using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void StoryBlankTest(MainWindow w, string folder, Action<string> log)
    {
        void Check(bool ok, string message)
        {
            if (!ok) throw new InvalidOperationException("Blank story: " + message);
            log("PASS Blank story " + message);
        }
        void Settle() { for (int i = 0; i < 8; i++) Pump(Task.Delay(25)); }
        T Field<T>(string name) where T : Control => w.GetVisualDescendants().OfType<T>().Single(c => c.Name == name);
        void Click(string name)
        {
            Field<Button>(name).RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Settle();
        }
        void Apply()
        {
            Settle(); Click("DraftApply");
            for (int i = 0; i < 30 && w.GetVisualDescendants().OfType<Button>().Any(c => c.Name == "DraftApply"); i++) Settle();
            if (w.GetVisualDescendants().OfType<Button>().Any(c => c.Name == "DraftApply")) Snap(w, Path.Combine(folder, "draft-failed.png"));
            Check(!w.GetVisualDescendants().OfType<Button>().Any(c => c.Name == "DraftApply"), "draft applies and returns to story");
        }
        int second = w.MakeField("Mountain pass", 0, 30, 30, 44);
        var first = Find(w.Maps, MapKind.Field, 1);
        w.Select(first); Pump(w.Open(first));
        string before = w.BookModel.ToJson();
        w.ShowStory(0); Settle(); Pump(w.StoryIndexTask); Settle();
        Check(w.StoryIndexTask.Result.Entries.All(e => !e.Quest && e.StateId == 0 && e.Words.Length == 0) &&
            w.BookModel.ToJson() == before, "blank project never imports original story or shared dialogue");
        Check(Field<ComboBox>("StoryLayout").SelectedIndex == 3 &&
            w.GetVisualDescendants().OfType<TextBlock>().Any(t => t.Text?.Contains("no story events yet") == true), "blank project opens a useful story starting point");
        Snap(w, Path.Combine(folder, "blank-story.png"));
        Click("StoryNewScene");
        Field<TextBox>("DraftName").Text = "Welcome to the valley";
        Field<TextBox>("DraftText0").Text = "The trail begins here.";
        Apply();
        var start = w.BookModel.Events.Single();
        Check(start.Map == EventBook.FieldKey(1) && start.Pages[0].Trigger == EventTrigger.Enter && start.Pages[1].SelfSwitch == "A", "quick arrival template authors a once-only scene on the current map");
        string original = w.BookModel.ToJson();
        Click("StoryContinue");
        Field<TabControl>("SceneWorkspaceTabs").SelectedIndex=1; Settle();
        var maps = Field<ComboBox>("DraftMap");
        maps.SelectedIndex = maps.Items.Cast<string>().ToList().FindIndex(s => s.Contains("Mountain pass")); Settle();
        Field<TextBox>("DraftName").Text = "Reach the pass";
        Field<TextBox>("DraftText0").Text = "You made it through the valley.";
        Apply();
        var next = w.BookModel.Events.Single(e => e.Name == "Reach the pass");
        var assumptions = new MainWindow.PageAssumptions();
        Check(next.Map == EventBook.FieldKey(second) && assumptions.Page(next) == -1, "destination scene stays inactive until source completes");
        assumptions.Switches.Add(next.Pages[0].Switch1);
        Check(assumptions.Page(next) == 0, "saved dependency enables destination page");
        assumptions.Self.Add("A");
        Check(assumptions.Page(next) == 1, "completed destination selects its empty follow-up page");
        string completed = w.BookModel.ToJson();
        Pump(w.UndoStep(true)); Settle();
        Check(w.BookModel.ToJson() == original, "undo restores source and removes destination in one step");
        Pump(w.UndoStep(false)); Settle();
        Check(w.BookModel.ToJson() == completed && w.Save() && EventBook.Beside(w.DataPath).ToJson() == completed, "redo and save/reopen preserve the two-map scene");
        w.ShowStory(start.Id); Settle(); Field<ComboBox>("StoryMapRange").SelectedIndex = 2; Settle();
        Field<ComboBox>("StoryLayout").SelectedIndex = 4; Settle();
        Snap(w, Path.Combine(folder, "two-map-story.png"));
        w.ShowStory(start.Id); Settle(); Click("StoryQuick"); Settle();
        Click("SceneAddActor"); Settle();
        var stage=Field<MainWindow.SceneStage>("SceneStage");
        var added=stage.Actors.Single(a=>a.Id==int.MaxValue-1);
        stage.Move(added.Id,new Avalonia.PixelPoint(12,10)); Settle();
        Check(Field<TreeView>("SceneContainers").Items.Count>=3 &&
            stage.Beats.Any(b=>b.After.TryGetValue(added.Id,out var pose) && pose.Tile==new Avalonia.Point(12,10)),
            "adding an actor and drawing motion creates a playable route in the container tree");
        Check(w.BookModel.ToJson()==completed,"visual actor and route edits remain drafts");
        Click("SceneReplay"); Settle();
        Check(Field<Slider>("ScenePlayhead").Value>0,"scene replay advances its timeline");
        Click("ScenePause");
        Field<Slider>("ScenePlayhead").Value=Field<Slider>("ScenePlayhead").Maximum;Settle();
        Check(stage.Poses[added.Id].Tile==new Avalonia.Point(12,10),"scrubbing reaches the authored actor destination");
        Snap(w,Path.Combine(folder,"visual-scene-stage.png"));
        Apply();
        var actorEvent=w.BookModel.Events.Single(e=>e.Name=="Actor 1");
        Check(w.BookModel.Events.Single(e=>e.Id==start.Id).Pages[0].Commands.Any(c=>c.Op=="route" && c.Arg(0)==actorEvent.Id) && actorEvent.Id!=int.MaxValue-1,
            "apply assigns a real actor event ID and retargets its motion atomically");
        Pump(w.UndoStep(true));Settle();Check(w.BookModel.ToJson()==completed,"one undo removes actor and movement together");
        var fixture=new ScriptEvent {Id=41,Map="map:1",Pages=new(){new EventPage {Sprite=0x73,Commands=new(){
            new EventCommand("if",null,0,1,1),new EventCommand("route","Right\nDown\nFace left\nWait 30",-1,0,1,1),
            new EventCommand("else"),EventCommand.Say("The way is closed."),new EventCommand("end")}}}};
        var actors=new Dictionary<int,MainWindow.ScenePose>{{41,new(new Avalonia.Point(5,5))}};
        var off=MainWindow.SceneRehearsal.Build(fixture,new(),actors,_=>"");
        var onState=new MainWindow.SceneSetup();onState.Switches.Add(1);
        var on=MainWindow.SceneRehearsal.Build(fixture,onState,actors,_=>"");
        Check(off.Beats.Single().Dialogue=="The way is closed." && on.Beats.Last().After[41] is {Facing:2} final && final.Tile==new Avalonia.Point(6,6),
            "state setups choose different branches, movement and facing");
        Check(MainWindow.SceneRehearsal.Condition(new EventCommand("if",null,1,2,1,5,0),new MainWindow.SceneSetup {Variables=new(){{2,6}}})==true,
            "rehearsal variable comparisons use the runtime operand order");
        var safeCopy=EventBook.FromJson(w.BookModel.ToJson());
        MainWindow.PrepareSceneReplay(safeCopy,start.Id,new());
        Check(w.BookModel.ToJson()==completed && safeCopy.Events.First().Id==start.Id && safeCopy.Events.First().Pages[0].Trigger==EventTrigger.Enter &&
            safeCopy.Events.First().Pages[0].Commands.Count>w.BookModel.Events.Single(e=>e.Id==start.Id).Pages[0].Commands.Count,
            "game replay seeds only its disposable copy and leaves the project unchanged");
        var conditional=new ScriptEvent {Id=w.BookModel.NewEventId(),Name="Conditional guide",Map=start.Map,X=13,Y=12,
            Pages=new(){new EventPage {Sprite=0x73,Switch1=5,Trigger=EventTrigger.Call,Through=true},new EventPage {SelfSwitch="A",Sprite=0x73,Trigger=EventTrigger.Call}}};
        w.BookModel.Events.Add(conditional);
        string conditionalBook=w.BookModel.ToJson();
        w.ShowStory(start.Id);Settle();Click("StoryQuick");
        stage=Field<MainWindow.SceneStage>("SceneStage");
        Check(stage.Actors.All(a=>a.Id!=conditional.Id),"an actor with unmet page requirements is absent from the stage");
        var setupButton=Field<Button>("SceneSetup");
        var setupFlyout=(Flyout)setupButton.Flyout;setupFlyout.ShowAt(setupButton);Settle();
        var setupControls=((Control)setupFlyout.Content).GetVisualDescendants().ToList();
        setupControls.OfType<CheckBox>().Single(c=>c.Name=="SceneStateSwitch5").IsChecked=true;Settle();
        Check(stage.Actors.Any(a=>a.Id==conditional.Id),"changing a setup switch immediately reveals the conditional actor");
        setupControls.OfType<CheckBox>().Single(c=>c.Name=="SceneStateSelfA").IsChecked=true;Settle();
        setupControls.OfType<CheckBox>().Single(c=>c.Name=="SceneStateSwitch5").IsChecked=false;Settle();
        Check(stage.Actors.All(a=>a.Id!=conditional.Id),"this scene's self switches do not activate another actor's pages");
        setupFlyout.Hide();Click("DraftCancel");
        Check(w.BookModel.ToJson()==conditionalBook,"trying game states leaves authored events unchanged");
        w.BookModel.Events.Remove(conditional);
        var runtime=GameEngine.Run(()=>
        {
            var runner=MapEventRunner.Instance;
            runner.Use(new EventBook());
            Game.World.ModWorlds.Warp(null,0x2c,20,22);
            for(int i=0;i<300 && !(main_module_index==9 && submodule_index==0 && i>30);i++)ZeldaRtl.RunFrame(0);
            link_player_handler_state=0;
            Buttons previous=Buttons.None;
            void Frame()
            {
                var input=runner.Filter(Buttons.None,previous);previous=Buttons.None;
                ZeldaRtl.RunFrame((int)input);runner.AfterFrame();TextRegistry.Instance.AfterFrame();
            }
            var book=new EventBook {Events=new(){
                new ScriptEvent {Id=41,Map="area:2C",X=20,Y=22,Pages=new(){new EventPage {Trigger=EventTrigger.Call,Commands=new(){
                    new EventCommand("route","Right\nDown\nFace left",42,0,1,1),new EventCommand("variable",null,40,40,1,0,1)}}}},
                new ScriptEvent {Id=42,Map="area:2C",X=22,Y=20,Pages=new(){new EventPage {Sprite=0x73,Switch1=5,Trigger=EventTrigger.Call,Through=true}}}
            }};
            var state=new MainWindow.SceneSetup {Switches=new(){5},Variables=new(){{40,0}}};
            MainWindow.PrepareSceneReplay(book,41,state);
            runner.Use(book);
            for(int i=0;i<400;i++)Frame();
            var actor=runner.LookOf(42);
            bool moved=actor!=null && actor.X==4*512+23*16 && actor.Y==5*512+21*16 && runner.Variable(40)==1 && !runner.Busy;
            string detail=$"actor {actor?.X},{actor?.Y}; count {runner.Variable(40)}; busy {runner.Busy}";
            for(int i=0;i<100;i++)Frame();
            bool once=runner.Variable(40)==1;
            runner.Use(new EventBook());
            return (moved,once,detail);
        });
        Pump(runtime);
        Check(runtime.Result.moved,"actual game replay spawns a conditional actor, walks its route and releases controls: "+runtime.Result.detail);
        Check(runtime.Result.once,"actual game replay completes only once");
    }
}
