using Avalonia;
using Avalonia.Controls;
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
    internal Action<EventWindow> TestEffectDesigner;
    internal string TestEffectSprite;
    private Button DesignItemEffectButton(GameSprites.OwnItem item)
    {
        var button = new Button { Name = "DesignItemEffect", Content = "Expand cast editor…",
            HorizontalAlignment = HorizontalAlignment.Left };
        button.Click += async (_, _) =>
        {
            var editor = new ItemEffectDesigner((item.Effect ?? ItemEffect.Preset(0)).Copy(), _sprites.More.OwnItems.Where(i => i.Id != item.Id && i.Effect != null).ToList())
                { SpriteFile = TestEffectSprite, PickSprite = PickInventorySprite, InventoryPixels = () => ItemIconPixels(item), GameArt = _sprites.ItemArt, Palette = item.Palette };
            Action<string> DraftForTest()
            {
                var cast = editor.Draft.Copy();
                return assets => EditTrialItem(assets, item.Id, saved => { saved.Does = "effect"; saved.Effect = cast; });
            }
            var window = new EventWindow($"{OwnItemName(item)} · Elemental effect", "Choose what leaves Link’s hand and what happens when it hits.", win => WithItemTrial(win, item, editor.Build(win), DraftForTest))
                { Width = 1050, Height = 790, MinWidth = 710, MinHeight = 505, AcceptLabel = "Use this effect" };
            if (TestEffectDesigner != null) TestEffectDesigner(window); else await window.ShowDialog(this);
            if (!window.Ok) return;
            if (item.Does != "effect" && !KeepRecipeSprite(item)) return;
            item.Effect = editor.Draft.Copy(); item.Does = "effect"; _recipeSelection = RecipePart.Action; Checkpoint(); ShowItems();
        };
        return button;
    }
}

internal sealed class ItemEffectDesigner
{
    public ItemEffect Draft { get; private set; }
    private readonly List<GameSprites.OwnItem> _other;
    private ItemEffectPreview _preview;
    private int _preset = -1;
    private bool _appearanceOpen;
    private static readonly Lazy<Avalonia.Media.Imaging.Bitmap[]> ElementIcons = new(() => ItemEffectArt.All
        .Select(m => ItemEffectPreview.Texture(ItemEffectArt.Frame(m, CastPicture.Element, 0), 16, 16)).ToArray());
    internal string SpriteFile;
    internal Func<Window, Task<uint[]>> PickSprite;
    internal Func<uint[]> InventoryPixels;
    internal Modding.ItemGameArt GameArt;
    internal ItemPalette Palette;
    public ItemEffectDesigner(ItemEffect draft, List<GameSprites.OwnItem> other) => (Draft, _other) = (draft.ForPlay(), other);

    internal Control Build(EventWindow win) => Build(win, win.Rebuild, null);

    internal Control Build(Window win, Action rebuild, Action<ItemEffect> edited)
    {
        bool inline = edited != null;
        void Rebuild() { edited?.Invoke(Draft); rebuild(); }
        var left = new StackPanel { Spacing = 9 };
        var right = new StackPanel { Spacing = 8 };
        var e = Draft;
        _preview = new ItemEffectPreview { Name = "EffectPreview", Height = inline ? 160 : 272, GameArt = GameArt, Palette = Palette };
        void Changed() { _preview.Set(e); edited?.Invoke(e); }
        static TextBlock Header(string text) => new() { Text = text, FontSize = 17, FontWeight = FontWeight.SemiBold, Margin = new Thickness(0, 6, 0, 0) };
        static Grid Field(string label, Control c)
        {
            var row = new Grid { ColumnDefinitions = new ColumnDefinitions("115,*"), ColumnSpacing = 8 };
            row.Children.Add(new TextBlock { Text = label, TextWrapping = TextWrapping.Wrap, VerticalAlignment = VerticalAlignment.Center });
            Grid.SetColumn(c, 1); row.Children.Add(c); return row;
        }

        left.Children.Add(Header("Starting effect"));
        var presets = ItemEffect.PresetNames.Concat(_other.Select(i => $"Copy from {i.Name}")).ToArray();
        var choices = new ComboBox { Name = "EffectPreset", PlaceholderText = "Choose a preset or another item…", ItemsSource = presets,
            SelectedIndex = _preset, HorizontalAlignment = HorizontalAlignment.Stretch };
        var apply = new Button { Name = "ApplyEffectPreset", Content = "Load", IsEnabled = _preset >= 0 };
        choices.SelectionChanged += (_, _) => { _preset = choices.SelectedIndex; apply.IsEnabled = _preset >= 0; };
        apply.Click += (_, _) =>
        {
            if (_preset < 0) return;
            Draft = _preset < ItemEffect.PresetNames.Length ? ItemEffect.Preset(_preset) : _other[_preset - ItemEffect.PresetNames.Length].Effect.ForPlay();
            Rebuild();
        };
        var chooseRow = new Grid { ColumnDefinitions = new ColumnDefinitions("*,Auto"), ColumnSpacing = 6 };
        chooseRow.Children.Add(choices); Grid.SetColumn(apply, 1); chooseRow.Children.Add(apply); left.Children.Add(chooseRow);

        if(!inline)
        {
            var presetsGrid=new WrapPanel{ItemSpacing=5,LineSpacing=5};
            for(int i=6;i<ItemEffect.PresetNames.Length;i++)
            {
                int index=i;var sample=ItemEffect.Preset(i);var badge=new Image{Width=24,Height=24,Source=ElementIcons.Value[Array.FindIndex(ItemEffectArt.All,m=>m.Id==sample.Element)]};
                RenderOptions.SetBitmapInterpolationMode(badge,BitmapInterpolationMode.None);
                var tile=new Button{Name="Technique_"+i,Content=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,Children={badge,new TextBlock{Text=ItemEffect.PresetNames[i],VerticalAlignment=VerticalAlignment.Center,FontSize=12}}}};
                ToolTip.SetTip(tile,$"{ItemEffect.ShapeName(sample.Shape)} · {sample.Flight} · {sample.Impact} impact");
                tile.Click+=(_,_)=>{_preset=index;Draft=ItemEffect.Preset(index);Rebuild();};presetsGrid.Children.Add(tile);
            }
            left.Children.Add(Header("Combat techniques"));left.Children.Add(presetsGrid);
        }
        left.Children.Add(Header("Cast"));
        var elements = new ComboBox { Name = "EffectElement", HorizontalAlignment = HorizontalAlignment.Stretch,
            ItemsSource = ItemEffectArt.All.Select((m, index) =>
            {
                var icon = new Image { Source = ElementIcons.Value[index], Width = 22, Height = 22 };
                RenderOptions.SetBitmapInterpolationMode(icon, BitmapInterpolationMode.None);
                return new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, Children = { icon, new TextBlock { Text = m.Name, Foreground = Ui.Cream, VerticalAlignment = VerticalAlignment.Center } } };
            }).ToArray(), SelectedIndex = Array.FindIndex(ItemEffectArt.All, m => m.Id == e.Element) };
        elements.SelectionChanged += (_, _) => { if (elements.SelectedIndex >= 0) { e.Element = ItemEffectArt.All[elements.SelectedIndex].Id; Changed(); } };
        left.Children.Add(Field("Element", elements));
        var shapes = Enum.GetValues<ItemCast>();
        var shape = new ComboBox { Name = "EffectShape", ItemsSource = shapes.Select(ItemEffect.ShapeName).ToList(), SelectedIndex = (int)e.Shape, HorizontalAlignment = HorizontalAlignment.Stretch };
        shape.SelectionChanged += (_, _) => { if (shape.SelectedIndex >= 0 && (int)e.Shape != shape.SelectedIndex) { e.Shape = shapes[shape.SelectedIndex]; Rebuild(); } };
        left.Children.Add(Field("Form", shape));

        void Number(string name, string label, int value, int min, int max, Action<int> set, StackPanel panel = null)
        {
            var input = new NumericUpDown { Name = "Effect" + name, Minimum = min, Maximum = max, Increment = 1, Value = value,
                FormatString = "0", Width = 134, HorizontalAlignment = HorizontalAlignment.Left };
            input.ValueChanged += (_, _) => { if (input.Value is decimal v) { set((int)Math.Clamp(v, min, max)); Changed(); } };
            (panel ?? left).Children.Add(Field(label, input));
        }
        if (e.Shape == ItemCast.Hook)
            left.Children.Add(EventWindow.Note("The game’s hook pulls Link to hookable terrain and retrieves compatible pickups. Its reach and speed follow the native hook."));
        else
        {
            Number("Range", "Range (px)", e.Range, 16, 224, v => e.Range = v);
            if (e.Shape != ItemCast.Beam) Number("Speed", "Speed (px/frame)", e.Speed, 1, 12, v => e.Speed = v);
            if (e.Shape is ItemCast.Volley or ItemCast.Cone) Number("Spread", "Spread (°)", e.Spread, 5, 120, v => e.Spread = v);
            if (e.Shape is ItemCast.Volley or ItemCast.Ring) Number("Count", "Projectiles", e.Count, 2, e.Shape==ItemCast.Ring?16:9, v => e.Count = v);
            if(e.MovingCast)
            {
                var flights=Enum.GetValues<ItemFlight>();
                var flight=new ComboBox{Name="EffectFlight",ItemsSource=new[]{"Straight","Sine wave","Zigzag","Curving arc","Seek enemies","Return to caster"},SelectedIndex=(int)e.Flight,HorizontalAlignment=HorizontalAlignment.Stretch};
                flight.SelectionChanged+=(_,_)=>{if(flight.SelectedIndex>=0&&e.Flight!=flights[flight.SelectedIndex]){e.Flight=flights[flight.SelectedIndex];Rebuild();}};
                left.Children.Add(Field("Flight path",flight));
                if(e.Flight is ItemFlight.Wave or ItemFlight.Zigzag)Number("Wobble","Deviation (degrees)",e.Wobble,0,80,v=>e.Wobble=v);
                if(e.Flight is ItemFlight.Curve or ItemFlight.Homing)Number("Turn","Turn rate",e.Turn,1,24,v=>e.Turn=v);
                if(e.Shape is ItemCast.Volley or ItemCast.Ring)Number("ShotGap","Shot interval (frames)",e.ShotGap,0,20,v=>e.ShotGap=v);
            }
        }
        Number("Radius", "Hit radius (px)", e.Radius, 2, 12, v => e.Radius = v);
        Number("Damage", e.Shape == ItemCast.Hook ? "Extra damage" : "Damage", e.Damage, 0, 127, v => e.Damage = v);
        var statuses = new StatusEffect[] { null, Game.Statuses.Burning, Game.Statuses.Frozen, Game.Statuses.Slowed, Game.Statuses.Shocked, Game.Statuses.Poisoned };
        var status = new ComboBox { Name = "EffectStatus", ItemsSource = statuses.Select(s => s?.Name ?? "None").ToArray(),
            SelectedIndex = Math.Max(0, Array.FindIndex(statuses, s => s?.FullId == e.Status)), HorizontalAlignment = HorizontalAlignment.Stretch };
        status.SelectionChanged += (_, _) =>
        {
            if (status.SelectedIndex < 0) return;
            e.Status = statuses[status.SelectedIndex]?.FullId;
            Rebuild();
        };
        left.Children.Add(Field("On-hit status", status));
        if (e.Status != null) Number("StatusFrames", "Status duration (frames)", e.StatusFrames, 1, 1800, v => e.StatusFrames = v);
        Number("Knockback", "Knockback", e.Knockback, 0, 96, v => e.Knockback = v);
        Number("Cooldown", "Recovery (frames)", e.Cooldown, 4, 120, v => e.Cooldown = v);
        Number("HitInterval","Repeat hit delay (0 = once)",e.HitInterval,0,120,v=>e.HitInterval=v);
        if(e.Shape!=ItemCast.Hook)
        {
            var impact=new ComboBox{Name="EffectImpact",ItemsSource=Enum.GetNames<ItemImpact>(),SelectedIndex=(int)e.Impact,HorizontalAlignment=HorizontalAlignment.Stretch};
            impact.SelectionChanged+=(_,_)=>{if(impact.SelectedIndex>=0){e.Impact=(ItemImpact)impact.SelectedIndex;Changed();}};
            left.Children.Add(Field("Impact visual",impact));
        }

        var rehearsal = new StackPanel { Spacing = 5 };
        rehearsal.Children.Add(Header(inline ? "Cast preview" : "Rehearsal"));
        rehearsal.Children.Add(_preview);
        var replay = new Button { Name = "ReplayEffect", Content = "Replay" };
        var pause = new Button { Content = "Pause" };
        var step = new Button { Content = "Step" };
        replay.Click += (_, _) => { _preview.Replay(); _preview.Playing = true; pause.Content = "Pause"; };
        pause.Click += (_, _) => { _preview.Playing = !_preview.Playing; pause.Content = _preview.Playing ? "Pause" : "Play"; };
        step.Click += (_, _) => { _preview.Playing = false; _preview.Step(); pause.Content = "Play"; };
        rehearsal.Children.Add(new WrapPanel { ItemSpacing = 5, Children = { replay, pause, step } });
        rehearsal.Children.Add(EventWindow.Note(e.Shape == ItemCast.Hook ? "Drag the anchor into the hook’s path to try the pull." : "Drag the target to try the hit area."));

        right.Children.Add(Header("Appearance"));
        var styles = new List<(string Label, CastPicture Picture, bool Native)>();
        if (e.Shape == ItemCast.Hook) styles.Add(("Game hook and chain", CastPicture.Element, true));
        styles.Add(("Animated element", CastPicture.Element, false));
        styles.Add(("Round bullet", CastPicture.Bullet, false));
        if (e.SpriteStrip != null) styles.Add(("My sprite", CastPicture.Custom, false));
        var style = new ComboBox { Name = "EffectPicture", ItemsSource = styles.Select(s => s.Label).ToArray(),
            SelectedIndex = styles.FindIndex(s => s.Picture == e.Picture && s.Native == e.NativeHook), HorizontalAlignment = HorizontalAlignment.Stretch };
        style.SelectionChanged += (_, _) =>
        {
            if (style.SelectedIndex < 0) return;
            var next = styles[style.SelectedIndex];
            e.Picture = next.Picture;
            e.ElementalHook = e.Shape == ItemCast.Hook && next.Picture == CastPicture.Element && !next.Native;
            Rebuild();
        };
        right.Children.Add(style);
        var import = new Button { Name = "ImportEffectSprite", Content = "Import effect sprite…", HorizontalAlignment = HorizontalAlignment.Left };
        ToolTip.SetTip(import, "A horizontal PNG strip of one to eight 16 × 16 frames.");
        import.Click += async (_, _) =>
        {
            string path = SpriteFile;
            if (path == null)
            {
                var files = await win.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions { Title = "Effect sprite · 16 px tall, 1–8 frames across",
                    AllowMultiple = false, FileTypeFilter = [new FilePickerFileType("PNG sprite strip") { Patterns = ["*.png"] }] });
                path = files.FirstOrDefault()?.TryGetLocalPath();
            }
            if (path == null) return;
            try
            {
                var (pixels, width, height) = Png.Read(path);
                if (height != 16 || width is < 16 or > 128 || width % 16 != 0) throw new InvalidDataException("Use a strip 16 pixels tall, with one to eight 16 × 16 frames side by side.");
                e.SpriteStrip = ItemEffectArt.PackStrip(pixels); e.Picture = CastPicture.Custom; Rebuild();
            }
            catch (Exception ex) { await Dialogs.Ask(win, "Effect sprite", ex.Message, "OK"); }
        };
        void UseSprite(uint[] pixels)
        {
            if (pixels?.Length != 16 * 16) return;
            e.SpriteStrip = ItemEffectArt.PackStrip(pixels);
            e.Picture = CastPicture.Custom;
            e.UseSpriteColors = true;
            Rebuild();
        }
        var projectSprite = new Button { Name = "EffectProjectSprite", Content = "Choose project sprite…", IsEnabled = PickSprite != null };
        projectSprite.Click += async (_, _) => UseSprite(await PickSprite(win));
        var inventorySprite = new Button { Name = "EffectInventorySprite", Content = "Use inventory sprite", IsEnabled = InventoryPixels != null };
        inventorySprite.Click += (_, _) => UseSprite(InventoryPixels());
        right.Children.Add(new WrapPanel { ItemSpacing = 5, LineSpacing = 4, Children = { projectSprite, inventorySprite, import } });

        void Check(StackPanel where, string name, string label, bool value, Action<bool> set)
        {
            var c = new CheckBox { Name = "Effect" + name, Content = label, IsChecked = value, MinHeight = 23 };
            c.IsCheckedChanged += (_, _) => { set(c.IsChecked == true); Changed(); };
            where.Children.Add(c);
        }
        if (!e.NativeHook)
        {
            Check(right, "Particles", "Particle trail", e.Particles, v => e.Particles = v);
            Number("TrailLength", "Trail density", e.TrailLength, 1, 8, v => e.TrailLength = v, right);
            Number("FrameTicks", "Frames per picture", e.AnimationFrames, 1, 16, v => e.AnimationFrames = v, right);
            Check(right, "FaceTravel", "Turn right-facing sprite along its flight", e.FaceTravel, v => e.FaceTravel = v);
        }
        if (e.Picture == CastPicture.Custom)
            Check(right, "SpriteColors", "Color the trail from this sprite", e.UseSpriteColors, v => e.UseSpriteColors = v);
        right.Children.Add(Header("On contact"));
        if (e.Shape != ItemCast.Hook) Check(right, "Pierce", "Pass through enemies", e.Pierce, v => e.Pierce = v);
        Check(right, "Reel", "Reel in loose pickups", e.ReelPickups, v => e.ReelPickups = v);
        Check(right, "Block", e.Shape == ItemCast.Hook ? "Leave a block where the pull began" : "Create a pushable block", e.CreateBlock, v => e.CreateBlock = v);
        void Terrain(string name, string label, ToolWork work) => Check(right, name, label, (e.Terrain & work) != 0,
            v => e.Terrain = v ? e.Terrain | work : e.Terrain & ~work);
        Terrain("Cut", "Cut grass and bushes", ToolWork.Grass | ToolWork.Bushes);
        Terrain("Pots", "Break pots", ToolWork.Pots);
        Terrain("Rocks", "Shatter rocks", ToolWork.Rocks | ToolWork.BigRocks | ToolWork.RockPiles);
        Terrain("Walls", "Open cracked walls", ToolWork.CrackedWalls);
        Terrain("Switches", "Activate switches", ToolWork.Switches);
        Terrain("Light", "Light torches", ToolWork.LightTorches);
        Terrain("Douse", "Extinguish torches", ToolWork.PutOutTorches);
        Terrain("Pegs", "Drive in pegs", ToolWork.Pegs);
        Terrain("Dig", "Dig the ground", ToolWork.Dig);
        _preview.Set(e);
        if (inline)
        {
            var advanced = new Expander { Header = "Cast artwork and contact settings", IsExpanded = _appearanceOpen,
                Content = right, HorizontalContentAlignment = HorizontalAlignment.Stretch };
            advanced.Expanded += (_, _) => _appearanceOpen = true;
            advanced.Collapsed += (_, _) => _appearanceOpen = false;
            return new StackPanel { Spacing = 9, Children = { rehearsal, left, advanced } };
        }
        right.Children.Insert(0, rehearsal);
        var layout = new Grid { ColumnDefinitions = new ColumnDefinitions("1.12*,*"), ColumnSpacing = 22, Margin = new Thickness(18, 3, 18, 6) };
        layout.Children.Add(new ScrollViewer { Content = left });
        var rightScroll = new ScrollViewer { Content = right };
        Grid.SetColumn(rightScroll, 1);
        layout.Children.Add(rightScroll);
        return layout;
    }
}
