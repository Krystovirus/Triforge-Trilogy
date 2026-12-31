using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void FenTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string what){log((ok?"PASS ":"FAIL ")+what);if(!ok)throw new Exception(what);}
        void Wait()=>Pump(Task.Delay(155));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        w.DecorModel.Depth.Clear();
        var action=w.ShapePaint();Wait();var d=w.Shapes;d.DarkCollection.SelectedIndex=1;
        void Ready(){Pump(d.Pending);Wait();}
        void Capture(string name)=>SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,name+".png"));
        void Stroke(int x,int y,int u,int v)
        {
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(u,v));d.CanvasMap.TestRelease(new(u,v));Ready();
        }
        void Again(string style,int s=1)
        {
            action=w.ShapePaint();Wait();d=w.Shapes;d.DarkCollection.SelectedIndex=1;d.Material.SelectedItem=style;d.Shape.SelectedIndex=s;
        }
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);
            Click(d.ApplyButton);Pump(action);Wait();
        }
        void Cancel(){d.Close();Pump(action);Wait();}
        void Mix(string label)
        {
            log("Fen "+label+" "+string.Join(" ",d.Output.Values.GroupBy(m=>m.Plant).Select(g=>g.Key+"="+g.Count())));
        }
        d.Material.SelectedItem="Wilderness";d.Climate.SelectedIndex=11;Ready();
        Capture("new-fen");Mix("generated");
        Check(d.Output.Count==900 && d.Output.Values.All(m=>m.Biome>0),"Continuous ground around the player start");
        Snap(d,Path.Combine(folder,"fen-ui.png"));
        foreach(int k in new[]{19,20,21,22,24,25,26,27})
            Check(d.Output.Values.Any(m=>m.Plant==k),"Generated "+k);
        var locked=d.Output.Where(e=>e.Value.Plant>=24).ToDictionary(k=>k.Key,v=>v.Value);
        d.Scope.SelectedIndex=1;Click(d.Improve);Ready();
        Check(locked.All(e=>d.Output.TryGetValue(e.Key,out var n) && n.Plant==e.Value.Plant && n.Tile==e.Value.Tile &&
            n.Detail==e.Value.Detail && n.Crown==e.Value.Crown),"Flower refinement leaves growth intact");
        Cancel();
        Again("Blend biomes");d.RegionPicker.SelectedIndex=14;Stroke(0,0,29,29);Commit();
        Again("Hills & ramps",2);d.HillTool.SelectedIndex=0;Stroke(1,2,20,15);
        d.HillTool.SelectedIndex=1;Stroke(4,3,16,10);
        d.HillTool.SelectedIndex=MainWindow.OpenRamp;d.Shape.SelectedIndex=1;Stroke(9,12,12,17);
        var height=d.Output.ToDictionary(e=>e.Key,e=>e.Value);
        Check(height.Values.Any(m=>m.Ramp),"Hill ramp exists");Commit();
        Again("Wilderness");d.Climate.SelectedIndex=11;Click(d.GenerateLand);Ready();
        for(int frame=0;frame<8;frame++){d.TickShore(frame);Capture("valley-"+frame);}
        Mix("valley");
        Check(d.ApplyButton.IsEnabled && d.Output.Values.Any(m=>m.Rise>0 && m.Plant==24 && m.Surface>0) &&
            d.Output.Values.Any(m=>m.Plant==20) && d.Output.Values.Any(m=>m.Plant==25) &&
            !d.Output.Any(k=>k.Value.Ramp && k.Value.Plant!=0),"Generate on a terraced field while keeping ramps clear");
        Cancel();
        Again("Cliff");Stroke(22,1,28,14);Commit();
        Again("Biome brush");d.Species.SelectedIndex=23;Stroke(0,0,29,16);Capture("seams");Mix("ground and ledges");
        Check(d.Output.Values.Any(m=>m.Terrain=="auto:hill" && m.Surface>0 && m.Plant==24),"Crystals climb hill faces");
        Check(d.Output.Values.Any(m=>m.Terrain=="auto:cliff" && m.Surface>0 && m.Plant==24),"Crystals grow from legacy cliffs");
        Check(d.Output.Values.Any(m=>m.Terrain=="wild:plant" && m.Plant==24 && m.Under==m.Tile),"Crystals on walkable ground");
        Check(d.Output.All(e=>!height.TryGetValue(e.Key,out var h) || !h.Ramp && e.Value.Tile==h.Tile && e.Value.Surface==h.Surface),"Ledges retain their 8px masks and routes");
        Commit();
        Again("Biome brush");d.Species.SelectedIndex=24;Stroke(0,16,12,29);Stroke(19,16,29,29);
        Capture("caps");Mix("caps");
        Check(d.Output.Values.Any(m=>m.Plant==25 && m.Tile!=m.Under && m.Foot>0) &&
            d.Output.Values.Any(m=>m.Plant==25 && m.Tile==m.Under && m.Foot>0),"Mushroom bases and overhanging caps");
        Commit();
        Again("Biome brush");d.Species.SelectedIndex=25;Stroke(13,21,13,21);
        Check(d.Output[new(13,21)].Plant==26,"Place liftable stone");
        Commit();
        Again("Biome brush");d.Species.SelectedIndex=25;Stroke(19,16,29,29);Commit();
        Again("Biome brush");d.Species.SelectedIndex=26;Stroke(16,21,16,21);
        Check(d.Output[new(16,21)].Plant==27,"Place cuttable bush");
        Stroke(1,16,8,19);
        Check(d.Output.TryGetValue(new(16,21),out var b) && b.Plant==27,"A later brush stroke keeps the single bush");
        Commit();
        Again("Biome brush");d.Species.SelectedIndex=26;Stroke(0,16,12,29);Commit();
        Again("Biome brush");d.Species.SelectedIndex=20;d.Shape.SelectedIndex=2;Stroke(11,24,19,29);Commit();
        Again("Biome brush");d.Species.SelectedIndex=21;Stroke(0,15,10,29);Commit();
        Again("Biome brush");d.Species.SelectedIndex=22;Stroke(19,15,29,29);Commit();
        Again("Biome brush");d.Species.SelectedIndex=23;Stroke(2,16,9,26);Stroke(18,15,29,25);
        for(int f=0;f<8;f++){d.TickShore(f);Capture("loop-"+f);}
        Commit();
        var saved=w.DecorModel.Depth["1048577/0/30/30"];
        Check(saved[21<<16|13].Plant==26 && saved[21<<16|16].Plant==27,"Both pickups persist after nearby strokes");
        var after=w.DecorModel.ToJson();
        Pump(w.UndoStep(true));Wait();Pump(w.UndoStep(false));Wait();
        Check(after==w.DecorModel.ToJson(),"Undo and redo deposits");
        Check(w.Save(),"Save growth");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(reload.DecorModel.ToJson()==after && w.OpenTiles.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()) &&
            w.OpenUpper.Cast<int>().SequenceEqual(reload.OpenUpper.Cast<int>()),"Reopen marks and layers");reload.Close();
        Again("Wilderness");d.Climate.SelectedIndex=11;d.Scope.SelectedIndex=4;Click(d.Improve);Ready();
        Check(d.ApplyButton.IsEnabled && d.Output.All(e=>e.Value.Plant is 0 or 24 or 26 or 27 &&
            !e.Value.Ramp && (e.Value.Plant!=0 || saved[e.Key.Y<<16|e.Key.X].Plant is 24 or 26 or 27)),
            "Small-growth refine leaves flowers, caps, boulders and springs intact");
        Cancel();
        Again("Blend biomes");d.RegionPicker.SelectedIndex=4;Stroke(0,0,29,29);Capture("sandy");
        Check(d.Output.Values.Any(m=>m.Plant==24 && m.Biome==6) && d.Output.Values.Any(m=>m.Plant==27 && m.Biome==6 && m.Tile==m.Under),"Retint beneath veins and shrubs");Cancel();
        Again("Hills & ramps");d.HillTool.SelectedIndex=MainWindow.FlattenHill;Stroke(0,0,20,16);
        Check(d.Output.Values.All(m=>m.Rise==0 && !(m.Terrain=="auto:hill" && m.Plant==24)),"Flatten removes wall seams");Cancel();
    }
}
