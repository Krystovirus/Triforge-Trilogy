using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void FallsTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Wait()=>Pump(Task.Delay(110));
        w.DecorModel.Depth.Clear();
        Task action=null;MainWindow.ShapeWindow d=null;
        void Open(string style="Waterfalls",int mode=0)
        {
            action=w.ShapePaint();Wait();d=w.Shapes;d.DarkCollection.SelectedIndex=1;d.Material.SelectedItem=style;
            d.FallTool.SelectedIndex=mode;d._size.Value=1;Pump(d.Pending);
        }
        void Draw(int x,int y,int a,int b,int shape=1)
        {
            d.Shape.SelectedIndex=shape;d.CanvasMap.TestPress(new(x,y),false);
            d.CanvasMap.TestDrag(new(a,b));d.CanvasMap.TestRelease(new(a,b));Pump(d.Pending);
        }
        void Commit()
        {
            Check(d.ApplyButton.IsEnabled,"Apply "+d.Style);
            d.ApplyButton.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Pump(action);Wait();
        }
        void Cancel(){d.Close();Pump(action);Wait();}
        void SnapAs(string name){Wait();Snap(d,Path.Combine(folder,name+".png"));}
        Open();Draw(1,1,27,25);Check(!d.ApplyButton.IsEnabled && d.Extra.Count==0,"No floating falls on flat ground");Cancel();
        Open("Cliff");Draw(3,4,23,14);Commit();
        Open();Draw(9,13,12,14);SnapAs("legacy");
        Check(d.Output.Count>0 && d.Output.Values.All(m=>m.Terrain=="auto:cliff" && m.Cascade!=null),"Original cliff brush supports waterfalls");Cancel();
        Pump(w.UndoStep(true));Wait();
        Open("Blend biomes");d.RegionPicker.SelectedIndex=6;Draw(0,0,15,29);
        d.RegionPicker.SelectedIndex=14;Draw(16,0,29,29);Commit();
        Open("Hills & ramps");d.HillTool.SelectedIndex=2;Draw(1,2,28,15);
        d.HillTool.SelectedIndex=MainWindow.OpenRamp;Draw(13,12,16,17);Commit();
        Open("Lake");Draw(2,16,12,24);Commit();
        Open("Biome brush");d.Species.SelectedIndex=20;Draw(17,16,27,24);Commit();
        Open("Biome brush");d.Species.SelectedIndex=5;Draw(6,6,13,11);Commit();
        Open("Biome brush");d.Species.SelectedIndex=19;Draw(17,8,22,11);Commit();
        var before=(int[,])w.OpenUpper.Clone();var lower=(int[,])w.OpenTiles.Clone();
        var marks=w.DecorModel.ToJson();
        Open();Draw(13,15,16,15);Check(!d.ApplyButton.IsEnabled,"No cascade on a ramp");Cancel();
        Open("Waterfalls",2);Draw(7,14,7,14);
        Check(d.Output.Count>0 && d.Output.Values.All(m=>m.Cascade is {Magenta:true,Width:16}),"One-tile magenta override");Cancel();
        Open("Waterfalls",1);Draw(20,15,22,15);
        Check(d.Output.Count>0 && d.Output.Values.All(m=>m.Cascade is {Magenta:false}),"Blue override above a spring");Cancel();
        Open();Draw(8,15,11,15);Draw(18,15,21,15);
        var spans=d.Output.ToDictionary(k=>k.Key,k=>k.Value);
        SnapAs("both");
        log("LAB "+string.Join("; ",spans.Values.Select(m=>m.Cascade).DistinctBy(f=>f.Left).Select(f=>$"{f.Left} width {f.Width} lip {f.Lip} foot {f.Foot} magenta {f.Magenta}")));
        Check(spans.Values.Any(m=>m.Cascade is {Magenta:true} && m.Terrain=="dark:pool") &&
            spans.Values.Any(m=>m.Cascade is {Magenta:false} && m.Terrain=="auto:lake"),"Auto matches lake and spectral pool");
        Check(spans.Values.All(m=>m.Cascade.Width==64 && m.Cascade.Foot-m.Cascade.Lip>40),"Four-wide continuous summit drops");
        Check(spans.All(k=>k.Value.Tile==lower[k.Key.Y,k.Key.X] && k.Value.Cascade.Previous==before[k.Key.Y,k.Key.X]),
            "Lower terrain unchanged and original overlays remembered");
        Check(d.Output.Keys.All(p=>d.Canopy.ContainsKey(p)),"Every fall cell owns a visible layer");
        Check(Enumerable.Range(0,8).Select(d.WaveSample).Distinct().Count()==8,"Eight visible animation phases");
        void Frames(string prefix)
        {
            for(int f=0;f<8;f++)
            {
                d.TickShore(f);Snap(d,Path.Combine(folder,prefix+f+".png"));
                foreach(bool magenta in new[]{false,true})
                {
                    var body=d._lights.Where(cell=>spans.TryGetValue(new(cell.X/16,cell.Y/16),out var m) &&
                        m.Cascade.Magenta==magenta && cell.Y/16==14).ToArray();
                    Check(body.Length==4 && body.All(cell=>!cell.Strip.AsSpan(f*256,256).SequenceEqual(cell.Strip.AsSpan(((f+1)%8)*256,256))),
                        $"Every ribbon moves {prefix} {magenta} frame {f}");
                }
            }
        }
        Frames("frame");Commit();
        var applied=(int[,])w.OpenUpper.Clone();var saved=w.DecorModel.ToJson();
        Check(lower.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Applied falls preserve solid and wet tiles");
        Pump(w.UndoStep(true));Wait();Check(w.DecorModel.ToJson()==marks && before.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Undo restores every original pixel");
        Pump(w.UndoStep(false));Wait();Check(w.DecorModel.ToJson()==saved && applied.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),"Redo restores both falls");
        Open();Draw(9,15,10,15);Check(!d.ApplyButton.IsEnabled,"No stacking on saved falls");Cancel();
        foreach(var layer in new[]{EditLayer.Upper,EditLayer.Lower})
        {
            w.SetLayer(layer);w.SetTool(PaintTool.Pencil);w.TestSetBrush(new[,]{{52}});
            w.MapGrid.TestPress(new(10,14),false);w.MapGrid.TestRelease(new(10,14));Wait();
            Check(lower.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()) && applied.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()),
                "Protect complete fall from pencil on "+layer);
        }
        Open("Wilderness");Check(!spans.Keys.Any(p=>d.Output.ContainsKey(p) || d.Canopy.ContainsKey(p)),"Refine protects curtains");Cancel();
        w.OpenGenerator();d=w.Shapes;d.OverwriteHeight.IsChecked=d.OverwriteTerrain.IsChecked=true;Pump(d.Pending);
        Check(!spans.Keys.Any(p=>d.Output.ContainsKey(p) || d.Canopy.ContainsKey(p)) &&
            !d.Output.ContainsKey(new(8,9)) && !d.Output.ContainsKey(new(8,19)) && !d.Output.ContainsKey(new(21,19)),
            "Overwrites keep the waterfall ledges and both receiving pools");
        w.FinishGenerator(false);Wait();
        Open("Polish field");Check(!spans.Keys.Any(p=>d.Output.ContainsKey(p) || d.Canopy.ContainsKey(p)),"Polish protects curtains");Cancel();
        Check(w.Save(),"Save waterfalls");
        var reload=new MainWindow(new GameDataChoice("Test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(saved==reload.DecorModel.ToJson() && applied.Cast<int>().SequenceEqual(reload.OpenUpper.Cast<int>()),"Waterfall spans survive reload");
        w=reload;Open("Waterfalls",3);Frames("reopened");
        Draw(10,14,10,14);Check(d.Output.Count==spans.Values.Count(m=>!m.Cascade.Magenta) && d.Output.Values.All(m=>m.Cascade==null),"Lift only the touched fall");
        Draw(21,16,21,16);Commit();
        Check(w.DecorModel.ToJson()==marks && before.Cast<int>().SequenceEqual(w.OpenUpper.Cast<int>()) &&
            lower.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Lift both and recover exact cliff and lake art, masks and metadata");
        reload.Close();
    }
}
