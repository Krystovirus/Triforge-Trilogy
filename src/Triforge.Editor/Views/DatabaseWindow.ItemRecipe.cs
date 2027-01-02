using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Api;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    private enum RecipePart { Add, Action, Weapon, Combat, Terrain, Tool, Practical, Effects, Summon, Appearance }
    private sealed record RecipeRow(RecipePart Part, string Label, string Detail);
    private RecipePart? _recipeSelection;
    private int _recipeItem = -1;

    private IEnumerable<RecipeRow> RecipeRows(GameSprites.OwnItem item)
    {
        if (!string.IsNullOrEmpty(item.Does))
        {
            if (item.Does == "effect" && item.Effect is { } cast)
            {
                var contact = new List<string>();
                if (cast.Shape == ItemCast.Hook) contact.Add("Pull to hookable terrain");
                if (cast.Pierce && cast.Shape != ItemCast.Hook) contact.Add("Pass through enemies");
                if (cast.Damage > 0) contact.Add($"{cast.Damage} damage");
                if(cast.Flight!=ItemFlight.Straight)contact.Add(cast.Flight.ToString());
                if(cast.ShotGap>0)contact.Add($"staggered {cast.ShotGap}f");
                if (!string.IsNullOrEmpty(cast.Status)) contact.Add(Game.Statuses.Find(cast.Status)?.Name ?? cast.Status);
                if (cast.ReelPickups) contact.Add("reel pickups");
                if (cast.CreateBlock) contact.Add("create a block");
                contact.AddRange(GroundActions.Where(x => cast.Terrain.HasFlag(x.Work)).Select(x => x.Name));
                yield return new(RecipePart.Action, $"{ItemEffectArt.Find(cast.Element).Name} · {ItemEffect.ShapeName(cast.Shape)}",
                    contact.Count == 0 ? "Cast" : string.Join(" · ", contact));
            }
            else if (item.Does == "common")
            {
                var ev = ItemCommon(item);
                yield return new(RecipePart.Action, "Run event commands", ev == null ? "Choose or write commands" : $"{ev.Name} · {ev.Commands.Count} commands");
            }
            else yield return new(RecipePart.Action, kOwnDoes.FirstOrDefault(a => a.Does == item.Does).Words ?? item.Does, "Game action");
        }
        if (item.Parts is not { } p) yield break;
        if (p.Stroke != ItemStroke.None) yield return new(RecipePart.Weapon, string.Join(" → ",new[]{p.Stroke,p.FollowUp,p.Finisher}.Where(x=>x!=ItemStroke.None)), $"Weapon · {p.StrokeReach} px reach");
        if (p.Deflect && p.Stroke != ItemStroke.None) yield return new(RecipePart.Combat, "Deflect incoming shots", "During the weapon stroke");
        if (p.GatherRadius > 0) yield return new(RecipePart.Tool, "Gather pickups", $"{p.GatherRadius} px around the player");
        if (p.Terrain != 0) yield return new(RecipePart.Terrain, "Work the terrain", string.Join(" · ", GroundActions.Where(x => p.Terrain.HasFlag(x.Work)).Select(x => x.Name)));
        if (p.Hearts > 0 || p.Magic > 0) yield return new(RecipePart.Practical, "Restore health or magic", $"{p.Hearts} {(p.Hearts == 1 ? "heart" : "hearts")} · {p.Magic} magic");
        if (p.Summon is { } ally) yield return new(RecipePart.Summon, string.IsNullOrWhiteSpace(ally.Name) ? "Summon an ally" : "Summon " + ally.Name, Enum.IsDefined(ally.Ability) ? AllyAbilityNames[(int)ally.Ability] : ally.Ability.ToString());
        if (p.Flair is { } f) yield return new(RecipePart.Effects, "Release and impact visuals", $"{ItemEffectArt.Find(f.Element).Name} · {f.Release} / {f.Impact}");
    }

    // Preserve generated or explicitly imported artwork when the recipe changes. Game artwork
    // stays a runtime preview until the author selects it in Appearance; never silently bake it
    // into a shareable project. The palette is still applied once.
    private bool KeepRecipeSprite(GameSprites.OwnItem item)
    {
        if (!string.IsNullOrEmpty(item.Icon) || string.IsNullOrEmpty(item.Does) && item.Parts?.Any != true) return true;
        if (_sprites.ItemArt.Menu(item.Does, item.Effect, item.Parts) != null) return true;
        try { item.Icon = WriteItemIcon(ItemIconPixels(item)); return true; }
        catch (Exception e) { _ = Dialogs.Ask(this, "Could not keep the inventory sprite", e.Message, "OK"); return false; }
    }

    private sealed class ItemRecipe
    {
        private readonly DatabaseWindow _db;
        private readonly GameSprites.OwnItem _item;
        private readonly Action<string> _subtitle;
        private readonly StackPanel _rows = new() { Spacing = 5 };
        private readonly StackPanel _settings = new() { Spacing = 9 };
        private TextBlock _heading;
        private readonly Dictionary<RecipePart, (TextBlock Label, TextBlock Detail)> _labels = new();
        private readonly ScrollViewer _rowsScroll, _settingsScroll;
        private readonly Grid _body = new();
        private int _layout = -1;
        internal Control View { get; }

        internal ItemRecipe(DatabaseWindow db, GameSprites.OwnItem item, Action<string> subtitle)
        {
            (_db, _item, _subtitle) = (db, item, subtitle);
            var bar = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 12, Margin = new Thickness(0, 0, 0, 7),
                Children = { new TextBlock { Text = "On use", FontSize = 23, FontWeight = FontWeight.Bold, VerticalAlignment = VerticalAlignment.Center },
                    Button("AddRecipePart", "+ Add behavior", () => Select(RecipePart.Add)) } };
            _rowsScroll = Scroll(_rows);
            _settingsScroll = Scroll(_settings);
            _body.Children.Add(_rowsScroll);
            _body.Children.Add(_settingsScroll);
            Arrange(610);
            _body.SizeChanged += (_, e) => Arrange(e.NewSize.Width);
            var panel = new DockPanel();
            panel.Children.Add(Docked(bar, Dock.Top));
            panel.Children.Add(_body);
            View = panel;
            var available = db.RecipeRows(item).ToList();
            var selected = db._recipeSelection;
            Select(selected.HasValue && (selected is RecipePart.Appearance or RecipePart.Add || available.Any(r => r.Part == selected))
                ? selected.Value : available.FirstOrDefault()?.Part ?? RecipePart.Add);
        }

        private static ScrollViewer Scroll(Control content) => new() { Content = content, HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled };
        private static Button Button(string name, string text, Action click)
        {
            var button = new Button { Name = name, Content = text };
            button.Click += (_, _) => click();
            return button;
        }

        private void Arrange(double width)
        {
            int layout = width < 420 ? 0 : width < 610 ? 1 : 2;
            if (_layout == layout) return;
            _layout = layout;
            bool compact = layout == 0;
            _body.ColumnDefinitions = new ColumnDefinitions(layout switch { 0 => "*", 1 => "0.68*,1.32*", _ => "0.78*,1.22*" });
            _body.RowDefinitions = new RowDefinitions(compact ? "0.38*,0.62*" : "*");
            _body.ColumnSpacing = 12;
            _body.RowSpacing = 8;
            Grid.SetColumn(_settingsScroll, compact ? 0 : 1);
            Grid.SetRow(_settingsScroll, compact ? 1 : 0);
        }

        private void ShowRows(RecipePart part, List<RecipeRow> rows)
        {
            _rows.Children.Clear();
            _labels.Clear();
            foreach (var row in rows)
            {
                var label = new TextBlock { Text = row.Label, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap };
                var detail = EventWindow.Note(row.Detail);
                var button = new Button { Name = "Recipe" + row.Part, Background = row.Part == part ? Ui.Sel : Ui.Island,
                    BorderBrush = row.Part == part ? Ui.Gold : Ui.Line, BorderThickness = new Thickness(1),
                    HorizontalAlignment = HorizontalAlignment.Stretch, HorizontalContentAlignment = HorizontalAlignment.Stretch,
                    Padding = new Thickness(8, 6), Content = new StackPanel { Spacing = 2, Children = { label, detail } } };
                button.Click += (_, _) => Select(row.Part);
                _labels.Add(row.Part, (label, detail));
                _rows.Children.Add(button);
            }
            if (_labels.Count == 0)
            {
                _rows.Children.Add(EventWindow.Note("Nothing happens on use yet. Choose a behavior to add."));
            }
            var cost = new NumericUpDown { Name = "InventoryMagicCost", Minimum = 0, Maximum = 128, Value = _item.Magic, Width = 103,
                IsEnabled = _labels.Count > 0, HorizontalAlignment = HorizontalAlignment.Left, FormatString = "0" };
            cost.ValueChanged += (_, _) => { if (cost.Value is decimal v && (int)v != _item.Magic) { _item.Magic = (int)v; _db.Checkpoint(); } };
            _rows.Children.Add(new WrapPanel { ItemSpacing = 10, LineSpacing = 3, Children = {
                new TextBlock { Text = "Magic cost", VerticalAlignment = VerticalAlignment.Center }, cost } });
        }

        internal void Select(RecipePart part)
        {
            _db._recipeSelection = part;
            ShowRows(part, _db.RecipeRows(_item).ToList());
            _heading = null;
            _settingsScroll.Offset = default;
            _settings.Children.Clear();
            if (part == RecipePart.Add) { Catalog(); return; }
            if (part == RecipePart.Appearance)
            {
                _settings.Children.Add(_db.ItemAppearance(_item));
                _settings.Children.Add(_db.RecipeGameSprite(_item));
                return;
            }
            var heading = new DockPanel();
            var remove = Button("RemoveRecipe" + part, "Remove", () => Remove(part));
            ToolTip.SetTip(remove, part == RecipePart.Weapon && _item.Parts.Deflect ? "Remove the stroke and its deflection." : "Remove this behavior from the item.");
            heading.Children.Add(Docked(remove, Dock.Right));
            if (!_labels.TryGetValue(part, out var selected)) { Catalog(); return; }
            _heading = PartHeading(selected.Label.Text);
            heading.Children.Add(_heading);
            _settings.Children.Add(heading);
            if (part == RecipePart.Action) ActionSettings();
            else _db.RecipePartSettings(_settings, _item, part, Updated, () => Rebuild(RecipePart.Weapon));
        }

        private void Updated()
        {
            var rows = _db.RecipeRows(_item).ToList();
            var selected = _db._recipeSelection ?? RecipePart.Add;
            if (!_labels.Keys.SequenceEqual(rows.Select(r => r.Part)))
            {
                if (rows.Count == 0) _item.Magic = 0;
                ShowRows(selected, rows);
            }
            else
            {
                foreach (var row in rows)
                {
                    var text = _labels[row.Part];
                    text.Label.Text = row.Label;
                    text.Detail.Text = row.Detail;
                }
            }
            if (_heading != null && _labels.TryGetValue(selected, out var focus)) _heading.Text = focus.Label.Text;
            _subtitle(_db.OwnDoesWords(_item));
        }

        private void Rebuild(RecipePart next)
        {
            if (_item.Parts?.Any != true) _item.Parts = null;
            if (string.IsNullOrEmpty(_item.Does) && _item.Parts == null) _item.Magic = 0;
            _db._recipeSelection = next;
            _db.Checkpoint();
            _db.ShowItems();
        }

        private void Catalog()
        {
            _settings.Children.Add(PartHeading("Add a behavior"));
            if (string.IsNullOrEmpty(_item.Does))
            {
                AddChoice("AddRecipeCast", "Cast a projectile, beam, cone or grapple", () => SetAction("effect"));
                AddChoice("AddRecipeGameAction", "Use a game action", () => SetAction("arrow"));
                AddChoice("AddRecipeCommands", "Run event commands", () => SetAction("common"));
            }
            else _settings.Children.Add(Button("ChangeRecipeAction", "Change primary action…", () => Select(RecipePart.Action)));
            foreach (var (part, title) in new[] { (RecipePart.Weapon, "Swing a weapon"), (RecipePart.Combat, "Deflect incoming shots"),
                (RecipePart.Tool, "Gather pickups"), (RecipePart.Terrain, "Work the terrain"), (RecipePart.Practical, "Restore health or magic"),
                (RecipePart.Summon, "Summon an ally"), (RecipePart.Effects, "Play release and impact visuals") })
            {
                if (_labels.ContainsKey(part)) continue;
                bool addsStroke = part == RecipePart.Combat && (_item.Parts?.Stroke ?? ItemStroke.None) == ItemStroke.None;
                AddChoice("AddItemPart" + part, addsStroke ? title + " with a slash" : title, () => Add(part));
            }
        }

        private void AddChoice(string name, string label, Action add)
        {
            var button = Button(name, label, add);
            button.HorizontalAlignment = HorizontalAlignment.Stretch;
            button.HorizontalContentAlignment = HorizontalAlignment.Left;
            _settings.Children.Add(button);
        }

        private void SetAction(string action)
        {
            if (_item.Does == action) return;
            if (action.Length > 0 && !_db.KeepRecipeSprite(_item)) return;
            _item.Does = action;
            if (action == "effect") _item.Effect ??= ItemEffect.Preset(0);
            Rebuild(action.Length == 0 ? RecipePart.Add : RecipePart.Action);
        }

        private void Add(RecipePart part)
        {
            if (!_db.IsEnabled) return;
            if (!_db.KeepRecipeSprite(_item)) return;
            var p = _item.Parts ??= new ItemParts();
            switch (part)
            {
                case RecipePart.Weapon: p.Stroke = ItemStroke.Thrust; break;
                case RecipePart.Combat: if (p.Stroke == ItemStroke.None) p.Stroke = ItemStroke.Slash; p.Deflect = true; break;
                case RecipePart.Terrain: p.Terrain = ToolWork.Grass | ToolWork.Bushes; break;
                case RecipePart.Tool: p.GatherRadius = 28; break;
                case RecipePart.Practical: p.Hearts = 1; break;
                case RecipePart.Effects: p.Flair = new() { Element = _item.Effect?.Element ?? "lightning" }; break;
                case RecipePart.Summon: p.Summon = new() { WhileEquipped = p.Stroke != ItemStroke.None }; break;
            }
            Rebuild(part);
        }

        private void Remove(RecipePart part)
        {
            var p = _item.Parts;
            switch (part)
            {
                case RecipePart.Action: _item.Does = ""; break;
                case RecipePart.Weapon: p.Stroke = p.FollowUp = p.Finisher = ItemStroke.None; p.Deflect = false; break;
                case RecipePart.Combat: p.Deflect = false; break;
                case RecipePart.Terrain: p.Terrain = ToolWork.None; break;
                case RecipePart.Tool: p.GatherRadius = 0; break;
                case RecipePart.Practical: p.Hearts = p.Magic = 0; break;
                case RecipePart.Effects: p.Flair = null; break;
                case RecipePart.Summon: p.Summon = null; break;
            }
            Rebuild(_db.RecipeRows(_item).FirstOrDefault()?.Part ?? RecipePart.Add);
        }

        private void ActionSettings()
        {
            var action = PartChoice("InventoryItemAction", kOwnDoes.Select(a => a.Words), Array.FindIndex(kOwnDoes, a => a.Does == _item.Does),
                i => SetAction(kOwnDoes[i].Does));
            action.PlaceholderText = _item.Does;
            _settings.Children.Add(RowOf("Primary action", action));
            if (_item.Does == "effect")
            {
                var editor = new ItemEffectDesigner(_item.Effect ?? ItemEffect.Preset(0),
                    _db._sprites.More.OwnItems.Where(i => i.Id != _item.Id && i.Effect != null).ToList())
                    { SpriteFile = _db.TestEffectSprite, PickSprite = _db.PickInventorySprite, InventoryPixels = () => _db.ItemIconPixels(_item),
                        GameArt = _db._sprites.ItemArt, Palette = _item.Palette };
                var host = new ContentControl();
                void Show() => host.Content = editor.Build(_db, Show, effect => { _item.Effect = effect; Updated(); });
                _settings.Children.Add(_db.DesignItemEffectButton(_item));
                Show();
                _settings.Children.Add(host);
            }
            if (_item.Does != "common") return;
            var ev = _db.ItemCommon(_item);
            var edit = new Button { Name = "EditInventoryBehavior", Content = ev == null ? "Write commands…" : "Edit commands…", IsEnabled = _db.EditInventoryCommands != null };
            edit.Click += async (_, _) => await _db.ChangeItemCommands(_item);
            _settings.Children.Add(edit);
            if (_db._book?.Common is { Count: > 0 } events)
            {
                var entries = events.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Id).ToList();
                var shared = PartChoice("InventorySharedEvent", entries.Select(e => $"{e.Name} · #{e.Id}"), entries.FindIndex(e => e.Id == _item.Common),
                    i => { _item.Common = entries[i].Id; Rebuild(RecipePart.Action); });
                shared.PlaceholderText = _item.Common > 0 ? $"Event #{_item.Common} unavailable" : "Choose an existing event…";
                _settings.Children.Add(RowOf("Shared event", shared));
            }
            if (ev != null)
                foreach (var cmd in ev.Commands) _settings.Children.Add(EventWindow.Note(EventCommands.Describe(cmd, _db._book)));
        }
    }
}
