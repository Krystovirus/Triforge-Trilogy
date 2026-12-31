using System.Text.Json;
using Triforge.Api;

namespace Triforge.Editor.Engine;

public sealed partial class GameSprites
{
    internal SortedDictionary<string, EnemyAttackPlan> AttackPatterns { get; set; } = new();

    internal EnemyCombatSettings CombatDefault(int type, int variant = 0) =>
        (variant > 0 ? Variants.FirstOrDefault(v => v.Variant == variant && v.Id == type)?.Combat : null)
        ?? All.FirstOrDefault(s => s.Id == type)?.Combat;

    private sealed record CombatSnapshot(SortedDictionary<string, EnemyAttackPlan> Patterns, EnemyCombatSettings[] Defaults);
    private string CombatJson() => JsonSerializer.Serialize(new CombatSnapshot(AttackPatterns, All.Select(s => s.Combat).ToArray()));
    private void RestoreCombat(string json)
    {
        var saved = JsonSerializer.Deserialize<CombatSnapshot>(json);
        AttackPatterns = saved.Patterns ?? new();
        for (int i = 0; i < All.Count; i++) All[i].Combat = i < saved.Defaults.Length ? saved.Defaults[i]?.Copy() : null;
    }
}
