using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private bool AutoTerrain => !_room && !_w.UpperPainting && Style is "Lake" or "Cliff" or "Dirt path";
        private string TerrainTag => Style switch { "Dirt path"=>"auto:path", "Lake" or "Wilderness" or "Biome brush"=>"auto:lake", _=>"auto:cliff" };
        private bool Matches(string tag) => Polishing ? tag is "auto:lake" or "auto:cliff" or "auto:path" : tag==TerrainTag || (Style=="Dirt path" && tag=="158,159,380,169,198,377,173,165,172");
        private (byte[][] Squares, uint[][] Colors) _atlas;
        internal readonly List<ushort[]> NewTiles = new();
        internal readonly Dictionary<int,uint[]> TerrainPictures = new();

        // Plan against a private table. Previewing, shuffling and cancelling must never
        // consume any of the project's limited map16 slots.
        private void PlanTerrain(bool erasing=false,string nativeTag=null,HashSet<PixelPoint> nativeMask=null)
        {
            string terrainTag=nativeTag??TerrainTag;
            var model = _w._tiles;
            var ids = TilesByWords();
            int Tile(ushort[] words)
            {
                int tile;
                var key = (words[0],words[1],words[2],words[3]);
                if(_w.VanillaOnly&&!_w.NativeComposite)
                {
                    tile=NativeCorner(words,terrainTag);
                    // Draw the actual native tile chosen, not the requested synthetic corner.
                    words=Enumerable.Range(0,4).Select(q=>model.Square(tile,q)).ToArray();
                }
                else if (!ids.TryGetValue(key,out tile))
                {
                    tile = model.Count+NewTiles.Count;
                                        if (tile>=OverworldTiles.MaxTiles)
                    {
                        if(!_w.NativeComposite)throw new InvalidOperationException("No room for more edge tiles. Simplify this outline or reuse existing edges.");
                        tile=NativeCorner(words,terrainTag);
                        words=Enumerable.Range(0,4).Select(q=>model.Square(tile,q)).ToArray();
                        _nativeApproxUsed=true;
                    }
                    else {NewTiles.Add(words);ids.Add(key,tile);}
                }
                if (!Has(tile) && !TerrainPictures.ContainsKey(tile)) TerrainPictures.Add(tile,PixelsOf(words));
                return tile;
            }

            ReadPlainTerrain();
            var t = _plainMap;
            var events = ActorCells();
            if(!erasing && terrainTag!="auto:path" && nativeMask==null && !Refining && (nativeMask??_mask).Any(events.Contains))
            {
                BlockedCells.UnionWith(_mask.Where(events.Contains));
                _actorInWay=true;
                PlacementReason="Water or cliffs would cover an event or player start. Move the highlighted event or draw around it.";
                return;
            }
            var reserved=new HashSet<PixelPoint>();
            var hillPaths=new HashSet<PixelPoint>();
            var surfaces=new Dictionary<string,HashSet<PixelPoint>>
            {
                ["auto:path"]=new(),["auto:lake"]=new(),["auto:cliff"]=new()
            };
            var besides=surfaces.Keys.ToDictionary(k=>k,_=>new HashSet<PixelPoint>());
            var old=_plainMarks;
            foreach(var (key,m) in old)
            {
                var p=new PixelPoint(key&65535,key>>16);
                if((uint)p.X>=_width || (uint)p.Y>=_height || t[p.Y,p.X]!=m.Tile) continue;
                string kind=m.Terrain=="158,159,380,169,198,377,173,165,172"?"auto:path":m.Terrain;
                if(kind!=null && (!_w.VanillaOnly || _w.NativeAuthoringTile(m.Tile)) && surfaces.TryGetValue(kind,out var mask))
                    (FitsBanks && m.Bank==BesideBank?besides[kind]:mask).Add(p);
                if(m.Rise>0 && m.Ramp)hillPaths.Add(p);
                reserved.Add(p);
            }
            var current=surfaces[terrainTag];
            bool protect=_protect.IsChecked==true;
            bool NativeSafe(PixelPoint p)=>!_w.VanillaOnly || (_w.NativeAuthoringTile(t[p.Y,p.X]) && SourceTop[p.Y,p.X]<0);
            bool Paintable(PixelPoint p)=>(uint)p.X<_width&&(uint)p.Y<_height&&!_clearingBlocked.Contains(p)&&(terrainTag=="auto:path" || !events.Contains(p))&&NativeSafe(p)&&
                (nativeMask==null || Output.GetValueOrDefault(p)?.Terrain is null) &&
                (!protect || current.Contains(p) || (!reserved.Contains(p) && _ground.Contains(t[p.Y,p.X])));
            var paint=erasing ? Output.Keys.Where(NativeSafe).ToHashSet() : (nativeMask??_mask).Where(Paintable).ToHashSet();
            if(FitsPaths && !erasing && terrainTag=="auto:path")
            {
                // A diagonal mouse stroke otherwise creates isolated corner-touching
                // dirt tiles. Add one safe cardinal connector where possible.
                var route=current.Concat(paint).ToHashSet();
                foreach(var p in paint.ToArray())
                    foreach(int dx in new[]{-1,1})
                        foreach(int dy in new[]{-1,1})
                        {
                            var diagonal=new PixelPoint(p.X+dx,p.Y+dy);
                            var a=new PixelPoint(p.X+dx,p.Y);var b=new PixelPoint(p.X,p.Y+dy);
                            if(!route.Contains(diagonal)||route.Contains(a)||route.Contains(b))continue;
                            if(Paintable(a)){paint.Add(a);route.Add(a);}
                            else if(Paintable(b)){paint.Add(b);route.Add(b);}
                        }
                FitNativePath(route,paint,Paintable);
            }
            if(FitsBanks && !erasing && terrainTag!="auto:path")
                Widen(current.Concat(paint).ToHashSet(),paint,Paintable,LeastBank(terrainTag=="auto:lake"));
            if(!erasing && Style=="Dirt path" && CustomField)
            {
                foreach(var p in paint.ToArray())
                {
                    var m=old.GetValueOrDefault((p.Y<<16)|p.X);
                    if(!OnHill(m) || m.Tile!=t[p.Y,p.X])continue;
                    paint.Remove(p);
                    if(m.Terrain is "wild:tree" or "wild:plant" && m.Tile!=m.Under)continue;
                    _trail[p]=Elevation(m) with {Ramp=true,Trail=true};
                    hillPaths.Add(p);
                }
            }
            if(!erasing) current.UnionWith(paint);
            // (what was cut gives its ground back first: the new bank may need it)
            foreach(var (tag,occupied) in surfaces.OrderBy(s=>FitsBanks && !erasing && s.Key==terrainTag?1:0))
            {
                bool selected=!erasing && tag==terrainTag;
                var removed=selected?paint:occupied.Intersect(paint).ToHashSet();
                var beside=besides[tag];
                var cut=beside.Intersect(paint).ToHashSet();
                if(!selected && removed.Count+cut.Count==0)continue;
                if(!selected)occupied.ExceptWith(removed);
                bool path=tag=="auto:path", lake=tag=="auto:lake";
                if(FitsBanks && !path)
                {
                    if(!selected && !erasing && terrainTag!="auto:path")LeaveRoom(occupied,beside,removed,cut,paint,lake);
                    if(!selected)DropThinBank(occupied,beside,removed,lake);
                    var changed=selected && Refining?occupied.Concat(beside).ToHashSet():removed.Concat(cut).ToHashSet();
                    if(PlanNativeBank(tag,occupied,beside,changed,paint,selected,
                        p=>!reserved.Contains(p) && _ground.Contains(t[p.Y,p.X]),NativeSafe))continue;
                }
                var route=path && hillPaths.Count>0?occupied.Concat(hillPaths).ToHashSet():occupied;
                var road=path?new Contour((x,y)=>route.Contains(new(x,y)),true):null;
                var dirty=selected && Refining ? new HashSet<PixelPoint>(occupied) : new();
                foreach(var p in path && selected?removed.Concat(_trail.Keys):removed)
                    for(int y=p.Y-2;y<=p.Y+2;y++) for(int x=p.X-2;x<=p.X+2;x++)
                    {
                        var n=new PixelPoint(x,y);
                        if(occupied.Contains(n)) dirty.Add(n);
                    }
                if(tag!="auto:path")dirty.ExceptWith(events);
                if(_w.VanillaOnly)dirty.RemoveWhere(p=>!NativeSafe(p));
                // A solitary remnant left by cutting through an existing
                // plateau has no surviving face. Restore its previous floor.
                if(!selected && tag=="auto:cliff")
                {
                    foreach(var p in dirty.ToArray())
                    {
                        if(occupied.Contains(new(p.X+1,p.Y)) || occupied.Contains(new(p.X-1,p.Y)) ||
                           occupied.Contains(new(p.X,p.Y+1)) || occupied.Contains(new(p.X,p.Y-1)))continue;
                        if(!removed.Contains(new(p.X+1,p.Y)) && !removed.Contains(new(p.X-1,p.Y)) &&
                           !removed.Contains(new(p.X,p.Y+1)) && !removed.Contains(new(p.X,p.Y-1)))continue;
                        int ground=old[(p.Y<<16)|p.X].Under;
                        Output[p]=new(ground>=0 && Has(ground)?ground:Fallback,0);
                        dirty.Remove(p);occupied.Remove(p);
                    }
                }
                var nativeBank=_w.VanillaOnly&&!_w.NativeComposite&&!path;
                var composite=_w.NativeComposite?CompleteNativeContour(dirty,route,tag):null;
                var nativePlan=new Dictionary<PixelPoint,DecorBook.Mark>();
                var nativeChoices=new Dictionary<PixelPoint,NativeChoice[]>();
                foreach(var p in dirty.OrderBy(p=>p.Y).ThenBy(p=>p.X))
                {
                var mark=old.GetValueOrDefault((p.Y<<16)|p.X);
                if(mark?.Tile!=t[p.Y,p.X])mark=null;
                int under=mark?.Terrain=="wild:soil"?mark.Tile:mark?.Under??-1;
                if(under<0 && mark==null && (_ground.Contains(t[p.Y,p.X]) || t[p.Y,p.X]>=OverworldTiles.OwnTileBase))
                    under=t[p.Y,p.X];
                var words = new ushort[4];
                if(composite!=null)words=composite[p];
                else for(int q=0;q<4;q++) words[q]=Edge(p,q,route,path,lake);
                int id;
                if(path && _w.VanillaOnly && !_w.NativeComposite && NativePathTile(p,route) is >=0 and var nativePath)
                    id=nativePath;
                else if (lake && words.All(w=>w==0x1dfe))
                {
                    int n=Noise(p.X,p.Y);
                    id=n<_density.Value*4 && Has(726)?726:n<_density.Value*15 && Has(740)?740:717;
                    if(!paint.Contains(p) && t[p.Y,p.X] is 717 or 740 or 726) id=t[p.Y,p.X];
                }
                else if(path && words.All(w=>w==0x08ba))
                {
                    id=Has(171) && Noise(p.X,p.Y)<_density.Value*14 ? 171 : 198;
                    if(!paint.Contains(p) && t[p.Y,p.X] is 171 or 198) id=t[p.Y,p.X];
                }
                else if(path && !_w.VanillaOnly && CustomField && Blends.IsChecked==true && (selected || t[p.Y,p.X]>=OverworldTiles.OwnTileBase))
                    id=PathBlend(p,route,under,road);
                else if(nativeBank)
                {
                    var list=NativeShapeChoices(words,tag,p,route);
                    id=list[0].Tile;
                    _nativeApproxUsed|=list[0].Approximate;
                    // Full grass at the top of a cliff is never turned into a
                    // wall to satisfy a neighboring seam.
                    // Even a whole exact piece can need a different native corner next to a diagonal step.
                    if(list.Length>1&&!words.All(w=>w==0x08aa))nativeChoices[p]=list;
                }
                else id=Tile(words);
                // Some looks share the graphics but have no example of the
                // completed tile on the original map. Preview those too.
                if (!Has(id) && id<model.Count && !TerrainPictures.ContainsKey(id))
                    id=Tile(new[]{model.Square(id,0),model.Square(id,1),model.Square(id,2),model.Square(id,3)});
                int bank=!path && selected && (paint.Contains(p) || Refining) ?
                    (Blends.IsChecked==true?(lake?BankStyle.SelectedIndex:0):-1) : mark?.Bank??0;
                var result=new DecorBook.Mark(id,-1,tag,mark?.Crown>=0?mark.Stamp:null,under,mark?.Crown??-1,Bank:bank,
                        Biome:mark?.Biome??0,GroundSource:mark?.GroundSource??0);
                if(nativeBank)nativePlan[p]=result;
                else if (paint.Contains(p) || id!=t[p.Y,p.X] || bank!=(mark?.Bank??0))Output[p]=result;
                }
                if(nativeBank)
                {
                    FitNativeSeams(nativePlan,nativeChoices,route);
                    foreach(var (p,m) in nativePlan)
                        if(paint.Contains(p)||m.Tile!=t[p.Y,p.X]||m.Bank!=(old.GetValueOrDefault((p.Y<<16)|p.X)?.Bank??0))Output[p]=m;
                }
            }
        }

        // Two neighboring slopes share the same diagonal band. Moving one
        // 8px square right or down advances one band, including at tile seams.
        private static ushort Diagonal(bool lake,int sx,int sy,int band,int u,int v)
        {
            int mirror=sx>0?0x4000:0;
            if(lake)
            {
                int word=band switch { 0=>0x08aa, 1=>0xc8a0, 2=>0x1dc2, 3=>0x1dd2, 4=>0x1dd3, _=>0x1dfe };
                return (ushort)(word^mirror^(sy>0?0x8000:0));
            }
            if(sy<0) return (ushort)(mirror^(band switch {
                0=>0x48af,1=>v==0?0x4846:0x4856,2=>0x4844,3=>0x484d,4=>0x086c,5=>0x087c,_=>0x08aa }));
            return (ushort)(mirror^(band switch {
                0=>0x08aa,1=>v==0?0x48a1:0x48a0,2=>0x4862,3=>v==0?0x4853:0x4852,
                4=>0x4843,5=>0x485d,6=>0x087b,_=>0x08aa }));
        }

        private static ushort Road(int u,int v,bool left,bool right,bool up,bool down,
            bool tl,bool tr,bool bl,bool br)
        {
            bool x=u==0?left:right, y=v==0?up:down;
            bool diagonal=v==0?(u==0?tl:tr):(u==0?bl:br);
            int flip=(u<<14)|(v<<15);
            // Two exposed sides meet on a continuous 45-degree line. The
            // same two pieces span the next tile on the inside of the bend.
            if(left!=right && up!=down)
            {
                bool across=up?(left?tl:tr):(left?bl:br);
                bool horizontal=up?(left?bl:br):(left?tl:tr);
                bool vertical=up?(left?tr:tl):(left?br:bl);
                if(across || horizontal || vertical)
                {
                    int turn=(left?0x4000:0)|(up?0x8000:0);
                    if(x && y) return 0x08ba;
                    // Ease the end of a slope into a horizontal or vertical
                    // border instead of ending with a square tab of dirt.
                    if(!x && !y) return (ushort)(0x088c^turn);
                    int word=!across ? 0x089c : x ? (horizontal?0x089c:0x089e) : (vertical?0x089c:0x088d);
                    return (ushort)(word^turn);
                }
            }
            // Even a one-cell stroke painted on the diagonal stays joined.
            if(!x && !y)
            {
                if(diagonal) return 0x08ba;
                bool thin=!left && !right && !up && !down && (tl || tr || bl || br);
                return (ushort)((thin?0x089c:0x088c)^flip);
            }
            if(x && y)
            {
                if(diagonal) return 0x08ba;
                // Opposite gaps are the center of a diagonal strip. Painting
                // two inside elbows here pinches a two-tile path in half.
                if(left && right && up && down && ((!tl && !br) || (!tr && !bl))) return 0x08ba;
                bool elbow=left && right && up && down && (tl?1:0)+(tr?1:0)+(bl?1:0)+(br?1:0)==3;
                return (ushort)((elbow?0x088c:0x089c)^flip);
            }
            return (ushort)(x ? 0x088f^(v<<15) : 0x088e^(u<<14));
        }

        // Sample the distance and direction to the nearest outside square at
        // 8-pixel resolution. Tied axes are convex corners. A diagonal gap
        // without an exposed side produces the inside corner at a bend.
        private static ushort Edge(PixelPoint p,int q,HashSet<PixelPoint> shape,bool path,bool lake)
        {
            int u=q%2,v=q/2;
            bool HasAt(int x,int y)=>shape.Contains(new(p.X+x,p.Y+y));
            bool left=HasAt(-1,0),right=HasAt(1,0),up=HasAt(0,-1),down=HasAt(0,1);
            if(path)
            {
                return Road(u,v,left,right,up,down,HasAt(-1,-1),HasAt(1,-1),HasAt(-1,1),HasAt(1,1));
            }
            // Round a single projecting tip without chopping a narrow channel.
            if(lake && (left?1:0)+(right?1:0)+(up?1:0)+(down?1:0)==1)
            {
                bool end=left && u==1 || right && u==0 || up && v==1 || down && v==0;
                int flipTip=(u<<14)|(v<<15);
                if(end) return (ushort)(0x48af^flipTip);
                return (ushort)(0x1dc2^flipTip^((left||right)?0x4000:0x8000));
            }
            if(left!=right && up!=down && HasAt(left?-1:1,up?-1:1))
            {
                int band=(left?1-u:u)+(up?1-v:v);
                int sx=left?1:-1,sy=up?1:-1;
                if(band==1)
                {
                    // The end of a run meets a straight bank. Keep the grass
                    // lip continuous instead of ending in an exposed rock.
                    bool alongX=(u==0)==left;
                    if(!HasAt(alongX?-sx:sx,alongX?sy:-sy))
                    {
                        int mirrorX=left?0x4000:0;
                        if(lake) return (ushort)(0x48af^mirrorX^(up?0x8000:0));
                        if(!up) return (ushort)(mirrorX^(alongX?0x48be:0x4856));
                    }
                }
                return Diagonal(lake,sx,sy,band,u,v);
            }
            int dx=0,dy=0,best=17;
            const int reach=2;
            for(int j=-reach;j<=reach;j++) for(int i=-reach;i<=reach;i++)
            {
                if ((i==0 && j==0) || shape.Contains(new(p.X+i,p.Y+j))) continue;
                int x=i*2+(i<0?1:0)-(i==0?0:u);
                int y=j*2+(j<0?1:0)-(j==0?0:v);
                int d=x*x+y*y;
                if (d<best) { best=d; dx=x; dy=y; }
                else if(d==best) { if(dx==0)dx=x; if(dy==0)dy=y; }
            }
            int flip=(dx>0?0x4000:0)|(dy>0?0x8000:0);
            bool corner=dx!=0 && dy!=0;
            int r=Math.Max(Math.Abs(dx),Math.Abs(dy));
            if(corner && best<=16 && best==dx*dx+dy*dy)
                return Diagonal(lake,Math.Sign(dx),Math.Sign(dy),Math.Abs(dx)+Math.Abs(dy),u,v);
            if (best>16 || r==0) return (ushort)(lake?0x1dfe:0x08aa);
            if (lake)
            {
                if (r==1 && ((!left && !right) || (!up && !down))) r=2;
                if (r==1 && corner && best==1) return (ushort)(0x08af^(flip^0x4000));
                if(r==1) return (ushort)(corner ? 0x1dc2^flip :
                    dx!=0 ? (v==0?0x08a4:0x08b4)^(flip&0x4000) : dy<0?0x086d:0x087d);
                if(r>3) return 0x1dfe;
                if (corner && best>=10) return (ushort)(0x1dd3^flip);
                int graphic=(r==2?0x1dc0:0x1dd0)+(corner?2:dx==0?0:1);
                return (ushort)(graphic^(corner?flip:dx==0?(flip&0x8000)|(u<<14):(flip&0x4000)|((1-v)<<15)));
            }
            int mirror=flip&0x4000;
            if(corner) return (ushort)(mirror^(dy<0 ? r switch { 1=>0x48af,2=>0x4854,3=>0x484d,_=>0x08aa } :
                r switch { 1=>0x48a0,2=>0x4862,3=>0x485b,_=>0x08aa }));
            if(dx!=0) return (ushort)(mirror^(r switch
            {
                1=>v==0?0x4866:0x4876, 2=>v==0?0x4864:0x4874,
                3=>v==0?0x884e:0x084e, _=>0x086a
            }));
            if(dy<0) return (ushort)((u<<14)^(r switch {1=>0x08be,2=>0x0880,3=>0x084c,_=>0x087d}));
            return (ushort)(r switch {1=>0x08b0+u,2=>0x0860+u,3=>0x085c^(u<<14),_=>0x086d});
        }
    }
}
