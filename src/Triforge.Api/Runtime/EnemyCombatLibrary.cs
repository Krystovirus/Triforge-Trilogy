using System.Collections.Generic;
using Triforge.Api;

namespace Triforge.Modding;

/// <summary>The attacks given to the types and the variants of enemies, and the plans they share.</summary>
internal static class EnemyCombatLibrary
{
    internal static readonly Dictionary<string, EnemyAttackPlan> Patterns = new();
    private static readonly Dictionary<SpriteId, EnemyCombatSettings> s_types = new();
    private static bool s_variants;

    internal static bool Any => s_types.Count > 0 || s_variants;

    internal static EnemyCombatSettings OfType(SpriteId type) => s_types.GetValueOrDefault(type);

    internal static void SetType(SpriteId type, EnemyCombatSettings combat)
    {
        if (combat == null) s_types.Remove(type); else s_types[type] = combat;
    }

    internal static void VariantHasOne() => s_variants = true;

    internal static void Clear()
    {
        Patterns.Clear();
        s_types.Clear();
        s_variants = false;
    }

    internal static EnemyCombatSettings For(Api.Sprite actor) => SpriteVariants.Of(actor) is { } v ? v.Combat ?? OfType(v.Base) : OfType(actor.GameType);
}
