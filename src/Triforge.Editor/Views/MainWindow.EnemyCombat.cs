using Avalonia;
using Avalonia.Controls;
using Avalonia.Layout;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal Action<EventWindow> TestEnemyCombatWindow, TestEnemyPatternWindow;
    private static bool LegacyEnemySetup(EventCommand c) => c.Op == "enemyai" && string.IsNullOrEmpty(c.T)
        && c.N?.SequenceEqual(new[] { EventCombat.ThisEvent, 0, 16, 96, 256 }) == true;
    private Task<GameSprites> _combatModelLoading;
    private string _combatModelPath;

    private async Task<GameSprites> CombatModel()
    {
        if (_sprites != null) return _sprites;
        string path = _data.DataPath;
        if (_combatModelLoading == null || _combatModelPath != path) { _combatModelPath = path; _combatModelLoading = GameSprites.Load(path); }
        var task = _combatModelLoading;
        var model = await task;
        if (_data.DataPath == path) _sprites ??= model;
        if (_combatModelLoading == task) _combatModelLoading = null;
        return model;
    }

    private Control EventEnemyCombatCard(EventWindow owner, EventPage page)
    {
        if (page.Sprite < 0 || page.Sprite >= SpriteCatalog.Types.Length || SpriteCatalog.Types[page.Sprite].Kind is not (ActorKind.Enemy or ActorKind.Boss)) return new Panel();
        var summary = EventWindow.Note(page.GameBehavior ? "Loading the enemy's default…" : "Combat is disabled for this page's actor.");
        summary.Name = "EventEnemyCombatSummary";
        var button = EventWindow.Action("Attacks & AI…", async () => await EditEventEnemyCombat(owner, page), "Use the enemy's default, assign a reusable pattern, or customize this encounter.");
        button.Name = "EventEnemyCombat";
        var content = new StackPanel { Spacing = 8, Children = { summary, button } };
        if (page.Commands.Any(c => c.Op is "enemyai" or "enemybehavior" or "enemyplan" or "enemyplanstop" or "enemypattern" or "enemyshoot" or "enemyreset"))
            content.Children.Add(EventWindow.Note("This page also has enemy-control commands. They can change these settings when they run."));
        async Task Describe()
        {
            try
            {
                var model = await CombatModel();
                string source = page.Combat == null ? "Database default" : page.Combat.Plan != null ? "This encounter's local override" : "This encounter's assignment";
                var variant = model.Variants.FirstOrDefault(v => v.Variant == page.EnemyVariant && v.Id == page.Sprite);
                string enemy = variant?.Name ?? model.All.FirstOrDefault(s => s.Id == page.Sprite)?.Name ?? "Enemy";
                summary.Text = !page.GameBehavior ? "Combat is disabled. Open Attacks & AI to enable this enemy."
                    : $"{enemy} · {source}\n{EnemyCombatSettingsEditor.Summary(page.Combat ?? model.CombatDefault(page.Sprite, page.EnemyVariant), model.AttackPatterns)}";
            }
            catch (Exception error) { summary.Text = "Could not read enemy defaults: " + error.Message; }
        }
        _ = Describe();
        return Box("Attacks & AI", content);
    }

    private async Task EditEventEnemyCombat(EventWindow owner, EventPage page)
    {
        var model = await CombatModel();
        var draft = page.Combat?.Copy();
        int variantId = page.EnemyVariant;
        bool enabled = page.GameBehavior;
        var options = new List<(int Id, string Name)> { (0, "Base enemy: " + (model.All.FirstOrDefault(s => s.Id == page.Sprite)?.Name ?? page.Sprite.ToString())) };
        options.AddRange(model.Variants.Where(v => v.Id == page.Sprite).Select(v => (v.Variant, v.Name)));
        if (!options.Any(v => v.Id == variantId)) options.Add((variantId, "Missing enemy variant"));
        var window = new EventWindow("Attacks & AI · this encounter", "These settings apply while this event page is active. They do not change the enemy's database definition.", win =>
        {
            var panel = new StackPanel { Spacing = 14, Margin = new Thickness(18, 4, 18, 12) };
            var active = new CheckBox { Name = "EventEnemyCombatEnabled", Content = "Enable enemy AI and combat on this page", IsChecked = enabled };
            panel.Children.Add(active);
            var variant = win.Choice(options.Select(v => (v.Id, v.Name)), variantId, n => { variantId = n; win.Rebuild(); }); variant.Name = "EventEnemyDefinition";
            panel.Children.Add(EventWindow.Row("Enemy definition", variant));
            var settings = new EnemyCombatSettingsEditor(win, model, () => draft, value => draft = value,
                () => model.CombatDefault(page.Sprite, variantId), "Use the enemy's database default", "Local override for this encounter", null, TestEnemyPatternWindow, page.Sprite, model.Variants.FirstOrDefault(v=>v.Id==page.Sprite&&v.Variant==variantId)?.Colors ?? model.All.FirstOrDefault(v=>v.Id==page.Sprite)?.Colors) { IsEnabled = enabled };
            active.IsCheckedChanged += (_, _) => { enabled = active.IsChecked == true; settings.IsEnabled = enabled; };
            panel.Children.Add(settings);
            if (page.Commands.Any(LegacyEnemySetup)) panel.Children.Add(EventWindow.Note("Saving replaces the old Native AI setup command with these page settings. Other commands stay in place."));
            panel.Children.Add(EventWindow.Note("Create and edit reusable patterns in Database → Enemies → Attacks & AI. Saving a local copy here changes only this event page."));
            win.OkCheck = () => !enabled ? null : variantId > 0 && !model.Variants.Any(v => v.Variant == variantId && v.Id == page.Sprite)
                ? "Choose an existing enemy definition." : draft?.Problem(model.AttackPatterns);
            return new ScrollViewer { Content = panel, HorizontalScrollBarVisibility = Avalonia.Controls.Primitives.ScrollBarVisibility.Disabled };
        }) { Width = 900, Height = 800, MinWidth = 760 };
        if (TestEnemyCombatWindow != null) TestEnemyCombatWindow(window); else await window.ShowDialog(owner);
        if (!window.Ok) return;
        page.GameBehavior = enabled; page.EnemyVariant = variantId; page.Combat = draft?.Copy();
        if (enabled) page.Commands.RemoveAll(LegacyEnemySetup);
        owner.Rebuild();
    }
}
