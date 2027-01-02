using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // Native+ has an additional degree of freedom: repair the 8px seams
        // before assigning a map16 ID. Each word is taken from the current
        // game's original graphics bank, with its actual collision behavior.
        // Keep the stroke footprint and the full interior squares fixed.
        private Dictionary<PixelPoint,ushort[]> CompleteNativeContour(HashSet<PixelPoint> dirty,
            HashSet<PixelPoint> shape,string tag)
        {
            bool lake=tag=="auto:lake", path=tag=="auto:path";
            var model=_w._tiles;
            var result=dirty.ToDictionary(p=>p,p=>Enumerable.Range(0,4).Select(q=>Edge(p,q,shape,path,lake)).ToArray());
            var original=result.ToDictionary(k=>k.Key,k=>k.Value.ToArray());
            if(path)
            {
                // All four corners are independent. Use the original path's
                // matching corner quadrant instead of a whole-tile fallback
                // that loses the second (or third) inward elbow.
                int[,] parts={{158,159,380},{169,198,377},{173,165,172}};
                int[] inside={163,511,452,164};
                foreach(var (p,words) in result)
                {
                    int connections=new[]{new PixelPoint(-1,0),new(1,0),new(0,-1),new(0,1)}.Count(d=>shape.Contains(p+d));
                    // Two opposing narrow banks can pinch the dirt into dots.
                    // The native whole path pieces already define a traversable
                    // centerline for caps, thin straights and right-angle turns.
                    if(connections is 1 or 2 && NativePathTile(p,shape) is >=0 and var whole)
                    {
                        for(int q=0;q<4;q++)words[q]=model.Square(whole,q);
                        continue;
                    }
                    for(int q=0;q<4;q++)
                    {
                        int u=q%2,v=q/2,dx=u==0?-1:1,dy=v==0?-1:1;
                        bool x=shape.Contains(new(p.X+dx,p.Y)),y=shape.Contains(new(p.X,p.Y+dy));
                        bool diagonal=shape.Contains(new(p.X+dx,p.Y+dy));
                        // The outside quadrant of a full original convex tile is
                        // often pure grass. Four of those erase a narrow corner
                        // or an isolated stroke. Keep the small rounded Road
                        // transition instead, including diagonal-only joins.
                        if(!x&&!y)continue;
                        int tile=x&&y&&!diagonal?inside[q]:parts[y?1:v==0?0:2,x?1:u==0?0:2];
                        if(tile>=0&&tile<model.GameCount&&Has(tile))words[q]=model.Square(tile,q);
                    }
                }
                return result;
            }

            var source=_w._openPicture.PaletteIds.Where(t=>t>=0&&t<model.GameCount&&Has(t)).Distinct();
            var pool=new HashSet<ushort>();
            var pairs=new HashSet<(ushort,ushort,int)>();
            foreach(int id in source)
            {
                var a=Enumerable.Range(0,4).Select(q=>model.Square(id,q)).ToArray();
                if(a.Any(w=>!NativeTerrainGraphics.Contains(w&511)||!lake&&NativeWetGraphic(w&511)))continue;
                pool.UnionWith(a);
                pairs.Add((a[0],a[1],0));pairs.Add((a[2],a[3],0));
                pairs.Add((a[0],a[2],1));pairs.Add((a[1],a[3],1));
            }
            var pixels=new Dictionary<ushort,uint[]>();
            uint[] Pixels(ushort w)
            {
                if(pixels.TryGetValue(w,out var a))return a;
                var square=_atlas.Squares[w&511];var colors=_atlas.Colors[(w>>10)&7];
                a=new uint[64];
                for(int j=0;j<64;j++)a[j]=colors[square[j^((w&0x4000)!=0?7:0)^((w&0x8000)!=0?56:0)]];
                return pixels[w]=a;
            }
            static int Difference(uint a,uint b)=>Math.Abs((int)(a&255)-(int)(b&255))+
                Math.Abs((int)((a>>8)&255)-(int)((b>>8)&255))+Math.Abs((int)((a>>16)&255)-(int)((b>>16)&255));
            bool Flat(ushort w)=>(w&511) is 0xaa or 0x1fe;
            var options=new Dictionary<ushort,(ushort Word,int Cost)[]>();
            (ushort Word,int Cost)[] OptionsFor(ushort w)
            {
                if(options.TryGetValue(w,out var o))return o;
                if(Flat(w))return options[w]=new[]{(w,0)};
                var a=Pixels(w);
                // Match the original quadrant collision exactly. Do not swap
                // a walkable lip with wall or swimming collision just for art.
                int behavior=model.TypeOf(w);
                return options[w]=pool.Where(c=>c!=w&&!Flat(c)&&model.TypeOf(c)==behavior)
                    .Select(c=>(Word:c,Cost:Enumerable.Range(0,64).Sum(i=>Difference(a[i],Pixels(c)[i]))/8))
                    .OrderBy(c=>c.Cost).ThenBy(c=>c.Word).Take(10).Prepend((w,0)).ToArray();
            }
            var seamCosts=new Dictionary<(ushort,ushort,int),int>();
            int Seam(ushort a,ushort b,int dir)
            {
                var key=(a,b,dir);if(seamCosts.TryGetValue(key,out int known))return known;
                var x=Pixels(a);var y=Pixels(b);int cost=0;
                for(int i=0;i<8;i++)cost+=Difference(x[dir==0?i*8+7:56+i],y[dir==0?i*8:i]);
                // An observed original 16px tile is evidence its two pieces
                // join intentionally even where a highlight changes shade.
                return seamCosts[key]=pairs.Contains(key)?cost/3:cost;
            }
            bool WordAt(int x,int y,out ushort word)
            {
                word=0;if(x<0||y<0||x>=_width*2||y>=_height*2)return false;
                var p=new PixelPoint(x/2,y/2);int q=x%2+(y%2)*2;
                if(result.TryGetValue(p,out var words)){word=words[q];return true;}
                if(shape.Contains(p)){word=Edge(p,q,shape,path,lake);return true;}
                int id=Output.TryGetValue(p,out var mark)?mark.Tile:SourceMap[p.Y,p.X];
                if(id<0||id>=model.Count||!_ground.Contains(id))return false;
                word=model.Square(id,q);return true;
            }
            int Energy(int x,int y,ushort word,int prior)
            {
                int score=prior;
                if(WordAt(x-1,y,out var l))score+=Seam(l,word,0);
                if(WordAt(x+1,y,out var r))score+=Seam(word,r,0);
                if(WordAt(x,y-1,out var u))score+=Seam(u,word,1);
                if(WordAt(x,y+1,out var d))score+=Seam(word,d,1);
                return score;
            }
            var cells=result.Keys.OrderBy(p=>p.Y).ThenBy(p=>p.X).ToArray();
            // Forward and backward sweeps settle bends on both sides, not just
            // the first side of a diagonal. No extra bitmap art is generated.
            for(int pass=0;pass<4;pass++)
                foreach(var p in pass%2==0?cells:cells.Reverse())
                    for(int k=0;k<4;k++)
                    {
                        int q=pass%2==0?k:3-k;
                        int x=p.X*2+q%2,y=p.Y*2+q/2;
                        var words=result[p];var initial=original[p][q];
                        var choices=OptionsFor(initial);
                        if(choices.Length<=1)continue;
                        ushort best=words[q];int cost=Energy(x,y,best,choices.First(c=>c.Word==best).Cost);
                        foreach(var candidate in choices)
                        {
                            int next=Energy(x,y,candidate.Word,candidate.Cost);
                            if(next<cost){cost=next;best=candidate.Word;}
                        }
                        words[q]=best;
                    }
            return result;
        }
    }
}
