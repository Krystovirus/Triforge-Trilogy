using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

// Only the water in a generated bank moves. World coordinates keep each crest
// in phase across tile seams. Frame zero is the saved static picture.
internal static class ShoreMotion
{
    internal const int Frames=8, Ticks=8;
    private static readonly int[] Tide={0,1,2,1,0,-1,-2,-1};
    internal static bool Wet(uint c)
    {
        int b=(int)(c>>16&255),g=(int)(c>>8&255),r=(int)(c&255);
        return c>>24>=128 && b>=105 && b-r>24 && b>=g+8;
    }
    internal static uint Water(uint c,int x,int y,int frame)
    {
        if(!Wet(c))return c;
        int r=(int)(c&255),g=(int)(c>>8&255),b=(int)(c>>16&255);
        int t=(x+2*y+(y>>3)*5)>>2;
        int drift=Tide[(t+frame)&7]-Tide[t&7];
        int level=drift*(r>125?12:g>120?6:2);
        // A narrow glint travels along the shelf. Its periodic position
        // advances an exact cycle in eight steps so there is no wrap jump.
        int Crest(int f)
        {
            int band=(x+3*y+(y>>2)*11-f*4)&31;
            int sweep=(y*2+x/3+Tide[(x>>3)&7]-f*2)&15;
            if(sweep<2 && band<13)return sweep==0?52:26;
            return band<4 && ((y+2*(x>>4))%5)==0 ? band==0?42:65 : 0;
        }
        if(g>115)level+=Crest(frame)-Crest(0)/3;
        static uint Adjust(int v)=> (uint)Math.Clamp(v,0,255);
        return 0xff000000|Adjust(b+level/2)<<16|Adjust(g+level)<<8|Adjust(r+level);
    }
}

// Only recognized native grove pieces use a grass matte. Keep arbitrary
// upper art (including opaque backgrounds and hand-painted roofs) intact.
internal static class FieldArt
{
    // Skull Woods' multi-tile tree shares its ground colour with enclosed
    // trunk and canopy pixels. A flat colour key punches holes in the tree.
    internal static readonly int[] SkullTreeIds=[2112,2113,2084,2085,2115,1960,1961,2109,2031,1967,1968,2074,1944,2041,2042,2092,1955,1981,1982,2396];
    internal static int SkullTreeIndex(int tile)=>Array.IndexOf(SkullTreeIds,tile);
    internal static bool SkullTreeLook(GraphicsRegistry gfx,int look)
    {
        if((look&0x40)==0)return false;
        if((look&127)==0x40)return true;
        return SkullTreeIds.All(t=>Enumerable.Range(0,4).All(q=>gfx.IsSamePicture((AreaId)look,(AreaId)0x40,t,q)));
    }

    internal static uint[][] SkullTreeSilhouette(GraphicsRegistry gfx,int look)
    {
        // Read the owner's native artwork with all colour indices present.
        // Transparency is defined by exterior-connected ground across the
        // entire 64x80 tree, never independently on individual map16 tiles.
        var opaque=new uint[64*80];
        var matte=gfx.TilePixels((AreaId)look,1990,false).ToHashSet();
        for(int t=0;t<20;t++)
        {
            var raw=gfx.TilePixels((AreaId)look,SkullTreeIds[t],false);
            var alpha=gfx.TilePixels((AreaId)look,SkullTreeIds[t],true);
            for(int k=0;k<256;k++)
            {
                if(alpha[k]==0)matte.Add(raw[k]);
                opaque[(t/4*16+k/16)*64+t%4*16+k%16]=raw[k]|0xff000000u;
            }
        }
        var seen=new bool[opaque.Length];var queue=new Queue<int>();
        void Add(int x,int y)
        {
            if((uint)x>=64||(uint)y>=80)return;
            int at=y*64+x;
            if(seen[at]||!matte.Contains(opaque[at]))return;
            seen[at]=true;queue.Enqueue(at);
        }
        for(int x=0;x<64;x++){Add(x,0);Add(x,79);}
        for(int y=0;y<80;y++){Add(0,y);Add(63,y);}
        while(queue.TryDequeue(out int at))
        {
            opaque[at]=0;int x=at%64,y=at/64;
            Add(x-1,y);Add(x+1,y);Add(x,y-1);Add(x,y+1);
        }
        var pieces=new uint[20][];
        for(int t=0;t<20;t++)
        {
            var tile=pieces[t]=new uint[256];
            for(int y=0;y<16;y++)Array.Copy(opaque,(t/4*16+y)*64+t%4*16,tile,y*16,16);
        }
        return pieces;
    }
    internal static bool Scenery(int tile)=>tile is
        174 or 175 or 126 or 127 or 176 or 20 or 21 or 168 or 137 or 28 or 29 or 118 or
        241 or 78 or 79 or 217 or 154 or 155 or 156 or 149 or 54 or 527 or 877 or 878 or 884 or 885;
}
