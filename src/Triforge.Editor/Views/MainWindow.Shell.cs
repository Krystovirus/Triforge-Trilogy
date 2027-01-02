using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Triforge.Editor.Controls;
using Triforge.Editor.Engine;

namespace Triforge.Editor.Views;

/// <summary>
/// RPG Maker 2003's three layers: the lower one (the ground, painted), the upper one (drawn over Link) and the events.
/// The layer chosen decides what the mouse does: in a layer of tiles it draws (the tool: pencil, rectangle, ellipse,
/// fill, select), in the event layer it works the events (choose, move, a double click their window).
/// </summary>
public enum EditLayer { Lower, Upper, Events }

/// <summary>
/// The window made like RPG Maker 2003's (docs/dev/editor-plan3.md): the menu bar, the tool bar (save, undo; the three
/// layers; the zoom; the drawing tools; the database; Test play), at the left the chipset over the map tree, the map
/// alone on the right, the status bar under it. What the old window had in its side column and over its map is in the
/// menus; a thing's settings (its Edit and Map panels) in the docked or floating inspector.
/// </summary>
public sealed partial class MainWindow
{
    private EditLayer _layer = EditLayer.Lower;
    private readonly Dictionary<EditLayer, ToggleButton> _layerButtons = new();
    private readonly Dictionary<int, ToggleButton> _zoomButtons = new();
    private readonly TextBlock _paletteTitle = new() { FontWeight = FontWeight.Bold, FontSize = 12.5, VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly TextBlock _statusLayer = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12 };
    private readonly TextBlock _statusBrush = new() { VerticalAlignment = VerticalAlignment.Center, FontSize = 12, Foreground = Ui.Muted, MaxWidth = 260, TextTrimming = TextTrimming.CharacterEllipsis };
    private readonly ScrollViewer _inspectScroll = new() { HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
    private Window _inspector;
    private Border _paletteDim;
    private int _roomLowerLayer;   // a room's lower layer: its layer 1 (0) or its layer 2 (1)
    private bool _showMarksInTiles = true;   // (RPG Maker's: the events seen on every layer, faint on the tile layers)

    /// <summary>The layer chosen: the lower or upper tiles, or the events.</summary>
    public EditLayer Layer => _layer;

    /// <summary>The event layer is the one chosen: the mouse works the events.</summary>
    private bool EventsOn => _layer == EditLayer.Events;

    // ---------------------------------------------------------------- the menu bar

    private Control MenuBar()
    {
        MenuItem Item(string header, Action a, string keys = null, Func<bool> on = null)
        {
            var i = new MenuItem { Header = header };
            if (keys != null) i.InputGesture = SystemKeys.Gesture(keys);
            i.Click += (_, _) => a();
            if (on != null) _menuChecks.Add((i, on));
            return i;
        }
        MenuItem Check(string header, Action a, Func<bool> on, string keys = null)
        {
            var i = Item(header, a, keys);
            i.ToggleType = MenuItemToggleType.CheckBox;
            _menuChecks.Add((i, on));
            return i;
        }
        MenuItem Top(string header, params Control[] items)
        {
            var m = new MenuItem { Header = header };
            foreach (var i in items) m.Items.Add(i);
            m.SubmenuOpened += (_, _) => RefreshMenuChecks();
            return m;
        }
        Separator S() => new();
        // the texts and buttons bigger, where the screen has room for them
        MenuItem InterfaceSizes()
        {
            var m = new MenuItem { Header = "Interface size" };
            foreach (int p in UiSize.Steps)
            {
                int percent = p;
                var i = Check($"{p} %", () => SetInterfaceSize(percent), () => UiSize.Percent == percent);
                i.ToggleType = MenuItemToggleType.Radio;
                m.Items.Add(i);
            }
            m.SubmenuOpened += (_, _) => { foreach (var (i, p) in m.Items.OfType<MenuItem>().Zip(UiSize.Steps)) i.IsVisible = p == UiSize.Percent || UiSize.Fits(this, p); };
            return m;
        }
        // the look: each shown on every window as the mouse goes over its line, put back if none is clicked
        MenuItem Looks()
        {
            var m = new MenuItem { Header = "Look" };
            foreach (var (id, name) in new[] { ((string)null, "The launcher's look") }.Concat(EditorLook.All.Select(a => ((string)a.Id, a.Name))))
            {
                var i = Check(name, () => ChooseLook(id), () => ChosenLook == id);
                i.ToggleType = MenuItemToggleType.Radio;
                i.PointerEntered += (_, _) => TryLook(id);
                m.Items.Add(i);
            }
            m.Items.Add(S());
            m.Items.Add(Check("Moving backgrounds", () => ChooseMoving(!EditorLook.Moves), () => EditorLook.Moves));
            m.PropertyChanged += (_, e) => { if (e.Property == MenuItem.IsSubMenuOpenProperty && !m.IsSubMenuOpen) UseLook(); };
            return m;
        }
        var file = Top("_File",
            Item("Save", () => _ = SaveAsk(), "Ctrl+S"),
            Item("Save as a new game data...", () => _ = SaveAsAsk(), "Ctrl+Shift+S"),
            Item("Open project folder", OpenProjectFolder),
            Item("Go back to an earlier save...", () => _ = RestoreBackupAsk()),
            S(),
            Item("Share my game...", () => _ = ShareMyGame()),
            Item("Export this map...", () => _ = ExportMap()),
            Item("Export its events...", () => _ = ExportEvents()),
            Item("Import a map or events...", () => _ = ImportShared()),
            Item("Save the map as a picture...", () => _ = SavePicture()),
            S(),
            Item("Quit", Close));
        var edit = Top("_Edit",
            Item("Undo", Undo, "Ctrl+Z"),
            Item("Redo", Redo, "Ctrl+Y"),
            S(),
            Item("Cut", CutToClipboard, "Ctrl+X"),
            Item("Copy", CopyToClipboard, "Ctrl+C"),
            Item("Paste", () => PasteFromClipboard(_hoverCell ?? PasteHome()), "Ctrl+V"),
            Item("Duplicate", () => _ = DuplicateSelection(), "Ctrl+D"),
            Item("Delete", () => DeleteChosen(), "Delete"),
            Item("Select all", SelectAll, "Ctrl+A"),
            S(),
            Item("Properties of what is chosen...", () => OpenInspector(SideTab.Edit), "Enter"),
            Item("Keep the tiles chosen as my object...", () => _ = KeepSelection()),
            S(),
            Item("Find on the maps...", FindOnMaps, "Ctrl+F"));
        var storyItems = new Control[3];
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            var m = Check($"Story: {kSteps[i]}", () => _ = SetStory(k), () => _spriteStep == k);
            m.ToggleType = MenuItemToggleType.Radio;
            storyItems[i] = m;
        }
        var view = Top("_View", new Control[]
        {
            Check("Ctrl / Shift + right-click menu while stamping", () => { _modifierMapMenu=!_modifierMapMenu; _map.ModifiedContext=_modifierMapMenu; StoreWorkspace(); }, () => _modifierMapMenu),
            Check("Grid", () => SetGrid(!_gridChosen), () => _map.ShowGrid, "Ctrl+G"),
            Check("Events on the tile layers", () => ShowMarks(!_showMarksInTiles), () => _showMarksInTiles, "H"),
            Check("Links: where each door leads", () => SetLinksView(!_linksView), () => _linksView, "K"),
            S(),
            Check("The maps beside, named on the edges", () => SetEdgePills(!_showEdgePills), () => _showEdgePills),
            Check("Full neighboring maps", () => SetBesideView(!_showBeside), () => _showBeside, "N"),
            Check("After its event", () => _ = SetAfterView(!_after), () => _after),
            Check("The mirror's places", () => _ = SetMirrorView(!_mirrorView), () => _mirrorView),
            Check("Tile types (what Link meets)", () => { if (InRoomObjects) SetCollisionView(!_viewCollision); else SetTypesView(!_typesView); }, () => InRoomObjects ? _viewCollision : _typesView, "C"),
            Check("A room's upper and lower floors", () => SetLevelsView(!_viewLevels), () => _viewLevels, "L"),
            Check("Hide the room's layer 1", () => SetLayerHidden(0, !_layerHidden[0]), () => _layerHidden[0]),
            Check("Hide the room's layer 2", () => SetLayerHidden(1, !_layerHidden[1]), () => _layerHidden[1]),
            Check("Hide the room's layer 3", () => SetLayerHidden(2, !_layerHidden[2]), () => _layerHidden[2]),
            S(),
            Check("Floor plan of the dungeon", TogglePlan, () => PlanOn, "Tab"),
            Item("World map (X)...", () => _ = EditWorldMap()),
            S(),
            storyItems[0], storyItems[1], storyItems[2],
            S(),
            Item("Zoom in", () => StepZoom(1), "OemPlus"),
            Item("Zoom out", () => StepZoom(-1), "OemMinus"),
            Item("The whole map", FitMap, "F"),
            InterfaceSizes(),
            Looks(),
            S(),
            Check("Inspector", ToggleInspector, () => InspectorVisible, "F4"),
        });
        var mode = Top("_Mode",
            Check("Lower layer", () => SetLayer(EditLayer.Lower), () => _layer == EditLayer.Lower, "F5"),
            Check("Upper layer", () => SetLayer(EditLayer.Upper), () => _layer == EditLayer.Upper, "F6"),
            Check("Events", () => ChooseMapLayer(EditLayer.Events), () => _layer == EditLayer.Events, "F7"),
            S(),
            Check("Inspect and select", InspectMode, () => _tool == PaintTool.Select, "S"),
            Check("Pencil", () => SetTool(PaintTool.Pencil), () => _tool == PaintTool.Pencil, "B"),
            Check("Rectangle", () => SetTool(PaintTool.Rectangle), () => _tool == PaintTool.Rectangle, "R"),
            Check("Ellipse", () => SetTool(PaintTool.Ellipse), () => _tool == PaintTool.Ellipse, "O"),
            Check("Fill", () => SetTool(PaintTool.Fill), () => _tool == PaintTool.Fill, "G"),
            Check("Terrain brush", () => SetTool(PaintTool.Terrain), () => _tool == PaintTool.Terrain),
            Check("Blend surfaces", () => SetTool(PaintTool.Surface), () => _tool == PaintTool.Surface),
            Check("Eraser", () => SetTool(PaintTool.Eraser), () => _tool == PaintTool.Eraser, "E"),
            S(),
            Item("Upper layer: the brush's tiles stop Link / Link passes under (★)", ToggleUpperSolid));
        var drawDungeon=Item("Draw dungeon…",StartDungeonSketch);
        var drawCave=Item("Generate cave…",StartCaveSketch);
        var map = Top("Ma_p",
            Item("Go to a map...", OpenBrowser, "Ctrl+O"),
            Item("Map properties...", () => _ = EditProperties(), "Ctrl+P"),
            Item("Map details (rooms beside, shape, room left)...", () => OpenInspector(SideTab.Map), "M"),
            S(),
            Item("New map...", () => _ = NewMapWindow(FolderOfChoice())),
            drawDungeon,
            Item("Build dungeon facades…", () => _ = UpgradeFacades()),
            Item("Build cave entrances…", () => _ = UpgradeFacades(true)),
            drawCave,
            Item("New folder", () => NewFolder(FolderOfChoice())),
            Item("Shift map...", () => _ = ShiftMapAsk()),
            Item("Put maps side by side...", () => ArrangeFrom(_open)),
            S(),
            Item("The map above", () => GoNeighbour(0), "Ctrl+Up"),
            Item("The map below", () => GoNeighbour(1), "Ctrl+Down"),
            Item("The map on the left", () => GoNeighbour(2), "Ctrl+Left"),
            Item("The map on the right", () => GoNeighbour(3), "Ctrl+Right"),
            Item("Back to the map before", () => _ = TravelBack(), "Alt+Left"));
        TerrainTools = SelfTesting || TerrainPreference.Read(TerrainFolder);
        map.SubmenuOpened+=(_,_)=>drawDungeon.IsVisible=drawCave.IsVisible=TerrainTools;
        var tools = Top("_Tools",
            Check("Paint and Generate workflows", ToggleTerrainTools, () => TerrainTools),
            S(),
            Item("Database...", () => _ = EditDatabase(), "F8"),
            Item("Resources...", () => _ = OpenResources()),
            Item("Game texts...", () => _ = EditTexts(), "Ctrl+M"),
            Item("Switches...", () => _ = EditNames(false)),
            Item("Variables...", () => _ = EditNames(true)),
            Item("Common events...", () => _ = EditCommonEvents()),
            S(),
            Item("Check my game...", () => _ = CheckMyGame()),
            Item("What I changed...", () => _ = WhatIChanged()));
        var game = Top("_Game",
            Item("Test play", () => _ = TestPlay(), "F9"));
        var help = Top("_Help",
            Item("Editor guide...", () => OpenGuide(), "Ctrl+F1"),
            Item("Hands-on walkthroughs...", () => OpenLearningLab()),
            Item("Keys...", ShowKeys, "F1"),
            Item("Guided edit...", StartFirstSteps),
            Item("Guided tour", StartTour),
            Item("Reset workspace layout", ResetWorkspace));
        var menu = new Menu { Items = { file, edit, view, mode, map, tools, game, help }, VerticalAlignment = VerticalAlignment.Center };
        _tourTargets["menu"] = menu;

        var logo = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(12, 0, 6, 0),
            Children = { EditorLook.Either(Ui.Icon(Ui.Triforce, 16, Ui.Gold), EditorLook.Triangles(1.5)), new TextBlock { Text = "GD Editor", Classes = { "title" }, FontSize = 14, VerticalAlignment = VerticalAlignment.Center } },
        };
        var bar = new DockPanel { Height = 32 };
        bar.Children.Add(Docked(TitleChrome.Buttons(this), Dock.Right));
        bar.Children.Add(Docked(new Border { Child = _dataName, Margin = new Thickness(12, 0), VerticalAlignment = VerticalAlignment.Center }, Dock.Right));
        bar.Children.Add(Docked(logo, Dock.Left));
        bar.Children.Add(Docked(menu, Dock.Left));
        bar.Children.Add(new Border { Background = Brushes.Transparent });
        var top = new Border { Background = Ui.Head, Child = bar };
        TitleChrome.Use(this, top);
        return top;
    }

    private readonly List<(MenuItem Item, Func<bool> On)> _menuChecks = new();

    private void RefreshMenuChecks()
    {
        foreach (var (i, on) in _menuChecks)
            try { i.IsChecked = on(); } catch { }
    }

    // ---------------------------------------------------------------- the tool bar

    private Control ToolStrip()
    {
        Border Group(params Control[] items)
        {
            var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
            foreach (var i in items) row.Children.Add(i);
            return new Border { Background = Ui.Bg, CornerRadius = new CornerRadius(9), Padding = new Thickness(3), Child = row, VerticalAlignment = VerticalAlignment.Center };
        }
        ToggleButton Toggle(Control content, string tip, Action click)
        {
            var b = new ToggleButton { Content = content, Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5), HorizontalContentAlignment = HorizontalAlignment.Center };
            ToolTip.SetTip(b, tip);
            b.Click += (_, _) => click();
            return b;
        }
        Control Labeled((string, bool) icon, string text, string key) => new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 6,
            Children =
            {
                Ui.Icon(icon, 17), new TextBlock { Text = text, VerticalAlignment = VerticalAlignment.Center, FontWeight = FontWeight.SemiBold },
                new TextBlock { Text = key, FontSize = 10.5, Opacity = 0.65, VerticalAlignment = VerticalAlignment.Center },
            },
        };

        _saveButton = new Button { Content = Ui.Icon(Ui.Save, 17), Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5) };
        ToolTip.SetTip(_saveButton, "Save into this game data (Ctrl+S)");
        _saveButton.Click += (_, _) => _ = SaveAsk();
        _tourTargets["save"] = _saveButton;
        _undoButton = new Button { Content = Ui.Icon(Ui.Undo, 17), Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5) };
        _undoButton.Click += (_, _) => Undo();
        _redoButton = new Button { Content = Ui.Icon(Ui.Redo, 17), Classes = { "flat" }, MinHeight = 32, MinWidth = 32, Padding = new Thickness(7, 5) };
        _redoButton.Click += (_, _) => Redo();

        foreach (var (l, icon, text, key, tip) in new[]
        {
            (EditLayer.Lower, Ui.LayerLower, "Lower layer", "F5", "The lower layer (F5): the ground, painted with the selected tiles"),
            (EditLayer.Upper, Ui.LayerUpper, "Upper layer", "F6", "The upper layer (F6): tiles drawn over Link - roofs, tree tops, arches; in a room its layer 3 (on top)"),
            (EditLayer.Events, Ui.LayerEvents, "Events", "F7", "The events (F7): doors, people, enemies, chests, secrets, events with commands; a double click opens one or makes one"),
        })
        {
            var b = Toggle(Labeled(icon, text, key), tip, () => ChooseMapLayer(l));
            b.IsChecked = l == _layer;
            _layerButtons[l] = b;
        }
        _tourTargets["layers"] = _layerButtons[EditLayer.Lower].Parent as Control;

        foreach (int z in new[] { 1, 2, 3, 4 })
        {
            var b = Toggle(new TextBlock { Text = z + "×", FontWeight = FontWeight.SemiBold }, $"Zoom {z}× (Ctrl+{z})", () => SetScale(z));
            _zoomButtons[z] = b;
        }

        var tools = new List<Control>();
        foreach (var (tool, icon, tip) in new[]
        {
            (PaintTool.Select, Ui.Marquee, "Inspect and select (S): click for actions, drag to select a region or move an object. F4 hides the inspector."),
            (PaintTool.Pencil, Ui.Pencil, "Pencil (B): the selected tiles where you click and drag (Shift+click: a straight line)"),
            (PaintTool.Rectangle, Ui.Rectangle, "Rectangle (R): drag to fill a rectangle"),
            (PaintTool.Ellipse, Ui.Ellipse, "Ellipse (O): drag to fill an ellipse"),
            (PaintTool.Fill, Ui.Fill, "Fill (G): the tiles alike that touch the one clicked"),
            (PaintTool.Terrain, Ui.Terrain, "Terrain brush: sample 3 × 3 or 5 × 3, drag to grow connected borders"),
            (PaintTool.Surface, Ui.Blend, "Blend surfaces: choose a local material in the palette, then drag to paint connected blends"),
            (PaintTool.Eraser, Ui.Eraser, "Eraser (E): the ground put back (the upper layer: nothing left); in a room, the pieces deleted"),
        })
        {
            var b = tool == PaintTool.Select
                ? Toggle(Labeled(icon, "Select", "S"), tip, InspectMode)
                : Toggle(Ui.Icon(icon, 17), tip, () => SetTool(tool));
            b.IsChecked = tool == _tool;
            Avalonia.Automation.AutomationProperties.SetName(b, tip.Split(':')[0]);
            _toolButtons[tool] = b;
            tools.Add(b);
        }
        _gridButton = Toggle(Ui.Icon(Ui.Grid, 17), "The grid (Ctrl+G)", () => SetGrid(_gridButton.IsChecked == true));

        var database = Ui.IconButton(Ui.Database, "Database", "The game's database: characters, items, sounds, screens, tilesets... (F8)", () => _ = EditDatabase(), "flat");
        database.MinHeight = 32;
        database.Padding = new Thickness(10, 5);
        _tourTargets["database"] = database;
        var resources = Ui.IconButton(Ui.Picture, "Resources", "Your pictures, sounds and music: where each is used, export, replace", () => _ = OpenResources(), "flat");
        resources.MinHeight = 32;
        resources.Padding = new Thickness(10, 5);

        var test = _testButton = Ui.IconButton(Ui.Play, "Test play", "F9 starts a new game with your applied changes, including unsaved ones. On your maps, the gold star marks the start. Use Events (F7) and right-click to move it. Player saves stay separate.", () => _ = TestPlay(), "play");
        test.MinHeight = 32;
        test.Padding = new Thickness(12, 5);
        _tourTargets["test"] = test;

        // (a second line when the window has no room for all of it)
        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center,
            Children =
            {
                Group(_saveButton, _undoButton, _redoButton),
                Group(_layerButtons[EditLayer.Lower], _layerButtons[EditLayer.Upper], NumberedLayerPicker(),NumberedLayerOptions(),_layerButtons[EditLayer.Events]),
                Group(tools.ToArray()),
                _eventRibbonSlot,
                Group(database, resources),
            },
        };
        _tourTargets["layers"] = left.Children[1];
        _tourTargets["tools"] = left.Children[2];
        Avalonia.Automation.AutomationProperties.SetName(_saveButton, "Save project (Ctrl+S)");
        Avalonia.Automation.AutomationProperties.SetName(_undoButton, "Undo (Ctrl+Z)");
        Avalonia.Automation.AutomationProperties.SetName(_redoButton, "Redo (Ctrl+Y)");
        Avalonia.Automation.AutomationProperties.SetName(_gridButton, "Show grid (Ctrl+G)");
        var right = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Children = { test } };
        var bar = new DockPanel { Margin = new Thickness(8, 6) };
        bar.Children.Add(Docked(right, Dock.Right));
        bar.Children.Add(new ScrollViewer{Content=left,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled,ClipToBounds=true});
        return new Border { Background = Ui.Island, Child = bar };
    }

    // ---------------------------------------------------------------- the left column: the chipset over the map tree

    private Control LeftColumn()
    {
        var head = new DockPanel { Margin = new Thickness(10, 8, 10, 4) };
        _stampPaletteHeading=head;head.Children.Add(_paletteTitle);
        var palette = _stampPalettePanel = new DockPanel();
        // On short windows, let the tools scroll away so the list remains usable.
        palette.SizeChanged += (_, args) =>
        {
            bool compact = args.NewSize.Height < 360;
            if (_compactPalette == compact) return;
            _compactPalette = compact;
            if (EventsOn) Avalonia.Threading.Dispatcher.UIThread.Post(BuildPalette);
        };
        palette.Children.Add(Docked(head, Dock.Top));
        palette.Children.Add(Docked(SetupRoomShortcuts(), Dock.Top));
        palette.Children.Add(Docked(_pinnedEvents, Dock.Top));
        palette.Children.Add(Docked(_search, Dock.Top));
        SurfacePicker.SelectionChanged += (_,_)=>SurfacePickerChanged();
        ToolTip.SetTip(SurfacePicker,"Surface material; original textures reconstructed from your game data.");
        palette.Children.Add(Docked(SurfacePicker,Dock.Top));
        _paletteDim = new Border { Child = _paletteScroll };
        palette.Children.Add(_paletteDim);
        _tourTargets["tabs"] = palette;
        var tree = MapsPanel();
        if (tree is DockPanel maps)
        {
            var find = new Button { Content = "Find map...", Classes = { "flat" }, FontSize = 12, MinHeight = 23, Padding = new Thickness(8, 2), Margin = new Thickness(4, 3, 6, 2), HorizontalAlignment = HorizontalAlignment.Right };
            ToolTip.SetTip(find, "Search maps by name or browse thumbnails (Ctrl+O)");
            find.Click += (_, _) => OpenBrowser();
            var header = maps.Children[0];
            maps.Children.RemoveAt(0);
            var row = new DockPanel { Children = { Docked(find, Dock.Right), header } };
            maps.Children.Insert(0, Docked(row, Dock.Top));
        }
        var grid = _stampSideGrid = new Grid { RowDefinitions = new RowDefinitions("3*,Auto,2*"), Background = Ui.Bg };
        grid.Children.Add(_stampPaletteFrame = new FrameBox(palette) { Fill = Ui.Island });
        var split = _stampSideSplitter = new GridSplitter { Height = 5, Background = Ui.Bg, ResizeDirection = GridResizeDirection.Rows };
        Grid.SetRow(split, 1);
        grid.Children.Add(split);
        var mapsBox = new FrameBox(tree) { Fill = Ui.Island };
        _stampMapTree = mapsBox;
        Grid.SetRow(mapsBox, 2);
        grid.Children.Add(mapsBox);
        return new Border { BorderBrush = Ui.Bg, BorderThickness = new Thickness(0, 0, 3, 0), Child = grid };
    }

    // ---------------------------------------------------------------- the status bar

    private Control StatusBar()
    {
        Border Sep() => new() { Width = 1, Height = 14, Background = Ui.Line, Margin = new Thickness(4, 0), VerticalAlignment = VerticalAlignment.Center };
        // the moment of the story the map shows (an area's sprites of that moment)
        var steps = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2 };
        steps.Children.Add(new TextBlock { Text = "Story", FontSize = 11.5, Foreground = Ui.Muted, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 4, 0) });
        for (int i = 0; i < 3; i++)
        {
            int k = i;
            var b = new ToggleButton { Content = kSteps[i], Classes = { "pill" }, IsChecked = i == _spriteStep, FontSize = 11, Padding = new Thickness(7, 1), MinHeight = 18 };
            ToolTip.SetTip(b, i switch
            {
                0 => "The map at the story's beginning (before the castle)",
                1 => "The map in the middle of the story (after the castle, before the tower)",
                _ => "The map at the story's end (after the tower)",
            });
            b.Click += async (_, _) => await SetStory(k);
            _storyButtons.Add(b);
            steps.Children.Add(b);
        }
        _story = new Border { Child = steps, VerticalAlignment = VerticalAlignment.Center };
        foreach (var t in new[] { _where, _cell, _state, _spriteCount }) t.FontSize = 12;
        _where.FontWeight = FontWeight.Bold;
        var left = new StackPanel
        {
            Orientation = Orientation.Horizontal, Spacing = 8, VerticalAlignment = VerticalAlignment.Center,
            Children = { _where, Sep(), _cell, Sep(), _statusLayer, _statusBrush, Sep(), _story, _spriteCount },
        };
        _eventInfo.FontSize = 11.5;
        _eventInfo.Foreground = Ui.Muted;
        _eventInfo.TextWrapping = TextWrapping.NoWrap;
        _eventInfo.TextTrimming = TextTrimming.CharacterEllipsis;
        var hint = new Border { Child = _eventInfo, Margin = new Thickness(8, 0), VerticalAlignment = VerticalAlignment.Center, ClipToBounds=true };
        _state.TextWrapping=TextWrapping.NoWrap;
        _state.TextTrimming=TextTrimming.CharacterEllipsis;
        _state.ClipToBounds=true;
        _eventInfo.PropertyChanged+=(_,e)=>{if(e.Property==TextBlock.TextProperty)ToolTip.SetTip(hint,_eventInfo.Text);};
        _state.PropertyChanged+=(_,e)=>{if(e.Property==TextBlock.TextProperty)ToolTip.SetTip(_state,_state.Text);};
        _zoomText.Foreground = Ui.Muted;
        _zoomText.FontWeight = FontWeight.SemiBold;
        _zoomText.FontSize = 12;
        var metadata = new ScrollViewer{Content=left, HorizontalScrollBarVisibility=ScrollBarVisibility.Hidden,
            VerticalScrollBarVisibility=ScrollBarVisibility.Disabled, ClipToBounds=true};
        var bar = new Grid { Name="EditorStatusBar", Height=28, Margin=new Thickness(10,0),
            ColumnDefinitions=new ColumnDefinitions("Auto,2*,3*,Auto"), ColumnSpacing=8, ClipToBounds=true };
        bar.SizeChanged+=(_,e)=>metadata.MaxWidth=Math.Max(150,e.NewSize.Width*.52);
        bar.Children.Add(metadata);
        Grid.SetColumn(_state,1);bar.Children.Add(_state);
        Grid.SetColumn(hint,2);bar.Children.Add(hint);
        Grid.SetColumn(_zoomText,3);bar.Children.Add(_zoomText);
        return new Border { Background = Ui.Island, Child = bar };
    }

    // ---------------------------------------------------------------- the layers

    /// <summary>The layer chosen (RPG Maker's F5 / F6 / F7): the palette, the tools and what the mouse chooses follow it.</summary>
    public void SetLayer(EditLayer l,int extraLayer=0)
    {
        if (l == EditLayer.Upper && _open != null && !UpperAllowed) { _state.Text = "This map has no upper layer."; ShowLayerButtons(); return; }
        ActiveGroup = null;
        if (EventsOn != (l == EditLayer.Events))
        {
            _search.Text = "";
            _paletteScroll.Offset = default;
        }
        if(l!=EditLayer.Events)_stampLastLayer=l;
        _activeExtraLayer=l==EditLayer.Upper&&OpenPaints&&ExtraDefinition(extraLayer)!=null?extraLayer:0;
        _layer = l;
        _placing = null;
        _brushPiece = l == EditLayer.Events ? null : _brushPiece;
        _templateBrush = null;
        if (_doorBrush) _map.Floating = null;
        _doorBrush = false;
        ClearSelection();
        if (InRoomObjects) SetRoomLayer(l switch { EditLayer.Lower => _roomLowerLayer, EditLayer.Upper => 2, _ => -1 });
        if (l == EditLayer.Events) SetTool(PaintTool.Select);
        else if (_tool == PaintTool.Terrain && !CanTerrain || _tool == PaintTool.Surface && !CanSurface) SetTool(PaintTool.Pencil);
        else if (_tool == PaintTool.Select && !InRoomObjects && _lastDrawTool != PaintTool.Select) SetTool(_lastDrawTool);
        ShowLayerButtons();
        ShowUpperView();
        ShowGridNow();
        BuildPalette();
        ShowMarkers();
        UpdateButtons();
        UpdateHint();
        UpdateGhost();
        UpdateCursor();
        if(_layouts!=null)ArrangeWorkspace();
    }

    private PaintTool _lastDrawTool = PaintTool.Pencil;

    /// <summary>A map opened: the layer chosen kept (its upper one if it has one), a room's layer of pieces with it.</summary>
    private void ApplyLayer()
    {
        if (_layer == EditLayer.Upper && !UpperAllowed) _layer = EditLayer.Lower;
        if(InRoomObjects)_activeExtraLayer=0;
        if (InRoomObjects) _roomLayer = _layer switch { EditLayer.Lower => _roomLowerLayer, EditLayer.Upper => 2, _ => -1 };
        if (_layer == EditLayer.Events && _tool != PaintTool.Select && _placing == null) _tool = PaintTool.Select;
        if (_layer != EditLayer.Events && _tool == PaintTool.Select && !InRoomObjects && _lastDrawTool != PaintTool.Select) _tool = _lastDrawTool;
        if (_tool == PaintTool.Terrain && !CanTerrain || _tool == PaintTool.Surface && !CanSurface) _tool = PaintTool.Pencil;
        SurfacePicker.IsVisible=_tool==PaintTool.Surface;
        foreach (var (k, b) in _toolButtons) b.IsChecked = k == _tool;
        ShowLayerButtons();
        ShowUpperView();
        ShowGridNow();
    }

    /// <summary>Enter: the thing chosen opened - an event its window, a room's piece its settings in the Inspector.</summary>
    private void OpenChosen()
    {
        if (_selEvents.Count == 1 && _selItems.Count == 0 && _selEvents[0].Source != null && CanEditEvents) { _ = EditEvent(_selEvents[0]); return; }
        OpenInspector(SideTab.Edit);
    }

    /// <summary>A room's lower layer: its layer 1 (the floor and walls) or its layer 2 (the other background).</summary>
    public void SetRoomLowerLayer(int l)
    {
        _roomLowerLayer = l;
        if (_layer == EditLayer.Lower && InRoomObjects) SetRoomLayer(l);
        BuildPalette();
    }

    private void ShowLayerButtons()
    {
        _map.RightPicks = !EventsOn && !InRoomObjects && _tool != PaintTool.Select;
        UpdateQuickPlacementBar();
        _roomShortcuts.IsVisible = InRoomObjects && !EventsOn;
        _paletteTitle.IsVisible = !_roomShortcuts.IsVisible;
        foreach (var (k, b) in _layerButtons)
        {
            b.IsChecked = k == _layer;
            b.IsVisible=k==EditLayer.Events?EventsOn:!OpenPaints&&!InRoomObjects;
            b.IsEnabled = _open == null || k != EditLayer.Upper || UpperAllowed;
        }
        ShowNumberedLayerPicker();
        foreach(var (tool,button) in _toolButtons)button.IsVisible=!EventsOn||tool==PaintTool.Select;
        _statusLayer.Text = _layer switch
        {
            EditLayer.Lower when InRoomObjects => _roomLowerLayer == 0 ? "Lower layer: floor & walls" : "Lower layer: the room's layer 2",
            EditLayer.Lower => "1 • Ground",
            EditLayer.Upper when InRoomObjects => "Upper layer: the room's layer 3 (on top)",
            EditLayer.Upper when ExtraLayerPainting => $"{_activeExtraLayer} • {ExtraDefinition(_activeExtraLayer).Name}",
            EditLayer.Upper => "2 • Native upper",
            _ => $"Events · {_events.Count(e => e.Source != null)}",
        };
        _paletteTitle.Text = _layer switch
        {
            EditLayer.Events => "Events on this map",
            _ when InRoomObjects => "Room pieces · " + (_layer == EditLayer.Upper ? "Upper layer" : "Lower layer"),
            _ => "Tiles · " + (_layer == EditLayer.Upper ? "Upper layer" : "Lower layer"),
        };
    }

    private void ShowZoomButtons()
    {
        foreach (var (z, b) in _zoomButtons) b.IsChecked = Math.Abs(MapZoom - z) < 0.01;
    }

    // ---------------------------------------------------------------- the inspector: the settings of what is chosen, the map's details

    public void OpenInspector(SideTab t)
    {
        if (Shapes != null || GeneratorsOpen) return;
        if((_mapFocus||StampScratchDockVisible) && _inspector==null){ShowTab(t);return;}
        _inspectorDismissed = false;
        ShowTab(t);
        if (_inspector != null) { _inspector.Activate(); return; }
        _inspectDock.IsVisible = true;
        LayoutInspector();
        RefreshMenuChecks();
    }

    private void FloatInspector()
    {
        if (_inspector != null || !_inspectDock.IsVisible) return;
        _inspectDock.IsVisible = false;
        _inspectorHolder.Child = null;
        LayoutInspector();
        var win = _inspector = new Window
        {
            Title = "Inspector", Width = 380, Height = 620, MinWidth = 320, MinHeight = 300, Background = Ui.Island,
            ShowInTaskbar = false, WindowStartupLocation = WindowStartupLocation.CenterOwner, CanResize = true,
        };
        var head = new DockPanel { Margin = new Thickness(12, 8) };
        head.Children.Add(Docked(TitleChrome.Buttons(win, false), Dock.Right));
        var dock = new Button { Content = "Dock inspector", Classes = { "flat" } };
        dock.Click += (_, _) => { win.Close(); OpenInspector(_tab); };
        head.Children.Add(dock);
        var top = new Border { Background = Ui.Head, Child = head };
        TitleChrome.Use(win, top);
        var root = new DockPanel();
        root.Children.Add(Docked(top, Dock.Top));
        var floating = new FrameBox(_inspectorBody);
        root.Children.Add(floating);
        win.Content = root;
        win.Closed += (_, _) =>
        {
            floating.Child = null;
            _inspectorHolder.Child = _inspectorBody;
            _inspector = null;
            _inspectorDismissed = true;
            LayoutInspector();
            RefreshMenuChecks();
        };
        win.KeyDown += (_, e) => { if (e.Key == Key.Escape) win.Close(); };
        LayoutInspector();
        win.Show(this);
    }

    // ---------------------------------------------------------------- the upper layer's view

    // (MainWindow.Upper: the upper layer over the lower one, the lower one dimmed while the upper is drawn)
    private bool UpperAllowed => _open != null && (InRoomObjects || OpenPaints);

    /// <summary>The status bar's brush: what a click puts (and in an upper layer, whether Link passes under it).</summary>
    private void ShowBrushStatus()
    {
        string s = "";
        if (_open != null)
        {
            if (_placing != null) s = _placing.Name;
            else if (InRoomObjects && _doorBrush && !EventsOn) s = RoomLook.DoorTypeName(_doorType);
            else if (InRoomObjects && _brushPiece != null && !EventsOn) s = _brushPiece.Name;
            else if (OpenPaints && !EventsOn && _brush != null && _brush.Cast<int>().Any(t => t >= 0))
            {
                s = $"Brush {_brush.GetLength(1)} × {_brush.GetLength(0)}";
                if (UpperPainting && UpperPassage() is { Length: > 0 } p) s += " · " + p;
            }
        }
        _statusBrush.Text = s;
        _statusBrush.IsVisible = s.Length > 0;
    }

    // ---- the self test's hands
    internal Control InspectorPanel => _inspectScroll;
    internal Control EditPanel => _editHost;
    internal bool PaletteHas(string name) => _paletteHost.Children.OfType<Control>().Any(c => c.Tag is string t && t == name);
    internal bool ToolEnabled(PaintTool t) => CanUseTool(t);

    // ---------------------------------------------------------------- shift map (RPG Maker's)

    /// <summary>The whole map's tiles moved by some tiles (RPG Maker's Shift map): what goes out on a side comes back on the other.</summary>
    private async Task ShiftMapAsk()
    {
        if (_open == null || !CanPaint) { _state.Text = "Only a map of tiles can be shifted."; return; }
        if (NoShift is { } why) { _state.Text = why; return; }
        string a = await Dialogs.AskText(this, "Shift map", "How many tiles right and down (negative: left and up), as \"x y\":", "0 1", "Shift");
        if (string.IsNullOrWhiteSpace(a)) return;
        var parts = a.Split(new[] { ' ', ',', ';' }, StringSplitOptions.RemoveEmptyEntries);
        if (parts.Length != 2 || !int.TryParse(parts[0], out int dx) || !int.TryParse(parts[1], out int dy)) { _state.Text = "Two numbers, as \"3 -2\"."; return; }
        ShiftMap(dx, dy);
    }

    // (its trees, houses, bridges and cliffs would be left behind, cut in two at the edges)
    private string NoShift => _open.Kind == MapKind.Field && _project.Map(_open.Id) is { } m && HasMarks(m)
        ? "This map holds trees, houses, bridges or cliffs made with Paint, Build or Generate: it cannot be shifted." : null;

    /// <summary>The map's tiles (and its upper layer) moved by dx, dy tiles, wrapping round: one step to undo.</summary>
    public void ShiftMap(int dx, int dy)
    {
        if (_open == null || !CanPaint) return;
        if (NoShift is { } why) { _state.Text = why; return; }
        var t = Painted;
        int h = t.GetLength(0), w = t.GetLength(1);
        BeginStroke(new PixelPoint(0, 0));
        var before = (int[,])t.Clone();
        var changes = new List<(int, int, int)>();
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
                changes.Add((x, y, before[((y - dy) % h + h) % h, ((x - dx) % w + w) % w]));
        Apply(changes);
        _painting = false;
        EndStroke();
        _state.Text = $"The map shifted by {dx}, {dy} (Undo: Ctrl+Z).";
    }
}
