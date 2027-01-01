using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Read individual architectural parts in their own graphics banks.
        // A project can use a village roof even on a mountain or desert map.
        private Dictionary<(int,int),uint[]> _masonry;
        internal static Task<Dictionary<(int,int),uint[]>> LoadMasonry()=>GameEngine.Run(()=>
        {
            var parts=new Dictionary<(int,int),uint[]>();
            void Take(int area,params int[] tiles)
            {
                foreach(int id in tiles.Append(52).Distinct())
                    parts[(area,id)]=Game.Graphics.TilePixels((AreaId)area,id,false);
            }
            Take(20,883,890,895,912);
            Take(24,242,820,970,1499,1500,1501,1502,1503,1504,1505,1506,1507,1508,1509,1510,249,250,251,252,253,254,1076,1077,1475,1044,1045,
                1015,1016,1017,1018,1019,1020,1021,1022,1023,1024,1026,1027,1028,1029,1030,1034,1035,1036,1037,1038,
                1452,1453,1454,1455,1456,1457,1458,1459,1460,1461,1462,1463,1464,1465,1466,1467,1468,1469,1470,1471,1472,1473,1496,1497);
            Take(34,233,234,235,237,238,239,243,244,245,246,247,1517,1518,1519,1520,1521,1522,1523,1524,251,252);
            Take(24,1483,1484,1485,1486,1487,1488,1489,1490);
            Take(27,1184,1253,1254,1186,1187,1189,1190,1194,1258,1259,1102,1134,1181,1167,1531,1534,1163,1156,1183);
            Take(41,1649,1650,1651,1652,1015,1016,1017,1018,1019,1026,1027,1029,1030,1034,1035,1038,1076,1077,251,252,1475);
            Take(19,826,827,828,829,830,831,833,834,835,836,838,839,840,841,842,843,845,846,847,848,849,850,851,852,
                854,855,856,857,858,859,860,861,862,863,864,865,866,867,868);
            Take(27,1105,1106,1108,1111,1116,1117,1118,1119,1120,1126,1127,1128,1129,1136,1141,1142,1143,1146,
                1147,1148,1150,1151,1152,1154,1543,1544,1546);
            foreach(var group in RegionalParts.GroupBy(p=>p.Bank))Take(group.Key,group.SelectMany(p=>p.IDs).Distinct().ToArray());
            return parts;
        });

        private uint[] DrawBuilding(House h)=>DrawBuilding(h,_masonry);
        private static uint[] DrawBuilding(House h,Dictionary<(int,int),uint[]> _masonry)
        {
            int w=h.Width,rows=h.Front-h.Top,W=w*16,H=rows*16,door=h.Entry;
            var pixels=new uint[W*(H+16)];
            void Dot(int x,int y,uint c)
            {
                if((uint)x<W && (uint)y<H+16)pixels[y*W+x]=c;
            }
            void Box(int x,int y,int width,int height,uint c)
            {
                for(int j=y;j<y+height;j++)for(int i=x;i<x+width;i++)Dot(i,j,c);
            }
            void Panel(int area,int id,int x,int y,bool key=true)
            {
                var art=_masonry[(area,id)];
                uint matte=_masonry[(area,52)][0];
                for(int n=0;n<256;n++)
                {
                    uint c=art[n];
                    if(c>>24>=128 && (!key || c!=matte))Dot(x+n%16,y+n/16,c);
                }
            }
            void Tile(int area,int id,int i,int j)=>Panel(area,id,i*16,j*16);
            void Stairs(uint ink,uint shade,uint light)
            {
                int x=door*16;
                for(int j=0;j<9;j++)
                {
                    int margin=j<3?2:0;
                    Box(x+margin,H+j,32-2*margin,1,j%3==0?ink:j%3==1?light:shade);
                }
            }
            if(h.Kind==2)Fortress();
            else if(h.Kind==3)Sanctuary();
            else Timber();
            return pixels;

            void Timber()
            {
                int roof=h.Depth-1;
                bool shop=h.Kind==1;
                static int Row(int x,int span,int a,int b,int c,int d,int e)=>x==0?a:x==1?b:x==span-2?d:x==span-1?e:c;
                for(int j=0;j<roof;j++)for(int i=0;i<w;i++)
                {
                    bool end=j==roof-1,edge=j==roof-2;
                    bool portal=i==door || i==door+1;
                    // Each roof repeats its own interior. Curved eaves and hip
                    // corners appear only along the exterior of the footprint.
                    if(h.Roof==3)
                    {
                        int t=j==0?Row(i,w,233,234,234,234,235):
                            end?i==0?243:i==w-1?247:portal && h.Floors==1?245+i-door:244:
                            Row(i,w,237,238,238,238,239);
                        Tile(34,t,i,j);
                    }
                    else if(h.Roof==2)
                    {
                        int t=j==0?Row(i,w,1452,1453,1454,1455,1456):
                            end?i==0?1469:i==w-1?1473:portal && h.Floors==1?1471+i-door:1470:
                            edge?Row(i,w,1464,1465,1466,1467,1468):
                            j==roof-3?Row(i,w,1457,1462,1459,1463,1461):Row(i,w,1457,1458,1459,1460,1461);
                        Tile(24,t,i,j);
                    }
                    else
                    {
                        int t=j==0?Row(i,w,1015,1016,1017,1018,1019):
                            end?i==0?1034:i==w-1?1038:portal && h.Floors==1?1036+i-door:1035:
                            edge?Row(i,w,1026,1027,1028,1029,1030):Row(i,w,1020,1021,1022,1023,1024);
                        Tile(24,t,i,j);
                    }
                }
                if(h.Roof==3 && roof>=4 && h.Finish is not (1 or 2))
                    for(int k=0;k<4;k++)Tile(34,1517+k,1+k%2,k/2);
                if(shop && h.Roof==2)
                    for(int k=0;k<2;k++)Tile(24,1496+k,door+k,roof-2);
                if(shop && h.Roof==1 && h.Floors==1)
                    for(int k=0;k<4;k++)Tile(41,1649+k,door+k%2,roof-2+k/2);
                uint ink=Gem(0x302828),wood=Gem(0x785038),sun=Gem(0xc09868),cream=Gem(0xffe0a8);
                for(int y=roof;y<rows;y++)
                {
                    bool ground=y==rows-1,beam=(rows-y)%2==0;
                    // Keep the limewash continuous through the corner cutouts
                    // that normally meet grass below the last storey.
                    if(!ground)
                    {
                        Box(0,y*16,W,16,ink);Box(2,y*16,W-4,16,wood);
                        Box(5,y*16,W-10,16,sun);
                    }
                    for(int x=0;x<w;x++)
                    {
                        bool window=(x<door?x:w-1-x)%3==1;
                        int id=x==0?249:x==w-1?254:ground && (x==door || x==door+1)?251+x-door:
                            !beam && window?x<door?250:253:1077;
                        Tile(24,id,x,y);
                    }
                    if(beam)
                    {
                        int top=y*16;
                        Box(2,top,W-4,4,ink);Box(3,top+1,W-6,2,sun);Box(2,top+3,W-4,1,wood);
                        for(int x=7;x<W-4;x+=32)
                        {
                            Box(x-1,top+3,5,13,ink);Box(x,top+3,3,13,wood);Box(x,top+3,1,13,sun);
                            for(int i=0;i<7;i++)
                            {
                                Dot(x+3+i,top+11-i,wood);Dot(x+4+i,top+11-i,wood);
                            }
                        }
                        if(y==rows-2)
                        {
                            int arch=door*16;
                            Box(arch,top+12,32,4,ink);Box(arch+2,top+11,28,4,wood);Box(arch+5,top+10,22,3,sun);
                        }
                    }
                }
                Tile(24,1044,door,rows);Tile(24,1045,door+1,rows);
                if(shop)
                {
                    // Scalloped canvas at the wall, below the roof sign.
                    int l=door*16-10,t=H-24;
                    for(int x=0;x<52;x++)
                    {
                        bool stripe=(x/7)%2==0;int scallop=(int)Math.Abs(x%7-3);
                        uint c=stripe?Gem(0xb04030):cream;
                        for(int j=0;j<10-scallop/2;j++)
                        {
                            uint k=j==0 || x==0 || x==51 || j==9-scallop/2?ink:j==1?Shade(c,125):j<6?c:Shade(c,77);
                            Dot(l+x,t+j,k);
                        }
                    }
                }
            }

            void Sanctuary()
            {
                int[][] part=[
                    [826,827,828,828,829,829,830,831],[826,827,833,834,835,836,830,831],
                    [826,838,839,840,841,842,843,831],[845,846,847,848,849,850,851,852],
                    [854,855,856,857,858,859,860,861],[862,863,864,865,866,864,867,868]];
                int roof=h.Depth-3,mid=16*(door+1),eaves=roof*16;
                uint ink=Gem(0x302030),shade=Gem(0x805868),trim=Gem(0xc088a0),light=Gem(0xe8c8d8);
                // Extend the slate courses beyond the gable. Each wing keeps
                // a single outer verge even when the building is very wide.
                for(int j=0;j<roof;j++)
                {
                    int r=Math.Max(0,j-roof+3);
                    for(int x=0;x<w;x++)
                    {
                        int i=x-door+3;
                        int id=i is >=1 and <=6?part[r][i]:x==0?826:x==w-1?831:i<1?828:829;
                        Tile(19,id,x,j);
                    }
                }
                for(int x=0;x<W;x++)
                {
                    int offset=Math.Abs(mid-x),y=Math.Min(eaves-26,offset/3);
                    for(int k=0;k<y;k++)Dot(x,k,0);
                    Dot(x,y,ink);Dot(x,y+1,shade);Dot(x,y+2,light);Dot(x,y+3,trim);
                }
                // The two halves of a rose window are inseparable. Distribute
                // leftover width as pilasters instead of cutting a pane in half.
                void Aisle(int a,int b,int y)
                {
                    int span=b-a,n=span/32;
                    Box(a,y,span,32,ink);Box(a+1,y+2,span-2,27,shade);
                    Box(a+1,y+3,span-2,2,trim);Box(a+1,y+28,span-2,2,light);
                    for(int i=0;i<n;i++)
                    {
                        int x=a+(span-32*n)*(2*i+1)/(2*n)+i*32;
                        bool left=x<mid;
                        Panel(19,left?854:860,x,y);Panel(19,left?855:861,x+16,y);
                        Panel(19,left?862:867,x,y+16);Panel(19,left?863:868,x+16,y+16);
                    }
                    for(int i=0;i<=n;i++)
                    {
                        int x=Math.Clamp(a+span*i/n-2,a,b-5);
                        Box(x,y,5,32,ink);Box(x+1,y+1,3,30,trim);Box(x+1,y+2,1,24,light);
                        Box(x,y+26,5,2,shade);Box(x,y+28,5,1,light);
                    }
                }
                Box(0,eaves,W,16,shade);Box(0,eaves,W,3,ink);Box(1,eaves+4,W-2,3,light);
                Box(1,eaves+7,W-2,3,trim);Box(0,eaves+13,W,3,ink);
                for(int y=eaves+16;y<H-32;y+=32)
                {
                    if(y==H-64)
                    {
                        Aisle(0,mid-32,y);Aisle(mid+32,W,y);
                        Box(mid-32,y,64,16,ink);Box(mid-31,y+2,62,11,shade);
                        Box(mid-30,y+3,60,3,trim);Box(mid-29,y+6,58,1,light);
                        for(int a=-25;a<=25;a+=10){Box(mid+a-1,y+7,4,5,ink);Box(mid+a,y+7,2,4,trim);}
                    }
                    else Aisle(0,W,y);
                }
                Aisle(0,mid-32,H-32);Aisle(mid+32,W,H-32);
                for(int j=3;j<=5;j++)for(int x=2;x<=5;x++)
                    Tile(19,part[j][x],door-3+x,rows+j-6);
                Stairs(ink,shade,light);
            }

            void Fortress()
            {
                uint ink=Gem(0x382f28),shadow=Gem(0x786f58),stone=Gem(0xa09878),cream=Gem(0xe8d8c0),high=Gem(0xfff8e8);
                uint deep=Gem(0x184050),blue=_masonry[(27,1136)][0];
                void Wall(int x,int y,int width,int height)
                {
                    Box(x,y,width,height,ink);Box(x+1,y+1,width-2,height-2,stone);
                    for(int j=0;j<height-2;j+=8)
                    {
                        Box(x+1,y+j+1,width-2,1,shadow);
                        for(int a=x+7+(j%16==0?0:8);a<x+width-1;a+=16)
                            Box(a,y+j+1,1,Math.Min(8,height-j-1),shadow);
                    }
                    Box(x+1,y+1,3,height-3,cream);Box(x+width-5,y+1,4,height-3,shadow);
                    Box(x+2,y+height-7,width-4,2,cream);Box(x+1,y+height-4,width-2,3,shadow);
                }
                void Crenels(int x,int y,int width)
                {
                    Box(x,y+6,width,11,ink);Box(x+1,y+7,width-2,6,high);
                    Box(x+1,y+12,width-2,3,stone);Box(x+2,y+8,width-4,2,cream);
                    for(int i=0;i<width;i+=16)
                    {
                        int n=Math.Min(10,width-i);
                        Box(x+i,y,n,12,ink);Box(x+i+1,y+1,n-2,8,high);
                        Box(x+i+1,y+8,n-2,3,stone);Box(x+i+1,y+6,n-2,1,cream);
                    }
                }
                void Window(int x,int y)
                {
                    Box(x-4,y-6,9,13,shadow);Box(x-3,y-8,7,15,ink);Box(x-2,y-7,5,13,deep);
                    Box(x,y-6,1,12,stone);Box(x-4,y+6,9,2,cream);
                }
                void Slate(int x,int y,int span,int height)
                {
                    uint glint=Shade(blue,123),dark=Shade(blue,72);
                    for(int j=0;j<height;j++)for(int i=0;i<span;i++)
                    {
                        int side=Math.Min(i,span-i-1),course=Math.Min(j,side),s=(i+((course/6)%2)*6)%12;
                        bool seam=side==j || side==j+1;
                        uint c=course%6==0 || s==0?dark:course%6==1?glint:blue;
                        if(side<j)c=Shade(c,i<span/2?114:88);
                        Dot(x+i,y+j,seam?glint:c);
                    }
                }
                void Banner(int x,int y)
                {
                    uint red=Gem(0x9e3048),gold=Gem(0xf8c860);
                    Box(x-8,y,17,3,ink);Box(x-7,y+1,15,1,gold);
                    for(int i=-5;i<=5;i++)
                    {
                        int n=22-Math.Abs(i);
                        Box(x+i,y+3,1,n,ink);
                        if(Math.Abs(i)==5)continue;
                        Box(x+i,y+3,1,n-1,Math.Abs(i)==4?gold:red);
                        Box(x+i,y+8+Math.Abs(i),1,9-2*Math.Abs(i),gold);
                    }
                }
                int mid=16*(door+1),ledge=(h.Depth-3)*16,tw=48;
                // A parapet wraps a recessed court. Narrow side towers and
                // the gatehouse keep their proportions when the walls grow.
                Wall(8,15,W-16,H-15);
                Box(12,20,W-24,ledge-16,deep);Slate(15,23,W-30,ledge-23);
                Crenels(9,8,W-18);
                // Recess the central keep behind the gatehouse.
                int keep=mid-23;
                Wall(keep,9,46,ledge-8);Crenels(keep,2,46);
                Window(mid-10,26);Window(mid+10,26);
                for(int y=46;y<ledge-32;y+=22){Window(mid-10,y);Window(mid+10,y);}
                Wall(12,ledge,W-24,H-ledge-1);
                Crenels(12,ledge-7,W-24);
                for(int x=60;x<W-52;x+=24)for(int y=H-20;y>ledge+14;y-=30)Window(x,y);
                int gate=mid-32;
                Wall(gate,ledge-18,64,H-ledge+18);
                for(int j=0;j<2;j++)for(int i=0;i<4;i++)Panel(27,(j==0?1117:1126)+i,gate+16*i,ledge-16+j*16);
                Crenels(gate,ledge-33,64);
                Box(mid-18,H-28,36,28,ink);Box(mid-21,H-24,42,24,ink);
                Box(mid-20,H-23,3,22,cream);Box(mid+17,H-23,3,22,cream);
                for(int i=0;i<2;i++){Panel(27,1544,mid-16+16*i,H-32);Panel(27,1546,mid-16+16*i,H-16);}
                for(int j=H-48;j>ledge+23;j-=28){Window(mid-17,j);Window(mid+17,j);}
                if(h.Floors>1)Banner(mid,ledge+18);
                foreach(int x in new[]{0,W-tw})
                {
                    Wall(x,5,tw,H-5);
                    Box(x+4,5,tw-8,ledge-16,deep);Slate(x+7,9,tw-14,ledge-23);
                    Crenels(x,0,tw);
                    Wall(x,ledge-19,tw,H-ledge+19);
                    for(int i=0;i<3;i++)
                    {
                        Panel(27,1141+i,x+16*i,ledge-22);
                        Panel(27,1146+i,x+16*i,ledge-6);
                        Panel(27,1150+i,x+16*i,ledge+10);
                    }
                    for(int y=H-19;y>=ledge+48;y-=29)Window(x+24,y);
                }
                Stairs(ink,shadow,high);
            }
        }
    }
}
