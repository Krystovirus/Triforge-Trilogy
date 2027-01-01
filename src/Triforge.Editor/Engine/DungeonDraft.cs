using Triforge.Api;

namespace Triforge.Editor.Engine;

// Grid numbers have the same low byte as a room on this floor. Keep the
// proposed doors explicitly, so two adjacent rooms can still have a wall.
internal sealed partial class DungeonDraft
{
    internal enum Purpose { Auto, Guard, Treasure, Rest }
    internal readonly int Start;
    internal readonly HashSet<int> Protected;
    internal readonly HashSet<int> ClosedSides;
    internal readonly HashSet<int> Rooms=new(), Pinned=new(), Avoid=new();
    internal readonly HashSet<int> Doors=new(), Drawn=new(), Walls=new();
    internal readonly Dictionary<int,int> Styles=new();
    internal readonly Dictionary<int,Purpose> Roles=new();
    internal int Variation;
    internal DungeonDraft(int start,IEnumerable<int> existing,IEnumerable<int> closed)
    {
        Start=start;Protected=new(existing);ClosedSides=new(closed);
        Rooms.Add(Start);Pinned.Add(Start);
    }
    internal DungeonDraft Copy()
    {
        var c=new DungeonDraft(Start,Protected,ClosedSides){Variation=Variation};
        c.Rooms.UnionWith(Rooms);c.Pinned.UnionWith(Pinned);c.Avoid.UnionWith(Avoid);
        c.Doors.UnionWith(Doors);c.Drawn.UnionWith(Drawn);c.Walls.UnionWith(Walls);
        foreach(var (p,v) in Styles)c.Styles[p]=v;
        foreach(var (p,r) in Roles)c.Roles[p]=r;
        return c;
    }
    internal static int Next(int p,int side)=>side switch {
        0 when p>=16=>p-16,1 when p<240=>p+16,2 when p%16>0=>p-1,3 when p%16<15=>p+1,_=>-1};
    internal static int Edge(int a,int b)=>Math.Min(a,b)*256+Math.Max(a,b);
    internal bool Joined(int a,int b)=>b>=0 && Doors.Contains(Edge(a,b));
    internal int[] Sides(int a)=>Enumerable.Range(0,4).Where(s=>Joined(a,Next(a,s))).ToArray();
    private bool Available(int p)=>p>=0 && p<256 && !Protected.Contains(p) && !Avoid.Contains(p);
    private IEnumerable<int> Near(int p)
    {
        for(int s=0;s<4;s++)
        {
            int q=Next(p,s);
            if(!Available(q) || Walls.Contains(Edge(p,q)) || p==Start && ClosedSides.Contains(s) || q==Start && ClosedSides.Contains(s^1))continue;
            yield return q;
        }
    }
    internal Dictionary<int,int> Distances()
    {
        var distances=new Dictionary<int,int>{{Start,0}};
        var todo=new Queue<int>();todo.Enqueue(Start);
        while(todo.TryDequeue(out int a))
            foreach(int b in Near(a))
                if(Rooms.Contains(b) && Joined(a,b) && distances.TryAdd(b,distances[a]+1))todo.Enqueue(b);
        return distances;
    }
    private void Join(int a,int b,bool manual)
    {
        Rooms.Add(a);Rooms.Add(b);Doors.Add(Edge(a,b));
        if(manual){Drawn.Add(Edge(a,b));Pinned.Add(a);Pinned.Add(b);}
    }
    // Find the shortest orthogonal route to the stroke, walking around
    // protected rooms. No partial route is committed if it cannot fit.
    private bool Bridge(int from,IEnumerable<int> targets,bool manual)
    {
        var ends=targets.ToHashSet();
        var track=new Dictionary<int,int>{{from,-1}};
        var queue=new Queue<int>();queue.Enqueue(from);
        while(queue.TryDequeue(out int p))
        {
            if(ends.Contains(p))
            {
                for(int q=p;track[q]>=0;q=track[q])Join(q,track[q],manual);
                return true;
            }
            foreach(int n in Near(p))if(track.TryAdd(n,p))queue.Enqueue(n);
        }
        return false;
    }
    internal bool Paint(int p,int previous,Purpose? role=null)
    {
        if((uint)p>=256 || Protected.Contains(p))return false;
        bool skipped=Avoid.Remove(p);
        if(previous>=0 && previous!=p && Rooms.Contains(previous))
        {
            if(!Bridge(p,[previous],true)){if(skipped)Avoid.Add(p);return false;}
        }
        else if(!Rooms.Contains(p) && !Bridge(p,Rooms,true))
        {
            if(skipped)Avoid.Add(p);return false;
        }
        Pinned.Add(p);
        if(role.HasValue && p!=Start)Roles[p]=role.Value;
        return true;
    }
    internal bool ToggleDoor(int a,int b)
    {
        if(!Rooms.Contains(a) || !Rooms.Contains(b))return false;
        int edge=Edge(a,b);
        if(Doors.Remove(edge))
        {
            Drawn.Remove(edge);Walls.Add(edge);Pinned.Add(a);Pinned.Add(b);
            return true;
        }
        Walls.Remove(edge);
        if(!Near(a).Contains(b))return false;
        Join(a,b,true);return true;
    }
    internal void Erase(int p)
    {
        if(p==Start || Protected.Contains(p) || (uint)p>=256)return;
        Rooms.Remove(p);Pinned.Remove(p);Roles.Remove(p);Styles.Remove(p);Avoid.Add(p);
        foreach(int q in Enumerable.Range(0,4).Select(s=>Next(p,s)).Where(q=>q>=0))
        {
            Doors.Remove(Edge(p,q));Drawn.Remove(Edge(p,q));Walls.Remove(Edge(p,q));
        }
    }
    internal void Clear()
    {
        Rooms.Clear();Pinned.Clear();Doors.Clear();Drawn.Clear();Walls.Clear();Avoid.Clear();Roles.Clear();Styles.Clear();
        Rooms.Add(Start);Pinned.Add(Start);
    }
    internal bool Connect()
    {
        var reachable=Distances();
        while(reachable.Count<Rooms.Count)
        {
            int missing=Rooms.Where(p=>!reachable.ContainsKey(p)).Min();
            if(!Bridge(missing,reachable.Keys,false))return false;
            reachable=Distances();
        }
        return true;
    }
    internal void Generate(int seed,int count,int branching,int loops)
    {
        Rooms.Clear();Rooms.UnionWith(Pinned);Doors.Clear();Doors.UnionWith(Drawn);Variation=0;
        if(!Connect())return;
        var rng=new Random(seed);
        var order=Rooms.OrderBy(p=>p).ToList();
        while(Rooms.Count<count)
        {
            var frontier=order.Where(p=>Near(p).Any(q=>!Rooms.Contains(q))).ToList();
            if(frontier.Count==0)break;
            int a=rng.Next(100)<branching?frontier[rng.Next(frontier.Count)]:frontier[^1];
            var choices=Near(a).Where(n=>!Rooms.Contains(n)).ToArray();
            int b=choices[rng.Next(choices.Length)];
            Join(a,b,false);order.Add(b);
        }
        foreach(int p in Rooms.OrderBy(p=>p))
            foreach(int q in Near(p))
                if(q>p && Rooms.Contains(q) && !Joined(p,q) && rng.Next(100)<loops)Join(p,q,false);
    }

    // Check the footprint against the actual room attributes drawn by the
    // game, not just the plan. A room must fit a full 16 px character.
    internal string CheckPaths(int cell,Chamber room,byte[] tiles,bool existing,IEnumerable<(int x,int y)> landings=null)
    {
        bool Free(int x,int y)
        {
            if(x<0 || y<0 || x>=63 || y>=63)return false;
            bool At(int k)=>tiles[k] is 0 or 9 or 14;
            int k=x+64*y;
            return At(k) && At(k+1) && At(k+64) && At(k+65);
        }
        var doors=Sides(cell).Select(s=>s switch {0=>(31,9),1=>(31,53),2=>(8,31),_=>(54,31)}).ToArray();
        var queue=new Queue<(int x,int y)>();
        queue.Enqueue(doors.Length>0 && (existing || doors.Length==1)?doors[0]:(31,31));
        var reached=new HashSet<(int,int)>();
        while(queue.TryDequeue(out var pos))
        {
            var (x,y)=pos;
            if(!Free(x,y) || !reached.Add(pos))continue;
            queue.Enqueue((x-1,y));queue.Enqueue((x+1,y));queue.Enqueue((x,y-1));queue.Enqueue((x,y+1));
        }
        if(doors.Any(p=>!reached.Contains(p)) || !reached.Any(p=>Math.Abs(p.Item1-31)+Math.Abs(p.Item2-31)<=15))
            return existing?"A wall or obstacle blocks a new doorway. Try another side of the starting room.":"A doorway is blocked. Try another room style.";
        if(landings!=null && landings.Any(t=>!reached.Contains((2*t.x,2*t.y))))
            return "A staircase or entrance is blocked. Try another room style.";
        if(!existing)
            foreach(var box in room.Shape.Objects[0].Where(RoomObjectBytes.IsChest))
                if(!reached.Contains((box.X,box.Y+2)))return "A chest needs a clear approach from the doors.";
        if(room.Guards.Any(g=>!reached.Contains((g.X*2,g.Y*2))))return "An enemy starts on blocked ground. Refine this plan.";
        return null;
    }
    internal sealed class ToolSpot(ItemId item)
    {
        internal ItemId Item=>item;
        internal int X=20,Y=19;
    }
    internal sealed record Chamber(string Name,RoomShape Shape,byte[] Header,List<RmSprite> Guards,ReceiptId? Prize)
    {
        internal RoomRelief Relief {get;init;}
        internal ReceiptId? Key {get;init;}
        internal ReceiptId[] ExtraLoot {get;init;}=[];
        internal string Architecture {get;init;}
        internal bool PitsHurt {get;init;}
        internal int PitCount {get;init;}
        internal int SpikeCount {get;init;}
        internal int TrapCount {get;init;}
        internal IEnumerable<ReceiptId> Loot
        {
            get
            {
                if(Prize.HasValue)yield return Prize.Value;
                if(Key.HasValue)yield return Key.Value;
                foreach(var item in ExtraLoot)yield return item;
            }
        }
    }
    internal sealed record Patrol(byte Sheet,byte[] Types,byte[] Traps=null);
    internal sealed record Settings(int Seed,int Decor,int Enemies,int Treasure,int Loot,int Style,int Carving=0,int Pits=0,int Spikes=0,int Traps=0,int Patterns=0,string Theme=null);
    internal Purpose Role(int p)=>Roles.GetValueOrDefault(p);
    internal Dictionary<int,Chamber> Furnish(Settings settings,byte floor,byte[] header,
        List<Patrol> patrols,Func<int,int> doorSlot,HashSet<int> stairs=null)
    {
        var rooms=new Dictionary<int,Chamber>();
        var distances=Distances();
        int far=distances.Where(q=>q.Key!=Start && Role(q.Key)==Purpose.Auto)
            .OrderByDescending(q=>q.Value).ThenBy(q=>q.Key).Select(q=>q.Key).DefaultIfEmpty(-1).First();
        foreach(int p in Rooms.OrderBy(p=>p))
        {
            int key=unchecked(settings.Seed*17123+p*93827+Variation*38671);
            var rng=new Random(key);var decor=new Random(key^32711);var enemies=new Random(key^97531);var hazards=new Random(key^51317);
            var shape=new RoomShape{FloorByte=floor,LayoutByte=7<<2};
            var h=(byte[])header.Clone();
            var sides=Sides(p);
            foreach(int s in sides)shape.Doors[2].Add(new RoomDoor((Facing)s,doorSlot(s),RoomDoorType.Normal));
            var pieces=shape.Objects[0];
            var guards=new List<RmSprite>();
            bool entry=p==Start;
            int lootRoll=rng.Next(100),enemyRoll=rng.Next(100);
            bool treasure=Role(p)==Purpose.Treasure || !entry && Role(p)==Purpose.Auto &&
                (p==far && settings.Treasure>0 || lootRoll<settings.Treasure);
            bool patrol=Role(p)==Purpose.Guard || !entry && Role(p)==Purpose.Auto && enemyRoll<settings.Enemies;
            if(!entry && Role(p)!=Purpose.Rest && stairs?.Contains(p)!=true && !Styles.ContainsKey(p)
                && settings.Patterns>=2 && settings.Carving>0 && hazards.Next(100)<settings.Carving)
            {
                rooms[p]=PatternRoom(p,settings,key,shape,h,patrols,treasure,patrol,p==far,rng);
                continue;
            }
            int layout=Styles.GetValueOrDefault(p,settings.Style);
            if(entry || settings.Decor<=0)layout=0;
            else if(layout==0 && settings.Carving>0 && hazards.Next(100)<settings.Carving)layout=10;
            else layout=DungeonArchitecture.Choose(layout,key,p,sides);
            int style=layout==0?0:layout-1;
            var masses=DungeonArchitecture.Plan(layout,key,sides,stairs?.Contains(p)==true);
            var barriers=masses.ToList();
            string name=entry?"Entrance":Role(p)==Purpose.Rest?"Sanctuary":treasure?"Treasury":
                patrol?"Guard room":style switch {0=>"Gallery",1=>"Cloister",_=>"Vault"};
            // Use the room's own high wall and ceiling pieces to make
            // solid piers. Their faces look outward into the walkable hall.
            void Piece(int id,int x,int y,int size=0)=>pieces.Add(RoomObjectBytes.Make(1,id,x,y,size/4,size%4));
            void Pot(int x,int y)=>pieces.Add(RoomObjectBytes.Make(3,0x2f,x,y));
            void Pier(int x,int y,int w,int depth)=>DungeonArchitecture.Wall(pieces,new(x,y,w,depth));
            void Runner(int x,int top,int bottom)
            {
                for(int y=top;y<bottom;y+=4)Piece(0x33,x,y,1);
                for(int y=top;y<bottom;y+=16)
                {
                    int len=Math.Min(16,bottom-y);
                    Piece(0x71,x,y,len-4);Piece(0x71,x+7,y,len-4);
                }
                Piece(0x34,x,top,4);Piece(0x34,x,bottom-1,4);
            }
            // Keep the central crossing and the front of the chest clear.
            if(settings.Decor>0 && layout<=3)
            {
                bool mirror=decor.Next(2)==1;
                if(style==0 && !treasure && (entry || settings.Decor>40))
                {
                    int top=sides.Contains(0)?8:20,bottom=sides.Contains(1)?56:44;
                    Runner(28,top,bottom);
                }
                if(treasure && settings.Decor>25)
                    Runner(style==0?19:20,18,26);
                for(int j=0;j<2;j++)
                for(int i=0;i<2;i++)
                {
                    // Reserve an alcove rather than obstructing the north door.
                    if(i==1 && j==0 && stairs?.Contains(p)==true)continue;
                    bool prominent=(i==j)==mirror;
                    int x=i==0?14:48,y=j==0?14:46;
                    bool block=style==1 && (prominent || settings.Decor>=60) || style==2 && prominent;
                    if(block)
                    {
                        int wide=style==1 || i==0 && j==0?12:16;
                        int tall=style==2?12:16;
                        Pier(i==0?8:56-wide,j==0?10:54-tall,wide,tall);
                        if(settings.Decor>35)Piece(0x39,i==0?24:38,j==0?12:48);
                        if(settings.Decor>70 && (i!=0 || j!=0))Pot(i==0?24:38,j==0?21:41);
                        continue;
                    }
                    if(decor.Next(100)<settings.Decor || entry || style==2)
                    {
                        Piece(0x39,x,y);
                        if(settings.Decor>35)Piece(0x39,x,j==0?22:38);
                        if(style==2 || settings.Decor>75)Piece(0x38,i==0?20:42,y);
                    }
                    if(decor.Next(100)<settings.Decor)
                    {
                        int px=i==0?10:52,py=j==0?20:40;
                        Pot(px,py);
                        if(settings.Decor>65)Pot(px+(i==0?2:-2),py);
                    }
                }
            }
            if(layout>=4)
            {
                foreach(var m in masses)DungeonArchitecture.Wall(pieces,m);
                if(settings.Decor>40 && layout is 5 or 7 or 9)Runner(28,26,42);
                if(settings.Decor>35)
                {
                    // Give each plan a focal point away from the crossing and chest.
                    (int x,int y)[] detail=layout switch
                    {
                        4=>[(12,24),(16,24),(46,38),(50,38)],
                        5=>[(14,16),(48,16),(14,46),(48,46)],
                        6=>[(24,44),(38,18)],
                        7=>[(24,14),(38,14),(24,34),(38,34)],
                        8=>[(14,20),(38,36),(48,36)],
                        _=>[(24,12),(24,25)]
                    };
                    foreach(var (x,y) in detail)
                    {
                        if(masses.Any(m=>m.Covers(x-1,y-1,4,4)) || stairs?.Contains(p)==true && x>=36 && y<30)continue;
                        Piece(layout is 4 or 6?0x38:0x39,x,y);
                        barriers.Add(new(x,y,2,4));
                    }
                }
                if(!entry && !treasure && !patrol && Role(p)!=Purpose.Rest)name=DungeonArchitecture.Styles[layout-1];
            }
            ReceiptId? prize=null;
            if(treasure)
            {
                pieces.Add(RoomObjectBytes.Make(3,0x19,22,20));
                ReceiptId[] supplies=[ReceiptId.TwentyRupees,ReceiptId.FiftyRupees,ReceiptId.ThreeBombs,ReceiptId.TenArrows];
                prize=settings.Loot switch {1=>ReceiptId.TwentyRupees,2=>ReceiptId.ThreeBombs,3=>ReceiptId.TenArrows,
                    _=>p==far?ReceiptId.FiftyRupees:supplies[rng.Next(supplies.Length)]};
            }
            // Independent, deterministic hazard pass. Keep all door approaches,
            // the center crossing, both key-chest positions, and stair access safe.
            bool challenge=!entry && Role(p)!=Purpose.Rest && stairs?.Contains(p)!=true;
            int pitCount=0,spikeCount=0,trapCount=0;
            bool SafeZone(int x,int y,int w,int h)
            {
                if(x<10 || y<10 || x+w>54 || y+h>54)return false;
                if(x<36 && x+w>27 || y<36 && y+h>27)return false;
                if(x<37 && x+w>19 && y<26 && y+h>17)return false;
                if(barriers.Any(m=>m.Covers(x-2,y-2,w+4,h+4)))return false;
                // Small objects and pots have a safe buffer around their anchor.
                return !pieces.Any(o=>o.X>=x-4 && o.X<x+w+2 && o.Y>=y-4 && o.Y<y+h+2);
            }
            bool Hazard(int id,int size)
            {
                var cells=(from y in Enumerable.Range(0,11) from x in Enumerable.Range(0,11)
                           select (x:10+x*4,y:10+y*4))
                    .Where(c=>SafeZone(c.x,c.y,size,size)).OrderBy(_=>hazards.Next()).ToArray();
                if(cells.Length==0)return false;
                var c=cells[0];
                if(id==0xa4){int n=size-4;pieces.Add(RoomObjectBytes.Make(1,id,c.x,c.y,n>>2,n&3));}
                else pieces.Add(RoomObjectBytes.Make(1,id,c.x,c.y,size/4-1,size/4-1));
                barriers.Add(new(c.x-2,c.y-2,size+4,size+4));
                return true;
            }
            if(challenge)
            {
                if(hazards.Next(100)<settings.Pits && (Hazard(0xa4,8)||Hazard(0xa4,4)))pitCount++;
                if(hazards.Next(100)<settings.Pits/3 && Hazard(0xa4,4))pitCount++;
                if(hazards.Next(100)<settings.Spikes && Hazard(0xdf,4))spikeCount++;
                if(hazards.Next(100)<settings.Spikes/2 && Hazard(0xdf,4))spikeCount++;
            }
            bool trap=challenge && hazards.Next(100)<settings.Traps;
            var eligible=patrols.Where(g=>!patrol || g.Types.Length>0).ToArray();
            if(trap && eligible.Any(g=>g.Traps is {Length:>0}))
                eligible=eligible.Where(g=>g.Traps is {Length:>0}).ToArray();
            if((patrol || trap) && eligible.Length!=0)
            {
                var pool=eligible[enemies.Next(eligible.Length)];
                h[3]=pool.Sheet;
                (int x,int y)[] sites=[(18,12),(12,18),(18,18),(13,13),(9,16),(22,15)];
                if(layout>=4)
                    sites=[..sites,(15,14),(16,17),(14,16),(17,15),(15,19),(16,12),(13,11),(20,17)];
                int limit=Math.Min(sites.Length,1+settings.Enemies/25);
                // Keep guards clear of both arrival tiles in a stair chamber.
                foreach(var (x,y) in sites.Where(s=>patrol && pool.Types.Length>0 && (stairs?.Contains(p)!=true || s.x<18 || s.y>16))
                    .Where(s=>!barriers.Any(m=>m.Covers(s.x*2-1,s.y*2-1,4,4)))
                    .OrderBy(_=>enemies.Next()).Take(enemies.Next(1,limit+1)))
                    guards.Add(new RmSprite((byte)y,(byte)x,pool.Types[enemies.Next(pool.Types.Length)]));
                if(trap && pool.Traps is {Length:>0})
                {
                    var trapSites=sites.Where(s=>!guards.Any(g=>Math.Abs(g.X-s.x)+Math.Abs(g.Y-s.y)<3))
                        .Where(s=>s.x is >=10 and <=22 && s.y is >=11 and <=21 &&
                            !barriers.Any(m=>m.Covers(s.x*2-1,s.y*2-1,4,4)))
                        .Where(s=>!pieces.Any(o=>Math.Abs(o.X-s.x*2)<4 && Math.Abs(o.Y-s.y*2)<4))
                        .OrderBy(_=>hazards.Next()).ToArray();
                    foreach(var (x,y) in trapSites)
                    {
                        if(guards.Any(g=>Math.Abs(g.X-x)+Math.Abs(g.Y-y)<3))continue;
                        guards.Add(new RmSprite((byte)y,(byte)x,pool.Traps[hazards.Next(pool.Traps.Length)]));trapCount++;
                        if(trapCount>=1+(settings.Traps>=85?1:0))break;
                    }
                }
            }
            if(challenge && !treasure && !patrol && (pitCount+spikeCount+trapCount)>0)
                name=pitCount>0?"Pit chamber":spikeCount>0?"Spike hall":"Trap room";
            rooms[p]=new(name,shape,h,guards,prize){Architecture=layout>=4?DungeonArchitecture.Styles[layout-1]:null,
                PitsHurt=pitCount>0,PitCount=pitCount,SpikeCount=spikeCount,TrapCount=trapCount};
        }
        return rooms;
    }
}
