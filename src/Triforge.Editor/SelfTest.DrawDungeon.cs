using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void DrawDungeonTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool good,string what){log((good?"PASS ":"FAIL ")+what);if(!good)throw new Exception(what);}
        void Wait()=>Pump(Task.Delay(120));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        string P(string s)=>Path.Combine(folder,s+".png");
        var source=w.TestRoomsJson;
        for(int seed=0;seed<120;seed++)
        {
            var draft=new DungeonDraft(0x77,[],[]);
            draft.Generate(seed,32,seed%101,seed*3%101);
            if(draft.Distances().Count!=32 || draft.Doors.Any(e=>Math.Abs((e>>8)-(e&255)) is not (1 or 16)))throw new Exception("Bad graph "+seed);
            var first=draft.Doors.ToHashSet();draft.Generate(seed,32,seed%101,seed*3%101);
            if(!first.SetEquals(draft.Doors))throw new Exception("Seed replay "+seed);
        }
        Check(true,"120 connected repeatable plans");
        Pump(w.TestNewPlaceWindow(0));Wait();
        Snap(w.NewPlaceWindowShown,P("new"));
        var entry=w.NewPlaceWindowShown.GetVisualDescendants().OfType<Button>().First(b=>b.Content as string=="Draw dungeon…");
        Click(entry);Wait();
        var d=w.DungeonTool;
        void Ready(){Pump(d.Pending);Wait();}
        Ready();
        Check(d.IsVisible && d.Plan.Rooms.Count==12 && d.ApplyButton.IsEnabled,"Open generator from New dungeon");
        Snap(d,P("initial"));
        if(Environment.GetCommandLineArgs().Contains("--patterns"))
        {
            foreach(string k in new[]{"Carving","Pits","Spikes","Traps","Enemies"})d.Sliders[k].Value=100;
            d.Sliders["Rooms"].Value=8;d.Sliders["Treasure"].Value=45;
            var atlases=new HashSet<string>();
            for(int kind=0;kind<6;kind++)
            {
                var variants=new HashSet<string>();
                for(int seed=0;seed<40;seed++)
                {
                    var plan=new DungeonSilhouette(seed,kind,[0,1,2,3]);
                    var floor=plan.Floor.ToHashSet();
                    Check(floor.Count<44 && floor.Count>=15 && plan.Spine.IsSubsetOf(floor),"Carved nonrectangular floor and protected corridor");
                    variants.Add(string.Join(",",floor.Order()));
                }
                Check(variants.Count>=12,$"Silhouette family {kind} has {variants.Count} seeded shapes");
                foreach(var v in variants)atlases.Add(v);
            }
            Check(atlases.Count>=50,$"{atlases.Count} different excavated wall outlines");
            var atlas=new HashSet<string>();var enemyTypes=new HashSet<byte>();var themeCrews=new HashSet<string>();
            var native=MainWindow.NativePatrols(w.PropsModel,w.RoomEventsModel);
            foreach(string look in new[]{"Turtle","Swamp","Castle"})
            {
                d.Appearance.SelectedIndex=w.TestLooks(0).FindIndex(l=>l.Name.Contains(look));Ready();
                var used=new HashSet<byte>();
                for(int mode=2;mode<=7;mode++)
                {
                    d.Encounters.SelectedIndex=mode;Ready();
                    var rooms=d.Chambers.Where(k=>k.Key!=d.Plan.Start).ToArray();
                    foreach(var (cell,room) in rooms)
                    {
                        var pic=GameEngine.Room(d.Bank*256+cell,room.Header,room.Shape);Pump(pic);
                        var issue=d.Plan.CheckPaths(cell,room,pic.Result.Attributes,false);
                        if(issue!=null){log($"Failed {look} {room.Architecture} {cell:X}; " + string.Join(" ",room.Guards.Select(g=>$"{(SpriteId)g.Type}@{g.X},{g.Y} {fcheck(g)}"))); string fcheck(RmSprite g)=>d.Plan.CheckPaths(cell,room with {Guards=[g]},pic.Result.Attributes,false);SavePng(Controls.Bitmaps.From(pic.Result.Picture),P("failed-pattern"));}
                        Check(pic.Result.ByTheGame && issue==null,$"Walkable {look} / {room.Architecture} {cell:X}: {issue}");
                        Check(room.Shape.Objects[0].Any(o=>RoomObjectBytes.Id(o) is 0x22 or 0x69),"Native rail structure");
                        Check(native.Any(g=>g.Sheet==room.Header[3] && room.Guards.All(s=>g.Types.Contains(s.Type)||g.Traps?.Contains(s.Type)==true)),"All actors belong to the selected native bank");
                        foreach(var g in room.Guards){used.Add(g.Type);enemyTypes.Add(g.Type);}
                    }
                    var example=rooms[0];d.Inspect(example.Key);Ready();Snap(d,P(look+"-"+mode));
                    atlas.Add(example.Value.Architecture);
                }
                themeCrews.Add(string.Join(",",used.Order()));
            }
            Check(atlas.Count==6 && enemyTypes.Count>=10 && themeCrews.Count>=2,$"Six room recipes, {enemyTypes.Count} sprite types and distinct themed crews");
            d.Encounters.SelectedIndex=1;d.Appearance.SelectedIndex=w.TestLooks(0).FindIndex(l=>l.Name.Contains("Turtle"));Ready();
            Click(d.ApplyButton);Ready();Check(d.Accepted,"Themed room recipes commit: "+d.Notice);Pump(w.DungeonFinished);Wait();
            Check(RoomBook.FromJson(w.TestRoomsJson).Rooms.Count==8 && w.Save(),"Save generated dungeon");
            return;
        }
        if(Environment.GetCommandLineArgs().Contains("--chaos"))
        {
            foreach(string k in new[]{"Carving","Pits","Spikes","Traps","Enemies"})d.Sliders[k].Value=100;
            d.Sliders["Rooms"].Value=12;d.Sliders["Treasure"].Value=30;
            d.FloorCount.Value=2;Ready();
            int tested=0,pits=0,spikes=0,traps=0;
            foreach(int seed in new[]{7241,79313,418})
            {
                d.Seed.Value=seed;Ready();
                Check(d.Levels.Count==2 && d.Levels.All(f=>f.Draft.Distances().Count==f.Rooms.Count),"Connected generated floors "+seed);
                foreach(var f in d.Levels)
                foreach(var (cell,room) in f.Rooms)
                {
                    var actual=GameEngine.Room(f.Id(cell),room.Header,room.Shape);Pump(actual);
                    var issue=f.Draft.CheckPaths(cell,room,actual.Result.Attributes,false);
                    if(issue!=null){log($"Failed layout {room.Architecture}; doors {string.Join(",",f.Draft.Sides(cell))}; pieces {string.Join(" ",room.Shape.Objects[0].Select(o=>$"{RoomObjectBytes.Id(o):X}@{o.X},{o.Y}({o.SizeX},{o.SizeY})"))}");SavePng(Controls.Bitmaps.From(actual.Result.Picture),P("failed-room"));}
                    Check(actual.Result.ByTheGame && issue==null,$"Walkable carved room {seed}/{f.Number}/{cell:X}: {issue}");
                    if(room.PitCount>0)
                        Check(actual.Result.Attributes.Contains((byte)0x20) && room.PitsHurt,"Native pit collision and return rule");
                    if(room.SpikeCount>0)
                        Check(actual.Result.Attributes.Contains((byte)0x0d),"Native damaging floor spikes");
                    if(cell==f.Draft.Start || f.Ways.ContainsKey(cell))
                        Check(room.PitCount+room.SpikeCount+room.TrapCount==0,"Safe entrance or stair chamber");
                    pits+=room.PitCount;spikes+=room.SpikeCount;traps+=room.TrapCount;tested++;
                }
            }
            Check(pits>0 && spikes>0 && traps>0,$"Across {tested} rooms: {pits} pits, {spikes} spike patches, {traps} native traps");
            var signature=d.Levels.SelectMany(f=>f.Rooms.OrderBy(k=>k.Key).Select(k=>Convert.ToHexString(k.Value.Shape.Encode(out _))+string.Join(",",k.Value.Guards))).ToArray();
            d.Seed.Value=419;Ready();d.Seed.Value=418;Ready();
            Check(signature.SequenceEqual(d.Levels.SelectMany(f=>f.Rooms.OrderBy(k=>k.Key).Select(k=>Convert.ToHexString(k.Value.Shape.Encode(out _))+string.Join(",",k.Value.Guards)))),"Seed replay reproduces carving and traps");
            d.Sliders["Treasure"].Value=0;d.LockMode.SelectedIndex=2;Ready();
            Check(d.KeyRoute.Error==null && d.KeyRoute.Boss>0,"Boss key route coexists with hazards");
            int wanted=d.Levels.Sum(f=>f.Rooms.Values.Count(r=>r.PitsHurt));
            var chamber=d.Chambers.First(k=>k.Value.PitCount+k.Value.SpikeCount+k.Value.TrapCount>0);
            d.Inspect(chamber.Key);Ready();Snap(d,P("chaos-preview"));
            Click(d.ApplyButton);Ready();Check(d.Accepted,"Hazard dungeon validates and commits: "+d.Notice);
            Pump(w.DungeonFinished);Wait();
            var savedChaos=w.TestRoomsJson;var chaosBook=RoomBook.FromJson(savedChaos);
            Check(chaosBook.Rooms.Count(r=>r.PitsHurt)==wanted && wanted>0,"Pit return metadata saved for generated chambers");
            Check(w.Save(),"Save hazard dungeon");
            Pump(w.UndoStep(true));Wait();Check(w.TestRoomsJson==source,"Undo removes hazard dungeon");
            Pump(w.UndoStep(false));Wait();Check(w.TestRoomsJson==savedChaos,"Redo restores hazards and enemies");
            w.Save();var again=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
            again.Show();Pump(again.Ready);Wait();Check(again.TestRoomsJson==savedChaos,"Reopen hazard dungeon");again.Close();
            return;
        }
        d.Close();Pump(w.DungeonFinished);
        Check(w.TestRoomsJson==source,"Cancel leaves room data unchanged");
        w.StartDungeonSketch();d=w.DungeonTool;Ready();
        d.PlaceName.Text="";Ready();Check(!d.ApplyButton.IsEnabled,"Reject an empty name");
        d.PlaceName.Text="Moonlit Vault";
        d.Appearance.SelectedIndex=w.TestLooks(0).FindIndex(l=>l.Name.Contains("Eastern"));Ready();
        Check(!d.Plan.Sides(d.Plan.Start).Contains(1),"South wall free for linking an overworld exit");
        Click(d.ClearButton);Ready();Check(!d.ApplyButton.IsEnabled,"Clear keeps the starting room");
        Point Cell(int x,int y)
        {
            var b=d.Board.Bounds;double s=Math.Min(b.Width,b.Height)/16;
            return d.Board.TranslatePoint(new Point(b.Width/2+(x-7.5)*s,b.Height/2+(y-7.5)*s),d).Value;
        }
        void Drag(int x,int y,int xx,int yy,MouseButton button=MouseButton.Left)
        {
            d.MouseDown(Cell(x,y),button);d.MouseMove(Cell(xx,yy));d.MouseUp(Cell(xx,yy),button);Ready();
        }
        Drag(7,7,10,7);Drag(10,7,10,4);Drag(7,7,7,5);
        Check(d.Plan.Rooms.Count==9 && d.Plan.Distances().Count==9,"Real freehand elbow strokes join adjacent doors");
        Drag(8,7,8,7,MouseButton.Right);
        Check(!d.ApplyButton.IsEnabled && d.Plan.Distances().Count<d.Plan.Rooms.Count,"Disconnected plan is visibly blocked");
        Click(d.RefineButton);Ready();
        Check(d.ApplyButton.IsEnabled && !d.Plan.Rooms.Contains(0x78),"Refine reconnects around the erased square");
        Click(d.UndoButton);Click(d.UndoButton);Ready();
        Check(d.Plan.Rooms.Count==9 && d.Plan.Rooms.Contains(0x78),"Stroke undo restores the bridge");
        void Tool(string label)=>Click(d.GetVisualDescendants().OfType<Avalonia.Controls.Primitives.ToggleButton>().First(b=>b.Content as string==label));
        Tool("Doors");Drag(7,7,8,7);
        Check(!d.ApplyButton.IsEnabled && !d.Plan.Joined(0x77,0x78),"Remove a door without removing its rooms");
        Drag(7,7,8,7);Check(d.ApplyButton.IsEnabled && d.Plan.Joined(0x77,0x78),"Reconnect a door on both sides");
        Tool("Inspect");Drag(8,7,8,7);d.LocalStyle.SelectedIndex=2;
        Check(d.Plan.Styles[0x78]==2,"Inspect and customize a single room");
        d.Inspect(0x78);d.Role.SelectedIndex=1;d.Inspect(0x79);d.Role.SelectedIndex=2;
        d.Inspect(0x4a);d.Role.SelectedIndex=3;
        d.Sliders["Enemies"].Value=100;d.Sliders["Treasure"].Value=60;
        d.Sliders["Rooms"].Value=16;d.Sliders["Loops"].Value=72;Ready();
        var drawn=d.Plan.Drawn.ToHashSet();Click(d.ShuffleButton);Ready();
        Check(d.Plan.Rooms.Count==16 && drawn.IsSubsetOf(d.Plan.Doors),"Regenerate preserves the drawn skeleton and assignments");
        var footprint=d.Plan.Rooms.ToHashSet();var links=d.Plan.Doors.ToHashSet();
        Click(d.RefineButton);Ready();
        Check(footprint.SetEquals(d.Plan.Rooms) && links.SetEquals(d.Plan.Doors),"Refine retains a connected floor and its links");
        Check(d.Chambers[0x78].Guards.Count>0 && d.Chambers[0x79].Prize.HasValue &&
            d.Chambers[0x4a].Guards.Count==0 && d.Chambers[0x4a].Prize==null && d.Chambers[0x77].Guards.Count==0,
            "Manual guard, treasury, safe room and safe entrance");
        d.Inspect(0x79);Ready();Snap(d,P("treasury"));
        for(int st=1;st<=3;st++)
        {
            d.Style.SelectedIndex=st;Ready();
            var test=d.Chambers[0x79];
            var render=GameEngine.Room(d.Bank*256+0x79,test.Header,test.Shape);Pump(render);
            using(var preview=Controls.Bitmaps.From(render.Result.Picture))SavePng(preview,P("layout-"+st));
            Check(d.Plan.CheckPaths(0x79,test,render.Result.Attributes,false)==null,"Walkable style "+st);
            log($"Dungeon layout {st} attrs "+string.Join(" ",render.Result.Attributes.Take(4096).GroupBy(a=>a).Select(g=>$"{g.Key:X}:{g.Count()}")));
        }
        int chosen=d.Appearance.SelectedIndex;
        for(int i=0;i<w.TestLooks(0).Count;i++)
        {
            d.Appearance.SelectedIndex=i;
            var room=d.Chambers[0x78];
            var picture=GameEngine.Room(d.Bank*256+0x78,room.Header,room.Shape);Pump(picture);
            var issue=d.Plan.CheckPaths(0x78,room,picture.Result.Attributes,false);
            Check(picture.Result.ByTheGame && issue==null,"Walkable patrol in "+w.TestLooks(0)[i].Name+" "+issue);
        }
        d.Appearance.SelectedIndex=chosen;d.Style.SelectedIndex=0;
        d.Inspect(0x78);Ready();Check(d.LocalStyle.SelectedIndex==2,"Keep a custom room style across generation and refine");Click(d.FitButton);Wait();Snap(d,P("guards"));
        Check(w.TestRoomsJson==source,"Interior preview is isolated");
        var expected=d.Chambers.ToDictionary();
        int bank=d.Bank;
        Click(d.ApplyButton);Ready();
        Check(d.Accepted,"Rooms accepted by game loader. "+d.Notice);
        Pump(w.DungeonFinished);Wait();
        Check(w.MadeRoomCount==16 && w.PlanShown,"Commit opens the editable floor");
        var saved=w.TestRoomsJson;
        var book=RoomBook.FromJson(saved);
        foreach(var (p,ch) in expected)
        {
            int id=bank*256+p;
            var shape=w.RoomModel.Get(id);
            if(!shape.SameAs(ch.Shape) || !w.TestRoomSprites(id).SequenceEqual(ch.Guards))throw new Exception("Room mismatch "+p);
            var loot=w.RoomEventsModel.ChestsOf(id);
            if(!loot.Select(c=>c.Item).SequenceEqual(ch.Loot.Select(item=>(int)item)) ||
                shape.Objects.SelectMany(x=>x).Count(RoomObjectBytes.IsChest)!=loot.Count)throw new Exception("Chest mismatch");
            foreach(var door in shape.Doors.SelectMany(ds=>ds))
            {
                int neighbour=bank*256+DungeonDraft.Next(p,(int)door.Side);
                int Axis(RoomDoor entry)
                {
                    var (x,y,width,height)=RoomLook.DoorFrame((int)entry.Side,entry.Position);
                    return (int)entry.Side<2?x+width/2:y+height/2;
                }
                if(!w.RoomModel.Get(neighbour).Doors.SelectMany(ds=>ds).Any(b=>
                    ((int)b.Side^1)==(int)door.Side && Axis(b)==Axis(door) && b.Type==door.Type))
                    throw new Exception($"Door mismatch {id:X} {door.Side} {door.Position} {Axis(door)}");
            }
            log($"Dungeon {id:X} {ch.Name} {ch.Prize} guards "+string.Join(" ",ch.Guards.Select(s=>$"{(SpriteId)s.Type}@{s.X},{s.Y}")));
        }
        Check(book.Rooms.Count==16,"Doors match on both faces and all contents are stored");
        for(int n=0;n<180 && w.PlanControl.Rooms.Any(r=>r.Picture==null);n++)Pump(Task.Delay(25));
        Snap(w,P("floor"));
        Check(w.PlanControl.Rooms.All(r=>r.Picture!=null),"Every room renders in the floor plan");
        Pump(w.UndoStep(true));Wait();Check(w.TestRoomsJson==source,"Undo removes the entire generation");
        Pump(w.UndoStep(false));Wait();Check(w.TestRoomsJson==saved,"Redo restores all rooms");
        Check(w.Save(),"Save dungeon");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Wait();
        Check(reload.TestRoomsJson==saved,"Reopen with matching rooms, doors, patrols and loot");
        var original=RoomBook.FromJson(saved);
        var place=original.Places.Single();
        int anchor=bank*256+0x4a;
        reload.SketchDungeon(place.Name,anchor,0,place,0);d=reload.DungeonTool;Ready();
        Check(d.Plan.Protected.Contains(0x77) && !d.Plan.Paint(0x77,-1),"Protected original rooms cannot be painted over");
        Snap(d,P("extend"));
        Check(d.Chambers[0x4a].Shape.LayoutByte==28 && d.Chambers[0x4a].Shape.Objects[0].Count>0,"Existing layout and objects preserved");
        Click(d.ApplyButton);Ready();Check(d.Accepted,"Extend a floor. "+d.Notice);Pump(reload.DungeonFinished);Wait();
        var after=RoomBook.FromJson(reload.TestRoomsJson);
        Check(after.Rooms.Count>original.Rooms.Count && original.Rooms.All(r=>r.Id==anchor ||
            after.Room(r.Id).Data==r.Data && after.Room(r.Id).Sprites==r.Sprites),"Extension preserves the rest of the floor");
        Pump(reload.UndoStep(true));Wait();Check(reload.TestRoomsJson==saved,"Undo extension including its added door");
        reload.Close();
    }
}
