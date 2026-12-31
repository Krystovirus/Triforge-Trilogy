using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;

namespace Triforge.Editor
{
    internal static partial class SelfTest
    {
        // Run on a disposable existing project, or --brushfield for a small
        // synthetic saved hill. No source assets are changed by the harness.
        private static void HillEdgesTest(MainWindow w,string folder,string assets,Action<string> log)
        {
            void Check(bool ok,string label){log((ok?"PASS ":"FAIL ")+label);if(!ok)throw new Exception(label);}
            void Click(Button button)=>button.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));
            var node=Find(w.Maps,MapKind.Field,1);
            Check(node!=null,"Custom field available for edge repair");
            w.Select(node);Pump(w.Open(node));
            var edit=w.ShapePaint("Hills & ramps");Pump(Task.Delay(120));
            var d=w.Shapes;Pump(d.Pending);
            foreach(var probe in d.TestHillEdgeContinuity())
                Check(probe.Samples>0 && probe.Different==0,$"{probe.Label}: {probe.Samples} exposed pixels, {probe.Different} seams");
            Check(d.TestRampSurfacesStayOpen(),"Every ramp foot probe stays walkable through height transitions");
            if(!d.RebuildHills.IsEnabled)
            {
                void Draw(int tool,int x,int y,int a,int b)
                {
                    d.Shape.SelectedIndex=1;d.HillTool.SelectedIndex=tool;
                    d.CanvasMap.TestPress(new(x,y),false);d.CanvasMap.TestDrag(new(a,b));d.CanvasMap.TestRelease(new(a,b));Pump(d.Pending);
                }
                Draw(3,2,2,27,27);Draw(6,11,4,24,13);Draw(MainWindow.OpenRamp,10,9,14,17);
                Click(d.ApplyButton);Pump(edit);
                Check(w.Save(),"Saved the synthetic hill");
                edit=w.ShapePaint("Hills & ramps");Pump(Task.Delay(120));d=w.Shapes;Pump(d.Pending);
            }
            var before=w.DecorModel.ToJson();
            var events=w.BookModel.ToJson();
            var tiles=(int[,])w.OpenTiles.Clone();
            var depth=$"{0x100000+node.Id}/0/{tiles.GetLength(1)}/{tiles.GetLength(0)}";
            var marks=new Dictionary<int,DecorBook.Mark>(w.DecorModel.Depth[depth]);
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"edges-before.png"));
            Click(d.RebuildHills);Pump(d.Pending);
            Check(d.ApplyButton.IsEnabled && d.Output.Count>0,"Saved edges can be rebuilt in preview");
            Check(d.Output.All(k=>marks.TryGetValue(k.Key.X|(k.Key.Y<<16),out var old) &&
                k.Value.Rise==old.Rise && k.Value.Ramp==old.Ramp && k.Value.Trail==old.Trail && k.Value.HillBase==old.HillBase),
                "Repair keeps the saved heights, ramps, trails and original floor");
            Check(w.DecorModel.ToJson()==before && tiles.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Repair preview leaves the map unchanged");
            SavePng(d.CanvasMap.Bitmap,Path.Combine(folder,"edges-after.png"));
            Snap(d,Path.Combine(folder,"edge-repair-tool.png"));
            d.UndoMask();Pump(d.Pending);
            Check(d.Output.Count==0,"Local undo removes the repair preview");
            Click(d.RebuildHills);Pump(d.Pending);Click(d.ApplyButton);Pump(edit);
            var applied=w.DecorModel.ToJson();
            var repaired=(int[,])w.OpenTiles.Clone();
            Check(w.BookModel.ToJson()==events,"Repair preserves scene events");
            Pump(w.UndoStep(true));
            Check(w.DecorModel.ToJson()==before && tiles.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Undo restores all original edges");
            Pump(w.UndoStep(false));
            Check(w.DecorModel.ToJson()==applied && repaired.Cast<int>().SequenceEqual(w.OpenTiles.Cast<int>()),"Redo restores repaired edges");
            Check(w.Save(),"Saved repaired edges");
            var reopened=new MainWindow(new GameDataChoice("Repair test","",assets)){Width=1400,Height=860};
            reopened.Show();Pump(reopened.Ready);Pump(reopened.Open(Find(reopened.Maps,MapKind.Field,1)));
            Check(reopened.DecorModel.ToJson()==applied && repaired.Cast<int>().SequenceEqual(reopened.OpenTiles.Cast<int>()),"Repaired artwork and collision survive reopening");
            reopened.Close();
        }
    }
}

namespace Triforge.Editor.Views
{
    public sealed partial class MainWindow
    {
        internal sealed partial class ShapeWindow
        {
            // The same exposed pixel must draw identically from either side
            // of a stored tier boundary. This checks the actual pixel renderer.
            internal IEnumerable<(string Label,int Samples,int Different)> TestHillEdgeContinuity()
            {
                foreach(var (low,high) in new[]{(1,3),(2,5),(4,7)})
                foreach(bool crossing in new[]{false,true})
                foreach(bool inward in new[]{false,true})
                {
                    Hill At(int x,int y)=>x>=2 && x<=27 && y>=2 && y<=27?
                        new((inward?x>=11 || y<=13:x>=11 && y<=13)?high:low,crossing,0):default;
                    var layers=HillContours(At,high);
                    var ramps=new Contour((x,y)=>true,true);
                    PixelPoint p=inward?new(10,14):new(11,13);
                    var a=new HillTile();var b=new HillTile();var ground=FieldTile(52);
                    RenderHill(p,new(high,crossing,0),ground,a,layers,ramps,false,false);
                    RenderHill(p,new(low,crossing,0),ground,b,layers,ramps,false,false);
                    int samples=0,different=0;
                    for(int y=0;y<16;y++)for(int x=0;x<16;x++)
                    {
                        double distance=layers[high-1].Sample(p.X*16+x,p.Y*16+y).d;
                        if(inward?distance<4:distance>=0)continue;
                        samples++;if(a.Pixels[y*16+x]!=b.Pixels[y*16+x])different++;
                    }
                    yield return ($"{(crossing?"Ramp":"Cliff")} {low} to {high} {(inward?"inward":"outward")}",samples,different);
                }
            }

            internal bool TestRampSurfacesStayOpen()
            {
                Hill At(int x,int y)=>x>=2 && x<=27 && y>=2 && y<=27?new(x>=11 && y<=13?7:4,true,0):default;
                var layers=HillContours(At,7);var ramps=new Contour((x,y)=>true,true);
                for(int y=9;y<=17;y++)for(int x=9;x<=16;x++)
                {
                    var tile=new HillTile();RenderHill(new(x,y),At(x,y),FieldTile(52),tile,layers,ramps,false,false);
                    if(tile.Surface!=0)return false;
                }
                return true;
            }
        }
    }
}
