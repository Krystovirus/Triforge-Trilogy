using Triforge.Api;

namespace Triforge.Editor.Engine;

// Generate the navigable space first, then compile its complementary stone
// mask using the same native wall/corner compiler as room Paint.
internal sealed class DungeonSilhouette
{
    internal readonly HashSet<int> Floor=new(), Spine=new();
    private readonly Random _rng;
    private static int Cell(int x,int y)=>y*8+x;
    private static int X(int p)=>p%8;
    private static int Y(int p)=>p/8;
    private static IEnumerable<int> Near(int p)
    {
        int x=X(p),y=Y(p);
        if(x>1)yield return p-1;if(x<6)yield return p+1;
        if(y>1)yield return p-8;if(y<6)yield return p+8;
    }
    private void Rect(int x,int y,int w,int h)
    {
        for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)
            if(i is >=1 and <=6 && j is >=1 and <=6)Floor.Add(Cell(i,j));
    }
    private void Connect(int x,int y)
    {
        int start=Cell(x,y);
        if(Floor.Contains(start))return;
        // Short orthogonal route to the carved space, with a seeded tie-break.
        var back=new Dictionary<int,int>{{start,-1}};
        var q=new Queue<int>();q.Enqueue(start);
        while(q.TryDequeue(out int p))
        {
            if(Floor.Contains(p))
            {
                for(int n=p;n>=0;n=back[n])Floor.Add(n);
                return;
            }
            foreach(int n in Near(p).OrderBy(_=>_rng.Next()))if(back.TryAdd(n,p))q.Enqueue(n);
        }
    }
    private void Lobe(int x,int y,int w,int h)
    {
        // Join to an existing chamber before cutting a new lobe.
        Connect(x,y);Rect(x,y,w,h);
    }
    private void Protect(int p,int goal)
    {
        var back=new Dictionary<int,int>{{p,-1}};
        var q=new Queue<int>();q.Enqueue(p);
        while(q.TryDequeue(out int a))
        {
            if(a==goal){for(int n=a;n>=0;n=back[n])Spine.Add(n);return;}
            foreach(int b in Near(a).Where(Floor.Contains))if(back.TryAdd(b,a))q.Enqueue(b);
        }
    }
    internal DungeonSilhouette(int seed,int kind,int[] sides)
    {
        _rng=new(seed^0x4631a);
        // Chest and key-chest approaches are reserved even when the room's
        // loot is assigned later. Establish a core for the original room camera.
        Rect(2,2,3,2);
        bool flip=_rng.Next(2)==0;
        void Bay(int x,int y,int w,int h)=>Lobe(flip?7-x-w+1:x,y,w,h);
        switch(kind)
        {
            case 0: // split chasm: broad lower wings with a narrow connecting throat
                Bay(1,4,2,3);Bay(5,4,2,3);Lobe(3,5,2,2);Bay(1,1,2,2);break;
            case 1: // switchback: two offset halls joined by a bending passage
                Bay(1,1,2,3);Bay(4,4,3,2);Bay(2,6,2,1);break;
            case 2: // actual loop: carve around an unexcavated central island
                Lobe(3,4,1,3);Lobe(3,6,4,1);Lobe(6,4,1,3);Lobe(4,3,3,1);
                Bay(1,1,2,2);break;
            case 3: // stepped chambers connected through diagonal-offset mouths
                Bay(1,1,3,2);Bay(5,3,2,2);Bay(2,5,3,2);break;
            case 4: // causeway: a tall central corridor between unequal side bays
                Lobe(3,4,2,3);Bay(1,3,2,3);Bay(5,4,2,2);Bay(4,1,2,1);break;
            default: // branching gallery: independent side pockets
                Bay(1,1,2,2);Bay(5,2,2,2);Bay(1,5,2,2);Lobe(4,5,2,2);break;
        }
        // Vary the outline with one or two connected recesses, not detached floor.
        foreach(int p in Floor.SelectMany(Near).Distinct().Where(p=>!Floor.Contains(p)).OrderBy(_=>_rng.Next()).Take(_rng.Next(1,4)).ToArray())
            Floor.Add(p);
        var exits=new List<int>();
        foreach(int side in sides)
        {
            (int x,int y)[] landing=side switch{0=>[(3,1),(4,1)],1=>[(3,6),(4,6)],2=>[(1,3),(1,4)],_=>[(6,3),(6,4)]};
            foreach(var (x,y) in landing){Connect(x,y);Spine.Add(Cell(x,y));exits.Add(Cell(x,y));}
        }
        // A route to the chest and every door must be kept clear by furnishing.
        int core=Cell(3,3);
        foreach(int p in exits)Protect(p,core);
        foreach(int p in new[]{Cell(2,2),Cell(3,2),Cell(4,2),Cell(2,3),Cell(3,3),Cell(4,3)})Spine.Add(p);
        // Keep door mouths wide and include the actual door's native frame.
        foreach(int side in sides)
            foreach(int p in side switch{0=>new[]{3,4},1=>new[]{59,60},2=>new[]{24,32},_=>new[]{31,39}})
                Floor.Add(p);
    }
    internal bool Fits(int x,int y,int w,int h,bool reserve=false)
    {
        if(x<8||y<8||x+w>56||y+h>56)return false;
        for(int j=y;j<y+h;j++)for(int i=x;i<x+w;i++)
        {
            int p=Cell(i/8,j/8);
            if(!Floor.Contains(p)||reserve&&Spine.Contains(p))return false;
        }
        return true;
    }
    internal IEnumerable<RoomObject> Walls()
    {
        var paint=new RoomPaint();
        // Fill the whole complement of the walkable outline, including the
        // original room edges. Only native door apertures are kept unpainted.
        for(int i=0;i<64;i++)if(!Floor.Contains(i))paint.Rock.Add(i);
        return paint.Compile();
    }
}
