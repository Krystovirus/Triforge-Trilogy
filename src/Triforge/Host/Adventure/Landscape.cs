using System;
using static Triforge.Host.AtlasSky;

namespace Triforge.Host.Adventure;

// Bake one region at a time. Geometry and collision remain in the cartridge's 16px grid.
internal sealed class Landscape
{
    internal const int Unit=24, Width=World.Width*Unit;
    internal readonly int Height;
    internal readonly uint[] Pixels;
    readonly byte[] map;
    readonly int rows;
    static uint Ink(int rgb) => 0xff000000u | (uint)(rgb&255)<<16 | (uint)(rgb&0xff00) | (uint)(rgb>>16);
    static readonly uint[] soil=Array.ConvertAll(new[]{
        0xb7b05a,0x86724f,0xb6a876,0x3268ae,0xe4b565,0x6ab751,0x39874b,0x628a68,
        0x889c73,0xd4a660,0xb73b29,0x977044,0x2858a1,0x3886bc,0x779c50,0x72954c
    },Ink);
    int At(int x,int y) => map[Math.Clamp(y,0,rows-1)*World.Width+Math.Clamp(x,0,World.Width-1)];
    static int Family(int id) => id switch { 0 or 2 or 14 or 15 => 5, 1 => 11, 3 or 13 => 12, _=>id };
    static int Ripple(int v) => (Math.Abs((v&15)-8)+Math.Abs(((v+4)&31)-16))/4-3;

    internal Landscape(byte[] cells)
    {
        map=cells;
        rows=cells.Length/World.Width;
        Height=rows*Unit;
        Pixels=new uint[Width*Height];
        for (int y=0;y<Height;y++)
        for (int x=0;x<Width;x++)
        {
            int u=Math.Clamp(x+Ripple(y),0,Width-1), v=Math.Clamp(y+Ripple(x),0,Height-1);
            int i=u/Unit, j=v/Unit, id=At(i,j), kind=Family(id);
            int l=u%Unit, t=v%Unit, r=Unit-1-l, b=Unit-1-t;
            int west=Family(At(i-1,j)), east=Family(At(i+1,j));
            int north=Family(At(i,j-1)), south=Family(At(i,j+1));
            int side=Math.Min(west==kind?64:l,east==kind?64:r);
            int up=north==kind?64:t, down=south==kind?64:b;
            int edge=Math.Min(side,Math.Min(up,down));
            // Inside corners also border land, even with water in both cardinal neighbours.
            if (kind==12)
            {
                int a=Math.Min(l,r), z=Math.Min(t,b);
                if (Family(At(i+(l<r?-1:1),j+(t<b?-1:1)))!=12)
                    edge=Math.Min(edge,Math.Max(a,z)+(Math.Min(a,z)+1)/2+1);
                if (side<8 && Math.Min(up,down)<8)
                    edge=Math.Min(edge,(side+Math.Min(up,down)-5)*2/3);
                if (edge<0) { Pixels[y*Width+x]=soil[l<r?west:east]; continue; }
            }
            int seed=Seed(x/3,y/2), noise=seed%31;
            uint c=soil[kind];
            switch (kind)
            {
                case 11:
                    int d=Math.Min(Math.Min(up*3,side*2),down);
                    if (d<12)
                    {
                        c=Ink(d switch { 0=>0x392d37, 1=>0x684338, 2 or 6=>0x805136,
                            3 or 7=>0xa06b40, 4 or 8=>0xc58b50, 5 or 9=>0x885735, 10=>0x674537, _=>0xe7be70 });
                        if (side*2==d && l>r) c=Mix(c,Ink(0x291e36),68);
                    }
                    else c=Ink(noise<3?0xb4804c:noise<7?0xc38d50:0xd39e5e);
                    break;
                case 12:
                    c=edge switch { 0=>Ink(0x293740), 1=>Ink(0x674838), 2=>Ink(0xb8834f),
                        3=>Ink(0x42343a), 4=>Ink(0x83dfdc), <8=>Ink(0x348ab7), _=>soil[id] };
                    if (edge>4)
                    {
                        int light=(int)(Cloud(x/2,y)&255)-160;
                        c=Mix(c,Ink(0x61bce9),light*2/3);
                        if (noise<2 && (y&1)==0) c=Mix(c,Ink(0xb7f8ff),60);
                    }
                    break;
                case 7: c=Ink(edge<2?0x47724d:noise<6?0x4e7965:0x688d66); break;
                case 10: c=Ink(edge<2?0x52293a:noise<5?0xffbe48:noise<14?0xec592a:0xb33829); break;
                case 9: case 4:
                    if(edge<2) c=Ink(edge==0?0x809747:0xbb904d);
                    else if(noise<3) c=Mix(c,Ink(0x754133),54);
                    break;
                default:
                    if ((north==11 && t<5) || (west==11 && l<3) || (north==6 && t<3))
                        c=Mix(c,Ink(0x113f43),76);
                    else if(kind==5 && edge<2) c=Ink(0x519645);
                    else if(noise<4) c=Mix(c,Ink(0xbdda5b),31);
                    break;
            }
            Pixels[y*Width+x]=c;
        }
        for(int y=0;y<rows;y++)
        for(int x=0;x<World.Width;x++)
        {
            int cx=x*Unit+12, cy=y*Unit+12, id=At(x,y);
            for (int k=0;k<6;k++)
            {
                int n=Seed(cx+k,cy), px=cx+n%19-9, py=cy+(n>>8)%19-9;
                if(id==5 || id==7)
                {
                    int dark=id==7?0x275549:0x398343;
                    Bar(px-1,py,3,1,dark); Bar(px-2,py-1,1,1,dark); Bar(px+1,py-2,1,2,dark);
                    Bar(px,py-1,1,1,0x9bdb62);
                    if(n%7==0) { Bar(px-1,py-2,3,1,0xfff7ce); Bar(px,py-3,1,2,0xffc442); }
                }
                if(id==4 || id==9 || id==11)
                {
                    Bar(px,py,2,1,id==11?0x97683c:0xb88651);
                    Bar(px+1,py-1,2,1,id==11?0xebbc72:0xf0cd88);
                }
            }
        }
        for(int y=0;y<rows;y++)
        for(int x=0;x<World.Width;x++)
        {
            int cx=x*Unit+12, cy=y*Unit+12;
            switch(At(x,y))
            {
                case 0: House(cx-5,cy-3); House(cx+5,cy+4); break;
                case 1:
                    Oval(cx,cy+1,10,9,0x513138); Oval(cx,cy+2,9,8,0xe0b476);
                    Oval(cx,cy+3,7,7,0x362438); Bar(cx-7,cy+3,15,7,0x241d2d);
                    Bar(cx-8,cy+9,17,2,0xc79955); break;
                case 2: Castle(cx,cy); break;
                case 3:
                    bool vertical=Family(At(x-1,y))==12 && Family(At(x+1,y))==12 &&
                                  (Family(At(x,y+1))!=12 || Family(At(x,y-1))!=12);
                    for(int i=-12;i<=12;i++) for(int j=-7;j<=7;j++)
                    {
                        int color=Math.Abs(j) switch {7=>0x432933,6=>0xffce73,5=>0x855337,_=>(i+12)%4==0?0x825131:0xc48343};
                        Bar(cx+(vertical?j:i),cy+(vertical?i:j),1,1,color);
                    }
                    break;
                case 6:
                    for(int j=-1;j<=1;j++) for(int i=0;i<2;i++)
                        Tree(cx-6+i*12+(j==0?3:-1),cy+j*8,Seed(cx+i,cy+j));
                    break;
                case 8:
                    for(int j=-1;j<=1;j+=2) for(int i=-1;i<=1;i+=2)
                    {
                        int a=cx+i*5, b=cy+j*5;
                        Oval(a,b,3,4,0x344452); Bar(a-3,b,7,5,0x344452);
                        Oval(a,b,2,3,0xd2caaa); Bar(a-2,b,5,4,0x999e96);
                        Bar(a-1,b,3,1,0x585874); Bar(a,b-1,1,4,0x585874);
                    }
                    break;
                case 14: Oval(cx,cy+1,9,8,0x35384c); Oval(cx,cy,8,7,0x767789);
                    Oval(cx-2,cy-2,6,4,0xb8bfbd); Oval(cx-4,cy-3,3,1,0xffffda); break;
                case 15: for(int i=-1;i<=1;i++) Bar(cx-9,cy+i*4,19,2,0x382333);
                    Oval(cx,cy,6,7,0x301f38); Bar(cx-3,cy-1,2,2,0xff6a45); Bar(cx+2,cy-1,2,2,0xff6a45); break;
            }
        }
    }

    void Bar(int x,int y,int w,int h,int rgb)
    {
        int l=Math.Max(0,x),r=Math.Min(Width,x+w);
        if(l>=r) return;
        for(int j=Math.Max(0,y);j<Math.Min(Height,y+h);j++) Array.Fill(Pixels,Ink(rgb),j*Width+l,r-l);
    }
    void Oval(int cx,int cy,int rx,int ry,int rgb)
    {
        for(int y=-ry;y<=ry;y++)
        {
            int w=(int)Math.Round(rx*Math.Sqrt(1-y*y/(double)(ry*ry)));
            Bar(cx-w,cy+y,2*w+1,1,rgb);
        }
    }
    void Tree(int x,int y,int n)
    {
        x+=n%3-1;
        Oval(x+1,y+4,7,3,0x245741);
        Bar(x-1,y+2,3,5,0x50342e);
        Oval(x,y-1,6,6,0x173e38);
        for(int i=-1;i<=1;i++)
        {
            int u=x+3*i,v=y-Math.Abs(i)*2;
            Oval(u,v,3,3,0x256342);
            Oval(u-1,v-1,2,2,0x3e954b);
        }
        Oval(x,y-4,4,3,0x337f49);
        Oval(x-1,y-5,3,2,n%2==0?0x66af4c:0x51a854);
        Bar(x-3,y-6,3,1,0xafdb64); Bar(x+1,y-4,1,1,0x96ce51);
    }
    void House(int x,int y)
    {
        Bar(x-6,y-3,13,11,0x492f39); Bar(x-5,y,11,6,0xf2c080);
        Bar(x-2,y+2,4,5,0x614032); Bar(x+3,y+1,2,3,0x587599);
        for(int i=0;i<7;i++)
        {
            int w=4+i/2;
            Bar(x-w,y-6+i,2*w+1,1,0x512d35);
            Bar(x-w+1,y-6+i,2*w-1,1,i==0?0xffb35a:i%2==0?0xa03932:0xdb5140);
        }
    }
    void Castle(int x,int y)
    {
        Oval(x,y+9,13,4,0x6e6a46);
        Bar(x-11,y-6,23,17,0x3b3546); Bar(x-10,y-5,21,15,0xc1ac8e);
        for(int i=-1;i<=1;i++)
        {
            int a=x+i*8,b=y-(i==0?7:2);
            Bar(a-4,b-4,9,13,0x413b52); Bar(a-3,b-4,7,12,0xffddaa);
            Bar(a+1,b-4,3,12,0xb88667); Bar(a-1,b+1,2,4,0x3f3c55);
            for(int j=0;j<=7;j++)
            {
                int w=j*5/7;
                Bar(a-w,b+j-11,2*w+1,1,0x352843);
                if(w>0) { Bar(a-w+1,b+j-11,2*w-1,1,0x99403e); Bar(a-w+1,b+j-11,w,1,0xf7673b); }
            }
            Bar(a,b-12,1,3,0xffd469);
        }
        Bar(x-4,y+2,9,9,0xe9cc99); Oval(x,y+6,3,4,0x403347); Bar(x-3,y+6,7,5,0x403347);
        Bar(x-5,y+10,11,1,0xf8dfa0);
    }
}
