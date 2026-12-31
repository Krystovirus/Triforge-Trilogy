using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;

internal static partial class SelfTest
{
    private static void HillTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string name){log((ok?"PASS ":"FAIL ")+name);if(!ok)throw new Exception(name);}
        void Wait()=>Pump(Task.Delay(160));
        w.DecorModel.Depth.Clear();
        var original=(int[,])w.OpenTiles.Clone();
        var action=w.ShapePaint();Wait();var d=w.Shapes;
        void Open(string name="Hills & ramps"){d.Material.SelectedItem=name;Pump(d.Pending);}
        void Draw(int mode,int x,int y,int x2,int y2,int shape=1,bool right=false)
        {
            d.HillTool.SelectedIndex=mode;d.Shape.SelectedIndex=shape;
            d.CanvasMap.TestPress(new(x,y),right);d.CanvasMap.TestDrag(new(x2,y2));d.CanvasMap.TestRelease(new(x2,y2));Pump(d.Pending);
        }
        void Image(string name){Wait();Snap(d,Path.Combine(folder,name+".png"));}
        void Commit(){d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();}
        void Again(){action=w.ShapePaint();Wait();d=w.Shapes;Open();}
        Open();
        Draw(MainWindow.AutoTerrace,3,3,26,26,2);
        Check(d.Output.Values.Where(m=>m.Ramp).Select(m=>m.Rise).Distinct().Count()==3,"One stroke connects three tiers");
        var reached=new HashSet<PixelPoint>();
        var queue=new Queue<PixelPoint>();queue.Enqueue(new(15,29));
        while(queue.TryDequeue(out var pos))
        {
            if((uint)pos.X>=30 || (uint)pos.Y>=30 || d.Output.GetValueOrDefault(pos)?.Surface>0 || !reached.Add(pos))continue;
            queue.Enqueue(new(pos.X+1,pos.Y));queue.Enqueue(new(pos.X-1,pos.Y));
            queue.Enqueue(new(pos.X,pos.Y+1));queue.Enqueue(new(pos.X,pos.Y-1));
        }
        Check(reached.Contains(new(15,15)),"Auto ramp gives a full-width route from outside to the summit");
        Image("auto");d.UndoMask();Pump(d.Pending);
        Draw(0,1,1,28,26,2);Draw(1,5,4,24,20,2);Draw(2,10,6,20,14,2);
        Image("terraces");
        Check(d.Output.Values.Select(m=>m.Rise).Distinct().Count()==3,"Three nested levels");
        Check(d.Output.Values.Any(m=>m.Surface>0) && d.Output.Values.Any(m=>m.Surface==0),"Cliff faces and flat tops");
        Check(d.Output[new(15,26)].Surface>0,"Closed south approach");
        var before=d.Output.ToDictionary(k=>k.Key,v=>v.Value);
        var bare=before.ToDictionary(k=>k.Key,v=>d.TerrainPictures[v.Value.Tile]);
        Draw(MainWindow.HangVines,0,0,29,29);
        Check(d.Output.Any(k=>!bare[k.Key].AsSpan().SequenceEqual(d.TerrainPictures[k.Value.Tile])),"Vines change visible faces");
        Check(d.Output.All(k=>before[k.Key].Surface==k.Value.Surface),"Vines preserve collisions");
        Draw(MainWindow.OpenRamp,14,23,16,28);Draw(MainWindow.OpenRamp,14,17,16,21);Draw(MainWindow.OpenRamp,14,11,16,15);
        Check(Enumerable.Range(10,17).All(y=>d.Output[new(15,y)].Surface==0),"Continuous route up all three ledges");
        Image("hills");
        d.ShowSlopes.IsChecked=true;Pump(d.Pending);Image("walk");
        d.ShowSlopes.IsChecked=false;Pump(d.Pending);
        Draw(MainWindow.CloseRamp,14,23,16,28);Check(d.Output[new(15,26)].Surface>0,"Closing the ramp rebuilds the ledge");
        d.UndoMask();Pump(d.Pending);Check(d.Output[new(15,26)].Ramp,"Undo close");
        Draw(0,0,0,29,29,1,true);Check(d.Output.Count==0,"Lift draft");
        d.UndoMask();Pump(d.Pending);
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Preview does not change map");
        Commit();
        var applied=(int[,])w.OpenTiles.Clone();var marks=w.DecorModel.ToJson();
        Pump(w.UndoStep(true));Wait();Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo hillside");
        Pump(w.UndoStep(false));Wait();Check(applied.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && w.DecorModel.ToJson()==marks,"Redo hillside");
        Check(w.Save(),"Save hill field");
        var reopened=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(reopened.OpenNode));Wait();
        Check(applied.Cast<int>().SequenceEqual(reopened.OpenTiles.Cast<int>()) && reopened.DecorModel.ToJson()==marks,"Hill levels and crossings survive reopening");
        reopened.Close();
        Again();Draw(MainWindow.FlattenHill,0,0,29,29);Check(d.Output.Values.All(m=>m.Tile==52 && m.Rise==0),"Flatten restores source floor");
        d.Close();Pump(action);Wait();
        Again();Draw(MainWindow.CloseRamp,14,23,16,28);Check(d.Output[new(15,26)].Surface>0,"Close saved ramp");d.Close();Pump(action);Wait();
        Again();Open("Meadow");Draw(0,0,0,29,29);
        Check(d.Output.Values.Any(m=>m.Rise>0 && m.Plant>0) && !d.Output.Values.Any(m=>m.Ramp),"Native meadow follows high ground");d.Close();Pump(action);Wait();
        Again();Open("Biome brush");d.Species.SelectedIndex=5;Draw(0,0,0,29,29);
        Check(d.Output.Values.Any(m=>m.Rise>0 && m.Plant==5),"Flowers take root on high ground");
        Check(d.Output.All(k=>!before.TryGetValue(k.Key,out var b) || b.Surface==0 && !k.Value.Ramp),"No plants on rock walls or ramps");
        Image("flowers");d.Close();Pump(action);Wait();
        Again();Open("Dirt path");Draw(0,8,19,10,28);
        Check(d.Output.Values.Any(m=>m.Terrain=="auto:path") && d.Output.Values.Any(m=>m.Ramp && m.Rise>0 && m.Surface==0),"Dirt path joins a new hill crossing");
        Image("trail");d.Close();Pump(action);Wait();
        Again();Open("Blend biomes");d.RegionPicker.SelectedIndex=1;Draw(0,0,0,29,29);
        Check(d.Output.Values.Any(m=>m.Rise>0 && m.Biome>0) && d.Output.Values.Any(m=>m.Ramp && m.Surface==0),"Regional floors keep hillside collision");
        Image("color");d.Close();Pump(action);Wait();
        Again();Open("Wilderness");d.Improve.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(d.Pending);
        Check(d.Output.Values.Any(m=>m.Rise>0) && !d.Output.Values.Any(m=>m.Ramp),"Wilderness respects hill routes");
        Image("forest");d.Close();Pump(action);Wait();
        Again();Draw(2,0,0,29,29,2);Draw(MainWindow.HangVines,0,0,29,29);Draw(MainWindow.OpenRamp,0,13,5,16);Image("high");
        Check(d.Output.Any(k=>k.Key.X<3 && k.Value.Ramp && k.Value.Surface==0),"Side crossing");
        d.Close();Pump(action);Wait();
        Again();Draw(MainWindow.FlattenHill,0,0,29,29);Commit();
        Again();Open("Cliff");Draw(0,3,3,26,25,2);Commit();
        Again();Draw(MainWindow.OpenRamp,13,22,16,27);
        Check(d.Output.Values.Any(m=>m.Ramp) && d.Output.Values.Any(m=>m.Rise==1 && !m.Ramp),"Existing cliff converts as a connected shape");
        Image("converted");d.Close();Pump(action);Wait();
        Pump(w.UndoStep(true));Wait();
        Again();
        Draw(0,1,2,28,25,2);Draw(0,3,9,21,26,2);
        Draw(1,3,2,24,19,2);Draw(1,6,6,19,20,2);
        Draw(2,5,2,20,13,2);Draw(2,10,1,22,10,2);
        Draw(MainWindow.HangVines,3,10,12,26);Draw(MainWindow.HangVines,17,5,24,19);
        Draw(MainWindow.OpenRamp,14,8,16,27);
        d._size.Value=3;Draw(MainWindow.OpenRamp,22,22,18,16,0);Draw(MainWindow.OpenRamp,18,16,20,11,0);
        Check(d.Output.Values.Any(m=>m.Ramp && m.Rise==2),"Diagonal bend between levels");
        Image("bends");Commit();
        Again();Open("Biome brush");d.Species.SelectedIndex=3;
        Draw(0,8,6,11,10);Draw(0,5,13,8,17);Draw(0,10,21,13,25);
        Check(d.Output.Values.Any(m=>m.Terrain=="wild:tree" && m.Rise>0 && m.Under!=m.Tile),"Raised tree keeps a solid base");
        Check(!d.Output.Values.Any(m=>m.Ramp),"Tree leaves the ramp free");
        Image("trees");Commit();
        Again();Open("Wilderness");d.Climate.SelectedIndex=2;d.Scope.SelectedIndex=1;
        d.Improve.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(d.Pending);
        Check(d.Output.Values.Any(m=>m.Plant>0),"Seeded detail pass on slopes");Commit();
        Again();Open("Biome brush");d.Species.SelectedIndex=1;
        Draw(0,0,20,5,27);Draw(0,21,23,27,29);Draw(0,23,0,29,8);
        if(d.ApplyButton.IsEnabled)Commit();else { d.Close();Pump(action);Wait(); }
        Again();Image("garden");
        d.ShowSlopes.IsChecked=true;Pump(d.Pending);Image("garden-walk");d.Close();Pump(action);Wait();
        Check(w.Save(),"Save planted hillside for gameplay");
    }
}
