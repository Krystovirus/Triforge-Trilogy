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
        private bool _nativePairsReady;
        internal int NativeSeamsBefore,NativeSeamsAfter;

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
                var map=_w._maps.Tiles(screen,false);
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
            return _nativePairs.Contains((a,b,dir))||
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
            if(NativeObserved(a,b,dir))return _nativeSeamCost[key]=0;
            var p=_w._openPicture.TilePictures[a];var q=_w._openPicture.TilePictures[b];
            int mismatch=0;
            for(int i=0;i<16;i++)
            {
                uint u=p[dir==0?i*16+15:240+i],v=q[dir==0?i*16:i];
                if(u!=v)mismatch++;
            }
            return _nativeSeamCost[key]=2400+mismatch*200;
        }

        private void FitNativeSeams(Dictionary<PixelPoint,DecorBook.Mark> planned,
            Dictionary<PixelPoint,NativeChoice[]> choices,HashSet<PixelPoint> shape)
        {
            if(planned.Count==0)return;
            NativeReferencePairs();
            var values=planned.ToDictionary(k=>k.Key,k=>k.Value.Tile);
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
                    cost+=dir<2?NativeSeam(t,tile,dir):NativeSeam(tile,t,dir-2);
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
            var bestValues=new Dictionary<PixelPoint,int>(values);
            NativeSeamsBefore+=initial;
            void Remember()
            {
                int unseen=Unseen();
                if(unseen>bestUnseen)return;
                bestUnseen=unseen;bestValues=new(values);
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
                        if(!choices.TryGetValue(n,out var bList)||NativeObserved(values[p],values[n],dir))continue;
                        var aList=choices[p];int a0=values[p],b0=values[n];
                        NativeChoice[] Short(NativeChoice[] list,int current)=>list.Take(9).Concat(list.Where(c=>c.Tile==current)).Distinct().ToArray();
                        int Unary(NativeChoice[] list,NativeChoice c)=>(list[0].Rank-c.Rank)/2;
                        var aCandidates=Short(aList,a0);var bCandidates=Short(bList,b0);
                        var ax=aCandidates.ToDictionary(c=>c.Tile,c=>Unary(aList,c)+Cost(p,c.Tile)-NativeSeam(c.Tile,b0,dir));
                        var bx=bCandidates.ToDictionary(c=>c.Tile,c=>Unary(bList,c)+Cost(n,c.Tile)-NativeSeam(a0,c.Tile,dir));
                        int best= ax[a0]+bx[b0]+NativeSeam(a0,b0,dir),aBest=a0,bBest=b0;
                        foreach(var a in aCandidates)foreach(var b in bCandidates)
                        {
                            int score=ax[a.Tile]+bx[b.Tile]+NativeSeam(a.Tile,b.Tile,dir);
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
            foreach(var (p,t) in values)
            {
                if(t!=planned[p].Tile)_nativeApproxUsed=true;
                planned[p]=planned[p] with {Tile=t};
            }
        }
    }
}
