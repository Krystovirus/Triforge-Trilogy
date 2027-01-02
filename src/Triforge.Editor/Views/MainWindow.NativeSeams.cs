using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private readonly Dictionary<(int Tile,int Dir),ulong> _nativeEdges=new();
        private readonly HashSet<(int A,int B,int Dir)> _nativePairs=new();
        private readonly HashSet<(ulong A,ulong B,int Dir)> _nativeEdgePairs=new();
        private readonly Dictionary<(int A,int B,int Dir),int> _nativeSeamCost=new();
        private readonly Dictionary<(int A,int B,int Dir),int> _nativeGroundCost=new();
        private bool _nativePairsReady;
        private readonly HashSet<int> _nativeLakeTiles=new(),_nativeDryTiles=new();
        internal int NativeSeamsBefore,NativeSeamsAfter;
        internal long NativeVisualBefore,NativeVisualAfter;
        internal void TestTerrainMask(IEnumerable<PixelPoint> cells){_mask=cells.ToHashSet();Refresh();}
        // +X (right) and +Y (down). Same-look original sources teach us which
        // boundary pixels actually join, including authored diagonal and inward corners.
        private ulong NativeEdge(int tile,int dir)
        {
            if(_nativeEdges.TryGetValue((tile,dir),out var edge))return edge;
            if(!_w._openPicture.TilePictures.TryGetValue(tile,out var px))return 0;
            ulong hash=14695981039346656037UL;
            for(int k=0;k<16;k++)
            {
                int i=dir switch{0=>k*16+15,1=>240+k,2=>k*16,_=>k};
                hash=unchecked((hash^px[i])*1099511628211UL);
            }
            return _nativeEdges[(tile,dir)]=hash;
        }

        private void NativeReferencePairs()
        {
            if(_nativePairsReady)return;
            _nativePairsReady=true;
            var look=_w._openPicture.Look;
            var model=_w._tiles;
            // Learn complete native shoreline families from real areas in this graphics
            // bank. A blue wave uses the water palette and water collision; a similarly
            // numbered character in a grass or object palette is not lake evidence.
            var wet=new HashSet<int>();var naturalRock=new HashSet<int>();
            foreach(int id in _w._openPicture.PaletteIds.Where(t=>t>=0&&t<model.GameCount&&Has(t)))
            {
                var squares=Enumerable.Range(0,4).Select(q=>model.Square(id,q)).ToArray();
                bool water=squares.Any(w=>NativeWetGraphic(w&511)&&((w>>10)&7)==7&&NativeCollisionClass(model.TypeOf(w))==1);
                bool clean=squares.All(w=>NativeTerrainGraphics.Contains(w&511));
                bool rock=squares.Any(w=>(w&511) is >=0x40 and <=0x87 or 0xa0 or 0xa1 or 0xa2 or 0xa4 or 0xaf or 0xb0 or 0xb1 or 0xb2 or 0xb4 or 0xbe or 0x94 or 0x96 or 0x97 or 0xa7 or 0xa8 or 0xb7 or 0xb8 or 0x1f0 or 0x1f2);
                if(water&&clean)wet.Add(id);
                else if(rock&&clean)naturalRock.Add(id);
            }
            void LearnBanks(int[,] map)
            {
                var h=map.GetLength(0);var width=map.GetLength(1);
                var bank=new HashSet<PixelPoint>();var queue=new Queue<(PixelPoint Cell,int Depth)>();
                for(int y=0;y<h;y++)for(int x=0;x<width;x++)
                    if(wet.Contains(map[y,x])){var p=new PixelPoint(x,y);bank.Add(p);queue.Enqueue((p,0));_nativeLakeTiles.Add(map[y,x]);}
                while(queue.TryDequeue(out var item))
                {
                    if(item.Depth>=4)continue;
                    var p=item.Cell;
                    foreach(var n in new[]{new PixelPoint(p.X-1,p.Y),new(p.X+1,p.Y),new(p.X,p.Y-1),new(p.X,p.Y+1)})
                    {
                        if((uint)n.X>=width||(uint)n.Y>=h||!naturalRock.Contains(map[n.Y,n.X])||!bank.Add(n))continue;
                        _nativeLakeTiles.Add(map[n.Y,n.X]);queue.Enqueue((n,item.Depth+1));
                    }
                }
                for(int y=0;y<h;y++)for(int x=0;x<width;x++)
                    if(naturalRock.Contains(map[y,x])&&!bank.Contains(new(x,y)))_nativeDryTiles.Add(map[y,x]);
            }
            void Learn(int a,int b,int dir)
            {
                if(a<0||b<0||a>=_w._tiles.GameCount||b>=_w._tiles.GameCount||
                    !Has(a)||!Has(b))return;
                _nativePairs.Add((a,b,dir));
                _nativeEdgePairs.Add((NativeEdge(a,dir),NativeEdge(b,dir+2),dir));
            }
            // Use only the same graphics bank. The map data is already loaded
            // in the editor, so no ROM assets or learned tile tables are shipped.
            for(int screen=0;screen<128;screen++)
            {
                if(_w._areaLooks==null||_w._areaLooks[screen]!=look)continue;
                var map=_w._maps.Tiles(screen,false);LearnBanks(map);
                for(int y=0;y<map.GetLength(0);y++)for(int x=0;x<map.GetLength(1);x++)
                {
                    if(x+1<map.GetLength(1))Learn(map[y,x],map[y,x+1],0);
                    if(y+1<map.GetLength(0))Learn(map[y,x],map[y+1,x],1);
                }
            }
        }

        private bool NativeObserved(int a,int b,int dir)
        {
            if(a<0||b<0||!Has(a)||!Has(b))return true;
            return NativeEdge(a,dir)==NativeEdge(b,dir+2)||_nativePairs.Contains((a,b,dir))||
                _nativeEdgePairs.Contains((NativeEdge(a,dir),NativeEdge(b,dir+2),dir));
        }

        private int NativeSeam(int a,int b,int dir)
        {
            if(a<0||b<0||!Has(a)||!Has(b))return 0;
            var key=(a,b,dir);
            if(_nativeSeamCost.TryGetValue(key,out var known))return known;
            // Actual authored edge pairs are the strongest evidence: a valid
            // cliff face can change shade across its boundary, so a naive RGB
            // seam metric by itself would flatten or rotate legitimate detail.
            if(NativeEdge(a,dir)==NativeEdge(b,dir+2))return _nativeSeamCost[key]=0;
            bool authored=NativeObserved(a,b,dir);
            var p=_w._openPicture.TilePictures[a];var q=_w._openPicture.TilePictures[b];
            int mismatch=0, distance=0;
            for(int i=0;i<16;i++)
            {
                uint u=p[dir==0?i*16+15:240+i],v=q[dir==0?i*16:i];
                if(u!=v)
                {
                    mismatch++;
                    // Large colour jumps are more objectionable than adjacent
                    // shades of the same rock. Compare actual rendered edges.
                    distance+=Math.Abs((int)(u&255)-(int)(v&255))+
                        Math.Abs((int)((u>>8)&255)-(int)((v>>8)&255))+
                        Math.Abs((int)((u>>16)&255)-(int)((v>>16)&255));
                }
            }
            // Authored pairs can legitimately change shade across an edge, but are not all visually interchangeable.
            return _nativeSeamCost[key]=authored?mismatch*8+distance/8:1100+mismatch*130+distance*5;
        }

        // At an exterior ground edge, the authored adjacency discount is not enough:
        // a straight bank end may legally touch grass somewhere in the original map,
        // yet is a visibly broken corner on this particular outline. Compare the
        // actual perimeter pixels against the adjoining native ground.
        private int NativeGroundSeam(int a,int b,int dir)
        {
            if(a<0||b<0||!Has(a)||!Has(b))return 0;
            var key=(a,b,dir);if(_nativeGroundCost.TryGetValue(key,out var known))return known;
            var p=_w._openPicture.TilePictures[a];var q=_w._openPicture.TilePictures[b];
            int distance=0;
            for(int i=0;i<16;i++)
            {
                uint u=p[dir==0?i*16+15:240+i],v=q[dir==0?i*16:i];
                distance+=Math.Abs((int)(u&255)-(int)(v&255))+
                    Math.Abs((int)((u>>8)&255)-(int)((v>>8)&255))+
                    Math.Abs((int)((u>>16)&255)-(int)((v>>16)&255));
            }
            return _nativeGroundCost[key]=distance;
        }
        // A convex corner exposes two perpendicular sides. An original straight
        // bank can score well against the requested composite squares, but it
        // leaves a horizontal ledge hanging over the side. Require the actual
        // native artwork to turn into ground on both exposed sides when this
        // graphics bank provides such a corner. Compare chromaticity so that
        // darker legitimate grass shadows count as ground as well.
        private NativeChoice[] NativeShapeChoices(ushort[] words,string tag,PixelPoint p,HashSet<PixelPoint> shape)
        {
            var list=NativeChoices(words,tag);
            var adjacent=new[]{new PixelPoint(p.X+1,p.Y),new PixelPoint(p.X,p.Y+1),new PixelPoint(p.X-1,p.Y),new PixelPoint(p.X,p.Y-1)};
            var exposed=Enumerable.Range(0,4).Where(dir=>!shape.Contains(adjacent[dir])).ToArray();
                        if(exposed.Length==0)
            {
                // A missing diagonal surrounded by four occupied cardinal cells
                // needs a genuine inward corner, not an uninterrupted water tile
                // (which leaves a cliff/shore abruptly ending at the bend).
                var diagonal=new[]{new PixelPoint(p.X-1,p.Y-1),new(p.X+1,p.Y-1),new(p.X-1,p.Y+1),new(p.X+1,p.Y+1)};
                var missing=Enumerable.Range(0,4).Where(q=>!shape.Contains(diagonal[q])).ToArray();
                if(missing.Length!=1)return list;
                int corner=missing[0],opposite=3-corner;
                int reference=tag=="auto:lake"?717:_base;
                if(!Has(reference)||tag!="auto:lake"&&words[opposite]!=0x08aa)return list;
                uint sample=_w._openPicture.TilePictures[reference][17];
                bool Like(uint u,uint v)
                {
                    int ur=(int)(u&255),ug=(int)((u>>8)&255),ub=(int)((u>>16)&255),vr=(int)(v&255),vg=(int)((v>>8)&255),vb=(int)((v>>16)&255);
                    int us=ur+ug+ub,vs=vr+vg+vb;if(us==0||vs==0)return u==v;
                    int diff=Math.Abs(ur*vs-vr*us)+Math.Abs(ug*vs-vg*us)+Math.Abs(ub*vs-vb*us);
                    return diff*100<=26*us*vs;
                }
                int InteriorCoverage(int t,int q)
                {
                    var pixels=_w._openPicture.TilePictures[t];int n=0;
                    for(int y=(q/2)*8;y<(q/2+1)*8;y++)for(int x=(q%2)*8;x<(q%2+1)*8;x++)if(Like(pixels[y*16+x],sample))n++;
                    return n;
                }
                var inside=list.Where(c=>InteriorCoverage(c.Tile,corner)<=32&&InteriorCoverage(c.Tile,opposite)>=48).ToArray();
                return inside.Length>0?inside:list;
            }
            if(exposed.Length!=2||Math.Abs(exposed[0]-exposed[1])==2)return list;
            var ground=new int[2];
            for(int i=0;i<2;i++)
            {
                var n=adjacent[exposed[i]];
                if((uint)n.X>=_width||(uint)n.Y>=_height)return list;
                ground[i]=Output.TryGetValue(n,out var m)?m.Tile:SourceMap[n.Y,n.X];
                if(!_ground.Contains(ground[i])||!Has(ground[i]))return list;
            }
            int Coverage(int t,int dir,int neighbor)
            {
                var a=_w._openPicture.TilePictures[t];var b=_w._openPicture.TilePictures[neighbor];
                int n=0;
                for(int k=0;k<16;k++)
                {
                    uint u=a[dir switch{0=>16*k+15,1=>240+k,2=>16*k,_=>k}];
                    uint v=b[dir switch{0=>16*k,1=>k,2=>16*k+15,_=>240+k}];
                    int ur=(int)(u&255),ug=(int)((u>>8)&255),ub=(int)((u>>16)&255);
                    int vr=(int)(v&255),vg=(int)((v>>8)&255),vb=(int)((v>>16)&255);
                    int us=ur+ug+ub,vs=vr+vg+vb;
                    if(us==0||vs==0){if(u==v)n++;continue;}
                    int diff=Math.Abs(ur*vs-vr*us)+Math.Abs(ug*vs-vg*us)+Math.Abs(ub*vs-vb*us);
                    if(diff*100<=26*us*vs)n++;
                }
                return n;
            }
            var supported=list.Where(c=>Coverage(c.Tile,exposed[0],ground[0])>=10&&Coverage(c.Tile,exposed[1],ground[1])>=10).ToArray();
            return supported.Length>0?supported:list;
        }
        private void FitNativeSeams(Dictionary<PixelPoint,DecorBook.Mark> planned,
            Dictionary<PixelPoint,NativeChoice[]> choices,HashSet<PixelPoint> shape)
        {
            if(planned.Count==0)return;
            NativeReferencePairs();
            var values=planned.ToDictionary(k=>k.Key,k=>k.Value.Tile);
            bool Convex(PixelPoint p)
            {
                bool l=shape.Contains(new(p.X-1,p.Y)),r=shape.Contains(new(p.X+1,p.Y)),u=shape.Contains(new(p.X,p.Y-1)),d=shape.Contains(new(p.X,p.Y+1));
                return l!=r&&u!=d;
            }
            var corners=shape.Where(Convex).ToHashSet();
            int Join(PixelPoint p,int a,PixelPoint n,int b,int dir)
            {
                int cost=NativeSeam(a,b,dir);
                if(a>=0&&b>=0&&Has(a)&&Has(b)&&shape.Contains(p)&&shape.Contains(n)&&
                    (corners.Contains(p)||corners.Contains(n))&&
                    !_nativePairs.Contains((a,b,dir))&&NativeEdge(a,dir)!=NativeEdge(b,dir+2))cost+=2600;
                return cost;
            }
            int Neighbor(PixelPoint p)
            {
                if(values.TryGetValue(p,out int t))return t;
                if((uint)p.X>=_width||(uint)p.Y>=_height)return -1;
                // Preserve older strokes and existing protected artwork.
                if(Output.TryGetValue(p,out var m))return m.Tile;
                return SourceMap[p.Y,p.X];
            }
            int Cost(PixelPoint p,int t)
            {
                int cost=0;
                for(int dir=0;dir<4;dir++)
                {
                    var n=dir switch{0=>new PixelPoint(p.X+1,p.Y),1=>new PixelPoint(p.X,p.Y+1),
                        2=>new PixelPoint(p.X-1,p.Y),_=>new PixelPoint(p.X,p.Y-1)};
                    int tile=Neighbor(n);
                    // A hand-placed sprite or other terrain at the edge does
                    // not determine which natural cliff recipe we select.
                    if(!shape.Contains(n)&&!_ground.Contains(tile))continue;
                                        cost+=dir<2?Join(p,t,n,tile,dir):Join(n,tile,p,t,dir-2);
                    if(!shape.Contains(n)&&_ground.Contains(tile))
                    {
                        int lip=dir<2?NativeGroundSeam(t,tile,dir):NativeGroundSeam(tile,t,dir-2);
                        cost+=lip;
                    }
                }
                return cost;
            }
            int Unseen()
            {
                int count=0;
                foreach(var (p,t) in values)
                    foreach(var (n,dir) in new[]{(new PixelPoint(p.X+1,p.Y),0),(new PixelPoint(p.X,p.Y+1),1)})
                        if(shape.Contains(n)&&!NativeObserved(t,Neighbor(n),dir))count++;
                return count;
            }
            int initial=Unseen(),bestUnseen=initial;
            NativeVisualBefore+=VisualEnergy();
            var bestValues=new Dictionary<PixelPoint,int>(values);
            long bestEnergy=Energy();
            NativeSeamsBefore+=initial;
            long VisualEnergy() => values.Sum(k=>(long)Cost(k.Key,k.Value));
            long Energy()
            {
                long total=0;
                foreach(var (p,list) in choices)
                {
                    var chosen=list.First(c=>c.Tile==values[p]);
                    total+=(list[0].Rank-chosen.Rank)/2+Cost(p,chosen.Tile);
                }
                return total;
            }
            void Remember()
            {
                int unseen=Unseen();long energy=Energy();
                if(unseen>initial||energy>bestEnergy||energy==bestEnergy&&unseen>bestUnseen)return;
                bestEnergy=energy;bestUnseen=unseen;bestValues=new(values);
            }
            var sequence=choices.Keys.OrderBy(p=>p.Y).ThenBy(p=>p.X).ToArray();
            // Minimize a joint energy over whole native tiles. Alternating sweeps
            // let both sides of a corner re-evaluate instead of one nearest
            // match per cell. Locked interior water and exact floor stay intact.
            for(int pass=0;pass<8;pass++)
            {
                bool changed=false;
                foreach(var p in pass%2==0?sequence:sequence.Reverse())
                {
                    var list=choices[p];
                    int old=values[p],best=old,bestScore=int.MaxValue;
                    foreach(var candidate in list)
                    {
                        // Keep the requested contour and collision preference
                        // as well as joining its neighbors.
                        int score=(list[0].Rank-candidate.Rank)/2+Cost(p,candidate.Tile);
                        if(score<bestScore||(score==bestScore&&candidate.Tile==old))
                        {best=candidate.Tile;bestScore=score;}
                    }
                    if(best!=old){values[p]=best;changed=true;}
                }
                Remember();
                if(!changed)break;
            }
            // A corner can require two neighboring tiles to move together;
            // a single-tile greedy sweep gets stuck if either change alone
            // would briefly break the join. Improve those unresolved pairs
            // with a small bounded search over the best native alternatives.
            for(int pass=0;pass<3;pass++)
            {
                bool changed=false;
                foreach(var p in pass%2==0?sequence:sequence.Reverse())
                {
                    foreach(var (n,dir) in new[]{(new PixelPoint(p.X+1,p.Y),0),(new PixelPoint(p.X,p.Y+1),1)})
                    {
                        if(!choices.TryGetValue(n,out var bList)||Join(p,values[p],n,values[n],dir)<1000)continue;
                        var aList=choices[p];int a0=values[p],b0=values[n];
                        NativeChoice[] Short(NativeChoice[] list,int current)=>list.Take(18).Concat(list.Where(c=>c.Tile==current)).Distinct().ToArray();
                        int Unary(NativeChoice[] list,NativeChoice c)=>(list[0].Rank-c.Rank)/2;
                        var aCandidates=Short(aList,a0);var bCandidates=Short(bList,b0);
                        var ax=aCandidates.ToDictionary(c=>c.Tile,c=>Unary(aList,c)+Cost(p,c.Tile)-Join(p,c.Tile,n,b0,dir));
                        var bx=bCandidates.ToDictionary(c=>c.Tile,c=>Unary(bList,c)+Cost(n,c.Tile)-Join(p,a0,n,c.Tile,dir));
                        int best= ax[a0]+bx[b0]+Join(p,a0,n,b0,dir),aBest=a0,bBest=b0;
                        foreach(var a in aCandidates)foreach(var b in bCandidates)
                        {
                            int score=ax[a.Tile]+bx[b.Tile]+Join(p,a.Tile,n,b.Tile,dir);
                            if(score<best){best=score;aBest=a.Tile;bBest=b.Tile;}
                        }
                        if(aBest!=a0||bBest!=b0){values[p]=aBest;values[n]=bBest;changed=true;}
                    }
                }
                Remember();
                if(!changed)break;
            }
            values=bestValues;
            NativeSeamsAfter+=bestUnseen;
            NativeVisualAfter+=VisualEnergy();
            foreach(var (p,t) in values)
            {
                if(t!=planned[p].Tile)_nativeApproxUsed=true;
                planned[p]=planned[p] with {Tile=t};
            }
        }
    }
}
