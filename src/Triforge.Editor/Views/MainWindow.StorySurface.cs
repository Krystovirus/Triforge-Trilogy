using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // A second camera on the project. Its position never affects the map editor.
    internal sealed class StorySurface : Control
    {
        private readonly MainWindow _owner;
        private readonly Action<int> _pick;
        private readonly Action<PixelPoint,List<MapEvent>> _tile;
        private readonly Action<string> _report;
        private readonly Action<int,PixelPoint> _place;
        private WriteableBitmap _art;
        private List<ScriptEvent> _events = new();
        internal List<MapEvent> Objects = new();
        private MapNode _node;
        private double _scale;
        private Point _offset;
        private Point? _press;
        private Point _origin;
        private int _pressed;
        private bool _panning, _dragging, _fit=true;
        private PixelPoint? _hover;
        private int _ghost;
        private bool _ready;
        private Rect? _roomBounds;
        private readonly Dictionary<int,Point> _pins=new();
        internal bool Creating;
        internal Task Pending = Task.CompletedTask;
        internal string Key => StoryAddress(_node);
        internal bool Ready => _ready;
        internal bool Writable => Ready && _owner.StoryWritable(_node);
        internal int Selected;
        internal GameEntry SelectedGame;
        internal async Task Highlight(GameEntry entry)
        {
            SelectedGame=entry;
            InvalidateVisual();
            if (entry?.Mark is not {} at) return;
            await Pending;
            if (SelectedGame!=entry || Key!=entry.Key || !Ready) return;
            var center=Center(at.X,at.Y);
            if (!new Rect(Bounds.Size).Contains(center)) Reveal(at.X,at.Y);
            InvalidateVisual();
        }
        internal bool Moving => _press!=null;

        internal StorySurface(MainWindow owner, Action<int> pick, Action<PixelPoint,List<MapEvent>> tile,
            Action<string> report, Action<int,PixelPoint> place)
        {
            _owner=owner; _pick=pick; _tile=tile; _report=report; _place=place;
            Name="StoryMapSurface";
            ClipToBounds=true;
            RenderOptions.SetBitmapInterpolationMode(this,BitmapInterpolationMode.None);
            SizeChanged+=(_,_)=>{ if (_fit) Fit(); };
            PointerWheelChanged+=(_,e)=>{ Zoom(Math.Pow(1.18,e.Delta.Y),e.GetPosition(this)); e.Handled=true; };
            PointerPressed+=(_,e)=>
            {
                var props=e.GetCurrentPoint(this).Properties;
                if (!Ready || (!props.IsLeftButtonPressed && !props.IsMiddleButtonPressed)) return;
                var pos=e.GetPosition(this);
                _pressed=props.IsMiddleButtonPressed || Creating ? 0 : PinAt(pos);
                _press=pos;
                _origin=_offset;
                _panning=props.IsMiddleButtonPressed || (_pressed==0 && !Creating);
                e.Pointer.Capture(this);
                e.Handled=true;
            };
            PointerMoved+=(_,e)=>
            {
                if (!Ready) return;
                var pos=e.GetPosition(this);
                if (_press is {} from)
                {
                    Vector delta=pos-from;
                    _dragging |= delta.Length>4;
                    if (_dragging && _panning)
                    {
                        _fit=false;
                        _offset=_origin+delta;
                        InvalidateVisual();
                        return;
                    }
                }
                Preview(pos,_dragging?_pressed:0);
            };
            PointerExited+=(_,_)=>{ if (_press==null) ClearPreview(); };
            PointerCaptureLost+=(_,_)=>Cancel();
            PointerReleased+=(_,e)=>
            {
                if (_press==null) return;
                var pos=e.GetPosition(this);
                int id=_pressed;
                bool drag=_dragging, pan=_panning;
                bool middle=e.InitialPressMouseButton==MouseButton.Middle;
                Cancel();
                e.Pointer.Capture(null);
                e.Handled=true;
                if (middle || (drag && pan)) return;
                if (!drag && id!=0) { _pick(id); return; }
                if (TileAt(pos) is not {} cell) return;
                if (Creating || drag && id!=0) Drop(id,cell);
                else _tile(cell,Objects.Where(o=>o.X==cell.X && o.Y==cell.Y).ToList());
            };
            DetachedFromVisualTree+=(_,_)=>{ _art?.Dispose(); _art=null; _ready=false; };
        }

        private void PositionPins()
        {
            // Keep close or co-located events separately selectable. A short leader
            // points back to the true tile, which never moves with the thumbnail.
            _pins.Clear();
            var area=new Rect(Bounds.Size);
            var occupied=new HashSet<(int,int)>();
            foreach (var ev in _events)
            {
                var at=Center(ev.X,ev.Y);
                if (!area.Contains(at)) continue;
                Point best=at;
                for (int step=0;step<=24;step++)
                {
                    double angle=(step-1)*Math.PI/4;
                    double r=step==0 ? 0 : 34*(1+(step-1)/8);
                    var p=at+new Vector(Math.Cos(angle)*r,Math.Sin(angle)*r);
                    if (p.X<15 || p.Y<15 || p.X>area.Width-15 || p.Y>area.Height-15) continue;
                    int x=(int)p.X/16,y=(int)p.Y/16;
                    if (occupied.Contains((x,y))) continue;
                    best=p;
                    for (int i=x-1;i<=x+1;i++)
                        for (int j=y-1;j<=y+1;j++) occupied.Add((i,j));
                    break;
                }
                _pins[ev.Id]=best;
            }
        }
        internal void ShowMap(MapNode node, int id)
        {
            Selected=id;
            if (_node==node) { InvalidateVisual(); return; }
            _node=node;
            _roomBounds=null;
            _ready=false;
            _art?.Dispose();
            _art=null;
            _events=_owner._book.Events.Where(e=>e.Map==Key).ToList();
            Objects.Clear();
            foreach (var ev in _events) _=_owner.PrepareStoryTile(ev,ev.Pages.FirstOrDefault(),this);
            Pending=Load(node,_owner._storyGeneration);
            InvalidateVisual();
        }

        private async Task Load(MapNode node,int generation)
        {
            bool Current() => generation==_owner._storyGeneration && node==_node;
            _report($"Drawing {node.Name}…");
            try
            {
                var image=await _owner.StoryPicture(StoryAddress(node));
                if (!Current()) return;
                if (image==null) { _report("Map artwork unavailable."); return; }
                _art=Bitmaps.From(image);
                Fit();
                var objects=await _owner.StoryObjects(node);
                if (!Current()) return;
                Objects=objects;
                if (node.Kind==MapKind.Room && _events.Count>0)
                {
                    var quadrants=_events.Select(e=>(e.X/16,e.Y/16))
                        .Concat(Objects.Select(o=>(o.X/16,o.Y/16))).Distinct().ToList();
                    if (quadrants.Count==1)
                    {
                        var (x,y)=quadrants[0];
                        _roomBounds=new Rect(x*256,y*256,256,256);
                        Fit();
                    }
                }
                _ready=true;
                Describe();
                InvalidateVisual();
            }
            catch (Exception ex) { if(Current()) _report($"Map preview unavailable · {ex.Message}"); }
        }

        internal void Describe()
        {
            if (Ready) _report($"{Key}   ·   {_events.Count} scripts   ·   {Objects.Count} map objects   ·   {(_art.PixelSize.Width/16)} × {_art.PixelSize.Height/16}");
        }
        internal void Fit()
        {
            if (_art==null || Bounds.Width<12 || Bounds.Height<12) return;
            _fit=true;
            var sz=_art.PixelSize;
            Rect box=_roomBounds??new Rect(0,0,sz.Width,sz.Height);
            _scale=Math.Min((Bounds.Width-10)/box.Width,(Bounds.Height-10)/box.Height);
            _offset=new Rect(Bounds.Size).Center-box.Center*_scale;
            InvalidateVisual();
        }
        internal void FitMap()
        {
            _roomBounds=null;
            Fit();
        }
        internal void Reveal(int x,int y)
        {
            if (!Ready) return;
            _fit=false;
            _scale=Math.Max(_scale,1.25);
            _offset+=new Rect(Bounds.Size).Center-Center(x,y);
            _hover=new PixelPoint(x,y);
            InvalidateVisual();
        }
        internal void Zoom(double factor,Point? cursor=null)
        {
            if (_scale<=0 || _art==null) return;
            _fit=false;
            var p=cursor ?? new Rect(Bounds.Size).Center;
            double next=Math.Clamp(_scale*factor,.004,6);
            _offset=p-(p-_offset)*(next/_scale);
            _scale=next;
            InvalidateVisual();
        }
        private Point At(double x,double y) => _offset+new Vector(16*x*_scale,16*y*_scale);
        internal Point Center(int x,int y) => At(x+.5,y+.5);
        internal PixelPoint? TileAt(Point pos)
        {
            if (!Ready || _scale<=0 || !new Rect(Bounds.Size).Contains(pos)) return null;
            var d=(pos-_offset)/_scale;
            return d.X<0 || d.Y<0 || d.X>=_art.PixelSize.Width || d.Y>=_art.PixelSize.Height
                ? null : new PixelPoint((int)(d.X/16),(int)(d.Y/16));
        }
        private int PinAt(Point pos)
        {
            PositionPins();
            return _pins.Where(pin=>((Vector)(pin.Value-pos)).Length<=16)
                .OrderBy(pin=>((Vector)(pin.Value-pos)).Length).Select(pin=>pin.Key).FirstOrDefault();
        }
        internal void Cancel()
        {
            _press=null; _dragging=false; _pressed=0;
            ClearPreview();
        }
        internal void ClearPreview()
        {
            _hover=null; _ghost=0;
            Describe();
            InvalidateVisual();
        }
        internal void Preview(Point pos,int id)
        {
            var cell=TileAt(pos);
            if (_hover==cell && _ghost==id) return;
            _hover=cell;
            _ghost=id;
            if (cell is {} c)
            {
                var names=Objects.Where(o=>o.X==c.X && o.Y==c.Y).Select(o=>o.Title);
                var pins=_events.Where(e=>e.X==c.X && e.Y==c.Y).Select(EventTitle);
                string what=id==0 ? string.Join(" · ",pins.Concat(names).Take(3)) :
                    id<0 || _owner.Script(id) is not {} ev || FixedScene(ev) ? "Fixed event · cannot relocate" : "Move "+EventTitle(ev);
                _report($"{Key}   ·   tile {c.X}, {c.Y}   {what}");
            }
            else Describe();
            InvalidateVisual();
        }
        internal void Drop(int id, PixelPoint tile)
        {
            if (!Writable) { _report("This map does not support event editing."); return; }
            if (id<0 || id>0 && (_owner.Script(id) is not {} ev || FixedScene(ev)))
            { _report("Original scenes and common events have fixed triggers. Place a new event and connect it."); return; }
            _place(id,tile);
        }

        public override void Render(DrawingContext dc)
        {
            var bounds=new Rect(Bounds.Size);
            dc.DrawRectangle(Ui.MapBack,null,bounds);
            if (_art==null || _scale<=0) return;
            var size=_art.PixelSize;
            dc.DrawImage(_art,new Rect(_offset,new Size(size.Width*_scale,size.Height*_scale)));
            if (_owner._showStoryObjects)
                foreach (var obj in Objects)
                {
                    var pos=At(obj.Px/16d,obj.Py/16d);
                    if (!bounds.Contains(pos)) continue;
                    var color=obj.Kind switch
                    {
                        EventKind.Sprite => Ui.Ok, EventKind.Chest or EventKind.Secret => Ui.Gold,
                        EventKind.Gate => Ui.Bad, _=> RouteInk
                    };
                    dc.DrawEllipse(color,new Pen(Ui.MapBack,1.5),pos,4,4);
                }
            if (_hover is {} tile && (Creating || _ghost!=0 || _press==null))
            {
                var rect=new Rect(At(tile.X,tile.Y),new Size(16*_scale,16*_scale));
                dc.DrawRectangle(Ui.Brush("#55ffd485"),new Pen(Ui.Gold,2),rect);
            }
            PositionPins();
            foreach (var pin in _events)
            {
                var at=Center(pin.X,pin.Y);
                if (!_pins.TryGetValue(pin.Id,out var pos) || at==pos) continue;
                dc.DrawLine(new Pen(Ui.MapBack,3),pos,at);
                dc.DrawLine(new Pen(Ui.Gold,1.4),pos,at);
                dc.DrawEllipse(Ui.Gold,new Pen(Ui.MapBack,1),at,3,3);
            }
            foreach (var pin in _events.OrderBy(e=>e.Id==Selected))
            {
                if (!_pins.TryGetValue(pin.Id,out var center)) continue;
                var box=new Rect(center.X-14,center.Y-14,28,28);
                dc.DrawRectangle(Ui.MapBack,new Pen(pin.Id==Selected?Ui.Gold:Ui.Cream,pin.Id==Selected?3:1),box,5,5);
                _owner.DrawStoryTile(dc,box.Deflate(2),pin.Pages.FirstOrDefault(),false,source:pin);
            }
            if (SelectedGame is { Mark:{} mark } entry && entry.Key==Key)
            {
                var center=At(mark.Px/16d,mark.Py/16d);
                dc.DrawEllipse(null,new Pen(Ui.MapBack,5),center,13,13);
                dc.DrawEllipse(null,new Pen(Ui.Gold,3),center,13,13);
            }
            if (_hover is {} c && _ghost>0 && _owner.Script(_ghost) is {} moving && !FixedScene(moving))
            {
                var pos=Center(c.X,c.Y);
                _owner.DrawStoryTile(dc,new Rect(pos.X-14,pos.Y-36,28,28),moving.Pages.FirstOrDefault(),false,source:moving);
            }
        }
    }
}
