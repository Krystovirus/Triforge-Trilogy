using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Protect the whole approach, including the road, even when the
        // ground below a building's upper artwork still looks walkable.
        internal PixelPoint? Porch(InteriorLot lot,EventBook events,string map,Random rng)
        {
            var busy=events.Events.Where(e=>e.Map==map).Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            // Incoming transfers live on other maps. A clear-looking porch
            // can actually be the world's return point or a road landing.
            var arrivals=new HashSet<PixelPoint>();
            _w.ReservePortalAccess(_w._open.Id,arrivals);
            foreach(var e in events.Events)
            foreach(var c in e.Pages.SelectMany(page=>page.Commands))
                if(c.Op=="transfer" && c.Arg(0)==3 && c.Arg(1)==_w._open.Id)
                    arrivals.Add(new(c.Arg(2),c.Arg(3)));
            if(_w._project.Start is {Room:null} start && start.Map==_w._open.Id)busy.Add(new(start.X,start.Y));
            var upper=_w.UpperOf(_w.OpenKey);
            var painted=_w.Painted;
            bool Free(PixelPoint p)
            {
                if(p.X<1 || p.Y<1 || p.X>=_width-1 || p.Y>=_height-1 || busy.Contains(p))return false;
                var m=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                if(m?.Design!=null || m?.Stamp!=null || m?.Crossing!=null || m?.Cascade!=null || m?.Foot>0 ||
                   m?.Trail==true || m?.Terrain=="auto:path" || Canopy.GetValueOrDefault(p,upper[p.Y,p.X])>=0)return false;
                if(m?.Detail>=0 || m?.Crown>=0 || m?.Terrain is not (null or "auto:ground" or "wild:soil"))return false;
                return OpenSoil(m?.Tile??painted[p.Y,p.X]);
            }
            var spots=new List<PixelPoint>();
            for(int row=1;row<=4;row++)
                for(int dx=-5;dx<=6;dx++)
                {
                    var p=new PixelPoint(lot.Door+dx,lot.Front+row);
                    if(dx is >=-1 and <=2 || arrivals.Contains(p) || !Free(p) || !Free(new(p.X,p.Y+1)) ||
                       !Free(new(p.X-1,p.Y)) || !Free(new(p.X+1,p.Y)))continue;
                    if(busy.Any(q=>Math.Abs(q.X-p.X)+Math.Abs(q.Y-p.Y)<3))continue;
                    spots.Add(p);
                }
            return spots.Count==0?null:spots[rng.Next(spots.Count)];
        }
    }

    // DressHome already leaves space for displays in every shop theme.
    // Keep the themed furnishings and load price digits and item graphics.
    private void PrepareStorefront(byte[] header)=>header[3]=_props.Header(0x10f)[3];

    private async Task PopulateHouse(ShapeWindow win,EventBook events,BookRoom line,InteriorLot lot,string field,int? detachedField=null)
    {
        int home=line.Id;
        string map=EventBook.MapKey(true,home);
        if(events.Events.Any(e=>e.Map==map && NpcRole(e)!=null))return;
        var random=new Random(unchecked((int)(win.WildSeed.Value??1842)*397 + (detachedField??_open.Id)*5003 + lot.Door*47 + lot.Front*1201 + lot.Kind*2309));
        bool store=lot.Kind==1;
        var shape=RoomShape.Decode(Convert.FromHexString(line.Data),0,out _);
        byte[] header=Convert.FromHexString(line.Header);
        if(store)
        {
            byte pack=_props.Header(0x10f)[3];
            if(header[3]!=pack && (line.Sprites is {Length:>4} || events.Events.Any(e=>e.Map==map &&
                e.Pages.Any(p=>p.GameBehavior && p.Sprite>=0))))
                throw new InvalidOperationException("Keep the custom sprites in "+line.Name+" by choosing the shop sprite pack first.");
            header[3]=pack;
        }
        var room=await GameEngine.Room(home,header,shape);
        if(!room.ByTheGame || room.Attributes==null)throw new InvalidOperationException("Cannot check the floor in "+line.Name+".");
        int mid=HomeWidth(lot.Kind)/4,bottom=HomeHeight(lot.Kind)/2-4;
        var used=events.Events.Where(e=>e.Map==map).Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
        bool Floor(int x,int y)
        {
            if(x<3 || x>mid*2-4 || y<4 || y>bottom || used.Contains(new(x,y)))return false;
            for(int v=2*y;v<2*y+2;v++)for(int u=2*x;u<2*x+2;u++)if(room.Attributes[v*64+u]!=0)return false;
            return true;
        }
        bool Stand(int x,int y)=>line.Relief?.Home?.Reserved(2*x,2*y)!=true && x!=mid && x!=mid-1 && Floor(x,y) &&
            (Floor(x,y+1) || Floor(x-1,y) || Floor(x+1,y));
        // A clear square can still be behind a counter or in a sealed alcove.
        // Walk from the actual arrival tile and require a free approach to
        // every display, with the shopkeeper already in place.
        var displays=new List<PixelPoint>();
        bool Accessible(PixelPoint host)
        {
            var reached=new HashSet<PixelPoint>();
            var queue=new Queue<PixelPoint>();
            queue.Enqueue(new(mid,bottom-2));
            while(queue.TryDequeue(out var q))
            {
                if(q==host || displays.Contains(q) || !Floor(q.X,q.Y) || !reached.Add(q))continue;
                queue.Enqueue(new(q.X-1,q.Y));queue.Enqueue(new(q.X+1,q.Y));
                queue.Enqueue(new(q.X,q.Y-1));queue.Enqueue(new(q.X,q.Y+1));
            }
            return (reached.Contains(new(host.X,host.Y+1)) || reached.Contains(new(host.X-1,host.Y)) ||
                    reached.Contains(new(host.X+1,host.Y))) &&
                displays.All(p=>reached.Contains(new(p.X,p.Y+1)));
        }
        int last=lot.Kind==2?bottom-3:10;
        var places=new List<PixelPoint>();
        for(int y=5;y<=last;y++)for(int x=4;x<=mid*2-5;x++)
            if(Stand(x,y) && Math.Abs(x-mid)<=7)places.Add(new(x,y));
        if(places.Count==0)throw new InvalidOperationException("Leave space for a resident in "+line.Name+".");
        // Welcome visitors at the open edge of a work area, leaving the
        // rear wall for large furniture. Accessibility is still mandatory.
        int HostingSpot(PixelPoint p)
        {
            if(store)return Math.Abs(p.X-10)+Math.Abs(p.Y-6);
            int exits=(Floor(p.X-1,p.Y)?1:0)+(Floor(p.X+1,p.Y)?1:0)+
                      (Floor(p.X,p.Y+1)?1:0)+(Floor(p.X,p.Y-1)?1:0);
            return Math.Abs(p.Y-(bottom-3))*16+Math.Max(0,3-exits)*12+random.Next(15);
        }
        var hosts=places.OrderBy(HostingSpot).ToArray();
        PixelPoint SelectHost()=>hosts.FirstOrDefault(p=>!displays.Any(q=>p.X==q.X && Math.Abs(q.Y-p.Y)<=1) && Accessible(p));
        var here=SelectHost();
        if(here==default)throw new InvalidOperationException("Clear space for a resident in "+line.Name);
        var host=new ScriptEvent{Id=events.NewEventId(),Name="Resident",Map=map,X=here.X,Y=here.Y};
        var page=host.Pages[0];page.Sprite=(int)SpriteId.LostOldMan;page.Trigger=EventTrigger.Action;
        if(store)page.Commands.Add(new("shop",null,(int)ReceiptId.ThreeBombs,30,(int)ReceiptId.TenArrows,20));
        else page.Commands.Add(EventCommand.Say("Welcome!"));
        events.Events.Add(host);
    }
}
