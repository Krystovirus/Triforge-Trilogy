using Avalonia;
using Avalonia.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        internal readonly CheckBox KeepGround=new(){Name="PreserveBrushGround",Content="Keep underlying ground",IsChecked=true,IsEnabled=false};
        internal int ClearedBrushCells;
        private readonly HashSet<PixelPoint> _clearingBlocked=new();
        private bool InBrushMap(PixelPoint p)=>(uint)p.X<_width&&(uint)p.Y<_height;

        // The clear operation always has a ground recovery policy. When the author
        // wants a clean slate, flatten only the cleared ordinary ground cells,
        // not height, ramps, active water or linked structures.
        private void ClearToPlainGround(SiteWork work)
        {
            if(KeepGround.IsChecked==true)return;
            foreach(var p in work.Floors.Keys.Concat(work.Tops.Keys).Distinct().ToArray())
            {
                var floor=work.Floors.GetValueOrDefault(p)??_known.GetValueOrDefault(p)??new DecorBook.Mark(_w.Painted[p.Y,p.X],0);
                if(floor.Rise>0||floor.Surface>0||floor.Ramp||floor.WaterArt||floor.Design!=null||floor.Crossing!=null||floor.Cascade!=null||floor.Piece!=null)continue;
                if(floor.Stamp!=null||floor.Crown>=0||floor.Detail>=0||floor.Terrain is not (null or "wild:soil" or "auto:path"))continue;
                if(OpenSoil(Fallback))work.Floors[p]=new(Fallback,0);
            }
        }

        private static void MergeSite(SiteWork into,SiteWork part)
        {
            foreach(var (p,m) in part.Floors)into.Floors[p]=m;
            foreach(var (p,id) in part.Tops)into.Tops[p]=id;
        }

        private void WithClearedBrush(Action render)
        {
            if(_mask.Count==0){render();return;}
            if(_known==null || _propsOnMap==null)FindProps();
            var oldKnown=_known;var oldProps=_propsOnMap;
            var original=_w.Painted;var top=_w.UpperOf(_w.OpenKey);
            var protectedCells=ActorCells();
            ReserveCrossings(protectedCells);
            foreach(var (p,m) in oldKnown)
                if(m.Design!=null||m.Crossing!=null||m.Cascade!=null||m.Piece!=null)protectedCells.Add(p);
            _clearingBlocked.UnionWith(protectedCells);
            var groups=SiteObjects(top);
            var work=new SiteWork();
            foreach(var p in _mask.Where(InBrushMap))
            {
                if(protectedCells.Contains(p))continue;
                var part=new SiteWork();
                // A failed whole-object clearance must never leave half a crown
                // behind, or modify an adjacent entrance, resident or start.
                if(!PrepareSite(p,part,groups,top,protectedCells,KeepGround.IsChecked==true,replaceBrush:true))
                {
                    _clearingBlocked.Add(p);
                    if(groups.TryGetValue((p,false),out var low))_clearingBlocked.UnionWith(low);
                    if(groups.TryGetValue((p,true),out var high))_clearingBlocked.UnionWith(high);
                    continue;
                }
                MergeSite(work,part);
            }
            // Groups on the two layers can overlap. Propagate a failed lift to each
            // linked group before committing any member of either group.
            var pending=new Queue<PixelPoint>(_clearingBlocked);
            while(pending.TryDequeue(out var blocked))
                foreach(var layer in new[]{false,true})
                    if(groups.TryGetValue((blocked,layer),out var linked))
                        foreach(var p in linked)if(_clearingBlocked.Add(p))pending.Enqueue(p);
            foreach(var p in _clearingBlocked){work.Floors.Remove(p);work.Tops.Remove(p);}
            ClearToPlainGround(work);
            if(work.Floors.Count==0&&work.Tops.Count==0)
            {
                render();
                foreach(var p in _clearingBlocked){Output.Remove(p);Canopy.Remove(p);}
                BlockedCells.UnionWith(_mask.Where(_clearingBlocked.Contains));
                return;
            }
            _workingGround=(int[,])original.Clone();_workingTop=(int[,])top.Clone();
            _workingMarks=new(_w._decor.Depth.GetValueOrDefault(_w.DepthKey)??new());
            _known=new(oldKnown);
            try
            {
                foreach(var (p,m) in work.Floors){_workingGround[p.Y,p.X]=m.Tile;_known[p]=m;_workingMarks[p.Y<<16|p.X]=m;}
                foreach(var (p,id) in work.Tops)_workingTop[p.Y,p.X]=id;
                _propsOnMap=oldProps.Where(o=>!o.Cells.Any(work.Floors.ContainsKey)).ToList();
                render();
                foreach(var p in _clearingBlocked){Output.Remove(p);Canopy.Remove(p);}
                BlockedCells.UnionWith(_mask.Where(_clearingBlocked.Contains));
                // Do not clear scenery if a new stamp could not be placed. The
                // original map remains intact until a real preview is applied.
                if(Output.Count==0 && Canopy.Count==0)return;
                foreach(var (p,m) in work.Floors)if(!Output.ContainsKey(p))Output[p]=m;
                foreach(var (p,id) in work.Tops)
                {
                    if(!Canopy.ContainsKey(p)&&id!=top[p.Y,p.X])Canopy[p]=id;
                    // Blit the unchanged lower layer so removing upper art has a
                    // faithful preview, even if the floor itself was untouched.
                    if(!Output.ContainsKey(p)&&id!=top[p.Y,p.X])
                        Output[p]=work.Floors.GetValueOrDefault(p)??oldKnown.GetValueOrDefault(p)??new DecorBook.Mark(original[p.Y,p.X],0);
                }
                ClearedBrushCells=work.Floors.Keys.Concat(work.Tops.Where(k=>k.Value!=top[k.Key.Y,k.Key.X]).Select(k=>k.Key)).Distinct().Count();
            }
            finally
            {
                _workingGround=_workingTop=null;_workingMarks=null;_known=oldKnown;_propsOnMap=oldProps;
            }
        }
    }
}
