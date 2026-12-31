using System;
using System.Collections.Generic;
using System.Linq;
using Android.App;
using Android.Content;
using Android.Graphics;
using Android.Hardware.Display;
using Android.OS;
using Android.Opengl;
using Android.Views;
using Microsoft.Xna.Framework.Graphics;
using Triforge.Engine.Settings;
using Triforge.Host;
using Screen = Android.Views.Display;
using ScreenWindow = Android.App.Presentation;   // (Triforge has a Presentation and a Display of its own)

namespace Triforge.Droid;

/// <summary>
/// The other screen of a device that has two (AYN Thor, Ayaneo Pocket DS, Retroid Pocket Duo...), or one connected to it: a window of the game
/// there, given to <see cref="SecondScreen"/>. The game's thread draws in it with the context it draws the game with, which
/// is lent to that window for one picture and given back.
/// </summary>
internal sealed class SecondDisplay : Java.Lang.Object, DisplayManager.IDisplayListener, ISurfaceHolderCallback
{
    private const int kSettle = 200;   // milliseconds: a screen just connected says its size in several times

    private readonly Activity _activity;
    private readonly DisplayManager _displays;
    private readonly Handler _ui = new(Looper.MainLooper!);
    private readonly object _lock = new();
    private ScreenWindow _window;
    private bool _front;
    private int _asked;
    private (SecondScreenMode SecondScreen, bool SwapScreens)? _choice;
    private readonly HashSet<int> _refused = new();   // the screens where the system let no window of the game show

    // the window's surface (the system's thread gives and takes it), and what the game's thread made of it
    private Surface _surface;
    private EGLSurface _target;
    private EGLDisplay _targetOf;

    public SecondDisplay(Activity activity)
    {
        _activity = activity;
        _displays = (DisplayManager)activity.GetSystemService(Context.DisplayService);
        SecondScreen.Show = Show;
        SecondScreen.Screens = Describe;
        _displays!.RegisterDisplayListener(this, _ui);
    }

    /// <summary>The game is in front, or no more: its window on the other screen comes and goes with it.</summary>
    public void Front(bool front)
    {
        _front = front;
        _refused.Clear();
        Place();
    }

    public void Close()
    {
        _displays.UnregisterDisplayListener(this);
        Front(false);
    }

    public void OnDisplayAdded(int displayId)
    {
        SecondScreen.Note($"screen {displayId} came");
        _refused.Clear();
        PlaceSoon();
    }

    public void OnDisplayRemoved(int displayId)
    {
        SecondScreen.Note($"screen {displayId} left");
        PlaceSoon();
    }

    public void OnDisplayChanged(int displayId) => PlaceSoon();

    private void PlaceSoon()
    {
        int asked = ++_asked;
        _ui.PostDelayed(() =>
        {
            if (asked == _asked)
                Place();
        }, kSettle);
    }

    // ---------------------------------------------------------------- the window (the system's thread)

    /// <summary>The window on the screen it is wanted on now, if any: once more after the player's choice changed.</summary>
    public void Place()
    {
        var choice = (SettingsStore.General.Display.SecondScreen, SettingsStore.General.Display.SwapScreens);
        if (choice != _choice)
        {
            SecondScreen.Note($"the option says {choice.SecondScreen}{(choice.SwapScreens ? ", the screens swapped" : "")}");
            _choice = choice;
            _refused.Clear();
        }
        var wanted = _front && !_activity.IsFinishing ? Choose() : null;
        if (_window != null && wanted != null && _window.IsShowing && _window.Display?.DisplayId == wanted.DisplayId)
            return;
        var old = _window;
        _window = null;
        try { old?.Dismiss(); }
        catch (Java.Lang.Exception ex) { TriforgeApp.Note(ex); }   // (its screen is gone)
        if (old != null || wanted != null)
            SecondScreen.Note(wanted == null ? (_front ? "no screen for the panel" : "the game is behind: the panel goes") : $"the panel goes on screen {wanted.DisplayId}");
        if (wanted == null)
            return;
        try
        {
            var window = new ScreenWindow(_activity, wanted, Android.Resource.Style.ThemeBlackNoTitleBarFullScreen);
            // never the keys' window: the controller stays the game's
            window.Window!.AddFlags(WindowManagerFlags.NotFocusable | WindowManagerFlags.KeepScreenOn);
            window.SetCancelable(false);
            var view = new SurfaceView(window.Context);
            SecondScreen.Density = window.Context.Resources?.DisplayMetrics?.Density ?? 1;
            view.Holder!.AddCallback(this);
            bool over = false;
            view.Touch += (_, e) =>
            {
                e.Handled = true;
                // (one finger, the first one down, or two; as one of the two is lifted, it is over until all are)
                if (e.Event is { PointerCount: > 1 } two)
                {
                    if (two.ActionMasked == MotionEventActions.PointerUp)
                        SecondScreen.Touch(TouchStep.Up, two.GetX() / view.Width, two.GetY() / view.Height);
                    else if (two.ActionMasked is MotionEventActions.Move or MotionEventActions.PointerDown && !over)
                        SecondScreen.Pinch(two.GetX() / view.Width, two.GetY() / view.Height, two.GetX(1) / view.Width, two.GetY(1) / view.Height);
                    over |= two.ActionMasked == MotionEventActions.PointerUp;
                    return;
                }
                if (e.Event?.ActionMasked == MotionEventActions.Down)
                    over = false;
                if (over)
                    return;
                TouchStep? step = e.Event?.ActionMasked switch
                {
                    MotionEventActions.Down => TouchStep.Down, MotionEventActions.Move => TouchStep.Move,
                    MotionEventActions.Up or MotionEventActions.Cancel => TouchStep.Up, _ => null,
                };
                if (step is { } what && view is { Width: > 0, Height: > 0 })
                    SecondScreen.Touch(what, e.Event.GetX() / view.Width, e.Event.GetY() / view.Height);
            };
            window.SetContentView(view);
            window.Window.DecorView.SystemUiFlags = SystemUiFlags.LayoutStable | SystemUiFlags.LayoutHideNavigation | SystemUiFlags.LayoutFullscreen
                                                    | SystemUiFlags.HideNavigation | SystemUiFlags.Fullscreen | SystemUiFlags.ImmersiveSticky;
            window.Show();
            _window = window;
        }
        catch (Java.Lang.Exception ex)   // (the screen went away meanwhile, or the system keeps it for itself)
        {
            TriforgeApp.Note(ex);
            SecondScreen.Note($"screen {wanted.DisplayId} refused the panel: {ex.Message}");
            _refused.Add(wanted.DisplayId);
            PlaceSoon();   // (on the next one, if there is one)
        }
    }

    // The screen to use: the smallest of those that can be, one the system opens to the apps first.
    private Screen Choose()
    {
        var own = _activity.WindowManager!.DefaultDisplay!;
        return _displays.GetDisplays()!.Where(d => WhyNot(d, own) == null)
            .OrderBy(d => Opened(d) ? 0 : 1).ThenBy(d => SizeOf(d).Wide * (long)SizeOf(d).High).FirstOrDefault();
    }

    // The system says that an app may show something of its own there. Most often it refuses the others: tried when the
    // player asks for it, for the devices that say it wrong.
    private static bool Opened(Screen d) => (d.Flags & DisplayFlags.Presentation) != 0;

    // What keeps the panel from a screen; null: nothing, it is on, and it is not the game's own under another name.
    private string WhyNot(Screen d, Screen own)
    {
        var choice = SettingsStore.General.Display.SecondScreen;
        return d.DisplayId == own.DisplayId ? "the game's"
            : !d.IsValid || d.State == DisplayState.Off ? "off"
            : (d.Flags & DisplayFlags.Private) != 0 ? "private to another app"
            : d.Name == own.Name && SizeOf(d) == SizeOf(own) ? "the game's own under another name"
            : choice == SecondScreenMode.Never ? "the option says Never"
            : _refused.Contains(d.DisplayId) ? "it refused the panel"
            : choice == SecondScreenMode.Always || SettingsStore.General.Display.SwapScreens ? null
            : !Opened(d) ? "not open to the apps: tried with Always"
            : !BuiltIn(_displays, d) && !HasTwo() ? "connected, not the device's own: with Always"
            : null;
    }

    // For a bug report, and beside the option: each screen of the device, and whether the panel is there.
    private IReadOnlyList<string> Describe()
    {
        var own = _activity.WindowManager!.DefaultDisplay!;
        return _displays.GetDisplays()!.Select(d =>
        {
            var (wide, high) = SizeOf(d);
            string use = _window?.Display?.DisplayId == d.DisplayId ? "the panel's" : WhyNot(d, own) ?? "free";
            return $"{d.DisplayId} \"{d.Name}\" {wide}x{high}, {d.RefreshRate:0} Hz, turned {(int)d.Rotation * 90}: {use}";
        }).ToList();
    }

    // Part of the device, not a television on its plug. Android says it from 16's second release on (the category: the versions
    // before know no screen of it). Else the screen's name does: Android gives the device's own the same one, in the system's
    // language ("Built-in Screen", "Écran intégré"...), so the first screen's.
    private static bool BuiltIn(DisplayManager displays, Screen display)
    {
        const string kBuiltIn = "android.hardware.display.category.BUILT_IN_DISPLAYS";   // (DisplayManager.DISPLAY_CATEGORY_BUILT_IN_DISPLAYS)
        return display.DisplayId == Screen.DefaultDisplay
            || displays.GetDisplays(kBuiltIn)?.Any(d => d.DisplayId == display.DisplayId) == true
            || display.Name is { Length: > 0 } name && (name.Contains("Built-in", StringComparison.OrdinalIgnoreCase)
                                                        || name == displays.GetDisplay(Screen.DefaultDisplay)?.Name);
    }

    // A console known to have a second screen, whatever the system calls it.
    private static bool HasTwo()
    {
        string device = $"{Build.Manufacturer} {Build.Model} {Build.Device}";
        return new[] { "Thor", "Pocket DS", "PocketDS", "Pocket Duo" }.Any(n => device.Contains(n, StringComparison.OrdinalIgnoreCase));
    }

    /// <summary>
    /// The device's main screen, the game's: the biggest of its own (the upper one of the consoles with two; the panel goes on
    /// the smaller), never one plugged in. Null: the activity is on it already, or the device has one screen.
    /// </summary>
    public static int? MainElsewhere(Activity activity)
    {
        var displays = (DisplayManager)activity.GetSystemService(Context.DisplayService)!;
        var here = activity.WindowManager!.DefaultDisplay!;
        if (!BuiltIn(displays, here))   // (on a television: the player's choice)
            return null;
        long Area(Screen d) => SizeOf(d).Wide * (long)SizeOf(d).High;
        var main = displays.GetDisplays()!
            .Where(d => d.IsValid && d.State != DisplayState.Off && (d.Flags & DisplayFlags.Private) == 0 && BuiltIn(displays, d)).MaxBy(Area);
        return main != null && Area(main) > Area(here) ? main.DisplayId : null;
    }

    private static (int Wide, int High) SizeOf(Screen display)
    {
        var size = new Point();
        display.GetRealSize(size);
        return (size.X, size.Y);
    }

    public void SurfaceCreated(ISurfaceHolder holder) { }

    public void SurfaceChanged(ISurfaceHolder holder, Format format, int width, int height)
    {
        lock (_lock)
        {
            Drop();
            _surface = holder.Surface;
            SecondScreen.Size = new Microsoft.Xna.Framework.Point(width, height);
            SecondScreen.Note($"the panel has {width}x{height}, {SecondScreen.Density:0.##} pixels per point");
        }
    }

    public void SurfaceDestroyed(ISurfaceHolder holder)
    {
        lock (_lock)   // (not while a picture is drawn there; a window already replaced takes nothing from the new one)
        {
            if (_surface != null && !ReferenceEquals(_surface, holder.Surface) && !_surface.Equals(holder.Surface))
                return;
            Drop();
            _surface = null;
            SecondScreen.Size = Microsoft.Xna.Framework.Point.Zero;
            SecondScreen.Note("the panel's window is gone");
        }
    }

    private void Drop()
    {
        if (_target != null)
            EGL14.EglDestroySurface(_targetOf, _target);
        _target = null;
    }

    // ---------------------------------------------------------------- the picture (the game's thread)

    private bool Show(GraphicsDevice gd, SpriteBatch batch, Texture2D picture)
    {
        lock (_lock)
        {
            if (_surface is not { IsValid: true })
                return false;
            var display = EGL14.EglGetCurrentDisplay();
            var context = EGL14.EglGetCurrentContext();
            var draw = EGL14.EglGetCurrentSurface(EGL14.EglDraw);
            var read = EGL14.EglGetCurrentSurface(EGL14.EglRead);
            if (_target == null && !Make(display, context))
                return Failed("made");
            if (!EGL14.EglMakeCurrent(display, _target, _target, context))
            {
                EGL14.EglMakeCurrent(display, draw, read, context);
                return Failed("drawn on");
            }
            bool shown;
            var view = gd.Viewport;
            try
            {
                EGL14.EglSwapInterval(display, 0);   // (the game's own screen keeps the time)
                // (MonoGame counts a window's lines from its own window's foot)
                var size = SecondScreen.Size;
                var place = SecondScreen.Place(picture.Width, picture.Height);
                gd.Viewport = new Viewport(0, gd.PresentationParameters.BackBufferHeight - size.Y, size.X, size.Y);
                if (place.Size != size)   // (the game's own picture, of another shape than this screen)
                    gd.Clear(Microsoft.Xna.Framework.Color.Black);
                batch.Begin(SpriteSortMode.Deferred, BlendState.Opaque, place.Width == picture.Width ? SamplerState.PointClamp : SamplerState.LinearClamp);
                batch.Draw(picture, place, Microsoft.Xna.Framework.Color.White);
                batch.End();
                shown = EGL14.EglSwapBuffers(display, _target);
            }
            finally
            {
                EGL14.EglMakeCurrent(display, draw, read, context);
                gd.Viewport = view;
            }
            return shown || Failed("shown");
        }
    }

    // A surface as the game's context draws them.
    private bool Make(EGLDisplay display, EGLContext context)
    {
        var id = new int[1];
        var configs = new EGLConfig[1];
        var count = new int[1];
        if (!EGL14.EglQueryContext(display, context, EGL14.EglConfigId, id, 0)
            || !EGL14.EglChooseConfig(display, new[] { EGL14.EglConfigId, id[0], EGL14.EglNone }, 0, configs, 0, 1, count, 0) || count[0] == 0)
            return false;
        var made = EGL14.EglCreateWindowSurface(display, configs[0], _surface, new[] { EGL14.EglNone }, 0);
        if (made == null || made.Equals(EGL14.EglNoSurface))
            return false;
        (_target, _targetOf) = (made, display);
        return true;
    }

    // The panel is not there then: the game's own screen has the HUD again.
    private bool Failed(string what)
    {
        SecondScreen.Note($"a picture could not be {what} there (EGL error 0x{EGL14.EglGetError():x})");
        Drop();
        _surface = null;
        SecondScreen.Size = Microsoft.Xna.Framework.Point.Zero;
        return false;
    }
}
