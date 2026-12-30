using System.Threading;

namespace Triforge.Presentation.Input;

/// <summary>
/// A TV's remote: its arrows, OK and Back come as the keyboard's; the keys a keyboard does not have are told here by the
/// system's side. (--TF_TVREMOTE: a trial with --TF_TOUCH is on a TV.)
/// </summary>
internal static class TvRemote
{
    /// <summary>The device is a TV, or has no touch screen: no buttons are drawn over its picture unless the player asks for them.</summary>
    public static bool IsTv { get; set; } = Triforge.LaunchArgs.Has("TF_TVREMOTE");

    /// <summary>The player has the remote alone: no controller is connected.</summary>
    public static bool InHand => IsTv && !TouchPad.HasController;

    private static int s_tabs;

    /// <summary>Its Rewind (-1) or Fast-forward (1) key: the tab before, the next one.</summary>
    public static void PressTab(int way) => Interlocked.Exchange(ref s_tabs, way);

    /// <summary>That key pressed since the last reading, 0: none.</summary>
    internal static int TakeTab() => Interlocked.Exchange(ref s_tabs, 0);
}
