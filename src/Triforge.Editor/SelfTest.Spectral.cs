using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void SpectralTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string what){log((ok?"PASS ":"FAIL ")+what);if(!ok)throw new Exception(what);}
        void Wait()=>Pump(Task.Delay(175));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        w.DecorModel.Depth.Clear();
        var original=(int[,])w.OpenTiles.Clone();
        var action=w.ShapePaint();Wait();var d=w.Shapes;d.DarkCollection.SelectedIndex=1;
        void Ready(){Pump(d.Pending);Wait();}
        void Capture(string name)=>Snap(d,Path.Combine(folder,name+".png"));
        void Stroke(int x,int y,int u,int v)
        {
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(u,v));d.CanvasMap.TestRelease(new(u,v));
            Ready();
        }
        d.Material.SelectedItem="Blend biomes";d.Shape.SelectedIndex=1;
        for(int i=10;i<=14;i++)
        {
            d.RegionPicker.SelectedIndex=i;
            Stroke((i-10)*6,0,(i-10)*6+5,29);
            Check(d.Output.Values.Any(m=>m.Biome==i),"Dark ground "+i);
        }
        Capture("grounds");
        d.Close();Pump(action);Wait();
        action=w.ShapePaint();Wait();d=w.Shapes;d.DarkCollection.SelectedIndex=1;d.Material.SelectedItem="Biome brush";d.Shape.SelectedIndex=1;
        for(int i=19;i<=22;i++)
        {
            d.Species.SelectedIndex=i;Stroke(3,3,10,11);Capture("brush-"+i);
            Check(d.ApplyButton.IsEnabled && d.Output.Values.Any(m=>m.Plant==i),"Dark brush "+i);
            Check(Enumerable.Range(0,8).Select(d.WaveSample).Distinct().Count()>=4,"Animated brush "+i);
            if(i==19)Check(d.Output.Values.Any(m=>m.Foot>0 && m.Stamp!=null && m.Tile!=m.Under) && d._extraTypes.Values.Any(t=>t==1),"Crystal base collision and standing art");
            if(i==20)Check(d.Output.Values.Any(m=>m.Surface==0x9999) && d.Output.Values.Any(m=>m.Surface!=0x9999),"Wading depth and banks");
        }
        d.Close();Pump(action);Wait();
        action=w.ShapePaint();Wait();d=w.Shapes;d.DarkCollection.SelectedIndex=1;d.Material.SelectedItem="Wilderness";Ready();
        for(int i=8;i<=11;i++)
        {
            d.Climate.SelectedIndex=i;Ready();Capture("dark-"+i);
            log($"Dark {i} tiles {d.Extra.Count} cells {d.Output.Count} "+string.Join(" ",d.Output.Values.GroupBy(m=>m.Plant).Select(g=>g.Key+"="+g.Count())));
            Check(d.ApplyButton.IsEnabled && d.Output.Count>400,"Dark preset "+i);
        }
        Check(d.Output.Values.Any(m=>m.Plant==19) && d.Output.Values.Any(m=>m.Plant==20) &&
            d.Output.Values.Any(m=>m.Plant==21) && d.Output.Values.Any(m=>m.Plant==22),"Four crystal fen features");
        for(int frame=0;frame<8;frame++){d.TickShore(frame);Capture("animation-"+frame);}
        var flowers=d.Output.Where(k=>k.Value.Plant is 21 or 22).Select(k=>k.Key).ToHashSet();
        var wet=d.Output.Where(k=>k.Value.Plant==20).Select(k=>k.Key).ToHashSet();
        var crystals=d.Output.Where(k=>k.Value.Plant==19).Select(k=>k.Key).ToHashSet();
        d.Scope.SelectedIndex=1;Click(d.Improve);Ready();
        Check(wet.SetEquals(d.Output.Where(k=>k.Value.Plant==20).Select(k=>k.Key)),"Refine keeps springs");
        Check(crystals.SetEquals(d.Output.Where(k=>k.Value.Plant==19).Select(k=>k.Key)),"Refine keeps crystals");
        Check(!flowers.SetEquals(d.Output.Where(k=>k.Value.Plant is 21 or 22).Select(k=>k.Key)),"Refine rearranges blooms");
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Preview non-destructive");
        Click(d.ApplyButton);Pump(action);Wait();
        var applied=(int[,])w.OpenTiles.Clone();
        var over=(int[,])w.OpenUpper.Clone();
        Pump(w.UndoStep(true));Wait();Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo fen");
        Pump(w.UndoStep(false));Wait();Check(applied.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && over.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Redo fen");
        Check(w.Save(),"Save fen");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(applied.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()) && over.Cast<int>().SequenceEqual(reload.OpenUpper.Cast<int>()),"Reopen both layers");
        action=reload.ShapePaint();Wait();d=reload.Shapes;d.DarkCollection.SelectedIndex=1;d.Material.SelectedItem="Wilderness";d.Climate.SelectedIndex=11;d.Scope.SelectedIndex=1;Click(d.Improve);Ready();
        Check(d.Output.Count>0 && d.Output.Keys.All(p=>!wet.Contains(p) && !crystals.Contains(p)),"Saved blooms-only refinement");
        Check(d.WaveSample(0)!=d.WaveSample(4),"Animation survives reload");
        d.Close();Pump(action);Wait();reload.Close();
        void Again(string material)
        {
            action=w.ShapePaint();Wait();d=w.Shapes;d.DarkCollection.SelectedIndex=1;d.Material.SelectedItem=material;d.Shape.SelectedIndex=1;
        }
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);
            Click(d.ApplyButton);Pump(action);Wait();
        }
        Again("Blend biomes");d.RegionPicker.SelectedIndex=4;Stroke(0,0,29,29);
        Check(d.Output.Values.Any(m=>m.Terrain=="dark:pool" && m.Surface>0) &&
            d.Output.Values.Any(m=>m.Plant==19 && m.Tile!=m.Under),"Recolor below crystals and springs");
        Capture("sand-fen");d.Close();Pump(action);Wait();
        int field=w.MakeField("Contact tests",0,30,30,44);
        Pump(w.Open(Find(w.Maps,MapKind.Field,field)));Wait();
        Again("Lake");d.Shape.SelectedIndex=2;Stroke(2,2,12,12);Commit();
        Again("Cliff");Stroke(16,2,27,12);Commit();
        Again("Dirt path");d.Shape.SelectedIndex=0;d._size.Value=3;Stroke(1,16,27,20);Commit();
        Again("Grove");Stroke(1,21,27,29);Commit();
        Again("Blend biomes");d.RegionPicker.SelectedIndex=14;Stroke(0,0,29,29);
        foreach(string tag in new[]{"auto:lake","auto:cliff","auto:path","blend:decor"})
            Check(d.Output.Values.Any(m=>m.Terrain==tag && m.Biome==14),"Reground "+tag);
        var shoulders=new[]{new PixelPoint(6,15),new(3,18),new(9,19),new(12,16),new(19,17),new(25,18),new(16,20),new(22,21)};
        Check(shoulders.All(p=>d.Output.TryGetValue(p,out var m) && m.Detail>=0 && m.Biome==14 && m.Tile>=BookMap.OwnBase),"Eight transparent road corners on shale");
        Capture("contacts");Commit();
        Again("Biome brush");d.Species.SelectedIndex=16;Stroke(0,0,13,29);
        Check(d.Output.Values.Any(m=>m.Terrain=="auto:lake" && m.Biome==36),"Sand on existing banks");
        Check(shoulders.Where(p=>p.X<=13).All(p=>d.Output.TryGetValue(p,out var m) && m.Detail>=0 && m.Biome==36 &&
            d.GroundPixels(m.Detail).Zip(d.GroundPixels(w.OpenUpper[p.Y,p.X])).All(pair=>(pair.First==0)==(pair.Second==0))),"Road corner art survives sand");
        Capture("contacts-sand");Commit();
        Again("Grove");Stroke(0,13,24,15);
        Check(d.Output.Values.Any(m=>m.Biome>0 && m.Terrain=="wild:plant"),"New native scenery over existing terrain");
        d.Close();Pump(action);Wait();
        field=w.MakeField("Ramps",0,30,30,44);
        Pump(w.Open(Find(w.Maps,MapKind.Field,field)));Wait();
        Again("Hills & ramps");d.HillTool.SelectedIndex=0;Stroke(1,1,28,26);
        d.HillTool.SelectedIndex=MainWindow.OpenRamp;Stroke(13,18,16,28);
        var heights=d.Output.ToDictionary(k=>k.Key,v=>v.Value);
        Check(heights.Values.Any(m=>m.Ramp),"Ramp fixture");Commit();
        foreach(int k in new[]{19,20,21,22})
        {
            Again("Biome brush");d.Species.SelectedIndex=k;Stroke(0,0,29,29);
            Check(d.Output.Count>0 && d.Output.All(a=>!heights.TryGetValue(a.Key,out var h) ||
                k!=20 && !h.Ramp && (h.Surface==0 || k==19 && a.Value.Plant==24 && a.Value.Tile==h.Tile &&
                    a.Value.Surface==h.Surface && a.Value.Terrain=="auto:hill") &&
                h.HillBase==a.Value.HillBase && h.Rise==a.Value.Rise),"Respect ledges and ramps "+k);
            if(k==19)Commit();else {d.Close();Pump(action);Wait();}
        }
        Again("Wilderness");d.Climate.SelectedIndex=11;d.Scope.SelectedIndex=1;Click(d.Improve);Ready();
        Check(d.Output.Values.Any(m=>m.Rise>0) && d.Output.All(a=>!heights.TryGetValue(a.Key,out var h) ||
            !h.Ramp && h.Surface==0 && a.Value.HillBase==h.HillBase && a.Value.Rise==h.Rise),"Refine on plateaus");
        Capture("ramp");Commit();
        Check(w.Save(),"Save dark hillside");
        var hillCheck=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        hillCheck.Show();Pump(hillCheck.Ready);Pump(hillCheck.Open(Find(hillCheck.Maps,MapKind.Field,field)));Wait();
        var stored=hillCheck.DecorModel.Depth[$"{0x100000+field}/0/30/30"];
        Check(heights.All(pair=>{
            var m=stored[pair.Key.Y<<16|pair.Key.X];var h=pair.Value;
            return (h.Surface,h.Rise,h.HillBase,h.Ramp,h.Ivy)==(m.Surface,m.Rise,m.HillBase,m.Ramp,m.Ivy);
        }),"Saved rise, crossings, ivy and all 8px surface masks");
        hillCheck.Close();
        Again("Hills & ramps");d.HillTool.SelectedIndex=MainWindow.FlattenHill;Stroke(0,0,29,29);
        Check(d.Output.Values.All(m=>m.Rise==0 && (m.Tile==52 || m.Under==52)),"Flatten keeps original ground under plants");
        d.Close();Pump(action);Wait();

    }
}
