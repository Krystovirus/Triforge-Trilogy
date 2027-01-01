using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Upper-layer brush stamps have a separate depth record. Journal their
    // removal with the same step that already owns the two visible layers.
    private void FinishSiteClearing(Step step,int[,] before)
    {
        string key=$"{OpenKey}/1/{before.GetLength(1)}/{before.GetLength(0)}";
        if(!_decor.Depth.TryGetValue(key,out var prior))return;
        var after=UpperOf(OpenKey);
        var remaining=new Dictionary<int,DecorBook.Mark>(prior);
        foreach(var (k,m) in prior)
        {
            int x=k&65535,y=k>>16;
            if((uint)x<before.GetLength(1) && (uint)y<before.GetLength(0) &&
               before[y,x]==m.Tile && after[y,x]!=m.Tile)remaining.Remove(k);
        }
        if(remaining.Count==prior.Count)return;
        step.Before["depth:"+key]=prior;
        step.After["depth:"+key]=remaining;
        PutDepth(key,remaining);
    }

    internal sealed partial class ShapeWindow
    {
        private sealed class SiteWork
        {
            internal readonly Dictionary<PixelPoint,DecorBook.Mark> Floors=new();
            internal readonly Dictionary<PixelPoint,int> Tops=new();
        }

        // Index once per preview. Touching a leaf selects just its own tree,
        // even when the adjacent crown is the same colour and height.
        private Dictionary<(PixelPoint,bool),List<PixelPoint>> SiteObjects(int[,] upper)
        {
            var parts=new Dictionary<(PixelPoint,bool),List<PixelPoint>>();
            foreach(var prop in _propsOnMap)
                foreach(var p in prop.Cells)parts[(p,false)]=prop.Cells;
            var key=$"{_w.OpenKey}/1/{_width}/{_height}";
            if(_w._decor.Depth.TryGetValue(key,out var marks))
            {
                foreach(var group in marks.Where(k=>k.Value.Stamp!=null).GroupBy(k=>k.Value.Stamp))
                {
                    var cells=new List<PixelPoint>();
                    foreach(var (id,m) in group)
                    {
                        var p=new PixelPoint(id&65535,id>>16);
                        if((uint)p.X>=_width || (uint)p.Y>=_height || upper[p.Y,p.X]!=m.Tile)continue;
                        cells.Add(p);
                    }
                    foreach(var p in cells)parts[(p,true)]=cells;
                }
            }
            // The same stamped flat: known by its whole pattern.
            foreach(var a in NativeStamps())
            {
                var tiles=new List<(int x,int y,int id)>();
                for(int y=0;y<a.GetLength(0);y++)for(int x=0;x<a.GetLength(1);x++)if(a[y,x]>=0)tiles.Add((x,y,a[y,x]));
                if(tiles.Count<2)continue;
                for(int y=0;y<=_height-a.GetLength(0);y++)for(int x=0;x<=_width-a.GetLength(1);x++)
                {
                    if(upper[y+tiles[0].y,x+tiles[0].x]!=tiles[0].id)continue;
                    if(!tiles.TrueForAll(t=>upper[y+t.y,x+t.x]==t.id && !parts.ContainsKey((new(x+t.x,y+t.y),true))))continue;
                    var cells=tiles.ConvertAll(t=>new PixelPoint(x+t.x,y+t.y));
                    foreach(var p in cells)parts[(p,true)]=cells;
                }
            }
            return parts;
        }

        private bool PrepareSite(PixelPoint p,SiteWork work,Dictionary<(PixelPoint,bool),List<PixelPoint>> parts,
            int[,] upper,HashSet<PixelPoint> blocked,bool approach,bool replaceBrush=false)
        {
            var map=_w.Painted;
            var at=_known.GetValueOrDefault(p);
            if(blocked.Contains(p) || at?.Design!=null || at?.Crossing!=null || at?.Cascade!=null || at?.Piece!=null)return false;
            int above=upper[p.Y,p.X];
            if(above>=0 && !work.Tops.ContainsKey(p) && above!=at?.Crown && above!=at?.Detail)
            {
                if(parts.TryGetValue((p,true),out var high))
                {
                    foreach(var q in high)
                    {
                        int id=upper[q.Y,q.X];
                        var below=_known.GetValueOrDefault(q);
                        if(blocked.Contains(q) || below?.Design!=null || below?.Crossing!=null || below?.Cascade!=null || below?.Piece!=null || !replaceBrush && !NativeDecoration(id))return false;
                        work.Tops[q]=below?.Detail>=0?below.Detail:below?.Crown??-1;
                    }
                }
                // Only standalone scenery can be lifted without a group.
                else if(SinglePlant(above) || replaceBrush)work.Tops[p]=-1;
                else return false;
            }
            if(work.Floors.ContainsKey(p))return true;
            if(approach && (at?.Terrain=="auto:path" || at?.Trail==true))return true;
            if(parts.TryGetValue((p,false),out var low))
            {
                foreach(var q in low)if(!Lift(q,true))return false;
                return true;
            }
            if(at?.Terrain is "wild:plant" or "wild:tree" or "blend:decor" or "auto:path" ||
               SinglePlant(map[p.Y,p.X]) || GroundDetail(at) || at is {Terrain:"wild:soil",Detail:>=0})
                return Lift(p,false);
            return true;

            bool Lift(PixelPoint q,bool grouped)
            {
                if(work.Floors.ContainsKey(q))return true;
                var m=_known.GetValueOrDefault(q)??new DecorBook.Mark(map[q.Y,q.X],0);
                if(blocked.Contains(q) || m.Design!=null || m.Crossing!=null || m.Cascade!=null ||
                   m.Ramp || m.Surface>0 || m.WaterArt)return false;
                int top=work.Tops.GetValueOrDefault(q,upper[q.Y,q.X]);
                if(top>=0 && top!=m.Detail && top!=m.Crown)return false;
                DecorBook.Mark floor;
                if(m.Terrain is "wild:tree" or "wild:plant")
                {
                    if(m.Under<0)return false;
                    floor=ClearWild(m);
                }
                else if(m.Terrain is "blend:decor" or "auto:path" ||
                        m.Terrain==null && (SinglePlant(m.Tile) || grouped && (NativeDecoration(m.Tile) || replaceBrush && m.Stamp!=null && m.Under>=0)))
                {
                    if(m.Rise>0)return false;
                    int id=m.Under>=0 && OpenSoil(m.Under)?m.Under:LocalFloor(q);
                    if(id<0)return false;
                    floor=new(id,0,m.Biome>0?"wild:soil":null,Biome:m.Biome,GroundSource:m.GroundSource);
                }
                else if(!grouped && (GroundDetail(m) || m is {Terrain:"wild:soil",Detail:>=0}))
                    floor=m with {Detail=-1,Plant=0};
                else return false;
                if(GroundPixels(floor.Tile)==null)return false;
                work.Floors[q]=floor;
                work.Tops[q]=-1;
                return true;
            }

            // Hand-painted native props may predate saved ground information.
            // Prefer nearby clean floor over an unrelated default grass colour.
            int LocalFloor(PixelPoint q)
            {
                for(int radius=1;radius<=4;radius++)
                    for(int y=q.Y-radius;y<=q.Y+radius;y++)for(int x=q.X-radius;x<=q.X+radius;x++)
                    {
                        if((uint)x>=_width || (uint)y>=_height || Math.Max(Math.Abs(x-q.X),Math.Abs(y-q.Y))!=radius)continue;
                        var m=_known.GetValueOrDefault(new(x,y));
                        if(m!=null && (m.Stamp!=null || m.Rise>0 || m.Terrain is not (null or "wild:soil")))continue;
                        if(OpenSoil(map[y,x]))return map[y,x];
                    }
                return OpenSoil(Fallback)?Fallback:-1;
            }
        }

        private static bool SinglePlant(int tile)=>tile is 54 or 527 or 149 or 217 or 218 or 225 or 226 or 113;
    }
}
