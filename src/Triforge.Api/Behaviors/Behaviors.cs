using System;
using System.Linq;

namespace Triforge.Api;

/// <summary>
/// Ready behaviors, to put on a type or an actor as they are or put together:
/// <code>
/// Game.Enemies[EnemyId.Octorok].Behavior = Behaviors.Near(96,
///     near: Behaviors.All(Behaviors.KeepDistance(48, 80, 16), Behaviors.Shoot(Game.Projectiles[ProjectileId.OctorokRock], 60, 32)),
///     far: Behaviors.Wander(8));
/// </code>
/// Speeds in 1/16 pixel per frame (16 = one pixel each frame); places in world pixels; a target left out is Link.
/// </summary>
public static class Behaviors
{
    /// <summary>The game's own behavior (to leave one branch of <see cref="When"/> to the game).</summary>
    public static IBehavior Original { get; } = Behavior.From(a => a.RunOriginal());

    /// <summary>Stays where it is (the game's look and fight).</summary>
    public static MoveBehavior Still() => new SteerBehavior((a, d, blocked) => a.VelocityX = a.VelocityY = 0);

    /// <summary>Goes straight at the target.</summary>
    public static MoveBehavior Chase(int speed, IPlaced target = null) =>
        new SteerBehavior((a, d, blocked) => a.SetVelocityToward(target ?? Game.Link, speed));

    /// <summary>
    /// Goes to the target by a way of its own, around walls, pits and water (<see cref="Sprite.WalkTo(IPlaced, int, int, Func{int, int, bool})"/>). When
    /// there is no way it goes as near as it can. <paramref name="reach"/>: how far from itself it looks for one, in pixels
    /// (<see cref="Sprite.FindWay"/>).
    /// </summary>
    public static MoveBehavior Hunt(int speed, IPlaced target = null, int reach = 512) =>
        new SteerBehavior((a, d, blocked) =>
        {
            if (a is Sprite s) s.SteerTo(target ?? Game.Link, speed, reach);
            else a.SetVelocityToward(target ?? Game.Link, speed);
        });

    /// <summary>Runs away from the target.</summary>
    public static MoveBehavior Flee(int speed, IPlaced from = null) =>
        new SteerBehavior((a, d, blocked) => a.SetVelocityAwayFrom(from ?? Game.Link, speed));

    /// <summary>Stays between <paramref name="min"/> and <paramref name="max"/> pixels from the target.</summary>
    public static MoveBehavior KeepDistance(int min, int max, int speed, IPlaced from = null) =>
        new SteerBehavior((a, d, blocked) =>
        {
            var t = from ?? Game.Link;
            int dist = a.DistanceTo(t);
            if (dist < min) a.SetVelocityAwayFrom(t, speed);
            else if (dist > max) a.SetVelocityToward(t, speed);
            else a.VelocityX = a.VelocityY = 0;
        });

    /// <summary>
    /// Walks about at random around where it started, never farther than <paramref name="radius"/> pixels, turning
    /// every <paramref name="turnEvery"/> frames or at a wall.
    /// </summary>
    public static MoveBehavior Wander(int speed, int radius = 64, int turnEvery = 60) =>
        new SteerBehavior((a, d, blocked) =>
        {
            if (!d.HasHome)
            {
                (d.HomeX, d.HomeY, d.HasHome) = (a.X, a.Y, true);
                d.Timer = 0;
            }
            if (--d.Timer > 0 && !blocked)
                return;
            d.Timer = turnEvery;
            if (a.DistanceTo(d.HomeX, d.HomeY) > radius)
            {
                a.SetVelocityToward(d.HomeX, d.HomeY, speed);
                return;
            }
            // one of 16 directions (Game.Random, integers only: the same on every PC)
            int dir = Game.Random.Next(16);
            a.VelocityX = (kCos16[dir] * speed + (kCos16[dir] < 0 ? -128 : 128)) / 256;
            a.VelocityY = (kCos16[(dir + 12) & 15] * speed + (kCos16[(dir + 12) & 15] < 0 ? -128 : 128)) / 256;
        });

    /// <summary>
    /// Walks from point to point (world pixels): back to the first after the last when <paramref name="loop"/>,
    /// else back and forth.
    /// </summary>
    public static MoveBehavior Patrol(int speed, bool loop, params (int X, int Y)[] points)
    {
        if (points == null || points.Length == 0)
            throw new ArgumentException("a patrol needs a point at least", nameof(points));
        var path = points.ToArray();
        return new SteerBehavior((a, d, blocked) =>
        {
            if (d.Step == 0)
                d.Step = 1;
            var (px, py) = path[d.Index];
            if (a.DistanceTo(px, py) <= Math.Max(2, speed / 16 + 1))
            {
                if (path.Length > 1)
                {
                    int next = d.Index + d.Step;
                    if (next >= path.Length || next < 0)
                    {
                        if (loop) next = next < 0 ? path.Length - 1 : 0;
                        else { d.Step = -d.Step; next = d.Index + d.Step; }
                    }
                    d.Index = next;
                }
                (px, py) = path[d.Index];
            }
            a.SetVelocityToward(px, py, speed);
        });
    }

    /// <summary>
    /// Shoots one of <paramref name="projectile"/> at the target every <paramref name="every"/> frames, from its
    /// place, when the target is within <paramref name="range"/> pixels (0: any). It does not move: put it with a
    /// moving one (<see cref="All"/>). The shot's speed is set once the game has set it up.
    /// </summary>
    public static Behavior Shoot(CreatureType projectile, int every, int speed, int range = 0, IPlaced target = null)
    {
        ArgumentNullException.ThrowIfNull(projectile);
        return new ShootBehavior(projectile, Math.Max(1, every), speed, range, target);
    }

    /// <summary>
    /// <see cref="Shoot"/>, at the place where the target will be when the shot gets there, by how it has been moving.
    /// </summary>
    /// <param name="projectile">What is shot.</param>
    /// <param name="every">Frames from one shot to the next.</param>
    /// <param name="speed">The shot's speed, in 1/16 pixel per frame.</param>
    /// <param name="range">Only when the target is within so many pixels (0: any).</param>
    /// <param name="target">Whom it shoots at (left out: its squad's target, or Link).</param>
    /// <param name="skill">How well it judges: 1 right where the target will be, 0.5 half as far ahead, 0 where it is now.</param>
    public static Behavior ShootAhead(Shot projectile, int every, int speed, int range = 0, IPlaced target = null, double skill = 1)
    {
        ArgumentNullException.ThrowIfNull(projectile);
        return new ShootBehavior(projectile, Math.Max(1, every), speed, range, target, skill);
    }

    /// <summary>Stays where it is and looks around, turning every <paramref name="turnEvery"/> frames: a guard, a lookout.</summary>
    public static MoveBehavior Watch(int turnEvery = 50) =>
        new SteerBehavior((a, d, blocked) =>
        {
            a.VelocityX = a.VelocityY = 0;
            if (d.Timer-- <= 0)
            {
                d.Timer = turnEvery;
                d.Index = d.Index + 1 & 3;
            }
            a.Facing = d.Index switch { 0 => Facing.Down, 1 => Facing.Left, 2 => Facing.Up, _ => Facing.Right };
        });

    /// <summary>Several behaviors each frame, in order (the moving ones run the game's look once).</summary>
    public static Behavior All(params IBehavior[] parts) => new AllBehavior(parts);

    /// <summary><paramref name="then"/> while the test holds, else <paramref name="otherwise"/> (null: the game's own).</summary>
    public static Behavior When(Func<Actor, bool> test, IBehavior then, IBehavior otherwise = null) =>
        new WhenBehavior(test, then, otherwise ?? Original);

    /// <summary><paramref name="near"/> within <paramref name="range"/> pixels of the target, else <paramref name="far"/> (null: the game's own).</summary>
    public static Behavior Near(int range, IBehavior near, IBehavior far = null, IPlaced target = null) =>
        When(a => a.DistanceTo(target ?? Game.Link) <= range, near, far);

    // cos of the 16 directions (k * 22.5 degrees), in 256ths; sin(k) = cos(k - 4)
    private static readonly int[] kCos16 = { 256, 237, 181, 98, 0, -98, -181, -237, -256, -237, -181, -98, 0, 98, 181, 237 };

    // ---- the ready ones ----

    internal static MoveBehavior Steered(Action<Actor, bool> steer) => new SteerBehavior((a, d, blocked) => steer(a, blocked));

    private sealed class SteerBehavior : MoveBehavior
    {
        private readonly Action<Actor, MoveData, bool> _steer;
        public SteerBehavior(Action<Actor, MoveData, bool> steer) => _steer = steer;
        protected override void Steer(Actor actor, MoveData data, bool blocked) => _steer(actor, data, blocked);
    }

    /// <summary>
    /// What to add to a target's place so that a shot's middle goes to its body's: Link's body is under his head, an arrow is four pixels high at the top of
    /// its picture, and flew over him.
    /// </summary>
    internal static (int X, int Y) BodyFrom(Actor shot, IPlaced target)
    {
        if (target is not Actor t)
            return (0, 0);
        Box from = shot.HitBox, to = t.HitBox;
        return (to.X + to.Width / 2 - t.X - (from.X + from.Width / 2 - shot.X), to.Y + to.Height / 2 - t.Y - (from.Y + from.Height / 2 - shot.Y));
    }

    private sealed class ShootBehavior : Behavior
    {
        private readonly Shot _projectile;
        private readonly int _every, _speed, _range;
        private readonly IPlaced _target;
        private readonly double _ahead;

        public ShootBehavior(Shot projectile, int every, int speed, int range, IPlaced target, double ahead = 0) =>
            (_projectile, _every, _speed, _range, _target, _ahead) = (projectile, every, speed, range, target, ahead);

        private sealed class Clock
        {
            public int Frames;
            public readonly TargetTrack Track = new();
        }

        public override void Update(Actor a)
        {
            var c = Data<Clock>(a);
            var t = _target ?? (a is Sprite s && Squad.MemberOf(s) is { Target: { } own } ? own : Game.Link);
            if (_ahead > 0)
                c.Track.Follow(t);
            if (++c.Frames < _every)
                return;
            if (_range > 0 && a.DistanceTo(t) > _range)
                return;
            c.Frames = 0;
            int floor = a.Floor;
            _projectile.Type.Spawn(a.X, a.Y, p =>
            {
                p.Floor = floor;
                if (p is Sprite made && a is Sprite maker)
                    ZeldaGame.SpriteMakers.Set(made.Slot, maker.Slot);
                _projectile.MakeReady(p);
                var (x, y) = _ahead > 0 ? c.Track.Ahead(p, t, _speed, _ahead) : (t.X, t.Y);
                var (ox, oy) = BodyFrom(p, t);
                p.SetVelocityToward(x + ox, y + oy, _speed);
                p.FaceMovement();
            });
        }
    }

    private sealed class AllBehavior : Behavior
    {
        private readonly IBehavior[] _parts;

        public AllBehavior(IBehavior[] parts)
        {
            if (parts == null || parts.Length == 0 || parts.Any(p => p == null))
                throw new ArgumentException("parts needed, none null", nameof(parts));
            _parts = parts.ToArray();
        }

        public override void Start(Actor a) { foreach (var p in _parts) p.Start(a); }
        public override void Stop(Actor a) { foreach (var p in _parts) p.Stop(a); }
        public override void Damaged(Actor a, int amount) { foreach (var p in _parts) p.Damaged(a, amount); }
        public override void Died(Actor a) { foreach (var p in _parts) p.Died(a); }

        public override void Update(Actor a)
        {
            // the game's look runs once, for the first moving part; the others only move
            bool looked = false;
            foreach (var p in _parts)
            {
                if (!a.Exists)
                    return;
                if (p is MoveBehavior m)
                {
                    m.UpdateWithLook(a, m.GameLook && !looked);
                    looked |= m.GameLook;
                }
                else
                    p.Update(a);
            }
        }
    }

    private sealed class WhenBehavior : Behavior
    {
        private readonly Func<Actor, bool> _test;
        private readonly IBehavior _then, _otherwise;

        public WhenBehavior(Func<Actor, bool> test, IBehavior then, IBehavior otherwise) =>
            (_test, _then, _otherwise) = (test ?? throw new ArgumentNullException(nameof(test)),
                then ?? throw new ArgumentNullException(nameof(then)), otherwise);

        private sealed class Branch { public IBehavior Running; }

        public override void Update(Actor a)
        {
            var b = Data<Branch>(a);
            var want = _test(a) ? _then : _otherwise;
            if (b.Running != want)
            {
                b.Running?.Stop(a);
                b.Running = want;
                want.Start(a);
            }
            want.Update(a);
        }

        public override void Stop(Actor a)
        {
            var b = Data<Branch>(a);
            b.Running?.Stop(a);
            b.Running = null;
        }

        public override void Damaged(Actor a, int amount) => Data<Branch>(a).Running?.Damaged(a, amount);
        public override void Died(Actor a) => Data<Branch>(a).Running?.Died(a);
    }
}

/// <summary>
/// A behavior that moves the actor its own way: each frame the game's own runs for its look, attacks and hurts
/// while the actor keeps its place (<see cref="GameLook"/>), then <see cref="Steer"/> sets its speed and it steps
/// (sliding along walls) and faces the way it goes.
/// </summary>
public abstract class MoveBehavior : Behavior
{
    /// <summary>
    /// True (default): the game's own behavior runs each frame with the actor kept in place: its look, its attacks,
    /// its hurts. False: only the moves (a game sprite is then neither drawn nor hurt by the game: draw it and check
    /// its touch yourself).
    /// </summary>
    public bool GameLook { get; set; } = true;

    /// <summary>Each actor's data for the moves (a home, a timer, a point of a patrol).</summary>
    public sealed class MoveData
    {
        /// <summary>Its home, x (world pixels).</summary>
        public int HomeX;
        /// <summary>Its home, y (world pixels).</summary>
        public int HomeY;
        /// <summary>Frames left before the next change.</summary>
        public int Timer;
        /// <summary>The behavior's own counter (a waypoint, a step of a pattern).</summary>
        public int Index;
        /// <summary>The frames of the current move.</summary>
        public int Step;
        /// <summary>Its home is set (where it was first).</summary>
        public bool HasHome;
        /// <summary>A wall stopped the last step.</summary>
        public bool Blocked;
    }

    /// <summary>Sets the actor's speed this frame; <paramref name="blocked"/>: a wall stopped it last frame.</summary>
    protected abstract void Steer(Actor actor, MoveData data, bool blocked);

    /// <summary>One frame: the game's own behavior with the actor kept in place when <see cref="GameLook"/> is on, then <see cref="Steer"/>, a step that keeps out of walls, and the turn to face the way it goes.</summary>
    public override void Update(Actor actor) => UpdateWithLook(actor, GameLook);

    internal void UpdateWithLook(Actor actor, bool look)
    {
        if (look)
            actor.RunOriginal(move: false);
        if (!actor.Exists)
            return;
        if (actor is Sprite sprite && ZeldaGame.Sprite.StandsStill(sprite.Slot))   // (a menu or a text is open: only drawn)
            return;
        var d = Data<MoveData>(actor);
        Steer(actor, d, d.Blocked);
        d.Blocked = actor.Step();
        actor.FaceMovement();
    }
}
