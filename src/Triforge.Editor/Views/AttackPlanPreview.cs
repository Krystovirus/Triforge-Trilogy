using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

internal sealed class AttackPlanPreview : Control
{
    internal EnemyAttackSimulation Simulation { get; private set; }
    internal bool Playing { get; set; }
    internal bool MovingTarget { get; set; }
    /// <summary>What the enemy has left of its full health, in percent.</summary>
    internal double Health { get; set; } = 100;
    internal int TargetMotion { get; set; }
    internal int ActorType { get; set; } = (int)SpriteId.GreenSwordSoldier;
    internal int[] ActorColors { get; set; }
    private Dictionary<Facing,SpriteFrame[]> _actorFrames;
    private List<LinkPose> _linkPoses;
    private Facing _facing=Facing.Down, _targetFacing=Facing.Left;
    private double _targetX=96,_targetY=30;
    private readonly Dictionary<int,SpriteFrame> _nativeShots=new();
    private readonly HashSet<int> _requestedShots=new();
    private readonly Dictionary<SpriteFrame,uint[]> _framePixels=new();
    private uint[] PixelsOf(SpriteFrame f) => _framePixels.TryGetValue(f,out var p)?p:_framePixels[f]=f.Image.GetPixels();
    internal int NativePicturesAvailable => _nativeShots.Count;
    internal bool ActorPictureAvailable => _actorFrames?.Values.Any(f=>f.Length>0)==true;
    private async void LoadActorArt()
    {
        if (_actorFrames!=null) return;
        try
        {
            _actorFrames=await GameEngine.Run(() =>
            {
                var reference=SpritePlacementArt.Reference((SpriteId)ActorType);
                return Enum.GetValues<Facing>().ToDictionary(f=>f, f=>
                {
                    var frames=reference?.Pictures.Walking(f)?.ToArray() ?? Array.Empty<SpriteFrame>();
                    if(frames.Length==0 && reference?.Frame is {} first) frames=new[]{first};
                    if(ActorColors==null) return frames;
                    return frames.Select(frame=>
                    {
                        var colors=frame.Colours.ToArray(); int row=SpritePlacementArt.PaletteOf((SpriteId)ActorType,frame);
                        for(int i=0;i<Math.Min(15,ActorColors.Length);i++) if(ActorColors[i]>=0 && row*16+i+1<colors.Length) colors[row*16+i+1]=(ushort)ActorColors[i];
                        var image=Triforge.Modding.EnemySkinLook.Recolor(frame,colors);
                        return new SpriteFrame(image,frame.OriginX,frame.OriginY){Mirrored=frame.Mirrored};
                    }).ToArray();
                });
            });
            InvalidateVisual();
            if(GameEngine.DataPath!=null)
                _linkPoses=await LinkModel.Load(new GameDataFile(GameEngine.DataPath),null).CapturePoses();
            InvalidateVisual();
        }
        catch(Exception e) { System.Diagnostics.Debug.WriteLine(e); }
    }
    private async void LoadNativeShot(int id)
    {
        if(id<0 || !_requestedShots.Add(id)) return;
        try
        {
            var frame=await GameEngine.Run(() =>
            {
                var type=(SpriteId)id;
                // Projectiles that spawn from a different figure need that figure's graphics set.
                var direct=SpritePlacementArt.Reference(type)?.Frame;
                if(direct!=null && direct.Width<=32 && direct.Height<=32) return direct;
                SpriteId? parent=type switch {
                    SpriteId.Arrow=>SpriteId.BlueArcher, SpriteId.OctorokRock=>SpriteId.Octorok,
                    SpriteId.Cannonball=>SpriteId.CannonTrooper, SpriteId.HelmasaurFireball=>SpriteId.HelmasaurKing,
                    SpriteId.KodongoFire=>SpriteId.Kodongo, SpriteId.MothulaBeam=>SpriteId.Mothula,
                    SpriteId.FallingIce=>SpriteId.Kholdstare, SpriteId.AgahnimBalls=>SpriteId.Agahnim,
                    SpriteId.VitreousLightning=>SpriteId.Vitreous, _=>null };
                if(parent==null) return null;
                var src=Game.Sprites[parent.Value].Pictures;
                var shots=Game.Sprites[type].Pictures;
                shots=src.Room is RoomId r?shots.InRoom((int)r):src.Area is AreaId a?shots.In(a):shots;
                var picture=SpritePlacementArt.FirstVisible(shots,type);
                return picture!=null && picture.Width<=32 && picture.Height<=32 ? picture : null;
            });
            if(frame!=null) _nativeShots[id]=frame;
            InvalidateVisual();
        }
        catch(Exception e) { System.Diagnostics.Debug.WriteLine(e); }
    }
    internal int Hits { get; private set; }
    internal Action Updated;
    private EnemyAttackPlan _plan;
    private double _x, _y, _px = 96, _py = 30;
    private bool _drag;
    private int _immune;
    private readonly DispatcherTimer _timer;
    private static readonly Dictionary<uint, IBrush> PixelBrushes = new();
    internal AttackPlanPreview()
    {
        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(1000.0 / 60) };
        _timer.Tick += (_, _) => { if (Playing) Step(); };
        AttachedToVisualTree += (_, _) => { _timer.Start(); LoadActorArt(); };
        DetachedFromVisualTree += (_, _) => _timer.Stop();
        PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) { _drag = true; e.Pointer.Capture(this); Drag(e); } };
        PointerMoved += (_, e) => { if (_drag) Drag(e); };
        PointerReleased += (_, e) => { _drag = false; e.Pointer.Capture(null); };
    }
    internal double Zoom { get; set; } = 2.0;
    private double Scale => Math.Max(0.25, Math.Min(Bounds.Width / 400, Bounds.Height / 290)) * Zoom;
    private Point Screen(double x, double y) => new(Bounds.Width / 2 + x * Scale, Bounds.Height / 2 + y * Scale);
    private void Drag(PointerEventArgs e)
    {
        var p = e.GetPosition(this); _px = (p.X - Bounds.Width / 2) / Scale; _py = (p.Y - Bounds.Height / 2) / Scale;
        if(!MovingTarget) { _targetX=_px; _targetY=_py; }
        InvalidateVisual(); Updated?.Invoke();
    }
    internal void SetPlan(EnemyAttackPlan plan) { _plan = plan.Copy(); foreach(var phase in plan.Phases.Where(p=>p.Kind==AttackPhaseKind.Projectiles&&p.Shot>=0)) LoadNativeShot(phase.Shot); Restart(); }
    internal void Restart()
    {
        if (_plan == null) return;
        Simulation = new(_plan); _x = _y = 0; Hits = _immune = 0; _targetX=_px;_targetY=_py; _facing=Facing.Down;
        InvalidateVisual(); Updated?.Invoke();
    }
    internal void Seek(int frame)
    {
        Restart();
        for (int i = 0; i < Math.Clamp(frame, 0, 3600); i++) Tick();
        InvalidateVisual(); Updated?.Invoke();
    }
    internal void Step() { Tick(); InvalidateVisual(); Updated?.Invoke(); }
    private void Tick()
    {
        var s = Simulation; if (s == null) return;
        double px = _px, py = _py;
        if (MovingTarget)
        {
            double t=s.Frame;
            (px,py)=TargetMotion switch {
                1 => (Math.Sin(t/37)*108, Math.Cos(t/95)*35),
                2 => (Math.Sin(t/40)*100, Math.Sin(t/20)*52),
                _ => (Math.Cos(t/70)*96,Math.Sin(t/70)*72) };
        }
        static Facing Direction(double x,double y) => Math.Abs(x)>=Math.Abs(y)?(x>=0?Facing.Right:Facing.Left):(y>=0?Facing.Down:Facing.Up);
        if(Math.Abs(px-_targetX)+Math.Abs(py-_targetY)>.1) _targetFacing=Direction(px-_targetX,py-_targetY);
        (_targetX,_targetY)=(px,py);
        bool active = s.Plan.Range == 0 || Math.Sqrt(Math.Pow(px - _x, 2) + Math.Pow(py - _y, 2)) <= s.Plan.Range;
        double aim=_facing switch { Facing.Up=>-90,Facing.Down=>90,Facing.Left=>180,_=>0 };
        s.Advance(_x, _y, px, py, aim, active, Health);
        if(s.MoveX!=0||s.MoveY!=0) _facing=Direction(s.MoveX,s.MoveY);
        else if(!s.SequenceDone&&s.Current.Kind==AttackPhaseKind.Melee) _facing=Direction(Math.Cos(s.Angle*Math.PI/180),Math.Sin(s.Angle*Math.PI/180));
        _x += s.MoveX; _y += s.MoveY; s.AlignOrigin(_x, _y);
        var box = new Box((int)px - 6, (int)py - 6, 12, 12);
        if (_immune > 0) _immune--;
        foreach (var b in s.Bullets.ToArray())
        {
            if (b.Native) continue; // Native collision and damage are only known during Test play.
            if (!EnemyAttackSimulation.SegmentTouches(b.PreviousX, b.PreviousY, b.X, b.Y, b.Source.Radius, box)) continue;
            if (_immune == 0 && b.Source.Damage > 0) { Hits++; _immune = 45; }
            s.Bullets.Remove(b);
        }
        if (active && _immune == 0 && s.MeleeTouches(box) && s.Current.Damage > 0) { Hits++; _immune = 45; s.MeleeHit(); }
        if (s.SequenceDone && s.Bullets.Count == 0) Playing = false;
    }
    public override void Render(DrawingContext context)
    {
        base.Render(context);
        context.DrawRectangle(new SolidColorBrush(Color.Parse("#3f4b38")), null, new Rect(Bounds.Size));
        var grid = new Pen(new SolidColorBrush(Color.Parse("#4d5944")), 1);
        for (int i = -240; i <= 240; i += 32) { context.DrawLine(grid, Screen(i, -240), Screen(i, 240)); context.DrawLine(grid, Screen(-240, i), Screen(240, i)); }
        var s = Simulation; if (s == null) return;
        // Real native body art is sampled from the installed game; the rehearsal never ships those assets.
        void DrawPixels(uint[] pixels,int width,int height,double x,double y,double size=1,bool flip=false,double angle=0)
        {
            double step=size*Scale; var pos=Screen(x,y);
            double a=angle*Math.PI/180,c=Math.Cos(a),sn=Math.Sin(a);
            for(int yy=0;yy<height;yy++) for(int xx=0;xx<width;xx++)
            {
                uint p=pixels[yy*width+(flip?width-1-xx:xx)]; if(p==0) continue;
                if(!PixelBrushes.TryGetValue(p,out var brush)) PixelBrushes[p]=brush=new SolidColorBrush(Color.FromArgb(255,(byte)p,(byte)(p>>8),(byte)(p>>16)));
                double dx=(xx-(width-1)/2.0)*step,dy=(yy-(height-1)/2.0)*step;
                context.DrawRectangle(brush,null,new Rect(pos.X+Math.Round(dx*c-dy*sn)-step/2,pos.Y+Math.Round(dx*sn+dy*c)-step/2,step,step));
            }
        }
        if(_actorFrames?.TryGetValue(_facing,out var frames)==true&&frames.Length>0)
        {
            int slot=(s.MoveX!=0||s.MoveY!=0)?s.Frame/6%frames.Length:0;
            var sprite=frames[slot]; DrawPixels(PixelsOf(sprite),sprite.Width,sprite.Height,_x,_y,1,sprite.Mirrored);
        }
        else context.DrawEllipse(new SolidColorBrush(Color.Parse("#66bbff")),new Pen(Brushes.White,1),Screen(_x,_y),9*Scale,9*Scale);
        var link=_linkPoses?.FirstOrDefault(p=>p.Name.Equals((MovingTarget?"Walking ":"Standing ")+_targetFacing.ToString().ToLowerInvariant()))?.Frames;
        if(link is {Count:>0})
        {
            var frame=link[MovingTarget?s.Frame/6%link.Count:0]; DrawPixels(frame.Pixels,frame.Width,frame.Height,_targetX,_targetY);
        }
        else context.DrawEllipse(_immune>0?Brushes.Salmon:Brushes.LightGreen,new Pen(Brushes.White,1),Screen(_targetX,_targetY),6*Scale,6*Scale);
        foreach (var b in s.Bullets.Where(b=>b.Native))
            if(_nativeShots.TryGetValue(b.Source.Shot,out var shot))
            {
                double turn=b.Source.Shot==(int)ProjectileId.Arrow?b.Angle-(shot.Direction switch {1=>180,2=>90,3=>-90,_=>0}):0;
                DrawPixels(PixelsOf(shot),shot.Width,shot.Height,b.X,b.Y,1,shot.Mirrored,turn);
            }
        foreach (var stamp in AttackPixelArt.Sprites(s, includeNative: true).Where(stamp=>stamp.Shot<0||!_nativeShots.ContainsKey(stamp.Shot)))
        {
            var pixels = AttackPixelArt.Pixels(stamp);
            double step = stamp.Scale * Scale;
            Point pos = Screen(stamp.X - 8 * stamp.Scale, stamp.Y - 8 * stamp.Scale);
            for (int y=0; y<AttackPixelArt.Size; y++)
            for (int x=0; x<AttackPixelArt.Size; x++)
            {
                uint p = pixels[y*AttackPixelArt.Size+x];
                if (p == 0) continue;
                if (!PixelBrushes.TryGetValue(p, out var brush)) PixelBrushes[p] = brush = new SolidColorBrush(Color.FromArgb(255,(byte)p,(byte)(p>>8),(byte)(p>>16)));
                context.DrawRectangle(brush,null,
                    new Rect(pos.X+x*step,pos.Y+y*step,step,step));
            }
        }

    }
}
