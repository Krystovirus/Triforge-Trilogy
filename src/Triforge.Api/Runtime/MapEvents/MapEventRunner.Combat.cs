using System;
using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private sealed class EnemyControl
    {
        public IBehavior Previous, Original, Movement, Shooting, Applied;
        public EnemyWalkPresentation Walk;
    }
    private sealed record EnemyAnimation(Api.Sprite Actor, ILook Previous, IActorAnimation Playing);
    private readonly Dictionary<Api.Sprite, EnemyControl> _enemyControls = new();
    private readonly List<EnemyAnimation> _enemyAnimations = new();

    private EnemyControl ControlEnemy(Api.Sprite actor)
    {
        if (_enemyControls.TryGetValue(actor, out var state) && actor.Behavior == state.Applied) return state;
        var original = actor.ActiveBehavior ?? Behaviors.Original;
        return _enemyControls[actor] = new EnemyControl { Previous = actor.Behavior, Original = original, Movement = original, Applied = actor.Behavior };
    }

    // The walks of the enemies that events drive are read from the game once a kind (up to a tenth of a second): as their map comes in, not in
    // the middle of a fight.
    private void PrepareWalks()
    {
        bool driven = EnemyCombatSettings.InUse || _live.Any(l => l.Page?.Combat != null)
            || _book.Events.Any(e => e.Pages.Any(p => p.Commands.Any(c => c.Op is "enemybehavior" or "enemyai" or "enemyplan")));
        if (!driven) return;
        foreach (var type in _live.Where(l => l.Page is { GameBehavior: true, Sprite: >= 0 } && l.Sprite is { Kind: ActorKind.Enemy or ActorKind.Boss }).Select(l => (SpriteId)l.Page.Sprite)
            .Concat(Game.Actors.Sprites.Where(a => a.IsAlive && a.ModType == null && EnemyCombatSettings.Of(a) != null).Select(a => a.GameType)).Distinct().ToArray())
            _ = Game.Sprites[type].Pictures.Walking(Facing.Down);
    }

    private static void ApplyControl(Api.Sprite actor, EnemyControl state)
    {
        bool authored=state.Movement!=state.Original;
        state.Walk=authored?new EnemyWalkPresentation(actor):null;
        state.Applied = state.Shooting != null ? Behaviors.All(state.Movement, state.Shooting)
            : !authored ? state.Previous : state.Movement;
        actor.Behavior = state.Applied;
    }

    internal EnemyWalkPresentation NativeWalkOf(Api.Sprite actor) => actor!=null && _enemyControls.TryGetValue(actor,out var state) && state.Walk!=null
        && (actor.Behavior==state.Applied || PlanOwns(actor) && _enemyPlans.TryGetValue(actor,out var plan) && !plan.Simulation.Plan.ControlsActor) ? state.Walk : null;

    internal EnemyWalkPresentation WalkOf(Api.Sprite actor) =>
        actor!=null && PlanOwns(actor) && _enemyPlans.TryGetValue(actor,out var plan) && plan.ManeuverWalking
            ? plan.ManeuverWalk : NativeWalkOf(actor);

    private void RestoreEnemy(Api.Sprite actor)
    {
        _actorColors.Remove(actor);
        StopEnemyPlan(actor);
        if (_enemyControls.Remove(actor, out var state) && actor.Exists && actor.Behavior == state.Applied) actor.Behavior = state.Previous;
        RestoreEnemyLook(actor);
    }

    private void StopEnemyAnimation(Api.Sprite actor)
    {
        foreach (var a in _enemyAnimations.Where(a => a.Actor == actor).ToArray())
        {
            if (actor.Exists && actor.Look == a.Playing) actor.Look = a.Previous;
            _enemyAnimations.Remove(a);
        }
    }

    private void ResetCombat()
    {
        ResetEnemyDefaults();
        ResetEnemyPlans();
        foreach (var actor in _enemyControls.Keys.ToArray()) RestoreEnemy(actor);
        foreach (var a in _enemyAnimations.ToArray()) StopEnemyAnimation(a.Actor);
        ResetEnemySetup();
    }

    private void CombatFrame()
    {
        PruneEnemySetup();
        AttackPlanFrame();
        EnemyDefaultsFrame();
        foreach (var pair in _enemyControls.ToArray())
            if (!pair.Key.IsAlive || pair.Key.Behavior != pair.Value.Applied && !PlanOwns(pair.Key)) _enemyControls.Remove(pair.Key);
        foreach (var a in _enemyAnimations.ToArray())
        {
            if (!a.Actor.IsAlive || a.Actor.Look != a.Playing) { StopEnemyAnimation(a.Actor); continue; }
            // The named animation follows the same paused gameplay clock as actor behavior.
            if (!Game.World.IsPlaying || Game.Actors.AreHeld) continue;
            a.Playing.Tick();
            if (a.Playing.IsOver) StopEnemyAnimation(a.Actor);
        }
    }

    private static Shot CombatShot(int id) => id switch
    {
        -1 => Shot.Fireball,
        -2 => Shot.Bone,
        _ => Enum.IsDefined(typeof(ProjectileId), id) ? new Shot(Game.Projectiles[(ProjectileId)id]) : null,
    };

    private static void FireEnemyShot(Api.Sprite actor, Shot shot, int speed, int aim)
    {
        if (!actor.IsAlive || shot == null) return;
        int floor = actor.Floor;
        var facing = aim switch { 2 => Facing.Up, 3 => Facing.Down, 4 => Facing.Left, 5 => Facing.Right, _ => actor.Facing };
        shot.Type.Spawn(actor.X, actor.Y, p =>
        {
            p.Floor = floor;
            if (actor.Exists) ZeldaGame.SpriteMakers.Set(p.Slot, actor.Slot);
            shot.MakeReady(p);
            if (aim == 0)
            {
                var (ox, oy) = Behaviors.BodyFrom(p, Game.Link);
                p.SetVelocityToward(Game.Link.X + ox, Game.Link.Y + oy, speed);
            }
            else
            {
                p.VelocityX = facing == Facing.Left ? -speed : facing == Facing.Right ? speed : 0;
                p.VelocityY = facing == Facing.Up ? -speed : facing == Facing.Down ? speed : 0;
            }
            p.FaceMovement();
        });
    }

    private sealed partial class Interp
    {
        // Identity, not a slot number: a dead enemy's replacement is never silently targeted.
        private Api.Sprite _selectedEnemy;
        private bool _waitingAttackPlan;

        private Api.Sprite CombatActor(int id) => id == EventCombat.Selected ? _selectedEnemy : id == EventCombat.ThisEvent ? _live?.Sprite
            : id > 0 ? _r._live.FirstOrDefault(l => l.Event.Id == id)?.Sprite : null;

        private Api.Sprite CombatTarget(int id)
        {
            var actor = CombatActor(id);
            return actor is { IsAlive: true } && actor.Kind is ActorKind.Enemy or ActorKind.Boss ? actor : null;
        }

        private void CombatMiss(string message) => Game.Log.Write("Events", $"Event {_event?.Name}: {message}");

        private bool RunCombat(EventCommand c)
        {
            if (!EventCombat.IsCommand(c.Op)) return false;
            if (EventCombat.Problem(c) is { } problem) { CombatMiss($"{c.Op}: {problem}"); return true; }
            if (c.Op is "enemyselect" or "enemyspawn")
            {
                _selectedEnemy = null;
                var map = _r._map ?? MapNow();
                if (map == null) return true;
                var (ox, oy) = Origin(map);
                int x = ox + (c.Arg(1, -1) < 0 ? _event?.X ?? 0 : c.Arg(1)) * 16;
                int y = oy + (c.Arg(2, -1) < 0 ? _event?.Y ?? 0 : c.Arg(2)) * 16;
                if (c.Op == "enemyselect")
                {
                    int type = c.Arg(0, -1), radius = c.Arg(3, 3) * 16;
                    _selectedEnemy = Game.Actors.Sprites.Where(s => s.IsAlive && s.Kind is ActorKind.Enemy or ActorKind.Boss
                        && s.Floor == Game.Link.Floor && (type < 0 || (int)(SpriteVariant.Of(s)?.Base ?? s.GameType) == type) && s.DistanceTo(x, y) <= radius)
                        .OrderBy(s => s.DistanceTo(x, y)).ThenBy(s => s.Slot).FirstOrDefault();
                    if (_selectedEnemy == null) CombatMiss("no matching enemy in the selection radius");
                    return true;
                }
                int template = c.Arg(0, (int)EnemyId.Octorok);
                var variant = template >= EventCombat.VariantOffset ? SpriteVariant.Find(template - EventCombat.VariantOffset) : null;
                int baseType = variant != null ? (int)variant.Base : template;
                if (baseType < 0 || baseType > 0xF2 || Game.Sprites[(SpriteId)baseType].Kind is not (ActorKind.Enemy or ActorKind.Boss))
                { CombatMiss($"enemy template {template} is missing or is not an enemy"); return true; }
                bool ready = false;
                int floor = Game.Link.Floor;
                var actor = Game.Sprites[variant?.NativeType ?? (SpriteId)baseType].Spawn(x, y, s =>
                {
                    s.Floor = floor;
                    OwnGraphics.GiveActor(s);
                    if (variant != null) variant.GiveTo(s);
                    ready = true;
                });
                _selectedEnemy = actor;
                if (actor == null) { CombatMiss("no sprite slot available for the enemy"); return true; }
                // A variant's stats and look must be ready before the next command changes them.
                _guard = 0;
                _until = () => ready || !actor.Exists || ++_guard >= 120;
                return true;
            }
            int targetId = c.Arg(0, EventCombat.Selected);
            var pending = CombatActor(targetId);
            // Enter events can run before the native sprite's setup frame. Wait for this exact actor,
            // then retry this command once; an off-screen or removed actor cannot block forever.
            if (pending is { Exists: true } && Game.Memory.sprite_state[pending.Slot] == 8
                && pending.Kind is ActorKind.Enemy or ActorKind.Boss)
            {
                int waited = 0;
                _until = () =>
                {
                    if (pending.Exists && !pending.IsAlive && ++waited < 120) return false;
                    if (pending.IsAlive && CombatActor(targetId) == pending) _pc--;
                    else CombatMiss($"{c.Op}: enemy did not finish native setup");
                    return true;
                };
                return true;
            }
            var target = CombatTarget(targetId);
            if (target == null) { CombatMiss($"{c.Op}: target is not a living enemy (event actors must use game behavior)"); return true; }
            if (c.Op is "enemyplan" or "enemyplanstop" or "enemybehavior" or "enemyai" or "enemyshoot" or "enemypattern" or "enemyreset") _r.EnemyDefaultHandled(target);
            if (c.Op == "enemyplan")
            {
                EnemyAttackPlan.Read(c.T, out var plan, out _);
                _r.StartEnemyPlan(target, plan);
                var playing = _r._enemyPlans[target];
                if (c.Arg(1) != 0)
                {
                    _waitingAttackPlan = true;
                    _until = () => { bool done = !_r._enemyPlans.TryGetValue(target, out var current) || current != playing; if (done) _waitingAttackPlan = false; return done; };
                }
                return true;
            }
            if (c.Op == "enemyplanstop") { _r.StopEnemyPlan(target); return true; }
            if (c.Op is "enemybehavior" or "enemyai" or "enemyshoot" or "enemypattern") _r.StopEnemyPlan(target);
            if (RunEnemySetup(c, target)) return true;
            switch (c.Op)
            {
                case "enemybehavior":
                {
                    var state = _r.ControlEnemy(target);
                    int speed = c.Arg(2, 16), radius = c.Arg(3, 96);
                    state.Movement = c.Arg(1, 4) switch
                    {
                        1 => Behaviors.Still(), 2 => Behaviors.Watch(), 3 => Behaviors.Wander(speed, radius),
                        4 => Behaviors.Chase(speed), 5 => Behaviors.Hunt(speed, reach: radius), 6 => Behaviors.Flee(speed),
                        7 => Behaviors.KeepDistance(radius, radius + 32, speed), _ => state.Original,
                    };
                    ApplyControl(target, state);
                    break;
                }
                case "enemyattack": FireEnemyShot(target, CombatShot(c.Arg(1, -1)), c.Arg(2, 32), c.Arg(3)); break;
                case "enemyshoot":
                {
                    var state = _r.ControlEnemy(target);
                    int every = c.Arg(2, 60), speed = c.Arg(3, 32), range = c.Arg(4), aim = c.Arg(5), frames = 0;
                    var shot = CombatShot(c.Arg(1, -1));
                    state.Shooting = every == 0 ? null : Behavior.From(a =>
                    {
                        if (++frames < every || range > 0 && a.DistanceTo(Game.Link) > range) return;
                        frames = 0;
                        FireEnemyShot(target, shot, speed, aim);
                    });
                    ApplyControl(target, state);
                    break;
                }
                case "enemytrait":
                {
                    if (c.Arg(1) == 2) { target.Traits.Clear(); break; }
                    string id = EventCombat.Traits[c.Arg(2, 6)];
                    var trait = Game.Traits.Find(id);
                    if (trait == null) { CombatMiss($"trait {id} is unavailable"); break; }
                    if (c.Arg(1) == 1) target.Traits.Remove(trait);
                    else
                    {
                        if (id is "huge" or "tiny" && Game.Traits.Find(id == "huge" ? "tiny" : "huge") is { } other) target.Traits.Remove(other);
                        target.Traits.Add(trait);
                    }
                    break;
                }
                case "enemyreset": _r.RestoreEnemy(target); break;
            }
            return true;
        }
    }
}
