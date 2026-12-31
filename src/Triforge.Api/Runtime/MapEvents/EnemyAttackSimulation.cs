using System;
using System.Collections.Generic;
using System.Linq;

namespace Triforge.Api;

/// <summary>Shared attack clock and geometry for game execution and the editor's interactive rehearsal.</summary>
internal sealed class EnemyAttackSimulation
{
    public const int BulletLimit = 512;
    public sealed class Bullet
    {
        public double X, Y, PreviousX, PreviousY, Angle, Speed;
        public int Age;
        public EnemyAttackPhase Source;
        public bool Native => Source.Shot != -3;
    }
    public EnemyAttackPlan Plan { get; }
    public List<Bullet> Bullets { get; } = new();
    public List<Bullet> Emitted { get; } = new();
    public int PhaseIndex { get; private set; }
    public int PhaseFrame { get; private set; }
    public int Cycle { get; private set; }
    public int Frame { get; private set; }
    public int Dropped { get; private set; }
    public int TotalEmitted { get; private set; }
    public bool SequenceDone { get; private set; }
    public double X { get; private set; }
    public double Y { get; private set; }
    public double Angle { get; private set; }
    public double MoveX { get; private set; }
    public double MoveY { get; private set; }
    public bool Telegraph => !SequenceDone && Current.Kind != AttackPhaseKind.Rest && _visualFrame < Current.Windup;
    public bool Active => !SequenceDone && Current.Kind != AttackPhaseKind.Rest && _visualFrame >= Current.Windup && _visualFrame < Current.Windup + Current.Duration;
    public double ActivePart => Math.Clamp((_visualFrame - Current.Windup) / (double)Math.Max(1, Current.Duration - 1), 0, 1);
    public EnemyAttackPhase Current => Plan.Phases[PhaseIndex];
    private bool _started, _meleeHit;
    private int _volley, _visualFrame;
    private double _locked;
    private readonly TargetTrack _track = new();
    private readonly AimPoint _target = new(), _origin = new();
    private sealed class AimPoint : IPlaced { public int X { get; set; } public int Y { get; set; } public int Z { get; set; } public int Floor { get; set; } }
    public EnemyAttackSimulation(EnemyAttackPlan plan)
    {
        if (plan.Problem() is { } error) throw new ArgumentException(error);
        Plan = plan.Copy();
    }

    public void Advance(double x, double y, double playerX, double playerY, double facing = 0, bool advancePhase = true)
    {
        Frame++; X = x; Y = y; MoveX = MoveY = 0; Emitted.Clear();
        _target.X = (int)Math.Round(playerX); _target.Y = (int)Math.Round(playerY);
        _origin.X = (int)Math.Round(x); _origin.Y = (int)Math.Round(y);
        _track.Follow(_target);
        for (int i = Bullets.Count - 1; i >= 0; i--)
        {
            var b = Bullets[i];
            if (++b.Age > b.Source.Life) { Bullets.RemoveAt(i); continue; }
            b.PreviousX = b.X; b.PreviousY = b.Y;
            if (!b.Native)
            {
                b.Angle += b.Source.Curve;
                b.Speed = Math.Clamp(b.Speed + b.Source.Acceleration / 16.0, 0, 8);
            }
            double a = b.Angle * Math.PI / 180;
            b.X += Math.Cos(a) * b.Speed; b.Y += Math.Sin(a) * b.Speed;
        }
        if (SequenceDone || !advancePhase) return;
        if (PhaseFrame >= Current.Frames)
        {
            PhaseFrame = 0; PhaseIndex++; _started = false;
            if (PhaseIndex >= Plan.Phases.Count)
            {
                Cycle++;
                if (Plan.Loops > 0 && Cycle >= Plan.Loops) { PhaseIndex--; SequenceDone = true; return; }
                PhaseIndex = 0;
            }
        }
        var p = Current;
        double aimed = Math.Atan2(playerY - y, playerX - x) * 180 / Math.PI;
        if (!_started) { _started = true; _locked = aimed; _volley = 0; _meleeHit = false; }
        // The same API predictor used by Behaviors.ShootAhead and Fighter.Shoot, in game and rehearsal.
        var ahead = p.Aim == AttackAim.LeadPlayer ? _track.Ahead(_origin, _target, p.Speed) : (X: 0, Y: 0);
        Angle = (p.Aim switch { AttackAim.LockAtWindup => _locked, AttackAim.TrackPlayer => aimed,
            AttackAim.LeadPlayer => Math.Atan2(ahead.Y - y, ahead.X - x) * 180 / Math.PI,
            AttackAim.Facing => facing, _ => 0 }) + p.Angle;
        _visualFrame = PhaseFrame++;
        if (!Active) return;
        if (p.Kind == AttackPhaseKind.Melee)
        {
            if (p.Melee == MeleePattern.Lunge)
            {
                double a = Angle * Math.PI / 180;
                MoveX = Math.Cos(a) * p.Travel / p.Duration; MoveY = Math.Sin(a) * p.Travel / p.Duration;
            }
            return;
        }
        if ((_visualFrame - p.Windup) % p.Interval != 0) return;
        int pattern = p.Formation == AttackFormation.Fan ? 1 : p.Formation is AttackFormation.Ring or AttackFormation.Spiral ? 2 : 0;
        var offsets = pattern == 0 ? new[] { 0.0 } : Enumerable.Range(0, p.Count).Select(i => pattern == 2 ? 360.0 * i / p.Count : p.Count == 1 ? 0 : -p.Arc / 2.0 + (double)p.Arc * i / (p.Count - 1)).ToArray();
        foreach (double offset in offsets)
        {
            if (Bullets.Count >= BulletLimit) { Dropped++; continue; }
            var b = new Bullet { X = x, Y = y, PreviousX = x, PreviousY = y, Angle = Angle + offset + (double)_volley * p.Rotation, Speed = p.Speed / 16.0, Source = p };
            Bullets.Add(b); Emitted.Add(b); TotalEmitted++;
        }
        _volley++;
    }

    public void AlignOrigin(double x, double y) { X = x; Y = y; }
    public IEnumerable<(double X, double Y)> BladeTips(bool warning = false)
    {
        var p = Current;
        if (p.Melee == MeleePattern.Slam) yield break;
        double start = Angle, end = Angle, reach = p.Reach;
        if (p.Melee == MeleePattern.Sweep)
        {
            start = Angle - p.Arc / 2.0 + (warning ? 0 : Math.Max(0, ActivePart - 1.0 / Math.Max(1, p.Duration - 1)) * p.Arc);
            end = Angle - p.Arc / 2.0 + (warning ? p.Arc : ActivePart * p.Arc);
        }
        else if (warning && p.Melee == MeleePattern.Lunge) reach += p.Travel;
        int steps = Math.Max(1, (int)Math.Ceiling(Math.Abs(end - start) / 4));
        for (int i = 0; i <= steps; i++)
        {
            double a = (start + (end - start) * i / steps) * Math.PI / 180;
            yield return (X + Math.Cos(a) * reach, Y + Math.Sin(a) * reach);
        }
    }

    public bool MeleeTouches(Box box)
    {
        if (!Active || Current.Kind != AttackPhaseKind.Melee || _meleeHit) return false;
        return Current.Melee == MeleePattern.Slam ? CircleTouches(X, Y, Current.Reach, box)
            : BladeTips().Any(t => SegmentTouches(X, Y, t.X, t.Y, Current.Width / 2.0, box));
    }
    public void MeleeHit() => _meleeHit = true;
    public static bool CircleTouches(double x, double y, double radius, Box b)
    {
        double dx = x - Math.Clamp(x, b.X, b.Right), dy = y - Math.Clamp(y, b.Y, b.Bottom);
        return dx * dx + dy * dy <= radius * radius;
    }
    public static bool SegmentTouches(double x, double y, double xx, double yy, double radius, Box b)
    {
        if (CircleTouches(x, y, radius, b) || CircleTouches(xx, yy, radius, b)) return true;
        // Segment versus rectangle, plus its corner distances: a swept circle, including fast bullets.
        double t0 = 0, t1 = 1, dx = xx - x, dy = yy - y;
        bool Clip(double p, double q)
        {
            if (Math.Abs(p) < 0.000001) return q >= 0;
            double t = q / p;
            if (p < 0) t0 = Math.Max(t0, t); else t1 = Math.Min(t1, t);
            return t0 <= t1;
        }
        if (Clip(-dx, x - b.X) && Clip(dx, b.Right - x) && Clip(-dy, y - b.Y) && Clip(dy, b.Bottom - y)) return true;
        foreach (var (cx, cy) in new[] { (b.X, b.Y), (b.Right, b.Y), (b.X, b.Bottom), (b.Right, b.Bottom) })
        {
            double t = dx == 0 && dy == 0 ? 0 : Math.Clamp(((cx - x) * dx + (cy - y) * dy) / (dx * dx + dy * dy), 0, 1);
            double ex = cx - x - t * dx, ey = cy - y - t * dy;
            if (ex * ex + ey * ey <= radius * radius) return true;
        }
        return false;
    }
}
