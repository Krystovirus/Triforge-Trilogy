using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Layout;
using Avalonia.VisualTree;

namespace Triforge.Editor.Views;

/// <summary>
/// The right click's menus whole. A menu opened at the mouse keeps the size of its first layout (Avalonia's PopupRoot: it is
/// never to move under the hand), and the columns that its lines share - the shortcuts, the arrow of a menu in the menu - only
/// have their width at the second one: its window stayed too narrow, and cut the menu on both sides. So the second layout is
/// made at once, before anything is drawn, and the window placed again with it.
/// </summary>
internal static class WholeMenus
{
    private static bool s_installed;

    /// <summary>Every right click's menu that opens from now on.</summary>
    public static void Install()
    {
        if (s_installed) return;
        s_installed = true;
        MenuBase.OpenedEvent.AddClassHandler<ContextMenu>((menu, _) => Fit(menu));
    }

    private static void Fit(ContextMenu menu)
    {
        if (menu.GetVisualAncestors().OfType<PopupRoot>().FirstOrDefault() is not { Parent: Popup popup } window) return;
        window.UpdateLayout();
        if (window.DesiredSize.Width <= window.ClientSize.Width + 0.5 && window.DesiredSize.Height <= window.ClientSize.Height + 0.5) return;
        // (its place asked for again: a popup does that when its offset changes, whatever the change)
        double at = popup.HorizontalOffset;
        popup.HorizontalOffset = at + 1;
        popup.HorizontalOffset = at;
    }
}
