using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using Microsoft.Xna.Framework;
using Triforge.Api;
using Triforge.Diagnostics;

namespace Triforge.Host;

/// <summary>
/// The windows the mods open beside the game's (<see cref="ModWindows"/>), on a computer. Their pixels are made by the mod and given to the system
/// as they are: the graphics card, and the game's picture with it, have nothing to do with them.
/// </summary>
internal static class SideWindows
{
    private static readonly List<Window> s_open = new();
    private static readonly Queue<(uint Window, byte What, int X, int Y)> s_events = new();
    private static EventFilter s_filter;

    /// <summary>Where the system has windows.</summary>
    public static void Install()
    {
        if (OperatingSystem.IsAndroid() || OperatingSystem.IsIOS())
            return;
        ModWindows.Maker = (title, place, onTop) => Window.Open(title, place, onTop);
    }

    /// <summary>Once an update: what the player did with them.</summary>
    public static void Update()
    {
        while (s_events.TryDequeue(out var e))
            s_open.Find(w => w.Id == e.Window)?.Happens(e.What, e.X, e.Y);
    }

    public static void CloseAll()
    {
        foreach (var w in s_open.ToArray())
            w.Close();
    }

    private const byte kClicked = 100, kRightClicked = 101, kExposed = 3, kSizeChanged = 6, kClose = 14;

    // What the system says of our windows is for us; the mouse over them is not the game's.
    private static int Filter(IntPtr data, IntPtr e)
    {
        int kind = Marshal.ReadInt32(e);
        if (kind is not (0x200 or >= 0x400 and <= 0x403))
            return 1;
        uint window = (uint)Marshal.ReadInt32(e, 8);
        bool ours = false;
        foreach (var w in s_open)
            ours |= w.Id == window;
        if (!ours)
            return 1;
        if (kind == 0x200)
        {
            s_events.Enqueue((window, Marshal.ReadByte(e, 12), Marshal.ReadInt32(e, 16), Marshal.ReadInt32(e, 20)));
            return 1;
        }
        if (kind == 0x401 && Marshal.ReadByte(e, 16) is 1 or 3)
            s_events.Enqueue((window, Marshal.ReadByte(e, 16) == 3 ? kRightClicked : kClicked, Marshal.ReadInt32(e, 20), Marshal.ReadInt32(e, 24)));
        return 0;
    }

    private sealed class Window : ModWindows.IWindow
    {
        private IntPtr _window;
        private uint[] _pixels;
        private int _width, _height;
        private bool _stretched;

        public uint Id { get; private set; }
        public bool IsOpen => _window != IntPtr.Zero;
        public Action<int, int> Resized { get; set; }
        public Action<int, int, bool> Clicked { get; set; }
        public Action Closed { get; set; }

        public static Window Open(string title, Rectangle place, bool onTop)
        {
            if (s_filter == null)
                SDL_SetEventFilter(s_filter = Filter, IntPtr.Zero);
            // (the system's own way to show pixels: the card's would take the game's drawings with it)
            SDL_SetHint("SDL_FRAMEBUFFER_ACCELERATION", "0");
            const int kSystemChooses = 0x1FFF0000;
            bool there = place.X != int.MinValue && OnScreen(place);
            return Keeping(() =>
            {
                var made = SDL_CreateWindow(title, there ? place.X : kSystemChooses, there ? place.Y : kSystemChooses, place.Width, place.Height, 0x4 | 0x20 | (onTop ? 0x8000u : 0));
                if (made == IntPtr.Zero)
                {
                    GameLog.LogOnce("sidewindow", "no window of its own for a mod: " + Marshal.PtrToStringUTF8(SDL_GetError()));
                    return null;
                }
                SDL_SetWindowMinimumSize(made, 64, 48);
                var window = new Window { _window = made, Id = SDL_GetWindowID(made) };
                s_open.Add(window);
                return window;
            });
        }

        // A place the player left on a screen that is not there any more would be a window nobody finds.
        private static bool OnScreen(Rectangle place)
        {
            for (int i = 0, n = SDL_GetNumVideoDisplays(); i < n; i++)
                if (SDL_GetDisplayBounds(i, out var b) == 0 && Rectangle.Intersect(new Rectangle(b.X, b.Y, b.Width, b.Height), place) is { Width: >= 60, Height: >= 40 })
                    return true;
            return false;
        }

        // Some systems show a window's pixels through a context of their own: the game's is given back after.
        private static T Keeping<T>(Func<T> does)
        {
            IntPtr window = SDL_GL_GetCurrentWindow(), context = SDL_GL_GetCurrentContext();
            try { return does(); }
            finally
            {
                if (context != IntPtr.Zero && SDL_GL_GetCurrentContext() != context)
                    SDL_GL_MakeCurrent(window, context);
            }
        }

        public Rectangle Place
        {
            get
            {
                if (!IsOpen)
                    return Rectangle.Empty;
                SDL_GetWindowPosition(_window, out int x, out int y);
                SDL_GetWindowSize(_window, out int w, out int h);
                return new Rectangle(x, y, w, h);
            }
            set
            {
                if (!IsOpen)
                    return;
                SDL_SetWindowSize(_window, Math.Clamp(value.Width, 64, 8192), Math.Clamp(value.Height, 64, 8192));
                if (OnScreen(value))
                    SDL_SetWindowPosition(_window, value.X, value.Y);
            }
        }

        public void Show(uint[] pixels, int width, int height, Rectangle part)
        {
            (_pixels, _width, _height) = (pixels, width, height);
            Show(part);
        }

        private void Show(Rectangle part)
        {
            if (!IsOpen || _pixels == null || part.IsEmpty)
                return;
            Keeping(() =>
            {
                var to = SDL_GetWindowSurface(_window);
                if (to == IntPtr.Zero)
                    return false;
                var size = Marshal.PtrToStructure<Surface>(to);
                var pin = GCHandle.Alloc(_pixels, GCHandleType.Pinned);
                try
                {
                    var from = SDL_CreateRGBSurfaceWithFormatFrom(pin.AddrOfPinnedObject(), _width, _height, 32, _width * 4, 376840196);   // (red first, in memory)
                    SDL_SetSurfaceBlendMode(from, 0);
                    bool stretched = size.Width != _width || size.Height != _height;
                    var source = new SdlRect(stretched || _stretched ? new Rectangle(0, 0, _width, _height) : part);
                    _stretched = stretched;
                    var dest = stretched ? new SdlRect(new Rectangle(0, 0, size.Width, size.Height)) : source;
                    var shown = dest;   // (the system writes in it)
                    if (stretched) SDL_UpperBlitScaled(from, ref source, to, ref dest);
                    else SDL_UpperBlit(from, ref source, to, ref dest);
                    SDL_FreeSurface(from);
                    SDL_UpdateWindowSurfaceRects(_window, ref shown, 1);
                }
                finally { pin.Free(); }
                return true;
            });
        }

        public void Happens(byte what, int x, int y)
        {
            switch (what)
            {
                case kClicked: Clicked?.Invoke(x, y, false); break;
                case kRightClicked: Clicked?.Invoke(x, y, true); break;
                case kClose: Close(); break;
                case kSizeChanged:
                    _stretched = true;
                    Resized?.Invoke(x, y);
                    Show(new Rectangle(0, 0, _width, _height));
                    break;
                case kExposed: Show(new Rectangle(0, 0, _width, _height)); break;
            }
        }

        public void Close()
        {
            if (!IsOpen)
                return;
            s_open.Remove(this);
            Keeping(() => { SDL_DestroyWindow(_window); return true; });
            (_window, _pixels) = (IntPtr.Zero, null);
            Closed?.Invoke();
        }
    }

    // ---- SDL ----------------------------------------------------------------------------------------------------------
    [UnmanagedFunctionPointer(CallingConvention.Cdecl)]
    private delegate int EventFilter(IntPtr data, IntPtr e);

    [StructLayout(LayoutKind.Sequential)]
    private struct SdlRect
    {
        public int X, Y, Width, Height;
        public SdlRect(Rectangle r) => (X, Y, Width, Height) = (r.X, r.Y, r.Width, r.Height);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct Surface
    {
        public uint Flags;
        public IntPtr Format;
        public int Width, Height, Pitch;
        public IntPtr Pixels;
    }

    private const string Sdl = "SDL2";
    private const CallingConvention C = CallingConvention.Cdecl;

    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_SetEventFilter(EventFilter filter, IntPtr data);
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_SetHint([MarshalAs(UnmanagedType.LPUTF8Str)] string name, [MarshalAs(UnmanagedType.LPUTF8Str)] string value);
    [DllImport(Sdl, CallingConvention = C)] private static extern IntPtr SDL_CreateWindow([MarshalAs(UnmanagedType.LPUTF8Str)] string title, int x, int y, int w, int h, uint flags);
    [DllImport(Sdl, CallingConvention = C)] private static extern IntPtr SDL_GetError();
    [DllImport(Sdl, CallingConvention = C)] private static extern uint SDL_GetWindowID(IntPtr window);
    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_SetWindowMinimumSize(IntPtr window, int w, int h);
    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_GetWindowPosition(IntPtr window, out int x, out int y);
    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_GetWindowSize(IntPtr window, out int w, out int h);
    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_SetWindowPosition(IntPtr window, int x, int y);
    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_SetWindowSize(IntPtr window, int w, int h);
    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_DestroyWindow(IntPtr window);
    [DllImport(Sdl, CallingConvention = C)] private static extern IntPtr SDL_GetWindowSurface(IntPtr window);
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_UpdateWindowSurfaceRects(IntPtr window, ref SdlRect rects, int count);
    [DllImport(Sdl, CallingConvention = C)] private static extern IntPtr SDL_CreateRGBSurfaceWithFormatFrom(IntPtr pixels, int w, int h, int depth, int pitch, uint format);
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_SetSurfaceBlendMode(IntPtr surface, int mode);
    [DllImport(Sdl, CallingConvention = C)] private static extern void SDL_FreeSurface(IntPtr surface);
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_UpperBlit(IntPtr from, ref SdlRect part, IntPtr to, ref SdlRect place);
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_UpperBlitScaled(IntPtr from, ref SdlRect part, IntPtr to, ref SdlRect place);
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_GetNumVideoDisplays();
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_GetDisplayBounds(int display, out SdlRect bounds);
    [DllImport(Sdl, CallingConvention = C)] private static extern IntPtr SDL_GL_GetCurrentWindow();
    [DllImport(Sdl, CallingConvention = C)] private static extern IntPtr SDL_GL_GetCurrentContext();
    [DllImport(Sdl, CallingConvention = C)] private static extern int SDL_GL_MakeCurrent(IntPtr window, IntPtr context);
}
