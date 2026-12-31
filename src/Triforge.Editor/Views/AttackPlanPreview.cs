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
    private static readonly string[] Colors = { "#58a9ff", "#ff8ae7", "#ffcb6b", "#6ee89f", "#ffe6ed" };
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
    private double Scale => Math.Max(0.25, Math.Min(Bounds.Width / 400, Bounds.Height / 360));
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
        var p = s.Current;
        if (!s.SequenceDone && p.Kind == AttackPhaseKind.Melee && (s.Telegraph || s.Active))
        {
            var brush = new SolidColorBrush(Color.Parse(s.Telegraph ? "#70ffd862" : "#b0ff6375"));
            if (p.Melee == MeleePattern.Slam) context.DrawEllipse(brush, new Pen(brush, 2), Screen(s.X, s.Y), p.Reach * Scale, p.Reach * Scale);
            else foreach (var tip in s.BladeTips(s.Telegraph)) context.DrawLine(new Pen(brush, p.Width * Scale, lineCap: PenLineCap.Round), Screen(s.X, s.Y), Screen(tip.X, tip.Y));
        }
        if (s.Telegraph && p.Kind == AttackPhaseKind.Projectiles)
        {
            double a = s.Angle * Math.PI / 180;
            context.DrawEllipse(null, new Pen(Brushes.Gold, 2), Screen(s.X, s.Y), 14 * Scale, 14 * Scale);
            context.DrawLine(new Pen(Brushes.Gold, 2), Screen(s.X, s.Y), Screen(s.X + Math.Cos(a) * 30, s.Y + Math.Sin(a) * 30));
        }
        foreach (var b in s.Bullets)
        {
            var color = new SolidColorBrush(Color.Parse(Colors[b.Source.Color]));
            context.DrawEllipse(b.Native ? null : color, b.Native ? new Pen(color, 1.5) : null, Screen(b.X, b.Y), b.Source.Radius * Scale, b.Source.Radius * Scale);
        }
        context.DrawEllipse(new SolidColorBrush(Color.Parse("#66bbff")), new Pen(Brushes.White, 1), Screen(_x, _y), 9 * Scale, 9 * Scale);
        double px = MovingTarget ? Math.Cos(Math.Max(0, s.Frame - 1) / 70.0) * 96 : _px, py = MovingTarget ? Math.Sin(Math.Max(0, s.Frame - 1) / 70.0) * 72 : _py;
        context.DrawEllipse(_immune > 0 ? Brushes.Salmon : Brushes.LightGreen, new Pen(Brushes.White, 1), Screen(px, py), 6 * Scale, 6 * Scale);
    }
}
