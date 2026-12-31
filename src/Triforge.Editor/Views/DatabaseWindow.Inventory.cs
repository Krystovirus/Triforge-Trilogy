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
    internal Func<int, Func<bool>, Action<string>, Task<string>> TryInventoryItem { get; set; }
    internal Task PendingItemTrial { get; private set; } = Task.CompletedTask;
    internal Func<DatabaseWindow, GameSprites.OwnItem, CommonEvent, Task<bool>> EditInventoryCommands { get; set; }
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

    private string OwnDoesWords(GameSprites.OwnItem item)
    {
        var parts = RecipeRows(item).Select(row => row.Label).ToList();
        return parts.Count switch { 0 => "No behaviors yet", 1 => parts[0], _ => $"{parts[0]} + {parts.Count - 1} more" };
    }

    private Control ItemSections(bool inventory)
    {
        var tabs = new WrapPanel { ItemSpacing = 6, LineSpacing = 4 };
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
        var rows = definitions.Select(item => (OwnItemName(item), OwnDoesWords(item), (Control)OwnIcon(item), true)).ToList();
        var listActions = new StackPanel { Spacing = 8, Children = { ItemSections(inventory: true), NewInventoryItemButton() } };
        TextBlock label = null, subtitle = null;
        var detail = _ownItem >= 0
            ? OwnItemDetail(definitions[_ownItem], name => { if (label != null) label.Text = name + "  ●"; }, summary => { if (subtitle != null) subtitle.Text = summary; }, (Image)rows[_ownItem].Item3)
            : DetailCard("Your inventory items", "Give them out in chests or through event commands.",
                EventWindow.Note("Create an item to choose its sprite and set what happens when Link uses it."));
        ListAndDetail("Items", "", rows, _ownItem, index => { _ownItem = index; ShowInventoryItems(); }, detail, listActions, chosen => label = chosen, itemWorkspace: true, selectedSubtitle: chosen => subtitle = chosen);
    }

    private Control OwnItemDetail(GameSprites.OwnItem item, Action<string> updateListName, Action<string> updateSubtitle, Image listIcon)
    {
        var name = new TextBox { Name = "InventoryItemName", Text = item.Name, MaxLength = 16, MinWidth = 180, MaxWidth = 320, HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(name, "Inventory name (up to 16 letters and spaces)");
        name.TextChanged += (_, _) =>
        {
            item.Name = name.Text ?? "";
            updateListName(OwnItemName(item));
            _sprites.NameOwnItems();
        };
        name.LostFocus += (_, _) => Checkpoint();

        int uses = InventoryItemReferences().Count(id => id == item.Id);
        var trialNote = EventWindow.Note("Play the current draft with this item equipped.");
        var trial = WholeItemTrial(this, item, trialNote);
        var duplicate = new Button { Content = "Duplicate" };
        duplicate.Click += (_, _) => { if (NewOwnItem(item)) ShowItems(); };
        var remove = new Button { Name = "RemoveInventoryItem", Content = "Remove item", IsEnabled = uses == 0 };
        ToolTip.SetTip(remove, uses > 0 ? "Remove the event commands that use this item first." : "Remove this unused item. Undo brings it back.");
        remove.Click += (_, _) =>
        {
            _sprites.More.OwnItems.Remove(item);
            _sprites.NameOwnItems();
            Checkpoint();
            ShowItems();
        };
        if (_recipeItem != item.Id)
        {
            _recipeItem = item.Id;
            _recipeSelection = null;
        }
        var body = new DockPanel();
        var header = new StackPanel { Spacing = 6, Margin = new Thickness(0, 0, 0, 12) };
        var headerIcon = OwnIcon(item, 34);
        var titleRow = new WrapPanel { ItemSpacing = 9, LineSpacing = 5, Children = { headerIcon, name, trial } };
        header.Children.Add(titleRow);
        header.Children.Add(trialNote);
        // Live cast edits can change automatic artwork. Refresh the two pictures without replacing the active input.
        var lastArt = ArtSelection();
        (string, ItemCast?, string, CastPicture?, bool?, string, ItemStroke?) ArtSelection() =>
            (item.Does, item.Effect?.Shape, item.Effect?.Element, item.Effect?.Picture, item.Effect?.NativeHook, item.Effect?.SpriteStrip, item.Parts?.Stroke);
        var recipe = new ItemRecipe(this, item, summary =>
        {
            updateSubtitle(summary);
            var next = ArtSelection();
            if (item.Icon != null || next == lastArt) return;
            lastArt = next;
            headerIcon.Source = listIcon.Source = OwnIconBitmap(item);
        });
        var appearance = new Button { Name = "ItemAppearance", Content = "Appearance" };
        appearance.Click += (_, _) => recipe.Select(RecipePart.Appearance);
        var actions = new WrapPanel { ItemSpacing = 6, LineSpacing = 4,
            Children = { appearance, ItemPaletteButton(item), PlaceInventoryChestButton(item), duplicate, remove } };
        header.Children.Add(actions);
        body.Children.Add(Docked(header, Dock.Top));
        body.Children.Add(recipe.View);
        return body;
    }

    private Button WholeItemTrial(Window owner, GameSprites.OwnItem item, TextBlock note, Func<Action<string>> draft = null)
    {
        var button = new Button { Name = "TryInventoryItem", Content = "Try whole item", IsEnabled = TryInventoryItem != null, Classes = { "gold" } };
        button.Click += async (_, _) => await (PendingItemTrial = Play());
        async Task Play()
        {
            if (!owner.IsEnabled) return;
            owner.IsEnabled = false;
            note.Text = "Preparing the playtest…";
            try
            {
                note.Text = await TryInventoryItem(item.Id, () => owner.IsVisible, draft?.Invoke())
                    ?? $"{OwnItemName(item)} is equipped. A to use · Enter for inventory";
            }
            catch (Exception ex) { note.Text = "Could not start the playtest. " + ex.Message; }
            finally { owner.IsEnabled = true; }
        }
        return button;
    }

    // Expanded editors keep their own unaccepted settings. Apply them only to the disposable playtest copy.
    internal Control WithItemTrial(EventWindow owner, GameSprites.OwnItem item, Control content, Func<Action<string>> draft)
    {
        var note = EventWindow.Note("");
        var bar = new WrapPanel { ItemSpacing = 10, LineSpacing = 4, Margin = new Thickness(18, 0, 18, 8),
            Children = { WholeItemTrial(owner, item, note, draft), note } };
        return new DockPanel { Children = { Docked(bar, Dock.Top), content } };
    }

    internal static void EditTrialItem(string assets, int id, Action<Modding.GameDatabase.OwnItemData> change)
    {
        var db = Modding.GameDatabase.Read(assets);
        var saved = db.OwnItems?.SingleOrDefault(i => i.Id == id) ?? throw new InvalidDataException("The trial copy is missing the selected item.");
        change(saved);
        db.Write(assets);
    }

    private async Task ChangeItemCommands(GameSprites.OwnItem item)
    {
        if (_book == null || EditInventoryCommands == null) return;
        var current = item.Does == "common" ? ItemCommon(item) : null;
        var draft = new CommonEvent { Id = current?.Id ?? 0, Name = current?.Name ?? $"{OwnItemName(item)} · use",
            Commands = current?.Commands.Select(command => command.Copy()).ToList() ?? [] };
        if (!await EditInventoryCommands(this, item, draft)) return;
        if (item.Does != "common" && !KeepRecipeSprite(item)) return;
        if (current == null) { draft.Id = _book.NewCommonId(); _book.Common.Add(draft); }
        else { current.Commands = draft.Commands; current.Name = draft.Name; }
        item.Common = draft.Id;
        item.Does = "common";
        _recipeSelection = RecipePart.Action;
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

    private Bitmap OwnIconBitmap(GameSprites.OwnItem item)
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
        return Bitmaps.From(pic);
    }

    private Image OwnIcon(GameSprites.OwnItem item, double size = 32)
    {
        var image = new Image { Source = OwnIconBitmap(item), Width = size, Height = size };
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
