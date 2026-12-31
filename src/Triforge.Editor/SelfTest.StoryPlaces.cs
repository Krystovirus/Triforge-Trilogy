using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void StoryMapChecks(MainWindow w,string folder,Action<string> log)
    {
        void Check(bool ok,string text)
        {
            if (!ok) throw new InvalidOperationException("Story places: "+text);
            log("PASS Story places "+text);
        }
        void Flush() { for (int i=0;i<6;i++) Pump(Task.Delay(25)); }
        T Field<T>(string name) where T:Control => w.GetVisualDescendants().OfType<T>().Single(t=>t.Name==name);
        MainWindow.StorySurface Map()
        {
            Flush();
            var map=Field<MainWindow.StorySurface>("StoryMapSurface");
            Pump(map.Pending); Flush();
            return map;
        }
        void Click(string name)
        {
            if(name=="StoryConnect") {Field<Expander>("StoryConnections").IsExpanded=true;Flush();}
            var b=Field<Button>(name);
            if (!b.IsEffectivelyVisible || !b.IsEffectivelyEnabled) throw new InvalidOperationException(name+" unavailable");
            b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Flush();
        }
        string before=w.BookModel.ToJson();
        ScriptEvent Scene(string name)=>w.StoryNodes().Single(n=>n.Pages[0].Scene==name);
        var uncle=Scene("UncleLeftHouse");
        var priest=Scene("PriestSentLink");
        Check(MainWindow.StoryPortrait(uncle.Pages[0])!=MainWindow.StoryPortrait(priest.Pages[0]) &&
            uncle.Pages[0].Sprite<0 && priest.Pages[0].Sprite<0,"shared native sprite uses distinct role portraits without changing pages");
        w.ShowStory(uncle.Id);
        var map=Map();
        Pump(w.StoryIndexTask); Flush();
        var game=w.StoryIndexTask.Result;
        log($"Game index: {game.Maps} maps, {game.Entries.Count} entries, {game.Errors.Count} errors");
        foreach (var error in game.Errors.Take(4)) log(error);
        foreach (var g in game.Entries.GroupBy(e=>e.Group)) log($"  {g.Key}: {g.Count()}");
        File.WriteAllLines(Path.Combine(folder,"story-entries.tsv"),game.Entries.Select(e=>$"{e.Group}\t{e.Place}\t{e.Title}\t{e.Sprite}\t{e.Phases}\t{e.Detail}"));
        Check(game.Errors.Count==0 && game.Maps>=300,"index real rooms and overworld without missing map reads");
        Check(Scene("OldManFollows").Map=="room:0F0" && Scene("OldManHome").Map=="room:0E4" &&
            Scene("FluteKidDone").Map=="area:6A","original placements distinguish the escort start from home and the two flute boys");
        Check(Enum.GetValues<StoryEvent>().All(s=>GameScenes.All.Count(x=>x.Event==s)==1),"all native Scene dispatch points covered once");
        Check(Enum.GetValues<StoryRule>().All(r=>game.Entries.Any(e=>e.Rule==r)),"all story rules indexed");
        Check(game.Entries.Count(e=>e.Group==MainWindow.GameGroup.Bosses)==16 &&
            game.Entries.Any(e=>e.Key=="room:006" && e.Group==MainWindow.GameGroup.Bosses && e.Sprite==0x8c),
            "boss encounters group the moving parts by room");
        Check(game.Entries.Any(e=>e.Source=="Sprite_Aginah" && e.Words.Contains(0x125) && !e.Words.Contains(0x33)) &&
            game.Entries.Any(e=>e.Source=="Sprite_Sahasrahla" && !e.Words.Contains(0x125) && e.Words.Contains(0x38)),
            "separate dialogue for Aginah and Sahasrahla");
        Check(game.Entries.Any(e=>e.Sprite==0x73 && e.Key=="room:012" && e.Title=="Priest" && !e.Words.Contains(0x0e)) &&
            game.Entries.Any(e=>e.Sprite==0x73 && e.Key=="room:055" && e.Title=="Uncle" && e.Words.Contains(0x0e)),
            "separate Uncle and Priest game entries");
        Check(game.Entries.Any(e=>e.Phases==6) && game.Entries.Any(e=>e.Phases==1) && game.Entries.Any(e=>e.Phases==4),
            "early-only, late-only and shared sprite placements retained");
        Check(game.Entries.Any(e=>e.After && e.Key=="area:5B") && game.Entries.Any(e=>e.Slot>=0 && e.Key=="room:000") &&
            game.Entries.Any(e=>e.Words.Contains(0x173) && e.Key=="room:000"),"pyramid opening, Ganon door and ending");
        Check(game.Entries.Any(e=>e.Group==MainWindow.GameGroup.Text && e.Node==null && e.Words.Contains(0)) &&
            game.Entries.Where(e=>e.Group==MainWindow.GameGroup.Text && e.Node==null).SelectMany(e=>e.Words).Distinct().Count()>390,
            "message library includes shared and dynamically chosen lines");
        Check(game.Entries.Count(e=>e.Sprite==0x3f && e.Quest && e.Words.SequenceEqual(Enumerable.Range(0x0f,7)))==8 &&
            game.Entries.Any(e=>e.Key=="area:1B" && e.Sprite==0x3f && e.Words.SequenceEqual(new[]{0xb2})) &&
            game.Entries.Any(e=>e.Key=="area:1B" && e.Sprite==0x3f && e.Words.SequenceEqual(new[]{0xb3})),
            "guard rotation and two fixed castle messages");
        Check(game.Entries.Any(e=>e.Key=="area:58" && e.Sprite==0x25 && e.Words.SequenceEqual(new[]{0x7d,0x7e})) &&
            game.Entries.Any(e=>e.Key=="area:58" && e.Sprite==0x25 && e.Words.SequenceEqual(new[]{0x82})),
            "tree hints respect both area and the half-tile sprite adjustment");
        Check(game.Entries.Any(e=>e.Sprite==0xb9 && e.Words.SequenceEqual(Enumerable.Range(0x15b,4))) &&
            game.Entries.Any(e=>e.Sprite==0xc8 && e.Words.Contains(0x15a)) &&
            game.Entries.Any(e=>e.Sprite==0x65 && e.Words.Contains(0x88)) &&
            game.Entries.Any(e=>e.Sprite==0xd5 && e.Words.Contains(0x18a)),
            "Moon Pearl dialogue, healing and minigame messages");
        Check(game.Entries.Any(e=>e.Sprite==0xd6 && e.Words.SequenceEqual(new[]{0x16f,0x170})) &&
            game.Entries.Any(e=>e.Sprite==0xce && e.Words.Contains(0x123)),"Ganon and Blind battle dialogue");
        log($"Game index detail: {game.Entries.Count(e=>e.Quest)} quest entries, {game.Entries.Count(e=>e.Slot>=0)} room rules, {game.Entries.Count(e=>e.Chest>=0)} chest placements, {game.Entries.Count(e=>e.Group==MainWindow.GameGroup.Text && e.Node==null)} messages");
        Check(map.Ready && map.Key=="room:104" && map.Objects.Count>0 && map.Writable,"current room and actual map objects");
        Check(map.TileAt(map.Center(26,23))==new PixelPoint(26,23) && map.TileAt(new Point(-1,-1))==null,"tile and gutter hit testing");
        map.Zoom(1.5,map.Center(26,23));
        Check(map.TileAt(map.Center(26,23))==new PixelPoint(26,23),"pointer zoom preserves coordinates");
        map.Fit();
        Check(Field<ComboBox>("StoryLayout").SelectedIndex==3 && w.GetVisualDescendants().OfType<Control>().Any(c=>c.Name=="StoryOutline"),"loaded base game opens a readable outline with map context");
        Snap(w,Path.Combine(folder,"base-story-outline.png"));
        var native=w.GetVisualDescendants().OfType<Button>().First(b=>b.Tag is MainWindow.GameEntry e && e.Key=="room:104" && e.Words.Length>0);
        native.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent)); Flush();
        Check(w.GetVisualDescendants().OfType<Button>().Any(b=>b.Content is TextBlock t && t.Text.StartsWith("Edit shared message")) && w.BookModel.ToJson()==before,"native dialogue is readable and directly editable without creating scripts");
        Snap(w,Path.Combine(folder,"base-dialogue-context.png"));
        w.ShowStory(uncle.Id); Map();
        Field<ComboBox>("StoryLayout").SelectedIndex=0; Flush();
        Check(Field<TextBlock>("StoryListCount").Text.Contains("1 of 1") &&
            Field<TextBlock>("StoryGraphCount").Text.Contains("linked elsewhere"),"one-map graph includes external context");
        Snap(w,Path.Combine(folder,"story-house.png"));
        w.ShowStory(priest.Id);
        map=Map();
        Check(map.Key=="room:012" && Field<TextBlock>("StoryListCount").Text.Contains("3 of 3"),"all overlapping Sanctuary scenes visible in scope");
        Check(!w.MoveStoryEvent(uncle.Id,map.Key,new PixelPoint(4,6)) && w.BookModel.ToJson()==before,"original actor remains anchored");
        Snap(w,Path.Combine(folder,"story-sanctuary.png"));
        Field<ComboBox>("StoryMapRange").SelectedIndex=2;
        Flush();
        Check(Field<TextBlock>("StoryListCount").Text.Contains("24 of 24"),"world includes common events");
        Button Entry(Func<MainWindow.GameEntry,bool> predicate) => w.GetVisualDescendants().OfType<Button>()
            .First(b=>b.Tag is MainWindow.GameEntry e && predicate(e));
        void UseEntry(Func<MainWindow.GameEntry,bool> predicate)
        {
            var row=Entry(predicate);
            row.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Flush(); map=Map();
        }
        void Search(int scope,string text)
        {
            Field<ComboBox>("StoryScope").SelectedIndex=scope;
            Field<TextBox>("StorySearch").Text=text;
            Flush();
        }
        Click("ExploreQuests");
        Check(Field<ComboBox>("StoryScope").SelectedIndex==4 && Field<ComboBox>("StoryMapRange").SelectedIndex==2,
            "explore jumps directly to whole-world story and quest filter");
        Check(Field<Button>("GameNext").IsEnabled,"whole world story filter and paging");
        Click("GameNext"); Click("GamePrevious");
        Search(4,"Kiki");
        UseEntry(e=>e.Sprite==0xb6);
        Check(map.Key=="area:5E" && map.Ready && map.SelectedGame.Sprite==0xb6 &&
            Field<Button>("GameText"+0x11b).IsVisible && Field<Button>("GamePerson").IsVisible,
            "Kiki location and dialogue branches directly accessible");
        Snap(w,Path.Combine(folder,"story-kiki.png"));
        var beforeText=w.TextsModel.Get(0x11b);
        string opened=null;
        w.TestDatabaseWindow=window=>{
            window.Show(); Flush();
            window.TestTypeText("Kiki test");
            Flush();
            opened=window.TextsModel.Get(0x11b);
            log($"Text selection: {window.TestPage}, {Enumerable.Range(0,window.TextsModel.Count).FirstOrDefault(i=>window.TextsModel.Get(i)=="Kiki test",-1)}");
            Snap(window,Path.Combine(folder,"story-edit-kiki.png"));
            window.Close();
        };
        try
        {
            Click("GameText"+0x11b);
            Pump(w.StoryDatabaseTask); Flush();
        }
        finally { w.TestDatabaseWindow=null; }
        Pump(w.StoryIndexTask); Flush();
        Check(opened=="Kiki test","selected shared line opens in Texts");
        Pump(Task.Delay(300));
        Check(w.TextsModel.Get(0x11b)==beforeText,"cancel restores original Kiki line after delayed validation");
        Check(Map().SelectedGame?.Sprite==0xb6,"return from Texts to the selected native actor");
        Search(4,"0x142");
        UseEntry(e=>e.Sprite==0x52);
        Check(map.Key=="area:81" && Field<TextBlock>("GameEntryTitle").Text.Contains("flippers"),
            "King Zora found via indirect text ID");
        Search(4,"Ganon");
        UseEntry(e=>e.Key=="room:000" && e.Sprite==0xd6);
        Check(map.Key=="room:000" && map.SelectedGame.Condition==null,"final boss has no fake prize condition");
        Snap(w,Path.Combine(folder,"story-ganon.png"));
        Field<ComboBox>("StoryLayout").SelectedIndex=0; Flush();
        Search(7,"");
        UseEntry(e=>e.Key=="room:0C8" && e.Group==MainWindow.GameGroup.Bosses);
        Check(map.Key=="room:0C8" && map.SelectedGame.Condition==10 &&
            Field<Button>("RelatedScript"+Scene("PendantGot").Id).IsVisible,"Eastern Palace connected to pendant common scene");
        Snap(w,Path.Combine(folder,"story-boss.png"));
        Search(0,"");
        Check(w.BookModel.ToJson()==before,"browsing game entries creates no project events");
        w.ShowStory(priest.Id); map=Map();
        Click("StoryInventory");
        Click("StoryAdd");
        map.Drop(0,new PixelPoint(8,9));
        Flush();
        Click("DraftCancel");
        Check(before==w.BookModel.ToJson(),"cancel map placement leaves source unchanged");
        map=Map();
        Click("StoryAdd"); map.Drop(0,new PixelPoint(9,10)); Flush();
        Field<TextBox>("DraftName").Text="Remember the rescue";
        Click("DraftAddtext");
        Field<TextBox>("DraftText0").Text="You made it here!";
        Flush();
        Click("DraftApply");
        map=Map();
        if (!w.BookModel.Events.Any(e=>e.Name=="Remember the rescue")) Snap(w,Path.Combine(folder,"apply-error.png"));
        var custom=w.BookModel.Events.Single(e=>e.Name=="Remember the rescue");
        Check(custom.X==9 && custom.Y==10 && custom.Map=="room:012","draft created at chosen tile");
        int eventId=custom.Id;
        string placed=w.BookModel.ToJson();
        Field<ComboBox>("StoryMapRange").SelectedIndex=0;
        Flush();
        var selector=Field<Button>("StoryChooseMap");
        var flyout=(Avalonia.Controls.Flyout)selector.Flyout;
        flyout.ShowAt(selector); Flush();
        var menu=(Control)flyout.Content;
        var find=menu.GetVisualDescendants().OfType<TextBox>().Single(b=>b.Name=="StoryMapSearch");
        find.Text="room:104"; Flush();
        menu.GetVisualDescendants().OfType<CheckBox>().Single(b=>b.Name=="PinMaproom104").IsChecked=true;
        find.Text="room:012"; Flush();
        menu.GetVisualDescendants().OfType<CheckBox>().Single(b=>b.Name=="PinMaproom012").IsChecked=true;
        menu.GetVisualDescendants().OfType<Button>().Single(b=>b.Content as string=="Show selected")
            .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        Flush();
        Check(Field<TextBlock>("StoryListCount").Text.Contains("5 of 5"),"search internal IDs and combine two selected rooms");
        Snap(w,Path.Combine(folder,"selected-maps.png"));
        Click("StoryEvent"+uncle.Id);
        map=Map();
        Check(map.Key==uncle.Map && map.Ready,"cross-map navigation follows the selected card");
        map.Drop(eventId,new PixelPoint(12,19));
        map=Map();
        Check(custom.Map==uncle.Map && custom.X==12 && custom.Y==19 &&
            custom.Pages[0].Commands[0].T=="You made it here!","relocation preserves event ID and commands");
        string moved=w.BookModel.ToJson();
        Check(!w.MoveStoryEvent(eventId,uncle.Map,new PixelPoint(-1,2)) && w.BookModel.ToJson()==moved,"out-of-bounds drop rejected");
        Pump(w.UndoStep(true)); Flush();
        Check(w.BookModel.ToJson()==placed,"one undo restores previous location");
        Pump(w.UndoStep(false)); Flush();
        Check(w.BookModel.ToJson()==moved,"redo restores moved location");
        Pump(w.UndoStep(true)); Flush();
        w.ShowStory(uncle.Id);
        map=Map();
        Click("StoryConnect"); Click("StoryEvent"+eventId);
        Check(!Field<Button>("StoryAppend").IsVisible && Field<Button>("StoryGate").IsVisible &&
            w.BookModel.ToJson()==placed,"scene connection offers only a safe, uncommitted switch");
        Click("StoryStop");
        Check(w.BookModel.ToJson()==placed,"cancel a connection across rooms");
        Click("StoryConnect"); Click("StoryEvent"+eventId);
        Snap(w,Path.Combine(folder,"story-connect.png"));
        Click("StoryGate");
        map=Map();
        int gate=w.BookModel.Events.Single(e=>e.Id==eventId).Pages[0].Switch1;
        Check(gate>0 && w.StoryEdges().Any(x=>x.From==uncle.Id && x.To==eventId && x.Label.StartsWith("Switch")),"native scene unlocks a custom page through a named switch");
        var linked=w.BookModel.ToJson();
        Field<Expander>("StoryEarlier").IsExpanded=true; Flush();
        Check(Field<TextBlock>("StoryStateResult").Text.StartsWith("No active"),"preview starts with the switch off");
        Field<CheckBox>("StoryTrySwitch"+gate).IsChecked=true; Flush();
        Check(Field<TextBlock>("StoryStateResult").Text.StartsWith("Page 1") && w.BookModel.ToJson()==linked,"preview can try an earlier decision without writing to the book");
        Snap(w,Path.Combine(folder,"story-state.png"));
        var simulation=EventBook.FromJson(linked);
        bool plays=false;
        Pump(GameEngine.Run(()=>
        {
            var game=MapEventRunner.Instance;
            var original=Ram.g_ram.ToArray();
            try
            {
                game.Use(simulation);
                game.SetSwitch(gate,false);
                bool hidden=game.PageOf(eventId,0)==null;
                GameStory.Instance.OnEventForTest((int)StoryEvent.UncleLeftHouse);
                plays=hidden && game.Switch(gate) && game.PageOf(eventId,0)!=null;
                game.SetSwitch(gate,false);
            }
            finally { game.Reset(); original.CopyTo(Ram.g_ram,0); }
            return true;
        }));
        Check(plays,"actual engine resolves the saved condition after the native scene");
        Pump(w.UndoStep(true)); Flush();
        Check(w.BookModel.ToJson()==placed,"both ends of a connection undo together");
        Pump(w.UndoStep(true)); Flush();
        Check(w.BookModel.ToJson()==before,"original book restored after authoring tests");
        w.ShowStory(uncle.Id); map=Map();
        UseEntry(e=>e.Key=="room:104" && e.Chest==0);
        Check(map.SelectedGame.Mark.Kind==EventKind.Chest && Field<Button>("GameLocate").IsVisible,"Lamp chest can open the native editor");
        Click("GameConditional");
        map.Drop(0,new PixelPoint(24,24)); Flush();
        Click("DraftCancel"); map=Map();
        Check(before==w.BookModel.ToJson(),"conditional event cancel is side-effect free");
        UseEntry(e=>e.Key=="room:104" && e.Chest==0);
        Click("GameConditional");
        var destination=(Flyout)Field<Button>("StoryChooseMap").Flyout;
        destination.ShowAt(Field<Button>("StoryChooseMap")); Flush();
        var panel=(Control)destination.Content;
        panel.GetVisualDescendants().OfType<TextBox>().Single(b=>b.Name=="StoryMapSearch").Text="room:012"; Flush();
        panel.GetVisualDescendants().OfType<Button>().Single(b=>b.Name=="GoMaproom012")
            .RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        map=Map();
        Check(map.Creating && map.Key=="room:012","chest condition follows placement across rooms");
        map.Drop(0,new PixelPoint(10,10)); Flush();
        Field<TextBox>("DraftName").Text="After the Lamp";
        Field<TextBox>("DraftText1").Text="You found the Lamp."; Flush();
        Snap(w,Path.Combine(folder,"story-guard.png"));
        Click("DraftApply"); map=Map();
        var afterLamp=w.BookModel.Events.Single(s=>s.Name=="After the Lamp");
        var cmds=afterLamp.Pages[0].Commands;
        Check(afterLamp.Map=="room:012" && cmds.Count==3 && cmds[0].Op=="if" && cmds[0].T=="room:104" &&
            cmds[0].Arg(0)==9 && cmds[0].Arg(1)==0 && cmds[1].Op=="text" && cmds[2].Op=="end","saved cross-room chest check");
        var ghost=EventBook.FromJson(w.BookModel.ToJson());
        var entry=game.Entries.Single(e=>e.Key=="room:104" && e.Chest==0);
        Check(MainWindow.GameRelation(entry,ghost.Events.Single(e=>e.Id==afterLamp.Id))=="Checks this state","saved reference survives reload");
        Field<ComboBox>("StoryMapRange").SelectedIndex=2; Flush();
        Search(7,"room:0C8");
        UseEntry(e=>e.Key=="room:0C8" && e.Group==MainWindow.GameGroup.Bosses);
        var beforeBoss=w.BookModel.ToJson();
        Click("GameGuard"); Click("DraftCancel"); map=Map();
        Check(w.BookModel.ToJson()==beforeBoss,"wrapping an existing page can be cancelled");
        UseEntry(e=>e.Key=="room:0C8" && e.Group==MainWindow.GameGroup.Bosses);
        Click("GameGuard"); Click("DraftApply"); map=Map();
        var paired=EventBook.FromJson(w.BookModel.ToJson());
        var nested=paired.Events.Single(s=>s.Id==afterLamp.Id).Pages[0].Commands;
        Check(nested.Count==5 && nested[0].Arg(0)==10 && nested[0].T=="room:0C8" && nested[1].Arg(0)==9,"boss check preserves inner chest condition");
        bool conditions=false;
        Pump(GameEngine.Run(()=>
        {
            var runner=MapEventRunner.Instance;
            var original=Ram.g_ram.ToArray();
            try
            {
                nested[2]=EventCommand.SetSwitch(3333,true);
                paired.Events.Single(s=>s.Id==uncle.Id).Pages[0].Commands=nested;
                runner.Use(paired);
                bool Run(bool chest,bool boss)
                {
                    runner.SetSwitch(3333,false);
                    EventWorld.SetChest("room:104",0,chest);
                    EventWorld.SetBoss("room:0C8",boss);
                    GameStory.Instance.OnEventForTest((int)StoryEvent.UncleLeftHouse);
                    return runner.Switch(3333);
                }
                conditions=!Run(false,false) && !Run(false,true) && !Run(true,false) && Run(true,true);
                runner.SetSwitch(3333,false);
            }
            finally { runner.Reset(); original.CopyTo(Ram.g_ram,0); }
            return true;
        }));
        Check(conditions,"engine passes only the combined chest and boss state");
        Pump(w.UndoStep(true)); Flush();
        Check(w.BookModel.ToJson()==beforeBoss,"undo restores exact precondition commands");
        Pump(w.UndoStep(true)); Flush();
        Check(w.BookModel.ToJson()==before,"no residual script or game-entry changes after undo");
        Search(0,"");
        w.ShowEditor();
    }
}
