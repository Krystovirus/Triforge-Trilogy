using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    internal Action<EventWindow> TestAttackPlanner;
    private string _combatLibrarySelection;

    private List<string> PatternUsers(string id)
    {
        var uses = _sprites.All.Concat(_sprites.Variants).Where(s => s.Combat?.PatternId == id).Select(s => s.Name + " default").ToList();
        foreach (var ev in _book?.Events ?? new())
            for (int i = 0; i < ev.Pages.Count; i++)
                if (ev.Pages[i].Combat?.PatternId == id) uses.Add($"{ev.Name}, page {i + 1}");
        return uses;
    }

    private Control EnemyAttacksPage(SpriteEntry sprite)
    {
        Action updateUsage = null;
        var inherited = _sprites.All.FirstOrDefault(s => s.Id == sprite.Id);
        var editor = new EnemyCombatSettingsEditor(this, _sprites, () => sprite.Combat, value => sprite.Combat = value,
            () => sprite.Variant > 0 ? inherited?.Combat : null, sprite.Variant > 0 ? "Use the base enemy's default" : "Use original enemy behavior",
            "Local pattern for this enemy definition", () => { SprMark(); Checkpoint(); updateUsage?.Invoke(); }, TestAttackPlanner, sprite.Id, sprite.Colors);
        var page = new StackPanel { Spacing = 12 };
        var library = new StackPanel { Spacing = 8 };
        var keys = _sprites.AttackPatterns.Keys.OrderBy(id => _sprites.AttackPatterns[id]?.Name).ToList();
        if (!keys.Contains(_combatLibrarySelection ?? "")) _combatLibrarySelection = keys.Contains(sprite.Combat?.PatternId ?? "") ? sprite.Combat?.PatternId : keys.FirstOrDefault();
        var pick = new ComboBox { Name = "EnemyPatternLibrary", ItemsSource = keys.Select(id => _sprites.AttackPatterns[id]?.Name ?? "Unreadable pattern").ToArray(),
            SelectedIndex = keys.IndexOf(_combatLibrarySelection ?? ""), HorizontalAlignment = HorizontalAlignment.Stretch };
        library.Children.Add(pick);
        var usage = EventWindow.Note(""); library.Children.Add(usage);
        var actions = new WrapPanel();
        Button Button(string name, string text, Action action) { var b = EnemyCombatSettingsEditor.Action(name, text, action); actions.Children.Add(b); return b; }
        void Done() { SprMark(); Checkpoint(); BuildDetail(); }
        async Task AddPattern(bool duplicate)
        {
            var plan = duplicate && _combatLibrarySelection != null && _sprites.AttackPatterns.TryGetValue(_combatLibrarySelection, out var found) ? found?.Copy() : EnemyAttackPlan.Preset(0);
            if (plan == null) return;
            if (duplicate) plan.Name += " copy";
            if (await EnemyAttackPlanDialog.Edit(this, plan, TestAttackPlanner, "Save creates a reusable pattern and assigns it to this enemy definition.", sprite.Id, sprite.Colors) is not { } made) return;
            string id = Guid.NewGuid().ToString("N");
            _sprites.AttackPatterns[id] = made; _combatLibrarySelection = id;
            var next = (sprite.Combat ?? (sprite.Variant > 0 ? inherited?.Combat : null))?.Copy() ?? new();
            next.Plan = null; next.PatternId = id; sprite.Combat = next; Done();
        }
        Button("EnemyPatternNew", "New pattern & assign…", async () => await AddPattern(false));
        var edit = Button("EnemyPatternEdit", "Edit shared pattern…", async () =>
        {
            if (_combatLibrarySelection == null || !_sprites.AttackPatterns.TryGetValue(_combatLibrarySelection, out var plan) || plan == null) return;
            string id = _combatLibrarySelection;
            if (await EnemyAttackPlanDialog.Edit(this, plan, TestAttackPlanner,
                $"Shared pattern: saving updates its {PatternUsers(id).Count} enemy/event assignment(s). Customize a local copy for an individual encounter.", sprite.Id, sprite.Colors) is not { } made) return;
            _sprites.AttackPatterns[id] = made; Done();
        });
        var duplicate = Button("EnemyPatternDuplicate", "Duplicate & assign…", async () => await AddPattern(true));
        var assign = Button("EnemyPatternAssign", "Use for this enemy", () =>
        {
            if (_combatLibrarySelection == null) return;
            var next = (sprite.Combat ?? (sprite.Variant > 0 ? inherited?.Combat : null))?.Copy() ?? new();
            next.PatternId = _combatLibrarySelection; next.Plan = null; sprite.Combat = next; Done();
        });
        var delete = Button("EnemyPatternDelete", "Delete unused pattern", () =>
        {
            if (_combatLibrarySelection == null || PatternUsers(_combatLibrarySelection).Count > 0) return;
            _sprites.AttackPatterns.Remove(_combatLibrarySelection); _combatLibrarySelection = null; Done();
        });
        updateUsage = () =>
        {
            bool selected = _combatLibrarySelection != null && _sprites.AttackPatterns.ContainsKey(_combatLibrarySelection);
            var users = selected ? PatternUsers(_combatLibrarySelection) : new();
            edit.IsEnabled = duplicate.IsEnabled = assign.IsEnabled = selected;
            delete.IsEnabled = selected && users.Count == 0;
            usage.Text = !selected ? "Create a pattern here, then reuse it on any enemy or event page." : users.Count == 0 ? "Unused pattern. It can be deleted; Undo restores it."
                : $"Used by {users.Count}: {string.Join(", ", users.Take(6))}" + (users.Count > 6 ? "…" : "");
        };
        pick.SelectionChanged += (_, _) => { _combatLibrarySelection = pick.SelectedIndex >= 0 ? keys[pick.SelectedIndex] : null; updateUsage(); };
        updateUsage(); library.Children.Add(actions);
        if (sprite.Variant > 0) page.Children.Add(EnemyBehaviorDonor(sprite, () => { }));
        page.Children.Add(DetailCard("Reusable attack patterns", "Shared across this project's enemies and encounters. Names can change without breaking assignments.", library));
        page.Children.Add(DetailCard("Attacks & AI", $"Default for {sprite.Name}. All placements use this unless their event page overrides it.", editor));
        return page;
    }
}
