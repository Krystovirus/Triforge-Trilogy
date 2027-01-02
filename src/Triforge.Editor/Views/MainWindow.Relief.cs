using Avalonia;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Signed distance to the union of painted squares. Filtering the
        // distance instead of the final picture keeps the pixel edges crisp.
        private sealed class Contour
        {
            private readonly Func<int,int,bool> _inside;
            // Signed distances live on a four-pixel grid. Store only the
            // blocks the contour touches, including those outside the map.
            private struct SampleCell
            {
                internal double Raw,Row,Filtered;
                internal byte Ready;
            }
            private readonly Dictionary<PixelPoint,SampleCell[]> _blocks=new();
            private SampleCell[] _block;
            private int _bx=int.MinValue,_by;
            private ref SampleCell Cell(int x,int y)
            {
                int bx=x>>5,by=y>>5;
                if(bx!=_bx || by!=_by)
                {
                    var key=new PixelPoint(bx,by);
                    if(!_blocks.TryGetValue(key,out _block))_blocks.Add(key,_block=new SampleCell[1024]);
                    _bx=bx;_by=by;
                }
                return ref _block[(y&31)*32+(x&31)];
            }
            private readonly int[] _weights;
            private readonly int _range;
            internal Contour(Func<int,int,bool> inside,bool small=false,int range=36)
            { _inside=inside; _weights=small?[1,4,9,12,9,4,1]:Kernel; _range=range; }
            private double Distance(int i,int j)
            {
                ref var sample=ref Cell(i,j);
                if((sample.Ready&1)!=0)return sample.Raw;
                int x=i*4,y=j*4,tx=x>>4,ty=y>>4;
                bool inside=_inside(tx,ty);
                int best=_range*_range,r=(_range+15)/16;
                for(int b=ty-r;b<=ty+r;b++) for(int a=tx-r;a<=tx+r;a++)
                {
                    int dx=Math.Max(0,Math.Abs(x-a*16-8)-8);
                    int dy=Math.Max(0,Math.Abs(y-b*16-8)-8);
                    int d=dx*dx+dy*dy;
                    if(d<best && _inside(a,b)!=inside)best=d;
                }
                sample.Ready|=1;
                return sample.Raw=(inside?1:-1)*Math.Sqrt(best);
            }
            private static readonly int[] Kernel=[1,4,10,18,25,28,25,18,10,4,1];
            // The old two-dimensional weights are an outer product. Compute
            // the horizontal sum once and reuse it for every overlapping row.
            private double RowSum(int i,int j)
            {
                ref var sample=ref Cell(i,j);
                if((sample.Ready&2)!=0)return sample.Row;
                double sum=0;
                int r=_weights.Length/2;
                for(int x=-r;x<=r;x++)sum+=Distance(i+x,j)*_weights[x+r];
                sample.Ready|=2;
                return sample.Row=sum;
            }
            private double Smooth(int i,int j)
            {
                ref var sample=ref Cell(i,j);
                if((sample.Ready&4)!=0)return sample.Filtered;
                double sum=0;
                int r=_weights.Length/2;
                for(int y=-r;y<=r;y++)sum+=RowSum(i,j+y)*_weights[y+r];
                sample.Ready|=4;
                return sample.Filtered=sum/(r==3?1600.0:144.0*144);
            }
            private int _i=int.MinValue,_j;
            private double _a,_b,_c,_d;
            internal (double d,double nx,double ny) Sample(int x,int y)
            {
                int i=x>>2,j=y>>2;
                if(i!=_i || j!=_j)
                {
                    _a=Smooth(i,j);_b=Smooth(i+1,j);_c=Smooth(i,j+1);_d=Smooth(i+1,j+1);
                    _i=i;_j=j;
                }
                double a=_a,b=_b,c=_c,d=_d;
                double u=((x&3)+.5)/4,v=((y&3)+.5)/4;
                return ((a+(b-a)*u)*(1-v)+(c+(d-c)*u)*v,
                    ((a-b)*(1-v)+(c-d)*v)*.25,((a-c)*(1-u)+(b-d)*u)*.25);
            }
        }

        private void Relief(HashSet<PixelPoint> zone,Func<PixelPoint,string> land,Func<PixelPoint,int> bank,
            Func<PixelPoint,bool> editable,Func<PixelPoint,uint[]> canvas)
        {
            bool Cliff(int x,int y)=>land(new(x,y))=="auto:cliff";
            var ridge=new Contour(Cliff);
            var lake=new Contour((x,y)=>land(new(x,y))=="auto:lake",true);
            var dryLand=new Contour((x,y)=>!Cliff(x,y) && land(new(x,y))!="auto:lake",true);
            uint grass=_atlas.Colors[2][6],soil=_atlas.Colors[2][7];
            uint[] rock=[0xff202329,Shade(soil,38),Shade(soil,49),Shade(soil,61),Shade(soil,74),
                Shade(soil,86),soil,Shade(soil,118),Shade(soil,139)];
            uint moss=Shade(grass,71),turf=Shade(grass,84);
            foreach(var p in zone)
            {
                if(!Cliff(p.X,p.Y) || bank(p)<0 || !editable(p))continue;
                bool edge=false;
                for(int y=-2;y<=2 && !edge;y++)for(int x=-2;x<=2;x++)if(!Cliff(p.X+x,p.Y+y)){edge=true;break;}
                var floor=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                var regional=LandUnder(floor);
                if(!edge)
                {
                    if(regional!=null)regional.CopyTo(canvas(p),0);
                    continue;
                }
                bool nearWater=false;
                for(int a=-1;a<=1;a++)for(int b=-1;b<=1;b++)
                    nearWater|=land(new(p.X+a,p.Y+b))=="auto:lake";
                var tile=canvas(p);
                for(int j=0;j<16;j++)for(int i=0;i<16;i++)
                {
                    int x=p.X*16+i,y=p.Y*16+j;
                    var (d,nx,ny)=ridge.Sample(x,y);
                    // Keep the three strata in phase even as a horizontal
                    // ledge wraps around a tight bend into a dark back wall.
                    double undulation=.66*Math.Sin(.148*x+.056*y)+.45*Math.Cos(.158*y-.073*x);
                    double lip=20+ny*3+undulation;
                    double baseLine=4.2+undulation*.52;
                    // A wet face runs all the way to the water's edge.
                    if(nearWater)
                    {
                        double gap=-lake.Sample(x,y).d;
                        double taper=Math.Clamp((-dryLand.Sample(x,y).d-1)/9,0,1);
                        baseLine-=Math.Max(0,13-gap)*.76*taper;
                    }
                    if((i&7)==4 && (j&7)==4)
                        SurfaceAt(p,i,j,d>=baseLine-1.5 && d<=lip+1?1:0);
                    double h=(d-baseLine)/(lip-baseLine);
                    double grain=.34*Math.Sin(.41*x+.28*y)+.26*Math.Cos(.37*y-.24*x);
                    double stratum=d+grain;
                    int light=(int)Math.Round(1.55*ny-.65*nx);
                    double crack=Math.Abs(Math.Sin(x*.135+y*.057+.5*Math.Sin(y*.22+x*.08)));
                    bool fissure=crack<.095 && h<.74;
                    int face=h<.17?2:h<.38?3:h<.44?2:h<.74?4:3;
                    if(fissure)face-=2;
                    else if(crack<.22 && h<.67)face++;
                    if(grain>.33)face++;
                    if(grain<-.39)face--;
                    uint c;
                    if(d<baseLine-2.0+grain)c=grass;
                    else if(d<baseLine-.9+grain)c=turf;
                    else if(d<baseLine)c=moss;
                    else if(d<baseLine+1.5)c=rock[0];
                    else if(stratum<lip-4)c=rock[Math.Clamp(face+light,1,7)];
                    else if(stratum<lip-2.7)c=rock[Math.Clamp(3+light,1,6)];
                    else if(stratum<lip-.65)c=rock[Math.Clamp(6+light,3,8)];
                    else if(stratum<lip+.65)c=rock[Math.Clamp(5+light,2,7)];
                    else if(stratum<lip+2.2)c=moss;
                    else if(stratum<lip+3.6+grain)c=turf;
                    else c=grass;
                    if(regional!=null)
                    {
                        uint landPixel=regional[j*16+i];
                        if(c==grass)c=landPixel;
                        else if(c==turf)c=Shade(landPixel,84);
                        else if(c==moss)c=Shade(landPixel,71);
                    }
                    tile[j*16+i]=c;
                }
            }
        }
    }
}
