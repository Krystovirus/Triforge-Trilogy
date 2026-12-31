using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Platform.Storage;
using Triforge.Api;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

public sealed partial class DatabaseWindow
{
    internal bool CanPlaceInventoryChest { get; set; }
    internal int InventoryChestReward { get; private set; }
    internal Func<Window, Task<uint[]>> PickInventorySprite { get; set; }
    internal Func<int, Task<string>> TryInventoryItem { get; set; }
    internal Task PendingItemTrial { get; private set; } = Task.CompletedTask;
    internal Func<Window, string, CommonEvent, Task<bool>> EditInventoryCommands { get; set; }
    internal string TestOwnIcon;

    private int _ownItem = -1;
    private const int ItemIconSize = 16;

    private static readonly (string Does, string Words)[] kOwnDoes =
    {
        ("", "No use action"),
        ("arrow", "Shoot an arrow"), ("bomb", "Place a bomb"), ("firerod", "Fire rod shot"),
        ("icerod", "Ice rod shot"), ("somaria", "Create a Somaria block"), ("blast", "Blast in front of Link"),
        ("common", "Run event commands"), ("effect", "Elemental effect"),
    };

    private static string OwnItemName(GameSprites.OwnItem item) => string.IsNullOrWhiteSpace(item.Name) ? $"Item {item.Id}" : item.Name;
    private CommonEvent ItemCommon(GameSprites.OwnItem item) => _book?.Common.FirstOrDefault(e => e.Id == item.Common);

    private string OwnDoesWords(GameSprites.OwnItem item) => item.Does == "common"
        ? ItemCommon(item)?.Name ?? "Choose its use commands"
        : item.Does == "" && item.Parts?.Any == true ? PartsSummary(item.Parts)
        : kOwnDoes.FirstOrDefault(d => d.Does == item.Does).Words ?? "Unknown action";

    private Control ItemSections(bool inventory)
    {
        var tabs = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6 };
        var own = new ToggleButton { Content = "Inventory items", IsChecked = inventory, Classes = { "pill" } };
        var stock = new ToggleButton { Content = "Game item settings", IsChecked = !inventory, Classes = { "pill" } };
        own.Click += (_, _) => { _item = -1; ShowItems(); };
        stock.Click += (_, _) => { _ownItem = -1; _item = Math.Max(0, _item); ShowItems(); };
        tabs.Children.Add(own);
        tabs.Children.Add(stock);
        return tabs;
    }

    private void ShowInventoryItems()
    {
        var definitions = _sprites.More.OwnItems;
        _ownItem = definitions.Count > 0 ? Math.Clamp(_ownItem, 0, definitions.Count - 1) : -1;
        var rows = definitions.Select(item => (OwnItemName(item), OwnDoesWords(item), OwnIcon(item), true)).ToList();
        var listActions = new StackPanel { Spacing = 8, Children = { ItemSections(inventory: true), NewInventoryItemButton() } };
        TextBlock label = null;
        var detail = _ownItem >= 0
            ? OwnItemDetail(definitions[_ownItem], name => { if (label != null) label.Text = name + "  ●"; })
            : DetailCard("Your inventory items", "Give them out in chests or through event commands.",
                EventWindow.Note("Create an item to choose its sprite and set what happens when Link uses it."));
        ListAndDetail("Items", "", rows, _ownItem, index => { _ownItem = index; ShowInventoryItems(); }, detail, listActions, chosen => label = chosen);
    }

    private Control OwnItemDetail(GameSprites.OwnItem item, Action<string> updateListName)
    {
        var name = new TextBox { Name = "InventoryItemName", Text = item.Name, MaxLength = 16, MinWidth = 180, MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left };
        var heading = new TextBlock { Text = OwnItemName(item), Classes = { "title" }, FontSize = 24, TextWrapping = TextWrapping.Wrap };
        name.TextChanged += (_, _) =>
        {
            item.Name = name.Text ?? "";
            heading.Text = OwnItemName(item);
            updateListName(heading.Text);
            _sprites.NameOwnItems();
        };
        name.LostFocus += (_, _) => Checkpoint();

        int uses = InventoryItemReferences().Count(id => id == item.Id);
        var trial = new Button { Name = "TryInventoryItem", Content = "Try this item", IsEnabled = TryInventoryItem != null, Classes = { "gold" } };
        const string keys = "Default keyboard controls are A to use, Enter to open or close the inventory, and arrow keys to choose.";
        var trialNote = EventWindow.Note("Practice includes all your project’s items. " + keys);
        trial.Click += async (_, _) =>
        {
            trial.IsEnabled = false;
            trialNote.Text = "Preparing the playtest…";
            try { await (PendingItemTrial = StartTrial()); }
            finally { trial.IsEnabled = true; }
        };
        async Task StartTrial()
        {
            trialNote.Text = await TryInventoryItem(item.Id) ?? $"{OwnItemName(item)} is equipped. {keys}";
        }
        var duplicate = new Button { Content = "Duplicate" };
        duplicate.Click += (_, _) => { if (NewOwnItem(item)) ShowItems(); };
        var remove = new Button { Name = "RemoveInventoryItem", Content = "Remove", IsEnabled = uses == 0 };
        ToolTip.SetTip(remove, uses > 0 ? "Remove the event commands that use this item first." : "Remove this unused item. Undo brings it back.");
        remove.Click += (_, _) =>
        {
            _sprites.More.OwnItems.Remove(item);
            _sprites.NameOwnItems();
            Checkpoint();
            ShowItems();
        };
        return new StackPanel
        {
            Spacing = 12,
            Children =
            {
                heading,
                new WrapPanel { ItemSpacing = 8, LineSpacing = 6, Children = { trial, ItemPaletteButton(item), PlaceInventoryChestButton(item), duplicate, remove } },
                trialNote,
                DetailCard("Name in the inventory", "Up to 16 letters A–Z and spaces.", name),
                ItemPartsCard(item),
                ItemAppearance(item),
                ItemBehavior(item),
            },
        };
    }

    private Control ItemBehavior(GameSprites.OwnItem item)
    {
        var behavior = ItemCommon(item);
        bool custom = item.Does == "common";
        var action = new ComboBox { Name = "InventoryItemAction", MinWidth = 245, HorizontalAlignment = HorizontalAlignment.Left,
            ItemsSource = kOwnDoes.Select(d => d.Does == "" && item.Parts?.Any == true ? "Use the item parts only" : d.Words).ToArray(),
            SelectedIndex = Math.Max(0, Array.FindIndex(kOwnDoes, d => d.Does == item.Does)) };
        action.SelectionChanged += (_, _) =>
        {
            if (action.SelectedIndex < 0 || kOwnDoes[action.SelectedIndex].Does == item.Does) return;
            item.Does = kOwnDoes[action.SelectedIndex].Does;
            if (item.Does == "effect") item.Effect ??= ItemEffect.Preset(0);
            if (item.Does.Length == 0 && item.Parts?.Any != true) item.Magic = 0;
            Checkpoint();
            ShowItems();
        };
        var edit = new Button { Name = "EditInventoryBehavior", Content = custom && behavior != null ? "Edit commands…" : "Write commands…",
            IsEnabled = EditInventoryCommands != null, HorizontalAlignment = HorizontalAlignment.Left };
        edit.Click += async (_, _) => await ChangeItemCommands(item);
        var content = new StackPanel { Spacing = 8, Children = { action } };
        if (item.Does == "effect" && item.Effect is { } current)
            content.Children.Add(EventWindow.Note($"{ItemEffectArt.Find(current.Element).Name} · {ItemEffect.ShapeName(current.Shape)}"));
        content.Children.Add(DesignItemEffectButton(item));
        content.Children.Add(edit);

        if (custom && behavior != null)
        {
            int count = behavior.Commands.Count;
            content.Children.Add(EventWindow.Note($"{behavior.Name} · {count} {(count == 1 ? "command" : "commands")}"));
        }
        else if (custom && item.Common > 0)
            content.Children.Add(EventWindow.Note($"Event #{item.Common} is unavailable. Write commands or choose another shared event."));
        if (custom && _book?.Common is { Count: > 0 } events)
        {
            var entries = events.OrderBy(e => e.Name, StringComparer.OrdinalIgnoreCase).ThenBy(e => e.Id).ToList();
            var shared = new ComboBox { Name = "InventorySharedEvent", PlaceholderText = "Choose an existing event…", MinWidth = 225,
                ItemsSource = entries.Select(e => $"{e.Name} · #{e.Id}").ToList(), SelectedIndex = entries.FindIndex(e => e.Id == item.Common) };
            shared.SelectionChanged += (_, _) =>
            {
                if (shared.SelectedIndex < 0 || entries[shared.SelectedIndex].Id == item.Common) return;
                item.Common = entries[shared.SelectedIndex].Id;
                Checkpoint();
                ShowItems();
            };
            content.Children.Add(RowOf("Shared event", shared));
        }
        var magic = new NumericUpDown { Name = "InventoryMagicCost", Minimum = 0, Maximum = 128, Value = item.Magic,
            FormatString = "0", Width = 115, HorizontalAlignment = HorizontalAlignment.Left, IsEnabled = !string.IsNullOrEmpty(item.Does) || item.Parts?.Any == true };
        magic.ValueChanged += (_, _) => { if (magic.Value is decimal d && (int)d != item.Magic) { item.Magic = (int)d; Checkpoint(); } };
        content.Children.Add(RowOf("Magic cost", magic));
        return DetailCard("Use action and magic", "This action runs alongside the item parts when Link presses Y. A full magic meter holds 128.", content);
    }

    private async Task ChangeItemCommands(GameSprites.OwnItem item)
    {
        if (_book == null || EditInventoryCommands == null) return;
        var current = item.Does == "common" ? ItemCommon(item) : null;
        var draft = new CommonEvent { Id = current?.Id ?? 0, Name = current?.Name ?? $"{OwnItemName(item)} · use",
            Commands = current?.Commands.Select(command => command.Copy()).ToList() ?? [] };
        if (!await EditInventoryCommands(this, OwnItemName(item), draft)) return;
        if (current == null) { draft.Id = _book.NewCommonId(); _book.Common.Add(draft); }
        else { current.Commands = draft.Commands; current.Name = draft.Name; }
        item.Common = draft.Id;
        item.Does = "common";
        Checkpoint();
        ShowItems();
    }

    private Control ItemAppearance(GameSprites.OwnItem item)
    {
        var choose = new Button { Name = "ChooseInventorySprite", Content = "Choose sprite…", IsEnabled = PickInventorySprite != null, Classes = { "gold" } };
        choose.Click += async (_, _) =>
        {
            if (await PickInventorySprite(this) is { } pixels) await ApplyItemIcon(item, pixels);
        };
        var import = new Button { Name = "ImportInventoryIcon", Content = "Import PNG…" };
        import.Click += async (_, _) => await ChooseOwnIcon(item);
        var draw = new Button { Name = "DrawInventoryIcon", Content = "Edit pixels…" };
        draw.Click += (_, _) =>
        {
            var before = ItemIconPixels(item);
            var doc = new ItemIconDoc(OwnItemName(item), before);
            OpenStudio(doc, finished: kept =>
            {
                if (kept && !doc.Picture(0).AsSpan().SequenceEqual(before)) _ = ApplyItemIcon(item, doc.Picture(0));
            });
        };
        var reset = new Button { Content = "Use default", IsVisible = item.Icon != null };
        reset.Click += (_, _) => { item.Icon = null; Checkpoint(); ShowItems(); };
        var actions = new WrapPanel { ItemSpacing = 6, LineSpacing = 6, Children = { choose, import, draw, reset } };
        var preview = new DockPanel
        {
            Children = { Docked(new Border { Width = 64, Height = 64, Background = Ui.MapBack, CornerRadius = new CornerRadius(8),
                Margin = new Thickness(0, 0, 10, 0), Child = OwnIcon(item, 56) }, Dock.Left), actions },
        };
        return DetailCard("Inventory sprite", "The still image displayed in Link’s inventory.", preview);
    }

    private Control OwnIcon(GameSprites.OwnItem item, double size = 32)
    {
        var pic = new Picture(ItemIconSize, ItemIconSize);
        var pixels = ItemIconPixels(item);
        for (int i = 0; i < pixels.Length; i++)
        {
            uint c = item.Palette?.Map(pixels[i]) ?? pixels[i];
            pic.Bgra[i * 4] = (byte)(c >> 16);
            pic.Bgra[i * 4 + 1] = (byte)(c >> 8);
            pic.Bgra[i * 4 + 2] = (byte)c;
            pic.Bgra[i * 4 + 3] = (byte)(c >> 24);
        }
        var image = new Image { Source = Bitmaps.From(pic), Width = size, Height = size };
        RenderOptions.SetBitmapInterpolationMode(image, BitmapInterpolationMode.None);
        return image;
    }

    private uint[] ItemIconPixels(GameSprites.OwnItem item)
    {
        if (File.Exists(item.Icon))
        {
            try
            {
                var (pixels, width, height) = Png.Read(item.Icon);
                var icon = new uint[ItemIconSize * ItemIconSize];
                int copy = Math.Min(ItemIconSize, width);
                for (int y = 0; y < Math.Min(ItemIconSize, height); y++) Array.Copy(pixels, y * width, icon, y * ItemIconSize, copy);
                return icon;
            }
            catch (Exception) { } // Unreadable legacy artwork uses the game's default icon.
        }
        return _sprites.ItemArt.Menu(item.Does, item.Effect, item.Parts)?.GetPixels() ??
            (item.Does == "effect" && item.Effect != null ? ItemEffectArt.InventoryFrame(item.Effect) : Modding.ProjectItems.DefaultIconPixels());
    }

    internal static uint[] FitItemIcon(uint[] pixels, int width, int height)
    {
        var result = new uint[ItemIconSize * ItemIconSize];
        double scale = Math.Min(1, ItemIconSize / (double)Math.Max(width, height));
        int w = Math.Max(1, (int)Math.Round(width * scale)), h = Math.Max(1, (int)Math.Round(height * scale));
        int left = (ItemIconSize - w) / 2, top = (ItemIconSize - h) / 2;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                result[(y + top) * ItemIconSize + x + left] = pixels[y * height / h * width + x * width / w];
        return result;
    }

    private async Task ChooseOwnIcon(GameSprites.OwnItem item)
    {
        string path = TestOwnIcon;
        if (path == null)
        {
            var chosen = await StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Import an inventory sprite",
                AllowMultiple = false, FileTypeFilter = [new FilePickerFileType("PNG picture") { Patterns = ["*.png"] }] });
            path = chosen.FirstOrDefault()?.TryGetLocalPath();
        }
        if (path == null) return;
        uint[] icon;
        try
        {
            var (pixels, width, height) = Png.Read(path);
            icon = FitItemIcon(pixels, width, height);
        }
        catch (Exception e)
        {
            await Dialogs.Ask(this, "Could not import the inventory sprite", e.Message, "OK");
            return;
        }
        await ApplyItemIcon(item, icon);
    }

    private async Task ApplyItemIcon(GameSprites.OwnItem item, uint[] icon)
    {
        try { item.Icon = WriteItemIcon(icon); }
        catch (Exception e) { await Dialogs.Ask(this, "Could not save the inventory sprite", e.Message, "OK"); return; }
        Checkpoint();
        ShowItems();
    }

    private static string WriteItemIcon(uint[] pixels)
    {
        string file = Path.Combine(Path.GetTempPath(), $"triforge_item_{Guid.NewGuid():N}.png");
        Png.Write(file, pixels, ItemIconSize, ItemIconSize);
        return file;
    }

    private sealed class ItemIconDoc(string name, uint[] first) : StudioDoc
    {
        private uint[] _pixels = first.ToArray();
        public override string Name => name;
        public override int Count => 1;
        public override int Width(int i) => ItemIconSize;
        public override int Height(int i) => ItemIconSize;
        public override bool Indexed => false;
        public override uint[] Picture(int i) => _pixels;
        public override uint[] Swatches(int i, PixelPoint? at) => _pixels.Where(c => c >> 24 != 0).Distinct().Take(24).ToArray();
        public override long Read(int i, int x, int y) => _pixels[y * ItemIconSize + x];
        public override void Write(int i, int x, int y, long value) => _pixels[y * ItemIconSize + x] = (uint)value;
        public override object Save() => _pixels.ToArray();
        public override void Load(object saved) => _pixels = ((uint[])saved).ToArray();
    }

    private IEnumerable<int> InventoryItemReferences() => _book == null ? [] : _book.Events
        .SelectMany(e => e.Pages).SelectMany(p => p.Commands)
        .Concat(_book.Common.SelectMany(e => e.Commands))
        .Where(c => c.Op == "ownitem").Select(c => c.Arg(0, 1));

    private bool NewOwnItem(GameSprites.OwnItem source = null)
    {
        var occupied = _sprites.More.OwnItems.Select(i => i.Id).Concat(InventoryItemReferences()).ToHashSet();
        int high = _sprites.More.OwnItems.Select(i => i.Id).DefaultIfEmpty(0).Max();
        int first = high is >= 0 and < 999 ? high + 1 : 1;
        int id = Enumerable.Range(first, 1000 - first).Concat(Enumerable.Range(1, first - 1))
            .FirstOrDefault(i => !occupied.Contains(i));
        if (id == 0)
        {
            _ = Dialogs.Ask(this, "Inventory items", "All available item numbers are in use by items or events.", "OK");
            return false;
        }
        string name = source?.Name?.Trim();
        if (string.IsNullOrEmpty(name)) name = "New item";
        else name = name[..Math.Min(name.Length, 11)] + " copy";
        // (a picture of its own: the source's file is written again when the source changes)
        string icon = null;
        if (source?.Icon != null && File.Exists(source.Icon))
            try { icon = WriteItemIcon(ItemIconPixels(source)); }
            catch (IOException e) { _ = Dialogs.Ask(this, "Could not copy the inventory sprite", e.Message, "OK"); return false; }
        _sprites.More.OwnItems.Add(new GameSprites.OwnItem
        {
            Id = id, Name = name, Icon = icon, Does = source?.Does ?? "",
            Common = source?.Common ?? 0, Magic = source?.Magic ?? 0, Effect = source?.Effect?.Copy(), Parts = source?.Parts?.Copy(), Palette = source?.Palette?.Copy(),
        });
        _item = -1;
        _ownItem = _sprites.More.OwnItems.Count - 1;
        _sprites.NameOwnItems();
        Checkpoint();
        return true;
    }

    private Button NewInventoryItemButton()
    {
        var button = new Button { Name = "NewInventoryItem", Content = "+ New inventory item", Classes = { "gold" } };
        button.Click += (_, _) => { if (NewOwnItem()) ShowItems(); };
        return button;
    }

    private Button PlaceInventoryChestButton(GameSprites.OwnItem item)
    {
        var button = new Button { Name = "PlaceInventoryChest", Content = "Place in a chest", IsEnabled = CanPlaceInventoryChest, Classes = { "gold" } };
        ToolTip.SetTip(button, CanPlaceInventoryChest
            ? "Apply the Database edits, then choose a tile on the current map."
            : "Open an editable map to place a chest.");
        button.Click += (_, _) =>
        {
            InventoryChestReward = item.Id;
            Accept();
        };
        return button;
    }

    internal void TestSelectOwnItem(int id)
    {
        _ownItem = _sprites.More.OwnItems.FindIndex(item => item.Id == id);
        ShowCategory("Items");
    }
}
