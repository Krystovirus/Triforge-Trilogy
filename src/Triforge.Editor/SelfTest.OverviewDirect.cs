using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void OverviewDirectTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        int count=0;void Check(bool ok,string title){log($"{(ok?"PASS":"FAIL")} Overview direct: {title}");if(!ok)throw new InvalidOperationException(title);count++;}
        void Done(Task t)=>Pump(t);void Settle()=>Pump(Task.Delay(65));
        int left=w.MakeField("Direct west",0,32,32,0x2c),right=w.MakeField("Direct east",0,24,30,0x35);
        w.PlaceMap(right,left,3);Done(w.Open(Find(w.Maps,MapKind.Field,left)));w.SetLayer(EditLayer.Lower);
        w.TestSetBrush(new[,]{{198,113}});w.SetTool(PaintTool.Pencil);w.MapGrid.TestPress(new(3,3),false);w.MapGrid.TestRelease(new(3,3));Settle();
        var beforeL=(int[,])w.FieldTilesNow(left).Clone();var beforeR=(int[,])w.FieldTilesNow(right).Clone();
        // Enter from Events, not lower Stamp: Overview has its own direct editing state.
        w.SetLayer(EditLayer.Events);w.ShowOverview();var o=w._overview;Done(o.Pending);Settle();
        var tools=o.GetVisualDescendants().OfType<WrapPanel>().Single(p=>p.Name=="OverviewDirectToolbar");
        Check(tools.IsEffectivelyVisible && tools.GetVisualDescendants().OfType<Button>().Any(b=>b.Name=="OverviewChooseTile"),"toolbar exposes original assets without opening Map");
        o.MoveMaps.IsChecked=false;Done(o.Pending);Settle();
        var a=o.View.World.Maps.Single(s=>s.Id==left);var b=o.View.World.Maps.Single(s=>s.Id==right);o.View.Select(a,false);
        Point WorldPoint(double x,double y)=>o.View.TranslatePoint(new(x*o.View.Scale+o.View.Offset.X,y*o.View.Scale+o.View.Offset.Y),w)!.Value;
        void Stroke(Point start,Point end)
        {
            w.MouseMove(start);w.MouseDown(start,MouseButton.Left);w.MouseMove(end,RawInputModifiers.LeftMouseButton);w.MouseUp(end,MouseButton.Left);Settle();
        }
        o.SampleWorldTiles.IsChecked=true;Stroke(WorldPoint(a.Box.Left+3.5,a.Box.Top+3.5),WorldPoint(a.Box.Left+4.5,a.Box.Top+3.5));Done(o.BrushPreview);
        Check(o.StampTiles.IsChecked==true && o.DirectMode==1,"drag sample switches directly to Stamp tool");
        o.TileScope.SelectedIndex=1;int journal=w.JournalAt;
        var edge=WorldPoint(a.Box.Right-.5,a.Box.Top+8.5);Stroke(edge,edge);Done(o.TileCommit);Settle();
        Check(w.JournalAt==journal+1 && BookMap.GameTile(w.FieldTilesNow(left)[8,31])==198 && BookMap.GameTile(w.FieldTilesNow(right)[8,0])==113,"one real stamp crosses border with sampled tile artwork");
        Check(BookMap.KeptLook(w.FieldTilesNow(right)[8,0])==0x2c,"sampled tile retains its original look in a differently-sized map with a different graphics bank");
        Snap(w,Path.Combine(folder,"overview-direct-stamp.png"));
        Done(o.History(true));Done(o.Pending);Check(w.FieldTilesNow(left).Cast<int>().SequenceEqual(beforeL.Cast<int>()) && w.FieldTilesNow(right).Cast<int>().SequenceEqual(beforeR.Cast<int>()),"undo restores both maps exactly");
        Done(o.History(false));Done(o.Pending);Check(BookMap.GameTile(w.FieldTilesNow(right)[8,0])==113,"redo restores cross-map artwork");
        a=o.View.World.Maps.Single(s=>s.Id==left);b=o.View.World.Maps.Single(s=>s.Id==right);o.View.Select(b,false);o.TileScope.SelectedIndex=0;o.EraseWorldTiles.IsChecked=true;Settle();
        var erase=WorldPoint(b.Box.Left+.5,b.Box.Top+8.5);Stroke(erase,erase);Done(o.TileCommit);Snap(w,Path.Combine(folder,"overview-direct-erase.png"));
        Check(BookMap.GameTile(w.FieldTilesNow(right)[8,0])==BookMap.GameTile(beforeR[8,0]), $"erase uses destination map's own ordinary ground (got {w.FieldTilesNow(right)[8,0]}, expected {beforeR[8,0]}, mode {o.DirectMode})");
        var choose=tools.GetVisualDescendants().OfType<Button>().Single(c=>c.Name=="OverviewChooseTile");choose.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Settle();
        var library=o.WorldTileLibrary;Check(library!=null,"original asset library opens within Overview");Done(library.Pending);
        library.Source.SelectedIndex=0x2c+1;library.Category.SelectedIndex=2;library.Search.Text="00C6";Done(library.Pending);
        Check(library.Shown.Count==1,"library searches original tile ID and look");Done(library.Choose(library.Shown[0]));Settle();Done(o.BrushPreview);
        Check(o.DirectMode==1 && w._overview==o,"tile choice returns to world Stamp, without opening Map");
        o.MoveMaps.IsChecked=true;Done(o.Pending);Check(!o.DirectTileMode&&o.View.Moving,"Move maps exits all direct tile modes");
        var finalLeft=(int[,])w.FieldTilesNow(left).Clone();var finalRight=(int[,])w.FieldTilesNow(right).Clone();
        Check(w.Save(),"direct overview edits save normally");w.ShowEditor();
        var reopen=new MainWindow(new GameDataChoice("Overview reopen","",assets));reopen.Show();Done(reopen.Ready);
        try{Done(reopen.Open(Find(reopen.Maps,MapKind.Field,left)));Done(reopen.Open(Find(reopen.Maps,MapKind.Field,right)));Check(reopen.FieldTilesNow(left).Cast<int>().SequenceEqual(finalLeft.Cast<int>())&&reopen.FieldTilesNow(right).Cast<int>().SequenceEqual(finalRight.Cast<int>()),"both maps retain their exact edited tiles after reopening the saved project");}finally{reopen.Close();}
        log($"Overview direct: {count} checks passed");
    }
}
