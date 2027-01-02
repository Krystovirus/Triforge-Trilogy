using Avalonia;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private bool DarkMode=>Generating?Climate.SelectedIndex>=8:Style=="Biome brush" && Species.SelectedIndex>=19;
        private static uint Gem(uint rgb)=>SpectralMotion.Ink(rgb);
        private readonly Dictionary<(int,int),uint[]> _shadowArt=new();
        private uint[] ShadowFloor(int kind,int variant,bool? classic=null)
        {
            if(classic??ClassicDark)return ClassicFloor(kind,variant);
            int v=variant%9;
            if(_shadowArt.TryGetValue((kind,v),out var cached))return cached;
            var src=_regionTiles;
            var native=src[kind switch {10=>v==0?15:14,11=>16,12=>17,13=>19,_=>24}];
            var tile=new uint[256];
            for(int i=0;i<256;i++)
            {
                uint c=native[i];
                // Use the local 16-pixel textures, including the Dark World's
                // special grass, reed and masonry patterns, in dusky palettes.
                if(kind==10 && v is 2 or 6 && src[23][i]!=src[14][0])c=src[23][i];
                if(kind==12 && v<3 && src[23][i]!=src[14][0])c=src[18][i];
                tile[i]=kind switch {
                    10=>Tint(Shade(c,85),Gem(0x182840),48),
                    11=>Tint(c,Gem(0x302040),42),
                    12=>Tint(Shade(c,82),Gem(0x103048),54),
                    13=>Tint(Shade(c,83),Gem(0x503848),45),
                    15=>Tint(Shade(c,65),Gem(0x482030),58),
                    _=>Tint(Shade(c,72),Gem(0x382060),68)};
                if(kind==15 && v is 0 or 4 or 6)
                {
                    int x=i%16,y=i/16;
                    int chip=(v==4?15-x:x)+(v==6?15-y:y)*16;
                    if(src[16][chip]!=src[16][0] && Math.Abs(x-7)+Math.Abs(y-8)<8)
                        tile[i]=Tint(tile[i],Gem(0xb84018),v==0?56:29);
                }
                if(kind==14 && src[16][i]!=src[16][0] && v<4)
                    tile[i]=Tint(tile[i],Gem(0x785098),32);
            }
            if(kind==14)
            {
                // Low drifts of mineral gravel and wisps of lichen, using
                // the game's existing chips and tiny native sprig.
                var pattern=src[54+v%4];
                for(int y=2;y<14;y++)for(int x=2;x<14;x++)
                {
                    int k=16*y+x;
                    if(v is 2 or 6 && src[23][k]!=src[14][0])
                        tile[k]=Tint(tile[k],Gem(y>9?0x282040u:0x507880u),65);
                    else if(v is 0 or 3 or 7 && pattern[k]!=src[48][0] &&
                        Math.Abs(x-7)+Math.Abs(y-8)<6 && (x+y*2+v)%5<2)
                        tile[k]=Tint(tile[k],Gem(0xa080b8),ValueOf(pattern[k])<75?14:33);
                }
            }
            return _shadowArt[(kind,v)]=tile;
        }

        private uint[] SpectralFlower(int kind,int variant)
        {
            if(ClassicDark)return ClassicProp(kind==21?0:3);
            if(_shadowArt.TryGetValue((kind,variant),out var saved))return saved;
            var art=new uint[256];
            var src=_regionTiles;
            bool pink=kind==SpectralMotion.Pink;
            uint[] hues=pink?[0x482048,0x803858,0xd04090,0xff80c0,0xffc8f0,0xfff0e8]:
                [0x282050,0x384880,0x3868d8,0x58bcff,0x88f0ff,0xe8ffff];
            var ink=hues.Select(Gem).ToArray();
            void Dot(int x,int y,uint c){if(x>=1 && x<=14 && y>=0 && y<16)art[y*16+x]=c;}
            // Trim leaves from the original little sprig. Reuse the native
            // blossom's petal mask at the tips of the two staggered stems.
            uint matte=src[14][0];
            var sprig=src[23];
            for(int y=7;y<16;y++)for(int x=1;x<15;x++)
            {
                uint c=sprig[16*y+x];
                if(c!=matte)Dot(x,y,ink[y>11?1:2]);
            }
            void Bloom(int cx,int cy,bool small)
            {
                for(int y=cy+1;y<14;y++)
                {
                    int x=cx+(8-cx)*(y-cy)/(14-cy);
                    Dot(x-1,y,ink[0]);Dot(x,y,ink[y>9?1:3]);
                    if(y==10){Dot(x+1,y,ink[2]);Dot(x+2,y-1,ink[3]);}
                }
                int r=small?1:2;
                for(int y=-r-1;y<=r+1;y++)for(int x=-r-1;x<=r+1;x++)
                {
                    int distance=Math.Abs(x)+Math.Abs(y);
                    if(distance>r+1)continue;
                    if(distance==r+1 && x*y!=0 && !small)continue;
                    Dot(cx+x,cy+y,ink[distance==0?5:distance==r+1?1:y>0?2:3]);
                }
                // The first flower lives in the upper-left quadrant of tile 226.
                if(!small)for(int y=0;y<8;y++)for(int x=0;x<8;x++)
                {
                    uint c=src[21][y*16+x];
                    if(c!=matte && (c&255)>130)Dot(cx+x-3,cy+y-3,ink[(c&255)>190?5:4]);
                }
                Dot(cx,cy,ink[5]);Dot(cx-1,cy,ink[4]);
            }
            bool flip=variant%2!=0;
            if(variant%3!=0)Bloom(flip?4:11,7+variant%2,true);
            Bloom(flip?9:6,4+variant%3,false);
            if(variant%3==1)Dot(flip?3:12,2,ink[4]);
            return _shadowArt[(kind,variant)]=art;
        }

        // The earth-facing half, weight, outlines and highlights come from
        // the original little stone and the four-piece field boulder. Small
        // outcrops reuse the game's chipped diamond-shaped pieces.
        private uint[] Formation(int size,int variant,bool crystal=false)
        {
            if(!crystal && ClassicDark && (Climate.SelectedIndex>=8 || !Generating || _classicOverride==true))return ClassicBoulder(size);
            if(_shadowArt.TryGetValue((30+size,variant),out var cached))return cached;
            int w=size*16;
            var art=new uint[w*w];
            var native=_regionTiles;
            var matte=native[48][0];
            var palette=native[49].Where(c=>c!=matte).Distinct()
                .OrderBy(c=>(c&255)*3+(c>>8&255)*6+(c>>16&255)).ToArray();
            uint edge=palette[0];
            uint[] ramp=(variant%3) switch {
                0=>[edge,Gem(0x483850),Gem(0x805870),Gem(0xc08898),Gem(0xf0c8d0)],
                1=>[edge,Gem(0x304050),Gem(0x486888),Gem(0x70a0b0),Gem(0xb8e0d8)],
                _=>[edge,Gem(0x403858),Gem(0x685880),Gem(0xa088b8),Gem(0xd8c8e0)]};
            uint Mineral(uint c)
            {
                if(c==matte || c==0)return 0;
                if(c==edge)return edge;
                int lum=(int)((c&255)*3+(c>>8&255)*6+(c>>16&255))/10;
                return ramp[lum<74?1:lum<128?2:lum<178?3:4];
            }
            for(int y=0;y<w;y++)for(int x=0;x<w;x++)
            {
                // Preserve the curved rim of the donor boulder. Compress its
                // upper portion into a broken ledge without slicing off the outline.
                int rise=size==1?4:8+variant%3;
                int near=variant%2==1?x:w-1-x;
                int shoulder=rise+Math.Max(0,w/2-near)/3;
                if(y<shoulder)continue;
                int sy=(y-shoulder)*(w-1)/(w-1-shoulder);
                int id=size==1?49:50+(sy/16)*2+x/16;
                uint rock=native[id][sy%16*16+x%16];
                uint c=rock==matte?0:rock==edge?edge:Tint(Shade(rock,68),Gem(0x483848),35);
                if(c!=0 && (y==shoulder || art[(y-1)*w+x]==0))c=edge;
                art[y*w+x]=c;
            }
            void Chip(int cx,int bottom,int height,int radius,int lean)
            {
                // A few stepped facets rise from the boulder's upper face.
                // Use the same four shades as the host rock and one dark rim.
                for(int j=0;j<height;j++)
                {
                    int y=bottom-height+j;
                    int center=cx+lean*(height-j)/height;
                    int r=Math.Min(radius,Math.Min(j,(height-j+1)*2));
                    for(int i=-r;i<=r;i++)
                    {
                        int x=center+i;if((uint)x>=w || (uint)y>=w)continue;
                        int band=Math.Abs(i)==r || j==height-1?0:
                            j<=radius?(i<0?4:3):i<0?3:i==0?4:i<r-1?2:1;
                        if(j>height-4 && band>1)band--;
                        art[y*w+x]=ramp[band];
                    }
                }
            }
            if(size==2)
            {
                Chip(variant%2==0?18:12,20,17+variant%3,5,variant%2==0?3:-3);
                if(variant!=2)Chip(variant%2==0?24:7,22,11+variant%4,4,variant%2==0?2:-2);
                if(variant==1)Chip(16,24,9,3,1);
                // Keep the native chips' broken profiles and light direction.
                var vein=native[54+variant%4];
                for(int y=0;y<10;y++)for(int x=0;x<12;x++)
                {
                    uint c=Mineral(vein[y*16+x+2]);
                    int k=(y+18)*32+x+9;
                    if(c!=0 && c!=edge && art[k]!=0 && art[k]!=edge && (x+y)%5<2)
                        art[k]=Tint(art[k],c,48);
                }
            }
            else Chip(7+variant%3,11,9+variant%2,3,variant%2==0?-1:1);
            for(int x=0;x<w;x++)
                for(int y=w-1;y>=0;y--)
                    if(art[y*w+x]!=0)
                    {
                        art[y*w+x]=edge;
                        if(y>1 && art[(y-1)*w+x]!=0)art[(y-1)*w+x]=Shade(art[(y-1)*w+x],74);
                        break;
                    }
            return _shadowArt[(30+size,variant)]=art;
        }
    }
}
