using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using Triforge.Editor.Views;
using Triforge.Editor.Engine;
using MW=Triforge.Editor.Views.MainWindow;
namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void ConstructionKitTest(MW w,string folder,string assets,Action<string> log)
    {
        void Check(bool ok,string title){log((ok?"PASS ":"FAIL ")+title);if(!ok)throw new Exception(title);}
        void Wait()=>Pump(Task.Delay(120));
        void Drag(MW editor,int x,int y,int x2,int y2){var m=editor.MapGrid;m.TestPress(new(x,y),false);m.TestDrag(new(x2,y2));m.TestRelease(new(x2,y2));Wait();}
        void Click(MW editor,string name)
        {
            var b=editor.GetVisualDescendants().OfType<Button>().FirstOrDefault(b=>b.Name==name);
            Check(b!=null && b.IsEnabled,"Visible enabled action: "+name);b.RaiseEvent(new RoutedEventArgs(Button.ClickEvent));Wait();
        }
        void Select(MW editor,int x,int y,int r,int b){editor.SetTool(PaintTool.Select);editor.ShowTab(SideTab.Edit);Drag(editor,x,y,r,b);}
        var ground=(int[,])w.OpenTiles.Clone();int tileCount=w.TilesModel.Count;
        var sample=w.TestKitSample(false);var box=w.TestKitSample(true);w.TestStampBrush(sample);
        Select(w,2,3,7,3);Click(w,"KitPlace");Check(w.TestKitBounds is { Width:6,Height:1 },"Native end-cap span is an editable piece");
        Check(w.OpenTiles[3,2]==sample[0,0] && w.OpenTiles[3,7]==sample[0,2] && Enumerable.Range(3,4).All(x=>w.OpenTiles[3,x]==sample[0,1]),"Native endcaps and repeated middle preserved");
        Select(w,2,6,7,6);Click(w,"KitPlace");Check(w.TestKitBounds is { Width:6,Y:6 },"Adjacent span has an independent construction identity");
        w.SetTool(PaintTool.Pencil);w.TestStampBrush(new int[,]{{sample.Cast<int>().First(x=>x!=ground[3,11])}});Drag(w,11,3,11,3);int manual=w.OpenTiles[3,11];log($"Manual tile {manual}, baseline {ground[3,11]}, typical ground {w.TestKitGround}");Check(manual!=w.TestKitGround,"Manual art is distinct from open ground");
        Select(w,3,3,3,3);Check(w.TestKitBounds is { Width:6,Y:3 },"Click any tile chooses the complete first piece");
        Drag(w,7,3,10,3);Check(w.TestKitBounds is { Width:9,Y:3 },"Drag the existing right handle to resize the span");
        Check(w.OpenTiles[3,10]==sample[0,2] && w.OpenTiles[3,11]==manual && w.OpenTiles[6,7]==sample[0,2],"Resize keeps endcap, nearby manual tile and parallel piece");
        Drag(w,10,3,11,3);log($"After refused resize: {w.TestKitBounds}, manual tile {w.OpenTiles[3,11]}, status {w.TestKitStatus}");Check(w.TestKitBounds is { Width:9 } && w.OpenTiles[3,11]==manual,"Expansion onto neighboring manual art is refused");
        w.FitMap();Wait();Snap(w,Path.Combine(folder,"construction-span.png"));
        Pump(w.UndoStep(true));Select(w,3,3,3,3);Check(w.TestKitBounds is { Width:6 },"Undo resize returns original piece");
        Pump(w.UndoStep(false));Select(w,3,3,3,3);Check(w.TestKitBounds is { Width:9 },"Redo restores resized piece");
        Drag(w,10,3,5,3);Check(w.TestKitBounds is { Width:4 } && Enumerable.Range(6,5).All(x=>w.OpenTiles[3,x]==ground[3,x]),"Shrinking restores the exact original underlay");
        w.TestStampBrush(box);Select(w,5,19,10,24);Click(w,"KitPlace");Check(w.TestKitBounds is {Width:6,Height:6},"3x3 sample creates a stretchable rectangular footprint");
        Drag(w,10,24,12,25);Check(w.TestKitBounds is {Width:8,Height:7},"Drag corner handle to resize both axes");
        Check(w.OpenTiles[25,12]==box[2,2] && w.OpenTiles[21,10]==box[1,1],"Corners and repeated center are native tile references");
        w.FitMap();Wait();Snap(w,Path.Combine(folder,"construction-rectangle.png"));
        Check(w.TilesModel.Count==tileCount,"Construction generates no additional game tile artwork");
        Check(w.Save(),"Save construction geometry and native tiles");
        var saved=w.DecorModel.ToJson();var tiles=(int[,])w.OpenTiles.Clone();
        var reload=new MW(new GameDataChoice("Construction test","",assets)){Width=1400,Height=860};reload.Show();Pump(reload.Ready);Pump(reload.Open(reload.OpenNode));Wait();
        Check(reload.DecorModel.ToJson()==saved && tiles.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()),"Save and reopen preserves all piece ownership and tile appearance");
        Select(reload,6,20,6,20);Check(reload.TestKitBounds is {Width:8,Height:7},"Reopen and select the resized building");
        Click(reload,"KitDetach");Check(reload.TestKitBounds==null && tiles.Cast<int>().SequenceEqual(reload.OpenTiles.Cast<int>()),"Detach leaves drawn artwork untouched");
        Select(reload,3,3,3,3);Click(reload,"KitRemove");Check(Enumerable.Range(2,4).All(x=>reload.OpenTiles[3,x]==ground[3,x]) && reload.OpenTiles[6,7]==sample[0,2] && reload.OpenTiles[3,11]==manual,"Remove restores underlay and retains parallel piece and manual tile");
        reload.Close();
    }
}
