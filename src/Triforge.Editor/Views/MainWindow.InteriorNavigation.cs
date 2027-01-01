using Avalonia;
using Avalonia.Controls;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Editor navigation visits a real authored destination, without running the
    // event, changing player progress, or moving any map objects.
    private sealed record InteriorLink(MapNode Target,PixelPoint? Arrival,MapEvent Native,string Detail,bool Nearby=false);
    internal Task InteriorNavigation=Task.CompletedTask;
    private MapNode NodeForKey(int key)
    {
        var (kind,id)=DrawnKey(key);return Find(Maps,kind,id);
    }
    private List<InteriorLink> InteriorLinks(MapNode source,PixelPoint tile,IEnumerable<MapEvent> marks)
    {
        var links=new List<InteriorLink>();
        if(source==null||_book==null)return links;
        void Add(MapNode target,PixelPoint? arrival,MapEvent native,string detail,bool nearby=false)
        {
            if(target==null||target==source||links.Any(x=>x.Target==target&&x.Arrival==arrival))return;
            links.Add(new(target,arrival,native,detail,nearby));
        }
        var mapKey=source.Kind==MapKind.Field?EventBook.FieldKey(source.Id):EventBook.MapKey(source.Kind==MapKind.Room,source.Id);
        void ScriptLinks(ScriptEvent ev)
        {
            foreach(var cmd in ev.Pages.SelectMany(p=>p.Commands).Where(c=>c.Op=="transfer"))
            {
                var kind=cmd.Arg(0);int id=cmd.Arg(1);
                if(kind==1)
                {
                    if(_tables==null||id<0||id>=_tables.Entrances.Count)continue;
                    int room=_tables.Entrances.Get(EventTables.E+"rooms",id);
                    var target=Find(Maps,MapKind.Room,room);
                    Add(target,null,new MapEvent(EventKind.Entrance,ev.X*16+8,ev.Y*16+8,Events.EntranceName(id),"Game entrance",MapKind.Room,room){Source=new EntranceRef(id)},ev.Name);
                }
                else if(kind is 0 or 2 or 3)
                {
                    var target=Find(Maps,kind==0?MapKind.Area:kind==2?MapKind.Room:MapKind.Field,id);
                    // Only interior/exit links here; the ordinary Go-to actions keep handling world travel.
                    if(source.Kind==MapKind.Room||target?.Kind==MapKind.Room)
                        Add(target,new PixelPoint(cmd.Arg(2),cmd.Arg(3)),null,ev.Name);
                }
            }
        }
        var scripts=_book.Events.Where(e=>e.Map==mapKey).ToArray();
        foreach(var ev in scripts.Where(e=>e.X==tile.X&&e.Y==tile.Y))ScriptLinks(ev);
        // Generated buildings know their linked interior over their entire footprint.
        // Require the corresponding transfer event, not a stale decorative tag.
        if(source.Kind==MapKind.Field&&_project.Map(source.Id) is {} field)
        {
            string key=$"{FieldKey(source.Id)}/0/{field.Width}/{field.Height}";
            if(_decor.Depth.TryGetValue(key,out var depth)&&depth.TryGetValue((tile.Y<<16)|tile.X,out var mark)&&mark.Design?.Home is int home&&home>0)
                foreach(var entry in scripts.Where(e=>e.Pages.Any(p=>p.Commands.Any(c=>c.Op=="transfer"&&c.Arg(0)==2&&c.Arg(1)==home))))ScriptLinks(entry);
        }
        void NativeLinks(int radius)
        {
            foreach(var ev in marks.Where(e=>Math.Abs(e.X-tile.X)+Math.Abs(e.Y-tile.Y)<=radius&&e.Kind is EventKind.Entrance or EventKind.Hole or EventKind.Door or EventKind.Start or EventKind.Exit or EventKind.Travel))
            {
                if(radius>0&&ev.X==tile.X&&ev.Y==tile.Y)continue;
                var target=ev.Leads?Find(Maps,ev.ToKind,ev.To):source==_open?LeadsTo(ev):null;
                if(target==null||source.Kind!=MapKind.Room&&target.Kind!=MapKind.Room)continue;
                if(radius>0&&ev.Kind is not (EventKind.Entrance or EventKind.Hole))continue;
                Add(target,null,ev,ev.Title,radius>0);
            }
        }
        NativeLinks(0);
        // Native doorway art can straddle two cells. Offer the named nearby entrance,
        // but never guess a distant building or silently jump to one.
        if(links.Count==0&&source.Kind==MapKind.Area)NativeLinks(1);
        return links;
    }
    private List<Control> InteriorContextItems(MapNode source,PixelPoint tile,IEnumerable<MapEvent> marks)
    {
        var links=InteriorLinks(source,tile,marks);
        var items=links.Select(link=>{
            string verb=link.Target.Kind==MapKind.Room?"Enter":"Exit to";
            string detail=link.Arrival is {} p?$" ({p.X}, {p.Y})":link.Nearby?" (nearby entrance)":"";
            var menu=new MenuItem{Header=$"{verb} {link.Target.Name}{detail}",Name="InteriorDestination"};
            ToolTip.SetTip(menu,$"Visit this authored destination in the editor: {link.Detail}. Alt+Left returns to the previous view.");
            menu.Click+=(_,_)=>InteriorNavigation=VisitInterior(source,link);
            return (Control)menu;
        }).ToList();
        foreach(var group in links.Where(l=>l.Target.Kind==MapKind.Room&&MapCatalog.FloorOf.ContainsKey(l.Target.Id))
            .GroupBy(l=>MapCatalog.FloorOf[l.Target.Id].Dungeon))
        {
            var at=MapCatalog.FloorOf[group.First().Target.Id];
            var menu=new MenuItem{Header="Dungeon Overview · "+MapCatalog.DungeonName(at.Dungeon)};
            menu.Click+=(_,_)=>DungeonOverviewAction=EnterDungeonOverview(at.Dungeon,at.Floor);
            items.Add(menu);
        }
        return items;
    }
    internal async Task<List<Control>> NeighborInteriorContext(int sourceKey,PixelPoint tile)
    {
        if(NodeForKey(sourceKey) is not {} source)return new();
        var marks=source==_open?_events:await StoryObjects(source);
        return InteriorContextItems(source,tile,marks);
    }
    private async Task VisitInterior(MapNode source,InteriorLink link)
    {
        if(_open==null||_painting||_picking||_clipboardApplying||_committingPaint||_preparingPaint||link.Target==null)return;
        // A smart brush preview may contain unapplied work. Use the existing
        // Apply/Discard/Keep editing workflow instead of throwing the draft away.
        if(Shapes!=null||GeneratorsOpen)
        {
            await ChangeWorkspace(0);
            if(Shapes!=null||GeneratorsOpen)return;
        }
        var before=_open;
        var oldOffset=_mapScroll.Offset;
        if(_overview!=null)ShowEditor();
        _travelBack.Push((before,oldOffset));
        if(link.Native is {} native)_cameFrom=native with{To=source.Id,ToKind=source.Kind};
        await Open(link.Target);
        if(_open!=link.Target)return;
        PixelPoint? arrival=link.Arrival;
        // Native entrance identity is more precise than the first room entrance.
        if(arrival==null&&link.Native is {} e)
        {
            int entrance=e.Source switch{OverworldDoor d=>d.Entrance,EntranceRef r=>r.Entrance,_=>-1};
            var mark=entrance>=0?_events.FirstOrDefault(m=>m.Kind==EventKind.Start&&m.Source is EntranceRef r&&r.Entrance==entrance):null;
            mark??=_events.FirstOrDefault(m=>m.ToKind==source.Kind&&m.To==source.Id);
            mark??=_events.FirstOrDefault(m=>m.Kind==EventKind.Start);
            if(mark!=null)arrival=new(mark.X,mark.Y);
        }
        if(arrival is {} at&&_openPicture!=null&&at.X>=0&&at.Y>=0&&at.X<_openPicture.Picture.Width/16&&at.Y<_openPicture.Picture.Height/16)
        {
            _map.ArrivalCell=at;_map.MarkedCell=at;
            Dispatcher.UIThread.Post(()=>
            {
                if(_open!=link.Target)return;
                double z=_map.Scale*16;
                _mapScroll.Offset=new Vector(Math.Max(0,_mapPad.Padding.Left+(at.X+.5)*z-_mapScroll.Viewport.Width/2),Math.Max(0,_mapPad.Padding.Top+(at.Y+.5)*z-_mapScroll.Viewport.Height/2));
            },DispatcherPriority.Background);
            _state.Text=$"{link.Target.Name} · arrival {at.X}, {at.Y} · Alt+Left returns.";
        }
        else _state.Text=$"{link.Target.Name} · Alt+Left returns.";
    }
}
