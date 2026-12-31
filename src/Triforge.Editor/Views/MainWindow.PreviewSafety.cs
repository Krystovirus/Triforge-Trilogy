using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;

namespace Triforge.Editor.Views;

public sealed partial class MainWindow
{
    // A preview may be expensive to recreate even when it produces no changed tiles.
    // Watch user inputs, not async redraws, so opening and leaving is still quick.
    private static void WatchPreview(Control view, Action touched)
    {
        view.AddHandler(InputElement.PointerPressedEvent, (_, e) =>
        {
            if (e.Source is not Control c || c is ScrollBar || c.FindAncestorOfType<ScrollBar>() != null) return;
            var button = c as Button ?? c.FindAncestorOfType<Button>();
            if (button?.IsCancel == true || button?.Content is "Cancel" or "Back to Generate") return;
            touched();
        }, RoutingStrategies.Tunnel, true);
        view.AddHandler(InputElement.KeyDownEvent, (_, e) =>
        {
            if (e.Key is not (Key.Escape or Key.Tab or Key.LeftShift or Key.RightShift)) touched();
        }, RoutingStrategies.Tunnel, true);
        view.AddHandler(InputElement.PointerWheelChangedEvent, (_, e) =>
        {
            if (e.Source is Control c && (c is Slider or NumericUpDown || c.FindAncestorOfType<Slider>() != null || c.FindAncestorOfType<NumericUpDown>() != null)) touched();
        }, RoutingStrategies.Tunnel, true);
    }

    internal static Func<Task<bool>> TestDiscardChoice;
    private static Task<bool> ConfirmPreview(Window owner, string subject) =>
        SelfTesting ? TestDiscardChoice?.Invoke() ?? Task.FromResult(true) : Dialogs.DiscardPreview(owner, subject);

    private static void ProtectWindow(Window window, Func<bool> committed, string subject)
    {
        bool touched = false, exit = false, asking = false;
        WatchPreview(window, () => touched = true);
        window.Closing += (_, e) =>
        {
            if (e.Cancel || exit || !touched || committed() || SelfTesting && TestDiscardChoice == null) return;
            e.Cancel = true;
            if (asking) return;
            asking = true;
            Dispatcher.UIThread.Post(async () =>
            {
                try
                {
                    if (window.IsVisible && await ConfirmPreview(window, subject) && window.IsVisible)
                    {
                        exit = true;
                        window.Close();
                    }
                }
                finally { asking = false; }
            });
        };
    }

    private bool _terrainTouched;
    private async Task LeaveTerrain()
    {
        if (_askingDraft || Shapes is not { Studio: true } current) return;
        _askingDraft = true;
        try
        {
            if (_terrainTouched && !await ConfirmPreview(this, "Your terrain preview and settings")) return;
            if (Shapes == current) FinishGenerator(false);
        }
        finally { _askingDraft = false; }
    }
}
