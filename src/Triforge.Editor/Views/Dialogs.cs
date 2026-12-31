using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Layout;
using Avalonia.Media;

namespace Triforge.Editor.Views;

/// <summary>The editor's small questions: buttons to choose from, a name to type.</summary>
public static class Dialogs
{
    /// <summary>A question with buttons; the button chosen (its place), -1 when the window is closed.</summary>
    public static async Task<int> Ask(Window owner, string title, string text, params string[] buttons) =>
        await AskCore(owner,title,text,true,buttons);

    internal static async Task<bool> DiscardPreview(Window owner,string subject) =>
        await AskCore(owner,"Discard preview?",subject+" will be lost. Your applied edits will stay on the map.",false,"Discard preview","Keep editing")==0;

    internal static Task<int> SwitchPreview(Window owner, string destination, bool canApply) =>
        canApply ? AskCore(owner, "Switch to " + destination + "?", "You have an unapplied preview. Applied edits will stay on the map.",
            false, "Apply & switch", "Discard & switch", "Keep editing") :
        AskCore(owner, "Switch to " + destination + "?", "This preview cannot be applied yet. Keep editing to review it or discard just the preview.",
            false, "Discard & switch", "Keep editing");

    private static async Task<int> AskCore(Window owner,string title,string text,bool firstDefault,params string[] buttons)
    {
        int chosen = -1;
        var w = Make(title);
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right };
        for (int i = 0; i < buttons.Length; i++)
        {
            int k = i;
            var b = new Button { Content = buttons[i], MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = firstDefault ? i == 0 : i == buttons.Length - 1, IsCancel = i == buttons.Length - 1 };
            b.Click += (_, _) => { chosen = k; w.Close(); };
            row.Children.Add(b);
        }
        w.Content = Body(title, new TextBlock { Text = text, Opacity = 0.75, TextWrapping = TextWrapping.Wrap }, row);
        await w.ShowDialog(owner);
        return chosen;
    }

    /// <summary>A name to type (null: cancelled).</summary>
    public static async Task<string> AskText(Window owner, string title, string text, string value, string ok)
    {
        string result = null;
        var w = Make(title);
        var box = new TextBox { Text = value, MaxLength = 60 };
        var okButton = new Button { Content = ok, MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsDefault = true };
        var cancel = new Button { Content = "Cancel", MinWidth = 96, HorizontalContentAlignment = HorizontalAlignment.Center, IsCancel = true };
        okButton.Click += (_, _) => { result = box.Text; w.Close(); };
        cancel.Click += (_, _) => w.Close();
        var row = new StackPanel { Orientation = Orientation.Horizontal, Spacing = 8, HorizontalAlignment = HorizontalAlignment.Right, Children = { cancel, okButton } };
        w.Content = Body(title, new StackPanel { Spacing = 8, Children = { new TextBlock { Text = text, Opacity = 0.75, TextWrapping = TextWrapping.Wrap }, box } }, row);
        w.Opened += (_, _) => { box.Focus(); box.SelectAll(); };
        await w.ShowDialog(owner);
        return result;
    }

    private static Window Make(string title) => new()
    {
        Title = title, Width = 440, SizeToContent = SizeToContent.Height, CanResize = false,
        WindowStartupLocation = WindowStartupLocation.CenterOwner, ShowInTaskbar = false,
    };

    private static Control Body(string title, Control middle, Control buttons) => new StackPanel
    {
        Margin = new Thickness(20), Spacing = 14,
        Children = { new TextBlock { Text = title, FontSize = 17, FontWeight = FontWeight.SemiBold, TextWrapping = TextWrapping.Wrap }, middle, buttons },
    };
}
