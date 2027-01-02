using Avalonia;
using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private DockPanel _workspaceRoot;
    private readonly DockPanel _toolDock = new() { Background = Ui.Island, Name = "WorkspaceDock" };
    private readonly TextBlock _dockTitle = new() { Classes = { "cap" }, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center };
    private readonly Border _dockGrip = new() { Width = 7, Background = Ui.Bg, Cursor = new Cursor(StandardCursorType.SizeWestEast) };
    private readonly Dictionary<ToggleButton, IBrush> _modeColors = new();
    internal readonly Button MoveTools = new() { Padding = new Thickness(7,3), MinHeight = 26, Classes = { "flat" } };
    private readonly Border _inspectorGrip = new() { Width = 7, Background = Ui.Bg, Cursor = new Cursor(StandardCursorType.SizeWestEast) };
    private int _dockWidth = 312, _inspectorWidth;
    private bool _dockRight;
    internal bool ToolsOnRight => DockPanel.GetDock(_toolDock) == Dock.Right;

    private void ModeTab(ToggleButton button, string color, string path)
    {
        var label = button.Content.ToString();
        var tint = new SolidColorBrush(Color.Parse(color));
        _modeColors.Add(button, tint);
        var badge = new Border { Background = tint, CornerRadius = new CornerRadius(5), Padding = new Thickness(3),
            Child = Ui.Icon((path,true), 16, Ui.Ink) };
        button.Padding = new Thickness(7,5);
        button.Content = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 6,
            Children = { badge, new TextBlock { Text = label, FontWeight = FontWeight.SemiBold, VerticalAlignment = VerticalAlignment.Center } } };
        AutomationProperties.SetName(button, label);
        _modesRow.Children.Add(button);
    }

    private Control WorkspaceCommands()
    {
        var nav = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 2, Margin = new Thickness(6,4,8,4),
            VerticalAlignment = VerticalAlignment.Center };
        _layouts = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 3, Children = { LibraryLayout, CanvasLayout } };
        foreach (var b in new Button[] { LibraryLayout, CanvasLayout, _inspectorToggle }) b.Padding = new Thickness(7,5);
        nav.Children.Add(_layouts);
        nav.Children.Add(_inspectorToggle);
        Button Action(string label, string tip, Action command)
        {
            var b = new Button { Content = label, Padding = new Thickness(7,4), MinHeight = 32, MinWidth = 28, Classes = { "flat" } };
            b.Click += (_,_) => command();
            ToolTip.SetTip(b, tip);
            AutomationProperties.SetName(b, tip);
            nav.Children.Add(b);
            return b;
        }
        Action("−", "Zoom out (−)", () => StepZoom(-1));
        foreach (var b in _zoomButtons.Values) nav.Children.Add(b);
        Action("+", "Zoom in (+)", () => StepZoom(1));
        Action("Fit", "Fit map (F)", FitMap);
        nav.Children.Add(_gridButton);
        _zoomText.Text = ZoomText(MapZoom);
        var current = new TextBlock { MinWidth = 44, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
        current.Bind(TextBlock.TextProperty, _zoomText.GetObservable(TextBlock.TextProperty));
        nav.Children.Insert(3, current);
        var toolbar = new DockPanel { Background = Ui.Island, Children = { Docked(new MetalRule(),Dock.Bottom), Docked(nav,Dock.Right), _paintBar } };
        toolbar.SizeChanged += (_,e) =>
        {
            bool compact = e.NewSize.Width < 1480;
            current.IsVisible = compact;
            foreach (var b in _zoomButtons.Values) b.IsVisible = !compact;
        };
        return toolbar;
    }

    private bool WorkspaceKey(KeyEventArgs e)
    {
        if (e.KeyModifiers.AsCtrl() == KeyModifiers.Control)
        {
            if (e.Key is >= Key.D1 and <= Key.D8) SetZoom(e.Key - Key.D0);
            else if (e.Key == Key.D0) FitMap();
            else if (e.Key == Key.G) SetGrid(!_gridChosen);
            else return false;
        }
        else if (e.KeyModifiers != KeyModifiers.None) return false;
        else if (e.Key == Key.F) FitMap();
        else if (e.Key is Key.OemPlus or Key.Add) StepZoom(1);
        else if (e.Key is Key.OemMinus or Key.Subtract) StepZoom(-1);
        else if (e.Key == Key.F1) ShowKeys();
        else return false;
        return true;
    }

    private Control CreateToolDock()
    {
        var title = new Border { Background = Brushes.Transparent, Padding = new Thickness(9,3), Cursor = new Cursor(StandardCursorType.SizeAll),
            Child = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 7, Children = {
                Ui.Icon(("M5 7H19M5 12H19M5 17H19",true),15,Ui.Muted), _dockTitle } } };
        ToolTip.SetTip(title, "Drag to the left or right half of the map to dock here.");
        MoveTools.Click += (_,_) => SetToolSide(!ToolsOnRight);
        var head = new DockPanel { Background = Ui.Island2, Children = { Docked(MoveTools,Dock.Right), title } };
        Point? grab = null;
        title.PointerPressed += (_,e) =>
        {
            if (!e.GetCurrentPoint(title).Properties.IsLeftButtonPressed) return;
            grab = e.GetPosition(_workspaceRoot);
            e.Pointer.Capture(title);
        };
        title.PointerReleased += (_,e) =>
        {
            if (grab is not {} start) return;
            var x = e.GetPosition(_workspaceRoot).X;
            e.Pointer.Capture(null);
            if (Math.Abs(x - start.X) >= 8) SetToolSide(x > _workspaceRoot.Bounds.Width / 2);
        };
        title.PointerCaptureLost += (_,_) => grab = null;
        ResizeHandle(_dockGrip, _toolDock, () => ToolsOnRight, ResizeTools, 312);
        _toolDock.Children.Add(_dockGrip);
        _toolDock.Children.Add(Docked(head,Dock.Top));
        _toolDock.Children.Add(_paintHost);
        return _toolDock;
    }

    private void ResizeHandle(Border grip, Control panel, Func<bool> right, Action<int> resize, int reset)
    {
        var handle = new Border { Height = 44, Width = 3, CornerRadius = new CornerRadius(2), Background = Ui.Muted };
        grip.Child = handle;
        ToolTip.SetTip(grip, "Drag to resize. Double-click for the original width.");
        double? anchor = null;
        double initial = 0;
        grip.PointerPressed += (_,e) =>
        {
            if (!e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed) return;
            if (e.ClickCount == 2) { resize(reset); StoreWorkspace(); return; }
            anchor = e.GetPosition(_workspaceRoot).X;
            initial = panel.Bounds.Width;
            e.Pointer.Capture(grip);
        };
        grip.PointerMoved += (_,e) =>
        {
            if (anchor is {} x) resize((int)(initial + (right() ? -1 : 1) * (e.GetPosition(_workspaceRoot).X - x)));
        };
        grip.PointerReleased += (_,e) => { if (anchor != null) e.Pointer.Capture(null); };
        grip.PointerCaptureLost += (_,_) => { anchor = null; StoreWorkspace(); };
    }

    internal void ResizeInspector(int width)
    {
        _inspectorWidth = width == 0 ? 0 : Math.Clamp(width,320,600);
        LimitDock();
    }

    internal void ResizeTools(int width)
    {
        _dockWidth = Math.Clamp(width,312,640);
        LimitDock();
    }

    private void LimitDock()
    {
        if (_workspaceRoot == null) return;
        double width = _workspaceRoot.Bounds.Width;
        if(width<=0)return;
        // Budget all visible docks together rather than enforcing conflicting minimums.
        // Preserve map + palette, even with scratch or inspector open.
        double budget=Math.Max(0,width-Math.Min(340,width*.40));
        double tool=_toolDock.IsVisible?_dockWidth:0;
        double inspect=_inspectDock.IsVisible?(_inspectorWidth==0?(width<1100?320:350):_inspectorWidth):0;
        double scratch=StampScratchDockVisible?_scratchDockWidth:0;
        double total=tool+inspect+scratch;
        double fraction=total>0?Math.Min(1,budget/total):1;
        _toolDock.Width=_toolDock.IsVisible?Math.Max(0,tool*fraction):_dockWidth;
        _inspectDock.Width=_inspectDock.IsVisible?Math.Max(0,inspect*fraction):(_inspectorWidth==0?350:_inspectorWidth);
        _stampScratchSide.Width=StampScratchDockVisible?Math.Max(0,scratch*fraction):_scratchDockWidth;
    }

    private void SetToolSide(bool right)
    {
        _dockRight = right;
        StoreWorkspace();
        ArrangeDock();
    }

    private void ResetWorkspace()
    {
        _dockRight = false;
        _dockWidth = 312;
        _inspectorWidth = 0;
        ChangeLayout(false);
    }

    private void ArrangeDock()
    {
        bool right = _dockRight;
        _toolDock.IsVisible = _paintHost.IsVisible&&!_mapFocus&&!_hideSidePanel;
        DockPanel.SetDock(_toolDock, right ? Dock.Right : Dock.Left);
        DockPanel.SetDock(_dockGrip, right ? Dock.Left : Dock.Right);
        DockPanel.SetDock(_inspectDock, right ? Dock.Left : Dock.Right);
        DockPanel.SetDock(_inspectorGrip, right ? Dock.Right : Dock.Left);
        MoveTools.Content = right ? "← Dock left" : "Dock right →";
        var mode = BuildMode.IsChecked == true ? BuildMode : GenerateMode.IsChecked == true ? GenerateMode :
            PaintMode.IsChecked == true ? PaintMode : EventMode.IsChecked==true?EventMode:StampMode;
        _dockTitle.Text = mode == BuildMode ? "Construction" : mode == GenerateMode ? "Generators" :
            mode == PaintMode ? "Brushes" : mode==EventMode?"Map events":"Maps";
        _dockTitle.Foreground = _modeColors[mode];
        ApplyLibraryReveal();LimitDock();
    }
}
