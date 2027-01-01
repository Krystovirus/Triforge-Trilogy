using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void RoomPaintTest(MainWindow w,string folder,Action<string> log,bool originals=false,bool finish=false)
    {
        int count=0;
        void Check(bool pass,string what)
        {
            if(!pass) throw new InvalidOperationException("Room painting: "+what);
            log($"PASS Room painting {++count:00}: {what}");
        }
        void Wait()
        {
            if(w.Shapes!=null)Pump(w.Shapes.Pending);
            for(int i=0;i<300 && (w.RoomBusy || i<4);i++)Pump(Task.Delay(15));
        }
        Button Named(string name)=>w.GetVisualDescendants().OfType<Button>().Single(x=>x.Name==name && x.IsEffectivelyVisible);
        void Click(Button b){b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);Wait();}
        void Tool(string name)=>Click(Named("RoomPaint"+name));
        void Stroke(int x,int y,int x2,int y2,bool right=false)
        {
            var grid=w.MapGrid;
            Point At(int u,int v)=>grid.TranslatePoint(grid.PointOf(new PixelPoint(u,v)),w)!.Value;
            var a=At(x,y);var z=At(x2,y2);
            var button=right?MouseButton.Right:MouseButton.Left;
            w.MouseMove(a);w.MouseDown(a,button);
            for(int i=1;i<=6;i++)w.MouseMove(new Point(a.X+(z.X-a.X)*i/6,a.Y+(z.Y-a.Y)*i/6),
                right?RawInputModifiers.RightMouseButton:RawInputModifiers.LeftMouseButton);
            w.MouseUp(z,button);Wait();
        }
        void Shot(string name)=>Snap(w,Path.Combine(folder,name+".png"));
        if(finish)
        {
            int room=w.EmptyProject?w.TestMakePlace("Mixed room",0,0x91):0x91;
            Wait();Pump(w.Open(Find(w.Maps,MapKind.Room,room)));Wait();
            w.SetLayer(EditLayer.Lower);Click(w.PaintMode);w.FitMap();w.SetGrid(false);Wait();
            var source=w.RoomModel.Get(room);
            int style=w.PropsModel.Header(room)[2];
            var edges=GameEngine.Run(()=>
            {
                // Add the same 3 x 3 stroke to bare floor and to a ring of old ceiling.
                int Faces(int gap,bool pit=false,bool reserve=false,bool paint=false)
                {
                    var box=new RoomShape{LayoutByte=7<<2};
                    var layer=box.Objects[0];
                    if(gap>=0)
                    {
                        foreach(int edge in new[]{12-gap,40+gap})
                        {
                            RoomTemplates.Ceiling(layer,edge,16,4,24);
                            RoomTemplates.Ceiling(layer,16,edge,24,4);
                        }
                        if(pit)for(int i=0;i<layer.Count;i++)layer[i]=new RoomObject(layer[i].B0,layer[i].B1,0xc2);
                    }
                    var plan=new RoomPaint{JoinedWalls=true};
                    for(int y=16;y<40;y+=8)for(int x=16;x<40;x+=8)plan.Rock.Add(RoomPaint.Block(x,y));
                    if(paint)for(int y=16;y<40;y+=4)plan.Ground[RoomPaint.Patch(12,y)]=0xc5;
                    var keep=new HashSet<int>();
                    if(reserve)for(int y=16;y<40;y++)keep.Add(y*64+14);
                    plan.Rim=RoomCarving.Read(box,0,style,keep).FinishEdges(plan);
                    // End caps outside the brush can share its X or Y. Count only
                    // faces that overlap the stroke, not edges of the old ceiling.
                    bool Overlaps(int start,RoomObject o)=>start<40 && start+2*(4*o.SizeX+o.SizeY)>16;
                    return plan.Compile().Count(o=>RoomObjectBytes.Family(o)==1 && (RoomObjectBytes.Id(o) switch
                    {
                        0x62=>o.X==16 && Overlaps(o.Y,o),0x61=>o.X==36 && Overlaps(o.Y,o),
                        2=>o.Y==16 && Overlaps(o.X,o),1=>o.Y==36 && Overlaps(o.X,o),_=>false
                    }));
                }
                return new[]{Faces(-1),Faces(0),Faces(2),Faces(0,pit:true),Faces(2,reserve:true),Faces(2,paint:true)};
            });
            Pump(edges);
            log("Wall faces at original stroke: "+string.Join(",",edges.Result));
            Check(edges.Result[0]==4,"a freestanding wall has four exposed sides");
            Check(edges.Result[1]==0 && edges.Result[2]==0,"all four sides join flush and across two bare tiles");
            Check(edges.Result[3]==4,"pit backing is not a second wall");
            Check(edges.Result[4]==1 && edges.Result[5]==1,"a protected strip or painted floor prevents a join");
            Tool("Walls");
            Stroke(9,17,9,34);
            Shot("joined");
            Stroke(9,17,9,34,true);
            Check(!w.Shapes.RoomDirty,"removing a new wall restores the old border");
            Stroke(9,17,9,34);
            Stroke(9,17,9,34);
            w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control);Wait();
            Check(!w.Shapes.RoomDirty,"drawing the same wall twice adds no extra face or undo step");
            w.TestKey(Avalonia.Input.Key.Y,KeyModifiers.Control);Wait();
            Tool("Apply");Pump(w.PaintCommit);Wait();
            var joined=w.RoomModel.Get(room);
            Check(!joined.SameAs(source),"the extension commits to the room");
            var added=joined.Objects[0].Skip(source.Objects[0].Count).ToList();
            log("Wall extension: "+string.Join(" ",added.Select(o=>$"{RoomObjectBytes.Family(o)}-{RoomObjectBytes.Id(o):X2}@{o.X},{o.Y}")));
            Check(!added.Any(o=>RoomObjectBytes.Family(o)==1 && RoomObjectBytes.Id(o)==0x62 && o.X==8),"the buried side has no second wall face");
            Check(added.Any(o=>RoomObjectBytes.Family(o)==1 && RoomObjectBytes.Id(o)==0x61 && o.X==12),"the exposed side keeps its native face");
            Check(Enumerable.Range(2,12).All(x=>w.OpenPicture.Attributes[26*64+x]!=0),"there is no walkable slit between the two walls");
            Pump(w.UndoStep(true));Wait();
            Check(w.RoomModel.Get(room).SameAs(source),"one Undo restores every original object");
            Pump(w.UndoStep(false));Wait();
            Click(w.PaintMode);w.FitMap();Wait();
            Tool("Furniture");
            var bed=w.GetVisualDescendants().OfType<ToggleButton>().First(b=>b.Tag is RoomPiece{Name:"Bed",Look:not null});
            var piece=(RoomPiece)bed.Tag;
            Check(!piece.Here && piece.SourceRoom>=0,"a house furnishing is offered in a dungeon with its own graphics");
            Click(bed);Stroke(18,18,18,18);
            w.MouseMove(new Point(6,90));Wait();Shot("furniture");
            Tool("Apply");Pump(w.PaintCommit);Wait();
            var decorated=w.RoomModel.Get(room);
            var placed=decorated.Objects[0].Single(o=>o.Look!=null);
            Check(placed.Look==piece.Look,"Paint keeps the chosen graphics on just the furnishing");
            int Match(Picture pic,int x0,int y0)
            {
                int matches=0;
                for(int i=0;i<piece.Rgba.Length;i++)
                {
                    uint c=piece.Rgba[i];if(c>>24==0)continue;
                    int off=4*((y0*8+i/(piece.W*8))*512+x0*8+i%(piece.W*8));
                    if(pic.Bgra[off+2]>>3==(c&255)>>3 && pic.Bgra[off+1]>>3==(c>>8&255)>>3 && pic.Bgra[off]>>3==(c>>16&255)>>3)matches++;
                }
                return matches;
            }
            int ink=piece.Rgba.Count(c=>c>>24!=0);
            int hit=Match(w.OpenPicture.Picture,18,18);
            log($"Furniture {piece.Family}-{piece.Id:X2} from {piece.SourceRoom:X2} in {room:X2}, {piece.Look}, matched {hit}/{ink}");
            Check(hit==ink && ink>32,"the room and source swatch agree on every opaque furnishing pixel");
            w.TestPut(piece,new PixelPoint(18,33),0);Wait();
            Check(w.RoomModel.Get(room).Objects[0].Count(o=>o.Look==piece.Look)==2,"Stamp uses the same appearance as Paint");
            w.TestMove(w.RoomItems.Single(i=>i.Kind==RoomItemKind.Object && i.Layer==0 && i.Index==decorated.Objects[0].Count),1,0);Wait();
            Check(Match(w.OpenPicture.Picture,19,33)==ink,"moving the stamp keeps its source pixels");
            w.SetTool(PaintTool.Select);w.MapGrid.TestDoubleClick(new PixelPoint(20,34));Wait();
            var toggle=w.GetVisualDescendants().OfType<CheckBox>().Single(b=>b.Name=="RoomSourceGraphics" && b.IsEffectivelyVisible);
            Shot("inspector");
            toggle.IsChecked=false;Wait();
            Check(Match(w.OpenPicture.Picture,19,33)!=ink && Match(w.OpenPicture.Picture,18,18)==ink,"Stamp can use the room tiles for just the selected object");
            Pump(w.UndoStep(true));Wait();
            Check(Match(w.OpenPicture.Picture,19,33)==ink,"Undo restores the source graphics");
            var finalRoom=w.RoomModel.Get(room);
            Check(w.Save(),"the wall and both mixed-style objects save");
            var keeps=RoomBook.Beside(w.DataPath).ObjectLooks[room];
            Check(keeps.Count==2,"the room file records only the two borrowed graphics");
            var savedPlan=w.DecorModel.RoomPaints[$"{room}/0"].Plan;
            savedPlan.JoinedWalls=false; // Emulate a saved stroke from the previous wall brush.
            Click(w.PaintMode);
            Tool("Refresh");
            Check(w.Shapes.RoomDirty && Named("RoomPaintApply").IsEnabled,"older saved walls can be refreshed without repainting them");
            w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control);Wait();
            Check(!w.Shapes.RoomDirty,"refreshing saved paint can be undone as one step");
            Click(w.StampMode);
            savedPlan.JoinedWalls=true;
            var stale=finalRoom.Clone();
            stale.Objects[0][keeps[0].Index]=RoomObjectBytes.Make(1,1,6,4);
            RoomBook.PieceLook.Restore(stale.Objects,keeps);
            Check(stale.Objects[0][keeps[0].Index].Look==null,"changed object bytes never inherit unrelated art");
            var fresh=new MainWindow(new GameDataChoice("Mixed room","",w.DataPath)){Width=1240,Height=820};
            try
            {
                fresh.Show();Pump(fresh.Ready);Pump(fresh.Open(Find(fresh.Maps,MapKind.Room,room)));
                Check(finalRoom.SameAs(fresh.RoomModel.Get(room)),"a fresh editor restores both piece looks with the native bytes");
                Check(Match(fresh.OpenPicture.Picture,18,18)==ink && Match(fresh.OpenPicture.Picture,19,33)==ink,"reopened pixels match both swatches");
                for(int i=0;i<300 && fresh.RoomBusy;i++)Pump(Task.Delay(15));
                Check(fresh.RoomPieces.Any(p=>p.Name=="Bed" && p.Look==piece.Look),"new placements still use the source swatch after reopening");
                var path=fresh.DataPath;
                var game=GameEngine.Run(()=>
                {
                    RoomBook.Apply(path);
                    var loaded=Game.World.Rooms[room].Definition;
                    var drawing=Game.Graphics.RoomDrawing(loaded);
                    return loaded.Objects[0].Count(o=>o.Look==piece.Look)==2 && drawing.LookAt(19,19)==piece.Look &&
                        drawing.LookAt(20,34)==piece.Look && drawing.LookAt(16,16)==null;
                });
                Pump(game);Check(game.Result,"the gameplay loader assigns the source art to both objects and leaves the floor local");
            }
            finally{fresh.Close();}
            log($"Room finish: {count} passed");
            return;
        }
        if(originals)
        {
            void Begin(int room)
            {
                Wait();Pump(w.Open(Find(w.Maps,MapKind.Room,room)));Wait();
                w.SetLayer(EditLayer.Lower);Click(w.PaintMode);w.FitMap();w.SetGrid(false);Wait();Tool("Carve");
            }
            void Apply(){Tool("Apply");Pump(w.PaintCommit);Wait();}
            const int mire=0x91;
            var rooms=Enumerable.Range(0,MapCatalog.RoomCount).Select(i=>
                (Room:w.RoomModel.Get(i),Tileset:w.PropsModel.Header(i)[2])).ToList();
            var trace=GameEngine.Run(()=>
            {
                foreach(var r in rooms)RoomCarving.Read(r.Room,0,r.Tileset,new());
                return rooms.Count;
            });
            Pump(trace);
            Check(trace.Result==MapCatalog.RoomCount,"the wall trace reads all "+trace.Result+" native rooms");
            Begin(mire);
            var before=w.RoomModel.Get(mire);
            var events=w.BookModel.ToJson();
            var attrs=w.OpenPicture.Attributes;
            Shot("original");
            Stroke(12,26,18,26);
            Check(!w.Shapes.RoomDirty,"Carve leaves original floor untouched");
            Stroke(2,14,2,42);
            Check(!w.Shapes.RoomDirty,"the outer boundary cannot be opened");
            Stroke(18,27,41,27);
            log($"Carve preview: {w.Shapes._count.Text}");
            Shot("passage");
            Check(w.Shapes.RoomDirty && w.Shapes.ApplyButton.IsEnabled && before.SameAs(w.RoomModel.Get(mire)),"a single drag opens a draft through an original layout wall");
            w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control);Wait();
            Check(!w.Shapes.RoomDirty,"stroke undo restores the original partition");
            w.TestKey(Avalonia.Input.Key.Y,KeyModifiers.Control);Wait();
            Check(w.Shapes.RoomDirty,"stroke redo reopens the passage");
            Apply();
            var cut=w.RoomModel.Get(mire);
            var paint=w.DecorModel.RoomPaints[$"{mire}/0"];
            Check(RoomTemplates.LayoutOf(cut.LayoutByte)==7 && (cut.LayoutByte&3)==(before.LayoutByte&3),"camera spans the new passage and keeps the starting quadrant");
            Check(paint.Frame?.Original==before.LayoutByte && paint.Matches(cut.Objects[0]),"the original frame and the cut are tracked separately");
            var stamped=cut.Clone();
            stamped.Objects[0][0]=RoomObjectBytes.Make(1,0x61,1,2);
            Check(!paint.Matches(stamped.Objects[0]),"Stamp edits to the retained frame detach it safely");
            Check(before.Objects[0].SequenceEqual(cut.Objects[0].Skip(paint.Frame.Bytes.Length).Take(before.Objects[0].Count)) &&
                before.Objects[1].SequenceEqual(cut.Objects[1]) && before.Objects[2].SequenceEqual(cut.Objects[2]),"all authored objects retain their order on all layers");
            Check(before.Doors.Zip(cut.Doors).All(p=>p.First.SequenceEqual(p.Second)) && events==w.BookModel.ToJson() &&
                before.Blocks.SequenceEqual(cut.Blocks) && before.Torches.SequenceEqual(cut.Torches),"doors, events, blocks and torches survive the cut");
            log("Passage collision: "+string.Join(" ",Enumerable.Range(20,22).Select(x=>$"{x}={attrs[28*64+x]:X2}/{w.OpenPicture.Attributes[28*64+x]:X2}")));
            Check(Enumerable.Range(23,17).All(x=>w.OpenPicture.Attributes[28*64+x]==attrs[28*64+20]),"the entire opening has ordinary floor collision");
            Check(paint.Plan.Rim.Length==6,"both wall ends have a face and two matching corners");
            Check(Enumerable.Range(0,4096).All(t=>t/64 is >=20 and <36 && t%64 is >=24 and <40 ||
                attrs[t]==w.OpenPicture.Attributes[t]),"all collision outside the passage and its end caps is unchanged");
            Pump(w.UndoStep(true));Wait();
            Check(before.SameAs(w.RoomModel.Get(mire)) && !w.DecorModel.RoomPaints.ContainsKey($"{mire}/0"),"one map Undo restores exact room bytes and removes paint metadata");
            Pump(w.UndoStep(false));Wait();
            Check(cut.SameAs(w.RoomModel.Get(mire)) && w.Save(),"redo and save the original dungeon edit");
            var fresh=new MainWindow(new GameDataChoice("Carved layout","",w.DataPath)){Width=1240,Height=820};
            var first=w;
            try
            {
                w=fresh;w.Show();Pump(w.Ready);Begin(mire);
                Check(cut.SameAs(w.RoomModel.Get(mire)) && !w.Shapes.RoomDirty,"a fresh editor sees the saved passage as the starting room");
                var reloaded=w.RoomModel.Get(mire);
                var walk=GameEngine.Run(()=>WalkOriginalRoom(mire,reloaded));
                Pump(walk);
                foreach(var (success,label) in walk.Result)Check(success,label);
                Stroke(18,27,41,27,true);
                Check(w.Shapes.ApplyButton.IsEnabled,"right-drag restores saved original masonry");
                Apply();
                Check(before.SameAs(w.RoomModel.Get(mire)) && !w.DecorModel.RoomPaints.ContainsKey($"{mire}/0"),"closing the cut restores the exact original layout, wall objects and camera");
                Begin(0x12);
                var sanctuary=w.RoomModel.Get(0x12);
                Stroke(10,28,20,28);
                Shot("side-wall");
                Check(w.Shapes.ApplyButton.IsEnabled,"an explicit wall and the ceiling behind it can be carved");
                Apply();
                log("Recess collision: "+string.Join(" ",Enumerable.Range(8,14).Select(x=>$"{x}={w.OpenPicture.Attributes[27*64+x]:X2}")));
                Check(w.RoomModel.Get(0x12).LayoutByte==sanctuary.LayoutByte && w.OpenPicture.Attributes[27*64+15]==0 &&
                    w.OpenPicture.Attributes[27*64+10]==0,"a recess opens without changing an unsplit camera");
                Check(sanctuary.Objects[0].SequenceEqual(w.RoomModel.Get(0x12).Objects[0].Take(sanctuary.Objects[0].Count)),"original side-wall and furnishing commands are intact");
                Begin(0x63);
                Stroke(14,35,14,35);
                Check(!w.Shapes.RoomDirty,"a door in the divider protects its landing from a direct cut");
                Click(w.StampMode);
                const int three=0x96;
                Begin(three);
                var split=w.RoomModel.Get(three);
                var oldAttrs=w.OpenPicture.Attributes;
                Stroke(51,19,51,41);
                Shot("horizontal");
                Check(w.Shapes.ApplyButton.IsEnabled,"the same brush cuts a horizontal partition");
                Apply();
                Check(RoomTemplates.LayoutOf(w.RoomModel.Get(three).LayoutByte)==1,"only the two right quarters join while the left half stays separate");
                log("Horizontal divider: "+string.Join(" ",Enumerable.Range(24,16).Select(y=>$"{y}={w.OpenPicture.Attributes[y*64+51]:X2}")));
                Check(Enumerable.Range(24,16).All(y=>w.OpenPicture.Attributes[y*64+51]==0),"both faces and the ceiling of a horizontal divider become walkable");
                Check(split.Doors.Zip(w.RoomModel.Get(three).Doors).All(p=>p.First.SequenceEqual(p.Second)) &&
                    Enumerable.Range(0,4096).All(i=>i%64>=32 || oldAttrs[i]==w.OpenPicture.Attributes[i]),"the other half and all doors retain their original collision and data");
                Begin(three);Tool("ClearWalls");Apply();
                Check(split.SameAs(w.RoomModel.Get(three)),"Reset walls restores the original three-part layout");
            }
            finally {fresh.Close();w=first;}
            log($"Original dungeon carving: {count} passed");
            return;
        }
        int id=w.EmptyProject?w.TestMakePlace("Dungeon paint",0,w.TestLooks(0).First().Room):0xc9;
        Wait();var node=Find(w.Maps,MapKind.Room,id);
        Pump(w.Open(node));Wait();Pump(w.EnterMapEvents());Wait();
        var original=w.RoomModel.Get(id);
        var book=w.BookModel.ToJson();
        Click(w.PaintMode);w.FitMap();w.SetGrid(false);Wait();
        Check(w.Shapes is {RoomCanvas:true} && w.PaintMode.IsChecked==true,"Paint opens directly over the room from Events");
        Check(!w.Shapes.NeedsReview && !w.Shapes.ApplyButton.IsEnabled,"no empty undo step on entry");
        Click(w.CanvasLayout);Wait();
        var bottom=w.GetVisualDescendants().OfType<Border>().Single(c=>c.Name=="OtherToolsBottomDock");
        Check(bottom.IsEffectivelyVisible&&w.Shapes.PaintPanel.GetVisualAncestors().Contains(bottom),"room paint library docks in the bottom while retaining its contextual tools");
        Shot("room-tools-bottom");Click(w.LibraryLayout);Wait();w.FitMap();Wait();
        Check(w.Shapes.PaintPanel.IsEffectivelyVisible&&!w.GetVisualDescendants().Contains(bottom),"room paint library returns to side without resetting the draft");
        Shot("panel");
        Stroke(18,18,44,18);
        Check(w.Shapes.ApplyButton.IsEnabled && w.Shapes.RoomDirty,"dragging walls produces a native preview");
        Check(original.SameAs(w.RoomModel.Get(id)),"preview has no effect on the saved room");
        Shot("walls");
        var compare=(ToggleButton)Named("RoomPaintCompare");
        compare.IsChecked=true;Wait();
        Check(!w.Shapes.ApplyButton.IsEnabled,"Original is a read-only view");
        compare.IsChecked=false;Wait();
        Check(w.Shapes.ApplyButton.IsEnabled,"leaving comparison restores the draft");
        Stroke(18,18,44,18,true);
        Check(!w.Shapes.RoomDirty,"right-drag reverses the wall brush without changing the original");
        w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control);Wait();
        Tool("Carve");Stroke(27,18,27,18);
        Shot("cut");
        w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control);Wait();
        Check(w.Shapes.RoomDirty,"stroke undo leaves the preceding wall in place");
        w.TestKey(Avalonia.Input.Key.Y,KeyModifiers.Control);Wait();
        Tool("ClearWalls");
        Check(!w.Shapes.RoomDirty,"clearing all painted walls restores the original empty plan");
        Tool("Fill");
        Check(((ToggleButton)Named("RoomPaintCarve")).IsChecked==true,"Fill switches to carving");
        Tool("Shape1"); Stroke(10,10,27,35);
        Stroke(33,25,52,53);
        Tool("Shape0"); Stroke(18,28,45,28);
        Check(w.Shapes.ApplyButton.IsEnabled,"overlapping rooms connected by a carved passage compile");
        Shot("carve");
        foreach(string category in new[]{"Floors","Furniture","Debris","Decor"})
        {
            Tool(category);
            var choices=w.GetVisualDescendants().OfType<ToggleButton>().Where(b=>b.Name?.StartsWith("RoomSwatch_")==true).ToList();
            log(category+" options: "+string.Join(" ",choices.Select(c=>((RoomPiece)c.Tag).Name)));
            Check(choices.Any(b=>b.IsChecked==true),category+" offers a selected visual brush");
            if(category=="Furniture")Shot("furniture");
        }
        Tool("Floors"); Tool("Shape1"); Stroke(12,12,26,20);
        Shot("floors");
        Tool("Pits"); Stroke(39,36,47,46);
        var pits=w.GetVisualDescendants().OfType<CheckBox>().Single(c=>c.Name=="RoomPaintPitReturn");
        if(w.EmptyProject)
        {
            Check(pits.IsChecked==true,"a new room without a destination defaults to a safe pit return");
            pits.IsChecked=false;Wait();
            w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control);Wait();
            Check(pits.IsChecked==true,"Undo restores the choice of pit behavior");
        }
        Shot("pits");
        Tool("Rails");Tool("Shape0");Stroke(34,34,50,34);
        Stroke(49,34,49,47);
        if(w.EmptyProject)
        {
            Stroke(41,34,41,34,true);
            w.TestKey(Avalonia.Input.Key.Z,KeyModifiers.Control);Wait();
        }
        Tool("Debris");Stroke(34,49,46,49);
        Tool("Furniture");Stroke(14,25,14,25);
        Stroke(24,25,24,25);
        Tool("Decor");
        if(w.EmptyProject)Click(Named("RoomSwatch_2_20"));
        Stroke(40,27,40,27);
        Check(w.Shapes.ApplyButton.IsEnabled,"mixed room materials preview together");
        Shot("decor");
        w.TestKey(Avalonia.Input.Key.C);Wait();
        Check(w.Shapes.CanvasMap.Overlay!=null,"C shows the game collision overlay for the draft");
        Shot("collision");
        w.TestKey(Avalonia.Input.Key.C);Wait();
        Check(w.Shapes.CanvasMap.Overlay==null && w.Shapes.ApplyButton.IsEnabled,"hiding collision keeps the painting ready to apply");
        Tool("Apply");Pump(w.PaintCommit);Wait();
        var painted=w.RoomModel.Get(id);
        log($"Applied: {w.StateText} {w.Shapes?._count.Text}");
        Check(w.Shapes==null && !painted.SameAs(original),"Apply updates the room and returns to Stamp");
        Check(w.BookModel.ToJson()==book && original.Doors.Zip(painted.Doors).All(p=>p.First.SequenceEqual(p.Second)),"event book and door list preserved");
        int prefix=w.DecorModel.RoomPaints[$"{id}/0"].Frame?.Bytes.Length??0;
        Check(original.Objects[0].SequenceEqual(painted.Objects[0].Skip(prefix).Take(original.Objects[0].Count)) && original.Objects[1].SequenceEqual(painted.Objects[1]) && original.Objects[2].SequenceEqual(painted.Objects[2]),"original room objects and other layers intact");
        Check(w.OpenPicture.ByTheGame,"the game renders the committed room");
        log("Painted types: "+string.Join(" ",painted.Objects[0].Skip(original.Objects[0].Count).GroupBy(RoomObjectBytes.Id).Select(g=>$"{g.Key:X2}x{g.Count()}")));
        log("Attributes: "+string.Join(", ",new[]{(2,2),(12,12),(18,27),(32,27),(42,41),(37,34),(49,37),(26,45)}.Select(q=>$"{q.Item1},{q.Item2}={w.OpenPicture.Attributes[q.Item2*64+q.Item1]:X2}")));
        Shot("applied");
        Pump(w.UndoStep(true));Wait();
        Check(original.SameAs(w.RoomModel.Get(id)),"one map Undo restores the exact original room");
        if(w.EmptyProject)Check(!RoomBook.FromJson(w.TestRoomsJson).Room(id).PitsHurt,"map Undo includes the pit rule");
        Pump(w.UndoStep(false));Wait();
        Check(painted.SameAs(w.RoomModel.Get(id)),"Redo restores all of the painting");
        Check(w.Save(),"the painted room saves");
        var decor=DecorBook.Beside(w.DataPath);
        Check(decor.RoomPaints.TryGetValue($"{id}/0",out var saved) && saved.Matches(painted.Objects[0]),"editable metadata follows the exact native room pieces");
        log($"Saved paint: {saved.Plan.Ground.Count} floor, {saved.Plan.Rock.Count} wall, {saved.Plan.Props.Count} props, {saved.Plan.Across.Count}+{saved.Plan.Down.Count} rail");
        Check(saved.Plan.Compile().Select(RoomPaint.Pack).SequenceEqual(saved.Bytes),"recompiling the saved brush data produces exactly the same native commands");
        var altered=painted.Clone();
        altered.Objects[0].RemoveAt(saved.Start);
        Check(!saved.Matches(altered.Objects[0]),"Stamp edits cannot be silently replaced on the next paint session");
        if(w.EmptyProject)
        {
            Check(RoomBook.Beside(w.DataPath).Room(id).PitsHurt,"Redo and save retain the custom room pit rule");
            Check(saved.Plan.Ground.Values.Contains(0xc5) && saved.Plan.Ground.Values.Contains(0xa4)
                && saved.Plan.Props.Count>=3 && saved.Plan.Across.Count==17 && saved.Plan.Down.Count==14,"surfaces, decoration and both railing directions persist");
            var walk=GameEngine.Run(()=>WalkPaintedRoom(w.DataPath,id,folder));
            Pump(walk);
            foreach(var (success,label) in walk.Result)Check(success,label);
        }
        var originalWindow=w;
        var reopened=new MainWindow(new GameDataChoice("Reopen painted room","",w.DataPath)){Width=1160,Height=720};
        try
        {
            reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(Find(reopened.Maps,MapKind.Room,id)));
            Check(painted.SameAs(reopened.RoomModel.Get(id)),"a fresh editor reopens exactly the saved room");
            w=reopened;w.SetLayer(EditLayer.Lower);Click(w.PaintMode);w.FitMap();Wait();
            int rock=saved.Plan.Rock.OrderBy(b=>Math.Abs(b/8-5)+Math.Abs(b%8-3)).First();
            int x=rock%8*8+3,y=rock/8*8+3;
            Tool("Carve");Stroke(x,y,x,y);
            Check(w.Shapes.RoomDirty && w.Shapes.ApplyButton.IsEnabled,"saved walls are still carveable after reopening");
            Shot("reopened");
            w.TestSwitchChoice=_=>1; Click(w.StampMode);
            Check(w.Shapes==null && painted.SameAs(w.RoomModel.Get(id)),"discarding a new draft preserves the saved room");
        }
        finally {reopened.Close();}
        if(originalWindow.EmptyProject)
        {
            w=originalWindow;
            int house=w.TestMakePlace("Furnishing studio",1,0x104);
            Wait();Pump(w.Open(Find(w.Maps,MapKind.Room,house)));Wait();
            Pump(w.EnterMapEvents());Wait();
            w.TestKey(Avalonia.Input.Key.T);Pump(w.WorkspaceSwitch);Wait();w.FitMap();Wait();
            Check(w.Shapes is {RoomCanvas:true},"T opens painting from the event layer of a house");
            Tool("Furniture");
            Shot("house");
            var bed=w.GetVisualDescendants().OfType<ToggleButton>().FirstOrDefault(c=>c.Tag is RoomPiece {Name:"Bed"});
            Check(bed!=null,"a house offers a bed from its own graphics without searching other styles");
            Click(bed);
            Check(w.MapGrid.Ghost!=null,"a furnishing follows the cursor before placement");
            Stroke(15,14,15,14);
            Tool("Apply");Pump(w.PaintCommit);Wait();
            Check(w.Shapes==null && w.RoomModel.Get(house).Objects[0].Any(o=>RoomLook.NameOf(o)=="Bed"),"the selected bed is placed as native room furniture");
            Check(w.Save(),"the house and painted dungeon save together");
        }
        log($"Room painting: {count} passed");
    }

    private static List<(bool,string)> WalkOriginalRoom(int id,RoomShape shape)
    {
        var results=new List<(bool,string)>();
        var snapshot=ZeldaRtl.CaptureState();
        var runner=MapEventRunner.Instance;
        void Frame(Buttons input=Buttons.None)
        {
            GraphicsRegistry.Instance.BeginFrame();
            ZeldaRtl.RunFrame((int)runner.Filter(input,Buttons.None));
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame();
            GraphicsRegistry.Instance.SortForDrawing();
        }
        try
        {
            runner.Use(new());Ram.sram_progress_indicator=2;
            Game.World.ModWorlds.Warp(null,0x2c,18,12);
            for(int i=0;i<500 && !(i>45 && Ram.main_module_index==9 && Ram.submodule_index==0);i++)Frame();
            Game.Link.MaxHealth=160;Game.Link.Health=160;Ram.link_player_handler_state=0;
            var d=Game.World.Rooms[id].Original;
            GameEngine.ShapeInto(d,shape);
            Game.World.Rooms[id].Set(d);
            Game.World.Rooms.Enter(id,10,13);
            string map=EventBook.MapKey(true,id);
            for(int i=0;i<600 && !(i>55 && Game.World.IsIndoors && MapEventRunner.MapNow()==map && Ram.submodule_index==0);i++)Frame();
            results.Add((Game.World.IsIndoors && MapEventRunner.MapNow()==map,"the engine enters the edited native dungeon"));
            var from=MapEventRunner.LinkCell(map);
            int camera=Ram.BG2HOFS_copy2;
            for(int i=0;i<220 && MapEventRunner.LinkCell(map).X<20;i++)Frame(Buttons.Right);
            var to=MapEventRunner.LinkCell(map);
            results.Add((from.X<13 && to.X>=20 && MapEventRunner.MapNow()==map,$"the player walks all the way across the original partition ({from} to {to})"));
            results.Add((Ram.BG2HOFS_copy2>camera+80,$"the camera scrolls across the opening ({camera} to {Ram.BG2HOFS_copy2})"));
        }
        finally {Game.World.Rooms[id].Reset();runner.Use(new());ZeldaRtl.RestoreState(snapshot);}
        return results;
    }

    private static List<(bool,string)> WalkPaintedRoom(string assets,int id,string folder)
    {
        var results=new List<(bool,string)>();
        var snapshot=ZeldaRtl.CaptureState();
        var runner=MapEventRunner.Instance;
        void Frame(Buttons input=Buttons.None)
        {
            GraphicsRegistry.Instance.BeginFrame();
            ZeldaRtl.RunFrame((int)runner.Filter(input,Buttons.None));
            runner.AfterFrame(); TextRegistry.Instance.AfterFrame();
            GraphicsRegistry.Instance.SortForDrawing();
        }
        try
        {
            runner.Use(new());Ram.sram_progress_indicator=2;
            Game.World.ModWorlds.Warp(null,0x2c,18,12);
            for(int i=0;i<500 && !(i>45 && Ram.main_module_index==9 && Ram.submodule_index==0);i++)Frame();
            Game.Link.MaxHealth=160;Game.Link.Health=160;Ram.link_player_handler_state=0;
            RoomBook.Apply(assets);
            Game.World.Rooms.Enter(id,13,13);
            string map=EventBook.MapKey(true,id);
            for(int i=0;i<600 && !(i>55 && Game.World.IsIndoors && MapEventRunner.MapNow()==map && Ram.submodule_index==0);i++)Frame();
            results.Add((Game.World.IsIndoors && MapEventRunner.MapNow()==map,"the engine enters the saved custom room"));
            int Tile(int x,int y)=>Ram.Get_dung_bg2_attr_table(x+y*64);
            results.Add((Tile(12,12)==0 && Tile(32,27)==0 && Tile(26,45)==1,"the painted floor and carved passage are walkable and the filled area is solid"));
            results.Add((Tile(42,41)==0x20 && Tile(37,34)==2 && Tile(49,37)==2,"the runtime loads pit and railing collision on the painted tiles"));
            var start=MapEventRunner.LinkCell(map);
            for(int i=0;i<100 && MapEventRunner.LinkCell(map).X<18;i++)Frame(Buttons.Right);
            var after=MapEventRunner.LinkCell(map);
            results.Add((after.X>=18 && after.X>start.X,$"Link walks across the carved passage ({start} to {after})"));
            for(int i=0;i<65;i++)Frame(Buttons.Down);
            var stopped=MapEventRunner.LinkCell(map);
            results.Add((stopped.Y>after.Y && stopped.Y<17 && stopped.X==after.X,$"the painted railing stops Link before the pit ({stopped})"));
            int side=ZeldaRtl.Env.ppu.extraLeftRight,width=256+side*2;
            var buffer=new byte[width*240*4];
            ZeldaRtl.DrawPpuFrame(buffer,width*4,Triforge.Snes.Ppu.kPpuRenderFlags_NewRenderer);
            var pixels=new uint[256*224];
            for(int y=0;y<224;y++)for(int x=0;x<256;x++)
            {
                int at=(y*width+x+side)*4;
                pixels[y*256+x]=0xff000000u | (uint)buffer[at+2] | (uint)buffer[at+1]<<8 | (uint)buffer[at]<<16;
            }
            Controls.Png.Write(Path.Combine(folder,"playing.png"),pixels,256,224);
            bool returns=Triforge.ZeldaGame.Dungeon.Dungeon_IsPitThatHurtsPlayer();
            results.Add((returns,"the game registers the custom room’s pit return"));
            if(returns)
            {
                int health=Game.Link.Health;
                Game.Link.X=Game.World.Rooms.WorldX((RoomId)id,33*8);
                Game.Link.Y=Game.World.Rooms.WorldY((RoomId)id,40*8);
                for(int i=0;i<185 && Game.Link.Health==health;i++)Frame(Buttons.Right);
                for(int i=0;i<180;i++)Frame();
                var returned=MapEventRunner.LinkCell(map);
                results.Add((Game.Link.Health<health && MapEventRunner.MapNow()==map && Ram.submodule_index==0 &&
                    returned.X<18,$"Link falls, takes damage and returns to this room ({health} to {Game.Link.Health}, {returned})"));
            }
        }
        finally {runner.Use(new());ZeldaRtl.RestoreState(snapshot);}
        return results;
    }
}
