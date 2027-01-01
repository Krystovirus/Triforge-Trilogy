using Triforge.Api;
using Level=Triforge.Editor.Views.MainWindow.DungeonWindow.Level;

namespace Triforge.Editor.Engine;

// Coordinates use the game's eight-pixel object grid. A mass is a solid ceiling
// surrounded by four outward-facing walls, with the project's own corner graphics.
internal static class DungeonArchitecture
{
    internal static readonly string[] Styles=["Column gallery","Cloister","Stone vault","Switchback","Twin aisles",
        "Spiral court","Long nave","Broken gallery","Crossroads","Carved chambers"];
    internal readonly record struct Mass(int X,int Y,int W,int H)
    {
        internal bool Covers(int x,int y,int w,int h)=>x<X+W && x+w>X && y<Y+H && y+h>Y;
    }
    internal static void Wall(List<RoomObject> parts,Mass m)
    {
        var (x,y,w,h)=m;
        void Edge(int id,int u,int v,int size)=>parts.Add(RoomObjectBytes.Make(1,id,u,v,size/4,size%4));
        if((x==0 || x+w==64) && (y==0 || y+h==64))
        {
            // Return the new wall into the two existing outer walls. The outside
            // corner points into the room, the other two are inside corners.
            bool west=x==0,north=y==0;
            int u=west?w-4:x,v=north?h-4:y;
            int ox=west?2:58,oy=north?4:58;
            RoomTemplates.Ceiling(parts,west?0:u+4,north?0:v+4,w-4,h-4);
            Edge(north?1:2,Math.Min(ox,u)+4,v,(Math.Abs(u-ox)-4)/2);
            Edge(west?0x61:0x62,u,Math.Min(oy,v)+4,(Math.Abs(v-oy)-4)/2);
            int side=(west?0:2)+(north?0:1);
            parts.Add(RoomObjectBytes.Make(2,side,ox,v));
            parts.Add(RoomObjectBytes.Make(2,side,u,oy));
            parts.Add(RoomObjectBytes.Make(2,4+side,u,v));
            return;
        }
        int right=x+w-4,bottom=y+h-4;
        parts.Add(RoomObjectBytes.Make(1,0xc0,x+4,y+4,(w-8)/4-1,(h-8)/4-1));
        Edge(2,x+4,y,(w-8)/2);Edge(1,x+4,bottom,(w-8)/2);
        Edge(0x62,x,y+4,(h-8)/2);Edge(0x61,right,y+4,(h-8)/2);
        parts.Add(RoomObjectBytes.Make(2,7,x,y));parts.Add(RoomObjectBytes.Make(2,6,x,bottom));
        parts.Add(RoomObjectBytes.Make(2,5,right,y));parts.Add(RoomObjectBytes.Make(2,4,right,bottom));
    }
    internal static int Choose(int requested,int seed,int cell,int[] sides)
    {
        if(requested>0)return requested;
        int[] pool=sides.Length switch
        {
            1=>[1,2,5,6,7,8],
            2 when sides.Contains(0) && sides.Contains(1)=>[2,4,4,5,7,8],
            2 when sides.Contains(2) && sides.Contains(3)=>[1,3,5,6,8,8],
            2=>[2,3,4,6,6,8],
            _=>[1,3,5,6,8,9,9]
        };
        return pool[new Random(unchecked(seed+cell*37003)).Next(pool.Length)];
    }
    internal static Mass[] Plan(int style,int seed,int[] sides,bool stairs)
    {
        bool mirror=(seed&1)!=0;
        Mass[] blocks=style switch
        {
            // The two staggered baffles make the path change sides twice.
            4=>[new(0,0,28,20),new(36,44,28,20),new(10,36,16,12),new(38,16,16,12)],
            5=>[new(16,26,12,16),new(36,26,12,16),new(0,0,20,16),new(44,0,20,16)],
            6=>[new(0,0,28,16),new(48,0,16,28),new(36,48,28,16),new(0,36,16,28),
                new(14,26,12,12),new(38,30,12,12)],
            7=>[new(0,0,20,28),new(44,0,20,28),new(0,40,28,24),new(36,40,28,24)],
            8=>[new(14,26,12,20),new(36,12,12,20),new(36,44,28,20),new(0,0,20,16)],
            9=>[new(0,0,20,28),new(36,0,28,28),new(0,36,28,28),new(36,36,28,28)],
            10=>Carved(seed),
            _=>[]
        };
        var kept=new List<Mass>();
        foreach(var raw in blocks)
        {
            var b=mirror?raw with {X=64-raw.X-raw.W}:raw;
            // Reserve the original chest, a second key chest, their approaches and
            // the staircase's native landing plus both assisted entry points.
            if(b.Covers(21,20,12,5))b=b.X==0?b with {W=20}:b with {W=12,X=b.X<32?8:44};
            if(sides.Contains(0) && b.Covers(29,6,6,6) || sides.Contains(1) && b.Covers(29,51,6,7))
                b=b with {W=20,X=b.X<20?8:36};
            if(stairs && b.Covers(39,10,10,19))continue;
            if(b.Covers(30,30,4,4) || kept.Any(k=>k.Covers(b.X,b.Y,b.W,b.H)))continue;
            kept.Add(b);
        }
        return kept.ToArray();
    }
    private static Mass[] Carved(int seed)
    {
        var r=new Random(seed^43891);
        var blocks=new List<Mass>();
        // Seeded asymmetrical shoulders; the middle remains freely passable. Ordinary
        // native walls/ceilings, so every part remains editable after generation.
        for(int q=0;q<4;q++)
        {
            if(r.Next(100)<18)continue;
            int w=16+4*r.Next(3),h=16+4*r.Next(3);
            blocks.Add(new(q%2==0?0:64-w,q<2?0:64-h,w,h));
        }
        return blocks.ToArray();
    }
    internal static void Dress(Level floor,int seed,int style,int decor)
    {
    }
}
