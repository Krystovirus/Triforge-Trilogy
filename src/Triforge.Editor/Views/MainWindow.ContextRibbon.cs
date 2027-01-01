using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    internal sealed partial class ShapeWindow
    {
        private static WrapPanel NewRibbon(string name)=>new(){Name=name,ItemSpacing=9,LineSpacing=4,Margin=new Thickness(10,4),VerticalAlignment=VerticalAlignment.Center};
        // The original controls and handlers stay alive; visibility follows the selected brush.
        private static void AddSliderPair(WrapPanel ribbon,Panel source,TextBlock label,Slider slider,double width,string tip)
        {
            if(!source.Children.Remove(label)||!source.Children.Remove(slider))return;
            slider.Width=width;slider.Height=30;slider.MinHeight=0;
            label.FontSize=11;label.TextTrimming=TextTrimming.CharacterEllipsis;label.VerticalAlignment=VerticalAlignment.Center;
            var group=new StackPanel {Spacing=0,Width=width,VerticalAlignment=VerticalAlignment.Center,Children={label,slider}};
            group.Bind(IsVisibleProperty,slider.GetObservable(IsVisibleProperty));
            ToolTip.SetTip(slider,tip);ribbon.Children.Add(group);
        }
        private static void MoveRibbonControl(WrapPanel ribbon,Panel source,Control control)
        {
            if(control==null||!source.Children.Remove(control))return;
            control.VerticalAlignment=VerticalAlignment.Center;
            if(control is ComboBox box){box.MinWidth=110;box.MaxWidth=210;box.MinHeight=30;}
            if(control is CheckBox check){check.MinHeight=28;check.Padding=new Thickness(3,1);}
            if(control is TextBlock text){text.MaxWidth=225;text.TextWrapping=TextWrapping.Wrap;text.FontSize=11;}
            ribbon.Children.Add(control);
        }
        private static Button ContextFlyout(Control content,string label)
        {
            var button=new Button{Content=label,Flyout=new Flyout{Content=new ScrollViewer{Content=content,Width=300,MaxHeight=460}}};
            button.Bind(IsVisibleProperty,content.GetObservable(IsVisibleProperty));return button;
        }
    }
}
