using System;
using System.Collections;
using System.Reflection;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework.Input;

namespace Triforge.Presentation.Input;

/// <summary>
/// The buttons of a recognised controller that MonoGame does not tell: Share (the microphone's of a PlayStation controller, a Nintendo one's
/// capture), the ones under it, a PlayStation controller's touchpad pressed. Asked of SDL itself, for the controller MonoGame opened.
/// </summary>
internal static class PadExtras
{
    private static readonly IDictionary s_opened = typeof(GamePad).GetField("Gamepads", BindingFlags.NonPublic | BindingFlags.Static)?.GetValue(null) as IDictionary;
    private static FieldInfo s_device;
    private static bool s_none = s_opened == null;   // (a telephone's MonoGame, or an SDL too old)

    private static IntPtr Of(int pad)
    {
        if (s_none || s_opened[pad] is not { } opened)
            return IntPtr.Zero;
        s_device ??= opened.GetType().GetField("Device");
        return s_device?.GetValue(opened) is IntPtr device ? device : IntPtr.Zero;
    }

    public static bool IsDown(int pad, PadInput p)
    {
        try { return Of(pad) is var device && device != IntPtr.Zero && SDL_GameControllerGetButton(device, 15 + (p - PadInput.Share)) != 0; }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { s_none = true; return false; }
    }

    /// <summary>The engine reads that controller by itself: SDL's own of it is left aside.</summary>
    public static bool LeftAside(int pad)
    {
        if (!Triforge.Engine.Settings.SettingsStore.General.Controls.GameSirButtons)
            return false;
        try { return Of(pad) is var device && device != IntPtr.Zero && GameSirPads.Reads(SDL_GameControllerGetVendor(device), SDL_GameControllerGetProduct(device)); }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException) { s_none = true; return false; }
    }

    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern byte SDL_GameControllerGetButton(IntPtr pad, int button);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern ushort SDL_GameControllerGetVendor(IntPtr pad);
    [DllImport("SDL2", CallingConvention = CallingConvention.Cdecl)] private static extern ushort SDL_GameControllerGetProduct(IntPtr pad);
}
