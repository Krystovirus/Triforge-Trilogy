using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Threading;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private DockPanel _stampPalettePanel,_stampBottomBody;
    private FrameBox _stampPaletteFrame;   // (the palette's frame in the left column, empty while the palette is in the bottom dock)
    private readonly DockPanel _stampScratchSide=new(){Name="StampScratchRightDock",Background=Ui.Island,IsVisible=false,Width=420};
    private readonly Border _stampScratchGrip=new(){Name="StampScratchResize",Width=7,Background=Ui.Bg,Cursor=new Cursor(StandardCursorType.SizeWestEast)};
    private int _scratchDockWidth=420;
    private bool StampScratchDockVisible=>_stampScratchSide.IsVisible;
    private Control CreateScratchRightDock()
    {
        ResizeHandle(_stampScratchGrip,_stampScratchSide,()=>true,w=>{_scratchDockWidth=Math.Clamp(w,235,620);LimitDock();},420);
        _stampScratchSide.Children.Add(Docked(_stampScratchGrip,Dock.Left));
        return _stampScratchSide;
    }
    private void ArrangeScratchRightDock(bool active)
    {
        if(_scratchWindow!=null&&(!active||_scratchPane?.IsVisible!=true||!ScratchMapReady))_scratchWindow.Close();
        bool shown=active&&!_mapFocus&&_scratchWindow==null&&_scratchPane?.IsVisible==true&&ScratchMapReady;
        if(shown && _inspectDock.IsVisible)HideInspector(true);
        _stampScratchSide.IsVisible=shown;
        _showScratchCheck.IsEnabled=ScratchMapReady;_showScratchCheck.IsChecked=ScratchMapReady&&!_mapFocus&&_scratchPane?.IsVisible==true;
        LimitDock();
    }
    private void CloseScratchRightDock()
    {
        if(_scratchToggle!=null)_scratchToggle.IsChecked=false;
        if(_scratchPane!=null)_scratchPane.IsVisible=false;
        ArrangeScratchRightDock(false);
    }
    private Grid _stampSideGrid;
    private GridSplitter _stampSideSplitter;
    private Control _stampMapTree,_stampDock,_stampCommands,_stampEventObject;
    private WrapPanel _stampNav;
    private Control _stampPaletteHeading;
    private EditLayer _stampLastLayer=EditLayer.Lower;
    private readonly WrapPanel _stampToolRow=new(){Name="StampToolRibbon",ItemSpacing=6,LineSpacing=4,Margin=new Thickness(6,3),VerticalAlignment=VerticalAlignment.Center};
    private readonly ComboBox _stampJump=new(){Name="StampAssetCategory",MinWidth=150,MaxWidth=250,PlaceholderText="Jump to assets"};
    private bool _stampJumpUpdate,_stampArranging;
    private double _stampHeight=310;
    // Layout is independent of the drawing workflow; the same palette/brush state is reused.
    private enum StampPlacement { Auto, Side, Bottom }
    private StampPlacement _stampPlacement=StampPlacement.Auto;
    private bool _stampBottom=true;
    private ComboBox _stampLayout;
    private ScrollViewer _stampInlineOptions,_stampPopupOptions;
    private Button _stampOptionsButton;
    private Flyout _stampOptionsFlyout;
    private void ArrangeStampOptions()
    {
        if(_stampOptionsButton==null)return;
        // A discoverable overflow menu, rather than a long clipped settings row.
        bool compact=_workspaceRoot.Bounds.Width>0&&_workspaceRoot.Bounds.Width<1220;
        if(compact&&_stampInlineOptions.Content==_stampToolRow)
        {
            _stampInlineOptions.Content=null;_stampPopupOptions.Content=_stampToolRow;
        }
        else if(!compact&&_stampPopupOptions.Content==_stampToolRow)
        {
            _stampOptionsFlyout.Hide();_stampPopupOptions.Content=null;_stampInlineOptions.Content=_stampToolRow;
        }
        _stampOptionsButton.IsVisible=compact;_stampInlineOptions.IsVisible=!compact;
    }
    private bool StampAssetPalette=>!EventsOn&&_stampBottom;
    private bool WantsStampBottom()
    {
        if(_stampPlacement!=StampPlacement.Auto)return _stampPlacement==StampPlacement.Bottom;
        var size=_workspaceRoot?.Bounds.Size??default;
        return size.Width<=0||size.Height<=0||size.Width>=1200&&size.Height>=610;
    }
    private void RefreshStampLayout()
    {
        bool next=WantsStampBottom();
        if(next==_stampBottom||!StampWorkshopActive||_stampArranging||_paletteDrag||_painting)return;
        _stampBottom=next;
        BuildPalette();
    }
    private void ChooseStampPlacement(StampPlacement placement)
    {
        _stampPlacement=placement;
        _hideSidePanel=_hideBottomPanel=false;_mapFocus=false;
        StoreWorkspace();
        RefreshStampLayout();ArrangeStampWorkshop();ApplyWorkspacePanelVisibility();
    }
    private bool StampWorkshopActive=>_open!=null&&_openPicture!=null&&!EventsOn&&Shapes==null&&!GeneratorsOpen;

    // No copy of the tile palette: the original working controls are reparented
    // to the full-width dock, while the map tree remains independently visible.
    private void ArrangeStampWorkshop()
    {
        if(_stampSideGrid==null||_stampArranging)return;
        _stampArranging=true;
        try
        {
            bool active=StampWorkshopActive;
            if(active){EnsureStampDock();ArrangeStampOptions();}
            bool bottom=active&&_stampBottom;
            if(bottom&&_stampPaletteFrame.Child==_stampPalettePanel)
            {
                _stampPaletteFrame.Child=null;_stampPaletteFrame.IsVisible=false;
                _stampPalettePanel.Children.Remove(_search);_search.Width=215;_search.Margin=new Thickness(0);_stampNav.Children.Insert(1,_search);
                if(_stampPaletteHeading!=null)_stampPaletteHeading.IsVisible=false;
                _stampBottomBody.Children.Add(_stampPalettePanel);
                _stampSideGrid.RowDefinitions[0].Height=new GridLength(1,GridUnitType.Star);
                _stampSideGrid.RowDefinitions[1].Height=new GridLength(0);
                _stampSideGrid.RowDefinitions[2].Height=new GridLength(0);
                Grid.SetRow(_stampMapTree,0);_stampSideSplitter.IsVisible=false;
            }
            else if(!bottom&&_stampBottomBody!=null&&_stampPalettePanel.Parent==_stampBottomBody)
            {
                _stampBottomBody.Children.Remove(_stampPalettePanel);
                _stampNav.Children.Remove(_search);_search.Width=double.NaN;_search.Margin=new Thickness(10,3,10,3);_stampPalettePanel.Children.Insert(3,Docked(_search,Dock.Top));
                if(_stampPaletteHeading!=null)_stampPaletteHeading.IsVisible=true;
                _stampPaletteFrame.Child=_stampPalettePanel;_stampPaletteFrame.IsVisible=true;
                _stampSideGrid.RowDefinitions[0].Height=new GridLength(3,GridUnitType.Star);
                _stampSideGrid.RowDefinitions[1].Height=GridLength.Auto;
                _stampSideGrid.RowDefinitions[2].Height=new GridLength(active?1.5:2,GridUnitType.Star);
                Grid.SetRow(_stampMapTree,2);_stampSideSplitter.IsVisible=true;
            }
            if(active)
            {
                if(bottom){FitStampDock();if(_shelf.Child!=_stampDock)_shelf.Child=_stampDock;}
                else if(_shelf.Child==_stampDock)_shelf.Child=null;
                _shelf.IsVisible=bottom&&!_mapFocus&&!_hideBottomPanel;
                _stampEventObject.IsVisible=OpenPaints&&!UpperPainting;
                if(!_contextBar.Children.Contains(_stampCommands))_contextBar.Children.Add(_stampCommands);
                _contextBar.IsVisible=true;
                ArrangeScratchRightDock(true);
            }
            else
            {
                ArrangeScratchRightDock(false);
                if(_stampCommands!=null)_contextBar.Children.Remove(_stampCommands);
                _contextBar.IsVisible=_contextBar.Children.Count>0;
                if(_shelf.Child==_stampDock&&_stampDock!=null){_shelf.Child=null;_shelf.IsVisible=false;}
            }
        }
        finally{_stampArranging=false;ApplyLibraryReveal();ApplyEventListDockLayout();LimitDock();}
    }
    /// <summary>The library's most, by what the bars leave of the window: the map always keeps its place, in a small window too.</summary>
    private double StampDockMost()
    {
        double rest=_workspaceRoot.Bounds.Height-_workspaceRoot.Children.Where(c=>c.IsVisible&&c!=_shelf&&DockPanel.GetDock(c) is Dock.Top or Dock.Bottom).Sum(c=>c.Bounds.Height);
        return rest<=0?_stampHeight:Math.Max(130,Math.Min(rest*.45,rest-210));
    }
    private void FitStampDock()
    {
        if(_stampDock!=null)_stampDock.Height=Math.Min(_stampHeight,StampDockMost());
    }
    private void EnsureStampDock()
    {
        if(_stampDock!=null)return;
        var scratch=CreateStampScratch();scratch.Width=double.NaN;
        _stampScratchSide.Children.Add(scratch);
        var toggle=StampScratchToggle();
        var grip=new Border{Name="StampDockGrip",Height=7,Background=Ui.Bg,Cursor=new Cursor(StandardCursorType.SizeNorthSouth),Child=new Border{Width=48,Height=3,Background=Ui.Muted,CornerRadius=new CornerRadius(2)}};
        double? anchor=null;double initial=0;
        grip.PointerPressed+=(_,e)=>{if(!e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed)return;if(e.ClickCount==2){_stampHeight=310;ArrangeStampWorkshop();return;}anchor=e.GetPosition(this).Y;initial=_stampDock.Height;e.Pointer.Capture(grip);};
        grip.PointerMoved+=(_,e)=>{if(anchor is double y){_stampHeight=Math.Clamp(initial+y-e.GetPosition(this).Y,130,Math.Max(130,StampDockMost()));FitStampDock();}};
        grip.PointerReleased+=(_,e)=>e.Pointer.Capture(null);grip.PointerCaptureLost+=(_,_)=>anchor=null;
        ToolTip.SetTip(grip,"Drag to resize the tile library. Double-click resets its height.");
        var nav=_stampNav=new WrapPanel{ItemSpacing=6,LineSpacing=3,Margin=new Thickness(8,3),Children={Head("Stamp assets"),_stampJump}};
        _stampEventObject=StampEventObjectButton();
        _stampLayout=new ComboBox{Name="StampLayout",ItemsSource=new[]{"Auto layout","Side assets","Bottom assets"},SelectedIndex=(int)_stampPlacement,MinWidth=120,FontSize=12,MinHeight=28};
        ToolTip.SetTip(_stampLayout,"Auto uses the classic side palette on smaller windows. Choose either layout to keep it.");
        _stampLayout.SelectionChanged+=(_,_)=>{if(_stampLayout.SelectedIndex>=0)ChooseStampPlacement((StampPlacement)_stampLayout.SelectedIndex);};
        _stampJump.SelectionChanged+=(_,_)=>{
            if(_stampJumpUpdate||!StampWorkshopActive||_stampJump.SelectedItem is not string name)return;
            var card=_paletteHost.Children.FirstOrDefault(c=>c.Tag as string==name);
            if(card!=null){_paletteScroll.UpdateLayout();_paletteScroll.Offset=new Vector(card.Bounds.Left,0);}
        };
        _stampBottomBody=new DockPanel();
        _stampDock=new Border{Name="StampBottomDock",Height=_stampHeight,Background=Ui.Island,Child=new DockPanel{Children={Docked(grip,Dock.Top),Docked(nav,Dock.Top),_stampBottomBody}}};
        // Keep the layout switch and Scratch discoverable; all existing settings remain in the scrollable ribbon.
        _stampInlineOptions=new ScrollViewer{Content=_stampToolRow,HorizontalScrollBarVisibility=ScrollBarVisibility.Auto,VerticalScrollBarVisibility=ScrollBarVisibility.Disabled};
        _stampPopupOptions=new ScrollViewer{Width=340,MaxHeight=320,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto};
        _stampOptionsFlyout=new Flyout{Content=_stampPopupOptions};
        _stampOptionsButton=new Button{Name="StampOptions",Content="Stamp options",Flyout=_stampOptionsFlyout,MinHeight=28,Padding=new Thickness(8,3),IsVisible=false};
        ToolTip.SetTip(_stampOptionsButton,"Brush settings, source tiles, neighbors and construction tools");
        var fixedTools=new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,Margin=new Thickness(5,2),Children={_stampLayout,toggle,_stampEventObject,_stampOptionsButton}};
        _stampCommands=new Border{Name="StampWorkshopOptions",Background=Ui.Island,BorderBrush=Ui.Line,BorderThickness=new Thickness(0,1,0,1),
            Child=new DockPanel{Children={Docked(fixedTools,Dock.Left),_stampInlineOptions}}};
        scratch.PropertyChanged+=(_,e)=>{if(e.Property==IsVisibleProperty)ArrangeStampWorkshop();};
    }
    private void StampOption(Control control)
    {
        if(EventsOn){_paletteHost.Children.Add(control);return;}
        // Move real brush tools into the context ribbon, leaving visual assets below.
        if(control is StackPanel panel)
        {
            foreach(var c in panel.Children.ToArray())
            {
                panel.Children.Remove(c);
                if(c is TextBlock)continue;
                CompactStampOption(c);_stampToolRow.Children.Add(c);
            }
        }
        else {CompactStampOption(control);_stampToolRow.Children.Add(control);}
    }
    private static void CompactStampOption(Control c)
    {
        c.VerticalAlignment=VerticalAlignment.Center;c.Margin=new Thickness(2,0);
        if(c is ComboBox box){box.MaxWidth=220;box.MinHeight=28;}
        if(c is Button b){b.MinHeight=28;b.Padding=new Thickness(6,3);b.FontSize=11.5;}
        if(c is CheckBox check){check.MinHeight=27;check.FontSize=11.5;}
    }
    private void FinishStampPalette(bool stamp)
    {
        _paletteScroll.HorizontalScrollBarVisibility=stamp?ScrollBarVisibility.Auto:ScrollBarVisibility.Disabled;
        _paletteScroll.VerticalScrollBarVisibility=stamp?ScrollBarVisibility.Disabled:ScrollBarVisibility.Auto;
        if(stamp)
        {
            // These original room catalogs have many items. Each stays independently
            // scrollable inside the bottom dock rather than clipping its later rows.
            foreach(var c in _paletteHost.Children.Where(c=>c.Name is "DoorsAndEntrances" or "DungeonKit").ToArray())
            {
                int at=_paletteHost.Children.IndexOf(c);_paletteHost.Children.Remove(c);
                _paletteHost.Children.Insert(at,new ScrollViewer{Width=300,Tag=c.Tag,Content=c,HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,VerticalScrollBarVisibility=ScrollBarVisibility.Auto});
            }
            foreach(var c in _paletteHost.Children.OfType<Control>())
            {
                c.VerticalAlignment=VerticalAlignment.Stretch;
                if(double.IsNaN(c.Width))c.MaxWidth=300;
            }
            var old=_stampJump.SelectedItem as string;
            var names=_paletteHost.Children.Select(c=>c.Tag as string).Where(s=>s!=null).Distinct().ToArray();
            _stampJumpUpdate=true;_stampJump.ItemsSource=names;if(old!=null&&names.Contains(old))_stampJump.SelectedItem=old;else _stampJump.SelectedIndex=-1;_stampJumpUpdate=false;
        }
        RefreshStampScratch();
        ArrangeStampWorkshop();
        ApplyWorkspacePanelVisibility();
        SyncGlobalStyle();
    }
}
