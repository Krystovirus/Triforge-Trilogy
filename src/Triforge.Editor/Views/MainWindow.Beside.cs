using Triforge.Api;
using Canvas = Avalonia.Controls.Canvas;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;
using Triforge.Modding;

namespace Triforge.Editor.Views;

/// <summary>
/// The areas beside the one open (the plan's phase 4): a strip of each, faded, along the map's edges, as the game draws
/// them (with their changes); a click on one goes there; the pencil paints on it (the tiles go into that area: one step
/// to undo), so a path or a river is drawn across the edge. Shown or hidden with the view's "Areas beside" (N).
/// </summary>
public sealed partial class MainWindow
{
    private const int kBeside = 64;   // the strip's depth, map pixels (4 tiles)
    private readonly Canvas _besideLayer = new() { IsHitTestVisible = true };
    private bool _showBeside;
    private enum NeighborView { Off, Edges, Full }
    private NeighborView _neighborView=NeighborView.Off;
    private bool _neighborUpdating;
    private readonly List<WeakReference<ComboBox>> _neighborPickers=new();
    private readonly Dictionary<int,(MapPicture Map,int UpperHash,Picture Picture)> _besideRendered=new();

    private int _besideRequest;
    private int _besideSource=-1;
    private bool _besidePadHooked;
    private Strip _besidePadStroke;
    private Point? _besidePadPan;

    private sealed record Strip(int Area, PixelRect At, PixelRect From, Image Img);
    private readonly List<Strip> _strips = new();

    // the neighbour's strokes: the area painted, its tiles before, the last cell
    private int _besideArea = -1;
    private int[,] _besideBefore;
    private PixelPoint _besideLast;
    private int[,] _besideBrush;
    private string BesideName(int key) => IsFieldKey(key) ? _project.Map(key - FieldBase)?.Name ?? "Project map" : MapCatalog.AreaName(key);

    /// <summary>Each side's areas beside the open one: their part along its edge (the area, where it is on our map, where in its own).</summary>
    private List<(int Area, PixelRect At, PixelRect From)> BesideParts()
    {
        var l = new List<(int, PixelRect, PixelRect)>();
        if (_open?.Kind == MapKind.Field && _project.Map(_open.Id) is { } field)
        {
            for (int side = 0; side < 4; side++)
            {
                var other = MapBeside(field.Id, side); if (other == null) continue;
                int w = Math.Min(field.Width, other.Width) * 16, h = Math.Min(field.Height, other.Height) * 16;
                int depth = Math.Min(kBeside, (side < 2 ? other.Height : other.Width) * 16);
                var (at, from) = side switch
                {
                    0 => (new PixelRect(0, -depth, w, depth), new PixelRect(0, other.Height * 16 - depth, w, depth)),
                    1 => (new PixelRect(0, field.Height * 16, w, depth), new PixelRect(0, 0, w, depth)),
                    2 => (new PixelRect(-depth, 0, depth, h), new PixelRect(other.Width * 16 - depth, 0, depth, h)),
                    _ => (new PixelRect(field.Width * 16, 0, depth, h), new PixelRect(0, 0, depth, h)),
                };
                l.Add((FieldKey(other.Id), at, from));
            }
            return l;
        }
        if (_open?.Kind != MapKind.Area || _open.Id >= 0x80) return l;
        int a = _open.Id, world = a & 0x40, head = a & 0x3f;
        int s = MapCatalog.IsLarge(a) ? 2 : 1, col = head & 7, row = head >> 3;
        var heads = Triforge.ZeldaGame.OwLayout.Make(x => (byte)_tables.Layout.Get("kOverworldMapIsSmall", x | world));
        int E = kBeside;
        for (int side = 0; side < 4; side++)
            for (int i = 0; i < s; i++)
            {
                int c = side switch { 0 or 1 => col + i, 2 => col - 1, _ => col + s };
                int r = side switch { 0 => row - 1, 1 => row + s, _ => row + i };
                if (c < 0 || c > 7 || r < 0 || r > 7) continue;
                int h = heads[r * 8 + c];
                int hc = h & 7, hr = h >> 3;
                int fx = (c - hc) * 512, fy = (r - hr) * 512;   // that screen in the neighbour's picture
                var (at, from) = side switch
                {
                    0 => (new PixelRect(i * 512, -E, 512, E), new PixelRect(fx, fy + 512 - E, 512, E)),
                    1 => (new PixelRect(i * 512, s * 512, 512, E), new PixelRect(fx, fy, 512, E)),
                    2 => (new PixelRect(-E, i * 512, E, 512), new PixelRect(fx + 512 - E, fy, E, 512)),
                    _ => (new PixelRect(s * 512, i * 512, E, 512), new PixelRect(fx, fy, E, 512)),
                };
                l.Add((h | world, at, from));
            }
        return l;
    }

    // Full view follows the project's explicit adjacency grid, and the native world's screen heads.
    // Adjacent large native areas appear once at their actual size, not as stretched duplicate strips.
    private List<(int Area,PixelRect At,PixelRect From)> FullBesideParts()
    {
        var result=new List<(int Area,PixelRect At,PixelRect From)>();
        if(_open?.Kind==MapKind.Field && _project.Map(_open.Id) is {} field)
        {
            var grid=OpenBorders.Addresses(_project,_book);
            if(!grid.TryGetValue(field.Id,out var here))return result;
            foreach(var(id,address) in grid.OrderBy(pair=>Math.Abs(pair.Value.Column-here.Column)+Math.Abs(pair.Value.Row-here.Row)))
            {
                int dx=address.Column-here.Column,dy=address.Row-here.Row;
                if(id==field.Id||address.Group!=here.Group||Math.Abs(dx)>1||Math.Abs(dy)>1||_project.Map(id) is not {} other)continue;
                int w=other.Width*16,h=other.Height*16;
                var rect=new PixelRect(dx<0?-w:dx>0?field.Width*16:0,dy<0?-h:dy>0?field.Height*16:0,w,h);
                // Unequal-sized fields align with their shared edge; a diagonal is not drawn over
                // a cardinal map which extends into its space.
                if(result.Any(x=>x.At.X<rect.Right&&x.At.Right>rect.X&&x.At.Y<rect.Bottom&&x.At.Bottom>rect.Y))continue;
                result.Add((FieldKey(id),rect,new PixelRect(0,0,w,h)));
            }
            return result;
        }
        if(_open?.Kind!=MapKind.Area||_open.Id>=0x80)return result;
        int a=_open.Id,world=a&0x40,head=a&0x3f,col=head&7,row=head>>3,size=MapCatalog.IsLarge(a)?2:1;
        var heads=Triforge.ZeldaGame.OwLayout.Make(x=>(byte)_tables.Layout.Get("kOverworldMapIsSmall",x|world));
        var seen=new HashSet<int>{head};
        for(int y=Math.Max(0,row-1);y<=Math.Min(7,row+size);y++)for(int x=Math.Max(0,col-1);x<=Math.Min(7,col+size);x++)
        {
            int h=heads[y*8+x];if(!seen.Add(h))continue;
            int area=h|world,d=MapCatalog.IsLarge(area)?1024:512;
            result.Add((area,new PixelRect(((h&7)-col)*512,((h>>3)-row)*512,d,d),new PixelRect(0,0,d,d)));
        }
        return result;
    }
    private List<(int Area,PixelRect At,PixelRect From)> VisibleBesideParts()=>!_showBeside?new():_neighborView==NeighborView.Full?FullBesideParts():BesideParts();
    private (int Left,int Top,int Right,int Bottom) BesideMargins()
    {
        var parts=VisibleBesideParts();if(parts.Count==0||_map.Bitmap==null)return (0,0,0,0);
        return (Math.Max(0,-parts.Min(p=>p.At.X)),Math.Max(0,-parts.Min(p=>p.At.Y)),
            Math.Max(0,parts.Max(p=>p.At.Right)-_map.Bitmap.PixelSize.Width),Math.Max(0,parts.Max(p=>p.At.Bottom)-_map.Bitmap.PixelSize.Height));
    }
    private bool FullNeighborView=>_showBeside&&_neighborView==NeighborView.Full&&OpenPaints;
    private ComboBox NeighborViewPicker()
    {
        var picker=new ComboBox{Name="NeighborMapView",ItemsSource=new[]{"Neighbors: off","Neighbors: edges","Neighbors: full maps"},SelectedIndex=(int)_neighborView,MinWidth=145};
        _neighborPickers.Add(new(picker));
        ToolTip.SetTip(picker,"Show neighboring maps around the active map at their actual sizes. Full fits the entire local area; N toggles the view. Right-click a neighbor for actions.");
        picker.SelectionChanged+=(_,_)=>{if(!_neighborUpdating&&picker.SelectedIndex>=0)SetNeighborMode((NeighborView)picker.SelectedIndex);};
        return picker;
    }

    /// <summary>Neighbors rendered on the active map's coordinate system, with an asynchronous render fence.</summary>
    private async void ShowBeside()
    {
        if(FullNeighborView&&OpenPaints&&_besideSource!=OpenKey)
        {
            _besideSource=OpenKey; // the tree opens with its neighborhood in view, not scrolled into an unrelated neighbor
            FitMap();return;
        }
        if(OpenPaints)_besideSource=OpenKey;else _besideSource=-1;
        InstallNeighborPadGestures();
        int request=++_besideRequest;
        var parts=VisibleBesideParts();
        foreach(var strip in _strips)(strip.Img.Source as IDisposable)?.Dispose();
        _besideLayer.Children.Clear();_strips.Clear();
        PadForBeside(parts.Count>0);
        foreach(int area in _besideRendered.Keys.Where(k=>!parts.Any(p=>p.Area==k)).ToArray())_besideRendered.Remove(area);
        if(parts.Count==0)return;
        double z=_map.Scale;
        bool full=FullNeighborView;
        foreach(var(area,at,from) in parts)
        {
            var img=new Image{Name="NeighborMapImage",Tag=area,Width=at.Width*z,Height=at.Height*z,Opacity=full?.86:.42,Stretch=Stretch.Fill,Cursor=new Cursor(StandardCursorType.Hand)};
            RenderOptions.SetBitmapInterpolationMode(img,BitmapInterpolationMode.None);
            Canvas.SetLeft(img,at.X*z);Canvas.SetTop(img,at.Y*z);
            var strip=new Strip(area,at,from,img);
            ToolTip.SetTip(img,$"{BesideName(area)}: Select: click to open; Pencil: click to paint; right-click for linked places and map actions");
            img.PointerEntered+=(_,_)=>img.Opacity=full?1:.7;
            img.PointerExited+=(_,_)=>img.Opacity=full?.86:.42;
            Point? pan=null;
            img.PointerPressed+=(_,e)=>
            {
                var point=e.GetCurrentPoint(img);e.Handled=true;
                if(point.Properties.PointerUpdateKind==PointerUpdateKind.RightButtonPressed){BesideMenu(strip,point.Position);return;}
                if(point.Properties.PointerUpdateKind==PointerUpdateKind.MiddleButtonPressed||_space&&point.Properties.IsLeftButtonPressed){pan=e.GetPosition(_mapScroll);e.Pointer.Capture(img);return;}
                if(point.Properties.PointerUpdateKind!=PointerUpdateKind.LeftButtonPressed)return;
                BesidePressed(strip,point.Position);
                if(_besideArea==strip.Area)e.Pointer.Capture(img);
            };
            img.PointerMoved+=(_,e)=>{if(pan is {} p){var next=e.GetPosition(_mapScroll);_mapScroll.Offset+=p-next;pan=next;}else if(_besideArea==strip.Area)BesidePaint(strip,e.GetPosition(img));};
            img.PointerReleased+=(_,e)=>{pan=null;e.Pointer.Capture(null);BesideEnd();};
            img.PointerCaptureLost+=(_,_)=>{pan=null;BesideEnd();};
            img.PointerWheelChanged+=(_,e)=>{var p=e.GetPosition(img);StepZoom(e.Delta.Y>0?1:-1,new Point(at.X*z+p.X,at.Y*z+p.Y));e.Handled=true;};
            _besideLayer.Children.Add(img);_strips.Add(strip);
        }
        // The open map is always the editable map, even while its whole neighborhood is shown.
        if(_map.Bitmap!=null)
        {
            var edge=new Avalonia.Controls.Shapes.Rectangle{Width=_map.Bitmap.PixelSize.Width*z+2,Height=_map.Bitmap.PixelSize.Height*z+2,
                Stroke=Ui.Gold,StrokeThickness=full?2:1,StrokeDashArray=full?null:new Avalonia.Collections.AvaloniaList<double>{4,3},IsHitTestVisible=false};
            Canvas.SetLeft(edge,-1);Canvas.SetTop(edge,-1);_besideLayer.Children.Add(edge);
        }
        foreach(var g in _strips.GroupBy(x=>(x.Area,Side:full?-1:SideOf(x.At))))
        {
            var first=g.First().At;int len=g.Sum(x=>Math.Max(x.At.Width,x.At.Height));
            var name=new Border{Background=new SolidColorBrush(Color.FromArgb(225,29,18,25)),CornerRadius=new CornerRadius(5),Padding=new Thickness(7,2),IsHitTestVisible=false,
                Child=new TextBlock{Text=(g.Key.Side switch {0=>"↑ ",1=>"↓ ",2=>"← ",3=>"→ ",_=>""})+BesideName(g.Key.Area),FontSize=11.5,Foreground=Brushes.White,TextTrimming=TextTrimming.CharacterEllipsis,MaxWidth=Math.Max(45,first.Width*z-20)}};
            bool across=g.Key.Side<2;
            double cx=full?(first.X+first.Width/2.0)*z:(first.X+(across?len/2.0:kBeside/2.0))*z;
            double cy=full?first.Y*z+15:(first.Y+(across?kBeside/2.0:len/2.0))*z;
            name.Measure(Size.Infinity);Canvas.SetLeft(name,cx-name.DesiredSize.Width/2);Canvas.SetTop(name,cy-name.DesiredSize.Height/2);
            if(full||across||kBeside*z>=name.DesiredSize.Width+8)_besideLayer.Children.Add(name);
        }
        foreach(var area in parts.Select(p=>p.Area).Distinct())
        {
            Picture pic;
            try
            {
                var mp=await BesidePicture(area);
                if(request!=_besideRequest)return;
                pic=full?await BesideComposite(area,mp):mp.Picture;
            }
            catch{continue;}
            if(request!=_besideRequest)return;
            foreach(var st in _strips.Where(x=>x.Area==area))
                if(st.From.Right<=pic.Width&&st.From.Bottom<=pic.Height)st.Img.Source=Bitmaps.Crop(pic,st.From.X,st.From.Y,st.From.Width,st.From.Height);
        }
    }

    // Canvas children extend past the active PixelGrid's measured rectangle. Avalonia versions
    // may clip hit testing there even though the art renders outside that rectangle. Route
    // otherwise-unhandled input in the padded scroll content to its actual neighbor coordinates.
    private void InstallNeighborPadGestures()
    {
        if(_besidePadHooked||_mapPad==null)return;
        _besidePadHooked=true;_mapPad.Background??=Brushes.Transparent;
        (Strip Strip,Point Local) At(PointerEventArgs e)
        {
            var p=e.GetPosition(_map);double z=_map.Scale;
            var cell=new PixelPoint((int)Math.Floor(p.X/z),(int)Math.Floor(p.Y/z));
            var st=_strips.FirstOrDefault(x=>x.At.Contains(cell));
            return (st,st==null?default:new Point(p.X-st.At.X*z,p.Y-st.At.Y*z));
        }
        _mapPad.PointerPressed+=(_,e)=>
        {
            if(e.Handled)return;var (st,p)=At(e);if(st==null)return;
            var props=e.GetCurrentPoint(_mapPad).Properties;
            if(props.PointerUpdateKind==PointerUpdateKind.RightButtonPressed){BesideMenu(st,p);e.Handled=true;return;}
            if(props.PointerUpdateKind==PointerUpdateKind.MiddleButtonPressed||_space&&props.IsLeftButtonPressed){_besidePadPan=e.GetPosition(_mapScroll);e.Pointer.Capture(_mapPad);e.Handled=true;return;}
            if(props.PointerUpdateKind!=PointerUpdateKind.LeftButtonPressed)return;
            BesidePressed(st,p);if(_besideArea==st.Area){_besidePadStroke=st;e.Pointer.Capture(_mapPad);}e.Handled=true;
        };
        _mapPad.PointerMoved+=(_,e)=>
        {
            if(_besidePadPan is {} old){var next=e.GetPosition(_mapScroll);_mapScroll.Offset+=old-next;_besidePadPan=next;e.Handled=true;}
            else if(_besidePadStroke is {} st){var p=e.GetPosition(_map);BesidePaint(st,new Point(p.X-st.At.X*_map.Scale,p.Y-st.At.Y*_map.Scale));e.Handled=true;}
        };
        _mapPad.PointerReleased+=(_,e)=>{if(_besidePadPan!=null||_besidePadStroke!=null){_besidePadPan=null;_besidePadStroke=null;e.Pointer.Capture(null);BesideEnd();e.Handled=true;}};
        _mapPad.PointerCaptureLost+=(_,_)=>{if(_besidePadPan!=null||_besidePadStroke!=null){_besidePadPan=null;_besidePadStroke=null;BesideEnd();}};
        _mapPad.PointerWheelChanged+=(_,e)=>{if(e.Handled)return;var (st,p)=At(e);if(st!=null){StepZoom(e.Delta.Y>0?1:-1,new Point(st.At.X*_map.Scale+p.X,st.At.Y*_map.Scale+p.Y));e.Handled=true;}};
    }

    // Full maps include their upper art as well; do not alter the lower MapPicture cache.
    private async Task<Picture> BesideComposite(int area,MapPicture map)
    {
        var u=UpperOf(area);var hash=new HashCode();bool any=false;
        foreach(int tile in u){hash.Add(tile);if(tile>=0)any=true;}
        if(!any)return map.Picture;
        int look=IsFieldKey(area)?_project.Map(area-FieldBase).Look:area,upperHash=hash.ToHashCode();
        if(_besideRendered.TryGetValue(area,out var cached)&&cached.Map==map&&cached.UpperHash==upperHash)return cached.Picture;
        var snapshot=(int[,])u.Clone();var art=await GameEngine.UpperTiles(look,snapshot.Cast<int>());
        var own=IsFieldKey(area)?OwnOf(area-FieldBase):null;
        var picture=new Picture(map.Picture.Width,map.Picture.Height);Array.Copy(map.Picture.Bgra,picture.Bgra,picture.Bgra.Length);
        for(int y=0;y<snapshot.GetLength(0);y++)for(int x=0;x<snapshot.GetLength(1);x++)
        {
            int id=snapshot[y,x];if(id<0)continue;
            uint[] px=art.GetValueOrDefault(id);if(px==null&&id>=BookMap.OwnBase&&id<BookMap.KeptBase&&own?.Pictures is {} images&&id-BookMap.OwnBase<images.Count)px=images[id-BookMap.OwnBase];
            if(px==null||px.Length<256)continue;
            for(int i=0;i<256;i++)if(px[i]>>24>=128){int b=((y*16+i/16)*picture.Width+x*16+i%16)*4;if(b+3>=picture.Bgra.Length)continue;picture.Bgra[b]=(byte)(px[i]>>16);picture.Bgra[b+1]=(byte)(px[i]>>8);picture.Bgra[b+2]=(byte)px[i];picture.Bgra[b+3]=255;}
        }
        _besideRendered[area]=(map,upperHash,picture);return picture;
    }

    // an area's picture as it is now (its changes)
    private async Task<MapPicture> BesidePicture(int area)
    {
        // A cached thumbnail does not guarantee editable tiles (same rule as Open).
        if (!_work.TryGetValue(area, out var tiles)) _work[area] = tiles = LoadTiles(area);
        if (_drawn.TryGetValue(DrawnKey(area), out var mp)) return mp;
        mp = IsFieldKey(area) ? await GameEngine.Area(_project.Map(area - FieldBase).Look, (int[,])tiles.Clone(), OwnOf(area - FieldBase)) :
            await GameEngine.Area(area, (int[,])tiles.Clone());
        _drawn[DrawnKey(area)] = mp;
        return mp;
    }

    // room around the map for the strips (the room's layers panel keeps its own)
    private void PadForBeside(bool on)
    {
        if (_mapPad == null) return;
        var (l,t,r,b)=on&&!InRoomObjects?BesideMargins():(0,0,0,0);
        double z=_map.Scale;
        _mapPad.Padding=new Thickness(24+l*z,24+t*z,24+r*z,24+b*z);
    }

    // a press: the pencil paints on the neighbour, else it is opened
    private void BesidePressed(Strip st, Point p)
    {
        if (_tool == PaintTool.Pencil && _brush != null && _placing == null && CanPaint && !UpperPainting && Shapes == null && !EventsOn && !_after && !_typesView && !_mirrorView && !_clipboardApplying && _gate.CurrentCount > 0)
        {
            if (!_work.ContainsKey(st.Area)) return;
            try { _besideBrush = BrushForMap(st.Area); }
            catch (InvalidOperationException e) { _state.Text = e.Message; return; }
            _besideArea = st.Area;
            _besideBefore = (int[,])_work[st.Area].Clone();
            _besideLast = new PixelPoint(-1, -1);
            BesidePaint(st, p);
            return;
        }
        _=OpenNeighborAt(st.Area,NeighborCell(st,p));
    }

    private PixelPoint NeighborCell(Strip st,Point p)=>new((st.From.X+(int)(p.X/_map.Scale))/16,(st.From.Y+(int)(p.Y/_map.Scale))/16);

    private async Task OpenNeighborAt(int area,PixelPoint tile)
    {
        if(Shapes is { Inline:true } draft&&draft.NeedsReview)
        { _state.Text="Apply or discard the current preview before changing maps.";return; }
        if(PaintingOnMap||_painting||_picking||_gate.CurrentCount==0||_open==null||_clipboardApplying)return;
        var key=DrawnKey(area);
        if(Find(Maps,key.Item1,key.Item2) is not {} node)return;
        _travelBack.Push((_open,_mapScroll.Offset));
        _besideSource=area; // a click retains its current magnification and focuses the clicked position
        await Open(node);if(_open!=node)return;
        _mapScroll.UpdateLayout();
        if(_map.TranslatePoint(new Point((tile.X+.5)*16*_map.Scale,(tile.Y+.5)*16*_map.Scale),_mapScroll) is {} pt)
            _mapScroll.Offset+=new Vector(pt.X-_mapScroll.Viewport.Width/2,pt.Y-_mapScroll.Viewport.Height/2);
        _state.Text=$"{BesideName(area)} at {tile.X}, {tile.Y}";
    }
    private async void BesideMenu(Strip st,Point p)
    {
        int request=_besideRequest;var tile=NeighborCell(st,p);var items=new List<Control>();
        var open=new MenuItem{Header=$"Open {BesideName(st.Area)} here ({tile.X}, {tile.Y})"};
        open.Click+=(_,_)=>_=OpenNeighborAt(st.Area,tile);items.Add(open);
        try{items.AddRange(await NeighborInteriorContext(st.Area,tile));}catch{ /* ordinary navigation remains available */ }
        if(request!=_besideRequest||!_strips.Contains(st))return;
        var fit=new MenuItem{Header="Fit full neighborhood"};fit.Click+=(_,_)=>{SetNeighborMode(NeighborView.Full);FitMap();};items.Add(fit);
        var menu=new ContextMenu{ItemsSource=items};menu.Open(st.Img);
    }

    /// <summary>The area beside the one open on a side (its strip's: the middle one of a long side), else null.</summary>
    private MapNode AreaBeside(int side)
    {
        var on = BesideParts().Where(x => SideOf(x.At) == side).ToList();
        if (on.Count == 0) return null;
        var key = DrawnKey(on[on.Count / 2].Area);
        return Find(Maps, key.Item1, key.Item2);
    }

    // which side of the map a strip is on: 0 top, 1 bottom, 2 left, 3 right
    private int SideOf(PixelRect at) => at.Y < 0 ? 0 : at.X < 0 ? 2 : at.X >= _map.Columns * 16 ? 3 : 1;

    // the brush put on the neighbour's tile under the pointer
    private void BesidePaint(Strip st, Point p)
    {
        if (_besideArea != st.Area || !_work.TryGetValue(st.Area, out var t)) return;
        double z = _map.Scale;
        if(p.X<0||p.Y<0||p.X>=st.At.Width*z||p.Y>=st.At.Height*z)return;
        int x = (st.From.X + (int)(p.X / z)) / 16, y = (st.From.Y + (int)(p.Y / z)) / 16;
        if (x < 0 || y < 0 || x >= t.GetLength(1) || y >= t.GetLength(0) || new PixelPoint(x, y) == _besideLast) return;
        _besideLast = new PixelPoint(x, y);
        bool changed = false;
        for (int by = 0; by < _besideBrush.GetLength(0); by++)
            for (int bx = 0; bx < _besideBrush.GetLength(1); bx++)
            {
                int tx = x + bx, ty = y + by, v = _besideBrush[by, bx];
                if (v < 0 || tx >= t.GetLength(1) || ty >= t.GetLength(0) || t[ty, tx] == v) continue;
                t[ty, tx] = v;
                changed = true;
            }
        if (!changed) return;
        _drawn.Remove(DrawnKey(st.Area));
        BesideLive(st.Area);
    }

    // the neighbour as it is being painted: drawn again as often as the game can, never kept (the stroke's end draws the one kept)
    private bool _besideDrawing, _besideAgain;
    private async void BesideLive(int area)
    {
        if (_besideDrawing) { _besideAgain = true; return; }
        _besideDrawing = true;
        try
        {
            do
            {
                _besideAgain = false;
                int request = _besideRequest;
                var tiles = (int[,])_work[area].Clone();
                var mp = IsFieldKey(area) ? await GameEngine.Area(_project.Map(area - FieldBase).Look, tiles, OwnOf(area - FieldBase)) : await GameEngine.Area(area, tiles);
                if (request != _besideRequest || _besideArea != area) return;
                var pic = FullNeighborView ? await BesideComposite(area, mp) : mp.Picture;
                if (request != _besideRequest || _besideArea != area) return;
                foreach (var st in _strips.Where(x => x.Area == area && x.From.Right <= pic.Width && x.From.Bottom <= pic.Height))
                {
                    var old = st.Img.Source;
                    st.Img.Source = Bitmaps.Crop(pic, st.From.X, st.From.Y, st.From.Width, st.From.Height);
                    (old as IDisposable)?.Dispose();
                }
                await Task.Delay(30);
            }
            while (_besideAgain && _besideArea == area);
        }
        catch { /* the stroke's end draws it, and says what is wrong */ }
        finally { _besideDrawing = false; }
    }

    // the neighbour's stroke kept: its tiles into the game data's maps, one step to undo
    private void BesideEnd()
    {
        int area = _besideArea;
        _besideArea = -1;
        if (area < 0 || !_work.TryGetValue(area, out var after) || Same(_besideBefore, after)) return;
        try { StoreTiles(area, after); }
        catch (TableFullException e)
        {
            _work[area] = _besideBefore;
            StoreTiles(area, _besideBefore);
            _drawn.Remove(DrawnKey(area));
            ShowBeside();
            _state.Text = e.Message;
            return;
        }
        // (the step's place: the area open, where the strip shows it; the area painted marked changed)
        var step = Begin("Paint " + BesideName(area) + " (beside)", Array.Empty<string>(), session: false);
        step.Maps.Add(DrawnKey(area));
        step.Before[$"tiles:{area}"] = _besideBefore;
        step.After[$"tiles:{area}"] = (int[,])after.Clone();
        Push(step);
        Changed();
        ShowBeside();
        _state.Text = $"Painted on {BesideName(area)} (beside). Undo: Ctrl+Z.";
    }

    private void SetBesideView(bool on)
    {
        SetNeighborMode(on?NeighborView.Full:NeighborView.Off);
    }
    private void SetNeighborMode(NeighborView mode,bool fit=true)
    {
        if(mode==_neighborView)return;
        _neighborView=mode;_showBeside=mode!=NeighborView.Off;
        _besideSource=OpenPaints?OpenKey:-1;
        _neighborUpdating=true;
        foreach(var weak in _neighborPickers.ToArray())if(weak.TryGetTarget(out var picker))picker.SelectedIndex=(int)mode;else _neighborPickers.Remove(weak);
        _neighborUpdating=false;
        ShowLayers();ShowEdges();
        if(fit&&OpenPaints)FitMap();else ShowBeside();
        _state.Text=mode switch{NeighborView.Full=>"Full neighboring maps: zoom, pan, paint or right-click to open a destination.",NeighborView.Edges=>"Neighboring edges: click to open or use the pencil to continue a path.",_=>"Neighbors hidden (N shows full maps)."};
    }

    // ---- the self test's hands
    internal int BesideStrips => _strips.Count(s => s.Img.Source != null);
    internal List<(int Area, PixelRect At)> BesideList => _strips.Select(s => (s.Area, s.At)).ToList();
    internal void TestBesidePaint(int area, int mapX, int mapY)
    {
        var st = _strips.First(s => s.Area == area && s.At.Contains(new PixelPoint(mapX, mapY)));
        var p = new Point((mapX - st.At.X) * _map.Scale, (mapY - st.At.Y) * _map.Scale);
        BesidePressed(st, p);
        BesideEnd();
    }
    internal void TestBesideClick(int area) { var st = _strips.First(s => s.Area == area); var t = _tool; SetTool(PaintTool.Select); BesidePressed(st, new Point(4, 4)); SetTool(t); }
    internal void TestBesideView(bool on) => SetNeighborMode(on?NeighborView.Edges:NeighborView.Off,false);
    internal void TestFullBesideView()=>SetNeighborMode(NeighborView.Full);
    internal (int Left,int Top,int Right,int Bottom) TestNeighborMargins=>BesideMargins();
    internal Task TestOpenNeighborAt(int area,PixelPoint tile)=>OpenNeighborAt(area,tile);
    internal int[,] TestTiles(int area) => _work.TryGetValue(area, out var t) ? t : _maps.Tiles(area, MapCatalog.IsLarge(area));
}
