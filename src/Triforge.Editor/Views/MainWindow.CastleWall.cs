using Avalonia;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private sealed record CastleInnerCorner(int X,int Y,int Depth,int[] Panels);
        private static readonly CastleInnerCorner[] CastleInnerCorners=
        [
            new(1,-1,2,[1529,1167,1534,1209]),
            new(-1,-1,2,[1558,1134,1534,1208]),
            new(1,1,4,[1179,1167,1173,1167,1168,1167,1160,1159]),
            new(-1,1,4,[1131,1134,1122,1134,1113,1134,1163,1164]),
        ];
        // The smart brush paints the entire footprint of a native scale wall.
        // Vertical runs have a two-tile face on either side and a blue core;
        // horizontal runs have a two-tile rear and four-tile southern facade.
        // A cell's distance from the nearest open edge picks the native panel.
        private uint[] SmartCastleWall(int kind,Func<int,int,PartCell> at)
        {
            bool Has(int x,int y)=>x==0 && y==0 || at(x,y).Kind==kind;
            int Edge(int dx,int dy,int max)
            {
                for(int i=1;i<=max;i++)if(!Has(dx*i,dy*i))return i-1;
                return max;
            }
            int west=Edge(-1,0,4),east=Edge(1,0,4),north=Edge(0,-1,4),south=Edge(0,1,6);
            int[] w=[1102,1134],e=[1181,1167],n=[1531,1534],s=[1108,1116,1111,1163];
            uint[] Native(int id)=>_masonry[(27,id)];
            uint[] Key(uint[] art)
            {
                var pixels=(uint[])art.Clone();uint grass=Native(52)[0];
                for(int i=0;i<256;i++)if(pixels[i]==grass)pixels[i]=0;
                return pixels;
            }
            // A missing quadrant has two connected cardinal neighbors and
            // a diagonal wall cell. Reuse the exact native courtyard bevel
            // across every affected panel, not merely the diagonal tile.
            foreach(var corner in CastleInnerCorners)
                for(int j=1;j<=corner.Depth;j++)for(int i=1;i<=2;i++)
                {
                    int hx=i*corner.X,hy=j*corner.Y;
                    if(!Has(hx,hy) && Has(hx-corner.X,hy) && Has(hx,hy-corner.Y) &&
                       Has(hx-corner.X,hy-corner.Y) &&
                       !Has(hx+corner.X,hy) && !Has(hx,hy+corner.Y))
                        return Key(Native(corner.Panels[(j-1)*2+i-1]));
                }
            // Exact native southern outside turns, taken from the same
            // six-by-seven corner module used by the manual wide-wall kit.
            if(south<4 && north>=2)
            {
                if(west<2 && east>=2)
                    return Key(Native(RegionPart(74).IDs[(6-south)*6+west]));
                if(east<2 && west>=2)
                    return Key(Native(RegionPart(75).IDs[(6-south)*6+5-east]));
            }
            var edges=new List<(int dx,int dy,int dist,int extent,uint[] art)>();
            if(west<2)edges.Add((-1,0,west,2,Native(w[west])));
            if(east<2)edges.Add((1,0,east,2,Native(e[east])));
            if(north<2)edges.Add((0,-1,north,2,Native(n[north])));
            if(south<4)edges.Add((0,1,south,4,Native(s[south])));
            if(edges.Count==0)
            {
                return Key(Native(1136));
            }
            if(edges.Count==1)return Key(edges[0].art);
            // Adapt short or narrow walls and northern turns by mitering
            // the native profiles at their nearest edge. Pixel-level miter
            // lines give turns continuous stone rails rather than square seams.
            var result=new uint[256];
            uint matte=Native(52)[0];
            for(int y=0;y<16;y++)for(int x=0;x<16;x++)
            {
                var best=edges[0];double cost=double.MaxValue;
                foreach(var side in edges)
                {
                    double d=(16*side.dist+(side.dx<0?x:side.dx>0?15-x:side.dy<0?y:15-y))/(double)side.extent;
                    if(d<cost){cost=d;best=side;}
                }
                uint c=best.art[y*16+x];result[y*16+x]=c==matte?0:c;
            }
            return result;
        }

        // Build and Generate share this footprint convention. Rectangles
        // retain a walkable interior, even for smaller requested sizes.
        private static HashSet<PixelPoint> CastleWallRing(HashSet<PixelPoint> area,int thickness)
        {
            if(area.Count==0)return [];
            int l=area.Min(p=>p.X),r=area.Max(p=>p.X),t=area.Min(p=>p.Y),b=area.Max(p=>p.Y);
            int side=Math.Min(thickness,Math.Max(1,(r-l)/2)),face=Math.Min(thickness+2,Math.Max(1,(b-t)/2));
            return area.Where(p=>p.X-l<side || r-p.X<side || p.Y-t<face || b-p.Y<face).ToHashSet();
        }
    }
}
