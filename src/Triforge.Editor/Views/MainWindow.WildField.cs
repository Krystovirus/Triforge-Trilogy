using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private bool PaintThroughWildTree(Prop prop,HashSet<PixelPoint> events,int[,] upper)
        {
            if(!prop.Cells.Any(p=>_known.GetValueOrDefault(p)?.Terrain=="wild:tree"))return false;
            var changes=prop.Cells.Where(Output.ContainsKey).ToArray();
            if(changes.Length==0)return true;
            if(prop.Cells.Any(events.Contains))
            {
                foreach(var p in changes)Output.Remove(p);
                return true;
            }
            bool cut=changes.Any(p=>_known[p].Terrain=="wild:tree" && _known[p].Under>=0 && _known[p].Tile!=_known[p].Under);
            foreach(var p in prop.Cells)
            {
                var m=_known[p];
                if(!cut)
                {
                    if(Output.TryGetValue(p,out var next))
                        Output[p]=next with {Foot=m.Foot,Crown=m.Crown,Stamp=m.Stamp,TreeDepth=m.TreeDepth};
                    continue;
                }
                if(upper[p.Y,p.X]==m.Crown || upper[p.Y,p.X]==m.Detail)Canopy[p]=-1;
                if(Output.TryGetValue(p,out var target))Output[p]=target with {Stamp=null,Crown=-1,Detail=-1,TreeDepth=null};
                else if(m.Terrain=="wild:tree")Output[p]=ClearWild(m);
                else Output[p]=m with {Foot=0,Stamp=null,Crown=-1,Detail=-1,TreeDepth=null};
            }
            return true;
        }

        private DecorBook.Mark ClearWild(DecorBook.Mark m)=>new(m.Under>=0?m.Under:Fallback,0,
            OnHill(m)?"auto:hill":"wild:soil",Biome:m.Biome,GroundSource:m.GroundSource,
            Rise:m.Rise,HillBase:m.HillBase,Surface:m.Surface,Ramp:m.Ramp,Ivy:m.Ivy,RefineBase:m.RefineBase,OpenHillEdge:m.OpenHillEdge);

        private void MakeWilderness(bool all)
        {
            int biome=Climate.SelectedIndex,brush=Generating?-1:Species.SelectedIndex;
            var top=SourceTop;
            var land=SourceMap;
            bool inside(PixelPoint p)=>all || _mask.Contains(p);
            int density=Generating?Level(1):(int)_density.Value;
            bool refine=Generating && _refineMode;
            bool fresh=Generating && _previewWater!=null;
            bool saved=refine && !fresh;
            var roots=new HashSet<PixelPoint>();
            bool trees=Generating?(fresh || !refine || Scope.SelectedIndex is 0 or 2):brush<4;
            bool plants=Generating?(fresh || !refine || Scope.SelectedIndex is 0 or 1):brush is >=4 and <=11 or 18;
            bool regional=Generating && (fresh || !refine || Scope.SelectedIndex is 0 or 4);
            bool soil=Generating?(fresh || !refine):brush is >=12 and <=17;
            var protect=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            ReserveCrossings(protect);
            if(_heldLayers!=null)protect.UnionWith(_heldLayers);
            if(_w._project.Start is {Room:null} s && s.Map==_w._open.Id)
                for(int y=-1;y<=1;y++)for(int x=-1;x<=1;x++)protect.Add(new(s.X+x,s.Y+y));
            var valid=new HashSet<PixelPoint>();
            var wet=new HashSet<PixelPoint>();
            var prior=new Dictionary<PixelPoint,DecorBook.Mark>();
            var existingTrees=new HashSet<string>();
            bool Natural(DecorBook.Mark m)=>m?.Terrain?.StartsWith("wild:")==true;
            bool Crown(DecorBook.Mark m)=>m?.Terrain=="wild:tree";
            if(brush==7)
            {
                var vines=_mask.Where(p=>Elevation(_known.GetValueOrDefault(p)).Level>0)
                    .ToDictionary(p=>p,p=>Elevation(_known[p]) with {Ivy=1});
                PaintHills(vines);
            }
            foreach(var (p,m) in _known)
            {
                if(m.Terrain=="auto:lake")wet.Add(p);
                if(Crown(m) && (!inside(p) || protect.Contains(p) || top[p.Y,p.X]!=m.Crown || OnHill(m) && !Plateau(m)))existingTrees.Add(m.Stamp);
            }
            for(int y=0;y<_height;y++)for(int x=0;x<_width;x++)
            {
                var p=new PixelPoint(x,y);
                if(!inside(p) || protect.Contains(p) || wet.Contains(p))continue;
                var m=_known.GetValueOrDefault(p);
                if(m?.Crossing!=null || OnHill(m) && (!Plateau(m) || brush==7 || brush>=12 || m.Crown>=0 && !Crown(m)))continue;
                if(m!=null && !Natural(m) && !Plateau(m) || top[y,x]>=0 && top[y,x]!=m?.Crown && top[y,x]!=m?.Detail)continue;
                if(m==null && !OpenSoil(land[y,x]))continue;
                if(Crown(m) && (!trees || existingTrees.Contains(m.Stamp) || !Generating))continue;
                if(m?.Terrain=="wild:plant" && (!Generating ||
                    (m.Plant is Flint or Bramble ? !regional : !plants)))continue;
                if(m?.Terrain is "wild:tree" or "wild:plant")prior[p]=m;
                valid.Add(p);
            }
            double scale=3+Level(4)*.115;
            double Field(PixelPoint p,int salt)=>.73*Region(p.X/scale+1.41,p.Y/scale-1.6,salt)+
                .27*Region(p.X*2.7/scale,p.Y*2.7/scale,salt+77);
            var water=new HashSet<PixelPoint>();
            if((Generating || brush==18) && _styles.Contains("Lake"))
            {
                if(refine)
                {
                    if(fresh && _previewWater!=null)water.UnionWith(_previewWater.Where(valid.Contains));
                }
                else if(brush==18)water.UnionWith(valid);
                else if(Level(2)>0)
                {
                    int budget=(int)(valid.Count*Math.Pow(Level(2)*.01,1.4)*.82);
                    var low=AwayFromSaved(valid,m=>m.Terrain is "auto:lake" or "dark:pool")
                        .Where(p=>!_known.ContainsKey(p)).OrderBy(p=>Field(p,47)).Take(budget).ToHashSet();
                    // Open the contour around a solid core, eliminating puddles narrower than their banks.
                    foreach(var p in low)
                    {
                        bool fits=true;
                        for(int j=-1;j<=1 && fits;j++)for(int i=-1;i<=1;i++)
                            if(!low.Contains(new(p.X+i,p.Y+j))){fits=false;break;}
                        if(fits)for(int j=-1;j<=1;j++)for(int i=-1;i<=1;i++)water.Add(new(p.X+i,p.Y+j));
                    }
                }
                if(Generating && !refine)_previewWater=new(water);
                if(water.Count>0)
                {
                    var original=_mask;
                    try { _mask=water;PlanTerrain();ContactDetails(); }
                    finally {_mask=original;}
                    // This pass only owns the new wetland. Never replace an old bank or adjoining stamp.
                    foreach(var p in Output.Keys.Where(p=>!water.Contains(p)).ToArray()){Output.Remove(p);Canopy.Remove(p);}
                    water.IntersectWith(Output.Keys);
                    wet.UnionWith(water);
                    valid.ExceptWith(water);
                }
            }
            static IEnumerable<PixelPoint> Neighbours(PixelPoint p)
            {
                yield return new(p.X-1,p.Y);yield return new(p.X+1,p.Y);yield return new(p.X,p.Y-1);yield return new(p.X,p.Y+1);
            }
            uint[] Pixels(int id)=>TerrainPictures.GetValueOrDefault(id)??_w._openPicture.TilePictures.GetValueOrDefault(id)??_w.UpperPixels(id);
            if(brush==18 || Generating && biome==4)
            foreach(var p in water)
            {
                // Put the marsh shallows on the same eight-pixel grid as the generated banks.
                // Dry margins and rock stay intact. The open channels become wadeable.
                var m=Output[p];
                var px=m.Detail>=0?Pixels(m.Detail):null;
                var art=px==null?new uint[256]:(uint[])px.Clone();
                int behavior=m.Surface<0?0x8888:m.Surface;
                for(int q=0;q<4;q++)
                    if(((behavior>>(q*4))&15)==8)behavior|=1<<(q*4);
                var under=Pixels(m.Tile);
                for(int i=0;i<256;i++)
                {
                    uint old=art[i]==0 && under!=null?under[i]:art[i];
                    if(!ShoreMotion.Wet(old))continue;
                    // Keep the field's existing ripples and light bands in the marsh.
                    art[i]=Tint(old,_atlas.Colors[5][2],(old&255)>130?16:43);
                }
                int detail=Canopy[p]=Variant(art);
                Output[p]=m with {Detail=detail,Surface=behavior,WaterArt=true};
            }
            if(plants && (Generating || brush is 10 or 11 or 18))
            foreach(var p in wet.OrderBy(p=>p.Y).ThenBy(p=>p.X))
            {
                if(!inside(p) || protect.Contains(p) || Generating && !water.Contains(p))continue;
                bool shore=Neighbours(p).Any(n=>!wet.Contains(n));
                int plant=brush is 10 or 11?brush:shore?11:10;
                if(plant==11 && !shore)continue;
                var m=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                if(m==null || m.Crown>=0 || top[p.Y,p.X]>=0 && top[p.Y,p.X]!=m.Detail)continue;
                int salt=921+_plantPass*73;
                if((Generating || _mask.Count!=1) && Noise(p.X,p.Y,salt)>=density*(brush is 10 or 11?100:plant==11?23:9))continue;
                var overlay=m.Detail>=0?Pixels(m.Detail):null;
                uint[] px=overlay==null?new uint[256]:(uint[])overlay.Clone();
                var art=Flora(plant,Noise(p.X,p.Y,salt+18)%5);
                for(int i=0;i<256;i++)if(art[i]!=0)px[i]=art[i];
                int detail=Canopy[p]=Variant(px);
                Output[p]=m with {Detail=detail,WaterArt=true};
            }
            if(brush is 10 or 11 or 18)return;
            foreach(var (p,m) in prior)
            {
                if(m.Crown>=0 || m.Detail>=0)Canopy[p]=-1;
                Output[p]=ClearWild(m);
            }
            var pattern=new Dictionary<PixelPoint,int>();
            // A clear spawn still shares the surrounding soil. Never give it
            // a tree, rock, bush or water, and keep both ends of a bridge free.
            var floors=new HashSet<PixelPoint>(valid);
            if(soil && Generating)
            {
                var fixedSpans=new HashSet<PixelPoint>();
                ReserveCrossings(fixedSpans);
                foreach(var q in protect)
                {
                    if((uint)q.X>=_width || (uint)q.Y>=_height || !inside(q) || top[q.Y,q.X]>=0 ||
                        fixedSpans.Contains(q) || _known.GetValueOrDefault(q)?.Terrain is not (null or "wild:soil"))continue;
                    if(OpenSoil(land[q.Y,q.X]))floors.Add(q);
                }
            }
            if(soil)foreach(var p in floors)
            {
                if(Generating && (_known.GetValueOrDefault(p)?.Biome>0 || OnHill(_known.GetValueOrDefault(p))))continue;
                int k=brush;
                if(Generating)
                {
                    double v=Field(p,108+_soilPass*17),d=Field(p,247+_soilPass*41);
                    bool damp=Neighbours(p).Any(wet.Contains);
                    double cover=Level(3)*(biome is 5 or 6?.0115:.008);
                    k=damp && biome==4 && d>.46?17:v<.89-cover?0:
                        biome switch {4=>d>.48?17:12,5=>d>.5?14:15,6=>d<.39?16:13,_=>d<.31?15:d>.69?13:12};
                }
                pattern[p]=k;
            }
            foreach(var (p,kind) in pattern)
            {
                int n=Noise(p.X,p.Y,571+_soilPass)%6;
                var texture=GroundArt(p,kind,pattern,n);
                int id=texture.AsSpan().SequenceEqual(FieldTile(52)) && Has(52)?52:Variant(texture);
                Output[p]=new(id,0,"wild:soil");
            }
            int Below(PixelPoint p)=>Output.GetValueOrDefault(p)?.Tile??land[p.Y,p.X];
            var used=new HashSet<PixelPoint>();

            if(trees)
            {
                int power=Generating?Level(0):density,salt=359+_treePass*23;
                // The trunk needs a flat shelf. Foliage can overhang a
                // steep rim, provided it leaves crossings and other art alone.
                var fringe=_known.Where(k=>k.Value.Terrain=="auto:hill" && k.Value.Crossing==null && !k.Value.Ramp && k.Value.Surface>0 &&
                    inside(k.Key) && !protect.Contains(k.Key) && top[k.Key.Y,k.Key.X]<0).Select(k=>k.Key).ToHashSet();
                if(Generating)
                {
                    DecorBook.Mark Ground(PixelPoint p)=>Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p)??new(land[p.Y,p.X],0);
                    ScatterStands(valid,used,new Spacing(this,valid),Ground,saved?roots:null,power,fringe,
                        q=>5+Field(q,335+_treePass*11)*17);
                }
                else foreach(var p in valid.Concat(fringe).OrderBy(a=>Noise(a.X,a.Y,salt)))
                {
                    int x=p.X,y=p.Y;
                    if(power==0 || used.Count>0 && Noise(x,y,salt+65)>=power*48)continue;
                    int tree=brush;
                    var (w,h)=TreeSize(tree);
                    if(x+w>_width || y+h>_height)continue;
                    bool fit=true;
                    for(int j=0;j<h && fit;j++)for(int i=0;i<w;i++)
                    {
                        var q=new PixelPoint(x+i,y+j);
                        bool foot=(j==h-2 || tree==2 && j==h-1) && (i==w/2-1 || i==w/2);
                        if(!valid.Contains(q) && (foot || !fringe.Contains(q)) || used.Contains(q) ||
                            (_known.GetValueOrDefault(q)?.Rise??0)!=(_known.GetValueOrDefault(p)?.Rise??0)){fit=false;break;}
                    }
                    if(!fit)continue;
                    var baseCell=new PixelPoint(x+w/2-1,y+h-2);
                    if(saved && ((Habitat(baseCell) is Dunes or Sand or 36 or 14 or 34 && Noise(x,y,salt+29)>1800) ||
                        !ReserveRoots(valid,roots,baseCell,2,tree==2?2:1)))continue;
                    int variant=Noise(x,y,salt+46)%4;
                    var art=WildTree(tree,variant);
                    string stamp=Guid.NewGuid().ToString("N");
                    for(int j=0;j<h;j++)for(int i=0;i<w;i++)
                    {
                        var q=new PixelPoint(x+i,y+j);
                        var piece=new uint[256];
                        for(int row=0;row<16;row++)Array.Copy(art,(j*16+row)*w*16+i*16,piece,row*16,16);
                        if(tree!=2 && j==h-1 && fringe.Contains(q) && (i==w/2-1 || i==w/2))
                            HangingRoots(piece,art,i,variant);
                        if(!piece.Any(c=>c!=0))continue;
                        used.Add(q);
                        int lower=Below(q);
                        bool trunk=(j==h-2 || tree==2 && j==h-1) && (i==w/2-1 || i==w/2);
                        int painted=trunk?Variant(Pixels(lower),1):lower;
                        var ground=Output.GetValueOrDefault(q)??_known.GetValueOrDefault(q);
                        int crown=Canopy[q]=Variant(HillPlant(piece,ground,j==h-2,j==h-1));
                        Output[q]=new(painted,y+h,"wild:tree",stamp,lower,crown,Biome:ground?.Biome??0,GroundSource:ground?.GroundSource??0,
                            Rise:ground?.Rise??0,HillBase:ground?.HillBase??0,Ivy:ground?.Ivy??0,Surface:ground?.Surface??-1,RefineBase:ground?.RefineBase??0,OpenHillEdge:ground?.OpenHillEdge??false);
                    }
                }
            }
            var spacing=plants || regional?new Spacing(this,valid):null;
            if(regional)
            {
                DecorBook.Mark Mark(PixelPoint p)=>Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p)??new(land[p.Y,p.X],0);
                RegionalShrubs(valid,used,spacing,Mark,saved?roots:null,density,-1);
                FaceGarden(all,protect,density);
            }
            if(plants)
            foreach(var p in valid)
            {
                if(used.Contains(p))continue;
                int x=p.X,y=p.Y,salt=711+_plantPass*47;
                if((Generating || _mask.Count>1) && Noise(x,y,salt)>=density*(Generating?4+Field(p,435+_plantPass)*36:100))continue;
                int roll=Noise(x,y,salt+2)%100;
                int type=Generating?biome switch{
                    2 or 7 when roll<59=>5,3 when roll<45=>roll<20?7:8,4 when roll<63=>roll<34?6:8,
                    5 or 6 when roll<64=>9,_=>roll<19?4:roll<48?5:roll<67?6:roll<74?7:roll<90?8:9}:brush;
                if(saved)
                {
                    int local=Habitat(p);
                    if(local==13)continue;
                    if(local is Dunes or Sand or 36)
                    {
                        if(roll>=40)continue;
                        type=roll<14?9:8;
                    }
                    else if(local is Marsh or Reeds or 12 or 37)type=roll<50?6:roll<78?8:5;
                    else if(local is Stone or 11 or 14 or 34 or 35)type=roll<36?9:roll<74?8:6;
                }
                // Generated shrubs and stones use living map16 objects above.
                // Leave the original decorative brushes available by hand.
                if(Generating && type is 4 or 9)continue;
                if(type is 4 or 9 && _mask.Count>1)
                {
                    if(!spacing.CanPlace(p,type==9))continue;
                    spacing.Accept(p,type==9);
                }
                int lower=Below(p);
                int id=type==9?Variant(Pixels(lower),1):lower;
                var ground=Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
                int detail=Canopy[p]=Variant(HillPlant(Flora(type,Noise(x,y,salt+7)%6),ground,false,true));
                Output[p]=new(id,0,"wild:plant",Under:lower,Detail:detail,Plant:type,Biome:ground?.Biome??0,GroundSource:ground?.GroundSource??0,
                    Rise:ground?.Rise??0,HillBase:ground?.HillBase??0,Ivy:ground?.Ivy??0,Surface:ground?.Surface??-1,RefineBase:ground?.RefineBase??0,OpenHillEdge:ground?.OpenHillEdge??false);
            }
        }
    }
}
