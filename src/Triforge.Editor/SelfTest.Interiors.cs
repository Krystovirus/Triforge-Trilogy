using Avalonia;
using Avalonia.Controls;
using Avalonia.VisualTree;
using Avalonia.Interactivity;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void InteriorTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(140));
        bool residents=Environment.GetCommandLineArgs().Contains("--residents");
        w.DecorModel.Depth.Clear();
        bool homecraft=Environment.GetCommandLineArgs().Contains("--homecraft");
        Task action=null; MainWindow.ShapeWindow d=null;
        void Open(string style="Structures"){action=w.ShapePaint(style);Wait();d=w.Shapes;d.ClearSite.IsChecked=d.MakeHomes.IsChecked=true;if(d.Village)d.VillageShop.IsChecked=true;Pump(d.Pending);}
        void Draw(int type,int floors,int x,int y,int a,int b)
        {
            d.HouseTool.SelectedIndex=type;d.Storeys.SelectedIndex=floors-1;
            d.Shape.SelectedIndex=1;d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(a,b));
            d.CanvasMap.TestRelease(new(a,b));Pump(d.Pending);
        }
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);
            d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();
        }
        void VerifyVillage(MainWindow editor,IReadOnlyList<MainWindow.InteriorLot> lots)
        {
            log("VILLAGE "+editor.StateText);
            var shapes=new HashSet<string>();var doors=new HashSet<int>();
            var list=editor.BookModel.Events;
            EventCommand Link(string map,int x,int y)
            {
                var e=list.Single(e=>e.Map==map && e.X==x && e.Y==y);
                if(e.Pages[0].Trigger!=EventTrigger.Touch || e.Pages[0].Priority!=EventPriority.Below)
                    throw new InvalidOperationException("Inaccessible doorway");
                return e.Pages[0].Commands.Single();
            }
            foreach(var lot in lots)
            {
                string field=EventBook.FieldKey(1);
                int id=Link(field,lot.Door,lot.Front).Arg(1);
                int x=lot.Kind is 2 or 3?16:8,y=lot.Kind==2?28:12;
                Check(doors.Add(id) && Link(field,lot.Door+1,lot.Front).Arg(1)==id,$"Distinct front door {id:X}");
                for(int i=0;i<2;i++)
                {
                    var home=Link(EventBook.MapKey(true,id),x-1+i,y);
                    Check(home.Arg(0)==3 && home.Arg(1)==1 && home.Arg(2)==lot.Door+i && home.Arg(3)==lot.Front+1,$"Return to the matching step {id:X}/{i}");
                }
                for(int n=0;n<lot.Floors;n++)
                {
                    var s=editor.RoomModel.Get(id);
                    Check(shapes.Add(Convert.ToHexString(s.Encode(out _))),$"Distinct furnished layout {id:X}");
                    if(n+1==lot.Floors)break;
                    int next=editor.TestWayOf(id,1);
                    Check(next>0 && editor.TestWayOf(next,n+2==lot.Floors?1:2)==id,$"Reciprocal room destinations {id:X} and {next:X}");
                    for(int i=0;i<2;i++)
                    {
                        var up=Link(EventBook.MapKey(true,id),x-i,6);
                        var down=Link(EventBook.MapKey(true,next),x-i,y-2);
                        Check(up.Arg(1)==next && down.Arg(1)==id && up.Arg(3)==y-4 && down.Arg(3)==8,$"Both stair landings {id:X}/{i}");
                    }
                    id=next;
                }
            }
        }
        void CheckPeople(MainWindow editor,IReadOnlyList<MainWindow.InteriorLot> houses)
        {
            var all=editor.BookModel.Events;
            log("PEOPLE "+editor.StateText);
            var folks=all.Where(e=>e.Name=="Resident").ToArray();
            Check(folks.Count(e=>e.Map.StartsWith("room:"))==houses.Count,"One host per home");
            Check(folks.All(e=>all.Count(a=>a.Map==e.Map && a.X==e.X && a.Y==e.Y)==1),"No event overlaps a resident");
        }
        if(homecraft && residents)
        {
            for(int style=1;style<MainWindow.HomeStyles.Length;style++)
            {
                Open();d.HomePlan.SelectedIndex=style;d.People.IsChecked=true;
                Draw(1,2,9,5,16,9);
                var outlets=d.HomeLots.ToArray();Commit();
                Check(w.MadeRoomCount==2,"Themed shop has an upstairs "+style);
                CheckPeople(w,outlets);VerifyVillage(w,outlets);
                Pump(w.UndoStep(true));Wait();
                Check(w.MadeRoomCount==0 && !w.BookModel.Events.Any(e=>e.Name=="Resident"),"Undo shop and occupants "+style);
            }
        }
        Open("Generate village");d.VillageHeight.SelectedIndex=2;d.VillageCount.Value=5;
        if(homecraft){d.HomePlan.SelectedIndex=3;d.HomeFloor.SelectedIndex=2;}
        if(residents)d.People.IsChecked=true;
        d.CanvasMap.TestPress(new(0,0),false);d.CanvasMap.TestDrag(new(29,29));d.CanvasMap.TestRelease(new(29,29));
        Pump(d.Pending);Wait();
        var district=d.HomeLots.ToArray();
        Check(district.Length>=2 && district.Length==d.VillageDoors.Count,"The road planner furnishes every connected building");
        Snap(d,Path.Combine(folder,"district.png"));Commit();
        VerifyVillage(w,district);
        if(homecraft)Check(w.RoomModel.Extras.All(id=>(w.RoomModel.Get(id).FloorByte&15)==2),"Village applies the selected house floor");
        if(residents)CheckPeople(w,district);
        Pump(w.UndoStep(true));Wait();Check(w.MadeRoomCount==0,"Undo a street, houses and rooms together");
        Open();Draw(4,3,0,0,29,29);
        var lots=d.HomeLots.ToArray();
        Check(lots.Length>=4,"One rectangle draws a village of "+lots.Length+" buildings");
        Snap(d,Path.Combine(folder,"village.png"));Commit();
        Check(w.MadeRoomCount==lots.Sum(l=>l.Floors),"One interior per building level");
        VerifyVillage(w,lots);
        Check(!w.BookModel.Events.Any(e=>e.Name=="Resident"),"No villagers unless requested");
        if(residents)
        {
            Open();Draw(11,1,0,0,29,29);Commit();CheckPeople(w,lots);
            if(Environment.GetCommandLineArgs().Contains("--npcstudio"))
            {
                var people=w.BookModel.Events.Where(e=>MainWindow.NpcRole(e)!=null).ToList();
                Check(people.Count==lots.Length,"NPC roster matches generated homes");
                var shop=people.First(e=>MainWindow.NpcRole(e)=="Shopkeeper");
                var villager=people.First(e=>MainWindow.NpcRole(e)=="Villager");
                T Field<T>(string name) where T:Control => w.GetVisualDescendants().OfType<T>().Single(c=>c.Name==name && c.IsEffectivelyVisible);
                void Click(string name){Field<Button>(name).RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait();Wait();}
                string Doors()=>string.Join("|",w.BookModel.Events.SelectMany(e=>e.Pages.SelectMany(p=>p.Commands.Where(c=>c.Op=="transfer")
                    .Select(c=>$"{e.Id} {e.Map} {e.X} {e.Y} {string.Join(",",c.N)}"))));
                Check(w.StoryEdges().Any(edge=>edge.To==shop.Id && edge.Label.StartsWith("Place /")),"Shop linked to its entrance");
                string npcBefore=w.BookModel.ToJson(),doors=Doors();
                w.ShowStory(shop.Id);Wait();Snap(w,Path.Combine(folder,"door-links.png"));
                Field<ComboBox>("StoryLayout").SelectedIndex=1;Wait();
                Click("NpcToggle");
                Check(Field<Button>($"NpcCard{shop.Id}").IsEffectivelyVisible,"NPC roster stays visible when changing from map-only view");
                Snap(w,Path.Combine(folder,"roster.png"));
                Click($"NpcCard{shop.Id}");Click("StoryQuick");
                Field<TextBox>("DraftName").Text="Mira";
                Field<TextBox>("DraftText0").Text="Need supplies?";
                Field<NumericUpDown>("ShopPrice0").Value=12;
                Field<CheckBox>("ShopSecond").IsChecked=false;
                Field<CheckBox>("ShopSecond").IsChecked=true;
                Wait();Snap(w,Path.Combine(folder,"shop.png"));
                Click("DraftApply");
                var sale=w.BookModel.Events.Single(e=>e.Id==shop.Id).Pages[0].Commands.Single();
                Check(sale.T=="Need supplies?" && sale.N.SequenceEqual(new[]{(int)ReceiptId.ThreeBombs,12,(int)ReceiptId.TenArrows,20}),"Merchant greeting and prices, second item retained");
                Pump(w.UndoStep(true));Wait();Check(w.BookModel.ToJson()==npcBefore,"Undo restores generated merchant");
                Pump(w.UndoStep(false));Wait();w.ShowStory(villager.Id);Wait();
                Click($"NpcCard{villager.Id}");Click("StoryQuick");
                Field<TextBox>("DraftName").Text="Rowan";
                Field<TextBox>("DraftText0").Text="Mira sells supplies near the square.";
                Wait();Click("DraftApply");w.ShowEditor();Wait();
                Check(w.BookModel.Events.Any(e=>e.Name=="Rowan" && e.Pages[0].Commands[0].T.StartsWith("Mira")),"Edit generated villager");
                w.ShowStory(shop.Id);Wait();
                string custom=w.BookModel.ToJson();
                Click("VoiceBatch");
                Check(w.BookModel.ToJson()==custom,"Voice preview does not change the book");
                Wait();Snap(w,Path.Combine(folder,"voice-batch.png"));
                Click("VoiceBatchCancel");
                Check(w.BookModel.ToJson()==custom,"Cancel village voices");
                Click("VoiceBatch");Click("VoiceBatchApply");
                var cast=w.BookModel.Events.Where(e=>MainWindow.NpcRole(e)!=null).ToArray();
                Check(cast.Length==6 && cast.Select(e=>e.Name).Distinct().Count()==6 &&
                    cast.Count(e=>e.Pages[0].Commands.Any(c=>c.Op=="comment"))==4,"Four distinct voices for untouched residents");
                Check(cast.Single(e=>e.Id==shop.Id).Pages[0].Commands.Single().T=="Need supplies?" &&
                    cast.Single(e=>e.Id==villager.Id).Pages[0].Commands.Single().T.StartsWith("Mira"),"Protect custom merchant and villager");
                string generated=w.BookModel.ToJson();
                Pump(w.UndoStep(true));Wait();Check(w.BookModel.ToJson()==custom,"Undo entire voice batch");
                Pump(w.UndoStep(false));Wait();Check(w.BookModel.ToJson()==generated,"Redo keeps the same lines");
                w.ShowStory(shop.Id);Wait();Click("StoryQuick");
                void ExpandVoice(){Field<Expander>("VoicePanel").IsExpanded=true;Wait();}
                ExpandVoice();
                Field<ComboBox>("VoiceChoice").SelectedIndex=2;
                Wait();
                var firstLine=Field<TextBlock>("VoicePreview").Text;
                Click("VoiceRoll");
                Check(firstLine!=Field<TextBlock>("VoicePreview").Text && Field<TextBox>("DraftText0").Text=="Need supplies?","Reroll preserves existing greeting");
                Click("VoiceUse");
                var greeting=Field<TextBox>("DraftText0").Text;
                Check(w.BookModel.ToJson()==generated && greeting!="Need supplies?","Voice stays in inspector draft");
                Snap(w,Path.Combine(folder,"personality.png"));
                Click("DraftApply");
                var updated=w.BookModel.Events.Single(e=>e.Id==shop.Id).Pages[0].Commands;
                Check(updated[0].T==greeting && updated[0].N.SequenceEqual(sale.N) && updated.Any(c=>c.Op=="comment" && c.T.EndsWith("Playful")),"Voice keeps both products and prices");
                var saved=w.BookModel.ToJson();
                Click($"NpcCard{villager.Id}");Click("StoryQuick");ExpandVoice();Click("VoiceShuffle");Click("VoiceUse");Click("DraftCancel");
                Check(w.BookModel.ToJson()==saved,"Discard a villager personality and line");
                Snap(w,Path.Combine(folder,"cast.png"));
                w.ShowEditor();Wait();
                Check(Doors()==doors,"Preserve every generated door and transfer");
                Open();Draw(11,1,0,0,29,29);
                Check(d.HomeLots.Count==0 && !d.ApplyButton.IsEnabled,"Renamed residents prevent duplicate population");
                d.Close();Pump(action);Wait();
                Check(w.Save() && EventBook.Beside(w.DataPath).ToJson()==w.BookModel.ToJson(),"NPC edits persist with village");
                var reopened=new MainWindow(new GameDataChoice("Village","",w.DataPath)){Width=1400,Height=860};
                reopened.Show();Pump(reopened.Ready);Wait();
                Check(reopened.BookModel.ToJson()==w.BookModel.ToJson(),"Reopen edited NPCs and transfers in editor");
                Pump(reopened.GoToMap(MapKind.Field, 1)); Wait();
                reopened.TestKey(Avalonia.Input.Key.S); Wait(); reopened.FitMap(); Wait();
                var door = new PixelPoint(lots[0].Door, lots[0].Front);
                var linkedRoom = reopened.BookModel.Events.First(e => e.Map == EventBook.FieldKey(1) && e.X == door.X && e.Y == door.Y)
                    .Pages[0].Commands.First(c => c.Op == "transfer").Arg(1);
                var onRoof = new PixelPoint(door.X, door.Y - 2);
                reopened.MapGrid.TestPress(onRoof, false); reopened.MapGrid.TestRelease(onRoof); Wait();
                Snap(reopened, Path.Combine(folder, "inspect-building.png"));
                Button InspectAction(string label) => reopened.GetVisualDescendants().OfType<Button>()
                    .FirstOrDefault(b => b.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetName(b) == label);
                var visit = InspectAction("Open interior");
                Check(visit != null && InspectAction("Change finish") != null, "Inspect the building away from its door");
                InspectAction("Change finish").RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Wait();
                Check(reopened.Shapes is { BuildWorkspace: true } build && build.HouseTool.SelectedIndex == 7 && !reopened.Unsaved,
                    "Inspector opens a finish preview without changing the house");
                reopened.TestKey(Avalonia.Input.Key.Escape); Wait();
                reopened.TestKey(Avalonia.Input.Key.S); Wait();
                reopened.MapGrid.TestPress(onRoof, false); reopened.MapGrid.TestRelease(onRoof); Wait();
                visit = InspectAction("Open interior");
                visit.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
                for (int n = 0; n < 150 && (reopened.RoomBusy || reopened.OpenNode?.Kind != MapKind.Room); n++) Pump(Task.Delay(20));
                Wait();
                Check(reopened.OpenNode?.Kind == MapKind.Room && reopened.OpenNode.Id == linkedRoom && !reopened.Unsaved, "Building opens the correct linked room without an edit");
                Pump(reopened.LocateStory(shop.Id));Wait();
                Check(reopened.OpenNode.Kind==MapKind.Room && reopened.ChosenEventTitle=="Mira","Locate selects the edited shopkeeper in the linked room");
                Snap(reopened,Path.Combine(folder,"merchant-room.png"));
                var toShop = reopened.GetVisualDescendants().OfType<Button>().FirstOrDefault(b =>
                    b.IsEffectivelyVisible && Avalonia.Automation.AutomationProperties.GetName(b)?.Contains("NPC Studio") == true);
                Check(toShop != null, "Shopkeeper offers NPC Studio in the map inspector");
                toShop.RaiseEvent(new RoutedEventArgs(Button.ClickEvent)); Wait();
                Check(reopened.GetVisualDescendants().Any(c => c.Name == $"NpcCard{shop.Id}" && c.IsEffectivelyVisible),
                    "Map inspector opens the matching NPC roster");
                reopened.Close();
                return;
            }
            var populated=w.BookModel.ToJson();
            Open();Draw(11,1,0,0,29,29);
            Check(d.HomeLots.Count==0 && !d.ApplyButton.IsEnabled,"A second pass leaves residents and their scripts intact");
            d.Close();Pump(action);Wait();
            Check(populated==w.BookModel.ToJson(),"No duplicate residents or display items");
            Pump(w.UndoStep(true));Wait();Check(!w.BookModel.Events.Any(e=>e.Name=="Resident"),"Undo people only");
        }
        Pump(w.UndoStep(true));Wait();Check(w.MadeRoomCount==0,"Undo whole village");
        Open();d.MakeHomes.IsChecked=false;Draw(0,1,1,5,6,9);Commit();
        Check(w.MadeRoomCount==0,"Exterior-only option");
        Open();Draw(9,1,1,5,6,9);Commit();
        Check(w.MadeRoomCount==1,"Retrofit a house");
        Open();Draw(5,3,3,6,3,6);Commit();
        Check(w.MadeRoomCount==3,"Raise a linked house");
        Open();Draw(5,1,3,6,3,6);Commit();
        Check(w.TestWayOf(0x200,1)<0 && !w.BookModel.Events.Any(e=>e.Map==EventBook.MapKey(true,0x200) && e.Name.StartsWith("Up · ")),"Lowering retires the top route");
        Open();Draw(5,3,3,6,3,6);Commit();
        Check(w.MadeRoomCount==3 && w.TestWayOf(0x200,1)==0x300 && w.TestWayOf(0x300,1)==0x400,"Reuse original floors when raising again");
        Open();Draw(6,1,3,6,3,6);Commit();
        Check(w.MadeRoomCount==3 && !w.BookModel.Events.Any(e=>e.Name.StartsWith("Enter · ")),"Demolition detaches the door and preserves authored rooms");
        for(int i=0;i<6;i++){Pump(w.UndoStep(true));Wait();}
        Check(w.MadeRoomCount==0,"Restore blank test field");
        Open();d.People.IsChecked=residents;Draw(0,3,1,5,6,9);Draw(1,2,9,5,16,9);Draw(3,3,19,5,28,10);
        Draw(2,2,1,17,14,24);Draw(8,1,17,17,27,24);
        Check(d.HomeLots.Count==5,"Plan all five interiors");
        var mixed=d.HomeLots.ToArray();
        Wait();Snap(d,Path.Combine(folder,"town.png"));Commit();
        VerifyVillage(w,mixed);
        if(residents)CheckPeople(w,mixed);
        log("STATE "+w.StateText);
        Check(w.MadeRoomCount==11 && w.PlaceCount==1,"Eleven furnished floors share one town folder");
        var transfers=w.BookModel.Events.Where(e=>e.Name.StartsWith("Enter · ") || e.Name.StartsWith("Leave · ")).ToList();
        Check(transfers.Count==20,"Every threshold links in both directions across its width");
        foreach(var e in transfers)log($"LINK {e.Map} {e.X},{e.Y} {e.Name} => {string.Join(',',e.Pages[0].Commands[0].N)}");
        Check(w.Save(),"Save all rooms and links");
        var book=w.BookModel.ToJson();var decor=w.DecorModel.ToJson();
        byte[] roomPreview=null;
        foreach(int id in w.RoomModel.Extras.OrderBy(n=>n))
        {
            var s=w.RoomModel.Get(id);
            var t=GameEngine.Room(id,w.PropsModel.Header(id),s);Pump(t);
            var mp=t.Result;Check(mp.ByTheGame,"Rendered "+id.ToString("X"));
            if(id==0x203)roomPreview=mp.Picture.Bgra.ToArray();
            SavePng(Triforge.Editor.Controls.Bitmaps.From(mp.Picture),Path.Combine(folder,$"room-{id:X}.png"));
            File.WriteAllLines(Path.Combine(folder,$"attrs-{id:X}.txt"),Enumerable.Range(0,64).Select(j=>Convert.ToHexString(mp.Attributes,j*64,64)));
            log($"STAIRS {id:X} {w.TestWayOf(id,1):X} {w.TestWayOf(id,2):X}");
        }
        Pump(w.UndoStep(true));Wait();
        Check(w.MadeRoomCount==0 && !w.BookModel.Events.Any(e=>e.Name.StartsWith("Enter · ")),"Undo the exterior, floors and links together");
        Pump(w.UndoStep(false));Wait();Check(w.MadeRoomCount==11 && w.BookModel.ToJson()==book && w.DecorModel.ToJson()==decor,"Redo restores exterior, interiors and links");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(reload.MadeRoomCount==11 && reload.BookModel.ToJson()==book && reload.DecorModel.ToJson()==decor,"All floors and doors survive reopening");
        VerifyVillage(reload,mixed);
        if(residents)CheckPeople(reload,mixed);
        w=reload;
        Pump(w.Open(Find(w.Maps,MapKind.Field,1)));Wait();w.SetLayer(EditLayer.Lower);
        Open();d.HouseTool.SelectedIndex=10;
        d.CanvasMap.TestPress(new(3,7),false);d.CanvasMap.TestRelease(new(3,7));Wait();
        Check(d.VisitRoom==0x203,"Open the correct interior directly from a house");Pump(action);Wait();
        Check(w.OpenNode.Kind==MapKind.Room && w.OpenNode.Id==0x203,"Navigate to linked room");
        w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Select);
        var start=w.RoomModel.Get(0x203);
        var before=GameEngine.Room(0x203,w.PropsModel.Header(0x203),start);Pump(before);
        Check(before.Result.ByTheGame && before.Result.Picture.Bgra.SequenceEqual(roomPreview),"Preview after reopening matches the generated room");
        Open("Furnish room");
        void Paint(string tool,int x,int y,int a,int b,bool erase=false)
        {
            d.Furniture.SelectedItem=tool;d.Shape.SelectedIndex=1;
            d.CanvasMap.TestPress(new(x,y),erase);d.CanvasMap.TestDrag(new(a,b));d.CanvasMap.TestRelease(new(a,b));
            Pump(d.Pending);Wait();
        }
        Paint("Clear furniture",0,0,31,31,true);
        Check(d.ApplyButton.IsEnabled,"Erase only furniture");
        // Exercise both wings when a new layout puts the resident on the
        // right. A counter over a resident is intentionally rejected.
        bool mirror=residents && w.BookModel.Events.Any(e=>e.Name=="Resident" && e.Map==EventBook.MapKey(true,0x203) && e.X>8);
        int bed=mirror?22:10,table=mirror?6:19,reading=mirror?19:6;
        Paint("Sleeping nook",bed,10,bed,10);
        Paint("Shop counter",table,8,table+6,18);
        Paint("Dining table",reading,16,reading+6,22);d.UndoMask();Pump(d.Pending);Wait();
        Paint("Reading corner",reading,16,reading+6,22);
        Snap(d,Path.Combine(folder,"furnish.png"));Commit();
        var final=w.RoomModel.Get(0x203);
        // Test the edited front bay. The new wings may contain a dining table of their own.
        bool Has(int f,int id)=>final.Objects[0].Any(o=>o.X<28 && o.Y<26 && RoomObjectBytes.Family(o)==f && RoomObjectBytes.Id(o)==id);
        Check(Has(2,0x28) && Has(1,0x4c) && !Has(2,0x23),"Combine furniture arrangements in one preview");
        if(!residents)Check(Has(3,0x5c),"Reading corner fits on the empty floor");
        else
        {
            var host=w.BookModel.Events.Single(e=>e.Map==EventBook.MapKey(true,0x203) && e.Name=="Resident");
            var clear=GameEngine.Room(0x203,w.PropsModel.Header(0x203),final);Pump(clear);
            Check(Enumerable.Range(0,4).All(i=>clear.Result.Attributes[(host.Y*2+i/2)*64+host.X*2+i%2]==0),
                "Furnishing reserves the resident's standing place");
            var reached=new HashSet<PixelPoint>();
            var queue=new Queue<PixelPoint>();queue.Enqueue(new(8,10));
            while(queue.TryDequeue(out var p))
            {
                if(p.X<2 || p.Y<2 || p.X>=14 || p.Y>=14 || p.X==host.X && p.Y==host.Y ||
                    !Enumerable.Range(0,4).All(i=>clear.Result.Attributes[(p.Y*2+i/2)*64+p.X*2+i%2]==0) || !reached.Add(p))continue;
                queue.Enqueue(new(p.X,p.Y+1));queue.Enqueue(new(p.X,p.Y-1));
                queue.Enqueue(new(p.X+1,p.Y));queue.Enqueue(new(p.X-1,p.Y));
            }
            Check(reached.Any(p=>Math.Abs(p.X-host.X)+Math.Abs(p.Y-host.Y)==1),"Player can walk to the resident after furnishing");
        }
        Check(Has(2,0x2d) && Has(1,0xc5) && w.TestWayOf(0x203,1)==0x303 && w.BookModel.ToJson()==book,"Protect stairs, exit and door routes");
        Pump(w.UndoStep(true));Wait();Check(start.SameAs(w.RoomModel.Get(0x203)),"Undo furnishing");
        Pump(w.UndoStep(false));Wait();Check(final.SameAs(w.RoomModel.Get(0x203)),"Redo furnishing");
        Pump(w.UndoStep(true));Wait();
        if(homecraft && !residents)
        {
            Open("Furnish room");Pump(d.TrayReady);
            Check(d.KitButtons.Count==MainWindow.HomeKits.Count && d.KitButtons.Count>=38,"All house kit thumbnails");
            Check(d.TryPlan!=null,"Offer linked house plans");
            d.RoomPlan.SelectedIndex=6;d.TryPlan.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(d.Pending);Wait();
            Check(d.ApplyButton.IsEnabled,"Preview a new workshop in an existing house");
            Snap(d,Path.Combine(folder,"workshop.png"));
            d.KitButtons["Indigo runner"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            Check(Equals(d.Furniture.SelectedItem,"Indigo runner"),"Use a rug thumbnail");
            Paint("Indigo runner",15,15,15,15);
            Snap(d,Path.Combine(folder,"rugs.png"));Commit();
            var room=w.RoomModel.Get(0x203);
            Check(room.Objects[0].Count(o=>o.X<28 && o.Y<26 && RoomObjectBytes.Family(o)==1 && RoomObjectBytes.Id(o)==0xe2)==2 &&
                room.Objects[0].Any(o=>o.X<28 && o.Y<26 && RoomObjectBytes.Family(o)==3 && RoomObjectBytes.Id(o)==0x5d),
                "Swap a rug without removing the new hearth");
            Check(w.BookModel.ToJson()==book && room.FloorByte==start.FloorByte && w.TestWayOf(0x203,1)==0x303,"Preserve all scripts, floor and stairs");
            Open("Furnish room");
            Paint("Clear furniture",15,15,15,15,true);Commit();
            Check(w.RoomModel.Get(0x203).Objects[0].Count==room.Objects[0].Count-MainWindow.HomeKits["Indigo runner"].Parts.Length,
                "Remove all matching trim in one tap");
            Pump(w.UndoStep(true));Wait();Pump(w.UndoStep(true));Wait();
            Check(start.SameAs(w.RoomModel.Get(0x203)),"Restore entire original house after preview changes");
            Pump(w.Open(Find(w.Maps,MapKind.Room,0x201)));Wait();
            w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Select);
            var originalShop=w.RoomModel.Get(0x201);
            Open("Furnish room");Pump(d.TrayReady);
            d.RoomPlan.SelectedIndex=1;d.TryPlan.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(d.Pending);Wait();Commit();
            var shop=w.RoomModel.Get(0x201);
            var shopPic=GameEngine.Room(0x201,w.PropsModel.Header(0x201),shop);Pump(shopPic);
            Check(shop.Objects[0].Any(o=>RoomObjectBytes.Family(o)==1 && RoomObjectBytes.Id(o)==0x4c) &&
                Enumerable.Range(16,6).All(y=>Enumerable.Range(6,20).All(x=>shopPic.Result.Attributes[y*64+x]==0)),
                "Keep the service counter and customer aisle in an unstaffed shop");
            Pump(w.UndoStep(true));Wait();Check(originalShop.SameAs(w.RoomModel.Get(0x201)),"Restore the original store");
        }
        reload.Close();
    }
}
