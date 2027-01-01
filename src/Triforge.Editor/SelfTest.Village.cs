using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void VillageTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string what){log((ok?"PASS ":"FAIL ")+what);if(!ok)throw new Exception(what);}
        void Wait()=>Pump(Task.Delay(135));
        w.DecorModel.Depth.Clear();
        Task action=null;MainWindow.ShapeWindow d=null;
        void Ready(){Pump(d.Pending);Wait();log(d.Village?d.VillageStatus:d.Style+" changed "+d.Output.Count);}
        void Open(string style="Generate village")
        {
            action=w.ShapePaint(style);Wait();d=w.Shapes;
            if(d.Village)
            {
                Check(d.VillageShop.IsChecked!=true && d.MakeHomes.IsChecked!=true && d.People.IsChecked!=true && d.ClearSite.IsChecked!=true,"Village extras default off");
                d.ClearSite.IsChecked=d.MakeHomes.IsChecked=d.VillageShop.IsChecked=true;
            }
            Ready();
            if(d.Village)Check(d.Title.Contains("Generate village") && d.Style=="Structures","Separate village window");
        }
        void Drag(int x,int y,int a,int b)
        {
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(a,b));d.CanvasMap.TestRelease(new(a,b));Ready();
        }
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Valid preview");
            d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();
        }
        void Cancel(){d.Close();Pump(action);Wait();}
        void Picture(string file)=>Snap(d,Path.Combine(folder,file+".png"));
        string Signature()=>string.Join(";",d.VillageDoors.Select(p=>$"{p.X},{p.Y}"));
        void Connected(HashSet<PixelPoint> paths)
        {
            paths.UnionWith(d.Output.Where(k=>k.Value.Terrain=="auto:path" || k.Value.Trail).Select(k=>k.Key));
            var seen=new HashSet<PixelPoint>();var queue=new Queue<PixelPoint>();
            var main=d.VillageMain.First();queue.Enqueue(main);
            while(queue.TryDequeue(out var p))
            {
                if(!paths.Contains(p) || !seen.Add(p))continue;
                queue.Enqueue(new(p.X+1,p.Y));queue.Enqueue(new(p.X-1,p.Y));
                queue.Enqueue(new(p.X,p.Y+1));queue.Enqueue(new(p.X,p.Y-1));
            }
            Check(d.VillageDoors.Count>0 && d.VillageDoors.All(p=>seen.Contains(new(p.X,p.Y+1)) &&
                  seen.Contains(new(p.X+1,p.Y+1))),"Two approach tiles per door reach the main road");
            Check(d.VillageDoors.All(p=>d.Output[p].Design!=null && d.Output[p].Tile==d.Output[p].Under &&
                 d.Output[new(p.X+1,p.Y)].Design!=null),"Doorsteps are open");
            Check(!d.Output.ContainsKey(new(15,15)),"Start protected");
            log("Doors "+Signature());
        }
        if(Environment.GetCommandLineArgs().Contains("--regional-generate"))
        {
            Open();Ready();
            Check(d.Output.Values.All(m=>m.Piece==null),"Village generator leaves regional pieces to Build");
            Check(d.Output.Values.Any(m=>m.Design!=null) && d.HomeLots.Count>0,"Regional style retains generated linked houses");
            Connected(new());Picture("regional-village");Commit();
            Check(w.Save(),"Save regional settlement");
            return;
        }
        Open();Picture("empty");
        Check(d.NewStreet && d.VillageDoors.Count==5,"Roadless field creates a main street and five lots");
        Connected(new());
        string first=Signature();
        if(Environment.GetCommandLineArgs().Contains("--districts"))
        {
            string Roads()=>string.Join(";",d.Output.Where(k=>k.Value.Terrain=="auto:path")
                .OrderBy(k=>k.Key.Y).ThenBy(k=>k.Key.X).Select(k=>$"{k.Key.X},{k.Key.Y}"));
            var plans=new HashSet<string>();
            for(int mode=0;mode<4;mode++)
            {
                d.Streets.SelectedIndex=mode;Ready();
                Picture(new[]{"green","market","lanes","follow"}[mode]);
                string roads=Roads(),doors=Signature();
                Check(plans.Add(roads) && d.VillageDoors.Count==5,"Distinct five-building street plan "+mode);
                Connected(new());
                var flowers=d.Output.Where(k=>k.Value.Terrain=="wild:plant").ToArray();
                Check(flowers.Length>0 && flowers.All(k=>k.Value.Under==k.Value.Tile &&
                    k.Value.Detail==d.Canopy[k.Key] && k.Value.Plant is 5 or 6),"Walkable gardens "+mode);
                d.FrontGardens.IsChecked=false;Ready();
                Check(d.Output.Values.All(m=>m.Terrain!="wild:plant") && Signature()==doors && Roads()==roads,"Gardens toggle keeps every street and door "+mode);
                d.FrontGardens.IsChecked=true;
                foreach(int seed in new[]{683,5214,1085})
                {
                    d.WildSeed.Value=seed;Ready();Connected(new());
                    Check(d.HomeLots.Count==d.VillageDoors.Count && d.VillageDoors.Count>=4,"Seeded sites "+mode+"/"+seed);
                }
                d.WildSeed.Value=1842;Ready();
                Check(Signature()==doors && Roads()==roads,"Street replay "+mode);
            }
            d.Streets.SelectedIndex=0;Ready();
        }
        d.WildSeed.Value=893;Ready();Check(first!=Signature(),"Seed varies the sites");Connected(new());
        d.WildSeed.Value=1842;Ready();Check(first==Signature(),"Seed replay");
        d.VillageShop.IsChecked=false;Ready();Check(d.Output.Values.All(m=>m.Design?.Kind!=1),"Shop optional");
        Drag(4,4,5,5);Check(d.Output.Count==0 && d.Canopy.Count==0 && !d.ApplyButton.IsEnabled,"Tiny area leaves no clearing");
        Drag(5,7,5,7);Check(d.ApplyButton.IsEnabled,"Click to move centre");
        Cancel();Check(w.DecorModel.Depth.Count==0,"Cancel leaves original data untouched");
        // A full terrain preview uses mixed-age composite stamps and roads
        // with saved substrates. Exercise both sides of that handoff.
        w.OpenGenerator();d=w.Shapes;d.Climate.SelectedIndex=1;d.WildSeed.Value=8711;
        d.CreateHills.IsChecked=false;
        foreach(string key in new[]{"Rivers","Lake size","Cliffs","Tree spacing"})d.Sliders[key].Value=0;
        d.Sliders["Tree density"].Value=95;d.Sliders["Connections"].Value=1;
        d.Sliders["Saplings"].Value=38;d.Sliders["Width"].Value=2;
        Ready();
        var trunks=d.Output.Where(k=>k.Value.Terrain=="wild:tree").GroupBy(k=>k.Value.Stamp)
            .Select(g=>g.Select(k=>k.Key).ToArray()).ToList();
        var main=d.Output.Where(k=>k.Value.Terrain=="auto:path" || k.Value.Trail).Select(k=>k.Key).ToHashSet();
        Check(trunks.Count>3 && main.Count>0 && d.ApplyButton.IsEnabled,"Forest and road from the terrain generator");
        d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.GeneratorCommit);Wait();
        Open();Picture("grove");Connected(new(main));
        int touched=trunks.Count(t=>t.Any(d.Output.ContainsKey));
        Check(!d.NewStreet && touched>0 && touched<trunks.Count && trunks.All(t=>!t.Any(d.Output.ContainsKey) ||
            t.All(p=>d.Output.TryGetValue(p,out var m) && m.TreeDepth==null && m.Terrain!="wild:tree")),
            "Clear only complete stands in the generated forest");
        Cancel();Pump(w.UndoStep(true));Wait();
        Open("Dirt path");d.Shape.SelectedIndex=1;Drag(0,22,29,23);
        var road=d.Output.Where(k=>k.Value.Terrain=="auto:path").Select(k=>k.Key).ToHashSet();Commit();
        Check(road.Count>=55,"Saved road across field");
        Open("Lake");d.Shape.SelectedIndex=1;Drag(0,17,29,20);Commit();
        Open();Drag(1,1,28,14);
        Check(d.VillageDoors.Count==0 && d.Output.Count==0 && d.Canopy.Count==0 && d.HomeLots.Count==0 &&
            !d.ApplyButton.IsEnabled,"Isolated lots across a lake leave no roads, stumps or orphan rooms");
        Cancel();Open("Dirt path");d.Shape.SelectedIndex=1;Drag(0,0,3,1);
        var shortRoad=d.Output.Where(k=>k.Value.Terrain=="auto:path").Select(k=>k.Key).ToHashSet();Commit();
        Open();Drag(8,5,28,15);
        Check(d.VillageMain.Count>0 && d.VillageMain.All(shortRoad.Contains),"Choose the short reachable road over the highway across the lake");
        Connected(shortRoad);
        Cancel();Pump(w.UndoStep(true));Wait();
        Pump(w.UndoStep(true));Wait();
        Open("Lake");d.Shape.SelectedIndex=1;Drag(8,17,14,20);
        var lake=d.Output.Where(k=>k.Value.Terrain=="auto:lake").Select(k=>k.Key).ToHashSet();Commit();
        Open("Biome brush");d.Species.SelectedIndex=3;d.Shape.SelectedIndex=1;Drag(0,0,29,29);
        var grove=d.Output.Where(k=>k.Value.Terrain=="wild:tree").GroupBy(k=>k.Value.Stamp).Select(g=>g.Select(t=>t.Key).ToArray()).ToList();
        Check(grove.Count>2,"Generated woodland");Commit();
        var before=w.DecorModel.ToJson();var low=(int[,])w.OpenTiles.Clone();var high=(int[,])w.OpenUpper.Clone();
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        Open();d.VillageCount.Value=4;Ready();Picture("woodland");
        Check(!d.NewStreet && d.VillageDoors.Count>=3,"Use the existing road in woodland");
        Connected(new(road));
        Check(!lake.Any(d.Output.ContainsKey) && !road.Any(p=>d.Output.GetValueOrDefault(p)?.Design!=null),"No lake or road built over");
        Check(grove.All(g=>!g.Any(d.Output.ContainsKey) || g.All(d.Output.ContainsKey)),"Whole tree groups only");
        d.ClearSite.IsChecked=false;Ready();
        Check(!grove.SelectMany(g=>g).Any(d.Output.ContainsKey),"Clear site off protects trees");
        d.ClearSite.IsChecked=true;Ready();Drag(1,1,28,14);Picture("bounded");
        Check(d.VillageDoors.Count>0 && d.Output.Where(k=>k.Value.Design!=null).All(k=>k.Key.Y<=14 && k.Key.Y>0 && k.Key.X>=1 && k.Key.X<=28),
              "Only build inside selected rectangle");
        Connected(new(road));
        Check(d.Output.Any(k=>k.Value.Terrain=="auto:path" && k.Key.Y>14 && !road.Contains(k.Key)),"Cross boundary to reach the road");
        Check(before==w.DecorModel.ToJson() && Same(low,w.OpenTiles) && Same(high,w.OpenUpper),"Draft leaves map unchanged");
        var saved=d.Output.Where(k=>k.Value.Design!=null).Select(k=>k.Key).ToHashSet();
        foreach(var door in d.VillageDoors){saved.Add(new(door.X,door.Y+1));saved.Add(new(door.X+1,door.Y+1));}
        Check(d.HomeLots.Count==d.VillageDoors.Count && d.HomeLots.Any(h=>h.Kind==1),"A shop and linked homes fit the smaller clearing");
        Commit();var after=w.DecorModel.ToJson();var floor=(int[,])w.OpenTiles.Clone();var top=(int[,])w.OpenUpper.Clone();
        Check(after!=before && w.Save(),"Save village");
        Pump(w.UndoStep(true));Wait();
        Check(before==w.DecorModel.ToJson() && Same(low,w.OpenTiles) && Same(high,w.OpenUpper),"Single undo restores forest, roads and both layers");
        Pump(w.UndoStep(false));Wait();
        Check(after==w.DecorModel.ToJson() && Same(floor,w.OpenTiles) && Same(top,w.OpenUpper),"Redo complete village");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(reload.DecorModel.ToJson()==after && Same(floor,reload.OpenTiles) && Same(top,reload.OpenUpper),"Reopen road, buildings and forest");
        reload.Close();
        Open();Check(d.VillageDoors.Count>0 && !saved.Any(p=>d.Output.ContainsKey(p) || d.Canopy.ContainsKey(p)),
            "A second village leaves the first village and its door approaches intact");Cancel();
        Snap(w,Path.Combine(folder,"editor.png"));
    }
}
