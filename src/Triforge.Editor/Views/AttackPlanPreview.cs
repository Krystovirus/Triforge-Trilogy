using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using Avalonia.Threading;
using Triforge.Api;

namespace Triforge.Editor.Views;

internal sealed class AttackPlanPreview : Control
{
    internal EnemyAttackSimulation Simulation { get; private set; }
    internal bool Playing { get; set; }
    internal bool MovingTarget { get; set; }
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
        AttachedToVisualTree += (_, _) => _timer.Start();
        DetachedFromVisualTree += (_, _) => _timer.Stop();
        PointerPressed += (_, e) => { if (e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) { _drag = true; e.Pointer.Capture(this); Drag(e); } };
        PointerMoved += (_, e) => { if (_drag) Drag(e); };
        PointerReleased += (_, e) => { _drag = false; e.Pointer.Capture(null); };
    }
    internal double Zoom { get; set; } = 1.5;
    private double Scale => Math.Max(0.25, Math.Min(Bounds.Width / 400, Bounds.Height / 360)) * Zoom;
    private Point Screen(double x, double y) => new(Bounds.Width / 2 + x * Scale, Bounds.Height / 2 + y * Scale);
    private void Drag(PointerEventArgs e)
    {
        var p = e.GetPosition(this); _px = (p.X - Bounds.Width / 2) / Scale; _py = (p.Y - Bounds.Height / 2) / Scale;
        InvalidateVisual(); Updated?.Invoke();
    }
    internal void SetPlan(EnemyAttackPlan plan) { _plan = plan.Copy(); Restart(); }
    internal void Restart()
    {
        if (_plan == null) return;
        Simulation = new(_plan); _x = _y = 0; Hits = _immune = 0;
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
        if (MovingTarget) { px = Math.Cos(s.Frame / 70.0) * 96; py = Math.Sin(s.Frame / 70.0) * 72; }
        bool active = s.Plan.Range == 0 || Math.Sqrt(Math.Pow(px - _x, 2) + Math.Pow(py - _y, 2)) <= s.Plan.Range;
        s.Advance(_x, _y, px, py, 0, active);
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
        context.DrawRectangle(new SolidColorBrush(Color.Parse("#111a24")), null, new Rect(Bounds.Size));
        var grid = new Pen(new SolidColorBrush(Color.Parse("#243343")), 1);
        for (int i = -240; i <= 240; i += 24) { context.DrawLine(grid, Screen(i, -240), Screen(i, 240)); context.DrawLine(grid, Screen(-240, i), Screen(240, i)); }
        var s = Simulation; if (s == null) return;
        foreach (var stamp in AttackPixelArt.Sprites(s, includeNative: true))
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
        context.DrawEllipse(new SolidColorBrush(Color.Parse("#66bbff")), new Pen(Brushes.White, 1), Screen(_x, _y), 9 * Scale, 9 * Scale);
        double px = MovingTarget ? Math.Cos(Math.Max(0, s.Frame - 1) / 70.0) * 96 : _px, py = MovingTarget ? Math.Sin(Math.Max(0, s.Frame - 1) / 70.0) * 72 : _py;
        context.DrawEllipse(_immune > 0 ? Brushes.Salmon : Brushes.LightGreen, new Pen(Brushes.White, 1), Screen(px, py), 6 * Scale, 6 * Scale);
    }
}
