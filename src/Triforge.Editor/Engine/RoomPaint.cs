using Triforge.Api;

namespace Triforge.Editor.Engine;

/// <summary>Editable strokes compiled to the same objects as the room editor. Coordinates are 8 px tiles.</summary>
internal sealed class RoomPaint
{
    public sealed record Prop(int Family, int Id, int Sx, int Sy, int X, int Y, int W, int H, int X0, int Y0,string Look=null)
    {
        public bool Covers(int x, int y) => x >= X && y >= Y && x < X + W && y < Y + H;
    }

    public HashSet<int> Rock { get; set; } = new();       // 8 x 8 modules, each contains four native wall sections
    public Dictionary<int,int> Cuts { get; set; } = new(); // native floor placed over original wall sections
    public int[] Rim { get; set; } = []; // generated wall ends, kept for deterministic recompilation
    public bool JoinedWalls { get; set; }
    public Dictionary<int, int> Ground { get; set; } = new(); // 4 x 4 floor and pit blocks
    public Dictionary<int,string> FloorLooks { get; set; } = new();
    public HashSet<int> Across { get; set; } = new();
    public HashSet<int> Down { get; set; } = new();
    public List<Prop> Props { get; set; } = new();

    // Part of the draft's undo history. The applied value belongs to the room, across all layers.
    internal bool PitsHurt;
    internal bool HasPits => Ground.ContainsValue(0xa4);
    public RoomPaint Copy() => new() { Rock = new(Rock), Cuts = new(Cuts), Rim = Rim, JoinedWalls=JoinedWalls, Ground = new(Ground), FloorLooks=new(FloorLooks), Across = new(Across), Down = new(Down), Props = new(Props), PitsHurt=PitsHurt };
    public bool Same(RoomPaint other) => Rock.SetEquals(other.Rock) && Across.SetEquals(other.Across)
        && (Rock.Count==0 || JoinedWalls==other.JoinedWalls)
        && (!HasPits || PitsHurt==other.PitsHurt)
        && Cuts.Count == other.Cuts.Count && Cuts.All(p=>other.Cuts.GetValueOrDefault(p.Key)==p.Value)
        && FloorLooks.Count==other.FloorLooks.Count && FloorLooks.All(p=>other.FloorLooks.GetValueOrDefault(p.Key)==p.Value)
        && Down.SetEquals(other.Down) && Props.SequenceEqual(other.Props) && Ground.Count == other.Ground.Count
        && Ground.All(pair => other.Ground.TryGetValue(pair.Key, out int value) && value == pair.Value);
    internal static int Block(int x, int y) => (y / 8) * 8 + x / 8;
    internal static int Patch(int x, int y) => (y / 4) * 16 + x / 4;
    internal bool Solid(int x, int y) => Rock.Contains(Block(x,y));
    internal bool Pit(int x, int y) => Ground.GetValueOrDefault(Patch(x,y)) == 0xa4;

    // Stamp can change an object's graphics without changing any of its three bytes.
    // Read them back when reopening Paint so later strokes respect that choice.
    internal void ReadLooks(IEnumerable<RoomObject> objects)
    {
        foreach(var o in objects)
        {
            int family=RoomObjectBytes.Family(o),id=RoomObjectBytes.Id(o);
            string look=o.Look?.ToString();
            int index=Props.FindIndex(p=>p.Family==family && p.Id==id && p.X-p.X0==o.X && p.Y-p.Y0==o.Y);
            if(index>=0)Props[index]=Props[index] with {Look=look};
            if(family!=1 || !Ground.ContainsValue(id) || id==0xa4)continue;
            for(int y=0;y<=o.SizeY;y++)
            for(int x=0;x<=o.SizeX;x++)
            {
                int k=Patch(o.X,o.Y)+y*16+x;
                if(Ground.GetValueOrDefault(k)!=id)continue;
                if(look!=null)FloorLooks[k]=look;else FloorLooks.Remove(k);
            }
        }
    }

    internal void EraseRail(int x, int y)
    {
        // A native railing needs both end caps. Never leave invisible one-tile fragments behind.
        int at=y*64+x;
        if(Across.Remove(at))
        {
            for(int i=x-1;i>=0 && Across.Remove(y*64+i);i--) { }
            for(int i=x+1;i<64 && Across.Remove(y*64+i);i++) { }
        }
        if(Down.Remove(at))
        {
            for(int i=y-1;i>=0 && Down.Remove(i*64+x);i--) { }
            for(int i=y+1;i<64 && Down.Remove(i*64+x);i++) { }
        }
    }

    // Never infer authorship from a type or position. Rebuild only the exact command range we last emitted.
    internal sealed record Frame(byte Original, byte Applied, int[] Bytes)
    {
        internal IEnumerable<RoomObject> Objects => Bytes.Select(Unpack);
    }
    internal sealed record Saved(int Start, int[] Bytes, RoomPaint Plan, Frame Frame = null)
    {
        internal bool Matches(List<RoomObject> objects) => Start >= 0 && Bytes is {Length: > 0} && Plan != null &&
            (Frame==null || Frame.Bytes is {Length: > 0} && Start>=Frame.Bytes.Length && objects.Take(Frame.Bytes.Length).Select(Pack).SequenceEqual(Frame.Bytes)) &&
            Start <= objects.Count - Bytes.Length && objects.Skip(Start).Take(Bytes.Length).Select(Pack).SequenceEqual(Bytes);
    }
    internal static int Pack(RoomObject o) => o.B0 << 16 | o.B1 << 8 | o.B2;
    private static RoomObject Unpack(int b) => RoomObject.FromStored((byte)(b>>16),(byte)(b>>8),(byte)b);

    internal List<RoomObject> Compile()
    {
        var parts = JoinedWalls ? new List<RoomObject>() : Rim.Select(Unpack).ToList();
        var ground = new Dictionary<int,int>(Cuts);
        foreach(var p in Ground)ground[p.Key]=p.Value;
        // Place floors first. A painted wall temporarily covers a surface, carving reveals it again.
        for (int y=0; y<16; y++)
        for (int x=0; x<16; x++)
        {
            if (!ground.TryGetValue(y*16+x,out int id)) continue;
            var look=FloorLooks.GetValueOrDefault(y*16+x);
            bool Fits(int u,int v) => u < 16 && v < 16 && ground.GetValueOrDefault(v*16+u) == id && FloorLooks.GetValueOrDefault(v*16+u)==look;
            int w=1, h=1;
            while (w<4 && Fits(x+w,y)) w++;
            if (id == 0xa4)
            {
                while (h<w && Enumerable.Range(0,h+1).All(i => Fits(x+i,y+h) && Fits(x+h,y+i))) h++;
                w=h;
                int size=4*w-4;
                parts.Add(RoomObjectBytes.Make(1,id,4*x,4*y,size/4,size%4));
            }
            else
            {
                while (h<4 && Enumerable.Range(0,w).All(i=>Fits(x+i,y+h))) h++;
                parts.Add(RoomObjectBytes.Make(1,id,4*x,4*y,w-1,h-1) with {Look=RoomLook.Art(look)});
            }
            for(int v=0;v<h;v++) for(int u=0;u<w;u++) ground.Remove((y+v)*16+x+u);
        }
        Rails(parts,Across,false);
        Rails(parts,Down,true);
        foreach (var p in Props)
            parts.Add(RoomObjectBytes.Make(p.Family,p.Id,p.X-p.X0,p.Y-p.Y0,p.Sx,p.Sy) with {Look=RoomLook.Art(p.Look)});
        if(JoinedWalls)parts.AddRange(Rim.Select(Unpack));
        else BuildWalls(parts); // Older saved plans and the fallback when the original room cannot be traced.
        return parts;
    }

    private void BuildWalls(List<RoomObject> parts)
    {
        // A solid module is two sections wide so opposite wall faces can never collide.
        // Facing open floor on two sides makes a convex corner. A lone open diagonal makes a recess.
        bool Open(int x,int y) => (uint)x<16 && (uint)y<16 && !Rock.Contains((y/2)*8+x/2);
        var faces=new int[16,16];
        var corners=new List<RoomObject>();
        for (int y=0;y<16;y++)
        for (int x=0;x<16;x++)
        {
            if (Open(x,y)) continue;
            int dx=(x&1)==0?-1:1, dy=(y&1)==0?-1:1;
            bool horizontal=Open(x,y+dy), vertical=Open(x+dx,y);
            int side=(dx>0?0:2)+(dy>0?0:1);
            if (horizontal && vertical) corners.Add(RoomObjectBytes.Make(2,4+side,x*4,y*4));
            else if (horizontal) faces[y,x]=dy>0?1:2;
            else if (vertical) faces[y,x]=dx>0?0x61:0x62;
            else if (Open(x+dx,y+dy)) corners.Add(RoomObjectBytes.Make(2,side,x*4,y*4));
            else faces[y,x]=0xc0;
        }
        for (int y=0;y<16;y++)
        for (int x=0;x<16;x++)
        {
            int id=faces[y,x];
            if(id==0)continue;
            int w=1,h=1;
            if(id==0xc0)
            {
                while(w<4 && x+w<16 && faces[y,x+w]==id)w++;
                while(h<4 && y+h<16 && Enumerable.Range(x,w).All(i=>faces[y+h,i]==id))h++;
                RoomTemplates.Ceiling(parts,4*x,4*y,4*w,4*h);
            }
            else
            {
                if(id<=2) { while(w<7 && x+w<16 && faces[y,x+w]==id)w++; }
                else { while(h<7 && y+h<16 && faces[y+h,x]==id)h++; }
                int size=2*Math.Max(w,h);
                parts.Add(RoomObjectBytes.Make(1,id,x*4,y*4,size/4,size%4));
            }
            for(int v=0;v<h;v++)for(int u=0;u<w;u++)faces[y+v,x+u]=0;
        }
        parts.AddRange(corners);
    }

    // Thin rails have two end caps and a centre run. Split long lengths without losing a short tail.
    private static void Rails(List<RoomObject> parts, HashSet<int> tiles, bool vertical)
    {
        for(int line=0;line<64;line++)
        {
            int Key(int p)=>vertical?p*64+line:line*64+p;
            for(int at=0;at<64;)
            {
                if(!tiles.Contains(Key(at))) {at++;continue;}
                int start=at;
                while(at<64 && tiles.Contains(Key(at)))at++;
                if(at-start<4)continue;
                while(start<at)
                {
                    int len=at-start>19?Math.Min(19,at-start-4):at-start;
                    int size=len-4;
                    parts.Add(RoomObjectBytes.Make(1,vertical?0x69:0x22,vertical?line:start,vertical?start:line,size/4,size%4));
                    start+=len;
                }
            }
        }
    }
}
