namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Both halves of a world keep the same immutable snapshot while a preview
    // is being built. The ordinary planner still supplies all routes and ramps.
    internal sealed record WorldGeography(int Coast=50,int Hills=50,int Rain=50,int Patches=50,
        int Rivers=1,int Breadth=100,int Bends=50,int[] Weights=null,
        int MaxTier=2,int HillSize=100,int TierSpacing=100,int MinHill=13,int RampCount=1,
        int Vines=30,int Trees=100,int Plants=100,int Verge=100,int TreeGap=0,int Clusters=100,int Rocks=100,
        int Landform=0,int Angle=0,int RidgeWidth=100,int Temperature=50,int Erosion=1,bool Falls=false, int Contrast=75,int Detail=70,bool ClassicDark=true,int Saplings=27,int Clearings=30,
        int Lakes=35,int LakeSize=45,int Flowers=100,int Underbrush=100,int BareGround=10,int Clumping=65,
        int Coverage=100,int Wetlands=50,int Shore=50,int Blend=68,int Cleanup=52,int Cliffs=0,int Weathering=34,int Crystals=0,int Spacing=45,int RoadWidth=2,int Branches=0,int Stands=0,
        int LayoutLock=0,int SceneryLock=0,int RegionalPieces=0,int Steepness=57,int MountainRidges=60,int OpenEdges=1,int IslandDensity=45,int IslandSize=68,int IslandSpacing=50)
    {
        internal static readonly WorldGeography Standard=new();
        internal bool Valid=>Steepness is >=0 and <=100 && MountainRidges is >=0 and <=100 && OpenEdges is >=0 and <=1 && RegionalPieces is >=0 and <=100 && LayoutLock is >=0 and <=999999 && SceneryLock is >=0 and <=999999 &&
            Stands is >=0 and <=100 && Coverage is >=0 and <=100 && Wetlands is >=0 and <=100 && Shore is >=0 and <=100 &&
            Blend is >=0 and <=100 && Cleanup is >=0 and <=100 && Cliffs is >=0 and <=100 &&
            Weathering is >=0 and <=100 && Crystals is >=0 and <=100 && Spacing is >=0 and <=100 &&
            RoadWidth is >=1 and <=6 && Branches is >=0 and <=4 && Lakes is >=0 and <=100 && LakeSize is >=0 and <=100 && BareGround is >=0 and <=100 &&
            Flowers is >=0 and <=200 && Underbrush is >=0 and <=200 && Clumping is >=0 and <=100 && Saplings is >=0 and <=100 && Clearings is >=0 and <=100 && Contrast is >=0 and <=100 && Detail is >=0 and <=100 && Coast is >=0 and <=100 && Hills is >=0 and <=100 &&
            Rain is >=0 and <=100 && Patches is >=0 and <=100 && Rivers is >=0 and <=8 &&
            MaxTier is >=1 and <=MaxHill && HillSize is >=50 and <=200 && TierSpacing is >=50 and <=150 &&
            MinHill is >=13 and <=120 && RampCount is >=1 and <=4 && Vines is >=0 and <=100 &&
            TreeGap is >=0 and <=5 && Clusters is >=50 and <=200 && Rocks is >=0 and <=200 &&
            Trees is >=0 and <=200 && Plants is >=0 and <=200 && Verge is >=0 and <=200 &&
            IslandDensity is >=0 and <=100 && IslandSize is >=0 and <=100 && IslandSpacing is >=0 and <=100 && Landform is >=0 and <=5 && Angle is >=0 and <=180 && RidgeWidth is >=40 and <=200 &&
            Temperature is >=0 and <=100 && Erosion is >=0 and <=4 &&
            Breadth is >=75 and <=200 && Bends is >=0 and <=100 &&
            (Weights==null || Weights.Length==16 && Weights.All(n=>n is >=0 and <=300) &&
             Weights[2..10].Any(i=>i>0) && Weights[10..].Any(i=>i>0));

        internal double[] Bias(bool dark)
        {
            if(Weights==null)return null;
            var range=dark?Weights[10..]:Weights[2..10];
            if(range.All(n=>n==range[0]))return null;
            return Weights.Select(n=>n==0?double.NegativeInfinity:.15*Math.Log2(n/100d)).ToArray();
        }

        // Measure distance to each side of the original climate boundaries.
        // Bias moves the boundaries continuously instead of rolling tiles
        // independently. A disabled biome never wins, even on tiny islands.
        internal static int Choose(int original,double[] bias,double z,double m,double r,bool dark,int past,double heat)
        {
            if(bias==null)return original;
            int result=original;
            double best=double.NegativeInfinity;
            void Offer(int kind,double margin)
            {
                double score=margin+bias[kind];
                if(score>best || score==best && kind==original){best=score;result=kind;}
            }
            static double Min(double a,double b)=>Math.Min(a,b);
            static double Max(double a,double b)=>Math.Max(a,b);
            double inland=(z-.076)*2;
            if(!dark)
            {
                double low=Min(inland,.57-r),sand=Min(.32-m,m-.235),reeds=Min(m-.78,(.23-z)*2);
                Offer(2,Max(Min(inland,r-.81),Min(-inland,Min(.68-m,r-.69))));
                Offer(3,Min(inland,Min(r-.57,.81-r)));
                Offer(4,Min(-inland,m-.68));
                Offer(5,Min(low,reeds));
                Offer(6,Min(low,.235-m));
                Offer(7,Max(Min(-inland,Min(.68-m,.69-r)),Min(low,sand)));
                Offer(8,Min(low,Min(m-.60,-reeds)));
                Offer(9,Min(low,Min(.60-m,m-.32)));
            }
            else
            {
                double volcanic=past==15?1:Min(Min(r-.51,.57-m),Min((z-.05)*2,heat));
                double cooled=Min(-volcanic,.91-r),bog=Max((.08-z)*2,m-.71);
                double dry=Min(cooled,-bog),ruin=past is 6 or 7 or 13?.22:.25-m;
                double crystal=past is 2 or 14?.22:r-.55;
                Offer(15,volcanic);Offer(11,Min(-volcanic,r-.91));
                Offer(12,Min(cooled,bog));Offer(13,Min(dry,ruin));
                Offer(14,Min(dry,Min(-ruin,crystal)));Offer(10,Min(dry,Min(-ruin,-crystal)));
            }
            return result;
        }
    }

    internal sealed partial class Continent
    {
        internal readonly HashSet<Avalonia.PixelPoint> PortalLandings=new();
        internal WorldGeography Geography=WorldGeography.Standard;
        internal int Springs;
    }
}
