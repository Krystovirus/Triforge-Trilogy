using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Threading;
using Triforge.Launcher.Model;

namespace Triforge.Launcher.Shell;

/// <summary>
/// The controllers on Linux, read by SDL as the game reads them, and told to the page (ui/pad.js). The web view reads them by a library
/// of its own there, which left out a handheld's (Retroid Pocket 6, ArmadaOS) that the game plays with. Not on a Steam Deck: SDL would take
/// its trackpads from the desktop's mouse, and the web view reads its controller.
/// </summary>
internal sealed class SdlControllers
{
    private const string kSdl = "libSDL2-2.0.so.0";
    private const uint kController = 0x2000;   // SDL_INIT_GAMECONTROLLER
    private const int kEvery = 16, kSearch = 400, kAgain = 1000;   // milliseconds

    // SDL's buttons, in the order the web gives a controller's; its two triggers are axes (-1)
    private static readonly int[] s_buttons = { 0, 1, 2, 3, 9, 10, -1, -1, 4, 6, 7, 8, 11, 12, 13, 14, 5 };

    private readonly Action<object> _tell;
    private readonly Func<bool> _isPlaying;
    private readonly Dictionary<int, IntPtr> _open = new();

    private SdlControllers(Action<object> tell, Func<bool> isPlaying) => (_tell, _isPlaying) = (tell, isPlaying);

    /// <summary>Reads them until the launcher closes. <paramref name="isPlaying"/>: they are the game's alone meanwhile.</summary>
    public static void Start(Action<object> tell, Func<bool> isPlaying)
    {
        if (!OperatingSystem.IsLinux() || GameSystem.Current.HasDeckController)
            return;
        new Thread(new SdlControllers(tell, isPlaying).Read) { IsBackground = true, Name = "controllers" }.Start();
    }

    private void Read()
    {
        try
        {
            NativeLibrary.Load(Path.Combine(AppContext.BaseDirectory, "..", kSdl));   // (the game's own; then found by its name)
            SDL_SetHint("SDL_NO_SIGNAL_HANDLERS", "1");
            SDL_SetHint("SDL_JOYSTICK_ALLOW_BACKGROUND_EVENTS", "1");   // (SDL has no window here: the page knows whether it is in front)
            SDL_SetHint("SDL_GAMECONTROLLER_USE_BUTTON_LABELS", "0");   // (by their places, as the web gives them)
            var script = Script();
            while (true)
            {
                while (_isPlaying())
                    Thread.Sleep(kSearch);
                if (SDL_InitSubSystem(kController) != 0)
                    return;
                if (script != null)
                    SDL_JoystickAttachVirtual(1, 6, 15, 0);
                Listen(script);
                foreach (var pad in _open.Values)
                    SDL_GameControllerClose(pad);
                _open.Clear();
                SDL_QuitSubSystem(kController);
            }
        }
        catch (Exception) { }   // (no such library, the window closed: the web view's reading is left, and nothing of it may close the launcher)
    }

    private void Listen(List<(long At, int Button)> script)
    {
        string before = "";
        long told = 0, start = Environment.TickCount64;
        while (!_isPlaying())
        {
            if (script != null && _open.Count > 0)
                Press(script, Environment.TickCount64 - start);
            SDL_GameControllerUpdate();
            SDL_FlushEvents(0, 0xFFFF);   // (nobody else reads them)
            Find();
            var pads = _open.Values.Select(State).ToArray();
            string now = string.Join("|", pads.Select(p => p.Id + string.Join(",", p.Buttons) + "/" + string.Join(",", p.Axes)));
            long time = Environment.TickCount64;
            if (now != before || pads.Length > 0 && time - told > kAgain)   // (again now and then: a page just loaded)
            {
                _tell(pads.Select(p => new { id = p.Id, buttons = p.Buttons, axes = p.Axes }).ToArray());
                (before, told) = (now, time);
            }
            Thread.Sleep(pads.Length > 0 ? kEvery : kSearch);
        }
        _tell(Array.Empty<object>());
    }

    private void Find()
    {
        foreach (var (id, pad) in _open.Where(p => SDL_GameControllerGetAttached(p.Value) == 0).ToArray())
        {
            SDL_GameControllerClose(pad);
            _open.Remove(id);
        }
        for (int i = 0, n = SDL_NumJoysticks(); i < n; i++)
            if (!_open.ContainsKey(SDL_JoystickGetDeviceInstanceID(i)) && SDL_IsGameController(i) != 0 && SDL_GameControllerOpen(i) is var pad && pad != IntPtr.Zero)
                _open[SDL_JoystickGetDeviceInstanceID(i)] = pad;
    }

    private static (string Id, double[] Buttons, double[] Axes) State(IntPtr pad)
    {
        double Axis(int a) => Math.Round(Math.Max(-1, SDL_GameControllerGetAxis(pad, a) / 32767.0), 1);
        var buttons = new double[s_buttons.Length];
        for (int b = 0; b < buttons.Length; b++)
            buttons[b] = s_buttons[b] < 0 ? Axis(b - 2) : SDL_GameControllerGetButton(pad, s_buttons[b]);   // (6 and 7: axes 4 and 5)
        string name = Marshal.PtrToStringUTF8(SDL_GameControllerName(pad)) ?? "Controller";
        return ($"{name} (Vendor: {SDL_GameControllerGetVendor(pad):x4} Product: {SDL_GameControllerGetProduct(pad):x4})", buttons, new[] { Axis(0), Axis(1), Axis(2), Axis(3) });
    }

    // ---- the tests: --TF_PAD=4000:12,5000:0 presses SDL's buttons (their numbers) of a controller that does not exist, at those milliseconds
    private static List<(long, int)> Script() => LaunchArgs.Get("TF_PAD") is { Length: > 0 } text
        ? text.Split(',').Select(s => s.Split(':')).Select(s => (long.Parse(s[0]), int.Parse(s[1]))).ToList() : null;

    private void Press(List<(long At, int Button)> script, long time)
    {
        var joystick = SDL_GameControllerGetJoystick(_open.Values.First());
        for (int b = 0; b < 15; b++)
            SDL_JoystickSetVirtualButton(joystick, b, (byte)(script.Any(s => s.Button == b && time >= s.At && time < s.At + 150) ? 1 : 0));
    }

    [DllImport(kSdl)] private static extern int SDL_SetHint([MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport(kSdl)] private static extern int SDL_InitSubSystem(uint flags);
    [DllImport(kSdl)] private static extern void SDL_QuitSubSystem(uint flags);
    [DllImport(kSdl)] private static extern int SDL_NumJoysticks();
    [DllImport(kSdl)] private static extern int SDL_JoystickGetDeviceInstanceID(int index);
    [DllImport(kSdl)] private static extern int SDL_IsGameController(int index);
    [DllImport(kSdl)] private static extern IntPtr SDL_GameControllerOpen(int index);
    [DllImport(kSdl)] private static extern void SDL_GameControllerClose(IntPtr pad);
    [DllImport(kSdl)] private static extern int SDL_GameControllerGetAttached(IntPtr pad);
    [DllImport(kSdl)] private static extern void SDL_GameControllerUpdate();
    [DllImport(kSdl)] private static extern void SDL_FlushEvents(uint first, uint last);
    [DllImport(kSdl)] private static extern byte SDL_GameControllerGetButton(IntPtr pad, int button);
    [DllImport(kSdl)] private static extern short SDL_GameControllerGetAxis(IntPtr pad, int axis);
    [DllImport(kSdl)] private static extern IntPtr SDL_GameControllerName(IntPtr pad);
    [DllImport(kSdl)] private static extern ushort SDL_GameControllerGetVendor(IntPtr pad);
    [DllImport(kSdl)] private static extern ushort SDL_GameControllerGetProduct(IntPtr pad);
    [DllImport(kSdl)] private static extern IntPtr SDL_GameControllerGetJoystick(IntPtr pad);
    [DllImport(kSdl)] private static extern int SDL_JoystickAttachVirtual(int type, int axes, int buttons, int hats);
    [DllImport(kSdl)] private static extern int SDL_JoystickSetVirtualButton(IntPtr joystick, int button, byte value);
}
