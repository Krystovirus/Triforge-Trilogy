using Avalonia;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private readonly Dictionary<PixelPoint,int> _surface=new();
        private void SurfaceAt(PixelPoint p,int x,int y,int behavior)
        {
            int shift=4*((x>>3)+2*(y>>3));
            _surface[p]=(_surface.GetValueOrDefault(p)&~(15<<shift))|(behavior<<shift);
        }

        private void PolishField()
        {
            if(_known==null || _propsOnMap==null)FindProps();
            if(_w.VanillaOnly)
            {
                // Repair persisted native contours in place: no expanded artwork or scenery removal.
                foreach(string tag in new[]{"auto:lake","auto:cliff","auto:path"})
                    if(_known.Values.Any(m=>m.Terrain==tag))
                        PlanTerrain(nativeTag:tag,nativeMask:new HashSet<PixelPoint>());
                return;
            }
            ThinScenery();
            StrayCount=0;
            if(Strays.IsChecked!=true)return;
            var events=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            var upper=SourceTop;
            // Cliffs can split a lake into disconnected slivers. Only clear
            // whole pockets whose collision grid has no actual water left.
            PixelPoint[] steps=[new(-1,0),new(1,0),new(0,-1),new(0,1)];
            var seen=new HashSet<PixelPoint>();
            var pocket=new List<PixelPoint>();
            foreach(var (start,mark) in _known)
            {
                if(mark.Terrain!="auto:lake" || !seen.Add(start))continue;
                pocket.Clear();
                pocket.Add(start);
                bool protect=false;
                int near=0;
                for(int i=0;i<pocket.Count;i++)
                {
                    var p=pocket[i];
                    var m=_known[p];
                    if(m.Bank<0 || m.WaterArt || m.Crown>=0 || m.Stamp!=null ||
                        events.Contains(p) || m.Under<0 || !_ground.Contains(m.Under) ||
                        (m.Surface & ~0x1111)!=0 || (upper[p.Y,p.X]>=0 && upper[p.Y,p.X]!=m.Detail))
                        protect=true;
                    bool cliff=false;
                    foreach(var dir in steps)
                    {
                        var n=new PixelPoint(p.X+dir.X,p.Y+dir.Y);
                        string kind=_known.GetValueOrDefault(n)?.Terrain;
                        if(kind=="auto:cliff")cliff=true;
                        if(kind=="auto:lake" && seen.Add(n))pocket.Add(n);
                    }
                    if(cliff)near++;
                }
                if(protect || pocket.Count>8 || near*2<pocket.Count)continue;
                foreach(var p in pocket)Output[p]=new(_known[p].Under,0);
                StrayCount+=pocket.Count;
            }
        }

        // Small foreground pictures use transparent pixels everywhere outside
        // the contact. The actual shore, animation and four behaviors stay live.
        private void ContactDetails()
        {
            if(_propsOnMap==null)FindProps();
            bool add=Polishing || Blends.IsChecked==true;
            var top=SourceTop;
            var events=_w._events.Select(e=>new PixelPoint(e.X,e.Y)).ToHashSet();
            var affected=new HashSet<PixelPoint>(Output.Keys);
            if(Refining) affected.UnionWith(_known.Where(k=>Matches(k.Value.Terrain)).Select(k=>k.Key));
            var zone=new HashSet<PixelPoint>();
            foreach(var p in affected)
                for(int j=-2;j<=2;j++)for(int i=-2;i<=2;i++)
                    if((uint)(p.X+i)<_width && (uint)(p.Y+j)<_height)zone.Add(new(p.X+i,p.Y+j));
            if(Polishing)for(int y=0;y<_height;y++)for(int x=0;x<_width;x++)zone.Add(new(x,y));
            if(zone.Count==0)return;
            DecorBook.Mark At(PixelPoint p)=>Output.GetValueOrDefault(p)??_known.GetValueOrDefault(p);
            string Land(PixelPoint p)=>At(p)?.Terrain;
            bool Editable(PixelPoint p)
            {
                if(!zone.Contains(p) || events.Contains(p))return false;
                int id=top[p.Y,p.X];
                var m=_known.GetValueOrDefault(p);
                if(OnHill(At(p)))return false;
                if(!Output.ContainsKey(p) && m?.Terrain=="wild:soil" && m.Biome>0 && Style=="Dirt path")return id<0 || id==m.Detail;
                if(!Output.ContainsKey(p) && (m?.WaterArt==true || SceneryPlate(m) || m?.Terrain?.StartsWith("wild:")==true))return false;
                return id<0 || id==m?.Detail || id==m?.Crown || _w.Raised(p,id);
            }
            var art=new Dictionary<PixelPoint,uint[]>();
            uint[] Canvas(PixelPoint p)
            {
                if(!art.TryGetValue(p,out var canvas))art[p]=canvas=new uint[256];
                return canvas;
            }
            int Chance(PixelPoint p,int salt)=>Noise(p.X,p.Y,salt);
            int amount=(int)_density.Value;
            PixelPoint[] dirs=[new(0,-1),new(1,0),new(0,1),new(-1,0)];
            // Colors are in the editor's RGBA byte order.
            const uint shadow=0xff30241b, dark=0xff253040, stone=0xff48596e,
                sun=0xff7790a6, glint=0xffa6bed1, foam=0xffffd896, wet=0xff80512d;
            int Bank(PixelPoint p)=>At(p)?.Bank??0;
            _surface.Clear();
            Shore(zone,Land,Bank,Editable,Canvas,amount);
            Relief(zone,Land,Bank,Editable,Canvas);
            if(add && (!Refining || Polishing || Style=="Dirt path"))
                RoundPathGaps(zone,Land,Editable,Canvas);
            if(add)foreach(var p in zone)
            {
                string kind=Land(p);
                bool water=kind=="auto:lake";
                if(!Editable(p) || (!water && kind!="auto:path"))continue;
                for(int side=0;side<4;side++)
                {
                    var dir=dirs[side];
                    var other=new PixelPoint(p.X+dir.X,p.Y+dir.Y);
                    string beside=Land(other);
                    bool cliff=beside=="auto:cliff";
                    bool rocky=water && Bank(p)==2;
                    if(water && Bank(p)<0)continue;
                    if(cliff && water && dirs.Count(d=>Land(new(p.X+d.X,p.Y+d.Y))=="auto:lake")<3) continue;
                    if(!cliff && (!water || beside!=null || dirs.Count(d=>Land(new(p.X+d.X,p.Y+d.Y))=="auto:lake")!=3 || (uint)other.X>=_width || (uint)other.Y>=_height ||
                        Chance(p,80+side)>amount*(rocky?80:16)))continue;
                    int seed=Chance(p,20+side)%6;
                    var canvas=Canvas(p);
                    void Put(int u,int v,uint c)
                    {
                        if((uint)u>=16 || (uint)v>=28)return;
                        var tile=new PixelPoint(p.X-dir.X*(v/16),p.Y-dir.Y*(v/16));
                        if(tile!=p && (!Editable(tile) || Land(tile)!=kind))return;
                        v%=16;
                        int x=side switch {0=>u,1=>15-v,2=>15-u,_=>v};
                        int y=side switch {0=>v,1=>u,2=>15-v,_=>15-u};
                        (tile==p?canvas:Canvas(tile))[y*16+x]=c;
                    }
                    void Rock(int x,int y,int r)
                    {
                        for(int j=-r;j<=r;j++)
                        for(int i=-r-1;i<=r+1;i++)
                        {
                            if(Math.Abs(i)+Math.Abs(j)*2>r*2+1 || j>r-1)continue;
                            uint c=j==r-1 || i==r+1 ? (water?wet:shadow) :
                                i==-r-1 || j>=0 ? dark : j==-r && i<0 ? glint : i+j>0 ? stone : sun;
                            Put(x+i,y+j,c);
                        }
                        Put(x-1,y-r,glint);
                        if(water) { Put(x-2,y+r,foam); Put(x-1,y+r,foam); Put(x+2,y+r-1,foam); }
                    }
                    if(cliff && water)
                    {
                        // Rock tongues, small spaces of open shore, then
                        // detached fragments with a few flecks of spray.
                        int peak=4+seed, depth=seed switch {0=>5,1=>8,2=>13,3=>7,4=>16,_=>10};
                        for(int u=0;u<16;u++)
                        {
                            int k=Math.Abs(peak-u);
                            int rim=depth-k-(u*3+seed)%3;
                            if(rim<2)continue;
                            for(int v=0;v<rim;v++)
                            {
                                int ridge=(u+v/3+seed)%7;
                                Put(u,v,v==rim-1?shadow:v>=rim-3?dark:ridge==0?dark:
                                    ridge==1 && v<rim-4?sun:ridge<4?stone:0xff39485c);
                            }
                            if(rim>=7)
                            {
                                Put(u,rim,wet);
                                if((u+seed)%5<3)Put(u,rim+1,foam);
                            }
                        }
                        if(depth>6) Rock(peak,depth-2,2+seed%3);
                        if(amount>=30 && seed!=0) Rock(2+seed,11+seed*2,1+seed%3);
                        if(amount>=60 && seed%2==0) Rock(12,12+seed,1);
                        if(seed==4 || seed==2)
                            for(int v=0;v<depth-4;v++)
                            {
                                int x=peak-3+(v/3)%2;
                                Put(x,v,0xff233b24);
                                if(v%3!=1)Put(x+(v%2==0?1:-1),v,0xff38713d);
                            }
                    }
                    else if(cliff && Chance(p,180+side)<amount*15)
                    {
                        // Sparse earth-colored chips set back from the edge.
                        // A rock on every cell read like a continuous fence.
                        int ox=4+seed,oy=4+Chance(p,202+side)%4;
                        Put(ox,oy,0xff3b526a);
                        Put(ox+1,oy,0xff4a6685);
                        Put(ox,oy-1,0xff7396ad);
                        if(seed%2==0)Put(ox+3,oy+1,0xff496083);
                    }
                    else if(cliff)continue;
                    else
                    {
                        Rock(5+seed,rocky?9:8,rocky?2+seed%2:1);
                        if(seed%2==0)Rock(3,9,1);
                        if(rocky && seed%3==1) Rock(12,14,2);
                    }
                }
            }

            // Canopies stay above the shoreline. New root tips and branches
            // are drawn last so the trunk leads naturally into the bank.
            if(add)foreach(var (p,pixels) in art)
            {
                int crown=At(p)?.Crown??-1;
                if(crown<0)continue;
                var leaves=TerrainPictures.GetValueOrDefault(crown)??_w.UpperPixels(crown);
                if(leaves!=null) for(int i=0;i<256;i++) if(leaves[i]>>24!=0)pixels[i]=leaves[i];
            }

            // Use the trunk's position, not the brush direction. A root can
            // cross tile boundaries and branch where the terrain drops away.
            var trees=new List<(int left,int right,int foot)>();
            var groups=new Dictionary<string,List<PixelPoint>>();
            foreach(var p in _known.Keys.Concat(Output.Keys).Distinct())
            {
                var m=At(p);
                if(m?.Stamp==null || (m.Foot<=0 && m.Crown<0))continue;
                if(!groups.TryGetValue(m.Stamp,out var cells))groups[m.Stamp]=cells=new();
                cells.Add(p);
            }
            foreach(var cells in groups.Values)
            {
                if(cells.Any(p=>At(p).Terrain=="wild:tree") || !cells.Any(p=>_trees.Any(a=>At(p).Tile==a[0,0]) || At(p).Crown>=0))continue;
                trees.Add((cells.Min(p=>p.X),cells.Max(p=>p.X),cells.Max(p=>p.Y)+1));
            }
            foreach(var prop in _propsOnMap.Where(a=>a.Tree && !a.Fragment && a.Cells.All(p=>!Output.ContainsKey(p) && _known.GetValueOrDefault(p)?.Stamp==null)))
                trees.Add((prop.Cells.Min(p=>p.X),prop.Cells.Max(p=>p.X),prop.Base));
            if(add)foreach(var (left,right,foot) in trees)
            {
                int x0=(left+right+1)*8,y0=foot*16-6;
                if(!zone.Contains(new(x0/16,foot-1)) && !zone.Contains(new(x0/16,foot)))continue;
                bool contact=false;
                int lean=0;
                bool waterRoots=false;
                for(int y=foot-1;y<=foot;y++)for(int x=left-1;x<=right+1;x++)
                    if(Land(new(x,y)) is "auto:lake" or "auto:cliff" or "auto:path")
                    {
                        contact=true;lean+=Math.Sign(x*16+8-x0);
                        waterRoots|=Land(new(x,y))=="auto:lake";
                    }
                if(!contact)continue;
                lean=Math.Sign(lean);
                int variation=Chance(new(left,foot),77)%5;
                void Dot(int x,int y,uint c)
                {
                    var at=new PixelPoint(x>>4,y>>4);
                    if(!Editable(at))return;
                    if(Land(at)==null && (at.Y!=foot-1 || at.X<left || at.X>right) &&
                        !(_ground.Contains(At(at)?.Tile??SourceMap[at.Y,at.X]) && At(at)?.Stamp==null))return;
                    Canvas(at)[(y&15)*16+(x&15)]=c;
                }
                void Root(int x,int y,int dx,int dy,int thick)
                {
                    int len=Math.Max(Math.Abs(dx),Math.Abs(dy));
                    for(int i=0;i<=len;i++)
                    {
                        int curve=i>len/4 && i<3*len/4 ? (variation%2==0?1:-1):0;
                        int xx=x+dx*i/len+curve*Math.Sign(dy),yy=y+dy*i/len-curve*Math.Sign(dx);
                        int r=thick*(len-i)/len;
                        Dot(xx,yy+r+1,0xff233424);
                        for(int j=-r-1;j<=r;j++) Dot(xx,yy+j,j==-r-1?0xff1b2635:j==r?0xff1a283e:
                            j==-r?0xff5884a7:0xff345572);
                        if(i%4!=3 && i<len*2/3)Dot(xx,yy-r,0xff5986ac);
                    }
                }
                foreach(int sign in new[]{-1,1})
                {
                    int len=10+((left*7+variation*5+sign*3)%9)+sign*lean*4;
                    int drop=5+(variation+sign*3+8)%6;
                    Root(x0+sign*2,y0-1,sign*len,drop,3);
                    Root(x0+sign*(len/2+2),y0+drop/2-1,sign*4,5+variation,2);
                    if(amount>55) Root(x0+sign*7,y0+2,sign*9,1+variation,2);
                    if(waterRoots && amount>=40)
                        for(int k=-3;k<=3;k++)if(k!=1)
                        {
                            int xx=x0+sign*(len+2)+k, yy=y0+drop+1;
                            if(Land(new(xx>>4,yy>>4))=="auto:lake")Dot(xx,yy,foam);
                        }
                }
                Root(x0,y0-2,(variation-2)*3+lean*5,10+variation,3);
                // A bent limb ending in small leaf pairs on the exposed side.
                int branch=lean!=0 ? lean : (variation%2==0?1:-1);
                if(amount>=35)
                {
                    int bx=x0+branch*17,by=y0-7;
                    Root(bx,by,branch*12,-3,3);
                    Root(bx+branch*6,by-1,branch*5,-6,2);
                    void Leaf(int x,int y)
                    {
                        for(int j=-2;j<=2;j++)for(int i=-3;i<=3;i++)
                        {
                            if(Math.Abs(i)+Math.Abs(j)>4)continue;
                            Dot(x+i,y+j,j==2 || Math.Abs(i)==3?0xff1c4021:j>0?0xff285030:
                                i<0 && j<0?0xff4b9259:0xff386e39);
                        }
                    }
                    Leaf(bx+branch*11,by-7);Leaf(bx+branch*13,by-3);Leaf(bx+branch*17,by-5);
                }
            }

            foreach(var p in zone.OrderBy(p=>p.Y).ThenBy(p=>p.X))
            {
                if(!Editable(p))continue;
                var prev=_known.GetValueOrDefault(p);
                var now=At(p);
                if(now?.Terrain is "wild:tree" or "wild:plant" or "blend:decor" or "dark:pool")continue;
                if(Refining && !Polishing && !Matches(now?.Terrain) && !Output.ContainsKey(p) &&
                    !(Style=="Dirt path" && now?.Terrain==null && art.ContainsKey(p)))continue;
                int crown=now?.Crown??-1;
                int next=crown;
                if(art.TryGetValue(p,out var px))
                {
                    if(crown>=0)
                    {
                        var leaves=TerrainPictures.GetValueOrDefault(crown)??_w.UpperPixels(crown);
                        if(leaves!=null) for(int i=0;i<256;i++)if(leaves[i]>>24!=0 && px[i]==0)px[i]=leaves[i];
                    }
                    // Leave every matching pixel transparent so grass and
                    // deep water do not form opaque rectangles over the player.
                    int lower=now?.Tile??SourceMap[p.Y,p.X];
                    var below=TerrainPictures.GetValueOrDefault(lower)??_w._openPicture.TilePictures.GetValueOrDefault(lower);
                    if(below!=null && crown<0)
                        for(int i=0;i<256;i++) if(px[i]==below[i] &&
                            (now?.Terrain!="auto:lake" || !ShoreMotion.Wet(px[i])))px[i]=0;
                    if(px.Any(c=>c!=0))next=Variant(px);
                }
                else if(prev?.Detail is not >=0)continue;
                int surface=_surface.GetValueOrDefault(p,-1);
                int visible=top[p.Y,p.X];
                bool raised=_w.Raised(p,visible);
                int current=raised?_w.UnderStamp(p):visible;
                if(next==current && !Output.ContainsKey(p) && surface==(now?.Surface??-1))continue;
                Canopy[p]=raised?visible:next;
                now??=new(SourceMap[p.Y,p.X],0);
                Output[p]=now with {Detail=next==crown?-1:next,Surface=surface};
            }
        }
    }
}
