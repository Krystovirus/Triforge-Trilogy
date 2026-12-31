using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Triforge.Api;

/// <summary>
/// How an enemy moves and attacks besides what the game makes it do: a type's (<see cref="SpriteType.Combat"/>), a variant's
/// (<see cref="SpriteVariant.Combat"/>), one place's (<see cref="EventPage.Combat"/>). The nearest one counts.
/// </summary>
public sealed class EnemyCombatSettings
{
    /// <summary>A plan it shares (<see cref="EnemyAttackPlan.Shared"/>); empty: its own.</summary>
    public string PatternId { get; set; } = "";
    /// <summary>Its own plan; null: the shared one, or none.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] public EnemyAttackPlan Plan { get; set; }
    /// <summary>How it moves: 0 as the game does, 1 rush, 2 flank, 3 circle Link, 4 keep back, 5 keep back in line, 6 retreat, 7 hide, 8 stand still, 9 watch, 10 wander, 11 hunt around obstacles.</summary>
    public int Tactic { get; set; }
    /// <summary>Its speed then (16: a pixel a frame).</summary>
    public int Speed { get; set; } = 16;
    /// <summary>The distance it keeps or walks, in pixels.</summary>
    public int Distance { get; set; } = 96;
    /// <summary>How far it sees Link, in pixels.</summary>
    [JsonIgnore(Condition = JsonIgnoreCondition.Never)] public int Sight { get; set; } = 256;

    /// <summary>Another one, the same.</summary>
    public EnemyCombatSettings Copy() => new() { PatternId = PatternId, Plan = Plan?.Copy(), Tactic = Tactic, Speed = Speed, Distance = Distance, Sight = Sight };
    /// <summary>The plan it uses among those shared; null: none.</summary>
    public EnemyAttackPlan Resolve(IReadOnlyDictionary<string, EnemyAttackPlan> patterns) => Plan ??
        (!string.IsNullOrEmpty(PatternId) && patterns.TryGetValue(PatternId, out var shared) ? shared : null);
    /// <summary>Why it cannot be used; null: it can.</summary>
    public string Problem(IReadOnlyDictionary<string, EnemyAttackPlan> patterns)
    {
        if (Tactic < 0 || Tactic >= EventCombat.Tactics.Length || Speed is < 1 or > 127 || Distance is < 16 or > 2048 || Sight is < 0 or > 4096) return "AI settings are outside their supported range.";
        if (Plan != null && !string.IsNullOrEmpty(PatternId)) return "Choose a shared pattern or a local pattern.";
        if (!string.IsNullOrEmpty(PatternId) && (!patterns.TryGetValue(PatternId, out var shared) || shared == null)) return "The assigned reusable pattern is missing. Choose another pattern or make a local one.";
        return Resolve(patterns)?.Problem();
    }

    /// <summary>What counts for an enemy of a map, its place left out; null: only what the game does.</summary>
    public static EnemyCombatSettings Of(Sprite actor) => Modding.EnemyCombatLibrary.For(actor);

    /// <summary>Some type or variant has one.</summary>
    public static bool InUse => Modding.EnemyCombatLibrary.Any;

    /// <summary>Every type as the game has it again, no shared plan left (the variants keep theirs).</summary>
    public static void ClearAll() => Modding.EnemyCombatLibrary.Clear();
}
