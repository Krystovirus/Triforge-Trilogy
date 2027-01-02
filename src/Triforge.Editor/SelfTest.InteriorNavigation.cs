using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Triforge.Editor.Engine;
using Triforge.Editor.Views;
using Triforge.Modding;
using Triforge.Api;

namespace Triforge.Editor;
internal static partial class SelfTest
{
    private static void InteriorNavigationTest(MainWindow w,string folder,Action<string> log)
    {
        int checks=0;
        void Check(bool ok,string s){log($"{(ok?"PASS":"FAIL")} interior navigation: {s}");if(!ok)throw new InvalidOperationException(s);checks++;}
        void Done(Task task){Pump(task);if(!task.IsCompletedSuccessfully)throw new InvalidOperationException("Navigation failed",task.Exception);Pump(Task.Delay(100));}
        int a=w.MakeField("Origin field",0,24,24,0x2c),b=w.MakeField("Village neighbor",0,20,20,0x2c);
        int room=w.TestMakePlace("Cottage inside",1,w.TestLooks(1)[0].Room);
        var origin=Find(w.Maps,MapKind.Field,a);var village=Find(w.Maps,MapKind.Field,b);var inside=Find(w.Maps,MapKind.Room,room);
        w.TestBook(book=>{
            void Door(string name,string map,int x,int y,int kind,int target,int tx,int ty)
            {var ev=new ScriptEvent{Id=book.NewEventId(),Name=name,Map=map,X=x,Y=y};ev.Pages[0].Commands.Add(new EventCommand("transfer",null,kind,target,tx,ty,1,1));book.Events.Add(ev);}
            Door("Enter cottage",EventBook.FieldKey(b),7,9,2,room,11,13);
            Door("Leave cottage",EventBook.MapKey(true,room),11,14,3,b,7,10);
            Door("Broken destination",EventBook.FieldKey(b),13,15,2,0xffff,11,13);
        });
        Done(w.Open(village));w.SetLayer(EditLayer.Lower);w.SetTool(PaintTool.Select);
        string key=$"{MainWindow.FieldBase+b}/0/20/20";
        w.DecorModel.Depth[key]=new(){[(6<<16)|5]=new DecorBook.Mark(w.OpenTiles[6,5],0,Stamp:"cottage",Design:new DecorBook.Building(0,1,0,0,4,"local",Home:room))};
        var footprint=w.ContextItems(new(5,6)).OfType<MenuItem>().FirstOrDefault(m=>((string)m.Header).StartsWith("Enter "));
        Check(footprint!=null,"a generated building footprint exposes its real linked interior without guessing at artwork");
        var current=w.BookModel.ToJson();int journal=w.JournalAt,back=w.TravelBackCount;
        MainWindow.Filming=true;try{
            w.MapGrid.TestButton(MouseButton.Right,new(7,9),KeyModifiers.Control);w.MapGrid.TestUp(new(7,9));Pump(Task.Delay(100));
            Check(w.LastMenu.Any(s=>s.StartsWith("Enter "))&&w.FilmMenu?.IsOpen==true,"actual right-click menu on a scripted doorway offers Enter");
            Snap(w,Path.Combine(folder,"interior-context.png"));w.TestMenuClick("Enter ");w.FilmMenu?.Close();Done(w.InteriorNavigation);
        }finally{MainWindow.Filming=false;}
        Check(w.OpenNode==inside&&w.MapGrid.ArrivalCell==new PixelPoint(11,13),"right-click enters the interior at the event's exact arrival coordinates");
        Check(w.JournalAt==journal&&w.BookModel.ToJson()==current&&w.TravelBackCount==back+1,"visiting creates no map change or undo entry");
        var exit=w.ContextItems(new(22,28)).OfType<MenuItem>().FirstOrDefault(m=>((string)m.Header).StartsWith("Exit to "));
        Check(exit!=null,"room exit context offers the linked outdoor destination");
        exit.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));Done(w.InteriorNavigation);
        Check(w.OpenNode==village&&w.MapGrid.ArrivalCell==new PixelPoint(7,10),"exit arrives on the authored outdoor tile");
        Done(w.TravelBack());Check(w.OpenNode==inside,"Alt+Left returns to the previous interior");
        Done(w.Open(origin));back=w.TravelBackCount;
        var missing=w.NeighborInteriorContext(MainWindow.FieldBase+b,new PixelPoint(13,15));Done(missing);Check(missing.Result.Count==0&&w.OpenNode==origin,"deleted destination is not offered or visited");
        var remote=w.NeighborInteriorContext(MainWindow.FieldBase+b,new PixelPoint(5,6));Done(remote);
        var go=remote.Result.OfType<MenuItem>().Single(m=>((string)m.Header).StartsWith("Enter "));
        go.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));Done(w.InteriorNavigation);
        Check(w.OpenNode==inside&&w.MapGrid.ArrivalCell==new PixelPoint(11,13)&&w.TravelBackCount==back+1,"right-clicking the neighboring map can enter its interior directly from the origin view");
        Done(w.TravelBack());Check(w.OpenNode==origin,"back returns directly to the original map, not an intermediate map");
        var native=Find(w.Maps,MapKind.Area,0x2c);if(native!=null)
        {
            Done(w.Open(native));w.SetLayer(EditLayer.Lower);
            var e=w.OpenEvents.FirstOrDefault(m=>m.Kind==EventKind.Entrance&&m.ToKind==MapKind.Room&&m.Leads);
            if(e!=null){var entry=w.ContextItems(new(e.X,e.Y)).OfType<MenuItem>().FirstOrDefault(m=>((string)m.Header).StartsWith("Enter "));Check(entry!=null,"native game entrance has the same Enter action");entry.RaiseEvent(new RoutedEventArgs(MenuItem.ClickEvent));Done(w.InteriorNavigation);Check(w.OpenNode.Kind==MapKind.Room&&w.OpenNode.Id==e.To,"native entrance visits the actual game's room");}
        }
        log($"INTERIOR NAVIGATION: {checks} passed");
    }
}
