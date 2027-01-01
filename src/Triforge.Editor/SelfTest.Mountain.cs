using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
using MW=Triforge.Editor.Views.MainWindow;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void MountainSculptTest(MW w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
        void Click(Button b)=>b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
        w.DecorModel.Depth.Clear();
        var original=(int[,])w.OpenTiles.Clone();
        int width=original.GetLength(1),height=original.GetLength(0);
        int edge=height-1,cx=width/2;
        w.FitMap();Click(w.PaintMode);var d=w.Shapes;
        d.Material.SelectedItem="Hills & ramps";d.Shape.SelectedIndex=1;Pump(d.SamplesReady);Pump(d.Pending);
        void Draw(int tool,int l,int t,int r,int b)
        {
            d.HillTool.SelectedIndex=tool;w.MapGrid.TestPress(new(l,t),false);
            w.MapGrid.TestDrag(new(r,b));w.MapGrid.TestRelease(new(r,b));Pump(d.Pending);
        }
        Check(d.ContinueEdges.IsChecked==true,"Open cliff edges enabled by default");
        d.ContinueEdges.IsChecked=false;Draw(3,2,2,width-3,edge);
        var point=new PixelPoint(cx,edge);
        Check(d.Output[point].Rise==4 && d.Output[point].Surface>0,"Conventional plateau closes at map border");
        SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"closed-edge.png"));
        Draw(MW.ContinueHillEdge,2,edge,width-3,edge);
        Check(d.Output[point].OpenHillEdge && d.Output[point].Surface==0,"Open cliff continues past map boundary with walkable high ground");
        SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"open-edge.png"));
        Draw(1,cx-4,6,cx-2,11);
        Draw(MW.RaiseHill,cx-4,6,cx+2,11);
        Check(d.Output[new(cx-3,7)].Rise==3 && d.Output[new(cx+1,7)].Rise==5,"Raise stroke increases unlike heights without equalizing them");
        Draw(MW.LowerHill,cx-4,6,cx+2,11);
        Check(d.Output[new(cx-3,7)].Rise==2 && d.Output[new(cx+1,7)].Rise==4,"Lower stroke restores relative height difference");
        Draw(MW.CloseHillEdge,2,edge,width-3,edge);
        Check(!d.Output[point].OpenHillEdge && d.Output[point].Surface>0,"Close edge restores wall");
        d.UndoMask();Pump(d.Pending);
        Check(d.Output[point].OpenHillEdge && d.Output[point].Surface==0,"Undo restores open edge");
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Preview leaves source tiles untouched");
        Click(d.ApplyButton);Pump(w.PaintCommit);
        Check(w.Save(),"Save sculpted terrain");
        var model=w.DecorModel.ToJson();var applied=(int[,])w.OpenTiles.Clone();
        var reload=new MW(new GameDataChoice("Mountain test","",assets)){Width=1400,Height=860};
        reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));
        Check(reload.DecorModel.ToJson()==model && applied.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()),"Open cliff and height marks persist after reopen");
        var edit=reload.ShapePaint("Hills & ramps");Pump(Task.Delay(120));var r=reload.Shapes;Pump(r.Pending);Click(r.RebuildHills);Pump(r.Pending);
        var key=$"{0x100000+reload.OpenNode.Id}/0/{width}/{height}";
        var stored=reload.DecorModel.Depth[key][point.X|(point.Y<<16)];
        var rebuilt=r.Output.GetValueOrDefault(point,stored);
        Check(rebuilt.OpenHillEdge && rebuilt.Surface==0,"Rebuild retains open edge instead of closing cliff");
        r.Close();Pump(edit);reload.Close();
        Pump(w.UndoStep(true));
        Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo restores field before sculpting");
        w.OpenGenerator();d=w.Shapes;Pump(d.Pending);
        d.Climate.SelectedIndex=5;d.WildSeed.Value=4077;d.Sliders["Hill frequency"].Value=100;d.Sliders["Height"].Value=7;
        foreach(string name in new[]{"Connections","Lake size","Rivers","Cliffs","Tree density","Rocks","Ramps"})d.Sliders[name].Value=0;
        d.Sliders["Open cliff edges"].Value=0;d.Sliders["Mountain ridges"].Value=0;Pump(d.Pending);
        var normal=d.Output.Where(x=>x.Value.Rise>0).ToDictionary(x=>x.Key,x=>x.Value.Rise);
        Check(normal.Count>0 && d.Output.Values.All(m=>!m.OpenHillEdge),"Zero mountain ridges retains closed hill generation");
        SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"generated-old.png"));
        d.Sliders["Open cliff edges"].Value=1;d.Sliders["Mountain ridges"].Value=100;Pump(d.Pending);
        var mountain=d.Output.Where(x=>x.Value.Rise>0).ToDictionary(x=>x.Key,x=>x.Value.Rise);
        Check(mountain.Count>0 && mountain.Any(x=>normal.GetValueOrDefault(x.Key)!=x.Value),"Mountain control changes the actual height field");
        Check(mountain.Values.Distinct().Count()>=3,"Mountain profile contains multiple height tiers");
        Check(d.Output.Values.Any(m=>m.OpenHillEdge),"Mountain generator continues at raised map edges");
        SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"generated-mountain.png"));
        Snap(w,Path.Combine(folder,"mountain-controls.png"));
        w.FinishGenerator(false);Check(original.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Cancel leaves original field unchanged");
    }
}
