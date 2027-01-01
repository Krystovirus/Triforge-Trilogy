using Avalonia;
using Avalonia.Controls;
using Avalonia.Headless;
using Avalonia.Input;
using Avalonia.VisualTree;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void FullNeighborTest(MainWindow w,string folder,string assets,Action<string> log)
    {
        int checks=0;
        void Check(bool ok,string what){log((ok?"PASS ":"FAIL ")+what);if(!ok)throw new InvalidOperationException(what);checks++;}
        void Done(Task task){Pump(task);if(!task.IsCompletedSuccessfully)throw new InvalidOperationException("task not complete",task.Exception);}
        void Wait(MainWindow window){for(int i=0;i<800;i++){Pump(Task.Delay(15));if(window.BesideList.Count>0&&window.BesideStrips==window.BesideList.Count)break;}Pump(Task.Delay(60));}
        void Open(MainWindow window,MapKind kind,int id){Done(window.Open(Find(window.Maps,kind,id)));window.SetLayer(EditLayer.Lower);window.SetTool(PaintTool.Select);Pump(Task.Delay(50));}
        Open(w,MapKind.Area,0x18);
        w.TestFullBesideView();Wait(w);
        var native=w.BesideList.ToArray();Check(native.Length>6&&native.Select(p=>p.Area).Distinct().Count()==native.Length&&native.All(p=>p.At.Width==(MapCatalog.IsLarge(p.Area)?1024:512)&&p.At.Height==p.At.Width),"native adjacent and diagonal maps drawn once at their real dimensions");
        var m=w.TestNeighborMargins;int activeWidth=w.OpenPicture.Picture.Width,activeHeight=w.OpenPicture.Picture.Height;
        log($"Native images={w.BesideStrips}/{native.Length}, margins={m}");
        Check(w.BesideStrips==native.Length&&m==(Math.Max(0,-native.Min(p=>p.At.X)),Math.Max(0,-native.Min(p=>p.At.Y)),Math.Max(0,native.Max(p=>p.At.Right)-activeWidth),Math.Max(0,native.Max(p=>p.At.Bottom)-activeHeight)),"full native view padded for all existing neighboring areas (including world-edge cases)");
        w.TestKey(Avalonia.Input.Key.Tab);Pump(Task.Delay(80));w.FitMap();Wait(w);Snap(w,Path.Combine(folder,"full-native-neighborhood-focus.png"));
        w.TestKey(Avalonia.Input.Key.Tab);Pump(Task.Delay(80));w.FitMap();Wait(w);Snap(w,Path.Combine(folder,"full-native-neighborhood.png"));
        var img=w.GetVisualDescendants().OfType<Image>().First(x=>x.Name=="NeighborMapImage"&&x.Tag is int area&&area==0x10);
        var pt=img.TranslatePoint(new Point(img.Bounds.Width/2,img.Bounds.Height/2),w)??throw new InvalidOperationException("neighbor not laid out");
        w.MouseMove(pt);w.MouseDown(pt,MouseButton.Left);w.MouseUp(pt,MouseButton.Left);
        for(int i=0;i<200&&w.OpenId!=0x10;i++)Pump(Task.Delay(10));
        Check(w.OpenId==0x10,"real click on full neighbor opens that map");
        Wait(w);
        Open(w,MapKind.Area,0x18);w.TestFullBesideView();Wait(w);
        w.SetTool(PaintTool.Pencil);var before=(int[,])w.TestTiles(0x10).Clone();int brush=before[12,10]==52?53:52;w.TestSetBrush(new[,]{{brush}});int journal=w.JournalAt;
        var top=w.BesideList.First(x=>x.Area==0x10).At;w.TestBesidePaint(0x10,top.X+10*16,top.Y+12*16);Wait(w);
        Check(w.OpenId==0x18&&w.TestTiles(0x10)[12,10]!=before[12,10]&&w.JournalAt==journal+1,"stamp into an interior tile of neighbor is transactional");
        Done(w.UndoStep(true));Wait(w);Check(w.TestTiles(0x10).Cast<int>().SequenceEqual(before.Cast<int>()),"neighbor stroke undo restores exact tiles");
        w.TestBesideView(true);Wait(w);Check(w.BesideList.All(x=>Math.Min(x.At.Width,x.At.Height)<=64),"edge-only view remains available");
        w.TestBesideView(false);Check(w.BesideList.Count==0,"off hides all neighboring maps");
        string target=Path.Combine(folder,"project");Directory.CreateDirectory(target);string copy=Path.Combine(target,"zelda3_assets.dat");File.Copy(assets,copy,true);
        string tables=Path.ChangeExtension(assets,".tables");if(File.Exists(tables))File.Copy(tables,Path.ChangeExtension(copy,".tables"),true);
        var book=new WorldBook{Kind=ProjectKind.Empty,Name="Neighbor test"};
        book.AddMap("Central field",0,64,40,0x2c,52);
        book.AddMap("Eastern field",0,32,48,0x35,52);
        book.AddMap("Northern field",0,48,32,0x35,52);
        book.AddMap("North-east field",0,32,32,0x35,52);
        book.WriteBeside(copy);
        var project=new MainWindow(new GameDataChoice("Project neighborhood","",copy)){Width=1400,Height=860};project.Show();Done(project.Ready);
        Open(project,MapKind.Field,1);Check(project.PlaceMap(2,1,3)&&project.PlaceMap(3,1,0)&&project.PlaceMap(4,2,0),"project fields put in explicit adjacency grid");
        project.TestFullBesideView();Wait(project);
        var parts=project.BesideList;Check(parts.Any(x=>x.Area==MainWindow.FieldBase+2&&x.At==new PixelRect(64*16,0,32*16,48*16))&&parts.Any(x=>x.Area==MainWindow.FieldBase+3&&x.At==new PixelRect(0,-32*16,48*16,32*16))&&parts.Any(x=>x.Area==MainWindow.FieldBase+4),"project maps with different sizes aligned at exact edge, diagonal shown");
        project.FitMap();Wait(project);Check(project.BesideStrips==parts.Count,"all project neighbor images ready");Snap(project,Path.Combine(folder,"full-project-neighborhood.png"));
        Done(project.TestOpenNeighborAt(MainWindow.FieldBase+2,new PixelPoint(13,17)));Check(project.OpenId==2,"project neighbor navigation opens requested map");project.Close();
        log($"FULL NEIGHBORS: {checks} checks passed");
    }
}
