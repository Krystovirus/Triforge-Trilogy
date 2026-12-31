using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Triforge.Editor.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.ZeldaGame;
using Dungeon=Triforge.ZeldaGame.Dungeon;
using static Triforge.ZeldaGame.Ram;

namespace Triforge.Editor;

/// <summary>
/// <c>--scenes</c> (GD Editor 2, phase 4): a copy of the game data made "The real game" as the launcher makes it, opened:
/// its 24 story scenes made events (on their characters' maps and tiles, or common events), written beside it at once,
/// not made twice; a scene event shown on its map, its page (the trigger, the scene, Back to the game's); then played by
/// the game's engine, scene by scene: what the C writes (its own expression, kept here as written in the C) against
/// what the scene's event writes, both from the same game file, byte for byte; a scene's event changed writes the
/// change, and the game no longer writes it.
/// </summary>
internal static partial class SelfTest
{
    private static void Scenes(MainWindow main, string folder, string assets, Action<string> Log)
    {
        int ok = 0, failed = 0, n = 0;
        void Check(string what, bool good, string detail = "")
        {
            n++;
            if (good) ok++; else failed++;
            Log($"scenes {n:00}: {(good ? "OK" : "FAILED")} {what}{(detail.Length > 0 ? " - " + detail : "")}");
        }
        string real = Path.Combine(folder, "roms", "REAL");
        Directory.CreateDirectory(real);
        File.Copy(assets, Path.Combine(real, "zelda3_assets.dat"), true);
        File.WriteAllText(Path.Combine(real, "rom.json"), "{ \"sha1\": \"REAL\", \"name\": \"Real\", \"label\": \"USA\", \"language\": \"us\", \"builder\": 20 }");
        File.WriteAllText(Path.Combine(real, WorldBook.FileName), "{ \"Version\": 1, \"Kind\": \"Game\", \"Name\": \"My Hyrule\", \"NextMapId\": 1, \"NextFolderId\": 1 }");
        var w = new MainWindow(new GameDataChoice("A Link to the Past", "", Path.Combine(real, "zelda3_assets.dat"))) { Width = 1400, Height = 860 };
        w.Show();
        Pump(w.Ready);
        void Settle() { for (int i = 0; i < 800 && (i < 6 || w.RoomBusy); i++) Pump(Task.Delay(10)); }
        Settle();

        var book = EventBook.Beside(w.DataPath);
        var world = WorldBook.Beside(w.DataPath);
        int onMaps = book.Events.Count(e => e.Pages.Any(p => p.Trigger == EventTrigger.Scene)), common = book.Common.Count(c => c.Trigger == EventTrigger.Scene);
        Check("the 24 scenes made events at the first opening, written beside the game data", onMaps + common == GameScenes.All.Length && world.Scenes && w.TestScenesMade == 24, $"{onMaps} on maps, {common} common");
        foreach (var (name, map) in new[] { ("UncleGaveSword", "room:055"), ("UncleLeftHouse", "room:104"), ("ZeldaFreed", "room:080"), ("PriestDying", "room:012"), ("AgahnimBeaten", "room:020"), ("SahasrahlaSpoke", ""), ("HoboGaveBottle", "") })
        {
            var ev = book.Events.FirstOrDefault(e => e.Pages[0].Scene == name);
            Check($"{name}: on its character's map{(map.Length > 0 ? " " + map : "")}", ev != null && (map.Length == 0 || ev.Map == map), ev == null ? "none" : $"{ev.Name} on {ev.Map} at {ev.X},{ev.Y}");
        }
        Check("the pendants, the crystals, the maidens: common events", new[] { "PendantGot", "CrystalGot", "MaidenSpoke" }.All(s => book.Common.Any(c => c.Scene == s)));
        var uncle = book.Events.First(e => e.Pages[0].Scene == "UncleGaveSword");
        Check("the uncle's commands: starting point 3, the uncle's sword switch, chapter 1", string.Join("; ", uncle.Pages[0].Commands.Select(c => EventCommands.Describe(c, book))) is var said
            && said.Contains("9006: Starting point") && said.Contains("9002: Uncle gave the sword") && said.Contains("9001: Chapter"), said);
        Check("the uncle's words and gift: the game's message 0x0E, the sword and shield (0x73 gives item 0)", uncle.Pages[0].Commands.Any(c => c.Op == "gamewords" && c.Arg(0) == 0x0e)
            && uncle.Pages[0].Commands.Any(c => c.Op == "gamegift" && c.Arg(0) == 0x73 && c.Arg(1) == 0), said);
        Check("Insert offers no scene line (the game's words, the game's gift)", !EventCommands.All.Where(k => !k.SceneOnly).Any(k => k.Op is "gamewords" or "gamegift"));
        w.Close();

        // a project converted before the words and gifts (lot 1): they are put in at its opening
        var lot1 = EventBook.FromJson(book.ToJson());
        foreach (var p in lot1.Events.SelectMany(e => e.Pages)) p.Commands.RemoveAll(c => c.Op is "gamewords" or "gamegift");
        foreach (var c in lot1.Common) c.Commands.RemoveAll(x => x.Op is "gamewords" or "gamegift");
        lot1.WriteBeside(w.DataPath);
        world.ScenesLot = 1; world.WriteBeside(w.DataPath);
        var wu = new MainWindow(new GameDataChoice("A Link to the Past", "", Path.Combine(real, "zelda3_assets.dat"))) { Width = 1400, Height = 860 };
        wu.Show();
        Pump(wu.Ready);
        for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        wu.Close();
        Check("a project of lot 1 opened: its scenes' words and gifts put back, the same as made now", EventBook.Beside(w.DataPath).ToJson() == book.ToJson() && WorldBook.Beside(w.DataPath).ScenesLot == 2);

        // opened again: not made twice
        var w2 = new MainWindow(new GameDataChoice("A Link to the Past", "", Path.Combine(real, "zelda3_assets.dat"))) { Width = 1400, Height = 860 };
        w2.Show();
        Pump(w2.Ready);
        for (int i = 0; i < 100; i++) Pump(Task.Delay(10));
        Check("opened again: the scenes not made twice", EventBook.Beside(w2.DataPath).ToJson() == book.ToJson() && w2.TestScenesMade == 24);
        var nodes = w2.StoryNodes();
        Check("story graph holds all 24 original scenes without ID collisions", nodes.Count == 24 && nodes.Select(n => n.Id).Distinct().Count() == 24 && nodes.Count(n => n.Id < 0) == common);
        int SceneId(string key) => nodes.Single(n => n.Pages[0].Scene == key).Id;
        bool PathExists(string from, string to) => w2.StoryEdges().Any(edge => edge.From == SceneId(from) && edge.To == SceneId(to) && edge.Label.StartsWith("Route /"));
        Check("original rescue and escort routes", PathExists("ZeldaFreed","MantlePushed") && PathExists("OldManFollows","OldManHome"));
        Check("original prize and smith routes", PathExists("PendantGot","MasterSwordDrawn") && PathExists("SmithyTookSword","SmithyGaveSword"));
        var crystal = nodes.Single(n => n.Pages[0].Scene == "CrystalGot");
        Check("crystal reward can affect maiden condition", w2.StoryEdges().Any(e => e.From == crystal.Id && e.To == nodes.Single(n => n.Pages[0].Scene == "MaidenSpoke").Id));
        var previousGates = w2.BookModel.Gates;
        w2.BookModel.Gates = [new StoryGate { Rule = "MasterSword", Kind = GateKind.Always }];
        Check("custom gate replaces default pendant route", !PathExists("PendantGot","MasterSwordDrawn"));
        w2.BookModel.Gates = previousGates;
        string originalBook = w2.BookModel.ToJson();
        StoryMapChecks(w2,folder,Log);
        w2.ShowStory(crystal.Id);
        for (int i = 0; i < 20; i++) Pump(Task.Delay(15));
        Snap(w2, Path.Combine(folder, "original-scenes.png"));
        void PressPuzzle(string name)
        {
            var b=w2.GetVisualDescendants().OfType<Button>().Single(x=>x.Name==name);
            b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            for(int i=0;i<15;i++)Pump(Task.Delay(15));
        }
        var propsBefore=w2.PropsModel.Snapshot();
        var headersBefore=Enumerable.Range(0,MapCatalog.RoomCount).Select(w2.PropsModel.Header).ToArray();
        bool OriginalHeaders(MainWindow window)=>headersBefore.Select((h,r)=>h.SequenceEqual(window.PropsModel.Header(r))).All(x=>x);
        PressPuzzle("RoomPuzzles");
        int puzzleId=w2._puzzleRoom, offset=5+w2._puzzleSlot;
        var oldHeader=w2.PropsModel.Header(puzzleId);
        var pinShape=new RoomShape();
        pinShape.Objects[0].Add(RoomObjectBytes.Make(3,0x19,4,8));
        pinShape.Objects[0].Add(RoomObjectBytes.Make(3,0x31,10,12));
        pinShape.Objects[2].Add(RoomObjectBytes.Make(3,0x13,12,20));
        pinShape.Blocks.Add(0x4004);
        var pinList=w2.PuzzlePins(puzzleId,pinShape);
        Check("Map filters big chest and locates switch and block layers",pinList.Count==3 &&
            pinList.Any(p=>p.Kind=="Switch" && p.Layer==2 && p.X==96 && p.Y==160) &&
            pinList.Any(p=>p.Kind=="Block" && p.Layer==2 && p.X==16) && pinList.Single(p=>p.Output).X==32);
        Check("Check all seven native map links",MainWindow.PinRule("Torch","Shutter",false)==51 &&
            MainWindow.PinRule("Torch","Chest",false)==62 && MainWindow.PinRule("Block","Shutter",false)==19 &&
            MainWindow.PinRule("Block","Chest",false)==60 && MainWindow.PinRule("Switch","Chest",false)==39 &&
            MainWindow.PinRule("Switch","Shutter",false)==22 && MainWindow.PinRule("Switch","Shutter",true)==23 &&
            MainWindow.PinRule("Torch","Block",false)==0);
        Check("Puzzle browser reads existing tag",oldHeader[offset]!=0 && MapProperties.Same(propsBefore,w2.PropsModel.Snapshot()),$"{puzzleId:X3} tag {oldHeader[offset]}");
        var testLights=w2.GetVisualDescendants().OfType<CheckBox>().Where(x=>x.Name?.StartsWith("PuzzleTorch")==true).ToList();
        Check("Original torch inputs",testLights.Count>=4);
        if(testLights.Count>=4)
        {
            var signal=w2.GetVisualDescendants().OfType<TextBlock>().Single(x=>x.Name=="PuzzleSignal");
            foreach(var light in testLights)light.IsChecked=false;
            foreach(var light in testLights.Take(4))light.IsChecked=true;
            Check("Four torches send open",signal.Text.Contains("Open signal"));
            testLights[0].IsChecked=false;
            Check("Extinguishing closes shutters",signal.Text.Contains("Close signal"));
        }
        Pump(Task.Delay(100));
        Snap(w2,Path.Combine(folder,"room-puzzles.png"));
        void ConnectPins()
        {
            PressPuzzle("PuzzleConnect");
            for(int i=0;i<150 && !w2.GetVisualDescendants().Any(x=>x.Name=="WireBoard");i++)Pump(Task.Delay(20));
            PressPuzzle("WireT1");PressPuzzle("WireD1");
        }
        ConnectPins();
        Snap(w2,Path.Combine(folder,"map-connections.png"));
        PressPuzzle("WireExisting");
        Check("Inspect native link without changing data",OriginalHeaders(w2));
        w2.ShowEditor();
        Pump(w2.GoToMap(MapKind.Room,puzzleId));
        w2.ShowTab(SideTab.Place);
        w2.SetTool(PaintTool.Select);
        w2.FitMap();
        for(int i=0;i<100 && !w2.RoomItems.Any(it=>it.Kind==RoomItemKind.Torch);i++)Pump(Task.Delay(15));
        var torchItem=w2.RoomItems.First(it=>it.Kind==RoomItemKind.Torch);
        var point=new PixelPoint(torchItem.X/8,torchItem.Y/8);
        w2.MapGrid.TestMove(point,Avalonia.Input.KeyModifiers.None);
        w2.MapGrid.TestButton(Avalonia.Input.MouseButton.Left,point,Avalonia.Input.KeyModifiers.None);
        w2.MapGrid.TestUp(point);
        for(int i=0;i<30;i++)Pump(Task.Delay(15));
        Snap(w2,Path.Combine(folder,"torch-inspector.png"));
        Check("Select actual torch on map",w2.ChosenRoomItem?.Kind==RoomItemKind.Torch);
        Check("Inspector offers map connection",Avalonia.LogicalTree.LogicalExtensions.GetLogicalDescendants(w2.EditPanel).OfType<Button>().Any(x=>x.Name=="RoomObjectConnect"));
        var connectButton=w2.GetVisualDescendants().OfType<Button>().Single(x=>x.Name=="ConnectRoomObjects" && x.IsEffectivelyVisible);
        connectButton.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
        for(int i=0;i<150 && !w2.GetVisualDescendants().Any(x=>x.Name=="WireBoard");i++)Pump(Task.Delay(20));
        PressPuzzle("WireD1");
        Check("Room card preselects source",w2.GetVisualDescendants().Any(x=>x.Name=="WireExisting"));
        PressPuzzle("WireExisting");
        void TryRecipe()
        {
            var picker=w2.GetVisualDescendants().OfType<ComboBox>().Single(x=>x.Name=="PuzzleRecipe");
            picker.SelectedIndex=picker.Items.Cast<string>().ToList().IndexOf("Hold switch / shutters");
            for(int i=0;i<10;i++)Pump(Task.Delay(15));
        }
        TryRecipe();
        PressPuzzle("PuzzleCancel");
        Check("Puzzle cancel preserves both tags",MapProperties.Same(propsBefore,w2.PropsModel.Snapshot()));
        TryRecipe();
        PressPuzzle("PuzzleApply");
        var changedHeader=oldHeader.ToArray();
        changedHeader[offset]=22;
        Check("Puzzle apply changes only chosen slot",changedHeader.SequenceEqual(w2.PropsModel.Header(puzzleId)));
        Pump(w2.UndoStep(true));
        Check("Puzzle undo restores room and leaves events alone",OriginalHeaders(w2) && w2.BookModel.ToJson()==originalBook);
        Pump(w2.UndoStep(false));
        Check("Puzzle redo restores recipe",changedHeader.SequenceEqual(w2.PropsModel.Header(puzzleId)));
        Check("Save edited room before connecting",w2.Save());
        var changedWindow=new MainWindow(new GameDataChoice("A Link to the Past", "", w2.DataPath));
        changedWindow.Show();
        Pump(changedWindow.Ready);
        Check("Reopen changed rule before linking",changedHeader.SequenceEqual(changedWindow.PropsModel.Header(puzzleId)));
        changedWindow.Close();
        ConnectPins();
        PressPuzzle("WireBack");
        Check("Cancel map connection",changedHeader.SequenceEqual(w2.PropsModel.Header(puzzleId)));
        ConnectPins();
        PressPuzzle("WireApply");
        Check("Connect torch to shutter and return to graph",OriginalHeaders(w2) && w2.GetVisualDescendants().Any(x=>x.Name=="PuzzleSignal"));
        Pump(w2.UndoStep(true));
        Check("Undo map connection in one step",changedHeader.SequenceEqual(w2.PropsModel.Header(puzzleId)));
        Pump(w2.UndoStep(false));
        Check("Redo map link",OriginalHeaders(w2));
        Check("Save puzzle in disposable project",w2.Save());
        var reopenedPuzzle=new MainWindow(new GameDataChoice("A Link to the Past", "", w2.DataPath));
        reopenedPuzzle.Show();
        Pump(reopenedPuzzle.Ready);
        Check("Reopened puzzle retains chosen slot",oldHeader.SequenceEqual(reopenedPuzzle.PropsModel.Header(puzzleId)));
        reopenedPuzzle._puzzleRoom=puzzleId;
        reopenedPuzzle.ShowStory(0,true);
        Pump(Task.Delay(250));
        Check("Reopened link projects to graph",reopenedPuzzle.GetVisualDescendants().Any(x=>x.Name=="PuzzleSignal"));
        reopenedPuzzle.Close();
        Pump(w2.UndoStep(true));
        Pump(w2.UndoStep(true));
        Check("Restore all room headers after save",OriginalHeaders(w2) && w2.Save());
        var savedProps=new MapProperties(new GameDataFile(w2.DataPath));
        Check("All original headers restored on disk",headersBefore.Select((h,r)=>h.SequenceEqual(savedProps.Header(r))).All(x=>x));
        var demoFile=new GameDataFile(w2.DataPath);
        var demoProps=new MapProperties(demoFile);
        var unlinked=oldHeader.ToArray();
        unlinked[offset]=0;
        demoProps.SetHeader(puzzleId,unlinked);
        demoProps.WriteTo(demoFile);
        string practicePath=Path.Combine(folder,"practice.dat");
        demoFile.Save(practicePath);
        Check("Practice room starts unlinked",new MapProperties(new GameDataFile(practicePath)).Header(puzzleId).SequenceEqual(unlinked));
        // Run the native room loader, torch handlers and dungeon frames in the game's preview room.
        var groupFile=new GameDataFile(practicePath);
        var groupRooms=new RoomObjects(groupFile);
        var groupShape=groupRooms.Get(puzzleId);
        var leftDoor=groupShape.Doors.SelectMany(l=>l).First(d=>d.DoorType==RoomDoorType.Shutters || d.DoorType==RoomDoorType.Shutter);
        Log("Room doors "+string.Join(", ",groupShape.Doors.SelectMany(l=>l).Select(d=>$"{d.Side}/{d.Position}/{d.DoorType}")));
        var wall=groupShape.Doors.First(l=>l.Any(d=>d.Position==2 && d.DoorType==RoomDoorType.Normal));
        int index2=wall.FindIndex(d=>d.Position==2 && d.DoorType==RoomDoorType.Normal);
        var rightDoor=new RoomDoor(wall[index2].Side,2,RoomDoorType.Shutters);
        wall[index2]=rightDoor;
        if(!groupRooms.Set(puzzleId,groupShape))throw new InvalidOperationException("test room capacity");
        groupRooms.WriteTo(groupFile);
        groupFile.Save(Path.Combine(folder,"groups.dat"));
        DoorGroup Make(string title, RoomDoor door, int firstLight, int need)=>new()
        {
            Name=title,Room=puzzleId,Side=(int)door.Side,Position=door.Position,Required=need,
            Inputs=new[]{firstLight,firstLight+2}.Select(i=>(groupShape.Torches[i]&0x1fff)>>1).ToArray()
        };
        var groupsBook=EventBook.FromJson(originalBook);
        groupsBook.DoorGroups=[Make("North pair",leftDoor,0,2),Make("West alternatives",rightDoor,1,1)];
        File.WriteAllText(Path.Combine(folder,"groups.json"),groupsBook.ToJson());
        var pair=EventBook.FromJson(groupsBook.ToJson()).DoorGroups;
        Check("Two independent door groups round trip",pair.Count==2 && pair[0].Required==2 && pair[1].Required==1);
        Pump(GameEngine.Room(puzzleId,unlinked,groupShape));
        var project = MapEventRunner.Instance;
        void TickPuzzle(int ticks = 1)
        {
            for (int i=0;i<ticks;i++) { project.SyncPuzzleRoom(); PuzzleRunner.AfterFrame(); }
        }
        void BindGroups(List<DoorGroup> links)
        {
            project.Use(new EventBook { DoorGroups = links });
            TickPuzzle();
        }
        int LiveSlot(DoorGroup g) => Game.World.Rooms.Doors.FirstOrDefault(d => MapEventRunner.MatchesDoor(g,d))?.Index ?? -1;
        bool DoorIsOpen(int slot) => Game.World.Rooms.Doors.Single(d=>d.Index==slot).IsOpen;
        Puzzle PuzzleFor(DoorGroup g) => Game.World.Puzzles.Here.SingleOrDefault(p=>p.Name==g.Name)
            ?? throw new Exception($"Group {g.Name} missing in {dungeon_room_index:X}, module {main_module_index}/{submodule_index}, active {string.Join(",", Game.World.Puzzles.Select(p=>p.Id+"/"+p.IsHere))} last {Game.World.Spots.Trace.LastOrDefault()}");
        bool PuzzleForReady() => Game.World.Puzzles.Here.Any() && submodule_index==0;
        void ClearGroups() => project.Use(new EventBook());
        var gameTest=GameEngine.Run(()=>
        {
            foreach(var g in pair)g.Room=dungeon_room_index;
            BindGroups(pair);
            try
            {
                var result=new List<(string,bool)>();
                int a=LiveSlot(pair[0]),b=LiveSlot(pair[1]);
                if(a<0||b<0||a==b)throw new Exception($"Missing separate door slots {a} {b}, room {dungeon_room_index:X} / "+string.Join(",",Enumerable.Range(0,8).Select(i=>$"{Get_dung_door_tilemap_address(i):X}/{Get_door_type_and_slot(i):X}")));
                void Frames(){for(int i=0;i<32;i++){ZeldaRtl.RunFrame(0);TickPuzzle();}}
                link_x_coord=(ushort)((link_x_coord&0xfe00)+128);
                link_y_coord=(ushort)((link_y_coord&0xfe00)+128);
                is_standing_in_doorway=0;
                string Tiles(int j,bool attrs)
                {
                    int p=(Get_dung_door_tilemap_address(j)&0x1fff)>>1;
                    // Native closing writes the four solid cells in the doorway. The
                    // approach corridor retains its traversal attributes.
                    if(attrs)return string.Join(",",new[]{65,66,129,130}.Select(i=>Get_dung_bg2_attr_table(p+i)));
                    return string.Join(",",Enumerable.Range(0,24).Select(i=>Get_dung_bg2(p+i%4+64*(i/4))));
                }
                void Light(int i){byte_7E0333=(byte)(0xc0+i);Misc.Dungeon_LightTorch();Frames();}
                void State(string name,bool x,bool y)=>result.Add(($"{name} / {DoorIsOpen(a)} {DoorIsOpen(b)} module {main_module_index}/{submodule_index}",DoorIsOpen(a)==x && DoorIsOpen(b)==y));
                Frames();
                State("Both shut",false,false);
                string tileA=Tiles(a,false),attrA=Tiles(a,true),tileB=Tiles(b,false),attrB=Tiles(b,true);
                Light(0);State("Half north",false,false);
                Light(2);State("Only north",true,false);
                result.Add(("North graphics and collision change alone",tileA!=Tiles(a,false)&&attrA!=Tiles(a,true)&&tileB==Tiles(b,false)&&attrB==Tiles(b,true)));
                PuzzleMonitor.Publish(folder);
                var reading=System.Text.Json.JsonSerializer.Deserialize<PuzzleMonitor>(File.ReadAllText(Path.Combine(folder,PuzzleMonitor.FileName)));
                var first=reading.Groups.Single(x=>x.Id==pair[0].PuzzleId);
                result.Add(("Live monitor reports only the solved shutter", first.Solved && first.Active==2 && first.Door=="Open" &&
                    !reading.Groups.Single(x=>x.Id==pair[1].PuzzleId).Solved && MainWindow.DescribePuzzle(first,reading.Last).Contains("Solved")));
                Light(1);State("Both active",true,true);
                result.Add(("West graphics and collision change",tileB!=Tiles(b,false)&&attrB!=Tiles(b,true)));
                byte_7E0333=0xc0;Dungeon.Dungeon_ExtinguishTorch();Frames();
                State("Only west",false,true);
                result.Add(("First door graphics restored",tileA==Tiles(a,false)));
                result.Add(($"First doorway locks again / {Tiles(a,true)} / {attrA}",attrA==Tiles(a,true) && Get_dung_bg2_attr_table((Get_dung_door_tilemap_address(a)>>1)+65)>=0xf0));
                const int plate=12+12*64;
                link_x_coord=(ushort)((link_x_coord&0xfe00)+12*8+1);
                link_y_coord=(ushort)((link_y_coord&0xfe00)+12*8-14);
                link_is_on_lower_level=0;
                foreach(int k in new[]{0,1,64,65})Set_dung_bg2_attr_table(plate+k,0x23);
                var tile=Game.World.Rooms.Plates.Single(t=>t.HomeX==12&&t.HomeY==12&&t.Layer==0);
                void Stand(int layer)
                {
                    link_x_coord=(ushort)(tile.X+1);link_y_coord=(ushort)(tile.Y-14);
                    link_z_coord=link_auxiliary_state=0;
                    link_is_on_lower_level=(byte)layer;
                }
                Stand(0);
                pair[0].Inputs=[8192+plate,pair[0].Inputs[1]];
                BindGroups(pair);
                for(int j=0; j<32 && !PuzzleForReady(); j++){ ZeldaRtl.RunFrame(0); TickPuzzle(); }
                TickPuzzle(7);
                Stand(0);TickPuzzle(7);
                string InputsNow()=>string.Join(" / ",PuzzleFor(pair[0]).Inputs.Select(i=>i.ToString()));
                result.Add(($"Held floor switch and lit torch / {InputsNow()} / {tile.Under}",PuzzleFor(pair[0]).IsSolved));
                foreach(int k in new[]{0,1,64,65})Set_dung_bg2_attr_table(4096+plate+k,0x23);
                link_is_on_lower_level=1;
                TickPuzzle();
                result.Add(("Switch ignores other floor",!PuzzleFor(pair[0]).IsSolved));
                var lower=Game.World.Rooms.Plates.Single(t=>t.HomeX==12&&t.HomeY==12&&t.Layer==1);
                result.Add(("Separate floor identities, original ID still resolves",tile.Id!=lower.Id &&
                    lower.Id==tile.Id+",1" && Game.World.Rooms.FindThing(tile.Id)?.Layer==0 && Game.World.Rooms.FindThing(lower.Id)?.Layer==1));
                pair[0].WeightedPlates=true;
                pair[0].Inputs[0] += 4096;
                BindGroups(pair);
                for(int j=0; j<32 && !PuzzleForReady(); j++){ ZeldaRtl.RunFrame(0); TickPuzzle(); }
                TickPuzzle(7);
                Stand(1);TickPuzzle(7);
                result.Add(($"Same coordinate on lower floor works independently / {InputsNow()} / {lower.Under}",PuzzleFor(pair[0]).IsSolved));
                link_is_on_lower_level=0;
                link_x_coord+=32;
                TickPuzzle();
                result.Add(("Release floor switch",!PuzzleFor(pair[0]).IsSolved));
                ClearGroups();
                result.Add(("Book unload clears both orders and registrations",
                    !Game.World.Puzzles.Any(p=>pair.Any(g=>g.Name==p.Name)) &&
                    Game.World.Rooms.Doors.Where(d=>d.IsShutter).All(d=>d.Order==null)));
                return result;
            }
            finally{ClearGroups();}
        });
        Pump(gameTest);
        foreach(var (label,pass) in gameTest.Result)Check(label,pass);
        Pump(GameEngine.Room(0x55,null,null));
        Pump(GameEngine.Room(puzzleId,unlinked,groupShape));
        var reloadGame=GameEngine.Run(()=>{
            var preview=Game.World.Rooms[(RoomId)dungeon_room_index];
            preview.StandsFor=(RoomId)puzzleId;
            foreach (var g in pair) g.Room=puzzleId;
            BindGroups(pair);
            try{
                for(int i=0;i<20;i++){ZeldaRtl.RunFrame(0);TickPuzzle();}
                return pair.All(g=>LiveSlot(g)>=0 && !DoorIsOpen(LiveSlot(g)) &&
                    PuzzleFor(g).Room==(RoomId)dungeon_room_index);
            }finally{ClearGroups();preview.StandsFor=null;}
        });
        Pump(reloadGame);
        Check("Open Dungeons alias binds to the played part with both shutters reset",reloadGame.Result);
        const int blockCell=24+64*22;
        var challenge=groupShape.Clone();
        challenge.Blocks.Add(blockCell*2);
        var lockWall=challenge.Doors.First(l=>l.Contains(leftDoor));
        lockWall[lockWall.IndexOf(leftDoor)]=new RoomDoor(leftDoor.Side,leftDoor.Position,RoomDoorType.SmallKey);
        Pump(GameEngine.Room(puzzleId,unlinked,challenge));
        var lockTest=GameEngine.Run(()=>
        {
            var checks=new List<(string,bool)>();
            var g=pair[0];
            g.Room=dungeon_room_index;g.KeyType=0x1c;g.Required=1;g.Inputs=[16384+blockCell];
            g.CompletionId=Guid.NewGuid();
            var oldProfile=GameFolders.Profile;
            var data=Game.Scripts.SavedValues;
            try
            {
                GameFolders.PlayProfile(Path.Combine(folder,"test-profile"));
                data.Open(1,true);
                BindGroups([g]);
                int slot=LiveSlot(g);
                if(slot<0)throw new Exception("No north key door");
                int p=(Get_dung_door_tilemap_address(slot)>>1)+65;
                void Touch()
                {
                    link_x_coord=(ushort)((link_x_coord&0xfe00)+(p%64)*8);
                    link_y_coord=(ushort)((link_y_coord&0xfe00)+(p/64)*8-7);
                    link_direction_facing=0;link_is_on_lower_level=flag_is_link_immobilized=0;
                    Dungeon.Dungeon_ProcessTorchesAndDoors();
                }
                link_num_keys=2;
                Touch();
                checks.Add(("Unsolved lock preserves keys",!PuzzleFor(g).IsSolved&&link_num_keys==2&&submodule_index!=4));
                int k=Enumerable.Range(0,dung_index_of_torches_start>>1).FirstOrDefault(i=>Get_dung_object_tilemap_pos(i)==blockCell*2,-1);
                if(k<0)throw new Exception("No native block in preview");
                byte move=Triforge.ZeldaGame.Player.FindFreeMovingBlockSlot(k);
                if(move>1)throw new Exception("No moving slot");
                Set_pushedblocks_x_lo(move,192);Set_pushedblocks_y_lo(move,176);
                Set_pushedblocks_subpixel(move,0);Set_pushedblocks_target(move,15);
                Set_pushedblock_facing(move,6);push_block_direction=6;
                foreach(int i in new[]{0,1,64,65})
                    foreach(int floor in new[]{0,4096})Set_dung_bg2_attr_table(blockCell+2+i+floor,0x23);
                var weight = new Puzzle("weight-test",(RoomId)dungeon_room_index){Stays=false,Sound=null};
                weight.Inputs.Add(PuzzleInput.Plate(26,22,0));
                Game.World.Puzzles.Add(weight);
                ObjectSlots.SetState(k,1);
                for(int t=0;t<28;t++){dung_misc_objs_index=0;Dungeon.Dungeon_PushBlock_Handler();TickPuzzle();}
                checks.Add(("Completed native block push enables selected lock",PuzzleFor(g).IsSolved && Game.World.Puzzles.Find(g.CompletionId.ToString("N"))==PuzzleFor(g)));
                var covered=Game.World.Rooms.Plates.Where(b=>b.HomeX==26&&b.HomeY==22).ToArray();
                checks.Add(($"Pushed block holds only its own floor plate / {string.Join(",",covered.Select(b=>b.Under))}",
                    covered.Length==2 && covered.Any(b=>b.Layer==0&&b.Under==SpotCause.Block) &&
                    covered.Any(b=>b.Layer==1&&!b.IsDown) && weight.IsSolved));
                Game.World.Puzzles.Remove(weight);
                data.Save(1);
                checks.Add(("Existing completion key spelling",data.Get($"Puzzle:{g.CompletionId:N}",false)));
                data.Open(2,true);BindGroups([g]);
                checks.Add(("Fresh save isolated",!PuzzleFor(g).IsSolved));
                data.Open(1,false);BindGroups([g]);
                checks.Add(("Reloaded solved lock works without block",PuzzleFor(g).IsSolved && PuzzleFor(g).On==0));
                link_num_keys=0;Touch();
                checks.Add(("Puzzle cannot bypass missing key",submodule_index!=4));
                link_num_keys=2;Touch();
                checks.Add(("Solved lock spends one key and starts native animation",link_num_keys==1&&submodule_index==4));
                submodule_index=0;
                g.KeyType=0x1e;
                Set_door_type_and_slot(slot,(ushort)((Get_door_type_and_slot(slot)&0xff01)|0x1e));
                cur_palace_index_x2=2;link_bigkey=0xffff;
                data.Open(2,true);BindGroups([g]);Touch();
                checks.Add(("Big key alone cannot bypass puzzle",submodule_index==0 && !PuzzleFor(g).IsSolved));
                data.Open(1,false);BindGroups([g]);Touch();
                checks.Add(("Solved big lock starts animation without spending small keys",submodule_index==4&&link_num_keys==1));
                return checks;
            }
            finally
            {
                data.Open(1,true);
                GameFolders.PlayProfile(oldProfile);
                ClearGroups();
            }
        });
        Pump(lockTest);
        foreach(var c in lockTest.Result)Check(c.Item1,c.Item2);
        Check("Empty slot fixture",w2.SetPuzzle(w2.Find(MapKind.Room,puzzleId),offset-5,51,0));
        w2.ShowStory(0,true);
        Pump(Task.Delay(200));
        ConnectPins();
        Snap(w2,Path.Combine(folder,"practice-link.png"));
        PressPuzzle("WireApply");
        Check("New link in empty slot",OriginalHeaders(w2));
        Pump(w2.UndoStep(true));
        Pump(w2.UndoStep(true));
        w2.ShowStory(crystal.Id);
        Check("scene calls refused without altering the book", !w2.LinkStory(uncle.Id, crystal.Id, 0) && !w2.LinkStory(crystal.Id, uncle.Id, 0) && originalBook == w2.BookModel.ToJson());
        w2.ShowEditor();
        // the uncle's scene on its map, its page in the event window
        Pump(w2.Open(Find(w2.Maps, MapKind.Room, 0x55))); w2.SetEventMode(true);
        for (int i = 0; i < 200 && !w2.OpenEvents.Any(e => e.Source is ScriptRef); i++) Pump(Task.Delay(10));
        var mark = w2.OpenEvents.FirstOrDefault(e => e.Source is ScriptRef r && r.Id == uncle.Id);
        Check("in the secret passage: the scene's event on the map", mark != null, string.Join(", ", w2.OpenEvents.Select(e => e.Title)));
        string shot = Path.Combine(folder, "scenes_window.png");
        w2.TestEventWindow = win => { win.Show(); for (int i = 0; i < 30; i++) Pump(Task.Delay(10)); Snap(win, shot); win.Close(); };
        if (mark != null) { w2.TestChooseEvent(mark.Source); Pump(w2.EditEvent(mark)); }
        w2.TestEventWindow = null;
        Check("its page in the event window (pictured)", File.Exists(shot));
        // a gift's line: the database at its person's words and gifts
        string page = "";
        w2.TestDatabaseWindow = win => { win.Show(); for (int i = 0; i < 60; i++) Pump(Task.Delay(10)); page = win.TestPage; Snap(win, Path.Combine(folder, "scenes_person.png")); win.Close(); };
        Pump(w2.EditDatabase("Person", 0x73));
        string texts = "";
        w2.TestDatabaseWindow = win => { win.Show(); for (int i = 0; i < 30; i++) Pump(Task.Delay(10)); texts = win.TestPage; win.Close(); };
        Pump(w2.EditDatabase("Texts", 0x0e));
        w2.TestDatabaseWindow = null;
        Check("the gift's line: the database at the uncle's words and gifts; the words' line: the texts", page == "Sprites/115/Says" && texts.StartsWith("Texts"), page + " | " + texts);
        w2.Close();

        // played by the game's engine: the C's writes against the events', scene by scene
        var run = GameEngine.Run(() => PlayScenes(book));
        Pump(run);
        foreach (var (what, good, detail) in run.Result) Check(what, good, detail);
        Check("the game data alone (no project) not converted: no scene event", main.TestScenesMade == 0 && !File.Exists(WorldBook.PathBeside(main.DataPath)), main.TestScenesMade.ToString());
        var practiceDir=Path.Combine(folder,"roms","DOORS");
        Directory.CreateDirectory(practiceDir);
        string gamePath=Path.Combine(practiceDir,"zelda3_assets.dat");
        File.Copy(Path.Combine(folder,"groups.dat"),gamePath,true);
        foreach(string file in new[]{"rom.json","zelda3_world.json","zelda3_events.json"})
            File.Copy(Path.Combine(real,file),Path.Combine(practiceDir,file),true);
        var ui=new MainWindow(new GameDataChoice("Door groups","DOORS",gamePath)){Width=1400,Height=860};
        ui.Show();Pump(ui.Ready);Pump(Task.Delay(250));
        ui._puzzleRoom=puzzleId;
        ui.ShowStory(0,true);Pump(Task.Delay(250));
        T GroupField<T>(string key) where T:Control
        {
            for(int i=0;i<120;i++)
            {
                if(ui.GetVisualDescendants().OfType<T>().FirstOrDefault(x=>x.Name==key) is {} c)return c;
                Pump(Task.Delay(25));
            }
            throw new Exception("Missing control "+key);
        }
        void Tap(string key)
        {
            var b=GroupField<Button>(key);
            if(!b.IsEnabled)throw new Exception("Disabled "+key);
            b.RaiseEvent(new Avalonia.Interactivity.RoutedEventArgs(Button.ClickEvent));
            Pump(Task.Delay(150));
        }
        Tap("NewDoorGroup");Tap("WireT1");Tap("WireT3");Tap("WireD1");
        GroupField<TextBox>("GroupName").Text="North pair";
        GroupField<CheckBox>("RememberSolved").IsChecked=true;
        Tap("SaveGroup");
        Check("First group authored on map",ui.BookModel.DoorGroups?.Single().Required==2);
        Tap("GroupNew");Tap("WireD2");Tap("WireT2");Tap("WireT4");
        GroupField<ComboBox>("GroupCount").SelectedIndex=0;
        GroupField<TextBox>("GroupName").Text="West alternatives";
        Pump(Task.Delay(200));Snap(ui,Path.Combine(folder,"group-map.png"));
        Tap("SaveGroup");
        Check("Two groups without native slots",ui.BookModel.DoorGroups.Count==2 && ui.BookModel.DoorGroups[1].Required==1 &&
            ui.PropsModel.Header(puzzleId).SequenceEqual(unlinked));
        Check("Live inspection and safe test launch visible", GroupField<Button>("TestGroup").IsVisible &&
            GroupField<TextBlock>("PuzzleReading").Text?.Contains("temporary copy")==true);
        Snap(ui,Path.Combine(folder,"group-graph.png"));
        if (Environment.GetCommandLineArgs().Contains("--puzzleplay"))
        {
            MainWindow.TestRootOverride=Path.Combine(folder,"game-"+Guid.NewGuid().ToString("N"));
            try
            {
                Tap("TestGroup");
                var status=GroupField<TextBlock>("PuzzleReading");
                for(int tries=0;tries<450 && status.Text?.Contains("active")!=true;tries++)
                    Pump(Task.Delay(150));
                Check("Real game reports both unlit torches",status.Text?.Contains("0/2 active")==true &&
                    status.Text.Contains("torch") && status.Text.Contains("Closed"),status.Text);
                Snap(ui,Path.Combine(folder,"live-puzzle.png"));
            }
            finally { ui.StopTest(); MainWindow.TestRootOverride=null; }
        }
        Tap("GroupEdit");Tap("WireD2");Tap("SaveGroup");
        Check("Reject duplicate shutter",ui.BookModel.DoorGroups.Count==2 && ui.GetVisualDescendants().OfType<TextBlock>().Any(x=>x.Text?.Contains("already owns")==true));
        Tap("WireBack");Tap("GroupRemove");
        Check("Remove one independent group",ui.BookModel.DoorGroups.Count==1);
        Pump(ui.UndoStep(true));Check("Undo restores both groups",ui.BookModel.DoorGroups.Count==2);
        Check("Save independent groups",ui.Save()&& EventBook.Beside(gamePath).DoorGroups.Count==2);
        Check("Remember setting saved per door",EventBook.Beside(gamePath).DoorGroups.Count(g=>g.CompletionId!=Guid.Empty)==1);
        int blockRoom=Enumerable.Range(0,0x128).Where(groupRooms.Has).First(id=>{
            var shape=groupRooms.Get(id);
            return shape.Blocks.Count>0 && shape.Doors.SelectMany(l=>l).Any(d=>d.Position<12&&d.DoorType==RoomDoorType.SmallKey);
        });
        ui._puzzleRoom=blockRoom;
        ui.ShowStory(0,true);Pump(Task.Delay(250));
        Tap("NewDoorGroup");Tap("WireB1");Tap("WireL1");
        GroupField<TextBox>("GroupName").Text="Push before unlocking";
        GroupField<CheckBox>("RememberSolved").IsChecked=true;
        Pump(Task.Delay(150));Snap(ui,Path.Combine(folder,"block-lock.png"));
        Tap("SaveGroup");
        Check($"Block and key door authored on map {blockRoom:X3}",ui.Save() && EventBook.Beside(gamePath).DoorGroups.Any(g=>g.Room==blockRoom&&g.KeyType!=0&&g.CompletionId!=Guid.Empty&&g.Inputs.Single()>=16384));
        ui.Close();
        Log($"scenes: {ok} OK, {failed} FAILED");
    }

    // the story's bytes compared
    private static byte[] StoryBytes() => new[] { 0xF3C5, 0xF3C6, 0xF3C7, 0xF3C8, 0xF3C9, 0xF3CA, 0xF374, 0xF37A, 0xF282, 0xF29B }.Select(a => g_ram[a]).ToArray();

    private static List<(string, bool, string)> PlayScenes(EventBook book)
    {
        var res = new List<(string, bool, string)>();
        var r = MapEventRunner.Instance;
        // what the C writes at each scene (the port's code at GameHost.Story.GameWritesEvent, as it is)
        var c = new Dictionary<StoryEvent, Action>
        {
            [StoryEvent.UncleLeftHouse] = () => sram_progress_flags |= 0x10,
            [StoryEvent.UncleGaveSword] = () => { which_starting_point = 3; sram_progress_flags |= 1; sram_progress_indicator = 1; },
            [StoryEvent.ZeldaFreed] = () => which_starting_point = 2,
            [StoryEvent.ZeldaAtSanctuary] = () => { which_starting_point = 1; sram_progress_indicator = 2; },
            [StoryEvent.PriestSentLink] = () => savegame_map_icons_indicator = 1,
            [StoryEvent.PriestDying] = () => sram_progress_flags |= 0x2,
            [StoryEvent.MantlePushed] = () => which_starting_point = 4,
            [StoryEvent.OldManFollows] = () => which_starting_point = 5,
            [StoryEvent.OldManHome] = () => which_starting_point = 1,
            [StoryEvent.AgahnimBeaten] = () => { sram_progress_indicator = 3; g_ram[save_ow_event_info_offset + 2] |= 0x20; },
            [StoryEvent.MasterSwordDrawn] = () => savegame_map_icons_indicator = 5,
            [StoryEvent.PyramidOpened] = () => g_ram[save_ow_event_info_offset + 0x1b] |= 32,
            [StoryEvent.PendantGot] = () => { if ((link_which_pendants & 7) == 7) savegame_map_icons_indicator = 4; },
            [StoryEvent.CrystalGot] = () => { if (!DungeonStore.IsMod(cur_palace_index_x2)) link_has_crystals |= (byte)Triforge.ZeldaGame.Dungeon.PrizeBit(); },
            [StoryEvent.MaidenSpoke] = () =>
            {
                int j = (byte)cur_palace_index_x2 - 10;
                if (j == 2 && savegame_map_icons_indicator < 7) savegame_map_icons_indicator = 7;
                if ((link_has_crystals & 0x7f) == 0x7f) savegame_map_icons_indicator = 8;
            },
            [StoryEvent.TroughBoySpoke] = () => savegame_map_icons_indicator = 2,
            [StoryEvent.SahasrahlaSpoke] = () => savegame_map_icons_indicator = 3,
            [StoryEvent.HoboGaveBottle] = () => sram_progress_indicator_3 |= 1,
            [StoryEvent.BottleVendorSold] = () => sram_progress_indicator_3 |= 2,
            [StoryEvent.FluteKidDone] = () => sram_progress_indicator_3 |= 8,
            [StoryEvent.LocksmithRewarded] = () => sram_progress_indicator_3 |= 0x10,
            [StoryEvent.SmithyPartnerHome] = () => sram_progress_indicator_3 |= 32,
            [StoryEvent.SmithyTookSword] = () => sram_progress_indicator_3 |= 128,
            [StoryEvent.SmithyGaveSword] = () => sram_progress_indicator_3 &= unchecked((byte)~0x80),
        };
        // game files to try each scene from: a new one, one far in the story, and others where the conditions fall either way
        var starts = new List<Action>
        {
            () => { },
            () => { sram_progress_indicator = 2; sram_progress_flags = 0x15; savegame_map_icons_indicator = 3; link_which_pendants = 7; cur_palace_index_x2 = 12; link_has_crystals = 0x02; },
            () => { sram_progress_indicator = 3; savegame_map_icons_indicator = 6; link_which_pendants = 3; cur_palace_index_x2 = 0x14; link_has_crystals = 0x7f; sram_progress_indicator_3 = 0xa0; },
            () => { savegame_map_icons_indicator = 8; cur_palace_index_x2 = 12; link_has_crystals = 0x7e; },
        };
        var game = new GameDataRam();
        r.Use(book);
        foreach (var scene in GameScenes.All)
        {
            int same = 0; string first = "";
            for (int s = 0; s < starts.Count; s++)
            {
                game.Clear(); starts[s]();
                var keep = g_ram.ToArray();
                c[scene.Event]();
                var byC = StoryBytes();
                Array.Copy(keep, g_ram, g_ram.Length);
                bool gameWrites = GameStory.Instance.OnEventForTest((int)scene.Event);
                var byEvent = StoryBytes();
                if (!gameWrites && byC.SequenceEqual(byEvent)) same++;
                else if (first.Length == 0) first = $"file {s}: C {Convert.ToHexString(byC)} event {Convert.ToHexString(byEvent)}{(gameWrites ? " (the game still writes)" : "")}";
                Array.Copy(keep, g_ram, g_ram.Length);
            }
            res.Add(($"{scene.Event}: the event writes what the C writes, from {starts.Count} game files", same == starts.Count, first));
        }
        // the people's words: said while the scene's event has them, skipped once taken away
        res.Add(("the uncle's words kept: the game shows them", !r.SkipsWords(0x0e) && TextRegistry.Instance.Opening(0x0e) == -1, ""));
        var up = book.Events.First(e => e.Pages[0].Scene == "UncleGaveSword").Pages[0];
        var keptWords = up.Commands.ToList();
        up.Commands.RemoveAll(c => c.Op == "gamewords");
        res.Add(("the uncle's words taken away from his event: skipped (as if read at once)", r.SkipsWords(0x0e) && TextRegistry.Instance.Opening(0x0e) == 0, ""));
        res.Add(("another scene's words, a message of no scene: shown", !r.SkipsWords(0x1d) && !r.SkipsWords(0x2b), ""));
        up.Commands = keptWords;

        // a scene's event changed: the change written, the game's write gone
        var uncle = book.Events.First(e => e.Pages[0].Scene == "UncleGaveSword");
        var kept = uncle.Pages[0].Commands.ToList();
        uncle.Pages[0].Commands = new List<EventCommand> { new() { Op = "variable", N = new[] { 9001, 9001, 0, 0, 2, 0 } }, new() { Op = "rupees", N = new[] { 50 } } };
        game.Clear();
        int rupees = link_rupees_goal;
        bool writes = GameStory.Instance.OnEventForTest((int)StoryEvent.UncleGaveSword);
        res.Add(("the uncle's event changed (chapter 2, 50 rupees): written so, the game's own write (the sword's mark, the starting point) gone",
            !writes && sram_progress_indicator == 2 && (sram_progress_flags & 1) == 0 && which_starting_point == 0 && link_rupees_goal == rupees + 50, $"step {sram_progress_indicator} flags {sram_progress_flags:X2} start {which_starting_point} rupees {rupees} -> {link_rupees_goal}"));
        uncle.Pages[0].Commands = kept;
        // a scene with no event: the game's again
        var less = EventBook.FromJson(book.ToJson());
        less.Events.RemoveAll(e => e.Pages[0].Scene == "HoboGaveBottle");
        r.Use(less);
        game.Clear();
        res.Add(("a scene's event deleted: the game writes that scene again", GameStory.Instance.OnEventForTest((int)StoryEvent.HoboGaveBottle), ""));
        r.Use(new EventBook());
        res.Add(("no scene events at all: the game writes every scene", GameStory.Instance.SceneHandler == null && GameStory.Instance.OnEventForTest((int)StoryEvent.UncleGaveSword), ""));
        r.Reset();
        game.Clear();
        return res;
    }

    // a clean game file's story bytes
    private sealed class GameDataRam
    {
        private readonly byte[] _start = g_ram.ToArray();
        public void Clear()
        {
            Array.Copy(_start, g_ram, g_ram.Length);
            foreach (int a in new[] { 0xF3C5, 0xF3C6, 0xF3C7, 0xF3C8, 0xF3C9, 0xF3CA, 0xF374, 0xF37A, 0xF282, 0xF29B }) g_ram[a] = 0;
            cur_palace_index_x2 = 0xff;
        }
    }
}
