using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal enum Ink { Pan, Protect, Release, Restore, Biome, Height, Water, Land, Road, Clearing, Forest, River, Ridge, Valley }
    private static int ElevationColor(int tier)=>tier switch {
        1=>0xac8651,2=>0xd7bc8c,3=>0xffefd9,4=>0xe69b78,5=>0xc37286,6=>0xb793e0,7=>0xdcf4ff,_=>0x4e874c};
    internal record Guide(int Biome=0,int Height=-1,int Wet=-1,int Cover=0,bool Road=false,bool Sheer=false);
    internal sealed record Sketch(Dictionary<PixelPoint,Guide> Paint,HashSet<PixelPoint> Protected,int Seed)
    {
        internal Sketch Copy()=>new(new(Paint),new(Protected),Seed);
    }
    internal sealed partial class Continent
    {
        internal readonly HashSet<PixelPoint> Bare=[];
        internal readonly HashSet<PixelPoint> Forest=[];
        internal Continent(Spread spread,int seed)
        {
            Seed=seed;
            var xs=spread.Maps.Select(m=>(int)m.Box.Left).Distinct().Order().ToArray();
            var ys=spread.Maps.Select(m=>(int)m.Box.Top).Distinct().Order().ToArray();
            Columns=xs.Length;Rows=ys.Length;
            _x=[..xs,(int)spread.Maps.Max(m=>m.Box.Right)];
            _y=[..ys,(int)spread.Maps.Max(m=>m.Box.Bottom)];
            Hubs=new PixelPoint[Columns*Rows];District=new int[Hubs.Length];
            if(Hubs.Length!=spread.Maps.Count || Width>640 || Height>640)
                throw new InvalidOperationException("Choose a complete rectangular group up to 640 × 640 tiles.");
            for(int n=0;n<Hubs.Length;n++)
            {
                var p=Origin(n);
                if(spread.Maps[n].Box!=new Rect(p.X,p.Y,Wide(n),Tall(n)))
                    throw new InvalidOperationException("Region sizes must line up along shared borders.");
                Hubs[n]=new(p.X+Wide(n)/2,p.Y+Tall(n)/2);
            }
            Soil=new int[Height,Width];Rise=new int[Height,Width];HeightMap=new double[Height,Width];
        }

        internal Continent CopyLand(int seed)
        {
            var copy=new Continent(Columns,Rows,seed,echo:this,layoutSeed:Geography.LayoutLock>0?LayoutSeed:seed){Dark=Dark,Geography=Geography};
            Array.Copy(Soil,copy.Soil,Soil.Length);Array.Copy(Rise,copy.Rise,Rise.Length);
            Array.Copy(HeightMap,copy.HeightMap,HeightMap.Length);Hubs.CopyTo(copy.Hubs,0);
            copy.Water.UnionWith(Water);copy.Road.UnionWith(Road);copy.Reserve.UnionWith(Reserve);
            copy.Ramps.UnionWith(Ramps);copy.River.UnionWith(River);copy.Links.AddRange(Links);
            copy.Approaches.UnionWith(Approaches);copy.PortalLandings.UnionWith(PortalLandings);
            return copy;
        }
        internal void Sculpt(Sketch sketch,HashSet<PixelPoint> keep)
        {
            bool Inside(PixelPoint p)=>At(p.X,p.Y)>=0;
            bool Fixed(PixelPoint p)=>keep.Contains(p) || sketch.Protected.Contains(p);
            var lifted=new HashSet<PixelPoint>();
            foreach(var (p,g) in sketch.Paint)
            {
                if(!Inside(p) || Fixed(p))continue;
                if(g.Biome>0)Soil[p.Y,p.X]=g.Biome;
                if(g.Wet==1 && !Road.Contains(p)){Water.Add(p);Rise[p.Y,p.X]=0;Ramps.Remove(p);}
                if(g.Wet==0 || g.Road)Water.Remove(p);
                if(g.Road){Road.Add(p);Reserve.Add(p);Rise[p.Y,p.X]=0;Ramps.Remove(p);}
                if(g.Height>=0 && !Water.Contains(p) && !Road.Contains(p))
                {
                    Rise[p.Y,p.X]=g.Height;Ramps.Remove(p);
                    if(g.Height>0)lifted.Add(p);
                }
                if(g.Cover<0)Bare.Add(p);
                if(g.Cover>0)Forest.Add(p);
            }
            // Step hand-drawn cliffs down one tier at a time inside the brush.
            int ceiling=lifted.Count==0?0:lifted.Max(p=>Rise[p.Y,p.X]);
            // A one-tile shelf is mostly hidden by the next ledge. On broad
            // high strokes reserve two tiles per step, without reducing the
            // selected peak on narrow strokes, or changing existing low hills.
            if(ceiling>3)WidenShelves(lifted,sketch);
            for(int k=1;k<ceiling;k++)
            foreach(var p in lifted)
            {
                if(sketch.Paint[p].Sheer)continue;
                int h=Rise[p.Y,p.X];
                foreach(var q in Adjacent(p))if(Inside(q))h=Math.Min(h,1+Rise[q.Y,q.X]);
                Rise[p.Y,p.X]=h;
            }
            for(int tier=1;tier<=ceiling;tier++)
            {
                var free=lifted.Where(p=>Rise[p.Y,p.X]>=tier).ToHashSet();
                while(free.Count>0)
                {
                    var part=new List<PixelPoint>{free.First()};free.Remove(part[0]);
                    for(int j=0;j<part.Count;j++)foreach(var q in Adjacent(part[j]))if(free.Remove(q))part.Add(q);
                    bool Ramp(PixelPoint p)
                    {
                        if(!RoomForRamp(p))return false;
                        for(int dx=0;dx<2;dx++)
                        {
                            var foot=new PixelPoint(p.X+dx,p.Y+1);
                            if(!lifted.Contains(new(p.X+dx,p.Y)) || Fixed(foot) || Water.Contains(foot) ||
                                Rise[p.Y,p.X+dx]!=tier || Rise[p.Y-1,p.X+dx]<tier)return false;
                            int drop=tier-Rise[foot.Y,foot.X];
                            if(drop<1 || Rise[foot.Y,foot.X]!=Rise[foot.Y,p.X])return false;
                            if(drop==1)continue;
                            for(int dy=0;dy<=FaceRows(drop);dy++)
                            {
                                var run=new PixelPoint(foot.X,p.Y-dy);
                                if(!lifted.Contains(run) || !sketch.Paint[run].Sheer || At(run.X,run.Y)!=At(p.X,p.Y) ||
                                    Rise[run.Y,run.X]!=tier)return false;
                            }
                        }
                        return true;
                    }
                    double middle=ceiling>3?part.Average(p=>p.X):0;
                    var at=part.Where(Ramp).OrderByDescending(p=>p.Y)
                        .ThenBy(p=>Math.Abs(p.X+.5-middle)).ThenBy(p=>p.X).FirstOrDefault();
                    if(at==default)continue;
                    for(int j=0;j<2;j++){Ramps.Add(new(at.X+j,at.Y));Reserve.Add(new(at.X+j,at.Y+1));}
                }
            }
        }
        private void WidenShelves(HashSet<PixelPoint> lifted,Sketch sketch)
        {
            var remaining=lifted.Where(p=>Rise[p.Y,p.X]>3 && !sketch.Paint[p].Sheer).ToHashSet();
            while(remaining.Count>0)
            {
                var first=remaining.First();
                int height=Rise[first.Y,first.X];
                var part=new List<PixelPoint>{first};
                remaining.Remove(first);
                var rim=new Queue<PixelPoint>();
                var distance=new Dictionary<PixelPoint,int>();
                for(int i=0;i<part.Count;i++)
                {
                    var p=part[i];
                    foreach(var q in Adjacent(p))
                    {
                        if(At(q.X,q.Y)<0)continue;
                        int h=Rise[q.Y,q.X];
                        if(h==height && remaining.Remove(q))part.Add(q);
                        if(h==0 && distance.TryAdd(p,0))rim.Enqueue(p);
                    }
                }
                if(rim.Count==0 || part.Count<4*(height-1))continue;
                var cells=part.ToHashSet();
                while(rim.TryDequeue(out var p))
                    foreach(var q in Adjacent(p))
                        if(cells.Contains(q) && distance.TryAdd(q,distance[p]+1))rim.Enqueue(q);
                if(distance.Values.Max()<2*(height-1))continue;
                foreach(var (p,d) in distance)Rise[p.Y,p.X]=Math.Min(height,1+d/2);
            }
        }
        internal static PixelPoint[] Adjacent(PixelPoint p)=>[new(p.X-1,p.Y),new(p.X+1,p.Y),new(p.X,p.Y-1),new(p.X,p.Y+1)];
    }


    internal sealed class Landscape
    {
        internal readonly MainWindow Owner;
        internal readonly Spread World;
        internal readonly Continent Base;
        internal readonly HashSet<PixelPoint> Keep=[];
        internal readonly HashSet<PixelPoint> Guards=[];
        private string GuardKey(int n)=>$"{World.Maps[n].Id}/{Base.Wide(n)}/{Base.Tall(n)}";
        internal void StoreGuards(DecorBook book,HashSet<PixelPoint> guards)
        {
            for(int n=0;n<World.Maps.Count;n++)
            {
                var key=GuardKey(n);
                var cells=Base.Cells(n).Where(guards.Contains).Select(p=>Base.Local(n,p))
                    .Select(q=>q.Y*Base.Wide(n)+q.X).ToArray();
                if(cells.Length>0)(book.WorldGuards??=new())[key]=cells;
                else book.WorldGuards?.Remove(key);
            }
            if(book.WorldGuards?.Count==0)book.WorldGuards=null;
        }
        internal readonly bool Live;
        internal readonly int Density;
        internal readonly Dictionary<PixelPoint,DecorBook.Mark> Old=[];
        internal Landscape(MainWindow w,Spread world,Continent draft=null,int density=58)
        {
            Owner=w;World=world;Live=draft==null;Density=density;
            Base=draft??new Continent(world,42173);
            int classic=0,extended=0;
            void Guard(PixelPoint p,int r)
            {
                for(int i=-r;i<=r;i++)for(int j=-r;j<=r;j++)Keep.Add(new(p.X+i,p.Y+j));
            }
            if(!Live)
            {
                Keep.UnionWith(Base.Approaches);Keep.UnionWith(Base.Road);
                foreach(var h in Base.Hubs)Guard(h,3);
                foreach(var p in Base.Ramps)
                {
                    Guard(p,1);
                    if(p.Y+1>=Base.Height)continue;
                    int drop=Base.Rise[p.Y,p.X]-Base.Rise[p.Y+1,p.X];
                    if(drop>1)for(int dy=1;dy<FaceRows(drop);dy++)
                    {
                        if(p.Y<dy || Base.Rise[p.Y-dy,p.X]!=Base.Rise[p.Y,p.X])break;
                        Guard(new(p.X,p.Y-dy),1);
                    }
                }
                return;
            }
            for(int n=0;n<world.Maps.Count;n++)
            {
                var m=world.Maps[n];var id=m.Id;var field=w._project.Map(id);
                if(field?.Region==null || field.Tileset<=0 || !w._decor.Depth.TryGetValue(
                    $"{FieldKey(id)}/0/{field.Width}/{field.Height}",out var marks))
                    throw new InvalidOperationException("Choose a generated project world with terrain data.");
                Base.Dark=field.Look==NightLook;
                if(Base.Dark)
                {
                    foreach(var mark in marks.Values.Where(v=>v.Biome is >=10 and <=15))
                        if(mark.ClassicDark)classic++;else extended++;
                }
                var lower=w._work.GetValueOrDefault(FieldKey(id))??w.BookTiles(id);
                var upper=w.UpperOf(FieldKey(id));var o=Base.Origin(n);
                if(w._decor.WorldGuards?.GetValueOrDefault(GuardKey(n)) is {} saved)
                    foreach(int index in saved)
                        if((uint)index<field.Width*field.Height)Guards.Add(new(o.X+index%field.Width,o.Y+index/field.Width));
                foreach(var p in Base.Cells(n))
                {
                    var q=Base.Local(n,p);var mark=marks.GetValueOrDefault(q.Y<<16|q.X);
                    Base.Soil[p.Y,p.X]=mark?.Biome is >=2 and <=15?mark.Biome:Base.Dark?10:9;
                    if(mark==null){Keep.Add(p);continue;}
                    Old[p]=mark;
                    if(mark.Terrain=="auto:lake")Base.Water.Add(p);
                    if(mark.Terrain=="auto:path"){Base.Road.Add(p);Keep.Add(p);}
                    Base.Rise[p.Y,p.X]=mark.Rise;
                    if(mark.Ramp){Base.Ramps.Add(p);Guard(p,1);}
                    if(mark.Piece!=null || mark.Design!=null || mark.Crossing!=null || mark.Cascade!=null)Guard(p,1);
                    if(mark.Tile!=lower[q.Y,q.X] || (mark.Detail>=0?mark.Detail:mark.Crown)!=upper[q.Y,q.X] ||
                        mark.Terrain is not ("wild:soil" or "wild:plant" or "auto:lake" or "auto:hill" or "wild:tree"))Keep.Add(p);
                }
                if(w._project.Start is {Room:null} start && start.Map==id)Guard(new(o.X+start.X,o.Y+start.Y),2);
                foreach(var ev in w._book.Events)
                {
                    if(ev.Map==EventBook.FieldKey(id))Guard(new(o.X+ev.X,o.Y+ev.Y),1);
                    foreach(var c in ev.Pages.SelectMany(page=>page.Commands).Where(c=>c.Op=="transfer" && c.Arg(0)==3 && c.Arg(1)==id))
                        Guard(new(o.X+c.Arg(2),o.Y+c.Arg(3)),1);
                }
            }
            if(Base.Dark)Base.Geography=Base.Geography with{ClassicDark=classic>=extended};
        }
        internal HashSet<PixelPoint> Changed(Sketch s)
        {
            var cells=s.Paint.Keys.Where(p=>!Keep.Contains(p) && !s.Protected.Contains(p)).ToHashSet();
            // Rebuild the exposed waterline, leaving protected coasts intact.
            foreach(var p in cells.ToArray())
            {
                var g=s.Paint[p];
                if(g.Wet<0 || (g.Wet==1)==Base.Water.Contains(p))continue;
                for(int i=-2;i<=2;i++)for(int j=-2;j<=2;j++)
                {
                    var q=new PixelPoint(p.X+i,p.Y+j);
                    if(Base.Water.Contains(q) && !Keep.Contains(q) && !s.Protected.Contains(q))cells.Add(q);
                }
            }
            // A tree crown and its trunk must always be replaced together.
            foreach(var tree in Old.Where(k=>k.Value.Terrain=="wild:tree").GroupBy(k=>k.Value.Stamp))
                if(tree.Key==null || tree.Any(t=>!cells.Contains(t.Key)))foreach(var t in tree)cells.Remove(t.Key);
            return cells;
        }
    }


    private void InvalidateSketch(int[] ids)
    {
        foreach(int id in ids)
        {
            _work.Remove(FieldKey(id));_upper.Remove(FieldKey(id));
            _drawn.Remove((MapKind.Field,id));_thumbs.Remove((MapKind.Field,id));
        }
    }
    internal async Task CommitSketch(Landscape land,Continent plan,ShapeWindow canvas,HashSet<PixelPoint> patch,HashSet<PixelPoint> guards)
    {
        var world=WorldBook.FromJson(WorldJson());
        var decor=DecorBook.FromJson(_decor.ToJson());
        land.StoreGuards(decor,guards);
        var changed=(patch??[]).Select(p=>plan.At(p.X,p.Y)).Distinct().Order().ToArray();
        if(changed.Length==0)
        {
            if(guards.SetEquals(land.Guards))return;
            var protection=Begin("Protect world terrain",["decor"],MapNode.None,session:false);
            _decor=decor;
            protection.After["decor"]=Capture("decor");
            Push(protection);
            return;
        }
        var sources=new Dictionary<int,string>();
        // A save clears the live temporary-file table. Undo still needs any
        // new sheets which existed before this patch but were never saved.
        var originals=new Dictionary<int,string>();
        var ids=changed.Select(n=>land.World.Maps[n].Id).ToArray();
        foreach(int n in changed)
        {
            var map=world.Map(land.World.Maps[n].Id);
            int old=map.Tileset;
            originals[old]=TilesetFile(_project.Tilesets.Single(t=>t.Id==old));
            if(!File.Exists(originals[old]))throw new InvalidOperationException("Missing artwork for "+map.Name);
            if(!_blendTemps.Contains(originals[old]))
            {
                string backup=BlendTemp();
                File.Copy(originals[old],backup);
                originals[old]=backup;
            }
            int next=1+world.Tilesets.Max(t=>t.Id);
            sources[next]=WriteRegion(plan,n,canvas,map,world,decor,next,patch);
            // Keep shared sheets and any sheet referenced by another map.
            if(!world.Maps.Any(m=>m.Tileset==old) && world.Tilesets.Any(t=>t.Id==old && t.Picture==BookTileset.BlendOf(map.Id,old)))
                world.Tilesets.RemoveAll(t=>t.Id==old);
        }
        var step=Begin("Paint world terrain",["world","decor"],MapNode.None,session:false);
        foreach(int id in sources.Keys)originals[id]=_tilesetSources.GetValueOrDefault(id);
        step.Before["continentSheets"]=originals;
        step.Before["sketchMaps"]=ids;
        foreach(int id in ids)step.Maps.Add((MapKind.Field,id));
        try
        {
            RestoreContinentSheets(sources);InvalidateSketch(ids);
            LoadWorldJson(world.ToJson());_decor=decor;
            step.After["world"]=Capture("world");step.After["decor"]=Capture("decor");
            step.After["continentSheets"]=sources;step.After["sketchMaps"]=ids.ToArray();
            await Refresh(step,false);
        }
        catch
        {
            foreach(var (part,value) in step.Before)await Put(part,value);
            await Refresh(step,true);throw;
        }
        Push(step);
    }
}
