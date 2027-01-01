using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private void MakeDarkLand(bool all)
        {
            if(ClassicDark && !Generating){PaintClassicDark();return;}
            int climate=Climate.SelectedIndex,brush=Generating?-1:Species.SelectedIndex;
            bool poolBrush=brush is 20 or 32, volcanic=Generating?climate==12:brush==32;
            bool refine=Generating && _refineMode,preview=refine && _previewWater!=null;
            bool saved=refine && !preview;
            var roots=new HashSet<PixelPoint>();
            bool selected(int mode)=>!refine || preview || Scope.SelectedIndex==0 || Scope.SelectedIndex==mode;
            bool forest=Generating && (ClassicDark || climate==8),fen=Generating && !ClassicDark && climate==11;
            bool large=Generating?selected(2):brush==19;
            bool blooms=Generating?selected(1):brush is 21 or 22;
            bool small=fen && selected(4), regional=Generating && !fen && selected(4);
            bool floor=Generating && (!refine || preview);
            var top=SourceTop;
            var map=SourceMap;
            bool Inside(PixelPoint p)=>all || _mask.Contains(p);
            var reserved=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            var protectedFloor=new HashSet<PixelPoint>();
            ReserveCrossings(protectedFloor);
            if(_heldLayers!=null)protectedFloor.UnionWith(_heldLayers);
            reserved.UnionWith(protectedFloor);
            if(_w._project.Start is {Room:null} start && start.Map==_w._open.Id)
                for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)reserved.Add(new(start.X+i,start.Y+j));
            var open=new HashSet<PixelPoint>();
            var pools=new HashSet<PixelPoint>();
            var locked=new HashSet<string>();
            foreach(var (p,m) in _known)
            {
                if(m.Terrain=="dark:pool" && m.Detail==top[p.Y,p.X])pools.Add(p);
                if(m.Stamp!=null && (OnHill(m) && !Plateau(m) || !Inside(p) || reserved.Contains(p) || m.Crown!=top[p.Y,p.X]))locked.Add(m.Stamp);
            }
            var sketch=new Dictionary<PixelPoint,int>();
            double scale=3+Level(4)*.12;
            double Patch(PixelPoint p,int salt)=>.74*Region(p.X/scale+.37,p.Y/scale+1.24,salt)+
                .26*Region(p.X*2.9/scale,p.Y*2.9/scale,salt+18);
            for(int y=0;y<_height;y++)for(int x=0;x<_width;x++)
            {
                var p=new PixelPoint(x,y);if(!Inside(p) || protectedFloor.Contains(p))continue;
                var m=_known.GetValueOrDefault(p);
                // Keep the arrival area clear of props and water. During a
                // fresh generation, recolor its plain floor along with the
                // neighboring tiles so it doesn't leave a green 3x3 patch.
                if(reserved.Contains(p) && (!floor || top[y,x]>=0 || m?.Terrain is not (null or "wild:soil") ||
                    !OpenSoil(map[y,x])))continue;
                if(m?.Crossing!=null || OnHill(m) && (!Plateau(m) || poolBrush))continue;
                if(floor && !OnHill(m) &&
                    (CanResurface(p,m,map[y,x],top[y,x]) || m==null || m.Terrain is "wild:soil" or "wild:plant" or "wild:tree"))
                {
                    bool vein=Patch(p,581+_soilPass*41)<Level(3)*.009;
                    // Broad shale shelves alternate with low beds of moss and exposed stone.
                    double bed=Patch(p,604+_soilPass*23);
                    sketch[p]=climate switch {8=>vein?12:10,9=>vein?14:11,10=>vein?10:12,12=>vein && bed<.5?11:15,
                        _=>vein?(bed<.47?12:11):bed>.69 && Level(3)>0?10:14};
                }
                if(m!=null && !Plateau(m) && m.Terrain is not ("wild:soil" or "wild:tree" or "wild:plant"))continue;
                if(top[y,x]>=0 && top[y,x]!=m?.Detail && top[y,x]!=m?.Crown)continue;
                if(reserved.Contains(p))continue;
                if(m?.Terrain=="wild:tree" && (!Generating || !large || m.Plant is not (19 or 23) && !(fen && m.Plant==Cap) ||
                    locked.Contains(m.Stamp) || top[y,x]!=m.Crown))continue;
                if(m?.Terrain=="wild:plant" && (!Generating || top[y,x]!=m.Detail ||
                    !(blooms && (ClassicDark?m.Plant is 5 or 6:m.Plant is 21 or 22) || small && m.Plant is Seam or Flint or Bramble || regional && m.Plant is Flint or Bramble)))continue;
                if(m==null && !OpenSoil(map[y,x]) || saved && fen && Habitat(p)==13)continue;
                open.Add(p);
            }
            if(sketch.Count>0)
            {
                PaintRegions(sketch);
                // Never expand a localized generation selection or replace scenery on its fringe.
                foreach(var p in Output.Keys.Where(p=>!Inside(p) && _known.GetValueOrDefault(p)?.Biome is not >0).ToArray()){Output.Remove(p);Canopy.Remove(p);}
            }
            DecorBook.Mark Mark(PixelPoint p)=>Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p)??new(map[p.Y,p.X],0);
            foreach(var p in open)
            {
                var m=Mark(p);
                if(m.Terrain is not ("wild:plant" or "wild:tree"))continue;
                Canopy[p]=-1;
                Output[p]=ClearWild(m);
            }
            uint[] Pixels(int id)=>TerrainPictures.GetValueOrDefault(id)??_w._openPicture.TilePictures.GetValueOrDefault(id);
            var fill=new HashSet<PixelPoint>();
            if(poolBrush)fill.UnionWith(open);
            else if(preview)fill.UnionWith(_previewWater.Where(open.Contains));
            else if(Generating && !refine)
            {
                int budget=(int)(open.Count*Math.Pow(Level(2)*.01,1.33)*.72);
                var low=AwayFromSaved(open,m=>m.Terrain is "auto:lake" or "dark:pool")
                    .Where(p=>!OnHill(Mark(p))).OrderBy(p=>Patch(p,277)).Take(budget).ToHashSet();
                foreach(var p in low)
                    if(low.Contains(new(p.X+1,p.Y)) && low.Contains(new(p.X,p.Y+1)) && low.Contains(new(p.X+1,p.Y+1)))
                        for(int j=0;j<2;j++)for(int i=0;i<2;i++)fill.Add(new(p.X+i,p.Y+j));
                _previewWater=new(fill);
            }
            if(fill.Count>0)
            {
                pools.UnionWith(fill);open.ExceptWith(fill);
                var dirty=new HashSet<PixelPoint>(fill);
                foreach(var p in fill)
                    for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++)
                    {
                        var q=new PixelPoint(p.X+i,p.Y+j);
                        if(pools.Contains(q))dirty.Add(q);
                    }
                Contour Edge(bool hot)=>new((x,y)=>{
                    var q=new PixelPoint(x,y);
                    return pools.Contains(q) && (fill.Contains(q)?volcanic:IsLava(_known.GetValueOrDefault(q)))==hot;
                },true);
                var spring=Edge(false);var molten=Edge(true);
                foreach(var p in dirty)
                {
                    var m=Mark(p);
                    int under=m.Terrain=="dark:pool"?m.Under:m.Tile;
                    bool lava=fill.Contains(p)?volcanic:IsLava(m);
                    if(ClassicDark)
                    {
                        ClassicWater(p,Edge(lava),Mark(p));
                        continue;
                    }
                    var px=SpringTile(p,lava?molten:spring,Pixels(under),out int surface,lava);
                    int detail=Canopy[p]=Variant(px);
                    Output[p]=new(under,0,"dark:pool",Under:under,Detail:detail,Surface:surface,WaterArt:true,
                        Plant:PoolKind(lava),Biome:m.Biome,ClassicDark:m.ClassicDark,GroundSource:m.GroundSource);
                }
            }
            if(poolBrush)return;
            int power=Generating?Level(0):(int)_density.Value;
            var spacing=new Spacing(this,open);
            var occupied=new HashSet<PixelPoint>();
            if(fen && large || brush==24)FenCaps(open,occupied,spacing,Mark,power,saved?roots:null);
            if(Generating && !fen && large)ScatterStands(open,occupied,spacing,Mark,saved?roots:null,power);
            if(large && power>0 && (!forest || YoungAmount<100))
            {
                int salt=713+_treePass*43;
                bool roomForCluster=!Generating && open.Count>=4 && open.Any(q=>CanGrow(q,open));
                foreach(var p in open.OrderBy(p=>Noise(p.X,p.Y,salt)))
                {
                    if(occupied.Contains(p) || forest && IsYoung(p,salt))continue;
                    int x=p.X,y=p.Y;
                    bool fit(int w,int h)
                    {
                        for(int j=0;j<h;j++)for(int i=0;i<w;i++)
                        {
                            var q=new PixelPoint(x+i,y+j);
                        if(!open.Contains(q) || occupied.Contains(q) || Mark(q).Rise!=Mark(p).Rise ||
                            saved && Habitat(q)==13)return false;
                        }
                        return true;
                    }
                    int h=forest?5:2,w=forest?4:2;
                    if(!fit(w,h) || !forest && Generating && Noise(x,y,salt+6)<2600){if(forest)continue;h=w=1;}
                    if(roomForCluster && occupied.Count==0 && w==1)continue;
                    if((Generating || occupied.Count>0) &&
                        Noise(x,y,salt+1)>=power*(w==1?4:forest?17:11)*(0.35+Patch(p,332)))continue;
                    int v=Noise(x,y,salt+3)%5;
                    var anchor=new PixelPoint(x+(forest?1:0),y+h-1);
                    if(forest?!spacing.CanPlant(anchor,TreeGap) || !spacing.CanPlant(new(anchor.X+1,y+h-1),TreeGap):
                        !spacing.CanPlace(anchor,true,w>1) || w>=2 && !spacing.CanPlace(new(anchor.X+1,y+h-1),true,true))continue;
                    if(saved && !ReserveRoots(open,roots,anchor,w>1?2:1,1))continue;
                    var image=forest?null:Formation(w,v);
                    string stamp=Guid.NewGuid().ToString("N");
                    for(int j=0;j<h;j++)for(int i=0;i<w;i++)
                    {
                        var q=new PixelPoint(x+i,y+j);
                        var piece=new uint[256];
                        for(int k=0;k<256;k++)
                        {
                            if(forest)
                            {
                                var c=_regionTiles[28+j*4+i][k];
                                piece[k]=DarkTreeInk(c);
                            }
                            else piece[k]=image[(j*16+k/16)*16*w+i*16+k%16];
                        }
                        if(!piece.Any(c=>c!=0))continue;
                        var m=Mark(q);
                        bool baseCell=j==h-1 && (!forest || i is 1 or 2);
                        int id=baseCell?Variant(Pixels(m.Tile),1):m.Tile;
                        int crown=Canopy[q]=Variant(piece);
                        Output[q]=new(id,y+h,"wild:tree",stamp,m.Tile,crown,Plant:forest?23:19,Biome:m.Biome,ClassicDark:m.ClassicDark,GroundSource:m.GroundSource,Rise:m.Rise,HillBase:m.HillBase,Ramp:m.Ramp,Ivy:m.Ivy,Surface:m.Surface,RefineBase:m.RefineBase,OpenHillEdge:m.OpenHillEdge);
                        occupied.Add(q);
                        if(baseCell){spacing.Accept(q,true);if(forest)spacing.TreeBase(q);}
                    }
                }
            }
            if(small || brush is 19 or 23 or 25 or 26)
                FenVeins(open,occupied,spacing,Mark,reserved,all,brush,power,saved?roots:null);
            if(regional)
            {
                RegionalShrubs(open,occupied,spacing,Mark,saved?roots:null,Level(1),-1);
                FaceGarden(all,reserved,Level(1));
            }
            if(!blooms)return;
            int density=Generating?Level(1):(int)_density.Value;
            foreach(var p in open)
            {
                if(occupied.Contains(p))continue;
                if(saved && Habitat(p)==13)continue;
                int salt=122+_plantPass*73;
                bool shore=pools.Contains(new(p.X+1,p.Y)) || pools.Contains(new(p.X-1,p.Y)) ||
                    pools.Contains(new(p.X,p.Y-1)) || pools.Contains(new(p.X,p.Y+1));
                if((Generating || open.Count>1) && Noise(p.X,p.Y,salt)>=density*(Generating?shore?48:4+Patch(p,salt)*19:100))continue;
                int kind=Generating?(Patch(p,salt+5)*.75+Noise(p.X,p.Y,91)*.000025<.5?21:22):brush;
                var m=Mark(p);
                int detail=Canopy[p]=Variant(SpectralFlower(kind,Noise(p.X,p.Y,salt+11)%6));
                Output[p]=new(m.Tile,0,"wild:plant",Under:m.Tile,Detail:detail,Plant:ClassicDark?kind==21?5:6:kind,Biome:m.Biome,ClassicDark:m.ClassicDark,GroundSource:m.GroundSource,Rise:m.Rise,HillBase:m.HillBase,Ramp:m.Ramp,Ivy:m.Ivy,Surface:m.Surface,RefineBase:m.RefineBase,OpenHillEdge:m.OpenHillEdge);
            }
        }

        private static bool CanGrow(PixelPoint p,HashSet<PixelPoint> open)
        {
            for(int j=0;j<2;j++)for(int i=0;i<2;i++)if(!open.Contains(new(p.X+i,p.Y+j)))return false;
            return true;
        }

        private static int PoolKind(bool lava)=>lava?SpectralMotion.Lava:SpectralMotion.Pool;
        private static bool IsLava(DecorBook.Mark m)=>m?.Terrain=="dark:pool" && m.Plant==SpectralMotion.Lava;

        // Smooth, deterministic heat fields in world pixels keep contact seams
        // continuous without repeating an identical ripple on every tile.
        private static double Heat(double x,double y,int salt)
        {
            int i=(int)Math.Floor(x),j=(int)Math.Floor(y);
            double u=x-i,v=y-j;u=u*u*(3-2*u);v=v*v*(3-2*v);
            double a=(1-u)*Fleck(i,j,salt)+u*Fleck(i+1,j,salt);
            double b=(1-u)*Fleck(i,j+1,salt)+u*Fleck(i+1,j+1,salt);
            return ((1-v)*a+v*b)/255;
        }

        private static uint[] SpringTile(PixelPoint p,Contour bank,uint[] ground,out int surface,bool lava=false)
        {
            var tile=new uint[256];
            var colors=lava?SpectralMotion.Molten:SpectralMotion.Liquid;
            surface=0;
            for(int j=0;j<16;j++)for(int i=0;i<16;i++)
            {
                int x=p.X*16+i,y=p.Y*16+j,k=j*16+i;
                double d=bank.Sample(x,y).d;
                if(lava && d>=8)
                {
                    double warp=Heat(x*.16,y*.18,421)-.5;
                    double bed=Heat(x*.048+warp*.24,y*.072,661);
                    double cracks=Heat(x*.094,y*.135+warp*.55,124);
                    double seam=Math.Abs(cracks-.52+.19*(bed-.5));
                    int heat=seam<.024?5:seam<.065?4:seam<.12?3:bed<.36?1:bed<.69?2:3;
                    if(bed>.70 && heat>=4)heat++;
                    tile[k]=colors[d<10?Math.Max(3,heat):heat];
                }
                else if(d>=16){tile[k]=colors[2];}
                else
                {
                    double edge=d+.72*Math.Sin(.33*x+.24*y)+.46*Math.Sin(.53*y-.15*x);
                    uint c=ground[k];
                    int fleck=Fleck(x,y,59);
                    tile[k]=edge switch {
                        <-.25=>Tint(c,colors[4],18),
                        <.95=>Tint(c,colors[4],46),
                        <2.1=>Gem(lava?0x301820u:0x301830u),
                        <3.1=>colors[1],
                        <4.2=>colors[fleck>187?7:6],
                        <5.6=>colors[5],
                        <7.6=>colors[4],
                        <9.4=>colors[3],
                        _=>colors[2]};
                }
                if((i&7)==4 && (j&7)==4 && d>=2.8)surface|=9<<((j/8*2+i/8)*4);
            }
            return tile;
        }
    }
}
