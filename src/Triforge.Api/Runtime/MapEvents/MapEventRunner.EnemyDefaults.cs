using System.Collections.Generic;
using System.Linq;
using Triforge.Api;

namespace Triforge.Modding;

internal sealed partial class MapEventRunner
{
    private readonly HashSet<Api.Sprite> _enemyDefaultsSeen = new();
    private string _enemyDefaultsMap;
    private static IReadOnlyDictionary<string, EnemyAttackPlan> Plans => (IReadOnlyDictionary<string, EnemyAttackPlan>)EnemyAttackPlan.Shared;

    private void ResetEnemyDefaults() { _enemyDefaultsSeen.Clear(); _enemyDefaultsMap = null; }
    private void CheckEnemyDefaultsMap()
    {
        if (_enemyDefaultsMap == _map) return;
        _enemyDefaultsSeen.Clear(); _enemyDefaultsMap = _map;
    }
    private void EnemyDefaultHandled(Api.Sprite actor) { CheckEnemyDefaultsMap(); _enemyDefaultsSeen.Add(actor); }

    private Api.Sprite SpawnNativeEventActor(Live live, EventPage page, int x, int y)
    {
        var variant = page.EnemyVariant > 0 ? SpriteVariant.Find(page.EnemyVariant) : null;
        if (variant?.Base == (SpriteId)page.Sprite) return variant.Spawn(x, y,actor=>{if(page.Material!=null)actor.Material=page.Material;});
        if (page.EnemyVariant > 0)
            Game.Log.Write("Enemies", $"Event {live.Event.Name}: enemy variant {page.EnemyVariant} is missing or has a different base enemy.");
        return Game.Sprites[(SpriteId)page.Sprite].Spawn(x,y,actor=>{OwnGraphics.GivePlacedActor(actor);if(page.Material!=null)actor.Material=page.Material;});
    }

    private void EnemyDefaultsFrame()
    {
        if (!Game.World.IsPlaying || Game.Actors.AreHeld) return;
        CheckEnemyDefaultsMap();
        _enemyDefaultsSeen.RemoveWhere(a => !a.Exists);
        if (!EnemyCombatSettings.InUse && !_live.Any(l => l.Page?.Combat != null || l.Page?.EnemyVariant > 0)) return;
        foreach (var actor in Game.Actors.Sprites.Where(a => a.IsAlive && a.ModType == null && a.Kind is ActorKind.Enemy or ActorKind.Boss).ToArray())
        {
            // Native setup, dying and stunned frames must finish before installing a behavior.
            if (Game.Memory.sprite_state[actor.Slot] != 9 || !_enemyDefaultsSeen.Add(actor)) continue;
            var live = _live.FirstOrDefault(l => l.Sprite == actor);
            if (live?.Page is { GameBehavior: false }) continue;
            var combat = live?.Page?.Combat ?? EnemyCombatSettings.Of(actor);
            if (combat == null) continue;
            if (combat.Problem(Plans) is { } error)
            { Game.Log.Write("Enemies", $"{actor.GameType}: {error}"); continue; }
            var state = ControlEnemy(actor);
            state.Movement = CombatMovement(combat.Tactic, combat.Speed, combat.Distance, combat.Sight, state.Original);
            ApplyControl(actor, state);
            if (combat.Resolve(Plans) is { } plan) StartEnemyPlan(actor, plan);
        }
    }

    private static IBehavior CombatMovement(int tactic, int speed, int distance, int sight, IBehavior original)
    {
        if (tactic >= 8) return tactic switch
        {
            8 => Behaviors.Still(), 9 => Behaviors.Watch(), 10 => Behaviors.Wander(speed, distance),
            11 => Behaviors.Hunt(speed, reach: distance), _ => original,
        };
        var move = tactic switch
        {
            1 => Tactics.Rush(speed), 2 => Tactics.Flank(speed, distance), 3 => Tactics.Surround(speed, distance, 4),
            4 => Tactics.KeepBack(distance, distance + 32, speed), 5 => Tactics.KeepBack(distance, distance + 32, speed, inLine: true),
            6 => Tactics.Retreat(speed, distance), 7 => Tactics.Hide(speed, distance), _ => null,
        };
        return move == null ? original : new Squad(move) { Sight = sight, Range = System.Math.Max(256, System.Math.Max(sight, distance + 64)), Idle = Behaviors.Watch() };
    }
}
