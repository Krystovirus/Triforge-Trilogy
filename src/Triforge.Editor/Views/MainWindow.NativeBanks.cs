using Avalonia;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        // A bank of the game's own tiles needs two or three tiles of room, so it may also take ground beside what was
        // painted. Those cells are kept with this mark: a later stroke must not take them for painted lake or cliff.
        private const int BesideBank=-2;
        private (BankTiles Lake,BankTiles Cliff)? _banks;
        // With the game's own artwork, lakes and cliffs are shaped to the banks it has. Paths are too, but not in Native+:
        // that one completes a narrow path with new combinations of the game's squares.
        private bool FitsBanks=>_w.VanillaOnly;
        private bool FitsPaths=>_w.VanillaOnly && !_w.NativeComposite;
        private static (int Beside,int Inside) BankRoom(bool lake)=>lake?(2,3):(1,4);
        private static int LeastBank(bool lake)=>lake?4:5;

        private static IEnumerable<PixelPoint[]> Blocks(PixelPoint p,int size)
        {
            for(int oy=0;oy<size;oy++)for(int ox=0;ox<size;ox++)
            {
                var b=new PixelPoint[size*size];
                for(int i=0;i<b.Length;i++)b[i]=new(p.X-ox+i%size,p.Y-oy+i/size);
                yield return b;
            }
        }

        // Makes a stroke at least "size" tiles wide everywhere, where there is room for it.
        private static bool Widen(HashSet<PixelPoint> route,HashSet<PixelPoint> paint,Func<PixelPoint,bool> room,int size)
        {
            bool grew=false;
            foreach(var p in paint.OrderBy(p=>p.Y).ThenBy(p=>p.X).ToArray())
            {
                PixelPoint[] best=null;
                foreach(var b in Blocks(p,size))
                {
                    var more=b.Where(c=>!route.Contains(c)).ToArray();
                    if(more.Length==0){best=null;break;}
                    if((best==null||more.Length<best.Length)&&more.All(room))best=more;
                }
                if(best==null)continue;
                route.UnionWith(best);paint.UnionWith(best);grew=true;
            }
            return grew;
        }

        // A lake beside a cliff: both banks need their own ground between them.
        private static void LeaveRoom(HashSet<PixelPoint> shape,HashSet<PixelPoint> beside,HashSet<PixelPoint> removed,HashSet<PixelPoint> cut,HashSet<PixelPoint> paint,bool lake)
        {
            int room=BankRoom(lake).Beside+BankRoom(!lake).Beside;
            foreach(var p in paint)
                for(int y=-room;y<=room;y++)for(int x=-room;x<=room;x++)
                {
                    var n=new PixelPoint(p.X+x,p.Y+y);
                    if(paint.Contains(n))continue;
                    if(shape.Remove(n)){removed.Add(n);beside.Add(n);}
                    else if(beside.Contains(n))cut.Add(n);
                }
        }

        // What a cut leaves of a lake or cliff can be too thin for any bank: that goes back to ground too.
        private void DropThinBank(HashSet<PixelPoint> shape,HashSet<PixelPoint> beside,HashSet<PixelPoint> removed,bool lake)
        {
            const int size=4;
            bool In(PixelPoint p)=>shape.Contains(new(Math.Clamp(p.X,0,_width-1),Math.Clamp(p.Y,0,_height-1)));
            var near=new HashSet<PixelPoint>();
            foreach(var p in removed)
                for(int y=-size;y<=size;y++)for(int x=-size;x<=size;x++)
                    if(shape.Contains(new(p.X+x,p.Y+y)))near.Add(new(p.X+x,p.Y+y));
            var thin=near.Where(p=>!Blocks(p,size).Any(b=>b.All(In))).ToArray();
            foreach(var p in thin){shape.Remove(p);removed.Add(p);beside.Add(p);}
        }

        private async Task ReadNativeBanks()
        {
            if(_banks==null && FitsBanks)
                _banks=await GameEngine.Run(()=>(NativeTiles.Bank(_w.LookArea,true),NativeTiles.Bank(_w.LookArea,false)));
        }

        // Lays the bank of the lake or cliff again wherever "changed" touches it. False: this look has no whole bank.
        private bool PlanNativeBank(string tag,HashSet<PixelPoint> shape,HashSet<PixelPoint> beside,HashSet<PixelPoint> changed,
            HashSet<PixelPoint> paint,bool selected,Func<PixelPoint,bool> ground,Func<PixelPoint,bool> safe)
        {
            bool lake=tag=="auto:lake";
            var bank=lake?_banks?.Lake:_banks?.Cliff;
            if(bank==null)return false;
            var (grow,inner)=BankRoom(lake);
            var t=_plainMap;var old=_plainMarks;var events=ActorCells();
            // (Native field lays its floor first: that is ground too)
            DecorBook.Mark Laid(PixelPoint p)=>Output.GetValueOrDefault(p) is {Terrain:null} m?m:null;
            bool OnMap(PixelPoint p)=>(uint)p.X<_width&&(uint)p.Y<_height;
            // What reaches the map's edge goes on behind it.
            bool In(PixelPoint p)=>shape.Contains(new(Math.Clamp(p.X,0,_width-1),Math.Clamp(p.Y,0,_height-1)));
            bool All(PixelPoint p,int r){if(r>9)return false;for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)if(!Wanted(new(p.X+x,p.Y+y)))return false;return true;}
            bool Any(PixelPoint p,int r){for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)if(Wanted(new(p.X+x,p.Y+y)))return true;return false;}
            bool Free(PixelPoint p)=>!events.Contains(p)&&safe(p);
            // Where the outline turns inward, a slope of this size cuts the corner: the game has no piece for some sharp ones.
            var hollow=new HashSet<PixelPoint>();
            bool Hollow(PixelPoint p,int size)
            {
                int across=9,along=9;
                for(int i=size;i>0;i--)
                {
                    if(In(new(p.X-i,p.Y))||In(new(p.X+i,p.Y)))across=i;
                    if(In(new(p.X,p.Y-i))||In(new(p.X,p.Y+i)))along=i;
                }
                return across+along<=size+1;
            }
            bool Wanted(PixelPoint p)=>In(p)||hollow.Contains(p);
            HashSet<PixelPoint> open=null,deep=null,back=null;
            int[] whole={bank.Fill},floor={bank.Ground};
            IReadOnlyList<int> Around(PixelPoint p)
            {
                if(!OnMap(p))return null;
                if(deep.Contains(p))return whole;
                if(!shape.Contains(p)&&(!beside.Contains(p)||paint.Contains(p)||back.Contains(p)))return floor;
                int tile=Output.TryGetValue(p,out var laid)?laid.Tile:t[p.Y,p.X];
                if(lake&&NativeTiles.Water.Contains(tile))return whole;
                return bank.PiecesOf(tile).ToArray();
            }
            // As it was drawn, and only what was touched is laid again. Where that leaves no way round: with its inner corners
            // cut, then with more of what was there laid again, then with a longer search.
            BankFit.Result fit=null;
            foreach(var (far,slope,wide,effort) in new[]{(0,0,1,BankFit.Quick),(0,2,1,BankFit.Quick),(0,3,1,BankFit.Quick),(8,3,1,BankFit.Quick),(8,4,1,BankFit.Quick),(8,4,99,Drawing?BankFit.Quick:BankFit.Thorough)})
            {
                open=new();deep=new();back=new();hollow.Clear();
                var near=new HashSet<PixelPoint>();
                int r=inner+1+far;
                foreach(var p in changed)
                    for(int y=-r;y<=r;y++)for(int x=-r;x<=r;x++)
                        if(OnMap(new(p.X+x,p.Y+y)))near.Add(new(p.X+x,p.Y+y));
                bool May(PixelPoint p)=>Free(p)&&(shape.Contains(p)||Laid(p)!=null||!Output.ContainsKey(p)&&(beside.Contains(p)&&!paint.Contains(p)||ground(p)));
                if(slope>0)hollow.UnionWith(near.Where(p=>!shape.Contains(p)&&May(p)&&Hollow(p,slope)).ToArray());
                foreach(var p in near)
                {
                    if(!May(p))continue;
                    if(shape.Contains(p))(All(p,inner)?deep:open).Add(p);
                    else if(Any(p,grow))open.Add(p);
                    else if(beside.Contains(p)&&!paint.Contains(p))back.Add(p);
                }
                var next=BankFit.Fit(bank,open,Wanted,p=>Wanted(p)&&All(p,wide),Around,effort,wide==1);
                if(next==null)continue;
                fit=next;break;
            }
            NativeSeamsAfter+=fit.Broken;
            if(fit.Broken>0)_nativeApproxUsed=true;
            DecorBook.Mark MarkOf(PixelPoint p)=>old.GetValueOrDefault((p.Y<<16)|p.X) is {} m&&m.Tile==t[p.Y,p.X]?m:null;
            int Under(PixelPoint p)
            {
                if(Laid(p) is {} floor)return floor.Tile;
                var mark=MarkOf(p);
                int under=mark?.Terrain=="wild:soil"?mark.Tile:mark?.Under??-1;
                return under>=0?under:mark==null&&_ground.Contains(t[p.Y,p.X])?t[p.Y,p.X]:-1;
            }
            // Waves only where water is all around.
            bool Water(PixelPoint p)=>!OnMap(p)||deep.Contains(p)||
                (fit.Pieces.TryGetValue(p,out int k)?k==bank.Fill:shape.Contains(p)&&NativeTiles.Water.Contains(t[p.Y,p.X]));
            foreach(var p in open.Concat(deep))
            {
                int piece=deep.Contains(p)?bank.Fill:fit.Pieces[p],tile=bank.Tile[piece],under=Under(p),now=t[p.Y,p.X];
                var mark=MarkOf(p);
                if(lake&&piece==bank.Fill)
                {
                    bool calm=Enumerable.Range(0,9).All(i=>Water(new(p.X+i%3-1,p.Y+i/3-1)));
                    int n=Noise(p.X,p.Y);
                    if(calm&&!paint.Contains(p)&&NativeTiles.Water.Contains(now))tile=now;
                    else if(calm)tile=n<_density.Value*4&&Has(726)?726:n<_density.Value*15&&Has(740)?740:tile;
                }
                if(!shape.Contains(p))
                {
                    if(piece==bank.Ground){if(beside.Contains(p))back.Add(p);continue;}
                    if(tile!=now||mark?.Bank!=BesideBank)Output[p]=new(tile,-1,tag,Under:under,Bank:BesideBank);
                    continue;
                }
                if(piece==bank.Ground&&under>=0)tile=under;
                int kind=selected&&(paint.Contains(p)||Refining)?(Blends.IsChecked==true?(lake?BankStyle.SelectedIndex:0):-1):mark?.Bank??0;
                if(paint.Contains(p)||tile!=now||kind!=(mark?.Bank??0))
                    Output[p]=new(tile,-1,tag,mark?.Crown>=0?mark.Stamp:null,under,mark?.Crown??-1,Bank:kind,Biome:mark?.Biome??0,GroundSource:mark?.GroundSource??0);
            }
            foreach(var p in back)
            {
                int under=Under(p);
                Output[p]=new(under>=0&&Has(under)?under:Fallback,0);
            }
            return true;
        }

        // The game's path pieces: an edge on one side or on two sides that meet, or one inner corner. The path is made
        // just wide enough for them, where there is room: two tiles at least, and no step with two corners in one tile.
        private static void FitNativePath(HashSet<PixelPoint> route,HashSet<PixelPoint> paint,Func<PixelPoint,bool> room)
        {
            bool On(PixelPoint p)=>route.Contains(p);
            for(int round=0;round<12;round++)
            {
                bool grew=Widen(route,paint,room,2);
                foreach(var p in paint.Concat(paint.SelectMany(p=>Steps.Select(d=>Move(p,d)))).Where(On).Distinct().OrderBy(p=>p.Y).ThenBy(p=>p.X).ToArray())
                {
                    bool l=On(new(p.X-1,p.Y)),r=On(new(p.X+1,p.Y)),u=On(new(p.X,p.Y-1)),d=On(new(p.X,p.Y+1));
                    var gaps=new[]{(u&&r,new PixelPoint(p.X+1,p.Y-1)),(d&&l,new(p.X-1,p.Y+1)),(u&&l,new(p.X-1,p.Y-1)),(d&&r,new(p.X+1,p.Y+1))}
                        .Where(g=>g.Item1&&!On(g.Item2)).Select(g=>g.Item2).ToList();
                    int spare=l&&r&&u&&d?1:0;
                    foreach(var g in gaps.ToArray())if(gaps.Count>spare&&room(g)){gaps.Remove(g);route.Add(g);paint.Add(g);grew=true;}
                }
                if(!grew)return;
            }
        }
    }
}
