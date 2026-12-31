using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void RoutingTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string name){log((ok?"PASS ":"FAIL ")+name);if(!ok)throw new Exception(name);}
        void Wait()=>Pump(Task.Delay(95));
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        w.DecorModel.Depth.Clear();
        MainWindow.ShapeWindow d=null;
        void Ready(){Pump(d.Pending);log($"Preview {d.Output.Count} cells, {d.RouteSummary}");}
        void Studio(){w.OpenGenerator();d=w.Shapes;Ready();}
        void Close(){w.FinishGenerator(false);Wait();}
        void Image(string name){Wait();Snap(w,Path.Combine(folder,name+".png"));}
        void Draw(string style,int x,int y,int a,int b,int mode=0)
        {
            var task=w.ShapePaint(style);Wait();d=w.Shapes;d.Shape.SelectedIndex=1;
            if(style=="Hills & ramps")d.HillTool.SelectedIndex=mode;
            d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(a,b));d.CanvasMap.TestRelease(new(a,b));Pump(d.Pending);
            Check(d.ApplyButton.IsEnabled,"Draw "+style);
            Click(d.ApplyButton);Pump(task);Wait();
        }
        void Quiet()
        {
            foreach(string key in new[]{"Hill frequency","Cliffs","Lake size","Rivers","Tree density","Flowers","Underbrush","Rocks","Crystals","Vines","Bare ground"})
                d.Sliders[key].Value=0;
            d.Sliders["Connections"].Value=2;
        }
        void Spans()
        {
            var groups=d.Output.Where(k=>k.Value.Crossing!=null).GroupBy(k=>(k.Value.Crossing.X,k.Value.Crossing.Y));
            foreach(var g in groups)
            {
                var c=g.First().Value.Crossing;
                Check(g.Count()==c.W*c.H && Math.Min(c.W,c.H)==3 && Math.Max(c.W,c.H)>=5 &&
                    g.All(k=>k.Value.Crossing.Art==d.Canopy[k.Key] && k.Value.Cascade==null &&
                        k.Value.Stamp==null && !k.Value.Ramp),"Complete "+(c.Tunnel?"tunnel":"bridge")+" "+c);
            }
            Check(d.Output.Where(k=>k.Value.Cascade!=null).All(k=>k.Value.Cascade.Art==d.Canopy[k.Key] &&
                k.Value.Crossing==null && !k.Value.Ramp),"Falls clear of landings");
        }
        Studio();Check(d.AutoLinks.IsChecked==true && d.AutoFalls.IsChecked==true && d.SpanSaved.IsChecked!=true,"Safe route defaults");
        int isolated=0,bridges=0,tunnels=0,falls=0,all=0;
        for(int i=0;i<24;i++)
        {
            d.Climate.SelectedIndex=i%12;d.WildSeed.Value=4131+37*i;
            d.Sliders["Rivers"].Value=i%3==0?40:0;d.Sliders["Hill frequency"].Value=52+i%4*9;
            d.Sliders["Connections"].Value=2;d.Sliders["Height"].Value=3;
            Ready();Check(d.ApplyButton.IsEnabled && d.OpenRegions>0,"Generated "+i+" "+d.GeneratorStatus.Text);
            Spans();
            bool bridge=d.Output.Values.Any(m=>m.Crossing is {Tunnel:false});
            bool tunnel=d.Output.Values.Any(m=>m.Crossing is {Tunnel:true});
            bool fall=d.Output.Values.Any(m=>m.Cascade!=null);
            if(bridge)bridges++;if(tunnel)tunnels++;if(fall)falls++;
            if(bridge && tunnel && fall && all++<3)Image("combined-"+i);
            if(d.OpenRegions!=1){isolated++;Image("gap-"+i);}
        }
        log($"Access 24 maps, {isolated} disconnected, {bridges} bridges, {tunnels} tunnels, {falls} falls, {all} combined");
        Check(bridges>0 && tunnels>0 && falls>0,"All mechanisms appear naturally");
        Check(isolated==0,"All 24 reference fields remain connected after scenery");
        d.AutoLinks.IsChecked=d.AutoFalls.IsChecked=false;Ready();
        Check(d.Output.Values.All(m=>m.Cascade==null && m.Crossing==null),"Switch off structures");
        Close();
        Draw("Lake",8,0,11,29);
        Draw("Hills & ramps",18,0,23,29);
        Draw("Hills & ramps",20,20,24,22,MainWindow.OpenRamp);
        Draw("Hills & ramps",1,16,6,21);
        Draw("Hills & ramps",3,15,4,18,MainWindow.OpenRamp);
        Draw("Lake",1,22,6,27);
        Draw("Dirt path",0,7,7,9);
        Draw("Dirt path",12,7,17,9);
        Draw("Dirt path",24,7,29,9);
        var saved=w.DecorModel.ToJson();
        var lower=(int[,])w.OpenTiles.Clone();var upper=(int[,])w.OpenUpper.Clone();
        bool Same(int[,] a,int[,] b)=>a.Cast<int>().SequenceEqual(b.Cast<int>());
        Studio();Quiet();Ready();
        Check(!d.Output.Values.Any(m=>m.Crossing!=null || m.Cascade!=null),"No unrequested overlays on saved terrain");
        d.SpanSaved.IsChecked=true;Ready();Image("cross-country");
        Spans();
        Check(d.Output.Values.Any(m=>m.Crossing is {Tunnel:false,Vertical:false} && m.Terrain=="auto:lake"),"River crossing");
        Check(d.Output.Values.Any(m=>m.Crossing is {Tunnel:true,Vertical:false} && m.Rise>0),"Tunnel through ridge");
        Check(d.Output.Values.Where(m=>m.Crossing!=null).All(m=>m.Crossing.Y==7),"Both lanes align with the centre of the saved road");
        Check(d.Output.Values.Any(m=>m.Cascade!=null && m.Terrain=="auto:lake"),"Waterfall into the pool");
        var result=d.Output.Where(k=>k.Value.Crossing!=null || k.Value.Cascade!=null).ToDictionary(k=>k.Key,k=>(k.Value.Crossing,k.Value.Cascade));
        d.ShowSlopes.IsChecked=true;Ready();d.ShowSlopes.IsChecked=false;Ready();
        Check(result.All(k=>d.Output.TryGetValue(k.Key,out var m) && k.Value==(m.Crossing,m.Cascade)),"Overlay replay identical");
        Check(w.DecorModel.ToJson()==saved && Same(lower,w.OpenTiles) && Same(upper,w.OpenUpper),"Preview isolated");
        Close();
        var task=w.ShapePaint("Wilderness");Wait();d=w.Shapes;
        d.AutoLinks.IsChecked=d.SpanSaved.IsChecked=d.AutoFalls.IsChecked=true;Ready();
        Check(d.Output.Values.Any(m=>m.Crossing!=null),"Wilderness routes");
        d._drawnArea.IsChecked=true;d.Shape.SelectedIndex=1;
        d.CanvasMap.TestPress(new(1,2),false);d.CanvasMap.TestDrag(new(14,14));d.CanvasMap.TestRelease(new(14,14));Ready();
        Check(d.Output.Keys.Concat(d.Canopy.Keys).All(p=>p.X is >=1 and <=14 && p.Y is >=2 and <=14),"Wilderness respects the drawn boundary");
        d.Close();Pump(task);Wait();
        Studio();Quiet();d.SpanSaved.IsChecked=true;Ready();Click(d.ApplyButton);Pump(w.GeneratorCommit);Wait();
        var placed=w.DecorModel.ToJson();var art=(int[,])w.OpenUpper.Clone();
        Check(saved!=placed && !Same(upper,art),"New spans in both layers");
        Pump(w.UndoStep(true));Wait();
        Check(w.DecorModel.ToJson()==saved && Same(lower,w.OpenTiles) && Same(upper,w.OpenUpper),"Undo restores slopes and water");
        Pump(w.UndoStep(false));Wait();
        Check(w.DecorModel.ToJson()==placed && Same(art,w.OpenUpper),"Redo restores passages");
        Check(w.Save(),"Save field");
        var again=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        again.Show();Pump(again.Ready);Pump(again.Open(again.OpenNode));Wait();
        Check(again.DecorModel.ToJson()==placed && Same(again.OpenUpper,art),"Reopen crossings and falls");
        again.Close();
        var roofs=result.Where(k=>k.Value.Crossing is {Tunnel:true}).Select(k=>k.Key).ToArray();
        w.TestKey(Avalonia.Input.Key.T);Wait();d=w.Shapes;
        d.Material.SelectedItem="Blend biomes";d.Shape.SelectedIndex=1;
        w.MapGrid.TestPress(new(15,3),false);w.MapGrid.TestDrag(new(27,14));Ready();
        Image("live-tunnel-biome");
        var roof=roofs.Where(p=>p.X>=18 && p.X<=23).ToArray();
        Check(roof.Length==18 && roof.All(p=>d.Output.TryGetValue(p,out var m) && m.Biome==2 && m.Rise>0 &&
            m.Crossing is {Tunnel:true} && m.Crossing with {Art=result[p].Crossing.Art}==result[p].Crossing),
            "Live mountain blend covers all three lanes of generated tunnel");
        Check(Same(art,w.OpenUpper) && w.DecorModel.ToJson()==placed,"Live blend leaves saved tunnel alone");
        w.MapGrid.TestRelease(new(27,14));Ready();Click(d.ApplyButton);Pump(w.PaintCommit);Wait();
        var blended=w.DecorModel.ToJson();
        Check(blended!=placed && roof.All(p=>w.OpenTiles[p.Y,p.X]!=lower[p.Y,p.X]),"Apply generated tunnel biome");
        Pump(w.UndoStep(true));Wait();
        Check(w.DecorModel.ToJson()==placed && Same(art,w.OpenUpper),"Undo restores original generated tunnel");
        Pump(w.UndoStep(false));Wait();
        Check(w.DecorModel.ToJson()==blended && w.Save(),"Redo and save tunnel biome");
        var reopened=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(reopened.OpenNode));Wait();
        Check(reopened.DecorModel.ToJson()==blended && Same(reopened.OpenUpper,w.OpenUpper),"Reopen recolored tunnel with both mouths");
        reopened.Close();
    }
}
