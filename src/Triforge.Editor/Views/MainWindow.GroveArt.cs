using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Keep the game's dark ink, original lighting and five-bit channel steps.
        // Deep leaf, sunlit leaf, new growth, rock, bud and highlight.
        private sealed record GroveInk(uint Deep,uint Leaf,uint Tip,uint Stone,uint Bud,uint Light);
        private static GroveInk Inks(uint a,uint b,uint c,uint d,uint e,uint f)=>
            new(Gem(a),Gem(b),Gem(c),Gem(d),Gem(e),Gem(f));
        private static readonly GroveInk[] GroveColors=[
            Inks(0x184828,0x287040,0x68a848,0x788870,0xc08838,0xf0c870),
            Inks(0x386028,0x689840,0xb0c860,0xa8b8a0,0xb09040,0xf0e098),
            Inks(0x903850,0xd87088,0xf0a0a8,0x988098,0xf8b0b8,0xffe0d8),
            Inks(0x104030,0x286840,0x609840,0x587058,0xa85028,0xf0b860),
            Inks(0x184840,0x307060,0x80a858,0x607868,0xb89050,0xe0c078),
            Inks(0x184050,0x386870,0x70a098,0x788898,0x8898b0,0xc0d8e0),
            Inks(0x605828,0x988038,0xc0a850,0xb87848,0xd05830,0xf8c060),
            Inks(0x305028,0x609038,0x98b850,0x889078,0xf0a830,0xffe890),
            Inks(0x382840,0x684068,0x985880,0x685068,0xb84058,0xf08870),
            Inks(0x402838,0x704038,0xa05838,0x605058,0xd85028,0xf8b850),
            Inks(0x183840,0x386060,0x589070,0x485868,0x48a8b0,0xa8f0c8)];
        private readonly Dictionary<(int family,int part,int variant),uint[]> _groveImages=new();
        private uint[] _fieldCrown;
        private uint[] FieldCrown()
        {
            if(_fieldCrown!=null)return _fieldCrown;
            var tree=new uint[64*80];
            uint matte=_regionTiles[48][0];
            for(int i=0;i<20;i++)
            {
                var tile=_regionTiles[59+i];
                for(int k=0;k<256;k++)
                    if(tile[k]!=matte)tree[(i/4*16+k/16)*64+i%4*16+k%16]=tile[k];
            }
            return _fieldCrown=tree;
        }
        private static bool FoliageInk(uint c)=>((c>>8)&255)>(c&255)+8 && ((c>>8)&255)>(c>>16&255);
        private static readonly uint BarkInk=Gem(0x282828);

        // A small pair of stepped leaves, a catkin, a bracket fungus, etc.
        // The same motif appears on trees, shrubs and the edge of a ledge.
        private static void Sprig(int family,int v,Action<int,int,uint> dot)
        {
            var c=GroveColors[family];
            int d=(v&1)==0?1:-1;
            void Put(int x,int y,uint color)=>dot(x*d,y,color);
            void Bud(int x,int y)
            {
                Put(x,y+1,c.Deep);Put(x-1,y,c.Bud);Put(x+1,y,c.Bud);
                Put(x,y-1,c.Bud);Put(x,y,c.Light);
            }
            switch(family)
            {
                case 1:
                    for(int i=0;i<2;i++)
                    {
                        int x=i*3-1,h=3+((v+i)&1);
                        for(int j=0;j<h;j++){Put(x,j,c.Bud);Put(x+1,j,j==h-1?c.Deep:c.Light);}
                    }
                    break;
                case 2:case 7:
                    Put(0,2,c.Deep);Put(-2,0,c.Light);Put(2,0,c.Light);
                    Put(0,-2,c.Light);Put(0,1,c.Light);Put(0,-1,c.Light);
                    Put(-1,0,c.Light);Put(1,0,c.Light);Put(0,0,c.Bud);
                    if((v&1)==0)Bud(3,-2);
                    break;
                case 3:
                    for(int x=-3;x<=3;x++)
                    {
                        int y=Math.Abs(x)/2;
                        Put(x,y+1,BarkInk);Put(x,y,c.Bud);
                        if(Math.Abs(x)<2)Put(x,y-1,c.Light);
                    }
                    break;
                case 4:case 10:
                    for(int j=0;j<5+v%4;j++)
                    {
                        int x=j/4;
                        Put(x,j,c.Deep);
                        if(j%2==0){Put(x-1,j,c.Leaf);Put(x-2,j-1,c.Tip);}
                        else {Put(x+1,j,c.Tip);Put(x+2,j-1,c.Leaf);}
                    }
                    if(family==10)Bud(1,5+v%4);
                    break;
                case 5:
                    for(int x=-4;x<=4;x++)
                    {
                        int y=Math.Abs(x)/2;
                        Put(x,y+1,c.Leaf);Put(x,y,c.Tip);
                        if(Math.Abs(x)<3)Put(x,y-1,c.Light);
                    }
                    break;
                case 6:
                    Put(0,1,c.Deep);Put(0,0,c.Tip);Put(-1,-1,c.Leaf);Put(-2,-2,c.Tip);
                    Put(1,-1,c.Leaf);Put(2,-1,c.Tip);Bud(1,-3);break;
                case 8:
                    for(int j=-3;j<=3;j++){Put(j,j/2,c.Deep);Put(j,j/2+1,BarkInk);}
                    Put(-2,-2,c.Tip);Put(2,-1,c.Tip);Bud(0,1);break;
                case 9:
                    for(int x=-2;x<=2;x++)
                    {
                        int h=4-Math.Abs(x)*2;
                        for(int j=0;j<=h;j++)Put(x,-j,j==h?c.Light:j>1?c.Bud:c.Tip);
                    }
                    break;
                default:
                    Put(-1,-1,c.Tip);Put(-2,-1,c.Tip);Put(1,-1,c.Leaf);
                    Bud(0,1);Put(0,2,c.Bud);break;
            }
        }

        // These are small, overlapping boughs, drawn at the same pixel scale
        // as the atlas. The last rows are broken shadows, not a solid rim.
        private static readonly string[] BroadBough=[
            "........11111.........",
            "......112333311.......",
            ".....1233455432111....",
            "...1123443333343331...",
            "..123433333233354321..",
            ".1233332232233333321..",
            ".12343222223332223321.",
            "123343333222222332321.",
            "123333233322223333321.",
            ".12222223322223322221.",
            ".1232222222222222211..",
            "..1122221122222111....",
            "....1111..122211......",
            "...........111........"];
        private static readonly string[] SideBough=[
            "........11111.......",
            "......112343311.....",
            "...1112345533341....",
            "..123443332233331...",
            ".1233333232233321...",
            ".13322222222333221..",
            "1232233343222223321.",
            "1222333322221222221.",
            ".11222222211.12211..",
            "...1222111....11....",
            "....111............."];
        private static readonly string[] FirBough=[
            "......11.............",
            ".....1331............",
            "...1124431...........",
            "..1233343211.........",
            ".1233223333211.......",
            ".12223223334331......",
            "12223332233343311....",
            "122222222233333321...",
            ".112221222233322331..",
            "...111.1122223222331.",
            ".........12221222221.",
            "..........111.1122211",
            "................111.."];
        private static readonly string[] FirTip=[
            ".....1.....",
            "....131....",
            "....141....",
            "...13431...",
            "...14321...",
            "..1343321..",
            ".12332331..",
            ".122223321.",
            "11223322311",
            "12233322221",
            ".112222211.",
            "...12211...",
            "....11....."];

        internal uint[] RegionalTree(int family,int variant,bool giant=false,bool crownOnly=false)
        {
            if(ClassicDark && family>=8)return ClassicTree(giant?96:64,giant?112:80);
            var key=(family,crownOnly?3:giant?1:0,variant);
            if(_groveImages.TryGetValue(key,out var image))return image;
            // Keep the two broad steps of the field canopy. The bright
            // colours of the shrubs are reserved for little blossoms.
            var ink=GroveColors[family];
            var (shade,lit)=family switch {
                1=>(0x406830u,0x508038u),2=>(0x984058u,0xc06078u),
                3=>(0x184830u,0x285838u),4=>(0x204838u,0x285848u),
                5=>(0x184048u,0x285858u),6=>(0x685828u,0x887030u),
                7=>(0x386028u,0x487830u),8=>(0x402840u,0x583050u),
                9=>(0x482838u,0x603038u),10=>(0x183840u,0x284848u),
                _=>(0x285830u,0x286840u)};
            ink=ink with {Deep=Gem(shade),Leaf=Gem(lit)};
            var source=FieldCrown();
            var art=new uint[64*80];
            int sign=(variant&1)==0?1:-1;
            bool willow=family is 4 or 10;
            bool windswept=family is 6 or 9;
            uint rim=BarkInk;
            uint shadow=Tint(rim,ink.Deep,49);
            uint light=Tint(ink.Leaf,ink.Tip,15);
            uint[] leaf=[0,shadow,ink.Deep,ink.Leaf,light,Tint(ink.Leaf,ink.Tip,26)];
            int J(int i)=>Fleck(variant*7+i,family,417)%5-2;
            void Pixel(int x,int y,uint color)
            {
                if((uint)x<64 && (uint)y<80)art[y*64+x]=color;
            }

            int offset=sign*(windswept?6:2)+J(18);
            var timber=new uint[64*80];
            if(family==0)
            {
                for(int k=56*64;k<source.Length;k++)
                    if(!FoliageInk(source[k]))timber[k]=source[k];
            }
            else DrawTimber(timber,family,variant);
            void Branch(string[] shape,int cx,int cy,int w,int h,int shift,bool flip)
            {
                for(int j=0;j<h;j++)
                {
                    var row=shape[j*shape.Length/h];
                    for(int i=0;i<w;i++)
                    {
                        int t=row[(flip?w-1-i:i)*row.Length/w]-'0';
                        if(t<1)continue;
                        int x=cx-w/2+i,y=cy-h/2+j;
                        if((uint)x>=64 || (uint)y>=80)continue;
                        if(t==1 && art[y*64+x]==0){Pixel(x,y,rim);continue;}
                        // The boundaries between two boughs are softer than
                        // the outer contour. Keep the highest glints scarce.
                        int index=t==1?shift<0?1:2:Math.Clamp(t+shift,1,5);
                        Pixel(x,y,leaf[index]);
                    }
                }
            }
            void Trail(int x,int y,int length,int side)
            {
                for(int i=0;i<length;i++)
                {
                    int xx=x+((i/6)&1)*side;
                    Pixel(xx+1,y+i,shadow);Pixel(xx,y+i,ink.Deep);
                    if(i%8==0 || i%8==1)
                    {
                        Pixel(xx-1,y+i,ink.Leaf);Pixel(xx-2,y+i-1,light);
                    }
                    if(i%8==4){Pixel(xx+1,y+i,ink.Leaf);Pixel(xx+2,y+i-1,ink.Deep);}
                }
                Pixel(x+side,y+length,ink.Deep);
            }
            if(family==5)
            {
                // A spruce is built branch by branch. Leave sky between the
                // lateral sprays and vary the length and pitch on opposite sides.
                for(int level=3;level>=0;level--)
                {
                    int yy=9+level*10;
                    for(int side=-1;side<=1;side+=2)
                    {
                        int n=level*2+side+1;
                        int reach=11+level*5+J(n);
                        int x=32+side*(reach/2+2);
                        Branch(FirBough,x,yy+5+J(n+4),reach+6,14+level,-1,side<0);
                        Branch(FirBough,x-side*3,yy+J(n)/2,reach+5,15+level,0,side<0);
                    }
                    Branch(FirTip,32+J(level+16),yy+3,13+level*3,18,0,level%2==0);
                }
                Branch(FirTip,32+J(12),8,12,16,0,false);
                for(int j=0;j<2;j++)
                {
                    int x=32+(j%2==0?-1:1)*(7+j*3),y=14+j*9+J(25+j);
                    Sprig(family,j,(u,v,c)=>{if(art[(y+v)*64+x+u]!=0)Pixel(x+u,y+v,c==ink.Light?light:ink.Leaf);});
                }
            }
            else
            {
                int baseY=windswept?32:willow?40:43;
                // Uneven lower fans behind the forks, with a hollow either
                // side of the trunk so the bark reads through the canopy.
                for(int i=0;i<3;i++)
                {
                    int x=13+19*i+J(10+i);
                    if(!windswept || i==1)
                        Branch(SideBough,x,baseY+J(i),i==1?29:25,17,-1,i==2);
                }
                if(willow)
                    for(int n=0;n<8;n++)
                    {
                        int x=7+n*7+J(n)/2;
                        Trail(x,33+J(n),12+Fleck(n,variant,48)%14,n%2==0?-1:1);
                    }
                // A compact crown for birch, spreading top for scrub, heavy
                // outward sweeping boughs for the old and weeping varieties.
                int spread=family==1?14:windswept?18:17;
                int squash=windswept?5:0;
                int top=family==6?18:family==9?14:family==1?9:11;
                void Pad(int i,int x,int y,int w,int h,int tone=0)
                {
                    x=Math.Clamp(x+J(i),w/2,64-(w+1)/2);
                    y=Math.Max(h/2,y+J(34+i));
                    Branch(i%3==1?SideBough:BroadBough,x,y,w,h,tone,(i+variant)%2==0);
                }
                Pad(0,31,top+13,37,27-squash,-1);
                Pad(1,32-spread,top+17,26,19-squash);
                Pad(2,32+spread,top+17,27,22-squash);
                if(!windswept)
                {
                    Pad(3,19,baseY-5,29,19);
                    Pad(4,43,baseY-6,31,20);
                    Pad(5,33,baseY,26,19,-1);
                }
                Pad(6,32-sign*11,top+5,28,21-squash);
                Pad(7,32+sign*12,top+7,29,21-squash);
                Pad(8,32+offset/2,top+16,30,21-squash);
                Pad(9,32-sign*3,top,28,19-squash);
                if(willow)
                    for(int n=0;n<5;n++)
                    {
                        int x=9+n*11+J(n);
                        Trail(x,23+J(n+3)*2,16+Fleck(n,variant,16)%15,n%2==0?-1:1);
                    }
                if(!windswept && !willow)
                {
                    // Keep the two original stepped light bands crisp. Each
                    // crown has its own height, aspect and lean above the trunk.
                    uint deep=ink.Deep,sun=ink.Leaf;
                    uint ring=source[10*64+16];
                    var (apex,bottom,wide,lean)=family switch {
                        1=>(0,51,26,2),2=>(4,52,31,2),3=>(0,55,32,0),
                        7=>(7,50,26,1),8=>(1,54,30,2),_=>(0,56,32,0)};
                    if(family!=0 && (variant&2)!=0){apex+=3;wide-=2;lean++;}
                    ReadOnlySpan<int> contour=[27,26,25,24,22,20,18,15,11,6];
                    for(int y=0;y<60;y++)for(int x=0;x<64;x++)
                    {
                        int k=y*64+x;
                        int sy=(y-apex)*55/(bottom-apex-1);
                        int width=family==1?wide+y/12:wide;
                        int sx=32+(x-32-sign*(bottom-y)*lean/(bottom-apex))*32/width;
                        uint c=y<apex || y>=bottom || (uint)sx>=64?0:source[sy*64+sx];
                        // Close the crown with stepped arcs where the native
                        // side branches would otherwise join a different trunk.
                        if((family!=0 || crownOnly) && sy>=46 && sy<56 && (uint)sx<64)
                        {
                            int reach=contour[sy-46],d=Math.Max(sx-32,31-sx);
                            c=d>=reach?0:d>=reach-3 || sy>=54?rim:sy>=48?deep:c;
                        }
                        if(c==0){art[k]=0;continue;}
                        if(!FoliageInk(c)){art[k]=c==source[24]?rim:c;continue;}
                        art[k]=c==ring?sun:deep;
                    }
                }
                int count=family switch {0 or 3=>0,2=>4,1 or 7=>2,_=>1};
                for(int n=0;n<count;n++)
                {
                    int x=10+(n*19+variant*7)%44+J(n);
                    int y=top+((n*11+variant*5)%(windswept?15:29))+J(12+n);
                    if(art[y*64+x]==0 || art[y*64+x]==rim)continue;
                    // Do not let a catkin or a bloom cut through the ink.
                    bool Edge(int i)=>art[i]==0 || art[i]==rim;
                    int pos=y*64+x;
                    if(Edge(pos-3) || Edge(pos+3) || Edge(pos-3*64) || Edge(pos+4*64))continue;
                    Sprig(family,n+variant,(i,j,c)=>{
                        int k=(y+j)*64+x+i;
                        if(art[k]!=0 && art[k]!=rim)art[k]=family==1?Tint(ink.Leaf,c,46):c;
                    });
                }
            }
            // A two-pixel dark contour ties the different crowns to the
            // field tree at normal map zoom.
            if(willow || windswept || family==5)
            {
                var shape=(uint[])art.Clone();
                for(int y=1;y<56;y++)for(int x=1;x<63;x++)
                {
                    int k=y*64+x;
                    if(shape[k]!=0 || shape[k-1]==0 && shape[k+1]==0 && shape[k-64]==0 && shape[k+64]==0)continue;
                    art[k]=rim;
                }
            }
            if(crownOnly)return _groveImages[key]=art;
            for(int k=0;k<art.Length;k++)if(art[k]==0)art[k]=timber[k];
            if(family==3)
            {
                // Bracket fungi grow out of the fluted bark.
                if((variant&2)!=0)Sprig(3,variant,(x,y,c)=>Pixel(16+J(20)+x,61+y,c));
            }
            if(!giant)return _groveImages[key]=art;
            var old=new uint[96*112];
            for(int y=0;y<112;y++)for(int x=0;x<96;x++)
            {
                int sx=x<3?x:x>=93?x-32:3+(x-3)*58/90;
                int sy=y<3?y:y>=94?y-32:3+(y-3)*59/91;
                old[y*96+x]=art[sy*64+sx];
            }
            return _groveImages[key]=old;
        }
        internal uint[] RegionalProp(int family,int kind,int variant)
        {
            if(ClassicDark && family>=8)return ClassicProp(kind==Flint?1:2);
            if(family==11)return FenProp(kind,variant);
            var key=(family,kind,variant);
            if(_groveImages.TryGetValue(key,out var image))return image;
            bool stone=kind==Flint;
            var src=_regionTiles[stone?49:58];
            uint matte=_regionTiles[48][0];
            var colors=src.Where(c=>c!=matte && c!=0).Distinct().OrderBy(ValueOf).ToList();
            var ink=GroveColors[family];
            var art=new uint[256];
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                int k=y*16+x;
                uint original=src[y*16+((variant&1)==0?x:15-x)];
                if(original==0 || original==matte)continue;
                int index=colors.IndexOf(original);
                if(index<=0){art[k]=original;continue;}
                double t=(double)(index-1)/Math.Max(1,colors.Count-2);
                if(!stone)art[k]=t<.25?ink.Deep:t<.67?ink.Leaf:ink.Tip;
                else
                {
                    art[k]=Shade(ink.Stone,54+(int)(t*75));
                    bool seam=(x+(variant%3+1)*y/3+((y+variant)%4==0?1:0))==9+variant%4;
                    if(family is 1 or 5 or 6 or 9 && seam)art[k]=family==9?ink.Bud:ink.Light;
                    if((family is 4 or 10 or 3) && y>8+(x+variant)%4 && t>.15)
                        art[k]=Tint(art[k],ink.Leaf,68);
                }
            }
            void Dot(int x,int y,uint c)
            {
                if((uint)x>=16 || (uint)y>=16)return;
                int k=y*16+x;
                if(art[k]!=0 && art[k]!=colors[0])art[k]=c;
            }
            if(!stone || family is not (1 or 5 or 6 or 9))
            {
                int x=5+variant%6,y=4+variant%3;
                Sprig(family,variant,(i,j,c)=>Dot(x+i,y+j,c));
                if(!stone && (variant&2)!=0)Sprig(family,variant+1,(i,j,c)=>Dot(15-x+i,10+j,c));
            }
            return _groveImages[key]=art;
        }
    }
}
