using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Input;
using Avalonia.Media;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    private bool _mapFocus,_hideSidePanel,_hideBottomPanel,_focusRestoreInspector;
    private bool _autoHideLibraries,_peekSide,_peekBottom;
    private readonly Border _sideReveal=new(){Name="SideAssetReveal",Width=24,Background=Ui.Island,IsVisible=false,Child=new TextBlock{Text="▸",VerticalAlignment=VerticalAlignment.Center,HorizontalAlignment=HorizontalAlignment.Center}};
    private readonly Border _bottomReveal=new(){Name="BottomAssetReveal",Height=25,Background=Ui.Island,IsVisible=false,Child=new TextBlock{Text="▴  Stamp assets",HorizontalAlignment=HorizontalAlignment.Center,VerticalAlignment=VerticalAlignment.Center}};
    private void HookDockReveal()
    {
        ToolTip.SetTip(_sideReveal,"Hover to reveal the map and tile library. Turn off auto-hide in Panels to pin it.");
        ToolTip.SetTip(_bottomReveal,"Hover to reveal Stamp assets. Turn off auto-hide in Panels to pin it.");
        _sideReveal.PointerEntered+=(_,_)=>{_peekSide=true;ApplyLibraryReveal();LimitDock();};
        _bottomReveal.PointerEntered+=(_,_)=>{_peekBottom=true;ApplyLibraryReveal();};
        void Pin(){_autoHideLibraries=false;ApplyWorkspacePanelVisibility();StoreWorkspace();}
        _sideReveal.PointerPressed+=(_,_)=>Pin();_bottomReveal.PointerPressed+=(_,_)=>Pin();
        _toolDock.PointerExited+=async (_,_)=>{await Task.Delay(350);if(!_toolDock.IsPointerOver&&!_paletteDrag&&!_painting){_peekSide=false;ApplyLibraryReveal();LimitDock();}};
        _shelf.PointerExited+=async (_,_)=>{await Task.Delay(350);if(!_shelf.IsPointerOver&&!_paletteDrag&&!_painting){_peekBottom=false;ApplyLibraryReveal();}};
    }
    private void ApplyLibraryReveal()
    {
        bool auto=_autoHideLibraries&&StampWorkshopActive&&!_mapFocus;
        bool side=_paintHost.IsVisible&&!_mapFocus&&!_hideSidePanel;
        bool bottom=_shelf.Child!=null&&!_mapFocus&&!_hideBottomPanel;
        DockPanel.SetDock(_sideReveal,ToolsOnRight?Dock.Right:Dock.Left);
        _sideReveal.IsVisible=auto&&side&&!_peekSide;
        _bottomReveal.IsVisible=auto&&bottom&&!_peekBottom;
        _toolDock.IsVisible=side&&!_sideReveal.IsVisible;
        _shelf.IsVisible=bottom&&!_bottomReveal.IsVisible;
    }
    internal void TestAutoHideLibraries(bool enabled,bool peek=false)
    {_autoHideLibraries=enabled;_peekSide=_peekBottom=peek;ApplyWorkspacePanelVisibility();}

    private Border _otherBottomContent,_otherBottomDock;
    private TextBlock _otherBottomTitle;
    private double _otherBottomHeight=245;
    private void ReleaseOtherBottom()
    {
        if(_otherBottomContent?.Child is not Control old)return;
        _otherBottomContent.Child=null;
        if((old==Shapes?.PaintPanel||old==_recipes)&&!_paintHost.Children.Contains(old))_paintHost.Children.Add(old);
    }
    private void ShowOtherBottom(Control content,string title)
    {
        if(_otherBottomDock==null)
        {
            _otherBottomContent=new Border{Background=Ui.Island};
            _otherBottomTitle=Head("");_otherBottomTitle.Margin=new Thickness(8,2);
            var grip=new Border{Name="ToolBottomResize",Height=7,Background=Ui.Bg,Cursor=new Cursor(StandardCursorType.SizeNorthSouth),Child=new Border{Width=44,Height=3,Background=Ui.Muted,CornerRadius=new CornerRadius(2)}};
            double? anchor=null;double initial=0;
            grip.PointerPressed+=(_,e)=>{if(!e.GetCurrentPoint(grip).Properties.IsLeftButtonPressed)return;if(e.ClickCount==2){_otherBottomHeight=245;_otherBottomDock.Height=245;return;}anchor=e.GetPosition(this).Y;initial=_otherBottomHeight;e.Pointer.Capture(grip);};
            grip.PointerMoved+=(_,e)=>{if(anchor is double y){_otherBottomHeight=Math.Clamp(initial+y-e.GetPosition(this).Y,150,Math.Max(150,Bounds.Height*.49));_otherBottomDock.Height=_otherBottomHeight;}};
            grip.PointerReleased+=(_,e)=>e.Pointer.Capture(null);grip.PointerCaptureLost+=(_,_)=>anchor=null;
            ToolTip.SetTip(grip,"Drag to resize the bottom tool library; double-click resets height.");
            _otherBottomDock=new Border{Name="OtherToolsBottomDock",Background=Ui.Island,Child=new DockPanel{Children={Docked(grip,Dock.Top),Docked(_otherBottomTitle,Dock.Top),_otherBottomContent}}};
        }
        _otherBottomTitle.Text=title;_otherBottomDock.Height=Math.Min(_otherBottomHeight,Math.Max(150,Bounds.Height*.49));
        _otherBottomContent.Child=content;_shelf.Child=_otherBottomDock;
    }

    private readonly ToggleButton _mapFocusButton=new(){Name="MapFocusMode",Content=Ui.WithText(Ui.Fit,"Map focus",15),Padding=new Thickness(7,5)};
    private readonly CheckBox _showSideCheck=new(){Name="ShowSidePanel",Content="Side library / maps",IsChecked=true};
    private readonly CheckBox _showBottomCheck=new(){Name="ShowBottomPanel",Content="Bottom asset bar",IsChecked=true};
    private readonly CheckBox _showScratchCheck=new(){Name="ShowScratchPanel",Content="Scratch canvas"};
    private Control WorkspacePanelsBar()
    {
        _mapFocusButton.Click+=(_,_)=>SetMapFocus(_mapFocusButton.IsChecked==true);
        ToolTip.SetTip(_mapFocusButton,"Tab toggles map focus: temporarily hide side and bottom docks, keep drawing tools and zoom. Toggle again to restore.");
        _showSideCheck.Click+=(_,_)=>{_hideSidePanel=_showSideCheck.IsChecked!=true;SetMapFocus(false);};
        _showBottomCheck.Click+=(_,_)=>{_hideBottomPanel=_showBottomCheck.IsChecked!=true;SetMapFocus(false);};
        _showScratchCheck.Click+=(_,_)=>{
            if(!ScratchMapReady)return;
            SetMapFocus(false);var toggle=StampScratchToggle();toggle.IsChecked=_showScratchCheck.IsChecked;
            CreateStampScratch().IsVisible=toggle.IsChecked==true;RefreshStampScratch();ArrangeStampWorkshop();
        };
        var inspector=new Button{Content="Inspector (F4)",HorizontalAlignment=HorizontalAlignment.Stretch};
        inspector.Click+=(_,_)=>ToggleInspector();
        var reset=new Button{Content="Show all docks",HorizontalAlignment=HorizontalAlignment.Stretch};
        reset.Click+=(_,_)=>{_hideSidePanel=_hideBottomPanel=false;SetMapFocus(false);};
        var scale=new ComboBox{Name="WorkspaceUiScale",ItemsSource=UiSize.Steps.Select(p=>$"{p}%").ToArray(),HorizontalAlignment=HorizontalAlignment.Stretch};
        bool syncing=false;
        scale.SelectionChanged+=(_,_)=>{if(!syncing&&scale.SelectedIndex>=0)SetInterfaceSize(UiSize.Steps[scale.SelectedIndex]);};
        var autoHide=new CheckBox{Name="AutoHideAssetLibraries",Content="Auto-hide Stamp libraries",IsChecked=_autoHideLibraries};
        autoHide.Click+=(_,_)=>{_autoHideLibraries=autoHide.IsChecked==true;_peekSide=_peekBottom=false;ApplyWorkspacePanelVisibility();StoreWorkspace();};
        var options=new StackPanel{Spacing=5,Width=230,Children={Head("Visible docks"),_showSideCheck,_showBottomCheck,_showScratchCheck,autoHide,inspector,reset,Head("Interface size"),scale}};
        options.AttachedToVisualTree+=(_,_)=>{autoHide.IsChecked=_autoHideLibraries;syncing=true;scale.SelectedIndex=Array.IndexOf(UiSize.Steps,UiSize.Percent);syncing=false;};
        var menu=new Button{Name="WorkspacePanelPicker",Content=Ui.WithText(Ui.LayerLower,"Panels",15),Padding=new Thickness(7,5),Flyout=new Flyout{Content=options}};
        return new StackPanel{Orientation=Orientation.Horizontal,Spacing=4,Children={_mapFocusButton,menu}};
    }
    private void SetMapFocus(bool focus)
    {
        bool changed=focus!=_mapFocus;
        if(focus&&changed){_focusRestoreInspector=_inspectDock.IsVisible;if(_inspectDock.IsVisible)HideInspector(false);}
        _mapFocus=focus;
        ArrangeWorkspace();
        if(!focus&&changed&&_focusRestoreInspector){_focusRestoreInspector=false;if(Shapes==null&&!GeneratorsOpen&&!StampScratchDockVisible)OpenInspector(_tab);}
        _map.Focus();
    }
    private void ApplyWorkspacePanelVisibility()
    {
        _toolDock.IsVisible=_paintHost.IsVisible&&!_mapFocus&&!_hideSidePanel;
        _shelf.IsVisible=_shelf.Child!=null&&!_mapFocus&&!_hideBottomPanel;
        if(_mapFocus)_stampScratchSide.IsVisible=false;
        _mapFocusButton.IsChecked=_mapFocus;
        _showSideCheck.IsChecked=!_hideSidePanel&&!_mapFocus;
        _showBottomCheck.IsChecked=!_hideBottomPanel&&!_mapFocus;
        _showScratchCheck.IsEnabled=ScratchMapReady;
        _showScratchCheck.IsChecked=ScratchMapReady&&!_mapFocus&&_scratchPane?.IsVisible==true;
        ApplyLibraryReveal();LimitDock();
    }
}
