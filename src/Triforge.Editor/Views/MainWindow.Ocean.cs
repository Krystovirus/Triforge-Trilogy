using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Shared deterministic island silhouette for the native field and expanded world generators.
    internal sealed record OceanRegion(double[,] Heights,PixelPoint Hub,int IslandCount);
    internal static OceanRegion OceanIslands(int width,int height,int seed,int density,int size,int spacing,int sea,int roughness,PixelPoint? fixedHub=null)
    {
        var rng=new Random(seed);
        var z=new double[height,width];
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)z[y,x]=-.35;
        // Scale with the actual region, not its square root. Huge regions
        // should have huge destinations rather than more little circles.
        var islands=new List<(double X,double Y,double Rx,double Ry,double Rotation,double Phase)>();
        double extent=Math.Min(width,height),amount=Math.Clamp(size,0,100)/100d;
        double rugged=Math.Clamp(roughness,0,100)/100d;
        double radius=Math.Clamp(extent*(.13+.29*amount)*(1.15-.30*sea/100d),4,Math.Max(4,extent*.43));
        double gap=1.5+extent*(.012+.09*Math.Clamp(spacing,0,100)/100d);
        void Island(double x,double y,double r)
        {
            double rx=r*(.94+rng.NextDouble()*.16),ry=r*(.61+rng.NextDouble()*.32);
            islands.Add((x,y,rx,ry,rng.NextDouble()*Math.PI*2,rng.NextDouble()*Math.PI*2));
        }
        int margin=Math.Min((int)Math.Ceiling(radius*1.10+3),Math.Min(width,height)/2);
        int cx=fixedHub?.X??rng.Next(margin,Math.Max(margin+1,width-margin));
        int cy=fixedHub?.Y??rng.Next(margin,Math.Max(margin+1,height-margin));
        cx=Math.Clamp(cx,Math.Min(3,width/2),Math.Max(width-4,width/2));cy=Math.Clamp(cy,Math.Min(3,height/2),Math.Max(height-4,height/2));
        Island(cx,cy,radius);
        // A hierarchy: main island, several smaller islands and occasional
        // islets. Density controls their number, spacing the clear sea gaps.
        int desired=1+(int)Math.Round(Math.Clamp(density,0,100)/100d*(extent>=96?9:extent>=48?6:3));
        for(int n=0;n<desired*150 && islands.Count<desired;n++)
        {
            double r=radius*(.22+.43*rng.NextDouble());
            if(islands.Count==1 && n<desired*30)r=radius*(.55+.19*rng.NextDouble());
            r=Math.Max(3,r);
            double m=r*1.20+2;
            if(width<2*m||height<2*m)continue;
            double x=m+rng.NextDouble()*(width-2*m),y=m+rng.NextDouble()*(height-2*m);
            if(islands.Any(v=>Math.Sqrt((x-v.X)*(x-v.X)+(y-v.Y)*(y-v.Y))<Math.Max(v.Rx,v.Ry)*1.13+r*1.13+gap))continue;
            Island(x,y,r);
        }
        foreach(var (x,y,rx,ry,rotation,phase) in islands)
        {
            int reach=(int)Math.Ceiling(Math.Max(rx,ry)*(1.5+roughness*.004));
            double cos=Math.Cos(rotation),sin=Math.Sin(rotation);
            for(int py=Math.Max(0,(int)y-reach);py<Math.Min(height,(int)y+reach+1);py++)
            for(int px=Math.Max(0,(int)x-reach);px<Math.Min(width,(int)x+reach+1);px++)
            {
                double ox=px-x,oy=py-y;
                double dx=(ox*cos+oy*sin)/rx,dy=(-ox*sin+oy*cos)/ry,angle=Math.Atan2(dy,dx);
                // Broad headlands and bays, with finer irregularity at higher
                // roughness. Keep the island core contiguous and usable.
                double distortion=(.11+.18*rugged)*Math.Sin(2*angle+phase)
                    +(.06+.15*rugged)*Math.Sin(3*angle-phase)
                    +rugged*(.12*Math.Sin(5*angle+phase*.7)+.065*Math.Sin(9*angle-phase*1.8)+.025*Math.Sin(15*angle+phase));
                double d=1+distortion-Math.Sqrt(dx*dx+dy*dy);
                // Fixed-width shore bands even on 128 tile islands.
                z[py,px]=Math.Max(z[py,px],Math.Clamp(d*Math.Min(rx,ry)*.095,-.35,.95));
            }
        }
        // The landing has a genuinely dry clearing even at minimum island size.
        for(int y=Math.Max(0,cy-2);y<=Math.Min(height-1,cy+2);y++)
        for(int x=Math.Max(0,cx-2);x<=Math.Min(width-1,cx+2);x++)z[y,x]=Math.Max(z[y,x],.18);
        // Keep an uninterrupted ocean lane across every regional seam.
        for(int y=0;y<height;y++)for(int x=0;x<width;x++)if(x<2||x>=width-2||y<2||y>=height-2)z[y,x]=-.35;
        return new(z,new(cx,cy),islands.Count);
    }

    internal sealed partial class ShapeWindow
    {
        private Continent PlanOpenOcean(Continent a,int sea,WorldGeography style,Continent echo)
        {
            for(int n=0;n<a.Hubs.Length;n++)
            {
                var origin=a.Origin(n);int width=a.Wide(n),height=a.Tall(n);
                var island=OceanIslands(width,height,unchecked(a.LayoutSeed+n*7613),style.IslandDensity,style.IslandSize,style.IslandSpacing,sea,style.Coast);
                var hub=echo?.Hubs[n]??new PixelPoint(origin.X+island.Hub.X,origin.Y+island.Hub.Y);
                a.Hubs[n]=hub;
                for(int y=0;y<height;y++)for(int x=0;x<width;x++)
                {
                    var p=new PixelPoint(origin.X+x,origin.Y+y);
                    double depth=echo==null?island.Heights[y,x]:echo.HeightMap[p.Y,p.X];
                    a.HeightMap[p.Y,p.X]=depth;
                    if(depth<=0)a.Water.Add(p);
                    double climate=Region(p.X/19d,p.Y/19d,8814);
                    a.Soil[p.Y,p.X]=a.Dark ? (depth<.09?13:climate<.45?14:10) : depth<.075?Sand:climate<.24?Dunes:climate>.65?Woods:Glade;
                    if(Math.Abs(p.X-hub.X)<=2&&Math.Abs(p.Y-hub.Y)<=2)a.Reserve.Add(p);
                    // No routes or raised causeways through the sea. The islands stay genuinely separate.
                }
            }
            return a;
        }
    }
}
