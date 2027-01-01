using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Api;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void GeneratorTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(145));
        void Image(string name){Wait();Snap(w,Path.Combine(folder,name+".png"));}
        w.DecorModel.Depth.Clear();
        var actor=new ScriptEvent{Id=w.BookModel.NewEventId(),Name="Terrain landing",Map=EventBook.FieldKey(w.OpenNode.Id),X=10,Y=12};
        w.BookModel.Events.Add(actor);
        Pump(w.Open(w.OpenNode));
        var original=(int[,])w.OpenTiles.Clone();
        var unedited=w.DecorModel.ToJson();
        Image("tools");
        if(Environment.GetCommandLineArgs().Contains("--regional-generate"))
        {
            w.GenerateMode.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.WorkspaceSwitch);Wait();
            Check(!w.GeneratorButtons.ContainsKey("Castle"),"Castle is retired from Generate gallery");
            w.GeneratorButtons["Terrain"].RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait();
        }
        else w.OpenGenerator();
        var d=w.Shapes;
        void Ready()
        {
            Pump(d.Pending);
            log("Generator | "+d.GeneratorStatus.Text+" | "+string.Join(", ",d.Output.GroupBy(k=>k.Value.Terrain).Select(g=>$"{g.Key} {g.Count()}")));
        }
        HashSet<PixelPoint> Find(Func<DecorBook.Mark,bool> f)=>d.Output.Where(k=>f(k.Value)).Select(k=>k.Key).ToHashSet();
        HashSet<PixelPoint> Water()=>Find(m=>m.Terrain is "auto:lake" or "dark:pool");
        HashSet<PixelPoint> Paths()=>Find(m=>m.Terrain=="auto:path");
        HashSet<PixelPoint> Plants()=>Find(m=>m.Terrain is "wild:tree" or "wild:plant" && m.Plant is not (9 or 19 or 26));
        if(Environment.GetCommandLineArgs().Contains("--regional-wilderness"))
        {
            w.FinishGenerator(false);Wait();
            var action=w.ShapePaint("Wilderness");Wait();d=w.Shapes;Pump(d.Pending);
            d.Climate.SelectedIndex=5;
            d.GenerateLand.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(d.Pending);Wait();
            Check(d.Output.Count>0 && d.Output.Values.All(m=>m.Piece==null && m.Crossing is not {Tunnel:true}),"Wilderness has no generated landmarks or tunnels");
            d.Close();Pump(action);return;
        }
        if(Environment.GetCommandLineArgs().Contains("--regional-generate"))
        {
            Ready();
            for(int i=0;i<12;i++)
            {
                d.Climate.SelectedIndex=i;Ready();
                Check(d.Output.Count>0 && d.Output.Values.All(m=>m.Piece==null && m.Crossing is not {Tunnel:true}),"Natural terrain only for climate "+i);
            }
            Image("natural-terrain");return;
        }
        Ready();Check(d.Output.Values.All(m=>m.Piece==null && m.Crossing is not {Tunnel:true}),"Terrain has no automatic regional pieces or tunnels");Image("generator");
        Check(d.Studio && d.Sliders.Count==29 && d.Locks.Count==7,"All controls available in the editor");
        Check(d.ApplyButton.IsEnabled && d.Output.Count>0,"First preview");
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && w.DecorModel.ToJson()==unedited,"Preview does not edit the map");
        d.Sliders["Rivers"].Value=45;d.Sliders["Hill frequency"].Value=61;d.Sliders["Cliffs"].Value=0;
        d.Sliders["Connections"].Value=2;d.Sliders["Width"].Value=2;
        Check(!d.ApplyButton.IsEnabled,"No stale apply during a slider burst");
        Ready();
        var lakes=Water();var paths=Paths();var hills=Find(m=>m.Rise>0);
        Check(lakes.Count>0 && hills.Count>0 && paths.Count>0,"Hills, roads and water coexist");
        d.Locks["Water"].IsChecked=d.Locks["Paths"].IsChecked=d.Locks["Elevation"].IsChecked=true;
        d.Pins["Flowers"].IsChecked=true;
        int blooms=(int)d.Sliders["Flowers"].Value;
        d.Climate.SelectedIndex=2;
        d.WildSeed.Value=70319;
        Ready();Image("locked");
        Check(lakes.SetEquals(Water()) && paths.SetEquals(Paths()) && hills.SetEquals(Find(m=>m.Rise>0)),"Locked masks survive preset and seed changes");
        Check((int)d.Sliders["Flowers"].Value==blooms && !d.Sliders["Flowers"].IsEnabled,"Pinned slider survives presets");
        var growth=Plants();
        Check(growth.Count>0,"Vegetation generated");
        d.Locks["Vegetation"].IsChecked=true;d.WildSeed.Value=4077;Ready();
        Check(growth.SetEquals(Plants()),"Locked vegetation footprints survive a reroll");
        var stamps=d.Output.Values.Where(m=>m.Stamp!=null).Select(m=>m.Stamp).ToHashSet();
        d.Compare.IsChecked=true;Ready();Check(!d.ApplyButton.IsEnabled && d.Output.Count==0,"Compare is read only");
        d.Compare.IsChecked=false;Ready();Check(lakes.SetEquals(Water()),"Compare returns to locked terrain");
        Check(stamps.SetEquals(d.Output.Values.Where(m=>m.Stamp!=null).Select(m=>m.Stamp)),"Compare preserves exact stamp identities");
        d.ShowSlopes.IsChecked=true;Ready();Check(growth.SetEquals(Plants()),"Ledge overlay preserves layout");
        w.FinishGenerator(false);Wait();
        Check(w.Shapes==null && original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && w.DecorModel.ToJson()==unedited,"Cancel discards every preview");
        w.OpenGenerator();d=w.Shapes;Ready();
        d.Sliders["Coverage"].Value=0;Ready();
        Check(d.Output.Count==0 && !d.ApplyButton.IsEnabled,"Zero coverage leaves the map alone");
        d.Sliders["Coverage"].Value=100;
        d.DarkCollection.SelectedIndex=1;Ready();for(int i=0;i<12;i++)
        {
            d.Climate.SelectedIndex=i;Ready();
            Check(d.ApplyButton.IsEnabled,"Preset "+d.Climate.SelectedItem);
            Check(d.Output.All(k=>k.Value.Terrain is not ("wild:tree" or "wild:plant") || !k.Value.Ramp && k.Value.Surface<=0),"No plants on ramps or walls "+i);
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"land-"+i+".png"));
            if(i is 1 or 5 or 8 or 11)Image("preset-"+i);
            log("Flora studio "+i+" "+string.Join(" ",d.Output.Values.GroupBy(m=>m.Plant).Select(g=>g.Key+"="+g.Count())));
            Check(d.Output.Values.All(m=>m.Plant is not (26 or 27) || m.Tile==m.Under && m.Detail>=0 && m.Terrain=="wild:plant"),"Native pickups "+i);
        }
        Check(d.Output.Values.Any(m=>m.Plant==25) && d.Output.Values.Any(m=>m.Plant==24),"Crystal Fen uses local mushrooms and seams");
        Check(w.World.Start is {} home && d.Output.TryGetValue(new(home.X,home.Y),out var start) && start.Terrain=="wild:soil" && start.Surface<1 && start.Crown<0,"Starting grass blends without blocking movement");
        var floor=d.Output[new(actor.X,actor.Y)];
        var startFloor=d.Output[new(w.World.Start.X,w.World.Start.Y)];
        foreach(var replace in new[]{(true,false),(false,true),(true,true)})
        {
            d.OverwriteHeight.IsChecked=replace.Item1;d.OverwriteTerrain.IsChecked=replace.Item2;Ready();
            Check(d.Output.GetValueOrDefault(new(actor.X,actor.Y))==floor &&
                d.Output.GetValueOrDefault(new(w.World.Start.X,w.World.Start.Y))==startFloor,
                $"Replacement {replace} keeps continuous walkable floor at the actor and player start");
        }
        d.OverwriteHeight.IsChecked=d.OverwriteTerrain.IsChecked=false;Ready();
        d.Climate.SelectedIndex=5;
        d.Sliders["Hill frequency"].Value=90;d.Sliders["Rivers"].Value=0;d.Sliders["Lake size"].Value=0;
        d.Sliders["Connections"].Value=0;d.Sliders["Steepness"].Value=100;
        d.Sliders["Ramps"].Value=100;d.Sliders["Height"].Value=3;Ready();
        Check(d.Output.Values.Any(m=>m.Rise==3) && d.Output.Values.Any(m=>m.Ramp),"Tall hills provide a ramp");
        d.Sliders["Vines"].Value=100; Ready();
        Check(d.Output.Values.Any(m=>m.Plant==85 && m.Rise>0 && m.Surface>0 && !m.Ramp),"Blue spruce ledges");
        d.Sliders["Vines"].Value=0; Ready();
        Check(!d.Output.Values.Any(m=>m.Plant==85),"Zero vines clears cliff growth");
        Check(Paths().Count==0 && Water().Count==0,"Disable roads, rivers and lakes");
        d.Sliders["Ramps"].Value=0;d.Sliders["Height"].Value=1;Ready();
        Check(d.Output.Values.All(m=>m.Rise<=1 && !m.Ramp),"Height and ramps respond independently");
        d.Climate.SelectedIndex=0;d.Sliders["Lake size"].Value=36;d.Sliders["Crystals"].Value=18;
        d.Sliders["Hill frequency"].Value=51;Ready();
        Check(d.Output.Values.Any(m=>m.Terrain=="wild:tree" && m.Tile!=m.Under && m.Crown>=0 && m.Foot>0),"Y-sorted stamps with solid feet");
        Image("field");
        d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(w.GeneratorCommit);Wait();
        var applied=(int[,])w.OpenTiles.Clone();var marks=w.DecorModel.ToJson();
        Check(!original.Cast<int>().SequenceEqual(applied.Cast<int>()) && marks!=unedited,"Apply writes the preview");
        Pump(w.UndoStep(true));Wait();
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo whole generation");
        Pump(w.UndoStep(false));Wait();
        Check(applied.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && marks==w.DecorModel.ToJson(),"Redo terrain and scenery together");
        Check(w.Save(),"Save generated field");
        var reopened=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(reopened.OpenNode));Wait();
        Check(applied.Cast<int>().SequenceEqual(reopened.OpenTiles.Cast<int>()) && marks==reopened.DecorModel.ToJson(),"Generated field and layers survive reopening");
        reopened.OpenGenerator();d=reopened.Shapes;Ready();
        var saved=reopened.DecorModel.Depth.Values.SelectMany(v=>v.Keys).ToHashSet();
        Check(d.Output.Keys.All(p=>!saved.Contains(p.X|(p.Y<<16))),"Existing saved features stay protected");
        reopened.FinishGenerator(false);reopened.Close();
    }
}
