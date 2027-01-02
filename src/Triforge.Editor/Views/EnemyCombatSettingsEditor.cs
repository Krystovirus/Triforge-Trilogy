using Avalonia.Controls;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

internal sealed class EnemyCombatSettingsEditor : StackPanel
{
    private readonly Window _owner;
    private readonly GameSprites _model;
    private readonly Func<EnemyCombatSettings> _get, _inherited;
    private readonly Action<EnemyCombatSettings> _set;
    private readonly Action _changed;
    private readonly string _inheritLabel, _localLabel;
    private readonly Action<EventWindow> _test;
    private readonly int _previewType;
    private readonly int[] _previewColors;
    private readonly StackPanel _patterns = new() { Spacing = 10 };

    internal EnemyCombatSettingsEditor(Window owner, GameSprites model, Func<EnemyCombatSettings> get, Action<EnemyCombatSettings> set,
        Func<EnemyCombatSettings> inherited, string inheritLabel, string localLabel, Action changed, Action<EventWindow> test = null, int previewType = (int)SpriteId.GreenSwordSoldier, int[] previewColors = null)
    {
        _owner = owner; _model = model; _get = get; _set = set; _inherited = inherited;
        _inheritLabel = inheritLabel; _localLabel = localLabel; _changed = changed; _test = test; _previewType=previewType; _previewColors=previewColors;
        Name = "EnemyCombatSettings"; Spacing = 10; Refresh();
    }

    internal static string Summary(EnemyCombatSettings value, IReadOnlyDictionary<string, EnemyAttackPlan> patterns)
    {
        if (value == null) return "Native AI · no planned attack";
        string tactic = value.Tactic == 0 ? "Native AI" : EventCombat.Tactics[Math.Clamp(value.Tactic, 0, EventCombat.Tactics.Length - 1)];
        if (value.Problem(patterns) is { } error) return error;
        var plan = value.Resolve(patterns);
        return (plan?.ControlsActor == true ? "Movement held by pattern (AI paused)" : tactic) + " · "
            + (plan == null ? "no planned attack" : (value.Plan != null ? "Local: " : "Shared: ") + plan.Name);
    }

    private EnemyCombatSettings Effective() => (_get() ?? _inherited())?.Copy() ?? new();
    private void Change(EnemyCombatSettings value, bool refresh = true)
    {
        _set(value);
        if (refresh) Refresh(); else RefreshPatterns();
        _changed?.Invoke();
    }
    private static Control Field(string text, Control control) => new StackPanel { Spacing = 4, Children = { EventWindow.Note(text), control } };
    internal static Button Action(string name, string text, Action action)
    {
        var button = new Button { Name = name, Content = text, Margin = new Avalonia.Thickness(0, 0, 6, 4) };
        button.Click += (_, _) => action(); return button;
    }
    private void RefreshPatterns()
    {
        _patterns.Children.Clear();
        var value = _get();
        int mode = value == null ? 0 : value.Plan != null ? 3 : !string.IsNullOrEmpty(value.PatternId) ? 2 : 1;
        var modes = new ComboBox
        {
            Name = "EnemyCombatSource", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = new[] { new ComboBoxItem { Content = _inheritLabel }, new ComboBoxItem { Content = "Native attacks / no planned pattern" },
                new ComboBoxItem { Content = "Use a reusable pattern", IsEnabled = _model.AttackPatterns.Count > 0 }, new ComboBoxItem { Content = _localLabel } }, SelectedIndex = mode
        };
        modes.SelectionChanged += (_, _) =>
        {
            if (modes.SelectedIndex < 0) return;
            var next = Effective();
            switch (modes.SelectedIndex)
            {
                case 0: Change(null); return;
                case 1: next.PatternId = ""; next.Plan = null; break;
                case 2:
                    next.PatternId = _model.AttackPatterns.ContainsKey(next.PatternId ?? "") ? next.PatternId : _model.AttackPatterns.Keys.FirstOrDefault() ?? "";
                    next.Plan = null; break;
                case 3: next.Plan = (next.Resolve(_model.AttackPatterns) ?? EnemyAttackPlan.Preset(0)).Copy(); next.PatternId = ""; break;
            }
            Change(next);
        };
        _patterns.Children.Add(Field("Attack pattern source", modes));
        _patterns.Children.Add(EventWindow.Note((mode == 0 ? "Inherited: " : "Active settings: ") + Summary(value ?? _inherited(), _model.AttackPatterns)));
        if (mode == 2)
        {
            var keys = _model.AttackPatterns.Keys.OrderBy(id => _model.AttackPatterns[id]?.Name).ToList();
            if (!keys.Contains(value.PatternId)) keys.Insert(0, value.PatternId);
            var pick = new ComboBox { Name = "EnemySharedPattern", HorizontalAlignment = HorizontalAlignment.Stretch,
                ItemsSource = keys.Select(id => _model.AttackPatterns.TryGetValue(id, out var p) ? p?.Name ?? "Unreadable pattern" : "Missing pattern").ToArray(), SelectedIndex = keys.IndexOf(value.PatternId) };
            pick.SelectionChanged += (_, _) => { if (pick.SelectedIndex >= 0) { var next = Effective(); next.PatternId = keys[pick.SelectedIndex]; next.Plan = null; Change(next); } };
            _patterns.Children.Add(Field("Reusable pattern", pick));
            _patterns.Children.Add(EventWindow.Note("Edits to this pattern in the database are shared by its users. Customize a local copy to change only this enemy or encounter."));
        }
        var buttons = new WrapPanel();
        buttons.Children.Add(Action("EnemyCombatCustomize", mode == 3 ? "Edit / rehearse local pattern…" : "Preview / customize a local copy…", async () =>
        {
            var draft = Effective();
            if (await EnemyAttackPlanDialog.Edit(_owner, draft.Resolve(_model.AttackPatterns) ?? EnemyAttackPlan.Preset(0), _test,
                "Save keeps a local pattern for this enemy or encounter. The reusable source stays unchanged.", _previewType, _previewColors) is not { } edited) return;
            draft.Plan = edited; draft.PatternId = ""; Change(draft);
        }));
        _patterns.Children.Add(buttons);
    }

    internal void Refresh()
    {
        Children.Clear();
        RefreshPatterns();
        Children.Add(_patterns);
        var value = _get(); var effective = Effective();
        Children.Add(EventWindow.Head("AI and movement"));
        var tactics = EventCombat.Tactics.ToArray(); tactics[0] = "Native enemy AI";
        var ai = new ComboBox { Name = "EnemyCombatTactic", ItemsSource = tactics, SelectedIndex = effective.Tactic, HorizontalAlignment = HorizontalAlignment.Stretch };
        ai.SelectionChanged += (_, _) => { if (ai.SelectedIndex >= 0) { var next = Effective(); next.Tactic = ai.SelectedIndex; Change(next); } };
        Children.Add(Field("Tactic", ai));
        Children.Add(EventWindow.Note(EventCombat.TacticHelp[Math.Clamp(effective.Tactic, 0, EventCombat.TacticHelp.Length - 1)]));
        var plan = effective.Resolve(_model.AttackPatterns);
        if (effective.Tactic != 0 || plan?.ControlsActor == true)
        {
            bool lunges = plan?.Phases.Any(p => p.Kind == AttackPhaseKind.Melee && p.Melee == MeleePattern.Lunge) == true;
            var native = Action("EnemyCombatKeepNativeMovement", "Keep native movement & animation", () =>
            {
                var next = Effective(); next.Tactic = 0;
                if (next.Resolve(_model.AttackPatterns) is { ControlsActor: true } held)
                {
                    next.Plan = held.Copy(); next.Plan.ControlsActor = false; next.PatternId = "";
                }
                Change(next);
            });
            native.IsEnabled = !lunges;
            Children.Add(native);
            Children.Add(EventWindow.Note(lunges ? "This pattern contains a lunge, which needs movement control. Edit the pattern to remove the lunge before restoring native movement."
                : "Keeps this enemy's own movement and animations. If the shared pattern holds movement, this makes a local copy; other enemies keep their settings."));
        }
        var numbers = new WrapPanel();
        void Number(string name, string label, int number, int min, int max, Action<EnemyCombatSettings, int> set, bool enabled = true)
        {
            var box = new NumericUpDown { Name = name, Value = number, Minimum = min, Maximum = max, FormatString = "0", Width = 140, IsEnabled = effective.Tactic != 0 && enabled };
            box.ValueChanged += (_, _) => { if (box.Value is { } n) { var next = Effective(); set(next, (int)n); Change(next, false); } };
            var field = Field(label, box); field.Margin = new Avalonia.Thickness(0, 0, 10, 0); numbers.Children.Add(field);
        }
        Number("EnemyCombatSpeed", "Speed (16 = 1 px/frame)", effective.Speed, 1, 127, (p, n) => p.Speed = n);
        Number("EnemyCombatDistance", "Preferred distance (px)", effective.Distance, 16, 2048, (p, n) => p.Distance = n);
        Number("EnemyCombatSight", "Sight (0 = always aware)", effective.Sight, 0, 4096, (p, n) => p.Sight = n, effective.Tactic is > 0 and < 8);
        Children.Add(numbers);
        Children.Add(EventWindow.Note("A pattern with Control enemy movement enabled takes over movement while it runs. Turn that off in the pattern to combine it with these tactics."));
        if (value?.Problem(_model.AttackPatterns) is { } error) Children.Add(new TextBlock { Text = error, Foreground = Brushes.Salmon, TextWrapping = TextWrapping.Wrap });
    }
}
