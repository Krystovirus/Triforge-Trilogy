using Avalonia.Controls;
using Triforge.Api;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private List<(int, string)> EnemyChoices(ParamKind kind)
    {
        List<(int, string)> Indexed(string[] names) => names.Select((s, i) => (i, s)).ToList();
        bool Enemy(int type) => type >= 0 && type < SpriteCatalog.Types.Length && SpriteCatalog.Types[type].Kind is ActorKind.Enemy or ActorKind.Boss;
        var originals = kind is ParamKind.EnemyType or ParamKind.EnemyTemplate or ParamKind.EnemyAppearance
            ? _sprites?.All.Where(s => Enemy(s.Id)).Select(s => (s.Id, s.Name)).ToList()
                ?? SpriteCatalog.Types.Select((s, i) => (i, s.Name)).Where(s => Enemy(s.i)).ToList()
            : null;
        return kind switch
        {
            ParamKind.EnemyTarget => new List<(int, string)> { (EventCombat.Selected, "Selected enemy (Select / Spawn in this event)"), (EventCombat.ThisEvent, "This event's enemy (uses game behavior)") }
                .Concat(_book.Events.Where(e => e.Pages.Any(p => p.GameBehavior && Enemy(p.Sprite))).OrderBy(e => e.Map != OpenMapKey).ThenBy(e => e.Id)
                    .Select(e => (e.Id, $"{e.Id:D3}: {EventTitle(e)} ({e.Map})"))).ToList(),
            ParamKind.EnemyType => new List<(int, string)> { (-1, "Any enemy or boss") }.Concat(originals).ToList(),
            ParamKind.EnemyTemplate => (_sprites?.Variants.Where(s => Enemy(s.Id)).Select(s => (EventCombat.VariantOffset + s.Variant, $"Enemy Studio: {s.Name}")) ?? Enumerable.Empty<(int, string)>())
                .Concat(originals.Select(s => (s.Item1, $"Base game: {s.Item2}"))).ToList(),
            ParamKind.EnemyAppearance => new List<(int, string)> { (-1, "Restore previous appearance") }.Concat(EnemyChoices(ParamKind.EnemyTemplate)).ToList(),
            ParamKind.EnemyTactic => Indexed(EventCombat.Tactics),
            ParamKind.EnemyPattern => Indexed(EventCombat.Patterns),
            ParamKind.PaletteChange => new List<(int, string)> { (0, "Apply selected colors"), (1, "Restore previous palette") },
            ParamKind.EnemyBehavior => Indexed(EventCombat.Behaviors),
            ParamKind.EnemyShot => EventCombat.Shots.Select(s => (s.Id, s.Name)).ToList(),
            ParamKind.EnemyAim => Indexed(EventCombat.Aims),
            ParamKind.EnemyTrait => Indexed(EventCombat.Traits.Select(EventCommands.Spaced).ToArray()),
            ParamKind.TraitChange => Indexed(EventCombat.TraitChanges),
            _ => null,
        };
    }

    private string EnemyCommandProblem(EventCommand c)
    {
        if (EventCombat.Problem(c) is { } why) return why;
        if (c.Op == "enemyanimation") return CueTargetProblem(c);
        if (c.Op == "enemyspawn" && !EnemyChoices(ParamKind.EnemyTemplate).Any(p => p.Item1 == c.Arg(0, (int)EnemyId.Octorok)))
            return "The enemy or Enemy Studio variant was deleted; choose an existing enemy";
        if (c.Op == "enemyappearance" && c.Arg(1) != -1 && !EnemyChoices(ParamKind.EnemyTemplate).Any(p => p.Item1 == c.Arg(1)))
            return "The appearance source was deleted; choose an existing enemy or variant";
        if (c.Op is not ("enemyselect" or "enemyspawn") && EventCombat.IsCommand(c.Op) && c.Arg(0, EventCombat.Selected) > 0
            && !EnemyChoices(ParamKind.EnemyTarget).Any(p => p.Item1 == c.Arg(0)))
            return "The target event needs a living enemy page with game behavior enabled";
        return null;
    }

    internal List<(int, string)> TestEnemyChoices(ParamKind kind) => EnemyChoices(kind);
    internal Task<bool> TestEditEnemyCommand(EventCommand c) => EditCommand(this, c, null);
}
