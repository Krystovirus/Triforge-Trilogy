using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private readonly Dictionary<Api.Sprite, EnemyPlanSession> _enemyPlans = new();
    private static readonly uint[] PlanColors = { 0xffffa958, 0xffe78aff, 0xff6bcbff, 0xff9fe86e, 0xffede6ff };
    private static ModImage _planDot, _planPixel;

    private sealed class EnemyPlanSession : Behavior
    {
        public readonly MapEventRunner Runner;
        public readonly Api.Sprite Actor;
        public readonly EnemyAttackSimulation Simulation;
        public readonly string Map;
        public readonly int Floor;
        public readonly IBehavior Previous, PreviousActive;
        public readonly ILook PreviousLook, OwnLook;
        public readonly Dictionary<EnemyAttackSimulation.Bullet, Api.Sprite> Native = new();
        public bool CanStep;
        public double PartX, PartY;
        public EnemyPlanSession(MapEventRunner runner, Api.Sprite actor, EnemyAttackPlan plan)
        {
            Runner = runner; Actor = actor; Simulation = new(plan); Map = runner._map; Floor = actor.Floor;
            Previous = actor.Behavior; PreviousActive = actor.ActiveBehavior ?? Behaviors.Original;
            PreviousLook = actor.Look;
            if (plan.ControlsActor && actor.ActiveLook == null) actor.Look = OwnLook = new EnemySkinLook(actor.GameType);
        }
        public override void Start(Actor actor) { if (!Simulation.Plan.ControlsActor) PreviousActive.Start(actor); }
        public override void Update(Actor actor)
        {
            if (Simulation.Plan.ControlsActor)
            {
                Actor.VelocityX = Actor.VelocityY = 0;
                Actor.CheckHitByLink();
            }
            else PreviousActive.Update(actor);
            CanStep = Actor.IsAlive;
        }
        public override void Stop(Actor actor)
        {
            if (!Simulation.Plan.ControlsActor) PreviousActive.Stop(actor);
            Runner.StopEnemyPlan(Actor, false);
        }
        public override void Damaged(Actor actor, int amount) { if (!Simulation.Plan.ControlsActor) PreviousActive.Damaged(actor, amount); }
        public override void Died(Actor actor) => Runner.StopEnemyPlan(Actor);
    }

    private void StartEnemyPlan(Api.Sprite actor, EnemyAttackPlan plan)
    {
        StopEnemyPlan(actor);
        // The latest scripted attack replaces the previous one; keep its movement to return to afterwards.
        var control = ControlEnemy(actor);
        control.Shooting = null;
        ApplyControl(actor, control);
        StopEnemyAnimation(actor);
        var session = new EnemyPlanSession(this, actor, plan);
        _enemyPlans[actor] = session;
        actor.Behavior = session;
    }

    private void StopEnemyPlan(Api.Sprite actor, bool restore = true)
    {
        if (!_enemyPlans.Remove(actor, out var session)) return;
        session.Simulation.Bullets.Clear();
        foreach (var shot in session.Native.Values) if (shot.Exists) shot.Remove();
        session.Native.Clear();
        if (!actor.Exists) return;
        if (restore && actor.Behavior == session) actor.Behavior = session.Previous;
        if (session.OwnLook != null)
        {
            if (_enemyAnimations.Any(a => a.Actor == actor && a.Previous == session.OwnLook)) StopEnemyAnimation(actor);
            if (actor.Look == session.OwnLook) actor.Look = session.PreviousLook;
        }
    }

    private bool PlanOwns(Api.Sprite actor) => _enemyPlans.TryGetValue(actor, out var plan) && actor.Behavior == plan;
    private void ResetEnemyPlans() { foreach (var actor in _enemyPlans.Keys.ToArray()) StopEnemyPlan(actor); }

    private void AttackPlanFrame()
    {
        foreach (var session in _enemyPlans.Values.ToArray())
        {
            var actor = session.Actor;
            if (!actor.IsAlive || session.Map != _map || actor.Floor != session.Floor || actor.Behavior != session)
            { StopEnemyPlan(actor); continue; }
            var sim = session.Simulation;
            if (Game.World.IsPlaying && !Game.Actors.AreHeld)
            {
                var (x, y) = actor.Center; var (px, py) = Game.Link.Center;
                bool inRange = session.Floor == Game.Link.Floor && (sim.Plan.Range == 0 || actor.DistanceTo(Game.Link) <= sim.Plan.Range);
                bool runPhase = session.CanStep && inRange;
                session.CanStep = false;
                double facing = actor.Facing switch { Facing.Up => -90, Facing.Down => 90, Facing.Left => 180, _ => 0 };
                sim.Advance(x, y, px, py, facing, runPhase);
                if (runPhase && sim.Plan.ControlsActor)
                {
                    // Projectile aim belongs to the shot; do not spin the enemy through four poses
                    // every time tracking or a spiral crosses a cardinal boundary.
                    if (!sim.SequenceDone && sim.Current.Kind == AttackPhaseKind.Melee)
                        actor.Facing = Math.Abs(Math.Cos(sim.Angle * Math.PI / 180)) >= Math.Abs(Math.Sin(sim.Angle * Math.PI / 180))
                            ? Math.Cos(sim.Angle * Math.PI / 180) >= 0 ? Facing.Right : Facing.Left
                            : Math.Sin(sim.Angle * Math.PI / 180) >= 0 ? Facing.Down : Facing.Up;
                    session.PartX += sim.MoveX; session.PartY += sim.MoveY;
                    int dx = (int)session.PartX, dy = (int)session.PartY;
                    session.PartX -= dx; session.PartY -= dy;
                    if (dx != 0 || dy != 0) actor.Push(dx, dy, intoPits: false);
                    var center = actor.Center; sim.AlignOrigin(center.X, center.Y);
                }
                int room = Math.Max(0, 2048 - _enemyPlans.Values.Sum(p => p.Simulation.Bullets.Count) + sim.Emitted.Count);
                foreach (var bullet in sim.Emitted)
                {
                    if (room-- <= 0) { sim.Bullets.Remove(bullet); continue; }
                    if (!bullet.Native) continue;
                    // Native shots retain the original projectile's behavior; only its launch vector is authored.
                    var shot = CombatShot(bullet.Source.Shot);
                    var made = shot.Type.Spawn((int)bullet.X - 8, (int)bullet.Y - 8, s =>
                    {
                        s.Floor = session.Floor;
                        if (actor.Exists) ZeldaGame.SpriteMakers.Set(s.Slot, actor.Slot);
                        shot.MakeReady(s);
                        double a = bullet.Angle * Math.PI / 180;
                        s.VelocityX = (int)Math.Round(Math.Cos(a) * bullet.Source.Speed);
                        s.VelocityY = (int)Math.Round(Math.Sin(a) * bullet.Source.Speed);
                        s.FaceMovement();
                    });
                    if (made == null) sim.Bullets.Remove(bullet); else session.Native[bullet] = made;
                }
                foreach (var (bullet, shot) in session.Native.ToArray())
                    if (!shot.Exists || !sim.Bullets.Contains(bullet))
                    { if (shot.Exists) shot.Remove(); sim.Bullets.Remove(bullet); session.Native.Remove(bullet); }
                if (session.Floor == Game.Link.Floor && Math.Abs(Game.Link.Z - actor.Z) <= 12)
                {
                    foreach (var b in sim.Bullets.Where(b => !b.Native).ToArray())
                    {
                        if (!EnemyAttackSimulation.SegmentTouches(b.PreviousX, b.PreviousY, b.X, b.Y, b.Source.Radius, Game.Link.HitBox)) continue;
                        PlanHurt(b.Source.Damage); sim.Bullets.Remove(b);
                    }
                    if (runPhase && sim.MeleeTouches(Game.Link.HitBox) && PlanHurt(sim.Current.Damage)) sim.MeleeHit();
                }
                if (sim.SequenceDone && sim.Bullets.Count == 0) { StopEnemyPlan(actor); continue; }
            }
            if (session.Floor == Game.Link.Floor) DrawAttackPlan(session);
        }
    }

    private static bool PlanHurt(int damage)
    {
        if (damage <= 0 || !Game.Link.IsAlive || Game.Link.Blinking > 0 || Game.Memory.link_disable_sprite_damage != 0 || Game.Memory.link_give_damage != 0) return false;
        Game.Link.Damage(damage);
        return true;
    }

    private static void PlanLine(double x, double y, double xx, double yy, double width, uint color, double opacity)
    {
        _planPixel ??= new ModImage(1, 1, new[] { 0xffffffffu });
        double dx = xx - x, dy = yy - y;
        Game.Graphics.DrawWorld(_planPixel, 0, x, y - 0.5, new PictureStyle { PivotX = 0, PivotY = 0.5, ScaleX = Math.Max(0.1, Math.Sqrt(dx * dx + dy * dy)), ScaleY = width, Angle = Math.Atan2(dy, dx) * 180 / Math.PI, Tint = color, Opacity = opacity, Priority = 3, InFront = true });
    }
    private static void PlanDisc(double x, double y, double radius, uint color, double opacity)
    {
        _planDot ??= new ModImage(16, 16, Enumerable.Range(0, 256).Select(i => Math.Pow(i % 16 - 7.5, 2) + Math.Pow(i / 16 - 7.5, 2) <= 64 ? 0xffffffffu : 0).ToArray());
        Game.Graphics.DrawWorld(_planDot, 0, x - 8, y - 8, new PictureStyle { Scale = radius / 8, Tint = color, Opacity = opacity, Priority = 3, InFront = true });
    }
    private static void DrawAttackPlan(EnemyPlanSession session)
    {
        var s = session.Simulation;
        foreach (var b in s.Bullets.Where(b => !b.Native)) PlanDisc(b.X, b.Y - session.Actor.Z, b.Source.Radius, PlanColors[b.Source.Color], 1);
        if (s.SequenceDone) return;
        var p = s.Current;
        if (p.Kind == AttackPhaseKind.Melee && (s.Telegraph || s.Active))
        {
            uint color = s.Telegraph ? 0xff62d8ff : 0xff7563ff;
            if (p.Melee == MeleePattern.Slam) PlanDisc(s.X, s.Y, p.Reach, color, s.Telegraph ? 0.22 : 0.52);
            else
            {
                double opacity = s.Telegraph ? 0.16 : 0.65;
                PlanDisc(s.X, s.Y, p.Width / 2.0, color, opacity);
                foreach (var t in s.BladeTips(s.Telegraph))
                {
                    PlanLine(s.X, s.Y, t.X, t.Y, p.Width, color, opacity);
                    PlanDisc(t.X, t.Y, p.Width / 2.0, color, opacity);
                }
            }
        }
        else if (p.Kind == AttackPhaseKind.Projectiles && s.Telegraph)
        {
            PlanDisc(s.X, s.Y - session.Actor.Z, 9, PlanColors[p.Color], 0.3 + 0.2 * Math.Sin(s.Frame / 4.0));
            double a = s.Angle * Math.PI / 180;
            PlanLine(s.X, s.Y, s.X + Math.Cos(a) * 26, s.Y + Math.Sin(a) * 26, 2, PlanColors[p.Color], 0.7);
        }
    }

    internal (int Plans, int Bullets, int Emitted, int Phase)? TestAttackPlan(Api.Sprite actor) => _enemyPlans.TryGetValue(actor, out var p)
        ? (_enemyPlans.Count, p.Simulation.Bullets.Count, p.Simulation.TotalEmitted, p.Simulation.PhaseIndex) : null;
}
