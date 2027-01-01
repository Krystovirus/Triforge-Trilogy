using Avalonia.Controls;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;
using BookKind=Triforge.Modding.PlaceKind;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal DungeonWindow DungeonTool;
    internal Task DungeonFinished=Task.CompletedTask;

    // Match patrols to a graphics set they actually use in this project's
    // rooms. Never inherit a room's scripts, special spawns or key drops.
    private List<DungeonDraft.Patrol> DungeonPatrols()=>NativePatrols(_props,_rm);

    internal static List<DungeonDraft.Patrol> NativePatrols(MapProperties props,RoomEvents roomEvents)
    {
        SpriteId[] allowed=[SpriteId.Rat,SpriteId.Rope,SpriteId.Keese,SpriteId.BlueSwordSoldier,
            SpriteId.GreenSwordSoldier,SpriteId.GreenSpearSoldier,SpriteId.GreenStalfos,SpriteId.Stalfos,SpriteId.HardhatBeetle,
            SpriteId.Kodongo,SpriteId.Terrorpin,SpriteId.ChainChomp,SpriteId.Pokey,SpriteId.BlueBari,SpriteId.RedBari,
            SpriteId.MiniHelmasaur,SpriteId.Sluggula,SpriteId.Popo,SpriteId.Popo2,SpriteId.GreenEyegore,SpriteId.RedEyegore,
            SpriteId.Gibdo,SpriteId.Poe,SpriteId.Wizzrobe,SpriteId.Pengator,SpriteId.BlueArcher,SpriteId.RedSpearSoldier,
            SpriteId.BallAndChainTrooper,SpriteId.Geldman,SpriteId.Leever];
        var safe=allowed.Select(t=>(byte)t).ToHashSet();
        var seen=new Dictionary<byte,HashSet<byte>>();
        var traps=new Dictionary<byte,HashSet<byte>>();
        var trapTypes=new[]{SpriteId.BigSpike,SpriteId.SpikeBlock,SpriteId.RollerDownFirst,SpriteId.RollerUpFirst,
            SpriteId.RollerRightFirst,SpriteId.RollerLeftFirst,SpriteId.FireBarClockwise,SpriteId.FireBarCounterClockwise,SpriteId.Beamos}.Select(t=>(byte)t).ToHashSet();
        for(int room=0;room<MapCatalog.RoomCount;room++)
        {
            byte bank=props.Header(room)[3];
            foreach(var s in roomEvents.Sprites(room))
                if(s.B0<32 && s.B1<32 && (safe.Contains(s.Type)||trapTypes.Contains(s.Type)))
                {
                    var catalog=safe.Contains(s.Type)?seen:traps;
                    if(!catalog.TryGetValue(bank,out var types))catalog[bank]=types=new();
                    types.Add(s.Type);
                }
        }
        return seen.Keys.Concat(traps.Keys).Distinct().Order().Select(k=>new DungeonDraft.Patrol(k,seen.GetValueOrDefault(k)?.Order().ToArray()??[],traps.GetValueOrDefault(k)?.Order().ToArray()??[])).ToList();
    }
    internal void StartDungeonSketch()
    {
        if(!TerrainTools || Shapes!=null || _painting || _picking)return;
        var choices=Looks(BookKind.Dungeon);
        if(choices.Count==0){_state.Text="No dungeon styles are available in this project.";return;}
        SketchDungeon("New dungeon",choices[0].Room,FolderOfChoice());
    }
    internal void StartCaveSketch()
    {
        if(!TerrainTools || Shapes!=null || _painting || _picking)return;
        var choices=Looks(BookKind.Cave);
        if(choices.Count==0){_state.Text="No cave styles are available in this project.";return;}
        SketchDungeon("New cave",choices.FirstOrDefault(c=>c.Name.Contains("Cave"),choices[0]).Room,FolderOfChoice(),cave:true);
    }
    internal void SketchDungeon(string name,int look,int folder=0,BookPlace existing=null,int floor=0,bool cave=false)
    {
        if(DungeonTool!=null)return;
        if(existing!=null)cave=existing.Kind==BookKind.Cave;
        if(_placesBroken){_state.Text="This project’s room data could not be read. Restore the rooms file before adding a dungeon.";return;}
        int bank=existing==null?FreeRoomBanks(_places,_book).FirstOrDefault(-1):existing.Floors.First(f=>f.Floor==floor).Bank;
        if(bank<0){_state.Text="No free floor remains in this project.";return;}
        var saved=_places.Rooms.Where(r=>r.Id>>8==bank).Select(r=>r.Id&255).ToHashSet();
        int anchor=existing==null?0x77:look&255;
        var closed=new HashSet<int>();
        // Link a field entrance uses the middle of the bottom wall. Reserve
        // that one face without reserving the entire room below it.
        if(existing==null || floor==0 && _places.Room(look)?.Name=="Entrance" ||
           _book.Events.Any(e=>e.Map==EventBook.MapKey(true,look) && e.Name.StartsWith("Leave · ",StringComparison.Ordinal)))closed.Add(1);
        if(existing!=null)
        {
            if(!saved.Remove(anchor)){_state.Text="Open a room on this floor first.";return;}
            var shape=_ro.Get(look);
            foreach(var door in shape.Doors.SelectMany(a=>a))
                if(IsOuterPlace((int)door.Side,door.Position))closed.Add((int)door.Side);
            // Do not turn another saved room's free-standing exit into an
            // unintended connection or leave a new room opposite a locked door.
            foreach(int p in saved.ToArray())
                foreach(var door in _ro.Get(bank*256+p).Doors.SelectMany(a=>a))
                {
                    if(!IsOuterPlace((int)door.Side,door.Position) || IsExitType(door.Type))continue;
                    int n=DungeonDraft.Next(p,(int)door.Side);
                    if(n>=0 && n!=anchor)saved.Add(n);
                }
        }
        var plan=new DungeonDraft(anchor,saved,closed);
        var patrols=DungeonPatrols();
        if(cave)patrols=patrols.Select(g=>new DungeonDraft.Patrol(g.Sheet,g.Types.Where(t=>
            (SpriteId)t is SpriteId.Keese or SpriteId.Rat or SpriteId.Rope).ToArray())).Where(g=>g.Types.Length!=0).ToList();
        var win=DungeonTool=new DungeonWindow(this,name,look,bank,existing!=null,plan,patrols,cave,existing?.RockWalls??cave);
        DungeonFinished=Run();
        async Task Run()
        {
            try
            {
                FitGenerator(win);
                await win.ShowDialog(this);
                if(!win.Accepted)return;
                await ApplyDungeon(win,win.PlaceName.Text.Trim(),folder,existing,floor);
            }
            catch(Exception ex){_state.Text="Dungeon editor • "+ex.Message;}
            finally{DungeonTool=null;}
        }
    }
    private void DrawOnFloor(BookPlace place)
    {
        var ids=_places.Rooms.Where(r=>r.Place==place.Id && r.Floor==_planFloor).Select(r=>r.Id).ToArray();
        if(ids.Length==0){_state.Text="Add a first room to this floor.";return;}
        int from=_open?.Kind==MapKind.Room && ids.Contains(_open.Id)?_open.Id:ids[0];
        SketchDungeon(place.Name,from,place.Folder,place,_planFloor);
    }
    private BookPlace WriteAdventure(string name,int folder,BookPlace existing,int floor,
        IEnumerable<DungeonWindow.Level> levels,bool cave,FieldOverlay overlay,DungeonSite site,
        IEnumerable<DungeonWindow.Route> routes,int first,Step step,Sanctum theme)
    {
        BookPlace place=existing;
        if(place==null)
        {
            int next=Math.Max(_places.NextPlaceId,_places.Places.Select(p=>p.Id).DefaultIfEmpty().Max()+1);
            place=new BookPlace{Id=next,Name=name,Folder=folder,Kind=cave?BookKind.Cave:BookKind.Dungeon,RockWalls=cave};
            _places.NextPlaceId=next+1;
            foreach(var level in levels)place.Floors.Add(new BookFloor{Bank=level.Bank,Floor=level.Number});
            _places.Places.Add(place);
        }
        int number=_places.Rooms.Count(r=>r.Place==place.Id);
        foreach(var level in levels)
        foreach(var (p,room) in level.Rooms.OrderBy(k=>k.Key==level.Draft.Start?-1:k.Key))
        {
            int id=level.Id(p);var plan=level.Draft;
            step?.Maps.Add((MapKind.Room,id));
            if(existing!=null && p==plan.Start)
            {
                // Only append the requested door faces to the anchor copy.
                _ro.Set(id,room.Shape.Clone());
            }
            else
            {
                string title=id==first?"Entrance":p==plan.Start?"Landing · "+FloorName(level.Number):$"{room.Name} {++number}";
                while(_places.Rooms.Any(r=>r.Place==place.Id && r.Name==title))title=$"{room.Name} {++number}";
                var line=new BookRoom{Id=id,Name=title,Place=place.Id,Floor=existing==null?level.Number:floor};
                if(level.Ways.TryGetValue(p,out int to))line.TravelHigh[1]=to>>8;
                _places.Rooms.Add(line);
                line.Relief=room.Relief;
                line.PitsHurt=room.PitsHurt;
                if(room.PitsHurt)_tables.SetPitsHurt(id,true);
                if(overlay!=null)_places.SetOverlay(id,overlay);
                _ro.PutExtra(id,room.Shape.Clone());
                _props.PutExtra(id,(byte[])room.Header.Clone());
                _rm.PutExtra(id,0,room.Guards,Array.Empty<RmSecret>(),room.Loot.Select(item=>new RmChest(id,false,(int)item)));
            }
            _drawn.Remove((MapKind.Room,id));_thumbs.Remove((MapKind.Room,id));
        }
        WriteLinks(name,site,routes,0);
        return place;
    }
    private void WriteLinks(string name,DungeonSite site,IEnumerable<DungeonWindow.Route> routes,int previousBoss,bool facade=false)
    {
        foreach(var r in routes)
        {
            if(_book.Events.Any(e=>e.Map==r.Map && e.X==r.X && e.Y==r.Y))
                throw new InvalidOperationException("Another event occupies this landing.");
            var link=new ScriptEvent{Id=_book.NewEventId(),Name=r.Name+" · "+name,Map=r.Map,X=r.X,Y=r.Y};
            var page=link.Pages[0];
            page.Priority=EventPriority.Below;page.Trigger=EventTrigger.Touch;
            if(!facade && site is {Arch:false} && r.Map==site.Script)page.Sprite=(int)SpriteId.Whirlpool;
            page.Commands.Add(new EventCommand("transfer",null,r.Type,r.To,r.TX,r.TY,r.Type==2?1:2,1));
            _book.Events.Add(link);
        }
    }

    private async Task ApplyDungeon(DungeonWindow win,string name,int folder,BookPlace existing,int floor)
    {
        var bottom=win.Levels[0];
        if(win.Levels.Any(f=>f.Draft.Distances().Count!=f.Rooms.Count ||
            existing==null && _places.BanksUsed().Contains(f.Bank) || f.Rooms.Keys.Any(p=>
            (existing==null || p!=f.Draft.Start) && _ro.Has(f.Id(p)))))
            throw new InvalidOperationException("The floor changed. Open the plan again.");
        var routes=win.Routes().ToList();
        var parts=new List<string>{"rooms"};
        if(routes.Count>0)parts.Add("book");
        var site=win.Linked?win.Site:null;
        if(win.Facades.Count>0)parts.AddRange(["decor",$"tiles:{site.Key}"]);
        if(win.Facades.Values.Any(f=>f.Insets))parts.Add($"upper:{site.Key}");
        var step=Begin(existing==null?"Draw "+name:"Extend "+name,parts,MapNode.None,session:false);
        if(site!=null)step.Maps.Add((site.Map.Kind,site.Map.Id));
        var destinations=new List<BookPlace>();
        int first=bottom.Id(bottom.Draft.Start);
        try
        {
            destinations.Add(WriteAdventure(name,folder,existing,floor,win.Levels,win.Cave,
                win.CaveOverlay,site,[],first,step,win.InteriorTheme));
            WriteLinks(name,site,routes,0,win.Facades.ContainsKey(0));
            if(win.Facades.Count>0)
            {
                var change=StampGates(site,win.Facades.Values);
                foreach(var part in step.Before.Keys)step.After[part]=Capture(part);
                if(change.After!=null)
                {
                    step.Before["blends"]=change.Before;step.After["blends"]=change.After;
                    RestoreSheet(change.After);
                }
                step.RedrawTerrain=true;Push(step);
            }
            else End(step);
        }
        catch
        {
            if(step.Before.Remove("blends",out var sheet))RestoreSheet((SheetState)sheet);
            await Revert(step);throw;
        }
        _treeOpen.Add("own:"+folder);PlacesInTree();CloseBrowser();
        if(Find(Maps,MapKind.Room,first) is {} node){await Open(node);ShowInTree(node);}
        _planLayer.IsVisible=true;ShowFloor(KeyOf(destinations[0]),floor);
        int count=win.Levels.Sum(f=>f.Rooms.Count)-(existing==null?0:1);
        _state.Text=$"{name} • {count} rooms added"+(win.Levels.Count>1?$" across {win.Levels.Count} floors":"")+
            (site==null?"":$" • Entrance on {site.Map.Name} at {win.Door.Value.X}, {win.Door.Value.Y}")+". Ctrl+Z undoes this change.";
    }
}
