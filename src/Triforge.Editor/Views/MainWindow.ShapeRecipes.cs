using Avalonia;
using Triforge.Api;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // Mountain looks use a different animated graphics bank.
    private bool LakeAvailable => (LookArea & 63) is not (3 or 5 or 7);

    internal sealed partial class ShapeWindow
    {
        private int[] _local = Array.Empty<int>();
        private bool NativeSkullTree;
        internal readonly List<int[,]> _trees=new(),_shrubs=new();
        private void AreaStyles()
        {
            var view=_w._openPicture;
            int[] Family(string name)=>view.Sections.FirstOrDefault(s=>s.Name==name)?.Tiles.ToArray()??Array.Empty<int>();
            _base=_w.AreaGround(_w.LookArea);
            if(!Has(_base)) _base=view.PaletteIds.FirstOrDefault(t=>t>=0);
            _ground.UnionWith(Family("Ground")); _ground.UnionWith(Family("Tall grass & soft ground")); _ground.Add(_base);
            // Prefer the reference area's own visually compatible surface variants.
            // A mixed border on even one side signals a transition tile, not filler.
            var area=_w.LookArea & 0x7f;
            var source=_w._maps.Tiles(area,MapCatalog.IsLarge(area));
            var common=source.Cast<int>().Where(v=>Has(v) && _ground.Contains(v)).GroupBy(v=>v).OrderByDescending(g=>g.Count()).ToList();
            if(common.Count>0) _base=common[0].Key;
            if(view.TilePictures.TryGetValue(_base,out var root))
            {
                bool Similar(int id)
                {
                    var a=view.TilePictures[id];
                    for(int side=0;side<4;side++)
                    {
                        int same=0;
                        for(int n=0;n<16;n++)
                        {
                            int i=side switch { 0=>n,1=>240+n,2=>16*n,_=>16*n+15 };
                            if(a[i]==root[i])same++;
                        }
                        if(same<11)return false;
                    }
                    return true;
                }
                _local=common.Where(g=>g.Key!=_base && g.Count()>1 && Similar(g.Key)).Take(6).Select(g=>g.Key).ToArray();
            }
            _grass=new[]{52,53,113,226,225,218}.Where(i=>Has(i)&&_ground.Contains(i)).ToArray();
            _water=Family("Water");
            foreach(var o in view.Objects)
            {
                var a=o.Stamp;
                if(o.Kind=="Trees & big things" && o.Count>=2 && a.GetLength(0)>=3 && a.GetLength(1)>=3 && a.Length<=36) _trees.Add(a);
                if(o.Kind=="Bushes & rocks" && a.Length<=4 && o.Count>=2) _shrubs.Add(a);
            }
            _shrubs.RemoveAll(a=>a.Cast<int>().Any(v=>v==257 || v==569));
            if(DarkField)
            {
                // Only offer this complete native tree where the reference
                // map actually uses the Skull Woods graphics bank. Never
                // reinterpret unrelated map16 IDs under a foreign palette.
                int[,] skullTree={{2112,2113,2084,2085},{2115,1960,1961,2109},{2031,1967,1968,2074},{1944,2041,2042,2092},{1955,1981,1982,2396}};
                var native=source.Cast<int>().ToHashSet();
                if(skullTree.Cast<int>().Count(native.Contains)>=16 && skullTree.Cast<int>().All(Has))
                {
                    NativeSkullTree=true;_trees.Clear();_trees.Add(skullTree);
                    _objects["Skull Woods tree (native)"]=skullTree;
                    _styles.Add("Skull Woods tree (native)");
                    _objectLabels["Skull Woods tree (native)"]="Tree · Skull Woods · 4x5";
                }
            }
            else if (_trees.Any(t=>t[0,0]==174)) _trees.RemoveAll(t=>t[0,0]!=174);
            if(!_w.UpperPainting)
            {
                // Mountain looks use a different animated graphics bank.
                if(_w.LakeAvailable && (!_w.VanillaOnly || Has(717))) _styles.Add("Lake");
                _styles.Add("Cliff");
            }
            if(_trees.Count>0)_styles.Add("Grove");
            if(_grass.Length>=2)_styles.Add("Meadow");
            if(!_w.UpperPainting || new[]{158,159,380,169,198,377,173,165,172}.All(Has)) _styles.Add("Dirt path");
            if((CustomField || _w.VanillaOnly) && _w._decor.Depth.TryGetValue(_w.DepthKey,out var previous) &&
               previous.Values.Any(m=>m.Terrain is "auto:lake" or "auto:cliff" or "auto:path"))_styles.Add("Polish field");
            if(_shrubs.Count>0)_styles.Add("Bushes & rocks");
            if(_water.Contains(717))_styles.Add("Water only");
            if(_w.EdgeReady)_styles.Add("3 × 3 terrain");
            if(_w._brush.Cast<int>().Any(v=>v>=0 && Has(v))) _styles.Add("Tile pattern");
            _styles.Add("Local ground");
            foreach(var obj in _w._decor.Objects.Where(o=>o.Look==view.Look))
            {
                string name="Scatter · "+obj.Name;
                if(_objects.TryAdd(name,obj.Stamp))_styles.Add(name);
            }
            // A known complete native house from the source look is a useful starter stamp.
            // The extracted tiles remain ordinary references; a functional entrance is added separately.
            if(_w.VanillaOnly && _w.LookArea==0x2c)
            {
                var nativeHouse=new int[6,6];var sourceHouse=_w._maps.Tiles(0x2c,MapCatalog.IsLarge(0x2c));
                for(int y=0;y<6;y++)for(int x=0;x<6;x++)nativeHouse[y,x]=sourceHouse[11+y,9+x];
                if(_w.AllowedBrush(nativeHouse) && nativeHouse.Cast<int>().All(Has))
                {_objects["Buildings & doors - Link's House"]=nativeHouse;_styles.Add("Buildings & doors - Link's House");_objectLabels["Buildings & doors - Link's House"]="Link’s house · 6×6";}
            }
            // Vanilla pieces are offered only in their own native art bank.
            // This avoids stamping a foreign palette or introducing custom tiles.
            if(NativeBuild)
                foreach(var r in RegionalParts.Where(r=>r.Bank==area && r.Mode is not ("keep" or "wallnet" or "cloud" or "pit") && r.IDs.Length>=r.W*r.H))
                {
                    var piece=new int[r.H,r.W];
                    for(int y=0;y<r.H;y++)for(int x=0;x<r.W;x++)piece[y,x]=r.IDs[y*r.W+x];
                    if(!_w.AllowedBrush(piece) || !piece.Cast<int>().All(Has))continue;
                    string key="Regional piece • "+r.Name;
                    _objects[key]=piece;_styles.Add(key);_objectLabels[key]=$"{r.Name} • {r.W}×{r.H}";
                }
            foreach(var kind in new[]{"Trees & big things","Small things","Bushes & rocks","Ledges & cliffs","Buildings & doors","Water"})
            {
                int n=0;
                foreach(var o in view.Objects.Where(o=>o.Kind==kind && o.Stamp.Length<=64).Take(4))
                {
                    var a=o.Stamp; string name=$"{kind}  {++n} · {a.GetLength(1)}×{a.GetLength(0)}";
                    _objects[name]=a; _styles.Add(name);_objectLabels[name]=ObjectLabel(kind,a,n);
                }
            }
        }

        private void PlanArea()
        {
            if (Style == "Native field") { PlanNativeField(); return; }
            if(AutoTerrain) { PlanTerrain(); return; }
            var t=SourceMap;
            bool protect=_protect.IsChecked==true && !_w.UpperPainting;
            var reserved=new HashSet<PixelPoint>(_clearingBlocked);
            if(!_w.UpperPainting && Style is not ("Dirt path" or "Local ground" or "Meadow"))reserved.UnionWith(ActorCells());
            bool scatter=CustomField && (Style is "Grove" or "Meadow" or "Bushes & rocks" || NativeSkullTree && Style=="Skull Woods tree (native)");
            if(scatter && _propsOnMap==null)FindProps();
            bool CanDecorate(PixelPoint p)=>scatter && _known.TryGetValue(p,out var floor) &&
                (floor is {Terrain:"wild:soil",Biome:>0} || floor.Terrain=="auto:hill" && Plateau(floor)) &&
                _w.UpperOf(_w.OpenKey)[p.Y,p.X]<0;
            if(protect)
            {
                if(SourceMarks is {} old)
                    foreach(var (key,m) in old)
                    {
                        int x=key&65535,y=key>>16;
                        if((uint)y<_height && (uint)x<_width && t[y,x]==m.Tile && !CanDecorate(new(x,y)) && !(ObjectBrush && m.Terrain=="auto:path" && m.Foot<=0) && (m.Foot>0 || (m.Terrain!=null && Style is not ("Dirt path" or "3 × 3 terrain")))) reserved.Add(new(x,y));
                    }
            }
            var cells=_mask.Where(p=>!reserved.Contains(p) && (!(protect || scatter && OnHill(_known.GetValueOrDefault(p))) ||
                _ground.Contains(t[p.Y,p.X]) || ObjectBrush && OpenSurface(p) || CanDecorate(p))).ToHashSet();
            BlockedCells.UnionWith(_mask.Except(cells));
            if(cells.Count==0)return;
            int density=(int)_density.Value;
            int left=cells.Min(p=>p.X),top=cells.Min(p=>p.Y);
            var marks=SourceMarks;
            void Set(PixelPoint p,int tile,int foot=0,string terrain=null,string stamp=null)
            {
                if(tile<0 || !Has(tile))return;
                if(foot>0 && _w.SortStamps && marks!=null && marks.TryGetValue((p.Y<<16)|p.X,out var mark) && mark.Tile==t[p.Y,p.X] && mark.Foot>foot)return;
                if(CanDecorate(p))
                {
                    if(tile==52)return;
                    var floor=_known[p];
                    int skull=NativeSkullTree?FieldArt.SkullTreeIndex(tile):-1;
                    if(skull<0 && !NativeDecoration(tile) && tile!=53)return;
                    var art=GroundPixels(tile);
                    var matte=GroundPixels(52);
                    var shape=new uint[256];
                    if(skull>=0 && _regionTiles!=null)shape=_regionTiles[28+skull];
                    else for(int i=0;i<256;i++)
                        if(art[i]!=_atlas.Colors[2][6] && (matte==null || art[i]!=matte[i]))shape[i]=art[i];
                    if(!shape.Any(c=>c!=0))return;
                    bool tree=foot>0 && tile is not (54 or 527 or 877 or 878 or 884 or 885);
                    bool root=skull>=0?skull is 17 or 18:tile is 78 or 79;
                    int detail=Canopy[p]=Variant(HillPlant(shape,floor,root,!tree));
                    int type=tree?root?1:0:tile is 527 or 877 or 878 or 884 or 885?1:0;
                    int id=type==1?Variant(GroundPixels(floor.Tile),1):floor.Tile;
                    Output[p]=tree?floor with {Tile=id,Foot=foot,Terrain="wild:tree",Stamp=stamp,Under=floor.Tile,Crown=detail,Plant=skull>=0?23:floor.Plant,ClassicDark=skull>=0||floor.ClassicDark}:
                        floor with {Tile=id,Foot=0,Terrain="wild:plant",Under=floor.Tile,Detail=detail,Plant=type==1?9:tile==54?4:5};
                    return;
                }
                Output[p]=new(tile,foot,terrain,stamp,foot>0 && (_ground.Contains(t[p.Y,p.X]) || OpenSoil(t[p.Y,p.X]))?t[p.Y,p.X]:-1);
            }
            int Grass(int x,int y)
            {
                if(!_grass.Contains(52))return _base;
                int v=Noise(x,y);
                if(v<density*3 && Has(113))return 113;
                if(v<density*9 && Has(226))return 226;
                if(v<density*25 && Has(53))return 53;
                return 52;
            }
            if(Style=="Dirt path" || Style=="3 × 3 terrain")
            {
                var a=Style=="Dirt path"?new[,]{{158,159,380},{169,198,377},{173,165,172}}:_w._brush;
                string tag=string.Join(",",a.Cast<int>());
                var draw=new HashSet<PixelPoint>(cells);
                if(marks!=null)
                    foreach(var (k,m) in marks)
                    {
                        int u=k&65535,v=k>>16;
                        if(m.Terrain!=tag || (uint)v>=_height || (uint)u>=_width || t[v,u]!=m.Tile)continue;
                        var q=new PixelPoint(u,v);
                        if(_mask.Contains(q)||_mask.Contains(new(u-1,v))||_mask.Contains(new(u+1,v))||_mask.Contains(new(u,v-1))||_mask.Contains(new(u,v+1)))draw.Add(q);
                        cells.Add(q);
                    }
                foreach(var p in draw)
                {
                    int x=p.X,y=p.Y;
                    bool l=cells.Contains(new(x-1,y)),r=cells.Contains(new(x+1,y)),u=cells.Contains(new(x,y-1)),d=cells.Contains(new(x,y+1));
                    int col=!l&&r?0:l&&!r?2:1,row=!u&&d?0:u&&!d?2:1;
                    int tile=a[row,col];
                    if(Style=="Dirt path" && row==1 && col==1)
                    {
                        if(l&&r&&u&&d && !cells.Contains(new(x-1,y-1)) && Has(163))tile=163;
                        else if(l&&r&&u&&d && !cells.Contains(new(x+1,y-1)) && Has(511))tile=511;
                        else if(l&&r&&u&&d && !cells.Contains(new(x-1,y+1)) && Has(452))tile=452;
                        else if(l&&r&&u&&d && !cells.Contains(new(x+1,y+1)) && Has(164))tile=164;
                        else if(Noise(x,y)<density*10 && Has(171))tile=171;
                    }
                    Set(p,tile,-1,tag);
                }
                return;
            }
            foreach(var p in cells)
            {
                int x=p.X,y=p.Y;
                if(Style=="Local ground")Set(p,_local.Length>0 && Noise(x,y)<density*30?_local[Noise(x,y,2)%_local.Length]:_base);
                if(Style=="Meadow" || (Style=="Grove" && !_w.UpperPainting)) Set(p,Grass(x,y));
                if(Style=="Water only")Set(p,Noise(x,y)<density*12 && _water.Contains(740)?740:717);
                if(Style=="Tile pattern")
                {
                    var a=_w._brush; Set(p,a[(y-top)%a.GetLength(0),(x-left)%a.GetLength(1)]);
                }
            }
            var occupied=new HashSet<PixelPoint>();
            var planted=new bool[_height,_width];   // (what a new plant keeps its distance from: looked at around it only, a big field has thousands)
            if(!NativeBuild && marks!=null)
                foreach(var (key,m) in marks)
                {
                    var p=new PixelPoint(key&65535,key>>16);
                    if((uint)p.X<_width && (uint)p.Y<_height && m.Foot>0 && t[p.Y,p.X]==m.Tile &&
                        (protect || !cells.Contains(p)))planted[p.Y,p.X]=true;
                }
            bool PlantedNear(PixelPoint p,int w,int h,int gap)
            {
                for(int y=Math.Max(0,p.Y-gap);y<Math.Min(_height,p.Y+h+gap);y++)
                    for(int x=Math.Max(0,p.X-gap);x<Math.Min(_width,p.X+w+gap);x++)
                        if(planted[y,x])return true;
                return false;
            }
            void Scatter(List<int[,]> choices,int probability)
            {
                if(choices.Count==0)return;
                var spacing=!NativeBuild?new Spacing(this,protect?null:cells):null;
                var backdrops=choices.ToDictionary(a=>a,a=>StumpBackdrop(a));
                bool single=choices.Count==1 && _mask.Count==choices[0].Cast<int>().Count(t=>t>=0);
                foreach(var p in cells.OrderBy(q=>Noise(q.X,q.Y,33)))
                {
                    if(occupied.Contains(p) || !NativeBuild && !single && Noise(p.X,p.Y,4)>=probability)continue;
                    var a=choices[Noise(p.X,p.Y,17)%choices.Count];
                    var backdrop=backdrops[a];
                    int h=a.GetLength(0),w=a.GetLength(1);
                    int gap=(int)ScatterGap.Value;
                    if(!NativeBuild && PlantedNear(p,w,h,gap))continue;
                    if(!NativeBuild && !single && ScatterLayout.SelectedIndex==0 && Noise(p.X/7,p.Y/7,131)>6200 && Noise(p.X,p.Y,132)>1800)continue;
                    if(p.X+w>_width || p.Y+h>_height)continue;
                    bool fits=true;
                    for(int y=0;y<h && fits;y++)for(int x=0;x<w;x++)
                    {
                        var q=new PixelPoint(p.X+x,p.Y+y);
                        if(a[y,x]>=0 && (!cells.Contains(q)||occupied.Contains(q) ||
                            scatter && (_known.GetValueOrDefault(q)?.Rise??0)!=(_known.GetValueOrDefault(p)?.Rise??0))) { fits=false;break; }
                    }
                    if(!fits)continue;
                    // Do not cut a stamp in half when only a few cells have
                    // a nearer base. Keep entire trees off existing actors.
                    for(int y=0;y<h && fits;y++)for(int x=0;x<w;x++)
                    {
                        if(a[y,x]<0)continue;
                        var pos=new PixelPoint(p.X+x,p.Y+y);
                        if(_w.UpperPainting && (_w._events.Any(e=>e.X==pos.X && e.Y==pos.Y) ||
                            t[pos.Y,pos.X]>=0 && !_w.Raised(pos,t[pos.Y,pos.X]) &&
                            _w.UnderStamp(pos)!=t[pos.Y,pos.X])) {fits=false;break;}
                        if(_w.SortStamps && marks!=null && marks.TryGetValue((pos.Y<<16)|pos.X,out var prev) &&
                            prev.Tile==t[pos.Y,pos.X] && prev.Foot>p.Y+h){fits=false;break;}
                    }
                    if(!fits)continue;
                    bool stone=a[0,0]!=54;
                    if(spacing!=null)
                    {
                        for(int sy=0;sy<h && fits;sy++)for(int sx=0;sx<w;sx++)
                            if(a[sy,sx]>=0 && !spacing.CanPlace(new(p.X+sx,p.Y+sy),stone,a.Length>2)){fits=false;break;}
                        if(!fits)continue;
                    }
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++)planted[p.Y+y,p.X+x]=true;
                    string stamp=Guid.NewGuid().ToString("N");
                    for(int y=0;y<h;y++)for(int x=0;x<w;x++)if(a[y,x]>=0)
                    {
                        var q=new PixelPoint(p.X+x,p.Y+y); occupied.Add(q); spacing?.Accept(q,stone); Set(q,a[y,x],p.Y+h,stamp:stamp);BlendStumpCell(q,a[y,x],x,y,w,backdrop);
                    }
                }
            }
            if(Style=="Grove") { Scatter(_trees,(int)LargeDensity.Value*65); Scatter(_shrubs,(int)SmallDensity.Value*20); }
            else if(Style=="Bushes & rocks")Scatter(_shrubs,(int)SmallDensity.Value*36);
            else if(_objects.TryGetValue(Style,out var custom))Scatter(new(){custom},(int)(custom.Length>4?LargeDensity.Value:SmallDensity.Value)*60);
        }

        private void RoomStyles()
        {
            _styles.AddRange(new[]{"Pillared hall","Walled chamber","Columns","Pot clusters","Floor · Room surface","Furnish room"});
            foreach(var g in _w._decor.Groups.Where(_w.StampFitsRoom))
                if(_groups.TryAdd("Stamp · "+g.Name,g))_styles.Add("Stamp · "+g.Name);
            foreach(var p in _w._pieces.Where(p=>p.Here && p.Family==1 && p.Id is 0xc5 or 0xc6 or 0xc7 or 0xc8 or 0xc9 or 0xca or 0xd1 or 0xd2 or 0xd9 or 0xe0 or 0xe1 or 0xe2 or 0xe3))
            {
                _details.Add(p);_styles.Add($"Floor · {p.Name} {p.Id:X2}");
            }
            foreach(var p in _w._pieces.Where(p=>p.Here && p.Kind=="Decor & others" && p.W<=8 && p.H<=8 && p.W*p.H>1).Take(12))
            {
                _details.Add(p);_styles.Add($"Detail · {p.Name} {p.Family}-{p.Id:X2}");
            }
        }
        private List<Batch> PlanRoom()
        {
            var list=new List<Batch>();
            int l=_mask.Min(p=>p.X),r=_mask.Max(p=>p.X),t=_mask.Min(p=>p.Y),b=_mask.Max(p=>p.Y);
            int w=(r-l+1)&~1,h=(b-t+1)&~1;
            int density=(int)_density.Value;
            if(Style is "Walled chamber" or "Pillared hall")
            {
                Structural=true;
                if(w<12 || h<12)return list;
                var walls=new List<RoomObject>();
                RoomTemplates.Box(walls,l,t,l+w-4,t+h-4);
                if(Style=="Pillared hall" && w>=18 && h>=18)
                    foreach(int x in new[]{l+5,l+w-7}) foreach(int y in new[]{t+5,t+h-9})
                        walls.Add(RoomObjectBytes.Make(1,0x39,x,y));
                list.Add(new(t+h,walls.Select(o=>new Ent{O=o}).ToList()));
                return list;
            }
            var detailIndex=Material.SelectedIndex-(_styles.Count-_details.Count);
            var piece=detailIndex>=0?_details[detailIndex]:null;
            bool floor=Style.StartsWith("Floor ·");
            Structural=floor;
            _groups.TryGetValue(Style,out var group);
            if(floor)
            {
                // Greedily combine complete 4x4 blocks into native floor rectangles, up to 16x16.
                var used=new HashSet<PixelPoint>();
                bool Fits(int x,int y)
                {
                    if(x+3>r || y+3>b || used.Contains(new(x,y)))return false;
                    for(int j=0;j<4;j++)for(int i=0;i<4;i++)if(!_mask.Contains(new(x+i,y+j)))return false;
                    return true;
                }
                for(int y=t;y<=b;y+=4)for(int x=l;x<=r;x+=4)
                {
                    if(!Fits(x,y))continue;
                    int nx=1,ny=1;
                    while(nx<4 && Fits(x+nx*4,y))nx++;
                    while(ny<4 && Enumerable.Range(0,nx).All(i=>Fits(x+i*4,y+ny*4)))ny++;
                    for(int j=0;j<ny;j++)for(int i=0;i<nx;i++)used.Add(new(x+4*i,y+4*j));
                    list.Add(new(y+4*ny,new(){new Ent { O=RoomObjectBytes.Make(1,piece?.Id??0xdb,x,y,nx-1,ny-1) with { Look=piece?.Look } }}));
                }
                return list;
            }
            int pw=group?.Width ?? (floor?4:piece?.W??2),ph=group?.Height ?? (floor?4:piece?.H??(Style=="Columns"?4:2));
            int dx=pw+(floor?0:Style=="Columns"?4:1),dy=ph+(floor?0:Style=="Columns"?3:1);
            for(int y=t;y+ph-1<=b;y+=dy)for(int x=l;x+pw-1<=r;x+=dx)
            {
                if(!floor && Noise(x,y)>=density*100)continue;
                bool fits=true;
                for(int j=0;j<ph&&fits;j++)for(int i=0;i<pw;i++)if(!_mask.Contains(new(x+i,y+j))){fits=false;break;}
                if(!fits)continue;
                if(group!=null){ if(BatchAt(group,new(x,y)) is { } batch)list.Add(batch); continue; }
                int u=x-(floor?0:piece?.X0??0),v=y-(floor?0:piece?.Y0??0);
                int family=piece?.Family??(Style=="Columns"?1:3);
                if(u<0 || u>RoomObjectBytes.MaxX(family) || v<0 || v>63)continue;
                var o=RoomObjectBytes.Make(family,piece?.Id??(Style=="Columns"?0x39:0x2f),u,v,floor?0:piece?.Sx??0,floor?0:piece?.Sy??0);
                list.Add(new(y+ph,new(){new Ent{O=o with { Look=piece?.Look }}}));
            }
            return list;
        }
    }
}
