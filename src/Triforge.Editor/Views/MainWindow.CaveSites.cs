using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal const int CanopyBlock=-(MaxHill+1); // Signed rock levels use both signs.
    internal readonly record struct CaveCut(int Width,int Rows,bool Inset,bool Legacy=false);
    internal static int RockFace(DecorBook.Mark m,int tile,int upper,bool flat)
    {
        if(m==null || m.Tile!=tile || m.Terrain is not ("auto:hill" or "auto:cliff") ||
            m.Stamp!=null || m.Crown>=0 || m.Crossing!=null || m.Cascade!=null || m.Design!=null ||
            m.Plant!=0 || m.WaterArt || m.Trail || m.Ramp || upper!=m.Detail ||
            upper>=0 && upper<BookMap.OwnBase)return 0;
        int h=m.Terrain=="auto:cliff"?1:m.Rise;
        if(h is <1 or >MaxHill)return 0;
        // Negative cells are the top of the existing ledge. Both central
        // columns must be real wall tiles, never a shelf or a ramp.
        return m.Surface>0 || m.Surface<0 && !flat?h:-h;
    }
    private static readonly int[] CaveSizes=[8,6,4];
    internal static CaveCut CutAt(DungeonSite site,PixelPoint p)
    {
        var rock=site.Rock;
        int x=p.X,y=p.Y,w=site.Walk.GetLength(1),h=site.Walk.GetLength(0);
        if(x<0 || x+1>=w || y<2 || y+2>=h)return default;
        if(rock!=null && rock[y-1,x]>0 && rock[y-1,x+1]==rock[y-1,x])
        {
            for(int u=x;u<=x+1;u++)
            {
                if(rock[y,u]!=0 || !site.Clear[y,u] || !site.Walk[y,u] || !site.Walk[y+1,u] || !site.Walk[y+2,u])return default;
            }
            int rise=rock[y-1,x];
            foreach(int size in CaveSizes)
            {
                int left=x+1-size/2;
                if(left<0 || left+size>w || y<FrontDepth(size))continue;
                int rows=0;
                for(int row=1;row<=Math.Min(FrontDepth(size),rise+1);row++)
                {
                    bool clear=true;
                    for(int i=left;i<left+size;i++)
                        if(rock[y-row,i]!=rise && rock[y-row,i]!=-rise){clear=false;break;}
                    if(!clear)break;
                    rows++;
                }
                if(rows>=2)return new(size,rows,true);
            }
            return default;
        }
        foreach(int size in CaveSizes)if(FitsFront(site,p,size))return new(size,FrontDepth(size),false);
        return default;
    }

    internal static PixelPoint CaveSnap(DungeonSite site,PixelPoint p)
    {
        if(site.Rock==null || (uint)p.X>=site.Rock.GetLength(1) || (uint)p.Y>=site.Rock.GetLength(0) ||
           site.Rock[p.Y,p.X] is 0 or CanopyBlock)return p;
        for(int d=1;d<=Math.Max(4,FaceRows(MaxHill));d++)
        {
            var q=new PixelPoint(p.X,p.Y+d);
            if(site.Spots.Contains(q) && CutAt(site,q).Inset)return q;
            if(q.Y>=site.Rock.GetLength(0) || site.Rock[q.Y,q.X] is 0 or CanopyBlock)break;
        }
        return p;
    }

    internal static uint[][] CaveArt(PixelPoint at,CaveCut cut,Sanctum theme)
    {
        var art=CaveFront.Render(cut.Width,cut.Rows,theme,unchecked(at.X*731+at.Y*3923));
        // The first world planner recessed a four-by-four stone core
        // between two cliffs. Reface only the core, retaining both wings.
        if(cut.Legacy)foreach(var (x,y,i) in Panels(at,cut.Width))
            if(x<at.X-1 || x>at.X+2)art[i]=null;
        return art;
    }

    // Outcrops occupy only the painted 8px quadrants. A cave recessed into
    // an existing bank instead retains its exact lower layer and surface.
    internal static int CaveMask(uint[] pixels)
    {
        int mask=0;
        for(int q=0;q<4;q++)
        {
            int count=0;
            for(int y=0;y<8;y++)for(int x=0;x<8;x++)
                if(pixels[((q>>1)*8+y)*16+(q&1)*8+x]>>24>=128)count++;
            if(count>=28)mask|=1<<(4*q);
        }
        return mask;
    }
    internal static uint[] CaveLayer(uint[] rock,uint[] prior)
    {
        uint[] layer=(uint[])rock.Clone();
        if(prior!=null)for(int i=0;i<256;i++)if(layer[i]>>24<128)layer[i]=prior[i];
        return layer;
    }
    internal static Facade FitCave(Picture ground,PixelPoint at,CaveCut cut,Sanctum theme,int first,
        Func<int,int,uint[]> detail)
    {
        var raw=CaveArt(at,cut,theme);
        var art=FitGate(ground,at,raw);
        var masks=new int[art.Length];
        foreach(var (x,y,i) in Panels(at,cut.Width))
        {
            if(y==at.Y || raw[i]==null)continue;
            if(cut.Inset)art[i]=CaveLayer(raw[i],detail(x,y));
            else masks[i]=cut.Legacy?0x1111:CaveMask(raw[i]);
        }
        return new(at,art,first){Insets=cut.Inset,RockMasks=masks};
    }
    private Facade FitCave(DungeonSite site,Picture ground,PixelPoint at,CaveCut cut,Sanctum theme,int first)
    {
        var upper=UpperOf(site.Key);
        var own=OwnOf(site.Map.Id)?.Pictures;
        return FitCave(ground,at,cut,theme,first,(x,y)=>upper[y,x]<0?null:
            own?.ElementAtOrDefault(upper[y,x]-BookMap.OwnBase)??throw new InvalidOperationException("Missing cliff artwork."));
    }
    internal static DecorBook.Mark CaveMark(DecorBook.Mark m,int tile,int old,int foot,int first,int mask,bool inset)
    {
        string stamp="dungeon:"+first;
        if(inset)return m with {Stamp=stamp,Foot=0,Detail=tile};
        return new(tile,foot,"cave:mouth",stamp,old,Surface:mask,Rise:mask==0?0:1,
            HillBase:mask==0?0:old+1,Biome:m?.Biome??0,GroundSource:m?.GroundSource??0);
    }
}
